// Split from PlayerCold.cs (one type per file).
using System;
using System.Collections.Generic;
using Fener.Audio;
using Fener.Core;
using Fener.Player;
using Fener.Visual;
using UnityEngine;

namespace Fener.Gameplay
{
    /// <summary>Isı kaynakları kaydı: kamp ateşi (Campfire.IsWarming) + kulübe sobası yerleşik; şömine vb. kendi kaydını ekler.</summary>
    public static class WarmthSources
    {
        public delegate bool Query(Vector3 pos);
        static readonly List<Query> s_Queries = new List<Query>();

        /// <summary>Kulübe sobası yerleşik kaynak (IslandAnchors.CabinStove, 3.2 m). Şömine kodu kendi kaydını yapınca kapatabilir.</summary>
        public static bool IncludeCabinStove = true;
        public static float CabinStoveRadius = 3.2f;

        /// <summary>Özel sorgu kaydı (ör. şömine: yanıyorsa ve yakınsa true).</summary>
        public static void Register(Query q) { if (q != null && !s_Queries.Contains(q)) s_Queries.Add(q); }
        public static void Unregister(Query q) { if (q != null) s_Queries.Remove(q); }

        /// <summary>Nokta kaynak kaydı: t çevresinde radius (yatay) ve ±2.5 m dikey; isActive null ise hep sıcak. Dönen sorguyla Unregister edin.</summary>
        public static Query RegisterPoint(Transform t, float radius, Func<bool> isActive = null)
        {
            Query q = p =>
            {
                if (t == null || (isActive != null && !isActive())) return false;
                Vector3 d = p - t.position; float dy = d.y; d.y = 0f;
                return d.sqrMagnitude <= radius * radius && Mathf.Abs(dy) < 2.5f;
            };
            Register(q);
            return q;
        }

        /// <summary>Nokta bir ısı kaynağının yanında mı?</summary>
        public static bool IsWarm(Vector3 pos)
        {
            if (Campfire.IsWarming(pos)) return true;
            if (IncludeCabinStove)
            {
                Vector3 d = pos - IslandAnchors.CabinStove; float dy = d.y; d.y = 0f;
                if (d.sqrMagnitude <= CabinStoveRadius * CabinStoveRadius && Mathf.Abs(dy) < 2.5f) return true;
            }
            for (int i = s_Queries.Count - 1; i >= 0; i--)
            {
                var q = s_Queries[i];
                if (q == null) { s_Queries.RemoveAt(i); continue; }
                try { if (q(pos)) return true; } catch (Exception e) { Debug.LogException(e); s_Queries.RemoveAt(i); }
            }
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Queries.Clear(); IncludeCabinStove = true; CabinStoveRadius = 3.2f; }
    }
}
