// [POLISH] Fener merdiveni takılma taraması: Island sahnesini açar, spiral rampa boyunca oyuncu kapsülünü (r 0.35, boy 1.8)
// üç yarıçapta ileri doğru süpürür ve basamak yüksekliğinin üstünde kalan engelleri (yükseklik, collider adı) loglar.
// Batch: tools/unity-run.ps1 -Method Fener.EditorTools.Build.StairProbe.Run
using System;
using System.Collections.Generic;
using Fener.Core;
using Fener.Visual;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Fener.EditorTools.Build
{
    public static class StairProbe
    {
        public static void Run()
        {
            int code = 0;
            try { Probe(); } catch (Exception e) { Debug.LogError("[FENER] StairProbe: " + e); code = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        static void Probe()
        {
            EditorSceneManager.OpenScene(ProjectSetup.IslandScene, OpenSceneMode.Single);
            Physics.SyncTransforms();
            Vector3 b = IslandAnchors.LighthouseBase;
            float rise = LighthouseSpec.StairRise, turns = LighthouseSpec.StairTurns, start = LighthouseSpec.StairStartAngle;
            int mask = Layers.GroundMask;
            const float r = 0.35f, h = 1.8f, step = 0.35f;
            var report = new SortedDictionary<int, string>();
            int hits = 0;
            // [LEFTOVERS] son yarım turda iç şerit (r < 1.12) küpeşte duvarıyla kapalı: 0.95'teki engeller orada beklenir
            foreach (float rad in new[] { 0.95f, 1.55f, 1.95f, 2.3f })
            {
                int n = 900;
                for (int k = 0; k < n; k++)
                {
                    float t = k / (float)n;
                    float ang = start + t * turns * 360f;
                    float y = LighthouseSpec.PlinthHeight + t * rise;
                    Vector3 feet = b + GenPolar(ang, rad, y);
                    Vector3 next = b + GenPolar(start + (t + 0.004f) * turns * 360f, rad, LighthouseSpec.PlinthHeight + (t + 0.004f) * rise);
                    Vector3 dir = next - feet; dir.y = 0f; float dist = dir.magnitude; dir /= Mathf.Max(1e-4f, dist);
                    // [LEFTOVERS] iniş yönü: ayak bir basamak aşağıda, geriye doğru tarama
                    {
                        Vector3 prevFeet = b + GenPolar(start + (t - 0.004f) * turns * 360f, rad, LighthouseSpec.PlinthHeight + (t - 0.004f) * rise);
                        Vector3 back = prevFeet - feet; back.y = 0f; float bdist = back.magnitude; back /= Mathf.Max(1e-4f, bdist);
                        Vector3 q0 = feet + Vector3.up * (step + r), q1 = feet + Vector3.up * (h - r);
                        if (t > 0.01f && Physics.CapsuleCast(q0, q1, r * 0.95f, back, out var bh, bdist + 0.05f, mask, QueryTriggerInteraction.Ignore))
                        {
                            hits++;
                            int key = 200000 + Mathf.RoundToInt(y * 10f);
                            if (!report.ContainsKey(key)) report[key] = $"İNİŞ y={y:F2} r={rad:F2} açı={Mathf.Repeat(ang, 360f):F0} → {Path(bh.collider.transform)} nokta={bh.point - b}";
                        }
                    }
                    // kapsül tabanı basamak yüksekliği kadar yukarıda: bunun üstündeki her şey "takılma"
                    Vector3 p0 = feet + Vector3.up * (step + r), p1 = feet + Vector3.up * (h - r);
                    if (Physics.CapsuleCast(p0, p1, r * 0.95f, dir, out var hit, dist + 0.05f, mask, QueryTriggerInteraction.Ignore))
                    {
                        hits++;
                        int key = Mathf.RoundToInt(y * 10f);
                        if (!report.ContainsKey(key))
                            report[key] = $"y={y:F2} r={rad:F2} açı={Mathf.Repeat(ang, 360f):F0} → {Path(hit.collider.transform)} nokta={hit.point - b} normal={hit.normal}";
                    }
                    // tavan: bir üst tur kafaya değiyor mu?
                    if (Physics.SphereCast(feet + Vector3.up * 0.5f, r * 0.9f, Vector3.up, out var up, h - 0.5f - r, mask, QueryTriggerInteraction.Ignore))
                    {
                        int key = 100000 + Mathf.RoundToInt(y * 10f);
                        if (!report.ContainsKey(key)) report[key] = $"TAVAN y={y:F2} r={rad:F2} → {Path(up.collider.transform)} yükseklik={up.point.y - feet.y:F2}";
                    }
                }
            }
            Debug.Log($"[FENER] StairProbe: {hits} engel örneği, {report.Count} benzersiz");
            foreach (var kv in report) Debug.Log("[FENER] StairProbe " + kv.Value);
        }

        static Vector3 GenPolar(float deg, float r, float y) { float a = deg * Mathf.Deg2Rad; return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
        static string Path(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
    }
}
