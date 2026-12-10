// Fener Bekçileri - Basit saydam cam: renk tonu, fresnel yansıma, ay ve ek ışıklardan parıltı, opsiyonel emisyon (mercek).
Shader "Fener/Glass"
{
    Properties
    {
        _BaseColor("Tint", Color) = (0.75, 0.88, 0.95, 0.18)
        [HDR] _ReflectColor("Reflection Color", Color) = (0.35, 0.45, 0.7, 1)
        [HDR] _EmissionColor("Emission", Color) = (0, 0, 0, 0)
        _FresnelPower("Fresnel Power", Float) = 3
        _SpecPower("Spec Power", Float) = 90
        _SpecIntensity("Spec Intensity", Float) = 2
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Glass"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "FenerNoise.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ReflectColor;
                half4 _EmissionColor;
                half _FresnelPower;
                half _SpecPower;
                half _SpecIntensity;
                half _Cull;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; half4 color : TEXCOORD2; half fog : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 frag(Varyings i, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 n = normalize(i.normalWS) * IS_FRONT_VFACE(facing, 1.0, -1.0);
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half fres = pow(1.0 - saturate(dot(n, v)), _FresnelPower);
                Light ml = GetMainLight();
                half3 h = normalize(ml.direction + v);
                half spec = pow(saturate(dot(n, h)), _SpecPower) * _SpecIntensity;
                half3 col = _BaseColor.rgb * FenerSrgbToLinear(i.color.rgb) * (SampleSH(n) + ml.color * 0.3) + ml.color * spec + _ReflectColor.rgb * fres;
                half a = saturate(_BaseColor.a + fres * 0.6 + spec);
            #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint cnt = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(cnt)
                    Light l = GetAdditionalLight(lightIndex, i.positionWS);
                    half3 h2 = normalize(l.direction + v);
                    half s2 = pow(saturate(dot(n, h2)), _SpecPower * 0.5) * _SpecIntensity;
                    col += l.color * l.distanceAttenuation * (s2 + 0.05);
                    a = saturate(a + s2 * l.distanceAttenuation * 0.2);
                LIGHT_LOOP_END
            #endif
                col += _EmissionColor.rgb;
                a = saturate(a + dot(_EmissionColor.rgb, 0.1));
                col = MixFog(col, i.fog);
                return half4(col, a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
