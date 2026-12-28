// The room of the NPC viewer: a picture times the colours of the corners, seen from both sides, and drawn as it is given.
Shader "Hidden/Overdue/Viewer Room"
{
    Properties
    {
        [NoScaleOffset] _Picture ("Picture", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Picture);
            SAMPLER(sampler_Picture);

            struct Corner
            {
                float3 place : POSITION;
                float2 onPicture : TEXCOORD0;
                float3 color : COLOR;
            };

            struct Seen
            {
                float4 position : SV_POSITION;
                float2 onPicture : TEXCOORD0;
                float3 color : TEXCOORD1;
            };

            Seen Vertex(Corner corner)
            {
                Seen seen;
                seen.position = TransformObjectToHClip(corner.place);
                seen.onPicture = corner.onPicture;
                seen.color = corner.color;
                return seen;
            }

            float4 Fragment(Seen seen) : SV_Target
            {
                return float4(SAMPLE_TEXTURE2D(_Picture, sampler_Picture, seen.onPicture).rgb * seen.color, 1);
            }
            ENDHLSL
        }
    }
}
