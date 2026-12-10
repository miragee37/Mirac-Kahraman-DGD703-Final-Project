// Split from EventDirector.cs (one type per file).
using System;
using System.Collections.Generic;
using Fener.Core;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public sealed class EventTicket
    {
        public enum TicketState : byte { Queued, Running, Done, Dropped }
        static int s_NextId = 1;

        public readonly int Id = s_NextId++;
        public EventKind Kind { get; internal set; }
        public EventSize Size { get; internal set; }
        public TicketState State { get; internal set; }
        public bool IsQueued => State == TicketState.Queued;
        public bool IsRunning => State == TicketState.Running;
        /// <summary>Bitti, düştü ya da hiç başlayamadı — yeni talep açılabilir.</summary>
        public bool IsFinished => State == TicketState.Done || State == TicketState.Dropped;
        /// <summary>start() çağrıldı ve true döndü.</summary>
        public bool Started { get; internal set; }

        internal Func<bool> start, isActive;
        internal Action onDropped;
        internal float maxWait, maxRun, queuedAt, startedAt;
        internal int priority;
        internal bool allowInFinal;

        /// <summary>Talep bitti (sistem kendisi bildirir; isActive verildiyse gerek yok).</summary>
        public void End() { var d = EventDirector.Instance; if (d != null) d.EndInternal(this); else if (!IsFinished) State = TicketState.Done; }
    }
}
