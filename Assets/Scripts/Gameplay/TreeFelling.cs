// [M4] Ağaç kesme (GDD Gece 3 + ilke A: şömine ODUN ister → bodrumdan BALTA → ağaç kes → odun taşı).
// Yalnız M4 sanatının 5 "FellTree" ağacı kesilir (StationAnchors.FellTreeDefs; kulübe yanı 2 kesim ağacı + patika yanı 3 fırtına ağacı).
// Adadaki diğer ~180 ağaç statik kalır (balta "tonk" der). Akış: ayaktaki ağaca N balta vuruşu (iki kişi = iki kat; iki FARKLI oyuncu
// 0.9 sn içinde vurursa +1 ek vuruş) → ağaç sanatın yönünde devrilir (animasyon; ezme yok, devrilme hattındaki oyuncu/eşya kenara itilir)
// + 1 odun → devrik gövdeye M vuruş, her 2 vuruşta 1 odun (WoodSpawn_k) → gövde biter, KÜTÜK kalır.
// Kesilen ağaç o sezon iz bırakır; temizlenmiş (yalnız kütük) ağaç regrowNights gece başı sonra yeniden büyür (sonsuz modda odun bitmesin).
// Fırtına ağaçları (2–4) devrilince patikayı keser; olay kodu için StormFellServer(i) (burada tetiklenmez).
// Sunucu yetkili: ağaç başına NetworkVariable<byte> (0/1..N ayakta: kalan vuruş, 0 = el değmemiş; 101..100+M devrik: kalan vuruş; 255 kütük)
// → geç katılan doğru görür (animasyonsuz).
using System;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class TreeFelling : NetworkBehaviour
    {
        public static TreeFelling Instance { get; private set; }

        public const byte Untouched = 0, FallenBase = 100, Cleared = 255;
        const int MaxTrees = 5;

        [Tooltip("Ağaç kökleri (sanat Props/FellTree_1..5: Stump / Standing⊃Trunk⊃ChopNotch / Fallen⊃Log⊃WoodSpawn_k)")]
        [SerializeField] Transform[] trees = new Transform[MaxTrees];
        [Tooltip("Ayaktaki ağacı devirmek için balta vuruşu")]
        [SerializeField] int standHits = 8;
        [Tooltip("Devrik gövdeyi odunlamak için balta vuruşu (her 2 vuruşta 1 odun)")]
        [SerializeField] int logHits = 6;
        [Tooltip("İki farklı oyuncu bu kadar sn içinde vurursa ek vuruş sayılır")]
        [SerializeField] float teamWindow = 0.9f;
        [Tooltip("Devrilme animasyonu (sn)")]
        [SerializeField] float fallTime = 1.9f;
        [Tooltip("Temizlenmiş ağaç kaç gece başı sonra yeniden büyür (0 = hiç)")]
        [SerializeField] int regrowNights = 2;
        [Tooltip("Devrilme hattından itme hızı (m/sn)")]
        [SerializeField] float pushSpeed = 5f;

        readonly NetworkVariable<byte> m_S0 = new NetworkVariable<byte>(Untouched);
        readonly NetworkVariable<byte> m_S1 = new NetworkVariable<byte>(Untouched);
        readonly NetworkVariable<byte> m_S2 = new NetworkVariable<byte>(Untouched);
        readonly NetworkVariable<byte> m_S3 = new NetworkVariable<byte>(Untouched);
        readonly NetworkVariable<byte> m_S4 = new NetworkVariable<byte>(Untouched);

        Transform[] m_Standing, m_Trunk, m_Notch, m_Fallen, m_Log;
        Transform[][] m_WoodSpawn;
        Quaternion[] m_TrunkRot;
        float[] m_FallAngle, m_FallT;
        // sunucu
        float[] m_LastHitTime, m_PendingPushAt, m_PendingWoodAt;
        ulong[] m_LastHitter;
        int[] m_ClearedNights;

        public int Count => trees != null ? Mathf.Min(MaxTrees, trees.Length) : 0;
        public int StandHits => Mathf.Clamp(standHits, 1, 99);
        public int LogHits => Mathf.Clamp(logHits, 2, 99);
        public byte State(int i) => S(i).Value;
        public bool IsStanding(int i) { byte s = State(i); return s < FallenBase; }
        public bool IsFallen(int i) { byte s = State(i); return s > FallenBase && s != Cleared; }
        public bool IsCleared(int i) => State(i) == Cleared;
        /// <summary>Ayaktaysa kalan vuruş.</summary>
        public int StandHitsLeft(int i) { byte s = State(i); return s == Untouched ? StandHits : (s < FallenBase ? s : 0); }
        /// <summary>Devrikse kalan vuruş.</summary>
        public int LogHitsLeft(int i) => IsFallen(i) ? State(i) - FallenBase : 0;
        public bool IsStormTree(int i) => i >= 0 && i < StationAnchors.FellTreeDefs.Length && StationAnchors.FellTreeDefs[i].storm;
        public Transform Tree(int i) => trees[i];
        /// <summary>Test/istatistik (sunucu): bu oturumda devrilen ağaç / çıkan odun.</summary>
        public static int FelledServer, WoodSpawnedServer;
        /// <summary>SUNUCU: ağaç devrildi (indeks, fırtına mı).</summary>
        public static event Action<int, bool> OnTreeFelledServer;

        NetworkVariable<byte> S(int i)
        {
            switch (i) { case 0: return m_S0; case 1: return m_S1; case 2: return m_S2; case 3: return m_S3; default: return m_S4; }
        }

        void Awake()
        {
            int n = Count;
            m_Standing = new Transform[n]; m_Trunk = new Transform[n]; m_Notch = new Transform[n]; m_Fallen = new Transform[n]; m_Log = new Transform[n];
            m_WoodSpawn = new Transform[n][]; m_TrunkRot = new Quaternion[n]; m_FallAngle = new float[n]; m_FallT = new float[n];
            m_LastHitTime = new float[n]; m_PendingPushAt = new float[n]; m_PendingWoodAt = new float[n]; m_LastHitter = new ulong[n]; m_ClearedNights = new int[n];
            for (int i = 0; i < n; i++)
            {
                m_FallT[i] = 1f; m_LastHitTime[i] = -10f; m_PendingPushAt[i] = -1f; m_PendingWoodAt[i] = -1f; m_LastHitter[i] = ulong.MaxValue;
                var t = trees[i]; if (t == null) continue;
                m_Standing[i] = t.Find("Standing");
                m_Trunk[i] = m_Standing[i] != null ? m_Standing[i].Find("Trunk") : null;
                m_Notch[i] = m_Trunk[i] != null ? m_Trunk[i].Find("ChopNotch") : null;
                m_Fallen[i] = t.Find("Fallen");
                m_Log[i] = m_Fallen[i] != null ? m_Fallen[i].Find("Log") : null;
                m_WoodSpawn[i] = new Transform[3];
                for (int k = 0; k < 3; k++) m_WoodSpawn[i][k] = m_Log[i] != null ? m_Log[i].Find("WoodSpawn_" + k) : null;
                if (m_Trunk[i] != null) m_TrunkRot[i] = m_Trunk[i].localRotation;
                float pitch = m_Fallen[i] != null ? m_Fallen[i].localEulerAngles.x : 0f;
                if (pitch > 180f) pitch -= 360f;
                m_FallAngle[i] = Mathf.Clamp(88f + pitch, 70f, 105f);
                var v = t.GetComponent<FellTreeView>(); if (v != null) v.Bind(this, i);
            }
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_S0.OnValueChanged += (a, b) => OnStateChanged(0, a, b);
            m_S1.OnValueChanged += (a, b) => OnStateChanged(1, a, b);
            m_S2.OnValueChanged += (a, b) => OnStateChanged(2, a, b);
            m_S3.OnValueChanged += (a, b) => OnStateChanged(3, a, b);
            m_S4.OnValueChanged += (a, b) => OnStateChanged(4, a, b);
            for (int i = 0; i < Count; i++) Apply(i);
            if (IsServer)
            {
                NightManager.OnNightStartedServer += HandleNightStarted;
                NightManager.OnRunResetServer += ResetAllServer;
            }
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
            NightManager.OnNightStartedServer -= HandleNightStarted;
            NightManager.OnRunResetServer -= ResetAllServer;
        }

        // ---------------------------------------------------------------- sunucu: gece / sıfırlama
        void HandleNightStarted()
        {
            if (regrowNights <= 0) return;
            for (int i = 0; i < Count; i++)
            {
                if (!IsCleared(i)) { m_ClearedNights[i] = 0; continue; }
                if (++m_ClearedNights[i] < regrowNights || PlayerNear(TreePos(i), 9f)) continue;
                m_ClearedNights[i] = 0;
                S(i).Value = Untouched;
                Debug.Log($"[FENER] Ağaç {i + 1} yeniden büyüdü");
            }
        }

        /// <summary>SUNUCU: tüm ağaçlar ayakta (sezon sıfırlama, test).</summary>
        public void ResetAllServer()
        {
            if (!IsServer) return;
            for (int i = 0; i < Count; i++) { S(i).Value = Untouched; m_ClearedNights[i] = 0; m_PendingPushAt[i] = -1f; }
        }

        /// <summary>[v0.15.1 SEZON KAYDI] SUNUCU: temizlenmiş ağacın yeniden büyüme sayacı.</summary>
        public int ClearedNightsServer(int i) => m_ClearedNights != null && i >= 0 && i < m_ClearedNights.Length ? m_ClearedNights[i] : 0;

        bool m_Restoring;
        /// <summary>[v0.15.1 SEZON KAYDI] SUNUCU: ağaç durumunu kayıttan kurar (devrilme animasyonu/sesi/odun yok).</summary>
        public void RestoreServer(int i, byte state, int clearedNights)
        {
            if (!IsServer || i < 0 || i >= Count) return;
            m_Restoring = true;
            try { S(i).Value = state; }
            finally { m_Restoring = false; }
            m_ClearedNights[i] = Mathf.Max(0, clearedNights);
            m_PendingPushAt[i] = -1f; m_PendingWoodAt[i] = -1f;
            m_FallT[i] = 1f;
            Apply(i);
        }

        // ---------------------------------------------------------------- sunucu: vuruş
        /// <summary>SUNUCU (SwingTool): isabet noktası bir kesilebilir ağaçtaysa işler. axe=false (kazma) → yalnız ses.</summary>
        public bool TryHitServer(Vector3 point, PlayerController holder, bool axe)
        {
            if (!IsServer) return false;
            int best = -1; float bd = 0.9f; bool onStump = false;
            for (int i = 0; i < Count; i++)
            {
                if (trees[i] == null) continue;
                Transform part = IsStanding(i) ? m_Trunk[i] : (IsFallen(i) ? m_Log[i] : null);
                float d = part != null ? ClosestDistance(part, point) : 99f;
                float ds = ClosestDistance(trees[i].Find("Stump"), point);
                if (d < bd) { bd = d; best = i; onStump = false; }
                if (ds < bd) { bd = ds; best = i; onStump = true; }
            }
            if (best < 0) return false;
            if (!axe || onStump || IsCleared(best)) { Sfx.PlayNet("axe_thunk", point); return true; }

            int hits = 1;
            ulong who = holder != null ? holder.OwnerClientId : ulong.MaxValue;
            if (m_LastHitter[best] != who && Time.time - m_LastHitTime[best] <= teamWindow) hits = 2; // iki kişi aynı anda: ek vuruş
            m_LastHitter[best] = who; m_LastHitTime[best] = Time.time;
            Sfx.PlayNet("axe_thunk", point);
            Axe.TreeHitsServer++;

            if (IsStanding(best))
            {
                int left = StandHitsLeft(best) - hits;
                if (left <= 0) FellServer(best, holder, false);
                else S(best).Value = (byte)left;
            }
            else
            {
                int before = LogHitsLeft(best), left = Mathf.Max(0, before - hits);
                // her 2 vuruşta 1 odun (kalan çift sayıya her inişte)
                for (int l = before - 1; l >= left; l--) if (l % 2 == 0) SpawnWoodServer(best, Mathf.Clamp((LogHits - l) / 2 - 1, 0, 2));
                if (left <= 0) ClearServer(best, holder);
                else S(best).Value = (byte)(FallenBase + left);
            }
            return true;
        }

        static float ClosestDistance(Transform part, Vector3 point)
        {
            if (part == null || !part.gameObject.activeInHierarchy) return 99f;
            float best = 99f;
            foreach (var c in part.GetComponentsInChildren<Collider>())
            {
                if (c == null || !c.enabled || c.isTrigger || (c is MeshCollider mc && !mc.convex)) continue;
                best = Mathf.Min(best, Vector3.Distance(c.ClosestPoint(point), point));
            }
            return best;
        }

        /// <summary>SUNUCU / test: ağacı hemen devirir (ayaktaysa).</summary>
        public void FellServer(int i, PlayerController by = null, bool storm = false)
        {
            if (!IsServer || i < 0 || i >= Count || !IsStanding(i)) return;
            S(i).Value = (byte)(FallenBase + LogHits);
            m_ClearedNights[i] = 0;
            m_PendingPushAt[i] = Time.time + fallTime * 0.6f; // gövde inerken hat temizlenir (yere ~0.6 sn kala)
            FelledServer++;
            var nm = NightManager.Instance;
            if (nm != null)
            {
                if (storm) nm.BroadcastToast(Loc.Pack("tree.stormFell"), ToastKind.Warning);
                else if (by != null) nm.BroadcastToast(Loc.Pack("tree.felled", by.Nickname), ToastKind.Info);
            }
            m_PendingWoodAt[i] = Time.time + fallTime + 0.15f; // gövde yere oturunca 1 odun
            Debug.Log($"[FENER] Ağaç {i + 1} devrildi{(storm ? " (fırtına)" : "")}{(by != null ? " (" + by.Nickname + ")" : "")}");
            try { OnTreeFelledServer?.Invoke(i, storm); } catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>SUNUCU (olay/fırtına kodu için): fırtına ağacını patikaya devirir. Ayakta değilse ya da fırtına ağacı değilse false.</summary>
        public bool StormFellServer(int i)
        {
            if (!IsServer || i < 0 || i >= Count || !IsStanding(i) || !IsStormTree(i)) return false;
            FellServer(i, null, true);
            return true;
        }

        /// <summary>Ayakta duran fırtına ağaçlarından biri (yoksa -1). rng null → ilk.</summary>
        public int PickStandingStormTree(System.Random rng = null)
        {
            int n = 0, pick = -1;
            for (int i = 0; i < Count; i++)
                if (IsStormTree(i) && IsStanding(i) && (rng == null ? pick < 0 : rng.Next(++n) == 0)) pick = i;
            return pick;
        }

        /// <summary>SUNUCU / test: devrik gövdeyi bitirir (kütük kalır).</summary>
        public void ClearServer(int i, PlayerController by = null)
        {
            if (!IsServer || i < 0 || i >= Count || IsCleared(i)) return;
            S(i).Value = Cleared;
            m_ClearedNights[i] = 0;
            var nm = NightManager.Instance;
            if (nm != null && IsStormTree(i)) nm.BroadcastToast(Loc.Pack("tree.cleared"), ToastKind.Info);
            Debug.Log($"[FENER] Ağaç {i + 1} odunlandı, kütük kaldı");
        }

        void SpawnWoodServer(int i, int slot, float up = 0.35f)
        {
            var sd = SpawnDirector.Instance;
            var gp = sd != null ? sd.Prefabs : null;
            if (gp == null || gp.firewoodLog == null) return;
            Vector3 p = WoodSpawnPos(i, slot) + Vector3.up * up;
            var no = SpawnDirector.SpawnNetworkPrefab(gp.firewoodLog, p, Quaternion.Euler(0f, trees[i].eulerAngles.y + 90f + UnityEngine.Random.Range(-25f, 25f), 0f));
            if (no == null) return;
            WoodSpawnedServer++;
            var g = no.GetComponent<Grabbable>();
            if (g != null)
            {
                Vector3 side = trees[i].right * (UnityEngine.Random.value < 0.5f ? -1f : 1f);
                g.MarkEnvPushServer();
                g.AddImpulseServer((side * 0.9f + Vector3.up * 1.6f) * Mathf.Max(1f, g.Mass * 0.5f));
            }
        }

        /// <summary>Odun doğma noktası (devrik gövdenin yanı). Sanatta yoksa gövde hattından hesaplanır.</summary>
        public Vector3 WoodSpawnPos(int i, int slot)
        {
            var ws = m_WoodSpawn[i] != null ? m_WoodSpawn[i][Mathf.Clamp(slot, 0, 2)] : null;
            if (ws != null) return ws.position;
            var t = trees[i];
            return t.position + t.forward * (1.6f + slot * 1.4f) * t.localScale.z + t.right * 0.7f + Vector3.up * 0.4f;
        }

        public Vector3 TreePos(int i) => trees[i] != null ? trees[i].position : Vector3.zero;

        static bool PlayerNear(Vector3 p, float r)
        {
            foreach (var pc in PlayerController.All)
                if (pc != null && (pc.transform.position - p).sqrMagnitude < r * r) return true;
            return false;
        }

        /// <summary>Devrilme hattındaki (kök → tepe) oyuncu ve serbest eşyaları yana iter. Hasar yok.</summary>
        void PushFromLineServer(int i, float strength)
        {
            var t = trees[i]; if (t == null) return;
            float len = StationAnchors.FellLogLength * Mathf.Max(0.5f, t.localScale.z) + 0.6f;
            Vector3 a = t.position, f = FenerUtil.Flat(t.forward).normalized, b = a + f * len;
            foreach (var pc in PlayerController.All)
            {
                if (pc == null || pc.IsGhost) continue;
                Vector3 p = pc.transform.position;
                if (Mathf.Abs(p.y - Mathf.Lerp(a.y, b.y, 0.5f)) > 5f) continue;
                if (!LineSide(a, f, len, p, 1.8f, out Vector3 side, out float along)) continue;
                pc.PushServer((side * pushSpeed + Vector3.up * 2.2f) * strength);
            }
            foreach (var g in Grabbable.All)
            {
                if (g == null || !g.IsSpawned || g.IsHeld || g.IsExternallyControlled) continue;
                Vector3 p = g.transform.position;
                if (Mathf.Abs(p.y - Mathf.Lerp(a.y, b.y, 0.5f)) > 5f) continue;
                if (!LineSide(a, f, len, p, 1.6f, out Vector3 side, out _)) continue;
                g.MarkEnvPushServer();
                g.AddImpulseServer((side * 3.5f + Vector3.up * 1.5f) * Mathf.Max(1f, g.Mass) * strength);
            }
        }

        static bool LineSide(Vector3 a, Vector3 f, float len, Vector3 p, float halfWidth, out Vector3 side, out float along)
        {
            Vector3 d = FenerUtil.Flat(p - a);
            along = Vector3.Dot(d, f);
            side = Vector3.zero;
            if (along < 0.9f || along > len) return false; // kütük dibindeki (kesen) itilmez; gövde ancak 0.9 m ötede iner
            Vector3 perp = d - f * along;
            if (perp.magnitude > halfWidth) return false;
            side = perp.sqrMagnitude > 0.0004f ? perp.normalized : Vector3.Cross(Vector3.up, f).normalized;
            return true;
        }

        void Update()
        {
            if (IsSpawned && IsServer)
            {
                for (int i = 0; i < Count; i++)
                {
                    if (m_PendingPushAt[i] > 0f && Time.time >= m_PendingPushAt[i]) { m_PendingPushAt[i] = -1f; PushFromLineServer(i, 1f); }
                    if (m_PendingWoodAt[i] > 0f && Time.time >= m_PendingWoodAt[i]) { m_PendingWoodAt[i] = -1f; if (IsFallen(i)) SpawnWoodServer(i, 2, 0.6f); }
                }
            }
            AnimateFall();
        }

        // ---------------------------------------------------------------- görsel (herkes)
        void Apply(int i)
        {
            if (trees[i] == null) return;
            byte s = State(i);
            bool standing = s < FallenBase, fallen = s > FallenBase && s != Cleared;
            bool animating = m_FallT[i] < 1f;
            if (m_Standing[i] != null) m_Standing[i].gameObject.SetActive(standing || animating);
            if (m_Fallen[i] != null) m_Fallen[i].gameObject.SetActive(fallen && !animating);
            if (m_Notch[i] != null) m_Notch[i].gameObject.SetActive((standing && s != Untouched && s < StandHits) || animating);
            if (!animating && m_Trunk[i] != null) m_Trunk[i].localRotation = m_TrunkRot[i];
        }

        void OnStateChanged(int i, byte prev, byte cur)
        {
            if (m_Restoring) { m_FallT[i] = 1f; Apply(i); return; } // [v0.15.1 SEZON KAYDI]
            bool wasStanding = prev < FallenBase, nowFallen = cur > FallenBase && cur != Cleared;
            if (wasStanding && nowFallen)
            {
                m_FallT[i] = 0f;
                Apply(i);
                Sfx.Play("tree_crack", ChopPoint(i), 1f, Mathf.Clamp(1.9f / Mathf.Max(0.2f, fallTime), 0.8f, 1.25f)); // [Ses M4–M6] lif inlemesi → çatırtı → kırılma
                Sfx.Play("bush_rustle", ChopPoint(i) + Vector3.up * 4f, 0.6f, 0.8f);
                return;
            }
            Apply(i);
            if (wasStanding && cur < FallenBase && cur != Untouched)
                ParticlePresets.SpawnBreakBurst(ChopPoint(i), new Color(0.82f, 0.7f, 0.5f), 6); // talaş
            else if (prev > FallenBase && prev != Cleared && (nowFallen || cur == Cleared))
            {
                Vector3 c = WoodSpawnPos(i, 1);
                ParticlePresets.SpawnBreakBurst(c, new Color(0.78f, 0.66f, 0.46f), cur == Cleared ? 26 : 8);
                if (cur == Cleared) { Sfx.Play("impact_wood", c, 1f, 0.6f); Sfx.Play("bush_rustle", c, 0.7f, 0.9f); }
            }
        }

        Vector3 ChopPoint(int i)
        {
            var t = trees[i]; if (t == null) return transform.position;
            return t.position + Vector3.up * (StationAnchors.FellStumpHeight + 0.35f);
        }

        void AnimateFall()
        {
            if (m_FallT == null) return;
            for (int i = 0; i < m_FallT.Length; i++)
            {
                if (m_FallT[i] >= 1f || m_Trunk[i] == null) continue;
                m_FallT[i] = Mathf.Min(1f, m_FallT[i] + Time.deltaTime / Mathf.Max(0.2f, fallTime));
                float t = m_FallT[i];
                // önce ağır ağır (çatırtı), sonra yerçekimiyle hızlanır; sonunda küçük sekme
                float a = t < 0.92f ? m_FallAngle[i] * Mathf.Pow(t / 0.92f, 2.6f) : m_FallAngle[i] - 3f * Mathf.Sin((t - 0.92f) / 0.08f * Mathf.PI);
                m_Trunk[i].localRotation = m_TrunkRot[i] * Quaternion.Euler(a, 0f, 0f);
                if (m_FallT[i] >= 1f)
                {
                    Apply(i);
                    Vector3 c = WoodSpawnPos(i, 1);
                    ParticlePresets.SpawnBreakBurst(c, new Color(0.55f, 0.5f, 0.4f), 30);
                    ParticlePresets.SpawnBreakBurst(WoodSpawnPos(i, 2) + Vector3.up * 0.5f, new Color(0.25f, 0.42f, 0.25f), 24);
                    Sfx.Play("tree_fall", c); // [Ses M4–M6] gövde yere: gümbürtü + dal kırılması + yaprak
                    Sfx.Play("bush_rustle", WoodSpawnPos(i, 2), 0.8f, 0.7f);
                    ShakeNear(c, 22f, 0.5f);
                }
            }
        }

        static void ShakeNear(Vector3 c, float radius, float max)
        {
            var me = PlayerController.Local;
            if (me == null || me.Look == null) return;
            float d = Vector3.Distance(me.transform.position, c);
            if (d < radius) me.Look.AddShake(Mathf.Lerp(max, 0.1f, d / radius));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; FelledServer = 0; WoodSpawnedServer = 0; OnTreeFelledServer = null; }
    }
}
