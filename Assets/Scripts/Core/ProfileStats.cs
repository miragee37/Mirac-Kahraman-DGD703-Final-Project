// Split from LocalProfile.cs (one type per file).
using System;
using System.Collections.Generic;
using System.IO;
using Fener.Core;
using UnityEngine;

namespace Fener.Core
{
    [Serializable]
    public class ProfileStats
    {
        public int nightsPlayed;
        public int nightsSucceeded;
        public int nightsFailed;
        public int seasonsCompleted;
        public int timesFired;
        public int knockouts;          // hayalet olma sayısı
        public int revivesGiven;       // başkasını diriltme
        public int ragdolls;           // yere serilme
        public int itemsDelivered;
        public int moneyEarned;
        public int itemsBroken;
        public float fuelPoured;
        public int repairsDone;
        public int shipsSaluted;
        public int ghostBoos;
        public int slaps;
        public float metersWalked;
    }
}
