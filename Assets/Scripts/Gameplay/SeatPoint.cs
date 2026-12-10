// [POLISH] Oturma yeri (bkz. BenchSeat.cs).
using System.Collections.Generic;
using Fener.Player;
using UnityEngine;

namespace Fener.Gameplay
{
    /// <summary>Tek oturma yeri. Konumu = oturanın ayak noktası (zeminde, koltuğun altı); yerel -Z = oturanın baktığı yön.</summary>
    public class SeatPoint : MonoBehaviour
    {
        static readonly List<SeatPoint> s_All = new List<SeatPoint>();
        static bool s_Dirty = true;

        void OnEnable() { s_All.Add(this); s_Dirty = true; }
        void OnDisable() { s_All.Remove(this); s_Dirty = true; }

        /// <summary>[LEFTOVERS] Hareketli koltuk (yük arabası): konuma göre değil bu anahtarla sıralanır (her istemcide aynı kimlik).
        /// Sabit koltuklar önce, hareketliler sonra.</summary>
        [System.NonSerialized] public long stableKey = long.MinValue;
        public void SetStableKey(long key) { stableKey = key; s_Dirty = true; }

        // [A-liste] Koltuk başına oturuş ayarı (üretici her bank/sandalye/araba tipi için doğru değerleri yazar).
        // Sahnede/prefab'da sabit veridir; oturan kimliği (SeatId) ağda taşındığı için her istemci aynı pozu hesaplar.
        [Tooltip("Oturak üst yüzeyinin ayak noktasından yüksekliği (m). Bank 0.48, sandalye 0.50, araba kasası ~0.")]
        public float seatHeight = 0.48f;
        [Tooltip("Kalçanın ayak noktasından sırtlığa doğru kayması (m, oturanın arkasına).")]
        public float hipBack = 0.08f;
        [Tooltip("Botların kalçadan öne uzanma mesafesi (m).")]
        public float footForward = 0.34f;
        [Tooltip("Botların ayak noktası zeminine göre yüksekliği (m). 0 = yerde; yüksek oturakta sarkan botlar için > 0.")]
        public float footHeight = 0.19f;

        /// <summary>Gövde pivotunun ayak noktasına göre yüksekliği (PlayerModelInfo.BodyOffset.y = 0.24).</summary>
        public const float BodyPivotY = 0.24f;
        /// <summary>Oturuşta görsel kökün geriye yatma açısı (derece, X ekseni).</summary>
        public const float RootTiltDeg = -8f;
        /// <summary>Oyuncu görsel kökünün oturuştaki yerel ofseti (oyuncu uzayı: +Y yukarı, -Z oturanın arkası).</summary>
        public Vector3 VisualRootOffset => new Vector3(0f, seatHeight - BodyPivotY, -hipBack);
        /// <summary>Botların ayaktaki yerel konumlarına eklenen ofset (görsel kök uzayında).</summary>
        public Vector3 FootOffset
        {
            get
            {
                float lift = seatHeight - BodyPivotY;
                // kök -8° geriye yatınca öndeki bot ≈ footForward*sin(8°) yükselir; telafi et
                float tiltRaise = footForward * Mathf.Sin(-RootTiltDeg * Mathf.Deg2Rad);
                return new Vector3(0f, footHeight - lift - tiltRaise, footForward);
            }
        }

        public void Configure(float height, float back, float forward, float feetHeight)
        { seatHeight = height; hipBack = back; footForward = forward; footHeight = feetHeight; }

        public Vector3 FeetPosition => transform.position;
        public Vector3 StandPosition => transform.position - transform.forward * 0.75f + Vector3.up * 0.05f;
        public float Yaw => transform.eulerAngles.y + 180f;
        public int Id { get { Sort(); return s_All.IndexOf(this); } }

        static void Sort()
        {
            if (!s_Dirty) return;
            s_Dirty = false;
            s_All.RemoveAll(s => s == null);
            s_All.Sort((a, b) =>
            {
                bool da = a.stableKey != long.MinValue, db = b.stableKey != long.MinValue;
                if (da != db) return da ? 1 : -1;
                if (da) return a.stableKey.CompareTo(b.stableKey);
                Vector3 p = a.transform.position, q = b.transform.position;
                int c = Mathf.RoundToInt(p.x * 20f).CompareTo(Mathf.RoundToInt(q.x * 20f)); if (c != 0) return c;
                c = Mathf.RoundToInt(p.z * 20f).CompareTo(Mathf.RoundToInt(q.z * 20f)); if (c != 0) return c;
                return Mathf.RoundToInt(p.y * 20f).CompareTo(Mathf.RoundToInt(q.y * 20f));
            });
        }

        public static SeatPoint Get(int id) { Sort(); return id >= 0 && id < s_All.Count ? s_All[id] : null; }

        public PlayerController Occupant
        {
            get { int id = Id; foreach (var p in PlayerController.All) if (p != null && p.IsSpawned && p.SeatId == id) return p; return null; }
        }

        public bool IsTakenByOther(PlayerController me) { var o = Occupant; return o != null && o != me; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_All.Clear(); s_Dirty = true; }
    }

}
