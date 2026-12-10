// Fener Bekçileri - Stilize low-poly deniz: vertex dalgaları (WaterSurface.cs ile birebir aynı formül), düz gölgeli yüzey,
// sahne derinliğine göre sığ/derin renk, kıyı + tepe köpüğü, fresnel, ay parıltısı (spekülar) ve ek ışıklar (fener ışını).
Shader "Fener/Water"
{
    Properties
    {
        _ShallowColor("Shallow Color", Color) = (0.12, 0.42, 0.46, 1)
        _DeepColor("Deep Color", Color) = (0.015, 0.05, 0.10, 1)
        _DepthRange("Depth Range (m)", Float) = 6
        _ShoreAlpha("Shore Transparency", Range(0,1)) = 0.35
        [HDR] _ReflectColor("Reflection (Sky) Color", Color) = (0.12, 0.16, 0.30, 1)
        _FresnelPower("Fresnel Power", Float) = 4
        _FresnelStrength("Fresnel Strength", Range(0,1)) = 0.75
        _SpecPower("Specular Power", Float) = 70
        _SpecIntensity("Specular Intensity", Float) = 1.2
        _FoamColor("Foam Color", Color) = (0.85, 0.92, 1, 1)
        _FoamDistance("Shore Foam Distance", Float) = 1.4
        _CrestFoam("Crest Foam Height", Float) = 0.55
        _NoiseTex("Noise", 2D) = "gray" {}
        _WaveA("Wave A (dirX, dirZ, amp, length)", Vector) = (1, 0.35, 0.32, 22)
        _WaveB("Wave B", Vector) = (-0.4, 1, 0.20, 13)
        _WaveC("Wave C", Vector) = (0.7, -0.8, 0.12, 7.5)
        _WaveD("Wave D", Vector) = (-0.9, -0.3, 0.07, 4.2)
        _WaveSpeed("Wave Speed", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-100" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "FenerNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                float _DepthRange;
                half _ShoreAlpha;
                half4 _ReflectColor;
                half _FresnelPower;
                half _FresnelStrength;
                half _SpecPower;
                half _SpecIntensity;
                half4 _FoamColor;
                float _FoamDistance;
                float _CrestFoam;
                float4 _NoiseTex_ST;
                float4 _WaveA;
                float4 _WaveB;
                float4 _WaveC;
                float4 _WaveD;
                float _WaveSpeed;
            CBUFFER_END
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);

            float SingleWave(float4 w, float2 p, float t)
            {
                float2 d = normalize(w.xy);
                float k = 6.2831853 / max(w.w, 0.01);
                float c = sqrt(9.8 / k) * _WaveSpeed;
                return w.z * sin(k * (dot(d, p) - c * t));
            }

            float WaveHeight(float2 p, float t)
            {
                return SingleWave(_WaveA, p, t) + SingleWave(_WaveB, p, t) + SingleWave(_WaveC, p, t) + SingleWave(_WaveD, p, t);
            }

            // Analitik eğim (yumuşak normal) — ışıklandırma için; geometri yine düz gölgeli kalır
            float2 SingleSlope(float4 w, float2 p, float t)
            {
                float2 d = normalize(w.xy);
                float k = 6.2831853 / max(w.w, 0.01);
                float c = sqrt(9.8 / k) * _WaveSpeed;
                return d * (w.z * k * cos(k * (dot(d, p) - c * t)));
            }
            float3 SmoothWaveNormal(float2 p, float t, float fade)
            {
                // sadece uzun dalgalar + yumuşatma: düzenli parıltı benekleri oluşmasın
                float2 s = (SingleSlope(_WaveA, p, t) + SingleSlope(_WaveB, p, t) * 0.6 + SingleSlope(_WaveC, p, t) * 0.25) * fade * 0.45;
                return normalize(float3(-s.x, 1.0, -s.y));
            }

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 screenPos  : TEXCOORD1;
                float  waveH      : TEXCOORD2;
                half   fogFactor  : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float h = WaveHeight(posWS.xz, _Time.y) * saturate(1.0 - (length(posWS.xz) - 190.0) / 40.0); // uzak iri ızgarada dalga yok
                posWS.y += h;
                o.positionWS = posWS;
                o.waveH = h;
                o.positionCS = TransformWorldToHClip(posWS);
                o.screenPos = ComputeScreenPos(o.positionCS);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // Düz gölgeli (faceted) normal
                float3 dpx = ddx(i.positionWS);
                float3 dpy = ddy(i.positionWS);
                float3 n = normalize(cross(dpy, dpx));
                if (n.y < 0) n = -n;
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float fadeW = saturate(1.0 - (length(i.positionWS.xz) - 190.0) / 40.0);
                float3 ns = SmoothWaveNormal(i.positionWS.xz, _Time.y, fadeW);
                // yüz normali ile yumuşak normal karışımı: düz gölgeli görünüm korunur, parıltı yumuşar
                float3 nl = normalize(lerp(n, ns, 0.75));

                // Derinlik farkı
                float2 suv = i.screenPos.xy / i.screenPos.w;
                float rawD = SampleSceneDepth(suv);
                float sceneEye = LinearEyeDepth(rawD, _ZBufferParams);
                float waterEye = i.screenPos.w;
                float depthDiff = max(0.0, sceneEye - waterEye);
                // Kamera açısına göre yaklaşık dikey derinlik
                float vertical = depthDiff * saturate(abs(v.y) + 0.15);

                float t = _Time.y;
                float noiseA = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, i.positionWS.xz * 0.045 + float2(t * 0.012, t * 0.008)).r;
                float noiseB = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, i.positionWS.xz * 0.11 - float2(t * 0.02, -t * 0.015)).g;
                float noise = noiseA * 0.6 + noiseB * 0.4;

                half depthT = saturate(vertical / _DepthRange);
                half3 waterCol = lerp(_ShallowColor.rgb, _DeepColor.rgb, sqrt(depthT));

                // Aydınlatma
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = n;
                inputData.viewDirectionWS = v;
                inputData.normalizedScreenSpaceUV = suv;
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half shadow = mainLight.shadowAttenuation;
                half ndl = saturate(dot(n, mainLight.direction));
                half3 ambient = SampleSH(n);
                half3 diffuse = waterCol * (ambient + mainLight.color * ndl * shadow * 0.6);

                half3 hv = normalize(mainLight.direction + v);
                // geniş yumuşak yansıma şeridi + gürültüyle kırılmış ince parıltı
                half spec = pow(saturate(dot(ns, hv)), _SpecPower) * _SpecIntensity;
                spec *= 0.55 + 0.9 * smoothstep(0.45, 0.8, noise);
                spec = min(spec, 1.6);
                half3 specular = mainLight.color * spec * shadow;

                half3 addCol = 0;
            #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.positionWS);
                    half3 lc = l.color * l.distanceAttenuation;
                    half ndl2 = saturate(dot(n, l.direction));
                    half3 h2 = normalize(l.direction + v);
                    addCol += waterCol * lc * ndl2 * 0.8 + lc * min(pow(saturate(dot(ns, h2)), _SpecPower * 0.35) * _SpecIntensity * 0.5, 1.0);
                LIGHT_LOOP_END
            #endif

                half fres = pow(1.0 - saturate(dot(nl, v)), _FresnelPower) * _FresnelStrength;
                half3 col = lerp(diffuse, _ReflectColor.rgb, fres) + specular + addCol;

                // Köpük: kıyı + dalga tepesi
                // yumuşak, kırık kıyı köpüğü bandı
                half shoreT = 1.0 - saturate(vertical / _FoamDistance);
                half wave = 0.5 + 0.5 * sin(shoreT * 7.0 - t * 1.1 + noise * 5.0);
                half shoreFoam = shoreT * shoreT * (0.45 + 0.35 * wave);
                shoreFoam *= smoothstep(0.3, 0.75, noise + shoreT * 0.35);
                shoreFoam = saturate(shoreFoam * 1.3);
                half crest = smoothstep(_CrestFoam * 0.75, _CrestFoam * 1.15, i.waveH + (noise - 0.5) * 0.25);
                half foam = saturate(max(shoreFoam * 0.85, crest * 0.6));
                half3 foamLit = _FoamColor.rgb * (ambient * 1.4 + mainLight.color * (ndl * 0.5 + 0.25) * shadow) + addCol * 0.5;
                col = lerp(col, foamLit, foam);

                half alpha = lerp(_ShoreAlpha, 1.0, saturate(vertical / 1.5));
                alpha = saturate(max(alpha, foam));

                col = MixFog(col, i.fogFactor);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
