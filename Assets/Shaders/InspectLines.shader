// Wire edges of the inspection drawing, as wide in pixels near and far: each edge is a strip of two triangles
// that the vertex shader turns to face the screen. A dark rim goes along both sides of the coloured middle, so
// that a line can be made out over bright surfaces as well as dark ones. The material chooses the depth test:
// Always shows the lines through walls. The colours are drawn as they are given. No fog.
// Each corner of a strip holds its own end of the edge, the other end, and which side it is on
// (InspectionMeshes.cs).
Shader "Hidden/Overdue/Inspect Lines"
{
    Properties
    {
        _Color ("Colour", Vector) = (1, 1, 1, 1)
        _HaloColor ("Colour of the rim", Vector) = (0, 0, 0, 0.75)
        _CorePixels ("Width of the middle, in pixels of a picture 1080 high", Float) = 2
        _HaloPixels ("Width of the rim on each side", Float) = 1
        _Pull ("How much nearer it counts for the depth test, as a part of its distance", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 8
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+150" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "InspectLines"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest [_ZTest]
            Cull Off
            // The picture's alpha stays as it was.
            Blend SrcAlpha OneMinusSrcAlpha, Zero One

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _HaloColor;
                float _CorePixels;
                float _HaloPixels;
                float _Pull;
            CBUFFER_END

            struct Attributes
            {
                float3 position : POSITION;
                float3 otherEnd : TEXCOORD0;
                // X is the side to move to, as seen from this end; Y is the same side as seen from the first end.
                float2 side : TEXCOORD1;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                // The distance from the middle in pixels, times w, and w.
                float2 across : TEXCOORD0;
            };

            float PixelScale()
            {
                return max(1.0, _ScreenParams.y / 1080.0);
            }

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 own = TransformWorldToView(TransformObjectToWorld(input.position));
                float3 other = TransformWorldToView(TransformObjectToWorld(input.otherEnd));
                // View space looks along -Z. A line is cut off just beyond the near plane, because a point behind
                // the eye does not project.
                float limit = -_ProjectionParams.y * 1.02;
                if (own.z > limit && other.z > limit)
                {
                    // Wholly behind: all four corners go to one point outside the picture.
                    output.position = float4(2.0, 2.0, 2.0, 1.0);
                    output.across = float2(0.0, 1.0);
                    return output;
                }

                // At most one of the two is behind the limit here.
                if (own.z > limit)
                    own = lerp(own, other, (own.z - limit) / (own.z - other.z));
                else if (other.z > limit)
                    other = lerp(other, own, (other.z - limit) / (other.z - own.z));

                // Towards the eye, which stays at the same place on the screen. It keeps lines that lie on a wall
                // or a floor from flickering in and out of it.
                own *= 1.0 - _Pull;
                other *= 1.0 - _Pull;
                float4 position = TransformWViewToHClip(own);
                float4 otherPosition = TransformWViewToHClip(other);

                // From this end to the other, in pixels.
                float2 along = (otherPosition.xy / otherPosition.w - position.xy / position.w)
                    * (0.5 * _ScreenParams.xy);
                float alongLength = length(along);
                along = alongLength > 0.001 ? along / alongLength : float2(1.0, 0.0);
                float2 sideways = float2(-along.y, along.x);
                float halfWidth = (0.5 * _CorePixels + _HaloPixels) * PixelScale();
                // Past the end by half the middle's width, so that the edges of a box meet at its corners.
                float2 pixels = sideways * (input.side.x * halfWidth)
                    - along * (0.5 * _CorePixels * PixelScale());
                position.xy += pixels * (2.0 / _ScreenParams.xy) * position.w;
                output.position = position;
                // To run evenly across the screen rather than the surface: multiplied by w here, divided out
                // below.
                output.across = float2(input.side.y * halfWidth * position.w, position.w);
                return output;
            }

            float4 Fragment(Varyings input) : SV_Target
            {
                float fromMiddle = abs(input.across.x / input.across.y);
                return fromMiddle <= 0.5 * _CorePixels * PixelScale() ? _Color : _HaloColor;
            }
            ENDHLSL
        }
    }
}
