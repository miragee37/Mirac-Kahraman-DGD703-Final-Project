// Fener Bekçileri - Sis Hortlağı: koyu, yarı saydam (dither ile), alt etekte gürültülü çözülme, camgöbeği kenar parıltısı.
// _Dissolve (0..1) belirme/kaybolma, _Frozen (0..1) ışıkta donma titremesi. MaterialPropertyBlock ile ayarlanabilir.
Shader "Fener/Wraith"
{
    Properties
    {
        _BaseColor("Body Color", Color) = (0.05, 0.06, 0.10, 1)
        _Alpha("Opacity", Range(0,1)) = 0.82
        [HDR] _RimColor("Rim Color", Color) = (0.25, 0.85, 1.0, 1)
        _RimPower("Rim Power", Float) = 3
        _HemStart("Hem Fade Start (object Y)", Float) = 0.9
        _HemEnd("Hem Fade End (object Y)", Float) = 0.0
        _Dissolve("Dissolve", Range(0,1)) = 0
        [HDR] _EdgeColor("Dissolve Edge Color", Color) = (0.3, 1.2, 1.6, 1)
        _NoiseScale("Noise Scale", Float) = 3.5
        _Flutter("Hem Flutter", Float) = 0.08
        _Frozen("Frozen (lit)", Range(0,1)) = 0
    }

    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "FenerNoise.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half _Alpha;
            half4 _RimColor;
            half _RimPower;
            float _HemStart;
            float _HemEnd;
            half _Dissolve;
            half4 _EdgeColor;
            float _NoiseScale;
            float _Flutter;
            half _Frozen;
        CBUFFER_END

        float3 WraithDeform(float3 p, float3 n)
        {
            float t = _Time.y;
            float hemW = saturate((_HemStart - p.y) / max(0.001, _HemStart - _HemEnd));
            float flutter = (sin(t * 3.1 + p.x * 7.0 + p.z * 5.0) + sin(t * 4.7 + p.y * 9.0) * 0.5) * _Flutter * hemW * (1.0 - _Frozen);
            p.xz += normalize(p.xz + 0.0001) * flutter;
            // donmuşken hızlı titreme
            p.x += sin(t * 60.0 + p.y * 20.0) * 0.012 * _Frozen;
            return p;
        }

        // 0..1 alfa (dither ile kırpılır) ve çözülme kenarı
        float WraithAlpha(float3 posOS, float3 posWS, out float edge)
        {
            float n = FenerFbm3(posWS * _NoiseScale + float3(0, _Time.y * 0.6, 0));
            float hem = saturate((posOS.y - _HemEnd) / max(0.001, _HemStart - _HemEnd));
            float hemA = saturate(hem * 1.4 - (1.0 - n) * 0.6);
            float dissolveT = n - _Dissolve * 1.05;
            edge = saturate(1.0 - abs(dissolveT) * 12.0) * step(0.001, _Dissolve);
            float a = _Alpha * hemA * step(0.0, dissolveT);
            return a;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half4 color : TEXCOORD3;
                half fogFactor : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                float3 p = WraithDeform(v.positionOS.xyz, v.normalOS);
                o.positionOS = v.positionOS.xyz;
                o.positionWS = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float edge;
                float a = WraithAlpha(i.positionOS, i.positionWS, edge);
                clip(a - FenerBayer4(i.positionCS.xy) - 0.001);

                float3 n = normalize(i.normalWS);
                float3 vdir = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half rim = pow(1.0 - saturate(dot(n, vdir)), _RimPower);
                Light ml = GetMainLight();
                half ndl = saturate(dot(n, ml.direction)) * 0.5 + 0.5;
                half3 vcol = FenerSrgbToLinear(i.color.rgb);
                half3 col = _BaseColor.rgb * vcol * (SampleSH(n) * 0.8 + ml.color * ndl * 0.25);
                half rimBoost = 1.0 + _Frozen * 2.5;
                col += _RimColor.rgb * rim * rimBoost;
                col += _EdgeColor.rgb * edge;
                col = MixFog(col, i.fogFactor);
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ColorMask 0
            Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vertS
            #pragma fragment fragS
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionOS : TEXCOORD0; float3 positionWS : TEXCOORD1; };
            Varyings vertS(Attributes v)
            {
                Varyings o;
                float3 p = WraithDeform(v.positionOS.xyz, v.normalOS);
                float3 posWS = TransformObjectToWorld(p);
                float3 nWS = TransformObjectToWorldNormal(v.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 ld = normalize(_LightPosition - posWS);
            #else
                float3 ld = _LightDirection;
            #endif
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(posWS, nWS, ld)));
                o.positionOS = v.positionOS.xyz;
                o.positionWS = posWS;
                return o;
            }
            half4 fragS(Varyings i) : SV_Target
            {
                float edge;
                float a = WraithAlpha(i.positionOS, i.positionWS, edge);
                clip(a * 0.7 - FenerBayer4(i.positionCS.xy) - 0.001);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vertD
            #pragma fragment fragD
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionOS : TEXCOORD0; float3 positionWS : TEXCOORD1; };
            Varyings vertD(Attributes v)
            {
                Varyings o;
                float3 p = WraithDeform(v.positionOS.xyz, v.normalOS);
                o.positionWS = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.positionOS = v.positionOS.xyz;
                return o;
            }
            half fragD(Varyings i) : SV_Target
            {
                float edge;
                float a = WraithAlpha(i.positionOS, i.positionWS, edge);
                clip(a - FenerBayer4(i.positionCS.xy) - 0.001);
                return i.positionCS.z;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
