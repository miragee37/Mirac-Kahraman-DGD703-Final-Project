// [M2 sanat] Kamp ateşi, dal/odun noktaları, yakıt boru hattı (5 kazık), büyük depo, kit sandığı, varil mancınığı ve yakalama ağı
// için dünya koordinatları. Editördeki StationGen (mesh/prefab) ve IslandLayout (yerleşim) BU tabloyu kullanır; oynanış kodu da aynı
// tablodan okur (ağ objelerini bu noktalara koyar). Tüm değerler metre; yaw = derece (Y ekseni, 0 = +Z).
using System.Collections.Generic;
using UnityEngine;

namespace Fener.Visual
{
    public static class StationAnchors
    {
        static Vector3 G(float x, float z) => new Vector3(x, IslandShape.MeshHeight(x, z), z);
        /// <summary>from → to yönüne bakan yaw (derece).</summary>
        public static float YawTo(Vector3 from, Vector3 to) { Vector3 d = to - from; return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }

        // ================================================================ KAMP ATEŞİ (kulübenin batı-ön köşesi)
        public static Vector3 Campfire => G(-10.5f, -74.0f);
        /// <summary>Önerilen ısınma / hortlak dondurma yarıçapı (oynanış ayarı).</summary>
        public const float CampfireWarmRadius = 4.5f;
        /// <summary>Ateşin etrafındaki oturaklar: (prefab adı, dünya açısı derece [0=+X, 90=+Z], yarıçap). Oturak -Z'si ateşe bakar.</summary>
        public static readonly (string prefab, float angleDeg, float radius)[] CampfireSeats =
        {
            ("LogBench", 168f, 2.35f), ("LogBench", 258f, 2.35f), ("SitStump", 95f, 2.15f), ("SitStump", 318f, 2.2f),
        };
        public static Vector3 CampfireSeatPos(int i)
        {
            var s = CampfireSeats[i]; Vector3 c = Campfire; float a = s.angleDeg * Mathf.Deg2Rad;
            return G(c.x + Mathf.Cos(a) * s.radius, c.z + Mathf.Sin(a) * s.radius);
        }
        /// <summary>Oturak yaw'ı: yerel +Z ateşten DIŞARI (oturan -Z'ye, ateşe bakar).</summary>
        public static float CampfireSeatYaw(int i) => YawTo(Campfire, CampfireSeatPos(i));

        // ---- [easter egg] ŞİŞ SEPETİ: iki kütük bankın (168° ve 258°) arasındaki boşlukta (213°), oturak/patika kapatmaz.
        public const float SkewerBasketAngleDeg = 213f, SkewerBasketRadius = 2.5f;
        public static Vector3 SkewerBasket
        {
            get { Vector3 c = Campfire; float a = SkewerBasketAngleDeg * Mathf.Deg2Rad; return G(c.x + Mathf.Cos(a) * SkewerBasketRadius, c.z + Mathf.Sin(a) * SkewerBasketRadius); }
        }
        /// <summary>Sepet yerel -Z'si ateşe bakar (sarkan bez ateş tarafında).</summary>
        public static float SkewerBasketYaw => YawTo(Campfire, SkewerBasket);
        /// <summary>Önerilen "sepetten şiş al" erişimi: sepetten bu mesafedeki oturak/oyuncu [E] ile alabilir (iki bankın yakın uçları ~1.0–1.5 m).</summary>
        public const float SkewerBasketReach = 2.0f;

        // ================================================================ DAL / ODUN DOĞMA NOKTALARI
        // Patikalardan 4.2 m içeride (ağaçlar patikaya 6.5 m'den yakın konmaz → ağaç gövdesine denk gelmez).
        static readonly (int path, int seg, float t, int side)[] s_WoodDefs =
        {
            (0, 2, 0.5f, 1), (0, 3, 0.5f, -1), (0, 4, 0.3f, 1), (0, 4, 0.8f, -1), (0, 5, 0.5f, 1), (0, 7, 0.4f, -1), (0, 8, 0.6f, -1),
            (1, 0, 0.5f, 1), (1, 1, 0.5f, -1), (1, 2, 0.6f, 1),
            (2, 0, 0.6f, -1), (2, 1, 0.5f, 1), (2, 2, 0.5f, -1),
            (3, 1, 0.5f, 1),
        };
        static Vector3[] s_Wood;
        /// <summary>~16 yer noktası (zemin yüksekliği dahil). Dal/odun buralarda doğar.</summary>
        public static Vector3[] FirewoodSpots
        {
            get
            {
                if (s_Wood != null) return s_Wood;
                var list = new List<Vector3>();
                foreach (var d in s_WoodDefs)
                {
                    var p = IslandShape.GetPath(d.path);
                    Vector3 a = p[d.seg], b = p[d.seg + 1];
                    Vector3 dir = b - a; dir.y = 0; dir.Normalize();
                    Vector3 q = Vector3.Lerp(a, b, d.t) + new Vector3(dir.z, 0f, -dir.x) * (4.2f * d.side);
                    list.Add(G(q.x, q.z));
                }
                list.Add(G(-13.8f, -71.0f)); // kamp ateşinin yanı
                list.Add(G(-12.8f, -67.5f)); // kulübenin batısı
                s_Wood = list.ToArray();
                return s_Wood;
            }
        }

        // ================================================================ YAKIT BORU HATTI (ambar depo → fener yakıt ağzı)
        public const int PipeSegments = 5;
        /// <summary>Hangi kazık hangi parçayı ister: true = UZUN boru (2 kişi, 2.5 m), false = kısa boru (1 kişi, 1.2 m).</summary>
        public static readonly bool[] PipeLongPiece = { false, true, false, true, false };
        public const float PipeHeight = 0.42f;   // boru ekseni zeminden yükseklik
        public const float PipeRadius = 0.11f;
        /// <summary>Yer hattı (XZ): depo çıkış flanşı → ambar yamacı → rampa (patikanın 3.2 m doğusu) → fener düzlüğü (yükselme direği).</summary>
        public static readonly Vector2[] PipeRouteXZ =
        {
            new Vector2(47.6f, 14.2f), new Vector2(41.0f, 19.6f), new Vector2(34.0f, 25.6f), new Vector2(29.2f, 30.5f),
            new Vector2(27.4f, 40.2f), new Vector2(20.8f, 48.7f), new Vector2(13.6f, 54.9f), new Vector2(7.4f, 60.6f), new Vector2(7.0f, 63.6f),
        };
        /// <summary>Son kısım havadan gider (oyuncular altından geçer): direk tepesi yüksekliği (zeminden).</summary>
        public const float PipeOverheadHeight = 2.75f;
        /// <summary>Kule dibindeki iniş noktası (XZ) ve yakıt ağzının güney yan yüzüne giren uç (dünya).</summary>
        public static readonly Vector2 PipeDropXZ = new Vector2(4.05f, 68.85f);
        public static Vector3 PipeIntakeEnd => new Vector3(IslandAnchors.FuelIntakePos.x, IslandAnchors.LighthouseBase.y + 0.62f, IslandAnchors.FuelIntakePos.z - 0.4f);

        // ---- depo (çıkış flanşı hattın ilk noktası)
        public const float DepotOutletForward = 1.9f;   // depo merkezinden çıkış flanşına (yerel +Z)
        public static float DepotYaw { get { Vector2 d = PipeRouteXZ[1] - PipeRouteXZ[0]; return Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; } }
        public static Vector3 DepotPos
        {
            get { Vector2 d = (PipeRouteXZ[1] - PipeRouteXZ[0]).normalized; Vector2 c = PipeRouteXZ[0] - d * DepotOutletForward; return G(c.x, c.y); }
        }

