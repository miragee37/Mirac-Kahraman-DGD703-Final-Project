// Fener shader'ları için ortak gürültü fonksiyonları (hash, value noise, fbm, bayer dither).
#ifndef FENER_NOISE_INCLUDED
#define FENER_NOISE_INCLUDED

// sRGB -> lineer (vertex renkleri sRGB saklanir)
half3 FenerSrgbToLinear(half3 c)
{
#if defined(UNITY_COLORSPACE_GAMMA)
    return c;
#else
    return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
#endif
}

float FenerHash21(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float FenerHash31(float3 p)
{
    p = frac(p * 0.3183099 + 0.1);
    p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float3 FenerHash33(float3 p)
{
    p = float3(dot(p, float3(127.1, 311.7, 74.7)), dot(p, float3(269.5, 183.3, 246.1)), dot(p, float3(113.5, 271.9, 124.6)));
    return frac(sin(p) * 43758.5453123);
}

float FenerValueNoise2(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);
    float a = FenerHash21(i);
    float b = FenerHash21(i + float2(1, 0));
    float c = FenerHash21(i + float2(0, 1));
    float d = FenerHash21(i + float2(1, 1));
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}

float FenerValueNoise3(float3 p)
{
    float3 i = floor(p);
    float3 f = frac(p);
    float3 u = f * f * (3.0 - 2.0 * f);
    float n000 = FenerHash31(i);
    float n100 = FenerHash31(i + float3(1, 0, 0));
    float n010 = FenerHash31(i + float3(0, 1, 0));
    float n110 = FenerHash31(i + float3(1, 1, 0));
    float n001 = FenerHash31(i + float3(0, 0, 1));
    float n101 = FenerHash31(i + float3(1, 0, 1));
    float n011 = FenerHash31(i + float3(0, 1, 1));
    float n111 = FenerHash31(i + float3(1, 1, 1));
    float x00 = lerp(n000, n100, u.x);
    float x10 = lerp(n010, n110, u.x);
    float x01 = lerp(n001, n101, u.x);
    float x11 = lerp(n011, n111, u.x);
    return lerp(lerp(x00, x10, u.y), lerp(x01, x11, u.y), u.z);
}

float FenerFbm2(float2 p)
{
    float v = 0.0;
    float a = 0.5;
    [unroll] for (int i = 0; i < 4; i++)
    {
        v += a * FenerValueNoise2(p);
        p = p * 2.03 + float2(17.1, 9.2);
        a *= 0.5;
    }
    return v;
}

float FenerFbm3(float3 p)
{
    float v = 0.0;
    float a = 0.5;
    [unroll] for (int i = 0; i < 3; i++)
    {
        v += a * FenerValueNoise3(p);
        p = p * 2.07 + float3(11.3, 7.7, 3.1);
        a *= 0.5;
    }
    return v;
}

// 4x4 Bayer matrisi [0,1)
float FenerBayer4(float2 pixel)
{
    uint2 p = uint2(fmod(pixel, 4.0));
    const float m[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    return (m[p.y * 4 + p.x] + 0.5) / 16.0;
}

#endif
