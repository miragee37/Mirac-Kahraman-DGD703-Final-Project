// Split from UIStyle.cs (one type per file).
using System.Collections.Generic;
using Fener.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    /// <summary>Kritik sönümlü olmayan yay: ibreler, damga, kâğıt geçişleri.</summary>
    public struct Spring
    {
        public float value, velocity;
        public Spring(float v) { value = v; velocity = 0f; }
        /// <param name="freq">Hz</param><param name="damping">0..1 (1 = kritik)</param>
        public float Step(float target, float freq, float damping, float dt)
        {
            dt = Mathf.Min(dt, 0.05f);
            float w = freq * 2f * Mathf.PI;
            float f = 1f + 2f * dt * damping * w;
            float oo = w * w, hoo = dt * oo, hhoo = dt * hoo;
            float detInv = 1f / (f + hhoo);
            float detX = f * value + dt * velocity + hhoo * target;
            float detV = velocity + hoo * (target - value);
            value = detX * detInv; velocity = detV * detInv;
            return value;
        }
    }
}
