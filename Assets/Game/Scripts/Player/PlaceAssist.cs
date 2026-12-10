// [v0.15.1] [E] Yerleştir: elde/ikili taşınan büyük eşya (varil, fıçı, sandık, kurulum parçası…) bir yuvaya yakınken ve ona
// bakarken [E] ile kendiliğinden yerine oturur — kaldırıp nişan alıp bırakmak gerekmez. Sunucu yetkili: sahip istek yollar
// (PlayerCarry.RequestPlace), sunucu aynı hesabı (daha toleranslı) yeniden yapar, eşyayı kısa bir yay tween'iyle yuvaya kaydırır;
// sonra mevcut kabul mantıkları aynen çalışır (yük/ray arabası kasası, kızak, mancınık sepeti = LoadServer, teslim sandığı =
// DeliveryChest [E] teslimi). Eski "bırakınca kabul" yolları değişmedi. Kurulum noktaları (InstallPoint) zaten [E basılı] ile takılır.
using Fener.Core;
using Fener.Gameplay;
using Fener.Items;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Player
{
    public enum PlaceKind : byte { None = 0, HandCart = 1, RailCart = 2, Sled = 3, Catapult = 4, Chest = 5 }

    public struct PlaceSpot
    {
        public PlaceKind kind;
        public NetworkObject target;
        /// <summary>Eşyanın kütle merkezinin varacağı nokta (dünya).</summary>
        public Vector3 point;
        public Quaternion rot;
        public Transform follow;
        /// <summary>Gösterge halkasının zemini (dünya y) ve yarıçapı.</summary>
        public float floorY, ringRadius;
        public bool Valid => kind != PlaceKind.None && target != null;
    }

    public static class PlaceAssist
    {
        const float MaxDist = 3.1f, MaxAngle = 60f, ServerSlack = 1.6f, TweenTime = 0.38f;
        static readonly RaycastHit[] s_Hits = new RaycastHit[16];

        /// <summary>Bu eşya için en uygun yerleştirme yuvası (sahipte her kare; sunucuda doğrulama için facing=false).</summary>
        public static bool Find(PlayerController p, Grabbable g, out PlaceSpot best)
        {
            best = default;
            if (p == null || g == null || !g.IsSpawned || g.IsExternallyControlled || p.IsGhost) return false;
            if (!g.IsHeldBy(p.OwnerClientId)) return false;
            float bestScore = float.MaxValue;
            bool big = !HeldItemView.IsHandHeld(g);
            if (big)
            {
                var carts = HandCart.All;
                for (int i = 0; i < carts.Count; i++)
                {
                    var c = carts[i];
                    if (c == null || !c.IsSpawned || c.IsTipped) continue;
                    Consider(p, g, BedSpot(PlaceKind.HandCart, c.NetworkObject, c.transform, g), true, 0f, ref best, ref bestScore);
                }
                var rc = RailCart.Instance;
                if (rc != null && rc.IsSpawned && rc.CartTransform != null && Mathf.Abs(rc.Speed) < 0.6f && rc.CartTransform.gameObject.activeInHierarchy)
                    Consider(p, g, BedSpot(PlaceKind.RailCart, rc.NetworkObject, rc.CartTransform, g), true, 0f, ref best, ref bestScore);
                var sl = Sled.Instance;
                if (sl != null && sl.IsSpawned && sl.IsComplete && sl.CurMode == Sled.Mode.Docked && sl.SledTransform != null && sl.SledTransform.gameObject.activeInHierarchy)
                    Consider(p, g, SledSpot(sl, g), true, 0f, ref best, ref bestScore);
            }
            var cat = BarrelCatapult.Instance;
            var fc = g.GetComponent<FuelContainer>();
            if (cat != null && cat.IsSpawned && fc != null && !fc.IsEmpty && cat.IsComplete && !cat.IsLoaded && !cat.HasRider && !cat.IsFiring)
            {
                var s = new PlaceSpot { kind = PlaceKind.Catapult, target = cat.NetworkObject, point = cat.SeatPosition + Vector3.up * 0.3f, rot = Quaternion.identity, floorY = cat.SeatPosition.y, ringRadius = 0.55f };
                Consider(p, g, s, true, 0f, ref best, ref bestScore);
            }
            var chest = DeliveryChest.Instance;
            if (chest != null && chest.IsSpawned && g.GetComponent<ValuableItem>() != null && chest.CanInteract(p))
            {
                Vector3 cp = chest.transform.position;
                var s = new PlaceSpot { kind = PlaceKind.Chest, target = chest.NetworkObject, point = cp + Vector3.up * 0.6f, rot = Quaternion.identity, floorY = cp.y + 0.05f, ringRadius = 0.8f };
                Consider(p, g, s, true, 0f, ref best, ref bestScore);
            }
            return best.Valid;
        }

        static void Consider(PlayerController p, Grabbable g, PlaceSpot s, bool facing, float slack, ref PlaceSpot best, ref float bestScore)
        {
            if (!s.Valid) return;
            Vector3 d = s.point - p.transform.position; d.y = 0f;
            float dist = d.magnitude;
            float max = MaxDist + Mathf.Clamp(g.ApproxRadius * 0.5f, 0f, 0.6f) + slack;
            if (dist > max) return;
            if (Mathf.Abs(s.point.y - (p.transform.position.y + 0.8f)) > 2.2f + slack) return;
            float ang = 0f;
            if (facing && dist > 0.9f)
            {
                Vector3 look = p.Look != null ? p.Look.LookDirection : p.transform.forward; look.y = 0f;
                ang = Vector3.Angle(look, d);
                if (ang > MaxAngle) return;
            }
            float score = dist + ang / 45f;
            if (score < bestScore) { bestScore = score; best = s; }
        }

        static float HalfHeight(Grabbable g)
        {
            // yatay oturuşta yarı yükseklik: collider sınırlarının yerel Y'si (kabaca)
            float h = g.ApproxRadius * 0.62f;
            var t = g.transform;
            bool any = false; float maxY = 0f, minY = 0f;
            foreach (var c in g.Colliders)
            {
                if (c == null || c.isTrigger) continue;
                Bounds b = c.bounds; // dünya: yaklaşık
                Vector3 lc = t.InverseTransformVector(b.extents);
                float e = Mathf.Abs(lc.y);
                float cy = t.InverseTransformPoint(b.center).y;
                if (!any) { maxY = cy + e; minY = cy - e; any = true; } else { maxY = Mathf.Max(maxY, cy + e); minY = Mathf.Min(minY, cy - e); }
            }
            if (any) h = Mathf.Clamp((maxY - minY) * 0.5f, 0.08f, 1.0f);
            return h;
        }

        static PlaceSpot BedSpot(PlaceKind kind, NetworkObject no, Transform cart, Grabbable g)
        {
            // Item_HandCart kasası: taban üstü y≈0.56, iç 1.0 × 1.4 m (yük ve ray arabası aynı görsel)
            float h = HalfHeight(g);
            Vector3 floor = cart.TransformPoint(new Vector3(0f, 0.56f, 0.05f));
            float surf = SurfaceBelow(floor + cart.up * 1.8f, cart.up, Mathf.Clamp(g.ApproxRadius * 0.4f, 0.1f, 0.35f), 1.8f, g, floor);
            Vector3 point = floor + cart.up * (surf + h + 0.06f);
            Quaternion rot = Quaternion.LookRotation(Vector3.ProjectOnPlane(cart.forward, Vector3.up).sqrMagnitude > 0.01f ? Vector3.ProjectOnPlane(cart.forward, Vector3.up) : Vector3.forward, Vector3.up);
            return new PlaceSpot { kind = kind, target = no, point = point, rot = rot, follow = cart, floorY = floor.y + surf + 0.02f, ringRadius = Mathf.Clamp(g.ApproxRadius * 0.75f, 0.3f, 0.55f) };
        }

        static PlaceSpot SledSpot(Sled sl, Grabbable g)
        {
            var t = sl.SledTransform;
            float h = HalfHeight(g);
            Vector3 floor = t.position + t.up * 0.2f;
            float surf = SurfaceBelow(floor + t.up * 1.6f, t.up, Mathf.Clamp(g.ApproxRadius * 0.4f, 0.1f, 0.35f), 1.6f, g, floor);
            surf = Mathf.Min(surf, 0.6f);
            Vector3 point = floor + t.up * (surf + h + 0.06f);
            Quaternion rot = Quaternion.LookRotation(Vector3.ProjectOnPlane(t.forward, Vector3.up).sqrMagnitude > 0.01f ? Vector3.ProjectOnPlane(t.forward, Vector3.up) : Vector3.forward, Vector3.up);
            return new PlaceSpot { kind = PlaceKind.Sled, target = sl.NetworkObject, point = point, rot = rot, follow = t, floorY = floor.y + surf + 0.02f, ringRadius = Mathf.Clamp(g.ApproxRadius * 0.75f, 0.3f, 0.55f) };
        }

        /// <summary>Kasada başka eşya varsa üstüne koy: yukarıdan aşağı küre taraması (kendisi hariç). Dönüş: tabandan yükseklik (≥0).</summary>
        static float SurfaceBelow(Vector3 from, Vector3 up, float radius, float len, Grabbable self, Vector3 floor)
        {
            int mask = (1 << Layers.Item) | (1 << Layers.Default);
            int n = Physics.SphereCastNonAlloc(from, radius, -up, s_Hits, len, mask, QueryTriggerInteraction.Ignore);
            float best = 0f;
            for (int i = 0; i < n; i++)
            {
                var h = s_Hits[i];
                if (h.collider == null || h.distance <= 0f) continue;
                var gg = h.collider.GetComponentInParent<Grabbable>();
                if (gg == null || gg == self) continue; // yalnız kasadaki diğer eşyalar (kasanın kendisi = taban)
                float above = Vector3.Dot(h.point - floor, up);
                if (above > best) best = above;
            }
            return Mathf.Clamp(best, 0f, 1.2f);
        }

        // ---------------------------------------------------------------- ipucu
        public static string Prompt(PlaceSpot s, Grabbable g)
        {
            string target;
            switch (s.kind)
            {
                case PlaceKind.HandCart: target = Loc.T("place.cart"); break;
                case PlaceKind.RailCart: target = Loc.T("place.rail"); break;
                case PlaceKind.Sled: target = Loc.T("place.sled"); break;
                case PlaceKind.Catapult: target = Loc.T("place.catapult"); break;
                case PlaceKind.Chest: target = Loc.T("place.chest"); break;
                default: target = ""; break;
            }
            return Loc.F("it.place", g != null ? g.LocalizedName : "", target);
        }

        /// <summary>Bakılan etkileşim bu yuvanın kendi tetiği mi (sepet/sandık/araba)? O zaman yerleştirme öne geçer.</summary>
        public static bool IsSameTarget(IInteractable inter)
        {
            var c = inter as Component;
            if (c == null) return false;
            return inter is CatapultControl || inter is DeliveryChest || c.GetComponentInParent<HandCart>() != null
                || c.GetComponentInParent<RailCart>() != null || c.GetComponentInParent<Sled>() != null;
        }

        // ---------------------------------------------------------------- sunucu
        /// <summary>SUNUCU: doğrula ve yerleştir.</summary>
        public static bool ExecuteServer(PlayerController p, Grabbable g, PlaceKind kind, NetworkObject target)
        {
            if (p == null || g == null || target == null || !g.IsSpawned || !g.IsHeldBy(p.OwnerClientId) || p.IsGhost) return false;
            if (p.Ragdoll != null && p.Ragdoll.IsDown) return false;
            PlaceSpot s = default;
            switch (kind)
            {
                case PlaceKind.HandCart:
                {
                    var c = (target.GetComponent<HandCart>() ?? target.GetComponentInChildren<HandCart>(true));
                    if (c == null || c.IsTipped || HeldItemView.IsHandHeld(g)) return false;
                    s = BedSpot(kind, target, c.transform, g); break;
                }
                case PlaceKind.RailCart:
                {
                    var rc = (target.GetComponent<RailCart>() ?? target.GetComponentInChildren<RailCart>(true));
                    if (rc == null || rc.CartTransform == null || Mathf.Abs(rc.Speed) > 1f || HeldItemView.IsHandHeld(g)) return false;
                    s = BedSpot(kind, target, rc.CartTransform, g); break;
                }
                case PlaceKind.Sled:
                {
                    var sl = (target.GetComponent<Sled>() ?? target.GetComponentInChildren<Sled>(true));
                    if (sl == null || !sl.IsComplete || sl.CurMode != Sled.Mode.Docked || sl.SledTransform == null || HeldItemView.IsHandHeld(g)) return false;
                    s = SledSpot(sl, g); break;
                }
                case PlaceKind.Catapult:
                {
                    var cat = (target.GetComponent<BarrelCatapult>() ?? target.GetComponentInChildren<BarrelCatapult>(true));
                    var fc = g.GetComponent<FuelContainer>();
                    if (cat == null || fc == null) { Debug.Log($"[FENER] Yerleştir/mancınık RED: {(cat == null ? "mancınık yok" : "yakıt kabı değil")}"); return false; }
                    float cd = FlatDist(p.transform.position, cat.SeatPosition);
                    if (cd > MaxDist + 1f + ServerSlack) { Debug.Log($"[FENER] Yerleştir/mancınık RED: uzak {cd:F2} m"); return false; }
                    bool ok = cat.LoadServer(fc, p.OwnerClientId); // sepete oturtur (mevcut mantık)
                    if (!ok) Debug.Log($"[FENER] Yerleştir/mancınık RED: LoadServer false (boş {fc.IsEmpty}, dolu {cat.IsLoaded}, binici {cat.HasRider}, ateşte {cat.IsFiring}, kurulu {cat.IsComplete}, dış kontrol {g.IsExternallyControlled}, cepte {g.IsPocketed})");
                    return ok;
                }
                case PlaceKind.Chest:
                {
                    var chest = (target.GetComponent<DeliveryChest>() ?? target.GetComponentInChildren<DeliveryChest>(true));
                    if (chest == null || !chest.CanInteract(p)) return false;
                    chest.OnInteractServer(p.OwnerClientId); // mevcut [E] teslimi (6 m doğrulaması içinde)
                    return true;
                }
                default: return false;
            }
            if (!s.Valid) return false;
            if (FlatDist(p.transform.position, s.point) > MaxDist + 1f + ServerSlack) return false;
            if (!g.PlaceTweenServer(s.point, s.rot, s.follow, TweenTime)) return false;
            Sfx.PlayNet(Sfx.Drop, s.point);
            return true;
        }

        static float FlatDist(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        // ---------------------------------------------------------------- gösterge (sahipte yerel)
        static LineRenderer s_Ring;
        const int RingSegs = 40;

        public static void ShowMarker(bool on, PlaceSpot s)
        {
            if (!on || !s.Valid) { if (s_Ring != null && s_Ring.enabled) s_Ring.enabled = false; return; }
            if (s_Ring == null) s_Ring = CreateRing();
            if (s_Ring == null) return;
            s_Ring.enabled = true;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f);
            float r = s.ringRadius * (1f + 0.06f * pulse);
            Vector3 c = new Vector3(s.point.x, s.floorY + 0.03f, s.point.z);
            for (int i = 0; i < RingSegs; i++)
            {
                float a = i * Mathf.PI * 2f / RingSegs;
                s_Ring.SetPosition(i, c + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
            }
            var col = new Color(1f, 0.82f, 0.38f, 0.45f + 0.35f * pulse);
            s_Ring.startColor = col; s_Ring.endColor = col;
        }

        static LineRenderer CreateRing()
        {
            var baseMat = ParticlePresets.ResolveMaterial(ParticlePresets.MatSparkle);
            if (baseMat == null) return null;
            var go = new GameObject("PlaceMarker");
            var lr = go.AddComponent<LineRenderer>();
            var m = new Material(baseMat) { name = "Mat_PlaceMarker" };
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", Texture2D.whiteTexture);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", Texture2D.whiteTexture);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.renderQueue = 3000;
            lr.sharedMaterial = m;
            lr.loop = true;
            lr.useWorldSpace = true;
            lr.positionCount = RingSegs;
            lr.widthMultiplier = 0.05f;
            lr.numCornerVertices = 2;
            lr.alignment = LineAlignment.View;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.enabled = false;
            return lr;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Ring = null; }
    }
}
