// Mürekkep / daktilo kusuru: her harfe çok küçük, sabit (tohumlu) dönüş, kayma ve mürekkep yoğunluğu farkı verir.
// Dümdüz "bilgisayar yazısı" yerine elle basılmış, daktiloyla yazılmış his.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    [AddComponentMenu("Fener/UI/Ink Jitter")]
    public class InkJitter : BaseMeshEffect
    {
        [Tooltip("En fazla harf dönüşü (derece)")] public float rotation = 1.6f;
        [Tooltip("En fazla dikey kayma (piksel)")] public float offset = 0.9f;
        [Tooltip("Mürekkep yoğunluğu farkı (0 = yok)")] [Range(0f, 0.6f)] public float density = 0.18f;
        [Tooltip("Tohum: aynı yazı aynı kusurla görünür")] public int seed = 7;

        static readonly List<UIVertex> s_Verts = new List<UIVertex>();

        static float R(int i, int k, int seed)
        {
            unchecked
            {
                uint h = (uint)(i * 73856093 ^ k * 19349663 ^ seed * 83492791);
                h ^= h >> 13; h *= 1274126177u; h ^= h >> 16;
                return (h & 0xFFFF) / 65535f * 2f - 1f;
            }
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            s_Verts.Clear();
            vh.GetUIVertexStream(s_Verts);
            int quads = s_Verts.Count / 6;
            // [v0.8] küçük yazıda glif döndürme/yarım piksel kaydırma bulanıklık yapar → yalnız mürekkep yoğunluğu oynar
            bool small = graphic is Text tx && tx.fontSize <= 22;
            for (int q = 0; q < quads; q++)
            {
                Vector3 c = Vector3.zero;
                for (int v = 0; v < 6; v++) c += s_Verts[q * 6 + v].position;
                c /= 6f;
                float ang = small ? 0f : R(q, 1, seed) * rotation * Mathf.Deg2Rad;
                float dy = small ? 0f : R(q, 2, seed) * offset;
                float dx = small ? 0f : R(q, 3, seed) * offset * 0.4f;
                float dens = 1f - Mathf.Abs(R(q, 4, seed)) * density;
                float cs = Mathf.Cos(ang), sn = Mathf.Sin(ang);
                for (int v = 0; v < 6; v++)
                {
                    int idx = q * 6 + v;
                    var uv = s_Verts[idx];
                    Vector3 p = uv.position - c;
                    uv.position = c + new Vector3(p.x * cs - p.y * sn + dx, p.x * sn + p.y * cs + dy, p.z);
                    var col = uv.color; col.a = (byte)(col.a * dens); uv.color = col;
                    s_Verts[idx] = uv;
                }
            }
            vh.Clear();
            vh.AddUIVertexTriangleStream(s_Verts);
        }
    }
}
