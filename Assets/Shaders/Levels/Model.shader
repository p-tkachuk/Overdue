// A pass of a surface of a person or a thing: its picture, times its light, and with the fog. Without a picture it is
// the light alone.
//
// The mesh has only what never changes. Where the places of a model are now, how it stands and how the pass is drawn
// is in buffers for all things together, which the view of the level tells all shaders. There is one vertex program for
// all passes, so that they come to the same depth to the last bit.
Shader "Overdue/Levels/Model"
{
    Properties
    {
        [NoScaleOffset] _Picture ("Picture", 2D) = "white" {}

        // How the picture lies on the surface, by the number of the contract's Layout.
        _Layout ("Layout", Float) = 0

        // 1 for a picture that is repeated by itself and must not be here.
        _StopsAtRim ("Stops at its rim", Float) = 0

        // Pixels are drawn whose alpha is no less than the first and less than the second.
        _LeastAlpha ("Least alpha", Float) = -1
        _AlphaEnd ("End of the alpha", Float) = 2

        // 1 for what has lines one pixel wide among its triangles, see Corner.
        _HasLines ("Has lines", Float) = 0

        [HideInInspector] _Shown ("Share of its own colour", Float) = 1
        [HideInInspector] _Kept ("Share of what was there", Float) = 0
        [HideInInspector] _DepthTest ("Depth test", Float) = 4
        [HideInInspector] _WritesDepth ("Whether it writes depth", Float) = 1
        [HideInInspector] _LeftOut ("Side that is left out", Float) = 2
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull [_LeftOut]
            ZWrite [_WritesDepth]
            ZTest [_DepthTest]
            Blend [_Shown] [_Kept]

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma target 4.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Fog.hlsl"

            // The layouts that mirror; the first one, 0, takes what the corners say.
            #define BALL 1
            #define HALF_AHEAD 2
            #define HALF_BEHIND 3

            // A disc with half of what is around is 7 / 8 as wide as its picture.
            #define HALF_SPREAD (16.0 / 7.0)

            // How far a half reaches into the other.
            #define BEYOND_HALF 0.05

            // Keeps from dividing by nothing.
            #define TINY 1e-6

            TEXTURE2D(_Picture);
            SAMPLER(sampler_Picture);

            CBUFFER_START(UnityPerMaterial)
                float4 _Picture_TexelSize;
                float _Layout;
                float _StopsAtRim;
                float _LeastAlpha;
                float _AlphaEnd;
                float _HasLines;
                float _Shown;
                float _Kept;
                float _DepthTest;
                float _WritesDepth;
                float _LeftOut;
            CBUFFER_END

            // As StandingNumbers has it.
            struct Standing
            {
                // Where a unit along each axis of the model goes, and where its middle is.
                float3 alongX;
                float3 alongY;
                float3 alongZ;
                float3 move;

                // The axes of the model in the map's space, 1 long.
                float3 turnedX;
                float3 turnedY;
                float3 turnedZ;

                // Where its places and normals begin.
                int places;
                int normals;
            };

            // As DrawingNumbers has it.
            struct Drawing
            {
                float3 tint;
                float alpha;
                float2 drift;
                int standing;

                // Where the light of its places begins; below 0 for white.
                int light;
            };

            // The places and normals of all models as they are now, in their own space, and the light on them.
            StructuredBuffer<float3> _OverdueVectors;
            StructuredBuffer<Standing> _OverdueStandings;
            StructuredBuffer<Drawing> _OverdueDrawings;

            struct Corner
            {
                // In place of the light where the alpha is 1.
                float4 color : COLOR;

                // On the picture, and the alpha. A line has two triangles and no picture. Its corners have here by how
                // much the number of the place of its other end is higher, and -1 or 1 for the side of it that they are
                // on. With _HasLines all other corners have 0 for the side.
                float3 onPictureAndAlpha : TEXCOORD0;
                uint place : TEXCOORD1;
            };

            struct Seen
            {
                float4 position : SV_POSITION;
                float2 onPicture : TEXCOORD0;
                float3 light : TEXCOORD1;
                float2 alphaAndAhead : TEXCOORD2;

                // A triangle is left out when all of its corners are below 0.
                float inHalf : SV_CullDistance0;
            };

            // Where a corner lies on a picture that the surface mirrors, and how far within its half.
            float3 Mirror(float3 inLevel, float3 normal)
            {
                // In the map's space, where Y and Z have changed places.
                float3 back = reflect(normalize(inLevel - GetCameraPositionWS()).xzy, normal);
                if (_Layout == BALL)
                {
                    float3 seen = TransformWorldToViewDir(back.xzy);
                    float spread = 2 * length(seen + float3(0, 0, 1));
                    return float3(0.5 + float2(seen.x, -seen.y) / max(spread, TINY), 1);
                }

                float side = _Layout == HALF_AHEAD ? 1 : -1;
                float apart = max(HALF_SPREAD * (1 + side * back.x), TINY);
                return float3(0.5 + float2(side * back.y, -back.z) / apart, side * back.x + BEYOND_HALF);
            }

            float3 InLevel(Standing standing, uint number)
            {
                float3 place = _OverdueVectors[standing.places + number];
                return standing.move
                    + standing.alongX * place.x + standing.alongY * place.y + standing.alongZ * place.z;
            }

            // How far ahead of the eye a place in the level is.
            float AheadOf(float3 inLevel)
            {
                return -TransformWorldToView(inLevel).z;
            }

            // The end of a line, or where the line comes into the view when that end is behind the eye.
            float3 EndInView(float3 end, float3 other)
            {
                float nearest = _ProjectionParams.y;
                float ahead = AheadOf(end);
                float otherAhead = AheadOf(other);
                return ahead < nearest && otherAhead > nearest
                    ? lerp(end, other, (nearest - ahead) / (otherAhead - ahead))
                    : end;
            }

            // Half a pixel to a side of a line, which is up or down for one that lies more than it stands. So it is one
            // pixel in each column of the picture, or in each row. The pixels are those of the finished picture.
            // The depth stays that of the line: a face hides its own rim in part, and is meant to.
            float2 BesideLine(float4 end, float4 other, float side)
            {
                float2 way = (other.xy / other.w - end.xy / end.w) * _ScreenParams.xy;
                float2 aside = abs(way.y) > abs(way.x) ? float2(1, 0) : float2(0, 1);

                // The picture is 2 wide and high here.
                return aside * side / _ScreenParams.xy * end.w;
            }

            Seen Vertex(Corner corner)
            {
                Seen seen;
                Drawing drawing = _OverdueDrawings[unity_RendererUserValue];
                Standing standing = _OverdueStandings[drawing.standing];
                float3 inLevel = InLevel(standing, corner.place);
                float side = _HasLines > 0 ? corner.onPictureAndAlpha.y : 0;
                float3 otherEnd = inLevel;
                if (side != 0)
                {
                    float3 end = inLevel;
                    otherEnd = InLevel(standing, corner.place + (int)corner.onPictureAndAlpha.x);
                    inLevel = EndInView(end, otherEnd);
                    otherEnd = EndInView(otherEnd, end);
                }

                float3 onPictureAndHalf = float3(corner.onPictureAndAlpha.xy, 1);
                if (_Layout != 0)
                {
                    float3 normal = _OverdueVectors[standing.normals + corner.place];
                    normal = standing.turnedX * normal.x + standing.turnedY * normal.y + standing.turnedZ * normal.z;
                    onPictureAndHalf = Mirror(inLevel, normal / max(length(normal), TINY));
                }

                float3 light = 1;
                if (corner.color.a > 0)
                {
                    light = corner.color.rgb;
                }
                else if (drawing.light >= 0)
                {
                    light = _OverdueVectors[drawing.light + corner.place];
                }

                // What has no alpha is not there at all: all its corners are in one point.
                seen.position = drawing.alpha > 0 ? TransformWorldToHClip(inLevel) : 0;
                if (side != 0 && seen.position.w > 0)
                {
                    seen.position.xy += BesideLine(seen.position, TransformWorldToHClip(otherEnd), side);
                }

                seen.onPicture = onPictureAndHalf.xy + drawing.drift;
                seen.inHalf = onPictureAndHalf.z;
                seen.light = light * drawing.tint;
                seen.alphaAndAhead = float2(corner.onPictureAndAlpha.z * drawing.alpha, AheadOf(inLevel));
                return seen;
            }

            float4 Fragment(Seen seen) : SV_Target
            {
                float2 onPicture = seen.onPicture;
                if (_StopsAtRim > 0)
                {
                    float2 rim = _Picture_TexelSize.xy / 2;
                    onPicture = clamp(onPicture, rim, 1 - rim);
                }

                float4 picture = SAMPLE_TEXTURE2D(_Picture, sampler_Picture, onPicture);
                float alpha = picture.a * seen.alphaAndAhead.x;
                if (alpha < _LeastAlpha || alpha >= _AlphaEnd)
                {
                    discard;
                }

                return float4(WithFog(saturate(picture.rgb * seen.light), seen.alphaAndAhead.y), alpha);
            }
            ENDHLSL
        }
    }
}