        static Vector3[] s_Samples; static int s_PerSeg;
        /// <summary>Yer hattının eşit aralıklı örnekleri (boru ekseni, dünya). Parça k = örnek [k*PerSeg .. (k+1)*PerSeg].</summary>
        public static Vector3[] PipeGroundSamples { get { Ensure(); return s_Samples; } }
        public static int PipeSamplesPerSegment { get { Ensure(); return s_PerSeg; } }

        static void Ensure()
        {
            if (s_Samples != null) return;
            var r = PipeRouteXZ;
            float L = 0f; var cum = new float[r.Length];
            for (int i = 1; i < r.Length; i++) { L += Vector2.Distance(r[i - 1], r[i]); cum[i] = L; }
            int n = Mathf.Max(4, Mathf.CeilToInt(L / PipeSegments / 1.0f)); if ((n & 1) == 1) n++;
            int total = n * PipeSegments;
            var pts = new Vector3[total + 1];
            int e = 1;
            for (int j = 0; j <= total; j++)
            {
                float s = L * j / total;
                while (e < r.Length - 1 && cum[e] < s) e++;
                float t = Mathf.InverseLerp(cum[e - 1], cum[e], s);
                Vector2 p = Vector2.Lerp(r[e - 1], r[e], t);
                pts[j] = new Vector3(p.x, IslandShape.MeshHeight(p.x, p.y) + PipeHeight, p.y);
            }
            // yumuşatma (zemin tümseklerini boru sekmesin), zeminden en az 0.3 m; ilk nokta = depo çıkışı yüksekliği
            for (int pass = 0; pass < 2; pass++)
            {
                var y = new float[pts.Length];
                for (int j = 0; j < pts.Length; j++)
                {
                    float a = pts[Mathf.Max(0, j - 1)].y, b = pts[j].y, c = pts[Mathf.Min(pts.Length - 1, j + 1)].y;
                    y[j] = Mathf.Max((a + b * 2f + c) * 0.25f, IslandShape.MeshHeight(pts[j].x, pts[j].z) + 0.3f);
                }
                for (int j = 0; j < pts.Length; j++) pts[j].y = y[j];
            }
            pts[0].y = DepotPos.y + PipeHeight;
            pts[1].y = Mathf.Max(pts[1].y, (pts[0].y + pts[2].y) * 0.5f);
            s_Samples = pts; s_PerSeg = n;
        }

        /// <summary>Kazık noktası k (0..4): parçanın ortası, ZEMİNDE (borunun tam altı). Prefab kökü buraya, yaw 0 ile konur.</summary>
        public static Vector3 PipeStake(int k)
        {
            Ensure();
            var p = s_Samples[k * s_PerSeg + s_PerSeg / 2];
            return G(p.x, p.z);
        }
        /// <summary>Kazık noktasında hattın yönü (yaw).</summary>
        public static float PipeStakeYaw(int k)
        {
            Ensure();
            int j = k * s_PerSeg + s_PerSeg / 2;
            return YawTo(s_Samples[j - 1], s_Samples[j + 1]);
        }
        /// <summary>Hattın tamamı (yer + hava + yakıt ağzı) — akış efekti için dünya çoklu çizgisi.</summary>
        public static Vector3[] PipeFullPolyline()
        {
            Ensure();
            var l = new List<Vector3>(s_Samples);
            l.AddRange(OverheadPoints());
            return l.ToArray();
        }
        /// <summary>Son kazıktan sonraki hava kısmı: yükselme direği tepesi, kule yanı iniş tepesi, iniş dibi, yakıt ağzı ucu.</summary>
        public static Vector3[] OverheadPoints()
        {
            Ensure();
            Vector3 last = s_Samples[s_Samples.Length - 1];
            float yh = IslandShape.MeshHeight(last.x, last.z) + PipeOverheadHeight;
            Vector3 end = PipeIntakeEnd;
            return new[] { new Vector3(last.x, yh, last.z), new Vector3(PipeDropXZ.x, yh, PipeDropXZ.y), new Vector3(PipeDropXZ.x, end.y, PipeDropXZ.y), end };
        }
        /// <summary>XZ'de yer hattına uzaklık (ağaç/kaya temizliği için).</summary>
        public static float PipeRouteDistance(float x, float z)
        {
            float best = float.MaxValue; var p = new Vector2(x, z);
            var r = PipeRouteXZ;
            for (int i = 1; i < r.Length + 1; i++)
            {
                Vector2 a = r[i - 1], b = i < r.Length ? r[i] : PipeDropXZ;
                Vector2 ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                best = Mathf.Min(best, (a + ab * t - p).magnitude);
            }
            var dp = DepotPos; best = Mathf.Min(best, Mathf.Max(0f, new Vector2(dp.x - x, dp.z - z).magnitude - 1.2f));
            return best;
        }

        // ================================================================ KİT SANDIĞI (ambar kapısının kuzeyi, ağıl içi)
        public static readonly Vector3[] KitCrateSpots = { G(54.2f, 7.6f), G(54.4f, 10.3f), G(57.6f, 11.2f) };
        public const float KitCrateYaw = 90f; // şablonlu ön yüz (yerel -Z) batıya, ağıl girişine bakar

        // ================================================================ VARİL MANCINIĞI + YAKALAMA AĞI
        public static Vector3 CatchNetPos => G(9.6f, 70.5f);
        public static Vector3 CatapultPos => G(60f, 21f);
        /// <summary>Mancınık yerel +Z'si ağa (fener kayalığına) bakar.</summary>
        public static float CatapultYaw => YawTo(CatapultPos, CatchNetPos);
        /// <summary>Ağ yerel -Z'si mancınığa bakar (açık ağız).</summary>
        public static float CatchNetYaw => YawTo(CatapultPos, CatchNetPos);
        public const int CatapultParts = 3; // çerçeve, kol, ağ

        // ================================================================ [M3 sanat] Gece 2 istasyonları
        // Şema: docs/progress/README.md "M3 sanat". Kurulum prefab'ları M2 gibi: kök buraya + yaw; çocuk "Empty" / "Installed".

        // ---- EL SİS DÜDÜĞÜ (kollu, körüklü) — fener düzlüğünün KB'sı, ağzı (yerel +Z) gemi kayalığına bakar
        public static Vector3 FogHornCrankPos => G(-7.2f, 77.0f);
        public static float FogHornCrankYaw => YawTo(FogHornCrankPos, IslandAnchors.ShipRocks);
        /// <summary>Otomatik sis düdüğü kurulumu el düdüğünün AYNI kökünde (saat kutusu + körük yerel -X tarafında).</summary>
        public static Vector3 AutoHornPos => FogHornCrankPos;
        public static float AutoHornYaw => FogHornCrankYaw;
        public const int AutoHornParts = 2;   // saat mekanizması, körük
        /// <summary>Absürt alternatif: MARTI DÜDÜĞÜ (tünek kutusu + gagalanan korna + yem tablası). El düdüğünün ~4.8 m batısı.</summary>
        public static Vector3 GullHornPos => G(-11.6f, 74.9f);
        public static float GullHornYaw => YawTo(GullHornPos, IslandAnchors.ShipRocks);
        public const int GullHornParts = 2;   // tünek kutusu, korna

        // ---- YAĞLAYICI — lamba odası dişlisinin (GearCrankRig) üstüne; kök/yaw = dişli kolu rig'i ile aynı
        public static Vector3 OilerPos => IslandAnchors.GearCrankPos;
        public static float OilerYaw => YawTo(IslandAnchors.GearCrankPos, IslandAnchors.LighthouseTop);
        public const int OilerParts = 2;      // yağ haznesi, damlatma borusu

