// A side of the sky: its picture as it is. It hides what was drawn before and is farther away, and nothing that comes
// later.
Shader "Overdue/Levels/Sky"
{
    Properties
    {
        [NoScaleOffset] _Picture ("Picture", 2D) = "black" {}
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Picture);
            SAMPLER(sampler_Picture);

            CBUFFER_START(UnityPerMaterial)
                float4 _Picture_TexelSize;
            CBUFFER_END

            struct Corner
            {
                float3 place : POSITION;
                float2 onPicture : TEXCOORD0;
            };

            struct Seen
            {
                float4 position : SV_POSITION;
                float2 onPicture : TEXCOORD0;
            };

            Seen Vertex(Corner corner)
            {
                Seen seen;
                seen.position = TransformObjectToHClip(corner.place);
                seen.onPicture = corner.onPicture;
                return seen;
            }

            float4 Fragment(Seen seen) : SV_Target
            {
                return float4(SAMPLE_TEXTURE2D(_Picture, sampler_Picture, seen.onPicture).rgb, 1);
            }
            ENDHLSL
        }
    }
}
