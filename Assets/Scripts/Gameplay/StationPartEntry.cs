// Split from GameplayPrefabs.cs (one type per file).
using System;
using System.Collections.Generic;
using Fener.Items;
using UnityEngine;

namespace Fener.Gameplay
{
    [Serializable]
    public class StationPartEntry
    {
        public StationPart part;
        public GameObject prefab;
    }
}