        // ---- KULE VİNCİ — fener düzlüğünün BATI uçurum kenarı ↔ aşağıdaki batı kumsalı (gemi kayalığı tarafı)
        public static Vector3 CranePos => G(-34.8f, 76.0f);
        /// <summary>Yerel +Z = uçurumdan dışarı (dünya -X, kumsala).</summary>
        public const float CraneYaw = -90f;
        public const float CraneMastHeight = 5.0f;
        public const float CraneReach = 7.0f;
        /// <summary>Makaradan sarkan halatın üst ucu (prefab yerelinde). "Rope" çocuğu burada; Y ölçeği = halat boyu (m).</summary>
        public static readonly Vector3 CraneRopeTopLocal = new Vector3(0f, 5.05f, 7.18f);
        public static Vector3 CraneRopeTop => CranePos + Quaternion.Euler(0f, CraneYaw, 0f) * CraneRopeTopLocal;
        /// <summary>Kumsaldaki yükleme platformu (zemin, merkez). Platform üstü = +CraneBottomDeckH.</summary>
        public static Vector3 CraneBottomPos => G(-42.0f, 76.0f);
        public const float CraneBottomDeckH = 0.38f;
        /// <summary>Kanca pivotundan sepet tabanına (sepet tabanı = kanca - bu).</summary>
        public const float CraneHookToBasket = 1.35f;
        /// <summary>Sepet platforma oturunca halat boyu (en uzun).</summary>
        public static float CraneRopeMax => CraneRopeTop.y - (CraneBottomPos.y + CraneBottomDeckH + CraneHookToBasket);
        /// <summary>[0.15.2] En kısa halat = "seyir yüksekliği" (mandal): bom dönerken sepet yayın üstündeki araziye sürtmesin.
        /// Sepet tabanı = max(direk zemini + 0.25, yay boyunca en yüksek zemin + 0.3, kara iskelesi + 0.2).</summary>
        public static float CraneRopeMin { get { EnsureCraneArc(); return CraneRopeTop.y - (s_CraneTravelY + CraneHookToBasket); } }
        public const int CraneParts = 3;      // direk, bom, vinç tamburu

        // ---- [0.15.2] VİNÇ DÖNDÜRME (bom direk ekseninde döner). Açı 0 = kumsal (yükleme), CraneSlewLand = kara (boşaltma iskelesi).
        // Ölçüm (CranePos y 11.96): +açı yönünde (yukarıdan saat yönü, yerel +Z → +X) yay boyunca zemin ≤ 12.1; -açı yönünde 12.4'e çıkıyor → + yön.
        /// <summary>Kara ucu açısı (derece, işaretli). Bom bu açıda sepeti uçurumun üstündeki düz zemine (iskeleye) getirir.</summary>
        public const float CraneSlewLand = 180f;
        /// <summary>Kara boşaltma iskelesi (zemin, merkez) = bom ucunun kara açısındaki izdüşümü.</summary>
        public static Vector3 CraneLandPos { get { Vector3 p = CranePos + Quaternion.Euler(0f, CraneYaw + CraneSlewLand, 0f) * new Vector3(0f, 0f, CraneRopeTopLocal.z); return G(p.x, p.z); } }
        /// <summary>Kara iskelesi güverte yüksekliği (zeminden).</summary>
        public const float CraneLandDeckH = 0.16f;
        /// <summary>Sepet kara iskelesine oturunca halat boyu.</summary>
        public static float CraneRopeLand => Mathf.Max(CraneRopeMin, CraneRopeTop.y - (CraneLandPos.y + CraneLandDeckH + CraneHookToBasket));
        /// <summary>Döndürme çarkı ekseni (prefab yereli; direğin sol-önünde, tambur operatörünün yanında).</summary>
        public static readonly Vector3 CraneSlewWheelLocal = new Vector3(-2.0f, 1.0f, -1.25f);

        static float s_CraneTravelY = float.NaN;
        static void EnsureCraneArc()
        {
            if (!float.IsNaN(s_CraneTravelY)) return;
            Vector3 c = CranePos; float r0 = CraneRopeTopLocal.z;
            float hi = c.y + 0.25f;
            // sepet köşeleri dahil: yarıçap ±0.8, yanlara ±0.8; 0..kara açısı arası 5°'de bir
            for (float a = 0f; Mathf.Abs(a) <= Mathf.Abs(CraneSlewLand) + 0.01f; a += Mathf.Sign(CraneSlewLand) * 5f)
            {
                Quaternion q = Quaternion.Euler(0f, CraneYaw + a, 0f);
                for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++)
                {
                    Vector3 p = c + q * new Vector3(j * 0.8f, 0f, r0 + i * 0.8f);
                    hi = Mathf.Max(hi, IslandShape.MeshHeight(p.x, p.z) + 0.3f);
                }
            }
            Vector3 land = CraneLandPos;
            hi = Mathf.Max(hi, land.y + CraneLandDeckH + 0.2f);
            s_CraneTravelY = hi;
        }

        // ---- ZİPLİNE + İNSAN SAPANI — fener düzlüğünün DOĞU uçurumu → doğu kumsalı (ambara giden alçak taraf)
        public static Vector3 ZipTopPos => G(35.5f, 71.45f);
        public static Vector3 ZipBottomPos => G(57.2f, 61.4f);
        public static float ZipYaw => YawTo(ZipTopPos, ZipBottomPos);
        public const float ZipTopDeckH = 1.2f;       // kule platformu (zeminden)
        public const float ZipTopCableH = 3.75f;     // kablo başlangıcı (kule zemininden)
        public const float ZipBottomCableH = 2.55f;  // kablo sonu (alt direk zemininden)
        public const float ZipSag = 0.55f;           // orta noktada sarkma
        public const float ZipHandleDrop = 0.38f;    // kablo → tutamak (makara üstü = kablo)
        public static Vector3 ZipCableStart { get { Vector3 f = Quaternion.Euler(0f, ZipYaw, 0f) * Vector3.forward; return ZipTopPos + f * 0.75f + Vector3.up * ZipTopCableH; } }
        public static Vector3 ZipCableEnd { get { Vector3 f = Quaternion.Euler(0f, ZipYaw, 0f) * Vector3.forward; return ZipBottomPos - f * 0.3f + Vector3.up * ZipBottomCableH; } }
        /// <summary>Kablo eğrisi t=0 (tepe) … 1 (alt). Makara bu eğri üzerinde gider (mesh aynı formülle).</summary>
        public static Vector3 ZipCablePoint(float t) { t = Mathf.Clamp01(t); return Vector3.Lerp(ZipCableStart, ZipCableEnd, t) + Vector3.down * (4f * ZipSag * t * (1f - t)); }
        /// <summary>İnsan sapanı (alt istasyonun yanında) → tepedeki saman yığınına fırlatır.</summary>
        public static Vector3 SlingshotPos { get { Vector3 r = Quaternion.Euler(0f, ZipYaw, 0f) * Vector3.right; Vector3 p = ZipBottomPos + r * 3.6f; return G(p.x, p.z); } }
        public static Vector3 SlingLandingPos { get { Vector3 r = Quaternion.Euler(0f, ZipYaw, 0f) * Vector3.right; Vector3 p = ZipTopPos - r * 3.2f - Quaternion.Euler(0f, ZipYaw, 0f) * Vector3.forward * 3.0f; return G(p.x, p.z); } }
        public static float SlingshotYaw => YawTo(SlingshotPos, SlingLandingPos);
        public const int ZipParts = 3;        // kablo makarası, direk demeti, sapan lastiği

