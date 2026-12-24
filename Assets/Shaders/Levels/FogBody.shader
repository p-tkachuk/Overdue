// A body that is fog: adds its colour, as strongly as each corner says, and hides nothing.
Shader "Overdue/Levels/FogBody"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 1, 1, 1)

        // What is taken from the strength of every corner now.
        _Weakening ("Weakening", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend One One

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Fog.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Weakening;
            CBUFFER_END

            struct Corner
            {
                float3 place : POSITION;
                float strength : TEXCOORD0;
            };

            struct Seen
            {
                float4 position : SV_POSITION;
                float2 strengthAndAhead : TEXCOORD0;
            };

            Seen Vertex(Corner corner)
            {
                Seen seen;
                float3 inLevel = TransformObjectToWorld(corner.place);
                seen.position = TransformWorldToHClip(inLevel);
                seen.strengthAndAhead = float2(
                    max(corner.strength - _Weakening, 0), -TransformWorldToView(inLevel).z);
                return seen;
            }

            float4 Fragment(Seen seen) : SV_Target
            {
                return float4(WithFog(_Color.rgb, seen.strengthAndAhead.y) * seen.strengthAndAhead.x, 0);
            }
            ENDHLSL
        }
    }
}
