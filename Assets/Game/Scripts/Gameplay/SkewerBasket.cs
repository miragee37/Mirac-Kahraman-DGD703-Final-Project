// [ŞİŞ] Kamp ateşi yanındaki şiş sepeti (ağ nesnesi, StationAnchors.SkewerBasket). Eli boş oyuncu [E] → rastgele balık/sucuk şiş
// (alet slotuna, elde). Sınırsız; oyuncu başına ~3 sn bekleme. Yeme sonuçları (ses, toast, stamina, is yüzü) buradan herkese yayılır.
// Gece sonunda / kulübe evresinde ortadaki tüm şişler silinir.
using System.Collections;
using System.Collections.Generic;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class SkewerBasket : NetworkBehaviour, IInteractable
    {
        public static SkewerBasket Instance { get; private set; }

        [Tooltip("Şişin elde belirdiği nokta (sanat: TakePoint)")]
        [SerializeField] Transform takePoint;
        [Tooltip("Oyuncu başına alma beklemesi (sn)")]
        [SerializeField] float cooldown = 3f;
        [Tooltip("Kızarmış şiş: stamina takviyesi süresi (sn)")]
        [SerializeField] float boostSeconds = 60f;
        [Tooltip("Kömür: yüz is içinde süresi (sn)")]
        [SerializeField] float sootSeconds = 20f;

        readonly Dictionary<ulong, float> m_LastTake = new Dictionary<ulong, float>();
        readonly Dictionary<PlayerController, float> m_SootUntil = new Dictionary<PlayerController, float>();
        System.Random m_Rng = new System.Random(213);
        float m_LocalLastTake = -100f;

        /// <summary>Test: son yeme sonucu (sunucuda).</summary>
        public static SkewerState LastEatenState { get; private set; }
        public static int EatenCountServer { get; private set; }

        public Vector3 TakePosition => takePoint != null ? takePoint.position : transform.position + Vector3.up * 0.42f;

        void Awake() { Instance = this; }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
            {
                NightManager.OnNightEndedServer += HandleNightEnded;
                NightManager.OnHubStartedServer += CleanupServer;
            }
        }

        public override void OnNetworkDespawn()
        {
            NightManager.OnNightEndedServer -= HandleNightEnded;
            NightManager.OnHubStartedServer -= CleanupServer;
        }

        public override void OnDestroy() { if (Instance == this) Instance = null; base.OnDestroy(); }

        void HandleNightEnded(bool success) => CleanupServer();

        /// <summary>SUNUCU: tüm şişleri sil.</summary>
        public void CleanupServer()
        {
            if (!IsServer) return;
            var list = new List<Skewer>();
            foreach (var t in ToolItem.All) if (t is Skewer s && s.IsSpawned) list.Add(s);
            foreach (var s in list)
            {
                s.DropServer(s.transform.position, s.transform.rotation, Vector3.zero);
                try { s.NetworkObject.Despawn(true); } catch (System.Exception e) { Debug.LogWarning("[FENER] Şiş temizliği: " + e.Message); }
            }
        }

        // ---------------------------------------------------------------- IInteractable
        static bool HandsFree(PlayerController p)
        {
            if (p == null || p.IsGhost || p.Inventory == null) return false;
            if (p.Carry != null && p.Carry.IsCarrying) return false;
            return p.Inventory.HasFreeSlot && p.Inventory.FindTool<Skewer>() == null;
        }

        public string GetPrompt(PlayerController viewer)
        {
            if (viewer == null || viewer.IsGhost) return "";
            if (!HandsFree(viewer)) return Loc.T("sk.basketFull");
            if (Time.time - m_LocalLastTake < cooldown) return Loc.T("sk.basketWait");
            return Loc.T("sk.basket");
        }

        public bool CanInteract(PlayerController viewer)
            => HandsFree(viewer) && Time.time - m_LocalLastTake >= cooldown
               && Vector3.Distance(viewer.transform.position, TakePosition) <= Fener.Visual.StationAnchors.SkewerBasketReach + 1.2f;

        public float HoldDuration => 0f;

        public void OnInteractServer(ulong clientId)
        {
            var p = PlayerController.Get(clientId);
            if (p != null && p.IsOwner) m_LocalLastTake = Time.time; // host'un kendi ipucu beklemesi
            GiveServer(p);
        }

        /// <summary>SUNUCU: oyuncuya şiş ver (doğrulamalı). Verilen şişi döndürür.</summary>
        public Skewer GiveServer(PlayerController p)
        {
            if (!IsServer || !HandsFree(p)) return null;
            if (Vector3.Distance(p.transform.position, TakePosition) > Fener.Visual.StationAnchors.SkewerBasketReach + 1.5f) return null;
            if (m_LastTake.TryGetValue(p.OwnerClientId, out float last) && Time.time - last < cooldown * 0.8f) return null;
            var pf = SpawnDirector.Instance != null ? SpawnDirector.Instance.Prefabs : null;
            if (pf == null) return null;
            var prefab = m_Rng.Next(2) == 0 ? pf.skewerFish : pf.skewerSucuk;
            if (prefab == null) prefab = pf.skewerFish != null ? pf.skewerFish : pf.skewerSucuk;
            if (prefab == null) return null;
            var no = SpawnDirector.SpawnNetworkPrefab(prefab, TakePosition, Quaternion.identity);
            var sk = no != null ? no.GetComponent<Skewer>() : null;
            if (sk == null) return null;
            if (!p.Inventory.TryAddServer(sk)) { try { no.Despawn(true); } catch { } return null; }
            m_LastTake[p.OwnerClientId] = Time.time;
            TakenRpc(RpcTarget.Single(p.OwnerClientId, RpcTargetUse.Temp));
            return sk;
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void TakenRpc(RpcParams rp = default) { m_LocalLastTake = Time.time; }

        // ---------------------------------------------------------------- yeme (Skewer çağırır)
        /// <summary>SUNUCU: şiş yendi.</summary>
        public void OnEatenServer(PlayerController p, SkewerState st)
        {
            if (!IsServer || p == null) return;
            LastEatenState = st; EatenCountServer++;
            var nm = NightManager.Instance;
            if (nm != null)
            {
                nm.RecordSkewerEatenServer(p.OwnerClientId, st == SkewerState.Cooked, st == SkewerState.Burnt);
                if (st == SkewerState.Cooked) nm.ToastToClient(p.OwnerClientId, Loc.Pack("sk.ateCooked"), ToastKind.Good);
                else if (st == SkewerState.Raw) nm.ToastToClient(p.OwnerClientId, Loc.Pack("sk.ateRaw"), ToastKind.Info);
                else nm.BroadcastToast(Loc.Pack("sk.ateBurnt", p.Nickname), ToastKind.Warning);
            }
            EatFxRpc(new NetworkObjectReference(p.NetworkObject), (byte)st);
            Debug.Log($"[FENER] Şiş yendi: {p.Nickname} → {st}");
        }

        [Rpc(SendTo.ClientsAndHost)]
        void EatFxRpc(NetworkObjectReference playerRef, byte state)
        {
            if (!playerRef.TryGet(out NetworkObject no) || no == null) return;
            var p = no.GetComponent<PlayerController>();
            if (p == null) return;
            var st = (SkewerState)state;
            Vector3 mouth = p.transform.position + Vector3.up * 1.55f;
            Sfx.Play("skewer_crunch", mouth, st == SkewerState.Burnt ? 0.8f : 1f, st == SkewerState.Burnt ? 0.8f : 1f);
            if (st == SkewerState.Raw) Sfx.Play("skewer_yuck", mouth);
            else if (st == SkewerState.Burnt)
            {
                StartCoroutine(Delayed(0.45f, () => Sfx.Play("skewer_cough", p != null ? p.transform.position + Vector3.up * 1.55f : mouth)));
                ApplySoot(p);
            }
            if (st == SkewerState.Cooked && p.IsOwner) { p.StaminaBoostUntil = Time.time + boostSeconds; PlayerCold.AddWarmthLocal(0.3f, 45f); } // [M4] hafif ısınma
        }

        static IEnumerator Delayed(float s, System.Action a) { yield return new WaitForSeconds(s); a?.Invoke(); }

        // ---------------------------------------------------------------- is yüzü (herkeste, yerel görsel)
        static readonly int s_BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int s_Color = Shader.PropertyToID("_Color");

        void ApplySoot(PlayerController p)
        {
            bool running = m_SootUntil.ContainsKey(p);
            m_SootUntil[p] = Time.time + sootSeconds;
            if (!running) StartCoroutine(SootRoutine(p));
        }

        static List<Renderer> HeadRenderers(PlayerController p)
        {
            var list = new List<Renderer>();
            var vis = p.transform.Find("Visual");
            Transform head = null;
            if (vis != null) foreach (var t in vis.GetComponentsInChildren<Transform>(true)) if (t.name == "Head") { head = t; break; }
            if (head == null) return list;
            foreach (var r in head.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                bool hat = false;
                for (var t = r.transform; t != null && t != head; t = t.parent) if (t.name == "HatAnchor") { hat = true; break; }
                if (!hat) list.Add(r);
            }
            return list;
        }

        IEnumerator SootRoutine(PlayerController p)
        {
            var rs = HeadRenderers(p);
            var mpb = new MaterialPropertyBlock();
            var orig = new List<(Renderer r, int i, Color c)>();
            foreach (var r in rs)
            {
                if (r == null) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i]; if (m == null) continue;
                    Color c = m.HasProperty(s_BaseColor) ? m.GetColor(s_BaseColor) : (m.HasProperty(s_Color) ? m.GetColor(s_Color) : Color.white);
                    orig.Add((r, i, c));
                    Color soot = new Color(c.r * 0.16f + 0.02f, c.g * 0.15f + 0.02f, c.b * 0.15f + 0.02f, c.a);
                    r.GetPropertyBlock(mpb, i);
                    mpb.SetColor(s_BaseColor, soot); mpb.SetColor(s_Color, soot);
                    r.SetPropertyBlock(mpb, i);
                }
            }
            while (p != null && m_SootUntil.TryGetValue(p, out float until) && Time.time < until && !p.IsGhost) yield return null;
            if (p != null) m_SootUntil.Remove(p);
            foreach (var o in orig)
            {
                if (o.r == null) continue;
                o.r.GetPropertyBlock(mpb, o.i);
                mpb.SetColor(s_BaseColor, o.c); mpb.SetColor(s_Color, o.c);
                o.r.SetPropertyBlock(mpb, o.i);
            }
            // ölen oyuncunun kaydını temizle
            var dead = new List<PlayerController>();
            foreach (var k in m_SootUntil.Keys) if (k == null) dead.Add(k);
            foreach (var k in dead) m_SootUntil.Remove(k);
        }
    }
}
