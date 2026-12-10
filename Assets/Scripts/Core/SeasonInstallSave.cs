// Split from SeasonSave.cs (one type per file).
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Fener.Core
{
    [Serializable]
    public class SeasonInstallSave
    {
        public string id = "";
        /// <summary>Nokta sırasıyla kurulu mu: "10110" (1 = kurulu).</summary>
        public string points = "";
        /// <summary>Ismarlanmış ama takılmamış parçalar (açılmamış sandık + yerde duran), StationPart bayt değeri.</summary>
        public List<int> pending = new List<int>();
    }
}
