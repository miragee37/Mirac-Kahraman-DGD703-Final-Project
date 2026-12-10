// Fener Bekçileri - Prosedürel gökyüzü (skybox): gece gradyanı + yıldızlar + ay diski + ufuk parıltısı + bulutlar.
// _NightBlend: 0 = gün batımı (kulübe/hub), 1 = gece. DayNightLighting bu değeri ve _MoonDir / _SunDir'i ayarlar.
Shader "Fener/Sky"
{
    Properties
    {
        _NightBlend("Night Blend", Range(0,1)) = 1
        [Header(Night)]
        _NightZenith("Night Zenith", Color) = (0.010, 0.016, 0.050, 1)
        _NightHorizon("Night Horizon", Color) = (0.070, 0.085, 0.170, 1)
        _NightGlow("Night Horizon Glow", Color) = (0.16, 0.14, 0.26, 1)
        [Header(Dusk)]
        _DuskZenith("Dusk Zenith", Color) = (0.16, 0.20, 0.42, 1)
        _DuskHorizon("Dusk Horizon", Color) = (0.98, 0.52, 0.34, 1)
        _DuskGlow("Dusk Sun Glow", Color) = (1.0, 0.62, 0.30, 1)
        [Header(Bodies)]
        _MoonDir("Moon Direction", Vector) = (-0.35, 0.42, 0.84, 0)
        _SunDir("Sun Direction", Vector) = (0.0, 0.06, -1.0, 0)
        [HDR] _MoonColor("Moon Color", Color) = (2.2, 2.3, 2.6, 1)
        _MoonSize("Moon Size", Range(0.005, 0.1)) = 0.035
        [HDR] _SunColor("Sun Color", Color) = (6, 3.2, 1.4, 1)
        _SunSize("Sun Size", Range(0.005, 0.1)) = 0.045
        _StarDensity("Star Density", Range(0,1)) = 0.6
        _StarBrightness("Star Brightness", Float) = 1.6
        [Header(Clouds)]
        _CloudCover("Cloud Cover", Range(0,1)) = 0.45
        _CloudSpeed("Cloud Speed", Float) = 0.004
        _NightCloudColor("Night Cloud Color", Color) = (0.035, 0.045, 0.08, 1)
        _DuskCloudColor("Dusk Cloud Color", Color) = (0.55, 0.32, 0.38, 1)
        _Exposure("Exposure", Float) = 1
        _HorizonHaze("Horizon Haze (fog blend)", Range(0,1)) = 0.85
        [Header(Eclipse M5)]
        _Eclipse("Eclipse (0 = yok, 1 = tam)", Range(0,1)) = 0
        [HDR] _EclipseColor("Eclipse Moon Color", Color) = (0.62, 0.13, 0.06, 1)
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FenerNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _NightBlend;
                half4 _NightZenith, _NightHorizon, _NightGlow;
                half4 _DuskZenith, _DuskHorizon, _DuskGlow;
                float4 _MoonDir, _SunDir;
                half4 _MoonColor, _SunColor;
                half _MoonSize, _SunSize;
                half _StarDensity, _StarBrightness;
                half _CloudCover;
                float _CloudSpeed;
                half4 _NightCloudColor, _DuskCloudColor;
                half _Exposure;
                half _HorizonHaze;
                half _Eclipse;
                half4 _EclipseColor;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            float Stars(float3 d, float scale, float threshold)
            {
                float3 p = d * scale;
                float3 cell = floor(p);
                float3 f = frac(p);
                float h = FenerHash31(cell);
                float3 r = FenerHash33(cell) * 0.6 + 0.2;
                float dist = length(f - r);
                float size = 0.06 + 0.1 * frac(h * 13.7);
                float s = smoothstep(size, 0.0, dist) * step(threshold, h);
                float tw = 0.65 + 0.35 * sin(_Time.y * (1.5 + h * 4.0) + h * 40.0);
                return s * tw * (0.5 + frac(h * 7.3));
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float y = d.y;
                float up = saturate(y);
                float nb = _NightBlend;
                float ec = saturate(_Eclipse) * nb;           // [M5] ay tutulması
                float haloK = lerp(1.0, 0.08, ec);
                half3 haloCol = lerp(_MoonColor.rgb, _EclipseColor.rgb * 0.6, ec);

                // Gradyan
                float hz = pow(1.0 - up, 3.0);
                half3 nightCol = lerp(_NightZenith.rgb, _NightHorizon.rgb, hz);
                half3 duskCol = lerp(_DuskZenith.rgb, _DuskHorizon.rgb, pow(1.0 - up, 2.2));
                // ufkun altı (deniz yönü) koyulaşsın
                float below = saturate(-y * 4.0);
                nightCol = lerp(nightCol, _NightHorizon.rgb * 0.55, below);
                duskCol = lerp(duskCol, _DuskHorizon.rgb * 0.45, below);

                float3 moonDir = normalize(_MoonDir.xyz);
                float3 sunDir = normalize(_SunDir.xyz);
                float mdot = dot(d, moonDir);
                float sdot = dot(d, sunDir);

                // Ufuk parıltısı
                float horizonBand = exp(-abs(y) * 9.0);
                nightCol += _NightGlow.rgb * horizonBand * (0.5 + 0.5 * saturate(mdot * 0.5 + 0.5)) * lerp(1.0, 0.45, ec);
                duskCol += _DuskGlow.rgb * horizonBand * pow(saturate(sdot * 0.5 + 0.5), 3.0) * 1.2;
                duskCol += _DuskGlow.rgb * pow(saturate(sdot), 12.0) * 0.8;

                // Ay hale
                nightCol *= lerp(1.0, 0.62, ec);
                nightCol += haloCol * 0.04 * pow(saturate(mdot), 40.0) * haloK;
                nightCol += haloCol * 0.015 * pow(saturate(mdot), 6.0) * haloK;

                half3 col = lerp(duskCol, nightCol, nb);

                // Yıldızlar
                float starMask = smoothstep(0.02, 0.35, y) * nb;
                float st = Stars(d, 160.0, 1.0 - _StarDensity * 0.35) + Stars(d, 320.0, 1.0 - _StarDensity * 0.25) * 0.6;
                col += st * _StarBrightness * starMask * half3(0.85, 0.9, 1.0) * (1.0 + ec * 0.7);

                // Bulutlar (ufka doğru sıkışan düzlem projeksiyonu)
                float2 cuv = d.xz / (abs(y) + 0.18);
                float tc = _Time.y * _CloudSpeed;
                float c = FenerFbm2(cuv * 1.3 + float2(tc, tc * 0.4));
                float c2 = FenerFbm2(cuv * 2.7 - float2(tc * 1.6, 0));
                float cloud = smoothstep(1.0 - _CloudCover, 1.0 - _CloudCover + 0.28, c * 0.75 + c2 * 0.35);
                cloud *= smoothstep(-0.02, 0.12, y);
                half3 cloudCol = lerp(_DuskCloudColor.rgb * (0.7 + 0.6 * pow(saturate(sdot * 0.5 + 0.5), 2.0)), _NightCloudColor.rgb, nb);
                // ay kenar aydınlatması
                cloudCol *= lerp(1.0, 0.55, ec);
                cloudCol += haloCol * 0.05 * pow(saturate(mdot), 8.0) * nb * (1.0 - cloud * 0.5) * haloK;
                col = lerp(col, cloudCol, cloud * 0.92);

                // Ay diski (bulutların arkasından hafif görünür)
                float moonR = 1.0 - _MoonSize * _MoonSize * 0.5;
                float moonDisk = smoothstep(moonR - 0.00012, moonR + 0.00004, mdot);
                float crater = FenerValueNoise2((d.xy - moonDir.xy) * 220.0) * 0.25 + 0.75;
                // [M5] tutulma: kan ayı — koyu kızıl çekirdek, gölgenin kenarında hafif açık bakır halka
                float rr = saturate((1.0 - mdot) / max(1e-5, 1.0 - moonR));
                half3 bloodMoon = _EclipseColor.rgb * crater * (0.45 + 0.75 * rr * rr);
                half3 moonCol = lerp(_MoonColor.rgb * crater, bloodMoon, smoothstep(0.0, 1.0, ec));
                col = lerp(col, moonCol, moonDisk * nb * (1.0 - cloud * 0.75));

                // Güneş
                float sunR = 1.0 - _SunSize * _SunSize * 0.5;
                float sunDisk = smoothstep(sunR - 0.0002, sunR + 0.00005, sdot);
                col = lerp(col, _SunColor.rgb, sunDisk * (1.0 - nb) * (1.0 - cloud * 0.6));

                // ufuk pusu: deniz (sis rengi) ile gökyüzü arasında sert çizgi olmasın
                float haze = saturate(exp(-max(y, 0.0) * 9.0) * _HorizonHaze + below);
                col = lerp(col, unity_FogColor.rgb, haze);
                return half4(col * _Exposure, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
