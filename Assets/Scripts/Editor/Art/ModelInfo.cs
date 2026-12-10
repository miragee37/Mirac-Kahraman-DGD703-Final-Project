// Split from ArtIO.cs (one type per file).
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Fener.EditorTools.Art
{
    /// <summary>Üretilmiş bir modelin bilgisi: mesh, alt-mesh slot adları, opsiyonel çarpışma mesh'i.</summary>
    public class ModelInfo
    {
        public string name;
        public string category;
        public Mesh mesh;
        public List<string> slots;
        public Mesh collider;
    }
}
