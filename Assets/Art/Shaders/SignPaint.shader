// [M2 UI] Tabela boyası: TextMesh yazı atlası (alfa) → krem tabelaya elle sürülmüş koyu boya. URP aydınlatması (ay ışığı, fener,
// el feneri) + gölge + sis alır; gece kendiliğinden parlamaz. Hafif fırça/aşınma deseni alfayı kırar (boya tahtaya tam oturmamış).
Shader "Fener/SignPaint"
{
    Properties
    {
        _MainTex("Font Texture", 2D) = "white" {}
        [MainColor] _Color("Paint", Color) = (0.11, 0.08, 0.06, 1)
        _Wear("Wear", Range(0, 1)) = 0.3
        _Ambient("Extra Ambient", Range(0, 1)) = 0.12
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                half _Wear;
                half _Ambient;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3  normalWS   : TEXCOORD2;
                half4  color      : TEXCOORD3;
                half   fogFactor  : TEXCOORD4;
            };

            Varyings vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = i.uv;
                o.normalWS = TransformObjectToWorldNormal(float3(0, 0, -1)); // TextMesh -Z'ye bakar
                o.color = i.color;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            half4 frag(Varyings i, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC) : SV_Target
            {
                half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a;
                // fırça izi / aşınma: dünya konumuna bağlı (metin değişse de desen yerinde kalır)
                float2 p = i.positionWS.xy * 140.0 + i.positionWS.zz * 91.0;
                half grain = Hash(floor(p)) * 0.6 + Hash(floor(p * 0.37 + 17.0)) * 0.4;
                a *= lerp(1.0, saturate(0.5 + grain), _Wear);
                a = saturate(a * 1.25);
                clip(a - 0.02);

                half3 n = normalize(i.normalWS) * IS_FRONT_VFACE(facing, 1.0, -1.0);
                InputData d = (InputData)0;
                d.positionWS = i.positionWS;
                d.positionCS = i.positionCS;
                d.normalWS = n;
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d.fogCoord = i.fogFactor;
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d.bakedGI = SampleSH(n) + _Ambient.xxx * 0.25;
                d.shadowMask = half4(1, 1, 1, 1);

                SurfaceData s = (SurfaceData)0;
                s.albedo = _Color.rgb * i.color.rgb;
                s.alpha = a * _Color.a * i.color.a;
                s.smoothness = 0.08;
                s.occlusion = 1;
                s.normalTS = half3(0, 0, 1);

                half4 c = UniversalFragmentPBR(d, s);
                c.rgb = MixFog(c.rgb, i.fogFactor);
                c.a = s.alpha;
                return c;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
