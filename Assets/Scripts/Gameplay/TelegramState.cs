// Split from TelegramDirector.cs (one type per file).
using System;
using System.Collections.Generic;
using Fener.AI;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public struct TelegramState : INetworkSerializable, IEquatable<TelegramState>
    {
        public byte uid, type, status;
        public bool hat;
        public int reward;
        public float progress, goal;
        public double deadline;     // sunucu zamanı (NetworkManager.ServerTime.Time)
        public ulong objId, objId2; // hedef nesneler (çan / çıkrık / sandık + anahtar / çalınan eşya)
        public Vector3 pos;         // nesne yoksa hedef konum

        public TelegramType Type => (TelegramType)type;
        public TelegramStatus Status => (TelegramStatus)status;
        public bool IsActive => status == (byte)TelegramStatus.Active;

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref uid); s.SerializeValue(ref type); s.SerializeValue(ref status); s.SerializeValue(ref hat);
            s.SerializeValue(ref reward); s.SerializeValue(ref progress); s.SerializeValue(ref goal); s.SerializeValue(ref deadline);
            s.SerializeValue(ref objId); s.SerializeValue(ref objId2); s.SerializeValue(ref pos);
        }

        public bool Equals(TelegramState o) => uid == o.uid && type == o.type && status == o.status && hat == o.hat && reward == o.reward
            && progress == o.progress && goal == o.goal && deadline == o.deadline && objId == o.objId && objId2 == o.objId2 && pos == o.pos;
    }
}