        // ---- KULÜBE BODRUMU (kulübe YEREL koordinatı; kulübe pivotu = IslandAnchors.CabinBase, yaw 0)
        public static readonly Vector2 CellarHatchMin = new Vector2(1.5f, 0.9f), CellarHatchMax = new Vector2(2.5f, 1.8f);
        public const float CellarFloorY = -2.5f;       // bodrum zemini (kulübe yereli; kulübe zemini = CabinSpec.FloorHeight)
        public static readonly Vector2 CellarRoomMin = new Vector2(-0.6f, -1.2f), CellarRoomMax = new Vector2(4.0f, 3.2f);
        /// <summary>Kapak menteşesi (kulübe yereli): kapak -Z'ye uzanır; açmak = localRotation X 0 → +105.</summary>
        public static Vector3 CellarHingeLocal => new Vector3((CellarHatchMin.x + CellarHatchMax.x) * 0.5f, CabinSpec.FloorHeight, CellarHatchMax.y);
        public static Vector3 CellarHatchWorld => IslandAnchors.CabinBase + new Vector3((CellarHatchMin.x + CellarHatchMax.x) * 0.5f, CabinSpec.FloorHeight, (CellarHatchMin.y + CellarHatchMax.y) * 0.5f);
        public static Vector3 CellarFloorWorld => IslandAnchors.CabinBase + new Vector3(1.7f, CellarFloorY, 1.0f);
        /// <summary>Arazide açılan delik (dünya XZ, 2 m hücre hizalı; tamamı kulübe temelinin içinde).</summary>
        public static bool TerrainHoleCell(float cellMinX, float cellMinZ, float cell)
        {
            float cx = cellMinX + cell * 0.5f - IslandAnchors.CabinBase.x, cz = cellMinZ + cell * 0.5f - IslandAnchors.CabinBase.z;
            return cx > 0f && cx < 4f && cz > 0f && cz < 2f;
        }

        /// <summary>Bodrum zemini deniz seviyesinin ALTINDA (dünya y ≈ -1.0). Deniz yüzeyi mesh'inde kulübe pedinin altında delik var (görünmez),
        /// ama OceanBounds "y &lt; 0.15 = suda" der: oyuncu/eşya bodrumdayken bu true döner → kod su/kurtarma kontrolünü ATLAMALI.</summary>
        public static bool InsideCellar(Vector3 world)
        {
            Vector3 l = world - IslandAnchors.CabinBase;
            return l.x > CellarRoomMin.x - 0.1f && l.x < CellarRoomMax.x + 0.1f && l.z > CellarRoomMin.y - 0.1f && l.z < CellarRoomMax.y + 0.1f
                && l.y > CellarFloorY - 0.5f && l.y < CabinSpec.FloorHeight;
        }
        /// <summary>Deniz yüzeyi (Water_Near) hücresi bodrumun üstündeyse true (hücre merkezi + boyu; dünya). Delik tamamen kulübe pedinin (arazi 1.5 m) altında.</summary>
        public static bool WaterHoleCell(float cx, float cz, float step)
        {
            float lx = cx - IslandAnchors.CabinBase.x, lz = cz - IslandAnchors.CabinBase.z, h = step * 0.5f;
            return lx + h > CellarRoomMin.x - 0.3f && lx - h < CellarRoomMax.x + 0.3f && lz + h > CellarRoomMin.y - 0.3f && lz - h < CellarRoomMax.y + 0.3f;
        }

        // ---- KAYA DÜŞMESİ — ambar ağılının batı girişi (çit boşluğu x=52, z -5…9): ambar yolu kapanır
        public static readonly (float x, float z, float yaw, float radius)[] RockfallDefs =
        {
            (51.2f, -2.6f, 20f, 2.2f), (51.0f, 1.8f, -80f, 2.35f), (51.2f, 6.3f, 250f, 2.4f),
        };
        /// <summary>Kaya kökü: taban alanının EN ALÇAK zemini − 0.2 (yamaçta yukarı taraf gömülür, aşağı taraf havada kalmaz). Yaw = RockfallDefs[i].yaw
        /// (değerli eşyalı kayanın çatlağı yerel +Z'de = batıya, gelen oyunculara bakar).</summary>
        public static Vector3 RockfallPos(int i)
        {
            var d = RockfallDefs[i]; float y = IslandShape.MeshHeight(d.x, d.z);
            for (int k = 0; k < 8; k++) { float a = k * 45f * Mathf.Deg2Rad, r = d.radius * 0.7f; y = Mathf.Min(y, IslandShape.MeshHeight(d.x + Mathf.Cos(a) * r, d.z + Mathf.Sin(a) * r)); }
            return new Vector3(d.x, y - 0.2f, d.z);
        }
        /// <summary>İçinde değerli eşya yuvası (ValuableSocket + parıltı) olan kaya.</summary>
        public const int RockfallValuableIndex = 1;

