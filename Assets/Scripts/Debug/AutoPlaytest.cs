// Otomatik oyun testi (sadece -autotest komut satırı argümanı ya da FENER_AUTOTEST=1 ortam değişkeniyle açılır; normal oyunda hiçbir şey yapmaz).
// Yerel oyuncuyu sanal klavyeyle gerçek girdi yolundan yürütür: vardiya çanı, kapıdan çıkış, yakıt bidonu taşıma ve dökme, fener merdiveni,
// ekran görüntüleri (tools/screens/play_*.png) ve Player.log'a "[FENER] AutoPlaytest ..." satırları yazar, sonra oyunu kapatır.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Fener.Core;
using Fener.Gameplay;
using Fener.Items;
using Fener.Network;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;

namespace Fener.DebugTools
{
    public partial class AutoPlaytest : MonoBehaviour
    {
        public static bool IsActive { get; private set; }
        public static bool IsFinished { get; private set; }
        public static readonly List<string> Failures = new List<string>();
        public static int ErrorCount { get; private set; }
        static readonly List<string> s_Errors = new List<string>();

        Keyboard m_Kb;
        // m_Mouse: aşağıda (ClickLeft)
        readonly HashSet<Key> m_Down = new HashSet<Key>();
        string m_Role = "?";
        int m_Shot;
        float m_T0;
        string m_ScreenDir;
        int m_ExpectedPlayers = 1;
        float m_TimeLimit = 300f;
        // [QA] Tam döngü testi (-autotest-full), hızlı şafak (-autotest-fastnight), senaryo (-autotest-scenario disconnect)
        bool m_Full, m_FastNight;
        string m_Scenario = "";
        // [4P QA] ek oyuncu rolü (-autotest-role extra, -autotest-extra 1|2)
        bool m_Extra;
        int m_ExtraIndex = 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            bool on = FenerUtil.HasArg("-autotest") || Environment.GetEnvironmentVariable("FENER_AUTOTEST") == "1";
            if (!on || IsActive) return;
            IsActive = true; IsFinished = false; Failures.Clear(); s_Errors.Clear(); ErrorCount = 0;
            var go = new GameObject("[AutoPlaytest]");
            DontDestroyOnLoad(go);
            go.AddComponent<AutoPlaytest>();
        }

        void Awake()
        {
            Application.logMessageReceivedThreaded += OnLog;
            m_T0 = Time.realtimeSinceStartup;
            m_ScreenDir = FenerUtil.GetArg("-screendir");
            if (string.IsNullOrEmpty(m_ScreenDir)) m_ScreenDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../tools/screens"));
            Directory.CreateDirectory(m_ScreenDir);
            var lim = FenerUtil.GetArg("-autotest-time");
            if (!string.IsNullOrEmpty(lim) && float.TryParse(lim, out var l)) m_TimeLimit = l;
            var ep = FenerUtil.GetArg("-autotest-players");
            if (!string.IsNullOrEmpty(ep) && int.TryParse(ep, out var e)) m_ExpectedPlayers = e;
            else m_ExpectedPlayers = FenerUtil.HasArg("-autohost") || FenerUtil.HasArg("-autojoin") ? 2 : 1;
            m_Full = FenerUtil.HasArg("-autotest-full");
            PlayerController.BonkEnabled = false; // [LEFTOVERS] botlar engellerin kenarından koşarken sersemlemesin (canlıda açık)
            m_FastNight = FenerUtil.HasArg("-autotest-fastnight");
            m_Scenario = (FenerUtil.GetArg("-autotest-scenario") ?? "").ToLowerInvariant();
            // [4P QA] "-autotest-role extra": 3./4. oyuncu (FullExtra, AutoPlaytestExtra.cs); "-autotest-extra N" sıra no (1/2)
            m_Extra = (FenerUtil.GetArg("-autotest-role") ?? "").ToLowerInvariant() == "extra";
            var xi = FenerUtil.GetArg("-autotest-extra");
            m_ExtraIndex = !string.IsNullOrEmpty(xi) && int.TryParse(xi, out var xn) ? Mathf.Clamp(xn, 1, 2) : 1;
            // Pencere odakta olmasa da sanal klavye çalışsın (sadece testte)
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            m_Kb = InputSystem.AddDevice<Keyboard>("AutoPlaytestKeyboard");
            m_Kb.MakeCurrent();
            m_Mouse = InputSystem.AddDevice<Mouse>("AutoPlaytestMouse"); // [TELGRAF+OMUZ] sanal sol tık (omuz)
            m_Mouse.MakeCurrent();
            // [QA] Arka planda (IgnoreFocus) gerçek klavye/fare tuşları iki kopyaya birden gidiyordu (test sırasında beklenmedik Esc/hareket):
            // test boyunca gerçek klavye ve fareyi kapat. (Sadece -autotest'te.)
            if (!Application.isEditor)
                foreach (var dev in InputSystem.devices.ToArray())
                    if (dev != m_Kb && dev != m_Mouse && (dev is Keyboard || dev is Mouse)) { InputSystem.DisableDevice(dev); Debug.Log("[FENER] AutoPlaytest: gerçek cihaz kapatıldı: " + dev.name); }
            Log($"başladı (beklenen oyuncu {m_ExpectedPlayers}, süre sınırı {m_TimeLimit:F0} sn, ekran klasörü {m_ScreenDir})");
        }

