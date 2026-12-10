// Split from ResultData.cs (one type per file).
using System.Collections.Generic;
using Fener.Core;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    /// <summary>Bir oyuncunun bir gecelik istatistikleri.</summary>
    public struct PlayerNightStats : INetworkSerializable
    {
        public ulong clientId;
        public FixedString64Bytes name;
        public int itemsBroken;
        public int deaths;
        public float fuelPoured;
        public int akceDelivered;
        public int itemsDelivered;
        public float longestFall;
        public int revivesGiven;
        public int repairs;
        public int bashes;          // [TELGRAF+OMUZ] omuzla yere serdiği
        public int launches;        // [M2] mancınıkla fırlatıldığı (NightPlayerLaunches)
        public int skewersCooked;   // [ŞİŞ] yediği kızarmış şiş
        public int skewersBurnt;    // [ŞİŞ] yediği kömür (yanık şiş)
        public int betNet;          // [İDDİA] mancınık iddiası net akçe (+/−)

        public string Name => name.ToString();

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref clientId);
            s.SerializeValue(ref name);
            s.SerializeValue(ref itemsBroken);
            s.SerializeValue(ref deaths);
            s.SerializeValue(ref fuelPoured);
            s.SerializeValue(ref akceDelivered);
            s.SerializeValue(ref itemsDelivered);
            s.SerializeValue(ref longestFall);
            s.SerializeValue(ref revivesGiven);
            s.SerializeValue(ref repairs);
            s.SerializeValue(ref bashes);
            s.SerializeValue(ref launches);
            s.SerializeValue(ref skewersCooked);
            s.SerializeValue(ref skewersBurnt);
            s.SerializeValue(ref betNet); // [İDDİA]
        }
    }
}
