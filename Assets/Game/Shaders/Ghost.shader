// Fener Bekçileri - Hayalet: saydam fresnel parıltısı, titreme, hafif dalgalanma. _BaseColor MaterialPropertyBlock ile değişebilir.
Shader "Fener/Ghost"
{
    Properties
    {
        [HDR] _BaseColor("Ghost Color", Color) = (0.55, 0.9, 1.0, 1)
        [HDR] _RimColor("Rim Color", Color) = (0.8, 1.0, 1.0, 1)
        _Alpha("Body Alpha", Range(0,1)) = 0.22
        _RimPower("Rim Power", Float) = 2.5
        _RimIntensity("Rim Intensity", Float) = 1.6
        _Flicker("Flicker Amount", Range(0,1)) = 0.25
        _WobbleAmount("Wobble Amount", Float) = 0.03
        _WobbleSpeed("Wobble Speed", Float) = 3
        _VertexColorMix("Vertex Color Mix", Range(0,1)) = 0.35
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }

        Pass
        {
            Name "DepthPrepass"
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZWrite On
            ColorMask 0
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fragDepth
            #pragma multi_compile_instancing
            #define GHOST_DEPTH_ONLY 1
            #include "GhostCore.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "Ghost"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "GhostCore.hlsl"
            ENDHLSL
        }
    }
    FallBack Off
}