        void OnDestroy()
        {
            Application.logMessageReceivedThreaded -= OnLog;
            if (m_Kb != null && m_Kb.added) InputSystem.RemoveDevice(m_Kb);
            if (m_Mouse != null && m_Mouse.added) InputSystem.RemoveDevice(m_Mouse);
        }

        Mouse m_Mouse;
        /// <summary>[TELGRAF+OMUZ] Sanal sol tık (bas-bırak), mevcut klavye durumunu bozmadan.</summary>
        IEnumerator ClickLeft()
        {
            if (m_Mouse == null) yield break;
            if (Mouse.current != m_Mouse) m_Mouse.MakeCurrent();
            InputSystem.QueueStateEvent(m_Mouse, new MouseState().WithButton(MouseButton.Left, true));
            yield return null; yield return null;
            InputSystem.QueueStateEvent(m_Mouse, new MouseState().WithButton(MouseButton.Left, false));
            yield return null;
        }

        static void OnLog(string msg, string stack, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
            if (msg.Contains("[FENER] AutoPlaytest")) return;
            lock (s_Errors)
            {
                ErrorCount++;
                if (s_Errors.Count < 20) s_Errors.Add($"{type}: {msg.Split('\n')[0]}");
            }
        }

        void Log(string s) => Debug.Log($"[FENER] AutoPlaytest [{m_Role}] t={Time.realtimeSinceStartup - m_T0:F1} {s}");
        void Fail(string s) { Failures.Add(s); Debug.LogWarning($"[FENER] AutoPlaytest [{m_Role}] FAIL: {s}"); }
        float Elapsed => Time.realtimeSinceStartup - m_T0;

        // ================================================================== girdi
        void SetKeys(params Key[] keys)
        {
            m_Down.Clear();
            foreach (var k in keys) m_Down.Add(k);
            PushState();
        }

        void PushState()
        {
            if (m_Kb == null) return;
            var arr = new Key[m_Down.Count]; m_Down.CopyTo(arr);
            InputSystem.QueueStateEvent(m_Kb, new KeyboardState(arr));
            if (Keyboard.current != m_Kb) m_Kb.MakeCurrent();
        }

        IEnumerator Tap(Key k)
        {
            m_Down.Add(k); PushState();
            yield return null; yield return null;
            m_Down.Remove(k); PushState();
            yield return null; yield return null;
        }

        void Release() => SetKeys();

        static PlayerController Me => PlayerController.Local;

        void Look(Vector3 target)
        {
            var me = Me; if (me == null || me.Look == null) return;
            Vector3 eye = me.Look.LookOrigin;
            Vector3 d = target - eye;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            me.Look.SetYaw(yaw);
            me.Look.SetPitch(pitch);
        }

