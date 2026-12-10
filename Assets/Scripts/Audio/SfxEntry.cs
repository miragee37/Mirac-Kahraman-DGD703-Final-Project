// Split from SfxLibrary.cs (one type per file).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fener.Audio
{
    [Serializable]
    public class SfxEntry
    {
        [Tooltip("Sesin kimliği (kod bu isimle çağırır)")] public string id;
        [Tooltip("Varyasyonlar; her çalışta rastgele biri seçilir")] public AudioClip[] variations = new AudioClip[0];
        [Tooltip("Temel ses seviyesi (0..1)")] [Range(0f, 1f)] public float volume = 1f;
        [Tooltip("Rastgele perde oranı (0.05 = ±%5)")] [Range(0f, 0.5f)] public float pitchRandom = 0.05f;
        [Tooltip("0 = 2D, 1 = tam 3D")] [Range(0f, 1f)] public float spatialBlend = 1f;
        [Tooltip("3D: bu mesafeye kadar tam ses")] public float minDistance = 2f;
        [Tooltip("3D: bu mesafeden sonra azalma durur")] public float maxDistance = 40f;
        [Tooltip("Ses kategorisi (seviye ayarı için)")] public SoundCategory category = SoundCategory.Sfx;
        [Tooltip("Döngülü ses mi (PlayAttached loop için önerilir)")] public bool loop;
        [Tooltip("Aynı anda en fazla kaç kopya (0 = sınırsız)")] public int maxInstances = 6;
    }
}
