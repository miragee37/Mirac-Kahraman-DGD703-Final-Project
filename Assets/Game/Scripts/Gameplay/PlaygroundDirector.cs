// [PLAYGROUND] Island sahnesinde "hepsi kurulu" deneme modu (Core/Playground.IsActive: FENER_PLAYGROUND ya da "-playground").
// Sahne ağ nesnesi (Prefabs/Gameplay/PlaygroundSystems.prefab, Editor/Build/PlaygroundBuild.cs); normal oyunda pasif (m_Active false, hiçbir şey yapmaz).
// SUNUCU (etkinse): bütün kurulumlar kurulu, sınırsız akçe (kasa ~99 999), kendiliğinden olay yok (EventDirector.Suppress), eğitim/ilk gece
// rehberi yok, gece kotası/ihtarı/şafağı yok (NightManager.PlaygroundNightTick), kulübenin doğu avlusunda yeniden doğan malzeme
// (yakıt varili, bidon, dal, odun). HERKES: F4 menüsü (IMGUI) → gece/gündüz, fırtına, sis, soğuk; olaylar (zorla yollar, yönetmeni atlar);
// kurulum arızaları; kurulumları kur/boşalt; ışınlanma. Komutlar herkesten kabul edilir (deneme sürümü).
using System.Collections.Generic;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Fener.UI;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fener.Gameplay
{
    public class PlaygroundDirector : NetworkBehaviour
    {
        public static PlaygroundDirector Instance { get; private set; }

        [Tooltip("Malzeme yeniden doğma denetimi (sn)")] [SerializeField] float refillInterval = 4f;
        [Tooltip("Malzeme yerinden bu kadar uzaklaşınca yenisi doğar (m)")] [SerializeField] float takenDistance = 2.5f;
        [Tooltip("Playground'un doğurduğu canlı malzeme tavanı (aşılırsa en eski, kimsenin yakınında olmayan silinir)")] [SerializeField] int maxLiveItems = 48;
        [Tooltip("Kasa bu değerin altına inince yeniden doldurulur")] [SerializeField] int moneyFloor = 50000;
        [SerializeField] int moneyTop = 99999;

        enum Cmd : byte
        {
            NightToggle, StormToggle, FogToggle, ColdToggle,
            Breakdown, Rockfall, FogWave, StrikeTree, StrikeLighthouse, RogueWave,
            GenClog, PipeLoose, CraneFray, OilLow, HornSpring, HearthLow,
            CompleteAll, EmptyAll, RefillNow, Teleport,
            EclipseToggle, SosRing, SosAnswer, // [M5] Kör Gece
            FinaleFlagship, FinaleAct1, FinaleAct2, FinaleAct3, // [M6] Büyük Final
        }

        enum Supply { Barrel, Can, Branch, Log }

        // kulübe (0,-70) doğu avlusu (eğitim avlusu; playground'da eğitim kapalı)
        static readonly (Supply kind, Vector2 xz)[] SupplySpots =
        {
            (Supply.Barrel, new Vector2(9.4f, -68.6f)), (Supply.Barrel, new Vector2(10.2f, -70.2f)),
            (Supply.Can, new Vector2(7.6f, -67.0f)), (Supply.Can, new Vector2(8.4f, -66.5f)), (Supply.Can, new Vector2(9.2f, -67.1f)),
            (Supply.Branch, new Vector2(6.6f, -72.7f)), (Supply.Branch, new Vector2(7.3f, -73.3f)), (Supply.Branch, new Vector2(8.0f, -72.9f)),
            (Supply.Log, new Vector2(8.8f, -72.6f)), (Supply.Log, new Vector2(9.6f, -72.0f)),
        };

        readonly NetworkVariable<bool> m_Active = new NetworkVariable<bool>(false);
        readonly NetworkVariable<bool> m_ColdOn = new NetworkVariable<bool>(true);

        // sunucu
        bool m_Setup, m_NightKick;
        float m_RefillT, m_MoneyT;
        readonly NetworkObject[] m_SlotItems = new NetworkObject[SupplySpots.Length];
        readonly List<NetworkObject> m_Live = new List<NetworkObject>();

        // istemci (menü)
        bool m_Open;
        Vector2 m_Scroll;
        GUIStyle m_Box, m_Btn, m_Head, m_Label;

        public static bool Active => Instance != null && Instance.IsSpawned && Instance.m_Active.Value;

        // ---------------------------------------------------------------- yaşam döngüsü
        void Awake() { Instance = this; }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
            {
                m_Active.Value = Playground.IsActive;
                if (m_Active.Value)
                {
                    EventDirector.Suppress = true;
                    Debug.Log("[FENER] Playground modu AÇIK (olay yönetmeni susturuldu, kurulumlar kurulacak)");
                }
            }
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer && m_Active.Value) EventDirector.Suppress = false;
            SetOpen(false);
        }

        public override void OnDestroy()
        {
            SetOpen(false);
            if (Instance == this) { Instance = null; EventDirector.Suppress = false; }
            base.OnDestroy();
        }

        void Update()
        {
            if (!IsSpawned || !m_Active.Value) return;
            if (IsServer) ServerUpdate(Time.deltaTime);

            // soğuk kapalı: yerel soğuk sıfırda tutulur (bayılma yok)
            if (!m_ColdOn.Value) PlayerCold.DebugSetLocal(0f);

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f4Key.wasPressedThisFrame) { SetOpen(!m_Open); UISound.Click(); }
                else if (m_Open && kb.escapeKey.wasPressedThisFrame) SetOpen(false);
            }
        }

        void SetOpen(bool open)
        {
            if (m_Open == open) return;
            m_Open = open;
            if (open) InputBlocker.Add(this); else InputBlocker.Remove(this);
        }

        // ---------------------------------------------------------------- sunucu
        void ServerUpdate(float dt)
        {
            var nm = NightManager.Instance;
            var sm = StationManager.Instance;
            if (!m_Setup)
            {
                if (nm == null || !nm.IsSpawned || sm == null || !sm.IsSpawned) return;
                m_Setup = true;
                CompleteAllServer();
                m_RefillT = 0.5f;
            }
            // [v0.15.1] gece-yalnız kurulumlar (jeneratör, boru akışı, fişek sandığı) baştan çalışsın: kulübe evresinde açılırsa geceyi başlat
            if (!m_NightKick && nm.Phase == GamePhase.Hub) { m_NightKick = true; if (nm.StartNightServer(true)) Debug.Log("[FENER] Playground: gece kendiliğinden başlatıldı"); }

            m_MoneyT -= dt;
            if (m_MoneyT <= 0f)
            {
                m_MoneyT = 2f;
                if (nm != null && nm.TeamMoney < moneyFloor) nm.DebugAddMoneyServer(moneyTop - nm.TeamMoney);
            }

            m_RefillT -= dt;
            if (m_RefillT <= 0f) { m_RefillT = refillInterval; RefillServer(); }
        }

        void CompleteAllServer()
        {
            var sm = StationManager.Instance;
            if (sm == null) return;
            int n = 0;
            foreach (var inst in sm.Installations)
                if (inst != null && !inst.IsComplete) { inst.SetAllServer(true); n++; }
            if (TowerCrane.Instance != null) TowerCrane.Instance.DebugSetFrayServer(TowerCrane.Fray.Ok);
            if (PipelineBreak.Instance != null) PipelineBreak.Instance.DebugSetServer(PipelineBreak.Phase.None);
            if (Oiler.Instance != null) Oiler.Instance.SetOilServer(1f);
            // [v0.15.1] işletme durumu da hazır: jeneratör deposu dolu (durmuş, ip çekilince çalışır), oto düdük kurulu, fişek sandığı dolu,
            // boru hattı deposu dolu (akış görünür), mancınık/zipline/ray arabası takılı kalmış binici/yük temizlenir
            if (Generator.Instance != null && !Generator.Instance.IsRunning) Generator.Instance.DebugSetServer(Generator.GenState.Off, 1f);
            if (AutoFogHorn.Instance != null) AutoFogHorn.Instance.DebugSetTensionServer(1f);
            if (FlareRamp.Instance != null) FlareRamp.Instance.DebugRefillServer();
            if (FuelDepot.Instance != null) FuelDepot.Instance.DebugSetLevelServer(1f);
            var bc = BarrelCatapult.Instance;
            if (bc != null && !bc.IsFiring) { if (bc.HasRider) bc.ClearRiderServer("playground onar"); if (bc.IsLoaded) bc.UnloadServer(); }
            Debug.Log($"[FENER] Playground: {n} kurulum tamamlandı (toplam {sm.InstallationCount}, hepsi kurulu: {sm.CompletedCount == sm.InstallationCount})");
        }

        /// <summary>[v0.15.1] Kurulumun KULLANILDIĞI yer (ışınlanma): mancınık sepetinin yanı, zipline tepesi; diğerleri ilk nokta.</summary>
        static bool UseSpot(Installation inst, out Vector3 pos, out Vector3 look)
        {
            pos = look = Vector3.zero;
            if (inst == null) return false;
            if (inst.Id == StationCatalog.Catapult && BarrelCatapult.Instance != null)
            { pos = BarrelCatapult.Instance.UnboardPosition; look = BarrelCatapult.Instance.SeatPosition; return true; }
            if (inst.Id == StationCatalog.Zipline && Zipline.Instance != null)
            {
                Vector3 f = Flat(Zipline.TangentAt(0.05f));
                pos = Zipline.Instance.TopBoardPos - f * 0.6f; look = Zipline.Instance.TopBoardPos + Vector3.up * 1.6f + f; return true;
            }
            return false;
        }

        void EmptyAllServer()
        {
            var sm = StationManager.Instance;
            if (sm == null) return;
            sm.DebugResetServer();
            foreach (var inst in sm.Installations) if (inst != null) sm.DebugSpawnMissingPartsServer(inst.Id);
        }

        GameObject PrefabFor(Supply s)
        {
            var pf = SpawnDirector.Instance != null ? SpawnDirector.Instance.Prefabs : null;
            if (pf == null) return null;
            switch (s)
            {
                case Supply.Barrel: return pf.fuelBarrel != null ? pf.fuelBarrel : pf.fuelCan;
                case Supply.Can: return pf.fuelCan;
                case Supply.Branch: return pf.branch;
                default: return pf.firewoodLog != null ? pf.firewoodLog : pf.branch;
            }
        }

        static Vector3 GroundAt(Vector2 xz)
        {
            var from = new Vector3(xz.x, 60f, xz.y);
            if (Physics.Raycast(from, Vector3.down, out var hit, 120f, Layers.GroundMask, QueryTriggerInteraction.Ignore)) return hit.point;
            return new Vector3(xz.x, 2f, xz.y);
        }

        void RefillServer()
        {
            m_Live.RemoveAll(no => no == null || !no.IsSpawned);
            for (int i = 0; i < SupplySpots.Length; i++)
            {
                var cur = m_SlotItems[i];
                Vector3 spot = GroundAt(SupplySpots[i].xz);
                if (cur != null && cur.IsSpawned && Vector3.Distance(cur.transform.position, spot) < takenDistance) continue;
                var prefab = PrefabFor(SupplySpots[i].kind);
                if (prefab == null) continue;
                var no = SpawnDirector.SpawnNetworkPrefab(prefab, spot + Vector3.up * 0.35f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                m_SlotItems[i] = no;
                if (no != null) m_Live.Add(no);
            }
            // tavan: en eski, tutulmayan ve kimsenin yakınında olmayan malzemeyi sil
            for (int k = 0; m_Live.Count > maxLiveItems && k < m_Live.Count; )
            {
                var no = m_Live[k];
                var g = no != null ? no.GetComponent<Grabbable>() : null;
                bool slot = System.Array.IndexOf(m_SlotItems, no) >= 0;
                if (no == null || slot || (g != null && g.IsHeld) || NearAnyPlayer(no.transform.position, 4f)) { k++; continue; }
                try { no.Despawn(true); } catch (System.Exception e) { Debug.LogWarning("[FENER] Playground malzeme silme: " + e.Message); }
                m_Live.RemoveAt(k);
            }
        }

        static bool NearAnyPlayer(Vector3 p, float r)
        {
            foreach (var pc in PlayerController.All) if (pc != null && (pc.transform.position - p).sqrMagnitude < r * r) return true;
            return false;
        }

        bool EnsureNightServer()
        {
            var nm = NightManager.Instance;
            if (nm == null) return false;
            if (nm.Phase == GamePhase.Night) return true;
            return nm.Phase == GamePhase.Hub && nm.StartNightServer(true);
        }

        void ToastServer(string text) { var nm = NightManager.Instance; if (nm != null) nm.BroadcastToast(text, ToastKind.Info); }

        [Rpc(SendTo.Server)]
        void CmdRpc(byte cmd, int arg, RpcParams rp = default)
        {
            if (!m_Active.Value) return;
            ulong sender = rp.Receive.SenderClientId;
            var nm = NightManager.Instance;
            var who = PlayerController.Get(sender);
            string name = who != null ? who.Nickname : "?";
            switch ((Cmd)cmd)
            {
                case Cmd.NightToggle:
                    if (nm == null) break;
                    if (nm.Phase == GamePhase.Night) nm.PlaygroundDayServer();
                    else if (nm.Phase == GamePhase.Hub) nm.StartNightServer(true);
                    else nm.ContinueFromResultsServer();
                    break;
                case Cmd.StormToggle:
                    if (StormManager.Instance == null || !EnsureNightServer()) break;
                    { bool on = !StormManager.IsStormy; StormManager.Instance.DebugForceStormServer(on, on ? 0.85f : -1f); ToastServer("Playground: fırtına " + (on ? "AÇIK" : "KAPALI") + " (" + name + ")"); }
                    break;
                case Cmd.FogToggle:
                    if (FogManager.Instance == null || !EnsureNightServer()) break;
                    { bool on = !FogManager.IsFoggy; FogManager.Instance.DebugForceFogServer(on); ToastServer("Playground: sis " + (on ? "AÇIK" : "KAPALI") + " (" + name + ")"); }
                    break;
                case Cmd.ColdToggle:
                    m_ColdOn.Value = !m_ColdOn.Value;
                    ToastServer("Playground: soğuk " + (m_ColdOn.Value ? "AÇIK (fırtınada / denizde üşürsünüz)" : "KAPALI") + " (" + name + ")");
                    break;
                case Cmd.Breakdown:
                    if (BreakdownDirector.Instance != null && EnsureNightServer()) BreakdownDirector.Instance.TriggerRandomServer();
                    break;
                case Cmd.Rockfall:
                    if (Rockfall.Instance != null && EnsureNightServer()) Rockfall.Instance.TriggerServer(false);
                    break;
                case Cmd.FogWave:
                    if (FogManager.Instance != null && EnsureNightServer()) FogManager.Instance.DebugStartWaveServer(false);
                    break;
                case Cmd.StrikeTree:
                case Cmd.StrikeLighthouse:
                    if (StormManager.Instance != null && EnsureNightServer()) StormManager.Instance.DebugStrikeServer((Cmd)cmd == Cmd.StrikeLighthouse);
                    break;
                case Cmd.RogueWave:
                    if (RogueWave.Instance != null && EnsureNightServer()) RogueWave.Instance.WarnServer(Random.Range(0f, 360f));
                    break;
                case Cmd.GenClog:
                    if (Generator.Instance != null && EnsureNightServer()) Generator.Instance.DebugSetServer(Generator.GenState.Sputter, 1f);
                    break;
                case Cmd.PipeLoose:
                    if (PipelineBreak.Instance != null && EnsureNightServer()) PipelineBreak.Instance.DebugSetServer(PipelineBreak.Phase.Loose, Random.Range(0, 3));
                    break;
                case Cmd.CraneFray:
                    if (TowerCrane.Instance != null) TowerCrane.Instance.DebugSetFrayServer(TowerCrane.Fray.Frayed);
                    break;
                case Cmd.OilLow:
                    if (Oiler.Instance != null) Oiler.Instance.SetOilServer(0.2f);
                    break;
                case Cmd.HornSpring:
                    if (AutoFogHorn.Instance != null) AutoFogHorn.Instance.DebugSetTensionServer(0.15f);
                    break;
                case Cmd.HearthLow:
                    if (Hearth.Instance != null && EnsureNightServer()) Hearth.Instance.DebugSetLevelServer(0.15f);
                    break;
                case Cmd.EclipseToggle: // [M5]
                    if (EclipseManager.Instance == null || !EnsureNightServer()) break;
                    EclipseManager.Instance.DebugToggleServer();
                    ToastServer("Playground: tutulma değişti (" + name + ")");
                    break;
                case Cmd.SosRing:
                    if (SosDirector.Instance != null && EnsureNightServer()) SosDirector.Instance.DebugRingServer();
                    break;
                case Cmd.SosAnswer:
                    if (SosDirector.Instance != null && EnsureNightServer()) SosDirector.Instance.DebugAnswerServer();
                    break;
                case Cmd.FinaleFlagship: // [M6]
                    if (ShipManager.Instance != null && EnsureNightServer() && ShipManager.Instance.SpawnFlagshipServer(120f) != null) ToastServer("Playground: amiral gemisi 2 dk sonra kayalıkta (" + name + ")");
                    break;
                case Cmd.FinaleAct1:
                case Cmd.FinaleAct2:
                case Cmd.FinaleAct3:
                    if (FinaleDirector.Instance == null || !EnsureNightServer()) break;
                    {
                        int act = (Cmd)cmd == Cmd.FinaleAct1 ? 0 : (Cmd)cmd == Cmd.FinaleAct2 ? 1 : 2;
                        bool ok = FinaleDirector.Instance.ForceActServer(act);
                        ToastServer("Playground: final perdesi " + (act + 1) + (ok ? " başladı" : " başlamadı (zaten sis/fırtına var ya da sistem yok)") + " (" + name + ")");
                    }
                    break;
                case Cmd.CompleteAll: CompleteAllServer(); EnsureNightServer(); ToastServer("Playground: bütün kurulumlar kurulu + onarıldı (" + name + ")"); break;
                case Cmd.EmptyAll: EmptyAllServer(); ToastServer("Playground: kurulumlar boşaltıldı, parça sandıkları ambarın önünde (" + name + ")"); break;
                case Cmd.RefillNow: RefillServer(); break;
                case Cmd.Teleport:
                    if (who == null) break;
                    {
                        var smT = StationManager.Instance;
                        var instT = smT != null && arg >= 2 && arg - 2 < smT.InstallationCount ? smT.Installations[arg - 2] : null;
                        if (UseSpot(instT, out var up, out var ul)) { who.TeleportServer(up, Quaternion.LookRotation(Flat(ul - up))); break; } // [v0.15.1]
                    }
                    if (TryTeleportTarget(arg, out var pos)) who.TeleportServer(pos, Quaternion.LookRotation(Flat(TargetCenter(arg) - pos)));
                    break;
            }
            Debug.Log($"[FENER] Playground komutu: {(Cmd)cmd} ({arg}) ← {name}");
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 0.001f ? v.normalized : Vector3.forward; }

        // ---------------------------------------------------------------- ışınlanma hedefleri (0 kulübe, 1 kamp ateşi, 2.. kurulumlar)
        static int TargetCount { get { var sm = StationManager.Instance; return 2 + (sm != null ? sm.InstallationCount : 0); } }

        static string TargetName(int i)
        {
            if (i == 0) return "Kulübe";
            if (i == 1) return "Kamp ateşi";
            var sm = StationManager.Instance;
            var inst = sm != null && i - 2 < sm.InstallationCount ? sm.Installations[i - 2] : null;
            return inst != null ? StationCatalog.Name(inst.Id) : "?";
        }

        static Vector3 TargetCenter(int i)
        {
            if (i == 0) { var nm = NightManager.Instance; var l = nm != null ? nm.GetPlayerSpawns() : null; return l != null && l.Count > 0 ? l[0] : Vector3.zero; }
            if (i == 1) return StationAnchors.Campfire;
            var sm = StationManager.Instance;
            var inst = sm != null && i - 2 >= 0 && i - 2 < sm.InstallationCount ? sm.Installations[i - 2] : null;
            if (inst == null) return Vector3.zero;
            foreach (var p in inst.Points) if (p != null) return p.Center;
            return inst.transform.position;
        }

        static bool TryTeleportTarget(int i, out Vector3 pos)
        {
            pos = Vector3.zero;
            if (i < 0 || i >= TargetCount) return false;
            Vector3 c = TargetCenter(i);
            if (i == 0) { pos = c; return true; } // oyuncu doğum noktası zaten güvenli
            for (int k = 0; k < 12; k++)
            {
                float r = k < 8 ? 2.6f : 4.2f;
                float a = (k * 45f + (k >= 8 ? 22.5f : 0f)) * Mathf.Deg2Rad;
                Vector3 probe = c + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * r;
                if (!Physics.Raycast(probe + Vector3.up * 6f, Vector3.down, out var hit, 12f, Layers.GroundMask, QueryTriggerInteraction.Ignore)) continue;
                if (Mathf.Abs(hit.point.y - c.y) > 2.5f) continue;
                Vector3 feet = hit.point + Vector3.up * 0.05f;
                if (Physics.CheckCapsule(feet + Vector3.up * 0.45f, feet + Vector3.up * 1.6f, 0.35f, Layers.OcclusionMask, QueryTriggerInteraction.Ignore)) continue;
                pos = feet; return true;
            }
            pos = c + Vector3.up * 1.0f;
            return true;
        }

        // ---------------------------------------------------------------- istemci menüsü (F4)
        void Send(Cmd c, int arg = 0) { if (IsSpawned) CmdRpc((byte)c, arg); UISound.Click(); }

        void EnsureStyles()
        {
            if (m_Btn != null) return;
            m_Box = new GUIStyle(GUI.skin.box) { padding = new RectOffset(12, 12, 10, 10) };
            m_Btn = new GUIStyle(GUI.skin.button) { fontSize = 15, fixedHeight = 30 };
            m_Head = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold };
            m_Label = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
        }

        void OnGUI()
        {
            if (!IsSpawned || !m_Active.Value) return;
            EnsureStyles();
            if (!m_Open)
            {
                if (UIPrefs.HideHud) return;
                GUI.Label(new Rect(16f, Screen.height - 34f, 420f, 26f), "PLAYGROUND " + Playground.Version + "  ·  F4: deneme menüsü", m_Label);
                return;
            }

            float w = 460f, h = Mathf.Min(Screen.height - 40f, 900f);
            GUILayout.BeginArea(new Rect(20f, 20f, w, h), m_Box);
            m_Scroll = GUILayout.BeginScrollView(m_Scroll);
            var nm = NightManager.Instance;
            bool night = nm != null && nm.IsNight;
            GUILayout.Label("PLAYGROUND " + Playground.Version + "  (F4 / Esc kapat)", m_Head);
            GUILayout.Label($"Evre: {(night ? "GECE" : nm != null && nm.Phase == GamePhase.Hub ? "GÜNDÜZ" : nm != null ? nm.Phase.ToString() : "?")}   Fırtına: {OnOff(StormManager.IsStormy)}   Sis: {OnOff(FogManager.IsFoggy)}   Soğuk: {OnOff(m_ColdOn.Value)}   Tutulma: %{Mathf.RoundToInt(EclipseManager.Amount * 100f)}   SOS: {(SosDirector.Instance != null ? SosDirector.Instance.Phase.ToString() : "-")}", m_Label);
            GUILayout.Label("Kota / ihtar / şafak yok, akçe sınırsız, kendiliğinden olay yok. Olay düğmeleri gerekirse geceyi açar.", m_Label);

            GUILayout.Space(6f);
            GUILayout.Label("Ortam", m_Head);
            Row(("Gece / Gündüz", Cmd.NightToggle), ("Fırtına aç/kapa", Cmd.StormToggle));
            Row(("Sis aç/kapa", Cmd.FogToggle), ("Soğuk aç/kapa", Cmd.ColdToggle));
            Row(("Tutulma aç/kapa", Cmd.EclipseToggle), ("SOS tetikle (telsiz çalar)", Cmd.SosRing)); // [M5] Kör Gece
            if (GUILayout.Button("SOS: enkazı hemen aç (telsizi atla)", m_Btn)) Send(Cmd.SosAnswer);
            Row(("Amiral gemisini çağır", Cmd.FinaleFlagship), ("Final perdesi 1: dev dalgalar", Cmd.FinaleAct1)); // [M6] Büyük Final
            Row(("Final perdesi 2: sis", Cmd.FinaleAct2), ("Final perdesi 3: fırtına", Cmd.FinaleAct3));

            GUILayout.Space(6f);
            GUILayout.Label("Olaylar", m_Head);
            Row(("Rastgele arıza", Cmd.Breakdown), ("Kaya düşmesi", Cmd.Rockfall));
            Row(("Sis dalgası", Cmd.FogWave), ("Dev dalga", Cmd.RogueWave));
            Row(("Şimşek: ağaç", Cmd.StrikeTree), ("Şimşek: fener", Cmd.StrikeLighthouse));

            GUILayout.Space(6f);
            GUILayout.Label("Kurulum arızaları", m_Head);
            Row(("Jeneratör teklesin", Cmd.GenClog), ("Boru eklemi gevşesin", Cmd.PipeLoose));
            Row(("Vinç halatı yıpransın", Cmd.CraneFray), ("Yağlayıcı azalsın", Cmd.OilLow));
            Row(("Oto. düdük yayı boşalsın", Cmd.HornSpring), ("Şömine sönsün", Cmd.HearthLow));

            GUILayout.Space(6f);
            GUILayout.Label("Kurulumlar / malzeme", m_Head);
            Row(("Hepsini kur + onar", Cmd.CompleteAll), ("Boşalt + parça sandıkları", Cmd.EmptyAll));
            if (GUILayout.Button("Malzemeyi şimdi yenile (kulübe doğu avlusu)", m_Btn)) Send(Cmd.RefillNow);

            GUILayout.Space(6f);
            GUILayout.Label("Işınlan", m_Head);
            int n = TargetCount;
            for (int i = 0; i < n; i += 2)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(TargetName(i), m_Btn)) { Send(Cmd.Teleport, i); SetOpen(false); }
                if (i + 1 < n && GUILayout.Button(TargetName(i + 1), m_Btn)) { Send(Cmd.Teleport, i + 1); SetOpen(false); }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        static string OnOff(bool b) => b ? "AÇIK" : "kapalı";

        void Row((string label, Cmd cmd) a, (string label, Cmd cmd) b)
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(a.label, m_Btn)) Send(a.cmd);
            if (GUILayout.Button(b.label, m_Btn)) Send(b.cmd);
            GUILayout.EndHorizontal();
        }
    }
}