        /// <summary>Hedefe gerçek hareket girdisiyle yürür (takılırsa zıplar/yana kayar).</summary>
        IEnumerator WalkTo(Vector3 target, float stop = 0.8f, float timeout = 30f, bool sprint = false, string label = null)
        {
            float t = 0f, check = 0f; Vector3 last = Me != null ? Me.transform.position : Vector3.zero;
            int unstick = 0;
            while (t < timeout && Me != null)
            {
                Vector3 p = Me.transform.position;
                Vector3 d = target - p; d.y = 0f;
                if (d.magnitude <= stop) break;
                Me.Look.SetYaw(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
                Me.Look.SetPitch(8f);
                bool run = sprint && Me.Stamina01 > 0.15f;
                if (unstick > 0) { unstick--; SetKeys(Key.W, (t % 2f) < 1f ? Key.A : Key.D, Key.Space); }
                else if (run) SetKeys(Key.W, Key.LeftShift); else SetKeys(Key.W);
                check += Time.deltaTime; t += Time.deltaTime;
                if (check > 1.0f)
                {
                    if ((p - last).magnitude < 0.35f) unstick = 25;
                    last = p; check = 0f;
                }
                yield return null;
            }
            Release();
            float dist = Me != null ? Vector3.Distance(FenerUtil.Flat(Me.transform.position), FenerUtil.Flat(target)) : -1f;
            if (label != null) Log($"yürüyüş '{label}' bitti: kalan {dist:F1} m, {t:F1} sn, konum {Me?.transform.position} (klavye={Keyboard.current?.name}, hareket={GameInput.Move})");
            yield return null;
        }

        IEnumerator WalkPath(IList<Vector3> pts, float stop, bool sprint, string label, float perPointTimeout = 25f)
        {
            for (int i = 0; i < pts.Count; i++) yield return WalkTo(pts[i], i == pts.Count - 1 ? stop : 1.6f, perPointTimeout, sprint);
            Log($"yol '{label}' bitti → {Me?.transform.position}");
        }

        /// <summary>NavMesh üzerinden yol bulup köşe köşe yürür (NavMesh yoksa düz yürür).</summary>
        IEnumerator Go(Vector3 target, float stop, float timeout, bool sprint, string label)
        {
            float start = Time.time;
            var path = new UnityEngine.AI.NavMeshPath();
            bool ok = Me != null
                && UnityEngine.AI.NavMesh.SamplePosition(Me.transform.position, out var a, 2.5f, UnityEngine.AI.NavMesh.AllAreas)
                && UnityEngine.AI.NavMesh.SamplePosition(target, out var b, 4f, UnityEngine.AI.NavMesh.AllAreas)
                && UnityEngine.AI.NavMesh.CalculatePath(a.position, b.position, UnityEngine.AI.NavMesh.AllAreas, path)
                && path.status != UnityEngine.AI.NavMeshPathStatus.PathInvalid && path.corners.Length > 0;
            if (!ok) { Log($"'{label}': NavMesh yolu yok, düz yürünüyor"); yield return WalkTo(target, stop, timeout, sprint, label); yield break; }
            var corners = path.corners;
            for (int i = 1; i < corners.Length && Time.time - start < timeout; i++)
            {
                bool last = i == corners.Length - 1;
                yield return WalkTo(last ? target : corners[i], last ? stop : 0.7f, Mathf.Max(3f, timeout - (Time.time - start)), sprint);
            }
            float dist = Me != null ? Vector3.Distance(FenerUtil.Flat(Me.transform.position), FenerUtil.Flat(target)) : -1f;
            if (label != null) Log($"yürüyüş '{label}' (NavMesh {corners.Length} köşe, {path.status}) bitti: kalan {dist:F1} m, {Time.time - start:F1} sn, konum {Me?.transform.position}");
        }

        // ================================================================== ekran görüntüsü
        IEnumerator Shot(string label)
        {
            // Batch modda WaitForEndOfFrame hiç dönmez
            if (Application.isBatchMode) yield return null; else yield return new WaitForEndOfFrame();
            string file = Path.Combine(m_ScreenDir, $"play_{m_Role}_{m_Shot++:00}_{label}.png");
            try
            {
                if (Application.isEditor) RenderCameraTo(file);
                else ScreenCapture.CaptureScreenshot(file);
                Log($"ekran görüntüsü: {file}");
            }
            catch (Exception e) { Fail("ekran görüntüsü alınamadı: " + e.Message); }
            yield return null;
        }

        static void RenderCameraTo(string file)
        {
            var cam = Me != null && Me.Look != null && Me.Look.Camera != null && Me.Look.Camera.enabled ? Me.Look.Camera : Camera.main;
            if (cam == null) return;
            const int W = 1280, H = 720;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 2 };
            var prevTarget = cam.targetTexture;
            cam.targetTexture = rt;
            var req = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req); else cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
            RenderTexture.active = prev; cam.targetTexture = prevTarget;
            File.WriteAllBytes(file, tex.EncodeToPNG());
            Destroy(tex); rt.Release(); Destroy(rt);
        }

        // ================================================================== durum günlüğü
        string PlayersText()
        {
            var sb = new StringBuilder();
            foreach (var p in PlayerController.All)
                if (p != null) sb.Append($"{p.Nickname}(id{p.OwnerClientId}{(p.IsGhost ? ",hayalet" : "")} renk{p.ColorIndex} şapka{p.HatIndex} @{p.transform.position.ToString("F0")}) ");
            return sb.ToString();
        }

        IEnumerator StatusLoop()
        {
            while (!IsFinished)
            {
                var nm = NightManager.Instance;
                Log($"durum: oyuncular={PlayerController.All.Count} [{PlayersText()}] evre={(nm != null ? nm.Phase.ToString() : "-")} yakıt={(nm != null ? nm.Fuel.ToString("F1") : "-")} kazanç={(nm != null ? nm.NightEarnings : 0)} hata={ErrorCount}");
                yield return new WaitForSecondsRealtime(10f);
            }
        }

        // ================================================================== senaryo
        IEnumerator Start()
        {
            // Yerel oyuncu
            float t = 0f;
            while ((Me == null || NightManager.Instance == null || !Me.IsSpawned) && t < 90f) { t += Time.unscaledDeltaTime; yield return null; }
            var nmgr = NetworkManager.Singleton;
            m_Role = nmgr != null && nmgr.IsServer ? (ConnectionManager.Instance != null && ConnectionManager.Instance.IsSolo ? "solo" : "host") : (m_Extra ? "extra" + m_ExtraIndex : "client");
            if (nmgr != null && nmgr.IsServer) m_Extra = false; // ek rol yalnız istemcide anlamlı
            if (Me == null) { Fail("yerel oyuncu 90 sn içinde doğmadı"); yield return Finish(); yield break; }
            Log($"oyuncu doğdu: {Me.Nickname} @ {Me.transform.position} sahne={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
            var sb = new StringBuilder();
            foreach (var mc in FindObjectsByType<Fener.Audio.MusicController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                sb.Append(mc.transform.root.name).Append('/').Append(mc.name).Append(' ');
            Log($"ses: AudioManager={FindObjectsByType<Fener.Audio.AudioManager>(FindObjectsSortMode.None).Length} MusicController=[{sb}]");
            StartCoroutine(StatusLoop());
            StartCoroutine(Watchdog());
            yield return new WaitForSeconds(2.5f);
            yield return Shot("spawn");

            // Diğer oyuncuları bekle
            t = 0f;
            float joinWait = 45f + 15f * Mathf.Max(0, m_ExpectedPlayers - 2); // [4P QA] 4 kopya aynı PC'de daha geç yüklenir (2P: 45 sn, değişmedi)
            while (PlayerController.All.Count < m_ExpectedPlayers && t < joinWait && !(m_Scenario == "latejoin" && m_Role == "host")) { t += Time.deltaTime; yield return null; }
            Log($"PlayerController.All.Count = {PlayerController.All.Count} (beklenen {m_ExpectedPlayers}) → {PlayersText()}");
            if (PlayerController.All.Count < m_ExpectedPlayers && m_Scenario != "latejoin") Fail($"oyuncu sayısı {PlayerController.All.Count} < {m_ExpectedPlayers}");
            var other = OtherPlayer();
            if (other != null)
            {
                Look(other.transform.position + Vector3.up * 1.3f);
                yield return new WaitForSeconds(0.6f);
                yield return Shot("see_other");
            }

            StartCoroutine(UiGuard());
            if (m_Extra) yield return FullExtra(); // [4P QA] 3./4. oyuncu: ana host/istemci senaryosuna karışmadan (AutoPlaytestExtra.cs)
            else if (m_Scenario == "solocarry") yield return SoloCarryScenario(); // [SOLO] iki kişilik eşya tek kişi
            else if (m_Scenario == "playground") yield return PlaygroundScenario(); // [v0.15.1] Playground kurulumları (AutoPlaytestPlayground.cs)
            else if (m_Scenario == "disconnect" && m_Role != "solo") yield return m_Role == "client" ? DisconnectClient() : DisconnectHost();
            else if (m_Scenario == "latejoin" && m_Role != "solo") yield return m_Role == "client" ? LateJoinClient() : LateJoinHost();
            else if (m_Full && m_Role != "solo") yield return m_Role == "client" ? FullClient() : FullHost();
            else if (m_Role == "client") yield return ClientScenario();
            else yield return HostScenario();
            yield return Finish();
        }

        /// <summary>"Diğer oyuncu" = ana ortak. [4P QA] 3–4 oyuncuda ek istemciler (Gemici/Lostromo) karışmasın:
        /// host için ana istemci (en küçük istemci kimliği — ek istemciler ondan sonra bağlanır), istemci için host. 2P'de eskisiyle aynı.</summary>
        PlayerController OtherPlayer()
        {
            bool server = NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;
            PlayerController best = null;
            foreach (var p in PlayerController.All)
            {
                if (p == null || p == Me) continue;
                if (!server && p.OwnerClientId == NetworkManager.ServerClientId) return p;
                if (best == null || p.OwnerClientId < best.OwnerClientId) best = p;
            }
            return best;
        }

        IEnumerator RingShiftBell()
        {
            var bell = ShiftBell.Instance;
            if (bell == null) { Fail("ShiftBell yok"); yield break; }
            Vector3 bp = bell.transform.position;
            Vector3 toRoom = IslandAnchors.CabinInterior - bp; toRoom.y = 0f; toRoom.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, toRoom) * (m_Role == "client" ? 0.9f : -0.9f);
            Vector3 stand = bp + toRoom * 1.3f + (m_Role == "solo" ? Vector3.zero : side); stand.y = Me.transform.position.y;
            yield return WalkTo(stand, 0.5f, 12f, false, "çana");
            for (int i = 0; i < 12; i++) { Look(bp + Vector3.up * 1.4f); yield return null; }
            string prompt = Me.Interactor != null ? Me.Interactor.CurrentPrompt : "";
            Log($"çan ipucu: '{prompt}'");
            yield return Tap(Key.E);
        }

        IEnumerator HostScenario()
        {
            var nm = NightManager.Instance;
            // İstemci hazır olsun diye biraz bekle, sonra çanı çal (gerekirse iki kez = zorla)
            float t = 0f;
            while (m_ExpectedPlayers > 1 && !nm.AllReady && t < 25f) { t += Time.deltaTime; yield return null; }
            Log($"hazır: {nm.ReadyCount}/{nm.PlayerCount}");
            if (m_ExpectedPlayers > 1) yield return new WaitForSeconds(3f);
            yield return RingShiftBell();
            yield return new WaitForSeconds(1.0f);
            if (!nm.IsNight) { Log("gece başlamadı, çan tekrar (zorla)"); yield return Tap(Key.E); }
            t = 0f; while (!nm.IsNight && t < 10f) { t += Time.deltaTime; yield return null; }
            if (!nm.IsNight) { Fail("gece başlamadı"); yield break; }
            Log($"GECE başladı: gece {nm.NightNumber}, kota {nm.Quota}, yakıt {nm.Fuel:F1}/{nm.MaxFuel:F0}");
            yield return new WaitForSeconds(1.5f);
            yield return Shot("night_cabin");

            // Kapıdan çık
            yield return WalkPath(new[] { IslandAnchors.CabinDoor + Vector3.forward * 1.2f, IslandAnchors.CabinDoor, IslandAnchors.CabinDoor + new Vector3(0f, 0f, -2.5f) }, 0.6f, false, "kapı");
            Look(IslandAnchors.LighthouseBase + Vector3.up * 20f);
            yield return new WaitForSeconds(0.4f);
            yield return Shot("outside_door");

            // Yakıt bidonu: patika boyunca en yakın bidona git, al, fenere taşı, dök
            var path = new List<Vector3>(IslandShape.GetPath(0));
            path.RemoveAt(0);
            FuelContainer can = NearestFuel(IslandAnchors.CabinDoor, 60f);
            if (can != null)
            {
                Log($"bidon hedefi: {can.name} @ {can.transform.position} ({can.Fuel:F0} yakıt)");
                yield return Go(can.transform.position, 1.4f, 45f, true, "bidona");
                yield return GrabTarget(can.GetComponent<Grabbable>());
            }
            else Log("yakında bidon yok (60 m)");

            yield return Go(IslandAnchors.FuelIntakePos + new Vector3(2.5f, 0f, 0f), 2.0f, 90f, true, "fenere");
            if (Me.Carry == null || !Me.Carry.IsCarrying)
            {
                can = NearestFuel(Me.transform.position, 45f);
                if (can != null) { yield return Go(can.transform.position, 1.4f, 30f, true, "fener yakınındaki bidona"); yield return GrabTarget(can.GetComponent<Grabbable>()); }
            }
            yield return Shot("at_lighthouse");
            yield return PourFuel();

            // Fener kulesine tırman
            yield return ClimbTower();
            yield return Finishline();
        }

        FuelContainer NearestFuel(Vector3 from, float maxDist)
        {
            FuelContainer best = null; float bd = maxDist;
            foreach (var g in Grabbable.All)
            {
                if (g == null || !g.IsSpawned || g.IsHeld || g.RequiresTwo) continue;
                var f = g.GetComponent<FuelContainer>();
                if (f == null || f.IsEmpty) continue;
                float d = Vector3.Distance(from, g.transform.position);
                if (d < bd) { bd = d; best = f; }
            }
            return best;
        }

        IEnumerator GrabTarget(Grabbable g)
        {
            if (g == null) yield break;
            for (int attempt = 0; attempt < 4 && !Me.Carry.IsCarrying; attempt++)
            {
                for (int i = 0; i < 10; i++) { Look(g.Body != null ? g.Body.worldCenterOfMass : g.transform.position); yield return null; }
                Log($"tutma denemesi {attempt}: ipucu '{Me.Interactor.CurrentPrompt}', mesafe {Vector3.Distance(Me.transform.position, g.transform.position):F1}");
                yield return Tap(Key.E);
                yield return new WaitForSeconds(0.6f);
                // [CEP] küçük eşya çantaya girdiyse (elde alet varken) yuvasını seç → ele gelir
                if (!Me.Carry.IsCarrying && Me.Inventory != null)
                {
                    int ps = Me.Inventory.PocketSlotOf(g);
                    if (ps >= 0)
                    {
                        Log($"çantada (yuva {ps + 1}) → seçiliyor");
                        if (Me.Inventory.SelectedSlot == ps) Me.Inventory.RequestDraw(ps); else Me.Inventory.Select(ps);
                        yield return new WaitForSeconds(0.6f);
                        if (Me.Carry.IsCarrying) break;
                    }
                }
                if (!Me.Carry.IsCarrying) yield return WalkTo(g.transform.position, 1.0f, 4f);
            }
            Log(Me.Carry.IsCarrying ? $"TAŞIYOR: {Me.Carry.HeldItem?.DisplayName}" : "tutamadı");
            if (!Me.Carry.IsCarrying) Fail("eşya tutulamadı: " + g.DisplayName);
            yield return Shot("carrying");
        }

        IEnumerator PourFuel()
        {
            var intake = FuelIntake.Instance;
            var nm = NightManager.Instance;
            if (intake == null) { Fail("FuelIntake yok"); yield break; }
            Vector3 ip = intake.transform.position;
            Vector3 stand = ip + intake.transform.forward * 1.6f;
            yield return Go(stand, 0.6f, 25f, false, "yakıt ağzına");
            if (!Me.Carry.IsCarrying) { Fail("yakıt ağzına varınca elde bidon yok (taşırken düştü), dökme atlandı"); yield break; }
            // Döküm sadece depo dolu değilse olur: testte biraz boşalt (sunucu)
            if (NetworkManager.Singleton.IsServer && nm.Fuel > nm.MaxFuel - 10f) { nm.DebugSetFuelServer(nm.MaxFuel * 0.6f); Log("test: yakıt %60'a indirildi"); }
            float before = nm.Fuel;
            for (int i = 0; i < 10; i++) { Look(ip + Vector3.up * 0.7f); yield return null; }
            Log($"yakıt ağzı ipucu: '{Me.Interactor.CurrentPrompt}'");
            SetKeys(Key.E);
            float t = 0f;
            while (t < 9f && Me.Carry.IsCarrying) { Look(ip + Vector3.up * 0.7f); t += Time.deltaTime; yield return null; }
            Release();
            yield return new WaitForSeconds(0.5f);
            Log($"YAKIT döküldü: {before:F1} → {nm.Fuel:F1} (bidon {(Me.Carry.IsCarrying ? "hâlâ elde" : "boşaldı/bırakıldı")})");
            if (nm.Fuel <= before + 0.5f) Fail("yakıt artmadı");
            yield return Shot("poured");
        }

        IEnumerator ClimbTower()
        {
            Vector3 b = IslandAnchors.LighthouseBase;
            yield return Go(IslandAnchors.LighthouseDoor + new Vector3(0f, 0f, -1.5f), 0.6f, 25f, false, "kule kapısının önü");
            yield return WalkTo(IslandAnchors.LighthouseInterior, 0.5f, 10f, false, "kule içi");
            yield return Shot("tower_inside");
            // Spiral: merdiven başlangıç açısından itibaren yarıçap ~1.55 m'de ilerle
            float r = (LighthouseSpec.StairInner + LighthouseSpec.StairOuter) * 0.5f;
            float a0 = LighthouseSpec.StairStartAngle;
            Vector3 P(float deg) { float a = deg * Mathf.Deg2Rad; return b + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r); }
            yield return WalkTo(P(a0 - 10f), 0.5f, 8f, false, "merdiven başı");
            float ang = a0 - 10f;
            float t = 0f, best = 0f, lastBestT = 0f;
            float topY = b.y + LighthouseSpec.DeckTop - 0.3f;
            while (t < 120f && Me.transform.position.y < topY)
            {
                Vector3 p = Me.transform.position - b;
                float cur = Mathf.Atan2(p.z, p.x) * Mathf.Rad2Deg;
                // açıyı süreklileştir
                float delta = Mathf.DeltaAngle(Mathf.Repeat(ang, 360f), cur);
                if (delta > -90f && delta < 90f) ang += Mathf.Max(0f, delta);
                Vector3 target = P(ang + 28f);
                Vector3 d = target - Me.transform.position; d.y = 0f;
                Me.Look.SetYaw(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
                Me.Look.SetPitch(-10f);
                SetKeys(Key.W);
                TrackHeadroom();
                float h = Me.transform.position.y - b.y;
                if (h > best + 0.2f) { best = h; lastBestT = t; }
                if (t - lastBestT > 6f) { Log($"merdivende takıldı: yükseklik {h:F1} m, açı {ang:F0}"); break; }
                t += Time.deltaTime;
                yield return null;
            }
            Release();
            float height = Me.transform.position.y - b.y;
            Log($"KULE tırmanışı: {height:F1} m / {LighthouseSpec.DeckTop:F1} m ({t:F0} sn), en düşük tavan payı {m_MinHeadroom:F2} m @ y={m_MinHeadroomAt:F1}");
            if (height < LighthouseSpec.DeckTop - 1f) Fail($"lamba odasına çıkılamadı (yükseklik {height:F1})");
            else
            {
                yield return WalkTo(b + new Vector3(0f, 0f, -1.6f), 0.5f, 6f, false, "lamba odası");
                Look(IslandAnchors.LampGlassPos);
                yield return new WaitForSeconds(0.5f);
                yield return Shot("lamp_room");
                Look(IslandAnchors.LampGlassPos + new Vector3(0f, -6f, -40f));
                yield return new WaitForSeconds(0.3f);
                yield return Shot("lamp_room_view");
            }
        }

        // [LEFTOVERS] Merdivende tavan payı: ayaktan yukarı küre taraması (kamera ~1.6 m, kapsül 1.8 m).
        float m_MinHeadroom = 99f, m_MinHeadroomAt;
        void TrackHeadroom()
        {
            if (Me == null) return;
            Vector3 o = Me.transform.position + Vector3.up * 0.5f;
            if (Physics.SphereCast(o, 0.3f, Vector3.up, out var hit, 2.2f, Layers.GroundMask, QueryTriggerInteraction.Ignore))
            {
                float clear = hit.distance + 0.5f + 0.3f;
                if (clear < m_MinHeadroom) { m_MinHeadroom = clear; m_MinHeadroomAt = Me.transform.position.y - IslandAnchors.LighthouseBase.y; }
            }
        }

        /// <summary>[LEFTOVERS] Lamba odasından spiral merdivenden aşağı iner; tavan payını ölçer.</summary>
        IEnumerator DescendTower()
        {
            Vector3 b = IslandAnchors.LighthouseBase;
            float r = (LighthouseSpec.StairInner + LighthouseSpec.StairOuter) * 0.5f;
            Vector3 P(float deg) { float a = deg * Mathf.Deg2Rad; return b + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r); }
            float end = LighthouseSpec.StairEndAngle; // tavan payı: çıkış + iniş birlikte
            yield return WalkTo(IslandAnchors.LampRoomStairArrival, 0.4f, 8f, false, "merdiven ağzı");
            yield return WalkTo(P(end - 6f), 0.4f, 8f, false, "son basamak");
            // açıyı oyuncunun gerçek konumundan başlat (son basamağa tam varamadıysa hedef korkuluğun arkasında kalmasın)
            Vector3 p0 = Me.transform.position - b;
            float ang = end + Mathf.DeltaAngle(Mathf.Repeat(end, 360f), Mathf.Atan2(p0.z, p0.x) * Mathf.Rad2Deg);
            if (ang > end) ang = end - 4f;
            float t = 0f, low = Me.transform.position.y, lastLowT = 0f;
            int unstick = 0;
            while (t < 120f && Me.transform.position.y > b.y + LighthouseSpec.PlinthHeight + 0.9f)
            {
                Vector3 p = Me.transform.position - b;
                float cur = Mathf.Atan2(p.z, p.x) * Mathf.Rad2Deg;
                float delta = Mathf.DeltaAngle(Mathf.Repeat(ang, 360f), cur);
                if (delta > -90f && delta < 90f) ang += Mathf.Min(0f, delta);
                Vector3 target = P(ang - 28f);
                Vector3 d = target - Me.transform.position; d.y = 0f;
                Me.Look.SetYaw(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
                Me.Look.SetPitch(10f);
                if (unstick > 0) { unstick--; SetKeys(Key.W, (t % 1.6f) < 0.8f ? Key.D : Key.A, Key.Space); }
                else SetKeys(Key.W);
                TrackHeadroom();
                if (Me.transform.position.y < low - 0.2f) { low = Me.transform.position.y; lastLowT = t; }
                if (t - lastLowT > 2.5f && unstick == 0 && Mathf.Repeat(t - lastLowT, 2.5f) < Time.deltaTime * 1.5f) unstick = 30;
                if (t - lastLowT > 9f) { Log($"inişte takıldı: yükseklik {Me.transform.position.y - b.y:F1} m, açı {ang:F0}, konum {p}"); break; }
                t += Time.deltaTime;
                yield return null;
            }
            Release();
            float h = Me.transform.position.y - b.y;
            Log($"KULE inişi: {h:F1} m ({t:F0} sn), en düşük tavan payı {m_MinHeadroom:F2} m @ y={m_MinHeadroomAt:F1}");
            if (h > 2.5f) Fail($"kuleden inilemedi (yükseklik {h:F1})"); else Ok("KULE: merdivenden inildi");
            if (m_MinHeadroom < 1.9f) Fail($"merdivende alçak tavan: {m_MinHeadroom:F2} m (y={m_MinHeadroomAt:F1})"); else Ok($"merdiven tavan payı ≥ 1.9 m (en az {m_MinHeadroom:F2})");
        }

        /// <summary>[LEFTOVERS] Gökyüzünde dev yazı hatası: dünya uzayında kalmış kök Canvas / görünür perde var mı? + 4 yöne bakış çekimi.</summary>
        IEnumerator SkyCheck(string label)
        {
            int bad = 0;
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (c != null && c.isRootCanvas && c.enabled && c.renderMode == RenderMode.WorldSpace) { bad++; Log($"UYARI: dünya uzayında kök Canvas: {c.name} @ {c.transform.position}"); }
            var lc = Fener.UI.LoadingCurtain.Instance;
            bool curtain = lc != null && lc.canvas != null && lc.canvas.enabled;
            if (bad > 0) Fail($"{label}: dünya uzayında {bad} kök Canvas"); else Ok($"{label}: dünya uzayında Canvas yok, perde {(curtain ? "AÇIK" : "kapalı")}");
            if (curtain) Fail($"{label}: yükleme perdesi oyun içinde hâlâ açık");
            if (Me == null) yield break;
            float yaw0 = Me.transform.eulerAngles.y;
            for (int i = 0; i < 4; i++)
            {
                Me.Look.SetYaw(yaw0 + i * 90f); Me.Look.SetPitch(-12f);
                yield return new WaitForSeconds(0.35f);
                yield return Shot($"sky_{label}_{i}");
            }
            Me.Look.SetYaw(yaw0);
        }

        IEnumerator ClientScenario()
        {
            var nm = NightManager.Instance;
            yield return new WaitForSeconds(2f);
            yield return RingShiftBell();
            yield return new WaitForSeconds(0.5f);
            Log($"hazır mıyım: {nm.IsReady(Me.OwnerClientId)}");
            // Kaptanın çana bakışını kapatmamak için geri çekil
            yield return WalkTo(IslandAnchors.CabinInterior + new Vector3(-2.5f, 0f, 1.5f), 0.6f, 6f, false, "çandan uzaklaş");
            float t = 0f; while (!nm.IsNight && t < 60f) { t += Time.deltaTime; yield return null; }
            if (!nm.IsNight) { Fail("istemci: gece başlamadı"); yield break; }
            Log("istemci: gece başladı");
            yield return new WaitForSeconds(2f);
            yield return WalkPath(new[] { IslandAnchors.CabinDoor + Vector3.forward * 1.2f, IslandAnchors.CabinDoor, IslandAnchors.CabinDoor + new Vector3(1.5f, 0f, -3f) }, 0.6f, false, "kapı");
            // Kaptanı takip et, arada fotoğraf çek
            float follow = 0f, nextShot = 8f;
            while (follow < 140f && NetworkManager.Singleton != null && NetworkManager.Singleton.IsConnectedClient)
            {
                var host = OtherPlayer();
                if (host == null) break;
                Vector3 hp = host.transform.position;
                if (Vector3.Distance(hp, Me.transform.position) > 6f) yield return Go(hp, 3.5f, 4.0f, true, null);
                else { Release(); Look(hp + Vector3.up * 1.2f); yield return null; }
                follow += Time.deltaTime + 0.02f;
                if (follow > nextShot) { nextShot += 25f; Look(hp + Vector3.up * 1.2f); yield return null; yield return Shot("follow_host"); }
            }
            Release();
            // Host çıkarsa menüye dönüşü bekle
            t = 0f; while (NetworkManager.Singleton != null && NetworkManager.Singleton.IsConnectedClient && t < 120f) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(3f);
            Log($"istemci: bağlantı durumu {(ConnectionManager.Instance != null ? ConnectionManager.Instance.State.ToString() : "-")}, sahne {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
            yield return Shot("after_host_left");
        }

        IEnumerator Finishline()
        {
            yield return new WaitForSeconds(1f);
            var other = OtherPlayer();
            if (other != null) { Look(other.transform.position + Vector3.up); yield return new WaitForSeconds(0.3f); yield return Shot("final_other"); }
            yield return new WaitForSeconds(2f);
        }

        IEnumerator Watchdog()
        {
            while (!IsFinished)
            {
                if (Elapsed > m_TimeLimit) { Fail($"süre sınırı ({m_TimeLimit:F0} sn) aşıldı"); StopAllCoroutines(); StartCoroutine(Finish()); yield break; }
                yield return new WaitForSecondsRealtime(1f);
            }
        }

        IEnumerator Finish()
        {
            if (IsFinished) yield break;
            Release();
            yield return Shot("final");
            yield return new WaitForSecondsRealtime(1f);
            lock (s_Errors)
            {
                Log($"SONUÇ: {(Failures.Count == 0 && ErrorCount == 0 ? "OK" : "SORUNLU")} — başarısız adım {Failures.Count}, hata/istisna {ErrorCount}, oyuncular {PlayerController.All.Count}");
                foreach (var f in Failures) Log(" - adım: " + f);
                foreach (var e in s_Errors) Log(" - log: " + e);
            }
            IsFinished = true;
            if (!Application.isEditor)
            {
                if (ConnectionManager.Instance != null && NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening) NetworkManager.Singleton.Shutdown();
                yield return new WaitForSecondsRealtime(1.5f);
                Application.Quit(Failures.Count == 0 ? 0 : 3);
            }
        }
    }
}
