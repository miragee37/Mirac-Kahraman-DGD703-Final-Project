// Fener/Ghost çekirdek kodu (derinlik ön-geçişi ve parıltı geçişi ortak).
#ifndef FENER_GHOST_CORE_INCLUDED
#define FENER_GHOST_CORE_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "FenerNoise.hlsl"

CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
    half4 _RimColor;
    half _Alpha;
    half _RimPower;
    half _RimIntensity;
    half _Flicker;
    float _WobbleAmount;
    float _WobbleSpeed;
    half _VertexColorMix;
CBUFFER_END

struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    float3 normalWS : TEXCOORD1;
    half4 color : TEXCOORD2;
    half fogFactor : TEXCOORD3;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

Varyings vert(Attributes v)
{
    Varyings o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    float3 p = v.positionOS.xyz;
    float t = _Time.y * _WobbleSpeed;
    p += v.normalOS * sin(t + p.y * 6.0 + p.x * 3.0) * _WobbleAmount;
    o.positionWS = TransformObjectToWorld(p);
    o.positionCS = TransformWorldToHClip(o.positionWS);
    o.normalWS = TransformObjectToWorldNormal(v.normalOS);
    o.color = v.color;
    o.fogFactor = ComputeFogFactor(o.positionCS.z);
    return o;
}

half4 fragDepth(Varyings i) : SV_Target { return 0; }

half4 frag(Varyings i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    float3 n = normalize(i.normalWS);
    float3 vdir = GetWorldSpaceNormalizeViewDir(i.positionWS);
    half rim = pow(1.0 - saturate(dot(n, vdir)), _RimPower);
    float t = _Time.y;
    half flick = 1.0 - _Flicker * (0.5 + 0.5 * sin(t * 23.0 + sin(t * 7.3) * 3.0)) * step(0.55, FenerValueNoise2(float2(t * 4.0, 0.0)));
    half3 vcol = FenerSrgbToLinear(i.color.rgb);
    half3 body = lerp(_BaseColor.rgb, _BaseColor.rgb * vcol * 1.5, _VertexColorMix);
    half3 col = body * _Alpha + _RimColor.rgb * rim * _RimIntensity * _BaseColor.a;
    half a = saturate(_Alpha + rim * 0.8) * flick;
    col *= flick;
    col = MixFogColor(col, half3(0, 0, 0), i.fogFactor);
    return half4(col, a);
}

#endif
