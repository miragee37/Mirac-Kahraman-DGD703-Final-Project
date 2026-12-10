// [POLISH] Oturulabilir bank / sandalye: "[E] Otur" → oyuncu boş koltuğa oturur (PlayerController.SitLocal),
// hareket tuşu / zıplama / tekrar E ile kalkar. Banklar sahne nesnesidir (NetworkObject değil): koltuk kimlikleri her istemcide
// aynı sıralamayla (konuma göre) verilir, oturma durumu oyuncunun ağ değişkeninde (SeatId) taşınır → herkes oturanı görür.
using System.Collections.Generic;
using Fener.Core;
using Fener.Player;
using UnityEngine;

namespace Fener.Gameplay
{
    /// <summary>Bank/sandalye etkileşimi (yerel). Altındaki SeatPoint'ler koltuk yuvalarıdır.</summary>
    public class BenchSeat : MonoBehaviour, ILocalInteractable
    {
        SeatPoint[] m_Seats;
        SeatPoint[] Seats => m_Seats != null && m_Seats.Length > 0 ? m_Seats : (m_Seats = GetComponentsInChildren<SeatPoint>(true));

        SeatPoint MySeat(PlayerController v) { if (v == null || !v.IsSeated) return null; foreach (var s in Seats) if (s != null && s.Id == v.SeatId) return s; return null; }

        SeatPoint FreeSeatNear(PlayerController v)
        {
            SeatPoint best = null; float bd = float.MaxValue;
            foreach (var s in Seats)
            {
                if (s == null || s.Occupant != null) continue;
                float d = (s.transform.position - v.transform.position).sqrMagnitude;
                if (d < bd) { bd = d; best = s; }
            }
            return best;
        }

        public string GetPrompt(PlayerController viewer)
        {
            if (viewer == null || viewer.IsGhost) return "";
            if (MySeat(viewer) != null) return Loc.T("seat.stand");
            if (viewer.IsSeated) return "";
            return FreeSeatNear(viewer) != null ? Loc.T("seat.sit") : Loc.T("seat.full");
        }

        public bool CanInteract(PlayerController viewer)
        {
            if (viewer == null || viewer.IsGhost) return false;
            if (MySeat(viewer) != null) return true;
            return !viewer.IsSeated && !viewer.ExternalControl && FreeSeatNear(viewer) != null; // [v0.15.4] sapa kilitli sürücü oturamaz ([E] = bırak)
        }

        public float HoldDuration => 0f;
        public void OnInteractServer(ulong clientId) { }

        public void OnInteractLocal(PlayerController who)
        {
            if (who == null || !who.IsOwner) return;
            if (MySeat(who) != null) { who.StandLocal(); return; }
            var s = FreeSeatNear(who);
            if (s != null) who.SitLocal(s.Id);
        }
    }
}
