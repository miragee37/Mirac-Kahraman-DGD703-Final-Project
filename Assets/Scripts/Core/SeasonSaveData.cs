// Split from SeasonSave.cs (one type per file).
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Fener.Core
{
    [Serializable]
    public class SeasonSaveData
    {
        public int version = SeasonSave.CurrentVersion;
        public string savedAt = "";
        public string appVersion = "";
        // çekirdek (NightManager)
        public int nightIndex;            // 0 tabanlı: yüklenince bu gecenin kulübe evresinden başlanır
        public int teamMoney;
        public int strikes;
        public int upgrades;              // UpgradeCatalog bit maskesi
        public bool seasonComplete;       // sonsuz mod açıldı mı
        public int runNightsSucceeded;    // sezon mektubu istatistiği
        // sezon istatistikleri (rapor / mektup)
        public int nightsPlayed;
        public int nightsFailed;
        public int totalEarned;
        public int totalShipsSaluted;
        public int totalShipsCrashed;
        public int catapultHits, catapultMisses;
        // dünya
        public float depotLevel;
        public List<SeasonInstallSave> installs = new List<SeasonInstallSave>();
        public List<int> trees = new List<int>();          // TreeFelling durum baytı (0 ayakta … 255 kütük)
        public List<int> treeClearedNights = new List<int>();

        public int NightNumber => nightIndex + 1;

        /// <summary>Mantıksız değerleri reddeder (bozuk/elle oynanmış kayıt).</summary>
        public bool IsSane(int maxStrikes)
        {
            if (version != SeasonSave.CurrentVersion) return false;
            if (nightIndex < 0 || nightIndex > 98) return false;
            if (teamMoney < 0 || teamMoney > 10000000) return false;
            if (strikes < 0 || (maxStrikes > 0 && strikes >= maxStrikes)) return false;
            if (installs == null) installs = new List<SeasonInstallSave>();
            if (trees == null) trees = new List<int>();
            if (treeClearedNights == null) treeClearedNights = new List<int>();
            foreach (var i in installs) if (i != null && i.pending == null) i.pending = new List<int>();
            if (float.IsNaN(depotLevel) || depotLevel < 0f) depotLevel = 0f;
            return true;
        }
    }
}
