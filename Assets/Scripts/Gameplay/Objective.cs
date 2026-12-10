// Split from ObjectiveTracker.cs (one type per file).
using System;
using System.Collections.Generic;
using Fener.Core;
using Fener.Player;
using UnityEngine;

namespace Fener.Gameplay
{
    public struct Objective : IEquatable<Objective>
    {
        public string id;
        public string text;
        public ObjectiveUrgency urgency;
        public bool hasPosition;
        public Vector3 position;     // dünya işareti (UI isterse ok/ikon çizer)

        public bool Equals(Objective o) => id == o.id && text == o.text && urgency == o.urgency && hasPosition == o.hasPosition;
    }
}
