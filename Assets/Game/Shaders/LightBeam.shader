// Fener Bekçileri - Hacimsel görünen ışık hüzmesi: additive, yumuşak kenarlı koni, mesafe sönümü, toz gürültüsü,
// sahne derinliğiyle yumuşak kesişim ve kameraya yakın sönüm. Koni mesh'inde UV.y = 0 (kaynak) .. 1 (uç).
Shader "Fener/LightBeam"
{
    Properties
    {
        [HDR] _Color("Beam Color", Color) = (1.0, 0.85, 0.55, 1)
        _Intensity("Intensity", Float) = 1
        _EdgePower("Edge Softness Power", Float) = 2.2
        _LengthFade("Length Fade Power", Float) = 1.6
        _StartFade("Start Fade", Range(0,0.5)) = 0.03
        _DustStrength("Dust Strength", Range(0,1)) = 0.45
        _DustScale("Dust Scale", Float) = 0.35
        _DustSpeed("Dust Speed", Float) = 0.6
        _SoftDepth("Soft Intersection (m)", Float) = 3
        _CameraFade("Camera Near Fade (m)", Float) = 4
        _NoiseTex("Noise", 2D) = "gray" {}
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }

        Pass
        {
            Name "Beam"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "FenerNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity;
                half _EdgePower;
                half _LengthFade;
                half _StartFade;
                half _DustStrength;
                float _DustScale;
                float _DustSpeed;
                float _SoftDepth;
                float _CameraFade;
                float4 _NoiseTex_ST;
            CBUFFER_END
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                float4 screenPos  : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                o.screenPos = ComputeScreenPos(o.positionCS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 viewDir = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float3 n = normalize(i.normalWS);
                half facing = abs(dot(n, viewDir));
                half edge = pow(facing, _EdgePower);

                half along = saturate(i.uv.y);
                half lenFade = pow(1.0 - along, _LengthFade) * smoothstep(0.0, _StartFade + 0.0001, along);

                float t = _Time.y * _DustSpeed;
                float3 p = i.positionWS * _DustScale;
                float dust = FenerValueNoise3(p + float3(t, t * 0.3, -t * 0.6)) * 0.65
                           + FenerValueNoise3(p * 3.1 - float3(0, t * 1.4, t)) * 0.35;
                half dustMul = lerp(1.0, 0.35 + dust * 1.3, _DustStrength);

                // Sahne derinliğiyle yumuşak kesişim
                float2 suv = i.screenPos.xy / i.screenPos.w;
                float sceneEye = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float fragEye = i.screenPos.w;
                half soft = saturate((sceneEye - fragEye) / _SoftDepth);
                half camFade = saturate((fragEye - _ProjectionParams.y) / _CameraFade);

                half a = edge * lenFade * dustMul * soft * camFade * _Intensity;
                return half4(_Color.rgb * a, 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
