// Fener/VertexColorLit ortak girdileri: malzeme sabitleri + rüzgâr salınımı (tüm pass'ler aynı deformasyonu kullanır).
#ifndef FENER_VERTEXLIT_INPUT_INCLUDED
#define FENER_VERTEXLIT_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "FenerNoise.hlsl"

CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
    half4 _EmissionColor;
    half _Smoothness;
    half _Metallic;
    half _VertexEmission;
    half _Wind;
    half _WindSpeed;
    half _Cull;
    half _RimStrength;
    half4 _RimColor;
CBUFFER_END

half3 FenerVertexColorToLinear(half3 c)
{
#if defined(UNITY_COLORSPACE_GAMMA)
    return c;
#else
    return FenerSrgbToLinear(c);
#endif
}

// Nesne uzayında yüksekliğe bağlı (pivot altta) rüzgâr salınımı, dünya uzayında uygulanır.
float3 FenerApplyWind(float3 positionWS, float3 positionOS)
{
    if (_Wind > 0.0001)
    {
        // [A-liste] kök sabit: yerden ilk 3 cm hiç oynamaz (jitter'lı kök köşeleri dahil), üstü yükseklikle artar.
        // Not: rüzgârlı nesneler statik batch'lenmez (IslandLayout.Place) — nesne uzayı korunur, öbek kaymaz.
        float h = max(0.0, positionOS.y - 0.03);
        float3 origin = TransformObjectToWorld(float3(0, 0, 0));
        float t = _Time.y * _WindSpeed;
        float phase = origin.x * 0.37 + origin.z * 0.23;
        float sway = sin(t + phase) * 0.7 + sin(t * 2.3 + phase * 1.7 + positionOS.y * 0.8) * 0.3;
        float sway2 = cos(t * 0.8 + phase * 1.3) * 0.5;
        positionWS.x += sway * _Wind * h;
        positionWS.z += sway2 * _Wind * h;
    }
    return positionWS;
}

#endif
