// One colour, blended by its alpha and with the fog of the level: what the tests put into it for another part.
Shader "Hidden/Overdue/Tests/Plain"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/Shaders/Levels/Fog.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
            CBUFFER_END

            struct Seen
            {
                float4 position : SV_POSITION;
                float ahead : TEXCOORD0;
            };

            Seen Vertex(float3 position : POSITION)
            {
                Seen seen;
                float3 place = TransformObjectToWorld(position);
                seen.position = TransformWorldToHClip(place);
                seen.ahead = -TransformWorldToView(place).z;
                return seen;
            }

            float4 Fragment(Seen seen) : SV_Target { return float4(WithFog(_Color.rgb, seen.ahead), _Color.a); }
            ENDHLSL
        }
    }
}
