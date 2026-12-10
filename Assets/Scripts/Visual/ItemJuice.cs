// [v0.15.2 JUICE] Eşya etkileşim geri bildirimi — TAMAMEN YEREL görsel (her istemci kendi hesaplar; ağ trafiği/oyun durumu yok):
//  1) "Tok" oturma: bırakılan/fırlatılan/[E] ile yerleştirilen eşya (ve yere atılan alet) birkaç saniye izlenir; yere/yuvaya
//     çarpıp durduğu an (konum farkından düşüş hızı) kısa squash-stretch + yere paralel toz halkası. Squash gerçek transform'a
//     DOKUNMAZ (ağ nesnesi/çarpıştırıcı): eşyanın renderer'ları kısa süre forceRenderingOff ile gizlenir, aynı mesh'ler
//     Graphics.RenderMesh ile ezilmiş matrisle çizilir. Ses: sunucunun mevcut çarpma/yerleşme sesi (Sfx) zaten çalıyor.
//  2) Cebe/çantaya alma: eşya bulunduğu yerden oyuncuya doğru küçülerek uçar (sahipte kameranın altına, diğerlerinde göğse).
// Kare başı GC yok (listeler havuzlanır; ayırma yalnız olay anında).
using System.Collections.Generic;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fener.Visual
{
    [DefaultExecutionOrder(300)] // HeldItemView'den (250) sonra
    public class ItemJuice : MonoBehaviour
    {
        // ---------------------------------------------------------------- ayarlanabilir değerler
        /// <summary>Bırakıldıktan sonra iniş için izleme süresi (sn).</summary>
        public static float TrackSeconds = 4f;
        /// <summary>İniş sayılacak en düşük düşüş hızı (m/sn).</summary>
        public static float LandMinSpeed = 1.4f;
        /// <summary>Squash süresi (sn) ve şiddet aralığı (hafif → sert iniş).</summary>
        public static float SquashTime = 0.28f, SquashMin = 0.07f, SquashMax = 0.16f;
        /// <summary>Squash'ın çizileceği en uzak mesafe (m; uzakta sadece toz).</summary>
        public static float SquashMaxDistance = 35f;
        /// <summary>Cebe uçuş süresi (sn).</summary>
        public static float FlyTime = 0.3f;

        const int MaxTracks = 24, MaxFlies = 6;

        class Track
        {
            public Transform t; public Grabbable g; public ToolItem tool;
            public float until, peak, cool, squashT = -1f, amount;
            public Vector3 last, pivotLocal; public bool hasLast;
            public readonly List<MeshRenderer> rends = new List<MeshRenderer>();
            public readonly List<MeshRenderer> hidden = new List<MeshRenderer>();
            public readonly List<Mesh> hiddenMesh = new List<Mesh>();
        }

        class Fly
        {
            public ulong owner; public float t; public Vector3 start; public Quaternion startRot; public Vector3 axis;
            public readonly List<Mesh> meshes = new List<Mesh>();
            public readonly List<Material[]> mats = new List<Material[]>();
            public readonly List<Matrix4x4> rel = new List<Matrix4x4>();
            public readonly List<int> layers = new List<int>();
        }

        static ItemJuice s_Inst;
        static readonly List<MeshRenderer> s_Tmp = new List<MeshRenderer>();
        readonly List<Track> m_Tracks = new List<Track>();
        readonly Stack<Track> m_TrackPool = new Stack<Track>();
        readonly List<Fly> m_Flies = new List<Fly>();
        readonly Stack<Fly> m_FlyPool = new Stack<Fly>();
        MaterialPropertyBlock m_Mpb;
        Object m_LastFlyItem; float m_LastFlyTime = -10f;

        static ItemJuice Inst
        {
            get
            {
                if (s_Inst != null) return s_Inst;
                if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null; // grafik yok (batch sunucu)
                var go = new GameObject("ItemJuice") { hideFlags = HideFlags.DontSave };
                s_Inst = go.AddComponent<ItemJuice>();
                return s_Inst;
            }
        }

        void Awake() { m_Mpb = new MaterialPropertyBlock(); }

        // [v0.15.5] kesin temizlik: eşya despawn (teslim/ateş/kırılma) → izleme o karede biter, gizlenen renderer'lar geri açılır;
        // bileşen kapanınca / sahne boşalınca tüm izlemeler ve uçan kopyalar bırakılır (hiçbir kopya asılı kalmaz).
        void OnEnable()
        {
            Grabbable.OnAnyDespawned += HandleDespawned;
            UnityEngine.SceneManagement.SceneManager.sceneUnloaded += HandleSceneUnloaded;
        }

        void OnDisable()
        {
            Grabbable.OnAnyDespawned -= HandleDespawned;
            UnityEngine.SceneManagement.SceneManager.sceneUnloaded -= HandleSceneUnloaded;
            ClearAll();
        }

        void OnDestroy()
        {
            ClearAll();
            if (s_Inst == this) s_Inst = null;
        }

        void HandleDespawned(Grabbable g)
        {
            if (ReferenceEquals(g, null)) return;
            for (int i = m_Tracks.Count - 1; i >= 0; i--) if (ReferenceEquals(m_Tracks[i].g, g)) EndTrack(i);
        }

        void HandleSceneUnloaded(UnityEngine.SceneManagement.Scene s) { ClearAll(); }

        void ClearAll()
        {
            for (int i = m_Tracks.Count - 1; i >= 0; i--) EndTrack(i);
            for (int i = m_Flies.Count - 1; i >= 0; i--) { m_FlyPool.Push(m_Flies[i]); m_Flies.RemoveAt(i); }
            m_LastFlyItem = null;
        }

        /// <summary>[v0.15.5] test/teşhis: şu an squash kopyası çizilen (gerçek renderer'ı gizli) iz sayısı + uçan kopya sayısı.</summary>
        public static int ActiveCopyCount
        {
            get
            {
                if (s_Inst == null) return 0;
                int n = s_Inst.m_Flies.Count;
                foreach (var t in s_Inst.m_Tracks) if (t.squashT >= 0f || t.hidden.Count > 0) n++;
                return n;
            }
        }

        /// <summary>[v0.15.5] Bu eşya için squash kopyası / gizlenmiş renderer var mı?</summary>
        public static bool HasCopyOf(Grabbable g)
        {
            if (s_Inst == null || ReferenceEquals(g, null)) return false;
            foreach (var t in s_Inst.m_Tracks) if (ReferenceEquals(t.g, g) && (t.squashT >= 0f || t.hidden.Count > 0)) return true;
            return false;
        }

        // ---------------------------------------------------------------- API
        /// <summary>Tüm istemcilerde: eşya elden çıktı (tutan kalmadı, cepte değil) — inişini izle.</summary>
        public static void TrackRelease(Grabbable g)
        {
            if (g == null || !g.IsSpawned || g.IsHeld || g.IsPocketed) return;
            var j = Inst; if (j != null) j.BeginTrack(g.transform, g, null);
        }

        /// <summary>Tüm istemcilerde: alet bırakıldı/fırlatıldı — inişini izle.</summary>
        public static void TrackRelease(ToolItem tool)
        {
            if (tool == null || !tool.IsSpawned || tool.IsHeld) return;
            var j = Inst; if (j != null) j.BeginTrack(tool.transform, null, tool);
        }

        /// <summary>Tüm istemcilerde: eşya bir oyuncunun envanterine girdi — o oyuncuya doğru küçülerek uçan kopya.
        /// Eşyanın renderer'ları henüz gizlenmeden (ya da gizlenme anında) çağrılmalı.</summary>
        public static void PocketFly(Component item, ulong ownerClientId)
        {
            if (item == null) return;
            var j = Inst; if (j != null) j.BeginFly(item, ownerClientId);
        }

        // ---------------------------------------------------------------- iniş izleme
        void BeginTrack(Transform t, Grabbable g, ToolItem tool)
        {
            for (int i = 0; i < m_Tracks.Count; i++)
                if (m_Tracks[i].t == t) { m_Tracks[i].until = Time.time + TrackSeconds; return; }
            if (m_Tracks.Count >= MaxTracks) EndTrack(0);
            var tr = m_TrackPool.Count > 0 ? m_TrackPool.Pop() : new Track();
            tr.t = t; tr.g = g; tr.tool = tool;
            tr.until = Time.time + TrackSeconds; tr.peak = 0f; tr.cool = 0f; tr.squashT = -1f; tr.hasLast = false;
            tr.rends.Clear();
            t.GetComponentsInChildren(true, tr.rends);
            m_Tracks.Add(tr);
        }

        void EndTrack(int i)
        {
            var tr = m_Tracks[i];
            RestoreHidden(tr);
            tr.t = null; tr.g = null; tr.tool = null; tr.rends.Clear();
            m_Tracks.RemoveAt(i);
            m_TrackPool.Push(tr);
        }

        static void RestoreHidden(Track tr)
        {
            for (int k = 0; k < tr.hidden.Count; k++) { var r = tr.hidden[k]; if (r != null) r.forceRenderingOff = false; }
            tr.hidden.Clear(); tr.hiddenMesh.Clear();
            tr.squashT = -1f;
        }

        static bool StillFree(Track tr)
        {
            if (tr.t == null) return false;
            if (tr.g != null) return tr.g.IsSpawned && !tr.g.IsHeld && !tr.g.IsPocketed;
            if (tr.tool != null) return tr.tool.IsSpawned && !tr.tool.IsHeld;
            return false;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            float now = Time.time;
            Camera cam = Camera.main;
            Vector3 camPos = cam != null ? cam.transform.position : Vector3.zero;

            for (int i = m_Tracks.Count - 1; i >= 0; i--)
            {
                var tr = m_Tracks[i];
                if (!StillFree(tr)) { EndTrack(i); continue; }
                bool squashing = tr.squashT >= 0f;
                if (!squashing && now > tr.until) { EndTrack(i); continue; }
                // [v0.15.5] güvenlik zaman aşımı: izleme süresi + squash payını aşan iz her durumda biter (gizli renderer kalmaz)
                if (now > tr.until + SquashTime + 1f) { EndTrack(i); continue; }
                try { StepTrack(tr, dt, now, cam, camPos); }
                catch (System.Exception e) { Debug.LogException(e); EndTrack(i); }
            }

            for (int i = m_Flies.Count - 1; i >= 0; i--)
                if (!DrawFly(m_Flies[i], dt)) { var f = m_Flies[i]; m_Flies.RemoveAt(i); m_FlyPool.Push(f); }
        }

        void StepTrack(Track tr, float dt, float now, Camera cam, Vector3 camPos)
        {
            Vector3 pos = tr.t.position;
            if (!tr.hasLast || dt <= 1e-5f) { tr.last = pos; tr.hasLast = true; }
            else
            {
                Vector3 d = pos - tr.last;
                tr.last = pos;
                if (d.sqrMagnitude > 9f) tr.peak = 0f; // ışınlanma
                else
                {
                    float vy = d.y / dt;
                    tr.peak = Mathf.Max(tr.peak * Mathf.Exp(-5f * dt), -vy);
                    if (vy > -0.5f && tr.peak > LandMinSpeed && now >= tr.cool)
                    {
                        Land(tr, tr.peak, cam != null && (camPos - pos).sqrMagnitude < SquashMaxDistance * SquashMaxDistance);
                        tr.peak = 0f; tr.cool = now + 0.3f;
                    }
                }
            }

            if (tr.squashT >= 0f) DrawSquash(tr, dt);
        }

        void Land(Track tr, float speed, bool squash)
        {
            float s01 = Mathf.Clamp01((speed - 1.5f) / 6f);
            // birleşik sınır (görünür mesh'ler)
            bool any = false; Bounds b = default;
            for (int k = 0; k < tr.rends.Count; k++)
            {
                var r = tr.rends[k];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            Vector3 bottom = any ? new Vector3(b.center.x, b.min.y, b.center.z) : tr.t.position;
            float radius = any ? Mathf.Max(b.extents.x, b.extents.z) : 0.25f;
            HitFx.Dust(bottom, radius * 0.8f, 4 + Mathf.RoundToInt(8f * s01), true);
            if (!squash || !any) return;

            tr.amount = Mathf.Lerp(SquashMin, SquashMax, s01);
            tr.pivotLocal = tr.t.InverseTransformPoint(bottom);
            tr.squashT = 0f;
            // gizle (zaten başka sistemce gizlenmiş olanlara dokunma)
            for (int k = 0; k < tr.rends.Count; k++)
            {
                var r = tr.rends[k];
                if (r == null || !r.enabled || r.forceRenderingOff || !r.gameObject.activeInHierarchy) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                r.forceRenderingOff = true;
                tr.hidden.Add(r); tr.hiddenMesh.Add(mf.sharedMesh);
            }
        }

        void DrawSquash(Track tr, float dt)
        {
            tr.squashT += dt;
            float u = tr.squashT / Mathf.Max(0.05f, SquashTime);
            if (u >= 1f || tr.hidden.Count == 0) { RestoreHidden(tr); return; }
            // ezil → hafif uza → otur (sönümlü)
            float s = tr.amount * (1f - u) * (1f - u) * Mathf.Cos(u * Mathf.PI * 2.6f);
            Vector3 p = tr.t.TransformPoint(tr.pivotLocal);
            Matrix4x4 m = Matrix4x4.TRS(p, Quaternion.identity, new Vector3(1f + s * 0.5f, 1f - s, 1f + s * 0.5f)) * Matrix4x4.Translate(-p);
            for (int k = 0; k < tr.hidden.Count; k++)
            {
                var r = tr.hidden[k]; var mesh = tr.hiddenMesh[k];
                if (r == null || mesh == null) continue;
                if (!r.enabled) continue;
                DrawRenderer(r, mesh, m * r.localToWorldMatrix);
            }
        }

        void DrawRenderer(MeshRenderer r, Mesh mesh, Matrix4x4 mtx)
        {
            var mats = r.sharedMaterials;
            bool mpb = r.HasPropertyBlock();
            if (mpb) r.GetPropertyBlock(m_Mpb);
            int n = Mathf.Min(mats.Length, mesh.subMeshCount);
            for (int sm = 0; sm < n; sm++)
            {
                var mat = mats[sm];
                if (mat == null) continue;
                var rp = new RenderParams(mat)
                {
                    layer = r.gameObject.layer,
                    shadowCastingMode = r.shadowCastingMode,
                    receiveShadows = r.receiveShadows,
                    lightProbeUsage = r.lightProbeUsage == LightProbeUsage.Off ? LightProbeUsage.Off : LightProbeUsage.BlendProbes,
                    renderingLayerMask = r.renderingLayerMask,
                };
                if (mpb) rp.matProps = m_Mpb;
                Graphics.RenderMesh(rp, mesh, sm, mtx);
            }
        }

        // ---------------------------------------------------------------- cebe uçuş
        void BeginFly(Component item, ulong owner)
        {
            if (item == m_LastFlyItem && Time.time - m_LastFlyTime < 0.5f) return; // sunucu+istemci yolu çift tetiklemesin
            m_LastFlyItem = item; m_LastFlyTime = Time.time;
            if (m_Flies.Count >= MaxFlies) { m_FlyPool.Push(m_Flies[0]); m_Flies.RemoveAt(0); }
            var root = item.transform;
            var f = m_FlyPool.Count > 0 ? m_FlyPool.Pop() : new Fly();
            f.meshes.Clear(); f.mats.Clear(); f.rel.Clear(); f.layers.Clear();
            f.owner = owner; f.t = 0f; f.start = root.position; f.startRot = root.rotation;
            f.axis = Random.onUnitSphere;
            Matrix4x4 inv = Matrix4x4.TRS(root.position, root.rotation, Vector3.one).inverse;
            s_Tmp.Clear();
            root.GetComponentsInChildren(true, s_Tmp);
            for (int i = 0; i < s_Tmp.Count; i++)
            {
                var r = s_Tmp[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                f.meshes.Add(mf.sharedMesh); f.mats.Add(r.sharedMaterials); f.rel.Add(inv * r.localToWorldMatrix); f.layers.Add(r.gameObject.layer);
            }
            s_Tmp.Clear();
            if (f.meshes.Count == 0) { m_FlyPool.Push(f); return; }
            m_Flies.Add(f);
        }

        bool DrawFly(Fly f, float dt)
        {
            f.t += dt;
            float u = f.t / Mathf.Max(0.05f, FlyTime);
            if (u >= 1f) return false;
            var pc = PlayerController.Get(f.owner);
            if (pc == null) return false;
            Vector3 target;
            var look = pc.IsOwner ? pc.Look : null;
            Transform cam = look != null ? (look.Camera != null ? look.Camera.transform : look.CameraRoot) : null;
            if (cam != null) target = cam.position + cam.rotation * new Vector3(0.12f, -0.5f, 0.3f);
            else target = pc.transform.position + Vector3.up * 0.95f;

            float e = u * u; // hızlanarak "emilir"
            Vector3 pos = Vector3.Lerp(f.start, target, e) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * 0.22f);
            float scale = u < 0.15f ? Mathf.Lerp(1f, 1.15f, u / 0.15f) : Mathf.Lerp(1.15f, 0.08f, Mathf.SmoothStep(0f, 1f, (u - 0.15f) / 0.85f));
            Quaternion rot = Quaternion.AngleAxis(u * 220f, f.axis) * f.startRot;
            Matrix4x4 w = Matrix4x4.TRS(pos, rot, Vector3.one * scale);
            for (int i = 0; i < f.meshes.Count; i++)
            {
                var mesh = f.meshes[i]; var mats = f.mats[i];
                if (mesh == null || mats == null) continue;
                Matrix4x4 m = w * f.rel[i];
                int n = Mathf.Min(mats.Length, mesh.subMeshCount);
                for (int sm = 0; sm < n; sm++)
                {
                    if (mats[sm] == null) continue;
                    var rp = new RenderParams(mats[sm]) { layer = f.layers[i], shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, lightProbeUsage = LightProbeUsage.BlendProbes };
                    Graphics.RenderMesh(rp, mesh, sm, m);
                }
            }
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Inst = null; s_Tmp.Clear(); }
    }
}
