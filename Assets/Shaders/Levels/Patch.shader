// Patches, which are flat pieces that float in the level: each its picture, times its colour, and with the fog
// if its paint is in it.
//
// The mesh has only the numbers of its corners. Where the corners are and how they look is in one buffer for all patches
// of the frame, which the view of the level tells all shaders, and another one says which of them a renderer draws.
Shader "Overdue/Levels/Patch"
{
    Properties
    {
        [NoScaleOffset] _Picture ("Picture", 2D) = "white" {}
        [HideInInspector] _Kept ("Share of what was there", Float) = 1
        [HideInInspector] _DepthTest ("Depth test", Float) = 4
        [HideInInspector] _InFog ("Whether fog lies over it", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            ZTest [_DepthTest]
            Blend SrcAlpha [_Kept]

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma target 4.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Fog.hlsl"

            // The corners of a patch.
            #define CORNERS 4

            TEXTURE2D(_Picture);
            SAMPLER(sampler_Picture);

            CBUFFER_START(UnityPerMaterial)
                float _Kept;
                float _DepthTest;
                float _InFog;
            CBUFFER_END

            // As PatchCornerNumbers has it.
            struct PatchCorner
            {
                float3 place;
                float2 onPicture;
                float4 color;
            };

            // As PatchRunNumbers has it.
            struct PatchRun
            {
                int first;
                int count;
            };

            StructuredBuffer<PatchCorner> _OverduePatchCorners;
            StructuredBuffer<PatchRun> _OverduePatchRuns;

            struct Corner
            {
                uint number : TEXCOORD0;
            };

            struct Seen
            {
                float4 position : SV_POSITION;
                float2 onPicture : TEXCOORD0;
                float4 color : TEXCOORD1;
                float ahead : TEXCOORD2;
            };

            Seen Vertex(Corner corner)
            {
                Seen seen;
                PatchRun run = _OverduePatchRuns[unity_RendererUserValue];

                // The mesh can have room for more patches than there are. All corners of those are in one point.
                if (corner.number >= (uint)run.count * CORNERS)
                {
                    seen.position = 0;
                    seen.onPicture = 0;
                    seen.color = 0;
                    seen.ahead = 0;
                    return seen;
                }

                PatchCorner now = _OverduePatchCorners[(uint)run.first * CORNERS + corner.number];
                seen.position = TransformWorldToHClip(now.place);
                seen.onPicture = now.onPicture;
                seen.color = now.color;

                // Right at the eye there is no fog.
                seen.ahead = -TransformWorldToView(now.place).z * _InFog;
                return seen;
            }

            float4 Fragment(Seen seen) : SV_Target
            {
                float4 color = SAMPLE_TEXTURE2D(_Picture, sampler_Picture, seen.onPicture) * seen.color;
                return float4(WithFog(color.rgb, seen.ahead), color.a);
            }
            ENDHLSL
        }
    }
}
