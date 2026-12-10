// Split from DestinationMarker.cs (one type per file).
using System;
using Fener.Core;
using Fener.Gameplay;
using Fener.Items;
using Fener.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    /// <summary>Yerel oyuncunun elindekine/durumuna göre hedefi seçer.</summary>
    public static class DestinationPicker
    {
        public static Vector3? Pick(PlayerController lp, NightManager nm, out string key, out Transform root)
        {
            key = null; root = null;
            if (lp == null || nm == null || !nm.IsSpawned || nm.Phase != GamePhase.Night) return null;
            if (lp.IsGhost) return null;
            var held = lp.Carry != null ? lp.Carry.HeldItem : null;
            var td = TelegramDirector.Instance;
            // [TELGRAF+OMUZ] elde telgraf anahtarı → enkaz sandığı
            if (held != null && td != null && td.IsTarget(held.NetworkObjectId, out var ht) && ht.Type == TelegramType.WreckChest
                && td.TryGetMarker(lp.transform.position, held, out var kp, out root, out key)) return kp;
            if (held != null)
            {
                if (held.GetComponent<ValuableItem>() != null && DeliveryChest.Instance != null)
                { key = "chest"; root = DeliveryChest.Instance.transform; return root.position + Vector3.up * 1.5f; }
                var fc = held.GetComponent<FuelContainer>();
                if (fc != null && !fc.IsEmpty && nm.Fuel < nm.MaxFuel - 0.5f)
                {
                    key = "fuel";
                    if (FuelIntake.Instance != null) root = FuelIntake.Instance.transform;
                    Vector3 p = Lighthouse.Instance != null ? Lighthouse.Instance.IntakePosition : (root != null ? root.position : nm.LighthousePosition);
                    return p + Vector3.up * 1.5f;
                }
                return null;
            }
            // eli boş: Ruh Çanı'nda bekleyen hayalet varsa önce o, yoksa en yakın etkin arıza
            var bell = ReviveBell.Instance;
            if (bell != null && bell.GhostsInRoomCount > 0) { key = "bell"; root = bell.transform; return root.position + Vector3.up * 1.6f; }
            Breakdown best = null; float bd = float.MaxValue;
            foreach (var b in Breakdown.All)
            {
                if (b == null || !b.IsActive) continue;
                float d = (b.transform.position - lp.transform.position).sqrMagnitude;
                if (d < bd) { bd = d; best = b; }
            }
            if (best != null) { key = "bd" + best.GetInstanceID(); root = best.transform; return root.position + Vector3.up * 1.6f; }
            // [TELGRAF+OMUZ] arıza yoksa açık telgrafın hedefi (çan, çıkrık, anahtar, martının düşürdüğü eşya)
            if (td != null && td.TryGetMarker(lp.transform.position, null, out var tp, out root, out key)) return tp;
            // [M5] Kör Gece: çalan telsiz / açık SOS enkazı
            if (SosDirector.TryGetMarker(lp.transform.position, out var sp, out key, out root)) return sp;
            return null;
        }
    }
}
