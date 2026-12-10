// Bağlanırken sunucuya gönderilen oyuncu bilgisi (takma ad, renk, şapka, protokol sürümü). JSON → UTF8 byte[].
using System;
using System.Text;
using Fener.Core;
using UnityEngine;

namespace Fener.Network
{
    [Serializable]
    public class ConnectionPayload
    {
        public int protocol;
        public string nickname = "Bekçi";
        public int colorIndex;
        public int hatIndex;

        public const int MaxBytes = 1024;

        public static ConnectionPayload FromLocalProfile(int protocolVersion)
        {
            var p = LocalProfile.Current;
            return new ConnectionPayload
            {
                protocol = protocolVersion,
                nickname = p.EffectiveNickname,
                colorIndex = p.colorIndex,
                hatIndex = p.hatIndex
            };
        }

        public byte[] ToBytes() => Encoding.UTF8.GetBytes(JsonUtility.ToJson(this));

        /// <summary>Geçersiz/bozuk veri → null.</summary>
        public static ConnectionPayload FromBytes(byte[] data)
        {
            if (data == null || data.Length == 0 || data.Length > MaxBytes) return null;
            try
            {
                var p = JsonUtility.FromJson<ConnectionPayload>(Encoding.UTF8.GetString(data));
                if (p == null) return null;
                p.nickname = LocalProfile.SanitizeNickname(p.nickname);
                p.colorIndex = Mathf.Clamp(p.colorIndex, 0, 7);
                p.hatIndex = Mathf.Clamp(p.hatIndex, -1, 7);
                return p;
            }
            catch { return null; }
        }
    }
}
