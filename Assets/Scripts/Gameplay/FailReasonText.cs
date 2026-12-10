// Split from GameplayTypes.cs (one type per file).
using Fener.Core;
using UnityEngine;

namespace Fener.Gameplay
{
    public static class FailReasonText
    {
        public static string Get(NightFailReason r)
        {
            switch (r)
            {
                case NightFailReason.LampOut: return Loc.F("fail.lampOut", Mathf.RoundToInt(GameBalance.Current.lighthouseOutFailSeconds));
                case NightFailReason.AllGhosts: return Loc.T("fail.ghosts");
                case NightFailReason.QuotaMissed: return Loc.T("fail.quota");
                case NightFailReason.MailShip: return Loc.T("fail.mail");
                default: return "";
            }
        }
    }
}