        // ---- doğa temizliği (IslandLayout): vinç/zipline görüş hattı + istasyon alanları
        static float SegDist(Vector2 p, Vector2 a, Vector2 b) { Vector2 ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude)); return (a + ab * t - p).magnitude; }
        static Vector2 XZ(Vector3 v) => new Vector2(v.x, v.z);
        /// <summary>M3 koridorlarına/alanlarına (yarıçap düşülmüş) uzaklık; &lt; 0 = içinde.</summary>
        public static float M3ClearDistance(float x, float z)
        {
            var p = new Vector2(x, z);
            float d = SegDist(p, XZ(CranePos), XZ(CraneBottomPos)) - 3.0f;
            d = Mathf.Min(d, (p - XZ(CraneBottomPos)).magnitude - 3.2f);
            d = Mathf.Min(d, SegDist(p, XZ(ZipTopPos), XZ(ZipBottomPos)) - 3.0f);
            d = Mathf.Min(d, SegDist(p, XZ(SlingshotPos), XZ(SlingLandingPos)) - 2.5f);
            d = Mathf.Min(d, (p - XZ(FogHornCrankPos)).magnitude - 2.6f);
            d = Mathf.Min(d, (p - XZ(GullHornPos)).magnitude - 2.0f);
            for (int i = 0; i < RockfallDefs.Length; i++) d = Mathf.Min(d, (p - new Vector2(RockfallDefs[i].x, RockfallDefs[i].z)).magnitude - RockfallDefs[i].radius - 1.6f);
            return d;
        }

        // ================================================================ [M4 sanat] Gece 3 istasyonları + fırtına sahnesi
        // Şema: docs/progress/README.md "M4 sanat". M2/M3 gibi: kurulum prefab'ı kökü buraya + yaw; çocuk "Empty" / "Installed".

        // ---- JENERATÖR — ambarın GÜNEY duvarının dışı (ağıl içi), sundurma altında. Yerel +Z = ön (çekme ipi, huni, gösterge) = dünya -Z.
        public static Vector3 GeneratorPos => G(59.2f, -1.45f);
        public const float GeneratorYaw = 180f;
        /// <summary>Kablo direği (sundurmanın batı ucu) yerel tabanı ve yüksekliği; kablo direk tepesindeki izolatörden çıkar.</summary>
        public static readonly Vector3 GeneratorMastLocal = new Vector3(1.55f, 0f, 0.55f);
        public const float GeneratorMastHeight = 4.6f;
        public static Vector3 GeneratorCableOut => GeneratorPos + Quaternion.Euler(0f, GeneratorYaw, 0f) * (GeneratorMastLocal + Vector3.up * (GeneratorMastHeight - 0.1f));
        public const int GeneratorParts = 1;   // jeneratör gövdesi (2 kişi); makaralar + lamba başlıkları direklerde

        // ---- LAMBA HATTI — ambar → doğu yolu → kavşak → (kuzey) fener / (güney) kulübe önü. 13 BOŞ direk, kablo ağaç biçimli.
        /// <summary>Direk zemin noktaları (XZ). Yeni direkler; mevcut süs lambaları (Props/Lamps, ana patika, 26 m'de bir) yerinde duruyor.</summary>
        public static readonly Vector2[] LampPostXZ =
        {
            new Vector2(48.4f, -2.85f), new Vector2(34.96f, -9.28f), new Vector2(18.44f, -15.65f), new Vector2(5.4f, -19.1f),   // 0..3 ambar → kavşak (3 = ayrım)
            new Vector2(9.68f, -2.39f), new Vector2(14.07f, 14.59f), new Vector2(23.33f, 31.4f), new Vector2(16.24f, 45.28f), new Vector2(1.8f, 58.3f), // 4..8 kuzey → fener kapısı
            new Vector2(4.18f, -30.26f), new Vector2(8.78f, -44.74f), new Vector2(11.78f, -56.22f), new Vector2(11.99f, -72.0f), // 9..12 güney → kulübe önü
        };
        /// <summary>Kablonun geldiği direk (-1 = jeneratör direği). Kablo i, Parent[i] → i arası (direk i'nin "Cable" çocuğu).</summary>
        public static readonly int[] LampPostParent = { -1, 0, 1, 2, 3, 4, 5, 6, 7, 3, 9, 10, 11 };
        public static int LampPostCount => LampPostXZ.Length;
        public const float LampPostHeight = 4.1f;      // direk tepesi (zeminden)
        public const float LampArmLength = 0.95f;      // kol: direkten patikaya doğru
        public const float LampMountHeight = 3.55f;    // lamba başlığı bağlantı noktası (kol ucu, zeminden)
        public const float LampHeadDrop = 0.42f;       // bağlantı → ampul merkezi
        public static Vector3 LampPostPos(int i) => G(LampPostXZ[i].x, LampPostXZ[i].y);
        /// <summary>Kolun yönü (yatay birim vektör): direkten en yakın patika noktasına.</summary>
        public static Vector3 LampArmDir(int i)
        {
            Vector2 p = LampPostXZ[i], q = NearestPathPoint(p);
            Vector2 d = q - p; if (d.sqrMagnitude < 1e-4f) d = Vector2.right;
            d.Normalize(); return new Vector3(d.x, 0f, d.y);
        }
        public static float LampArmYaw(int i) { Vector3 d = LampArmDir(i); return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
        /// <summary>Kablonun bağlandığı izolatör tepesi (dünya).</summary>
        public static Vector3 LampCableTop(int i) => LampPostPos(i) + Vector3.up * (LampPostHeight - 0.02f) + Quaternion.Euler(0f, LampArmYaw(i), 0f) * new Vector3(0.32f, 0f, 0f);
        public static Vector3 LampMountPos(int i) => LampPostPos(i) + LampArmDir(i) * LampArmLength + Vector3.up * LampMountHeight;
        /// <summary>Ampul merkezi (Light burada).</summary>
        public static Vector3 LampBulbPos(int i) => LampMountPos(i) + Vector3.down * LampHeadDrop;
        public static Vector3 LampCableFrom(int i) => LampPostParent[i] < 0 ? GeneratorCableOut : LampCableTop(LampPostParent[i]);
        /// <summary>Kablo eğrisi (i: gelen kablo, t=0 kaynak … 1 bu direk). Mesh aynı formül.</summary>
        public static Vector3 LampCablePoint(int i, float t)
        {
            Vector3 a = LampCableFrom(i), b = LampCableTop(i);
            float sag = 0.12f + 0.028f * Vector3.Distance(a, b);
            return Vector3.Lerp(a, b, t) + Vector3.down * (4f * sag * t * (1f - t));
        }
        /// <summary>Önerilen lamba ışığı / hortlak dondurma yarıçapı.</summary>
        public const float LampLightRadius = 9f;
        public const int LampHeadCount = 13;

        /// <summary>Mevcut süs lamba direkleri (IslandLayout "Props/Lamps" ile AYNI algoritma; dünya, zemin). Kod fırtınada bunları da karartabilir.</summary>
        public static Vector3[] DecorLampSpots
        {
            get
            {
                if (s_Decor != null) return s_Decor;
                var list = new List<Vector3>();
                var main = IslandShape.GetPath(0);
                float acc = 0f; int side = 1;
                for (int i = 1; i < main.Length; i++)
                {
                    Vector3 a = main[i - 1], b = main[i];
                    float len = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
                    for (float d = 0; d < len; d += 1f)
                    {
                        acc += 1f; if (acc < 26f) continue; acc = 0f;
                        Vector3 p = Vector3.Lerp(a, b, d / len);
                        Vector3 dir = b - a; dir.y = 0; dir.Normalize();
                        Vector3 off = Vector3.Cross(Vector3.up, dir) * 2.6f * side; side = -side;
                        Vector3 q = p + off;
                        if (PipeRouteDistance(q.x, q.z) < 1.6f) q = p - off;
                        bool ex = false;
                        foreach (var e in s_DecorExcl) if ((new Vector2(q.x - e.x, q.z - e.y)).magnitude < e.z - 3f) ex = true;
                        if (!ex) list.Add(G(q.x, q.z));
                    }
                }
                s_Decor = list.ToArray(); return s_Decor;
            }
        }
        static Vector3[] s_Decor;
        static readonly Vector3[] s_DecorExcl = { new Vector3(0f, 70f, 15f), new Vector3(0f, -70f, 11f), new Vector3(0f, -86f, 6f), new Vector3(62f, 4f, 11f), new Vector3(-84f, -9f, 13f), new Vector3(-31f, 32f, 8f), new Vector3(-7f, -27f, 4.5f), new Vector3(0f, -18f, 5f) };

        /// <summary>XZ'de en yakın patika noktası (tüm patikalar).</summary>
        public static Vector2 NearestPathPoint(Vector2 p)
        {
            float best = float.MaxValue; Vector2 r = p;
            for (int k = 0; k < IslandShape.PathCount; k++)
            {
                var path = IslandShape.GetPath(k);
                for (int i = 1; i < path.Length; i++)
                {
                    Vector2 a = XZ(path[i - 1]), b = XZ(path[i]), ab = b - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                    Vector2 q = a + ab * t; float d = (q - p).sqrMagnitude;
                    if (d < best) { best = d; r = q; }
                }
            }
            return r;
        }

        // ---- FENER FİŞEĞİ RAMPASI (absürt alternatif) — kavşağın KB'sı, ormanın kenarı. Yerel +Z = ana atış yönü (fener yolu / kuzeydoğu).
        public static Vector3 FlareRampPos => G(-5.5f, -9.5f);
        public const float FlareRampYaw = 35f;
        public const int FlareTubes = 4;
        /// <summary>Tüplerin yatay yönü (kök yaw'ına göre, derece) ve yükselişi (derece). Muzzle_i çapası bu yöne bakar.</summary>
        public static readonly float[] FlareTubeYaw = { -52f, -18f, 16f, 50f };
        public const float FlareTubeElevation = 62f;
        /// <summary>Önerilen fişek patlama noktaları (dünya; tüp i'nin hedefi): ambar yolu, fener yolu (orman), rampa, kulübe yolu değil (arkada).</summary>
        public static Vector3 FlareBurstPoint(int i)
        {
            float yaw = FlareRampYaw + FlareTubeYaw[i];
            Vector3 d = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Vector3 p = FlareRampPos + d * 28f; return G(p.x, p.z) + Vector3.up * 22f;
        }
        public const float FlareLightRadius = 18f, FlareBurnSeconds = 12f;
        public const int FlareRampParts = 3;   // raf (2 kişi), tüp demeti, fişek sandığı

        // ---- ARABA RAYI — ambar ağılı batı girişinin kuzeyi → çayır → ana patikanın DOĞU yarısı (+1.1 m) → rampa → fener düzlüğü.
        // NOT: vinç (M3) batı uçurumunda (~120 m uzakta); ray doğrudan fener düzlüğüne çıkar (vince gerek kalmaz). Bkz. README "M4 sanat".
        public const int RailSegments = 5;
        public const float RailGauge = 0.8f;      // ray merkezleri arası
        public const float RailTopHeight = 0.17f; // ray üstü (zeminden)
        static readonly Vector2[] s_RailCtrl =
        {
            new Vector2(47.8f, 6.2f), new Vector2(40.5f, 7.6f), new Vector2(33.5f, 9.4f), new Vector2(27.0f, 11.4f), new Vector2(23.4f, 12.5f),
            new Vector2(20.9f, 13.9f), new Vector2(19.6f, 15.7f), new Vector2(19.45f, 17.6f), new Vector2(20.4f, 19.3f), new Vector2(21.95f, 20.44f),
            new Vector2(27.08f, 29.81f), new Vector2(25.5f, 39.45f), new Vector2(19.29f, 47.26f), new Vector2(12.23f, 53.32f), new Vector2(7.05f, 58.11f),
        };
        static Vector3[] s_Rail; static int s_RailPer;
        /// <summary>Ray ekseni örnekleri (dünya; iki rayın ortası, RAY ÜSTÜ yüksekliği). Parça k = örnek [k·Per … (k+1)·Per]. ~0.65 m aralık.</summary>
        public static Vector3[] RailSamples { get { EnsureRail(); return s_Rail; } }
        public static int RailSamplesPerSegment { get { EnsureRail(); return s_RailPer; } }
        static void EnsureRail()
        {
            if (s_Rail != null) return;
            // Chaikin yumuşatma (2 tur; uç noktalar sabit) → eşit aralıklı yeniden örnekleme → yükseklik yumuşatma
            var pts = new List<Vector2>(s_RailCtrl);
            for (int it = 0; it < 2; it++)
            {
                var n = new List<Vector2> { pts[0] };
                for (int i = 0; i < pts.Count - 1; i++) { n.Add(Vector2.Lerp(pts[i], pts[i + 1], 0.25f)); n.Add(Vector2.Lerp(pts[i], pts[i + 1], 0.75f)); }
                n.Add(pts[pts.Count - 1]); pts = n;
            }
            float L = 0f; var cum = new float[pts.Count];
            for (int i = 1; i < pts.Count; i++) { L += Vector2.Distance(pts[i - 1], pts[i]); cum[i] = L; }
            int per = Mathf.Max(6, Mathf.RoundToInt(L / RailSegments / 0.65f)); if ((per & 1) == 1) per++;
            int total = per * RailSegments;
            var s = new Vector3[total + 1]; int e = 1;
            for (int j = 0; j <= total; j++)
            {
                float d = L * j / total;
                while (e < pts.Count - 1 && cum[e] < d) e++;
                Vector2 p = Vector2.Lerp(pts[e - 1], pts[e], Mathf.InverseLerp(cum[e - 1], cum[e], d));
                s[j] = new Vector3(p.x, IslandShape.MeshHeight(p.x, p.y), p.y);
            }
            for (int pass = 0; pass < 3; pass++)
            {
                var y = new float[s.Length];
                for (int j = 0; j < s.Length; j++)
                {
                    float a = s[Mathf.Max(0, j - 2)].y, b = s[Mathf.Max(0, j - 1)].y, c = s[j].y, d = s[Mathf.Min(s.Length - 1, j + 1)].y, f = s[Mathf.Min(s.Length - 1, j + 2)].y;
                    y[j] = (a + b * 2f + c * 3f + d * 2f + f) / 9f;
                }
                for (int j = 0; j < s.Length; j++) s[j].y = y[j];
            }
            for (int j = 0; j < s.Length; j++) s[j].y += RailTopHeight;
            s_Rail = s; s_RailPer = per;
        }
        /// <summary>Parça k'nın kökü (orta örneğin altı, ZEMİN). Prefab RailInstall_k buraya, yaw 0 ile konur (mesh dünyaya göre).</summary>
        public static Vector3 RailStake(int k) { EnsureRail(); var p = s_Rail[k * s_RailPer + s_RailPer / 2]; return G(p.x, p.z); }
        /// <summary>Ray boyunca nokta (t=0 ambar ucu … 1 fener ucu; ray üstü ortası). Araba bunun üstüne + tekerlek yarıçapı.</summary>
        public static Vector3 RailPoint(float t)
        {
            EnsureRail(); t = Mathf.Clamp01(t) * (s_Rail.Length - 1);
            int i = Mathf.Min(s_Rail.Length - 2, Mathf.FloorToInt(t)); return Vector3.Lerp(s_Rail[i], s_Rail[i + 1], t - i);
        }
        public static Vector3 RailTangent(float t) { float e = 0.004f; return (RailPoint(t + e) - RailPoint(t - e)).normalized; }
        /// <summary>Uç tamponu (fener ucu): kök = son örnek ZEMİNDE, yaw = varış yönü (yerel +Z = arabanın geldiği yön; tampon kirişi önde).</summary>
        public static Vector3 RailBufferPos { get { EnsureRail(); var p = s_Rail[s_Rail.Length - 1]; return G(p.x, p.z); } }
        public static float RailBufferYaw { get { EnsureRail(); return YawTo(s_Rail[s_Rail.Length - 3], s_Rail[s_Rail.Length - 1]); } }
        public static float RailLength { get { EnsureRail(); float L = 0f; for (int i = 1; i < s_Rail.Length; i++) L += Vector3.Distance(s_Rail[i - 1], s_Rail[i]); return L; } }

        // ---- YOKUŞ KIZAĞI (absürt alternatif) — ambar ağılının kuzeyindeki kızak rafı → yağlı kayma yolu kuzeye iner → doğu kumsalı,
        // İNSAN SAPANI'nın (M3) yanında biter (absürt zincir: kızak + sapan).
        public static Vector3 SledRackPos => G(52.8f, 18.2f);
        public static readonly Vector2[] SlideRouteXZ = { new Vector2(52.9f, 20.4f), new Vector2(53.6f, 28f), new Vector2(54.4f, 36f), new Vector2(55.0f, 44f), new Vector2(55.4f, 50.5f), new Vector2(55.5f, 54.0f) };
        public static float SledRackYaw => YawTo(SledRackPos, G(SlideRouteXZ[1].x, SlideRouteXZ[1].y));
        public static Vector3 SlideEndPos => G(SlideRouteXZ[SlideRouteXZ.Length - 1].x, SlideRouteXZ[SlideRouteXZ.Length - 1].y);
        public const int SledParts = 2;        // yağlı kızak ayakları (2 kişi), gres kovası

        // ---- FIRTINA AĞAÇLARI (kesilebilir) — kök = gövde dibi (zemin), yaw = DEVRİLME yönü (yerel +Z). storm = fırtınada patikanın ÜSTÜNE devrilir.
        public static readonly (float x, float z, float fallYaw, float scale, bool storm)[] FellTreeDefs =
        {
            (-16.5f, -68.5f, 270f, 1.0f, false),   // 1 kulübe batısı (kamp ateşinin odunu), dışarı devrilir
            (36.6f, -0.9f, 155f, 1.05f, true),      // 2 ambar yolu (patika 1) üstüne
            (6.9f, 6.6f, 119.7f, 1.0f, true),       // 3 fener yolu (ana patika, orman) üstüne
            (-0.27f, -39.42f, 71.6f, 0.95f, true),  // 4 kulübe yolu (ana patika güney) üstüne
            (16.5f, -65.5f, 90f, 0.9f, false),      // 5 kulübe doğusu, dışarı devrilir
        };
        public static Vector3 FellTreePos(int i) => G(FellTreeDefs[i].x, FellTreeDefs[i].z);
        public const float FellTreeHeight = 8.2f, FellStumpHeight = 0.45f, FellLogLength = 7.4f;

        // ---- ŞÖMİNE = kulübedeki demir SOBA + taş ocak yeri (Props/Hearth). Soba kapağı/borusu/dış bacası AYNEN; ateş görüntüsü artık ayrı çocuk.
        public static Vector3 HearthPos => IslandAnchors.CabinStove;
        public const float HearthYaw = 90f;   // soba ile aynı (yerel +Z = doğu duvarı)
        /// <summary>Odun atma noktası (soba kapağının önü, dünya).</summary>
        public static Vector3 HearthFirebox => IslandAnchors.CabinStove + Quaternion.Euler(0f, HearthYaw, 0f) * new Vector3(0f, 0.55f, -0.45f);
        /// <summary>Isınma merkezi (oda tarafı) + önerilen yarıçap.</summary>
        public static Vector3 HearthWarmCenter => IslandAnchors.CabinStove + Quaternion.Euler(0f, HearthYaw, 0f) * new Vector3(0f, 0.9f, -1.3f);
        public const float HearthWarmRadius = 3.2f;

        /// <summary>M4 koridorlarına/alanlarına (yarıçap düşülmüş) uzaklık; &lt; 0 = içinde (doğa temizliği).</summary>
        public static float M4ClearDistance(float x, float z)
        {
            var p = new Vector2(x, z);
            float d = (p - XZ(GeneratorPos)).magnitude - 2.6f;
            EnsureRail();
            for (int i = 1; i < s_Rail.Length; i += 2) d = Mathf.Min(d, SegDist(p, XZ(s_Rail[i - 1]), XZ(s_Rail[Mathf.Min(s_Rail.Length - 1, i + 1)])) - 1.7f);
            for (int i = 0; i < LampPostCount; i++)
            {
                d = Mathf.Min(d, (p - LampPostXZ[i]).magnitude - 1.2f);
                d = Mathf.Min(d, SegDist(p, XZ(LampCableFrom(i)), XZ(LampCableTop(i))) - 2.4f);
            }
            d = Mathf.Min(d, (p - XZ(FlareRampPos)).magnitude - 3.4f);
            d = Mathf.Min(d, (p - XZ(SledRackPos)).magnitude - 2.6f);
            for (int i = 1; i < SlideRouteXZ.Length; i++) d = Mathf.Min(d, SegDist(p, SlideRouteXZ[i - 1], SlideRouteXZ[i]) - 1.8f);
            d = Mathf.Min(d, SegDist(p, XZ(SledRackPos), SlideRouteXZ[0]) - 1.8f);
            for (int i = 0; i < FellTreeDefs.Length; i++)
            {
                var t = FellTreeDefs[i]; Vector2 b = new Vector2(t.x, t.z);
                Vector2 f = new Vector2(Mathf.Sin(t.fallYaw * Mathf.Deg2Rad), Mathf.Cos(t.fallYaw * Mathf.Deg2Rad));
                d = Mathf.Min(d, (p - b).magnitude - 2.6f);
                d = Mathf.Min(d, SegDist(p, b, b + f * FellLogLength * t.scale) - 1.2f);
            }
            return d;
        }

        // ================================================================ [M5 sanat] Gece 4 "Kör Gece": TELSİZ KULÜBESİ + ENKAZ AVI
        // Şema: docs/progress/README.md "M5 sanat". Kulübe ve enkazlar ADANIN KALICI SAHNE OBJESİ (IslandLayout her sahnede koyar; ağ objesi değil).
        // Kod: etkileşimi RadioUsePos'a kendi ağ objesiyle koyar ya da sahnede adla bulur (RadioHutName → "RadioSet/RadioDial", "RadioUse").
        // Enkazlar: sahnede "WreckSite_i" (i = 0..WreckSiteCount-1), çocukları "LootSpot_k" (k = 0..LootSpotsPerSite-1). SetActive ile gizlenebilir.
        public const string RadioHutName = "RadioHut", RadioUseName = "RadioUse", RadioSetName = "RadioSet", RadioDialName = "RadioDial";
        public const string WreckSitePrefix = "WreckSite_", LootSpotPrefix = "LootSpot_";
        /// <summary>Değerli eşya görselleri (Prefabs/Environment/Visual/…; pivot = sınır kutusu merkezi, kökte collider YOK — PrefabFactory ekler).</summary>
        public static readonly string[] M5ValuableVisuals = { "Item_SilverCompass", "Item_ShipBell", "Item_SpyglassBrass", "Item_GoldIngotCrate" };

        // ---- TELSİZ KULÜBESİ — batı patikasından (kavşak → enkaz kumsalı) ~18 m güneye sapan ormanlık köşe; taş basamaklı iz patikadan kapıya.
        // Kök = zemin (merkez); yerel +Z = ön (kapı), kapı patikaya bakar. Taban yamaçta kazıklar üstünde (RadioHutFloorLocal).
        public static Vector3 RadioHutPos => G(-45f, -29f);
        /// <summary>İzin ana patikadan ayrıldığı nokta (patika 2 üstü; küçük işaret direği burada).</summary>
        public static Vector3 RadioTrailStart => G(-42.6f, -10.6f);
        public static float RadioHutYaw => YawTo(RadioHutPos, RadioTrailStart);
        public const float RadioHutWidth = 3.4f, RadioHutDepth = 2.8f, RadioHutFrontH = 2.35f, RadioHutBackH = 2.8f;
        public const float RadioDoorX = 0.45f, RadioDoorWidth = 1.1f, RadioDoorHeight = 2.05f;
        /// <summary>Taban üstü (köke göre yerel y): dört köşenin en yüksek zemini + 0.22.</summary>
        public static float RadioHutFloorLocal
        {
            get
            {
                Vector3 r = RadioHutPos; Quaternion q = Quaternion.Euler(0f, RadioHutYaw, 0f); float m = -9f;
                for (int sx = -1; sx <= 1; sx++) for (int sz = -1; sz <= 1; sz++)
                    { Vector3 w = r + q * new Vector3(sx * (RadioHutWidth * 0.5f + 0.1f), 0f, sz * (RadioHutDepth * 0.5f + 0.1f)); m = Mathf.Max(m, IslandShape.MeshHeight(w.x, w.z)); }
                return m - r.y + 0.22f;
            }
        }
        /// <summary>Telsiz cihazı (masa üstü, arka duvar) yerel tabanı; cihazın önü yerel +Z (kapıya).</summary>
        public static Vector3 RadioSetLocal => new Vector3(-0.45f, RadioHutFloorLocal + 0.8f, -RadioHutDepth * 0.5f + 0.42f);
        /// <summary>Kadran merkezi (RadioSet yereli). İbre RadioDial yerel Z ekseni etrafında döner (0° = yukarı, ±70° tarama).</summary>
        public static readonly Vector3 RadioDialLocalInSet = new Vector3(-0.1f, 0.24f, 0.176f);
        public const float RadioDialSweep = 70f;
        /// <summary>Oyuncunun telsiz başında duracağı nokta (yerel); bakış -Z (cihaza).</summary>
        public static Vector3 RadioUseLocal => new Vector3(-0.45f, RadioHutFloorLocal, -0.25f);
        public static Vector3 RadioHutWorld(Vector3 local) => RadioHutPos + Quaternion.Euler(0f, RadioHutYaw, 0f) * local;
        public static Vector3 RadioSetPos => RadioHutWorld(RadioSetLocal);
        public static Vector3 RadioUsePos => RadioHutWorld(RadioUseLocal);
        public static float RadioUseYaw => RadioHutYaw + 180f;
        /// <summary>Anten direği (kulübenin sol-arka köşesi dışında) yerel tabanı + yüksekliği; tepede kırmızı lamba ("Antenna/MastLight").</summary>
        public static readonly Vector3 RadioMastLocalXZ = new Vector3(-RadioHutWidth * 0.5f - 0.9f, 0f, -0.7f);
        public const float RadioMastHeight = 7.6f;
        public static Vector3 RadioMastTop { get { Vector3 b = RadioHutWorld(RadioMastLocalXZ); return G(b.x, b.z) + Vector3.up * RadioMastHeight; } }

        // ---- ENKAZ AVI — kıyıda 4 küçük gemi enkazı yığını (kıyı çizgisi bulunur: kumsal + sığ su). Kök = su kıyısı; yerel +Z = KARAYA.
        // LootSpot'lar KURU kumda (zemin > 0.5 m; OceanBounds "y < 0.15 = suda" saymasın).
        public static readonly float[] WreckSiteAngles = { 150f, 228f, 312f, 24f };   // ada merkezinden açı (derece, +X'ten +Z'ye)
        public static int WreckSiteCount => WreckSiteAngles.Length;
        public const int LootSpotsPerSite = 3;
        static readonly float[] s_LootX = { -2.1f, 0.3f, 2.4f };
        static Vector3[] s_WreckPos; static float[] s_WreckYaw; static Vector3[] s_Loot;
        public static Vector3 WreckSitePos(int i) { EnsureWrecks(); return s_WreckPos[i]; }
        public static float WreckSiteYaw(int i) { EnsureWrecks(); return s_WreckYaw[i]; }
        public static Vector3 LootSpotPos(int site, int k) { EnsureWrecks(); return s_Loot[site * LootSpotsPerSite + k]; }
        /// <summary>Tüm LootSpot'lar (site sırasıyla, site başına LootSpotsPerSite).</summary>
        public static Vector3[] AllLootSpots { get { EnsureWrecks(); return (Vector3[])s_Loot.Clone(); } }
        public static Vector3 WreckWorld(int i, Vector3 local) { EnsureWrecks(); return s_WreckPos[i] + Quaternion.Euler(0f, s_WreckYaw[i], 0f) * local; }

        static bool FindBeach(float deg, out Vector3 root)
        {
            float a = deg * Mathf.Deg2Rad; Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            root = Vector3.zero;
            for (float r = 55f; r < 135f; r += 0.5f)
            {
                Vector2 p = dir * r;
                if (IslandShape.MeshHeight(p.x, p.y) > -0.05f) continue;
                Vector2 q = dir * (r + 0.5f);
                root = new Vector3(q.x, IslandShape.MeshHeight(q.x, q.y), q.y);
                Vector2 inl = dir * (r - 7f), sea = dir * (r + 3.5f);
                float hi = IslandShape.MeshHeight(inl.x, inl.y), hs = IslandShape.MeshHeight(sea.x, sea.y);
                return hi > 0.45f && hi < 3.4f && hs > -1.8f;   // yumuşak kumsal + sığ su (uçurum değil)
            }
            return false;
        }

        static void EnsureWrecks()
        {
            if (s_WreckPos != null) return;
            int n = WreckSiteAngles.Length;
            var pos = new Vector3[n]; var yaw = new float[n]; var loot = new Vector3[n * LootSpotsPerSite];
            for (int i = 0; i < n; i++)
            {
                Vector3 first = Vector3.zero; bool ok = false;
                for (int t = 0; t < 15 && !ok; t++)
                {
                    float deg = WreckSiteAngles[i] + ((t + 1) / 2) * 3f * (t % 2 == 1 ? 1f : -1f);
                    ok = FindBeach(deg, out var root);
                    if (t == 0) first = root;
                    if (ok) first = root;
                }
                pos[i] = first;
                yaw[i] = Mathf.Atan2(-first.x, -first.z) * Mathf.Rad2Deg;   // +Z karaya (ada merkezine)
                Quaternion q = Quaternion.Euler(0f, yaw[i], 0f);
                for (int k = 0; k < LootSpotsPerSite; k++)
                {
                    Vector3 w = first;
                    for (float z = 4.2f; z < 18f; z += 0.4f)
                    {
                        w = first + q * new Vector3(s_LootX[k], 0f, z + (k == 1 ? 0.8f : 0f));
                        if (IslandShape.MeshHeight(w.x, w.z) > 0.55f) break;
                    }
                    loot[i * LootSpotsPerSite + k] = G(w.x, w.z);
                }
            }
            s_WreckYaw = yaw; s_Loot = loot; s_WreckPos = pos;
        }

        /// <summary>M5 alanlarına (yarıçap düşülmüş) uzaklık; &lt; 0 = içinde (doğa temizliği).</summary>
        public static float M5ClearDistance(float x, float z)
        {
            var p = new Vector2(x, z);
            float d = (p - XZ(RadioHutPos)).magnitude - 3.6f;
            d = Mathf.Min(d, (p - XZ(RadioHutWorld(RadioMastLocalXZ))).magnitude - 1.6f);
            d = Mathf.Min(d, SegDist(p, XZ(RadioHutPos), XZ(RadioTrailStart)) - 1.1f);
            for (int i = 0; i < WreckSiteCount; i++)
            {
                d = Mathf.Min(d, (p - XZ(WreckSitePos(i))).magnitude - 4.5f);
                for (int k = 0; k < LootSpotsPerSite; k++) d = Mathf.Min(d, (p - XZ(LootSpotPos(i, k))).magnitude - 1.2f);
            }
            return d;
        }

        // ================================================================ [M6 sanat] Gece 5 "Büyük Final": AMİRAL GEMİSİ + FİNAL SÜSÜ
        // Şema: docs/progress/README.md "M6 sanat".
        // Gemi: Prefabs/Environment/Visual/Ship_Flagship — Ship_Visual ile AYNI sözleşme: pivot = su hattı (gövde ortası), +Z = pruva,
        // İLK çocuk "Hull" (MeshFilter; PrefabFactory sınırları buradan okur), "DeckLight" (Point). Mesh posta gemisinin 1.6 katı
        // (posta gemisi gibi Ship kökü 1.3 ölçeklenirse oran korunur; ek ölçek GEREKMEZ).
        public const string FlagshipVisualName = "Ship_Flagship";
        public const float FlagshipScaleVsMail = 1.6f;
        public const string FlagshipHullName = "Hull", FlagshipDeckLightName = "DeckLight", FlagshipDeckLightForeName = "DeckLight_Fore";
        /// <summary>Pruva projektörü: Spot ışığı (açık, +Z'ye hafif aşağı) ve hacim konisi (Mat_LightBeam, açık). Kod istersen SetActive / enabled ile söndürür.</summary>
        public const string FlagshipSpotlightName = "BowSpotlight", FlagshipBeamName = "BowBeam";
        /// <summary>Boş noktalar: baca ağızları (duman buradan), direk tepeleri (tepe feneri), pruva ucu, kıç.</summary>
        public const string FlagshipSmokeForeName = "SmokeFore", FlagshipSmokeAftName = "SmokeAft";
        public static readonly string[] FlagshipMastTopNames = { "MastTop_Fore", "MastTop_Main", "MastTop_Mizzen" };
        public const string FlagshipBowName = "Bow", FlagshipSternName = "Stern";

        // Final süsü: adanın KALICI sahne objesi (IslandLayout her sahnede koyar, ağ objesi değil), VARSAYILAN KAPALI (SetActive(false)).
        // Bulma: GameObject.Find(M6GroupPath)?.transform.Find(FinalDecorName) (kök kapalı olduğu için doğrudan Find bulmaz) → SetActive(true).
        // Çocuklar (ikisi de açık; kök açılınca görünür): FinalDecor_Dock (iskele flama dizileri + ampuller), FinalDecor_Lighthouse (balkon çelengi, bayrak dizileri, kapı üstü çelenk).
        public const string M6GroupPath = "Props/M6", FinalDecorName = "FinalDecor";
        public const string FinalDecorDockName = "FinalDecor_Dock", FinalDecorLighthouseName = "FinalDecor_Lighthouse";
        public static string FinalDecorPath => M6GroupPath + "/" + FinalDecorName;
    }
}
