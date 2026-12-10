// Yerel başarılar ve açtıkları şapkalar (güç vermez, GDD 2). Her istemci kendi profiline yazar.
// Şapka sırası: 0 Kasket, 1 Bere, 2 Kovboy, 3 Korsan, 4 Tavşan Kulağı, 5 Trafik Konisi, 6 Kaptan, 7 Silindir.
using Fener.Core;
using UnityEngine;

namespace Fener.Gameplay
{
    public static class Achievements
    {
        public const string FirstNight = "ilk_vardiya";
        public const string Season = "sezon_tamam";
        public const string Reviver = "ruh_cagiran";
        public const string ShipCrash = "enkaz_avcisi";
        public const string Fired = "kovuldu";
        public const string Rich = "altin_eller";
        /// <summary>"Altın Eller": bir gecede bu kadar akçe teslim et.</summary>
        public const int RichThreshold = 300;

        public static readonly string[] All = { FirstNight, Season, Reviver, ShipCrash, Fired, Rich };

        // [POLISH] Yerelleştirildi: "ach.<id>".
        public static string Title(string id)
        {
            if (string.IsNullOrEmpty(id) || !Loc.Has("ach." + id)) return id;
            return id == Rich ? Loc.F("ach." + id, RichThreshold) : Loc.T("ach." + id);
        }

        public static int HatFor(string id)
        {
            switch (id)
            {
                case FirstNight: return 2;   // Kovboy
                case ShipCrash: return 3;    // Korsan
                case Reviver: return 4;      // Tavşan Kulağı
                case Fired: return 5;        // Trafik Konisi
                case Season: return 6;       // Kaptan
                case Rich: return 7;         // Silindir
                default: return -1;
            }
        }

        public static string HatName(int index) => index >= 0 && index < 8 ? Loc.T("hat." + index) : "";

        /// <summary>Yerel profilde başarıyı aç (+şapka). save=false ise çağıran Save() yapmalı.</summary>
        public static bool Grant(string id, bool save = true)
        {
            if (!NightManager.ProfileUpdatesEnabled || string.IsNullOrEmpty(id)) return false;
            try
            {
                var p = LocalProfile.Current;
                if (p.HasAchievement(id)) return false;
                p.achievements.Add(id);
                int hat = HatFor(id);
                if (hat >= 0 && !p.unlockedHats.Contains(hat)) p.unlockedHats.Add(hat);
                if (save) p.Save();
                GameplayEvents.RaiseAchievement(id, Title(id), hat);
                if (hat >= 0) GameplayEvents.RaiseToast(Loc.F("toast.achHat", Title(id), HatName(hat)), ToastKind.Good);
                else GameplayEvents.RaiseToast(Loc.F("toast.ach", Title(id)), ToastKind.Good);
                return true;
            }
            catch (System.Exception e) { Debug.LogWarning("[FENER] Başarı kaydedilemedi: " + e.Message); return false; }
        }
    }
}
