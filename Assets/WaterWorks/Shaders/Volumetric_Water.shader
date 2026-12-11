Shader "GapperGames/Volumetric_Water"
{
    Properties
    {
        [HDR] Albedo("Albedo", Color) = (0.1, 0.4, 0.6, 1)
        [HDR] DeepColor("Deep Color", Color) = (0.02, 0.1, 0.25, 1)
        depthFalloff("Depth Falloff", Range(0.01, 1)) = 0.12
        density("Density", Range(0, 1)) = 0.5
        waveHeight("Wave Height", Range(0, 2)) = 0.3
        waveScale("Wave Scale", Range(0.05, 3)) = 0.5
        waveSpeed("Wave Speed", Range(0, 5)) = 0.8
        pos("Position", Vector) = (0, 0, 0, 0)
        bounds("Bounds", Vector) = (5, 5, 5, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Water Volume"
            ZTest Always
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            struct SurfaceDescriptionInputs
            {
                float4 ScreenPosition;
            };
            struct SurfaceDescription
            {
                float3 BaseColor;
            };

            #include "Water_Volume.hlsl"

            float4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                SurfaceDescriptionInputs IN;
                IN.ScreenPosition = float4(input.texcoord, 0, 1);
                SurfaceDescription surface = SurfaceDescriptionFunction(IN);
                return float4(surface.BaseColor, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}