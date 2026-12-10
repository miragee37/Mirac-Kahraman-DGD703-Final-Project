// Fener Bekçileri - Basit parçacık shader'ı: doku x vertex rengi x _BaseColor, seçilebilir karışım (additive/alpha),
// yumuşak parçacık (sahne derinliği), sis. Duman, serpinti, yağmur, kıvılcım, ateş böceği malzemeleri bunu kullanır.
Shader "Fener/Particle"
{
    Properties
    {
        _MainTex("Texture", 2D) = "white" {}
        [HDR] _BaseColor("Color", Color) = (1,1,1,1)
        _SoftDistance("Soft Particle Distance", Float) = 0.5
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend("Src Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend("Dst Blend", Float) = 10
        _FogToBlack("Fog Toward Black (additive)", Range(0,1)) = 0
        _NoFog("Ignore Fog (M1 horizon lights)", Range(0,1)) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" "PreviewType"="Plane" }

        Pass
        {
            Name "Particle"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _BaseColor;
                float _SoftDistance;
                half _SrcBlend;
                half _DstBlend;
                half _FogToBlack;
                half _NoFog;
            CBUFFER_END
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                half fogFactor : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.screenPos = ComputeScreenPos(o.positionCS);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half4 c = tex * i.color * _BaseColor;
                float2 suv = i.screenPos.xy / i.screenPos.w;
                float sceneEye = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                half soft = saturate((sceneEye - i.screenPos.w) / max(0.01, _SoftDistance));
                c.a *= soft;
                half3 fogged = MixFog(c.rgb, i.fogFactor);
                half3 toBlack = MixFogColor(c.rgb, half3(0,0,0), i.fogFactor);
                c.rgb = lerp(lerp(fogged, toBlack, _FogToBlack), c.rgb, _NoFog);
                return c;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
