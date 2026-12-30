// Pieces of pictures, or of colours alone, over the picture of the level.
Shader "Overdue/Interface/Cutout"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // The two triangles of a piece, by the numbers of its corners.
            #define CORNERS_DRAWN 6
            static const uint CORNERS[CORNERS_DRAWN] = { 0, 1, 2, 0, 2, 3 };

            // The size of the game's screen.
            #define SCREEN float2(640, 480)

            // In pixels of the window: so little that nobody sees it, and more than the graphics card is off. All lies
            // so much further to the left and up. Where a border goes right through the middle of a pixel of the
            // window, that pixel then belongs to what lies to the right of it or below, whichever way up it is drawn.
            #define ASIDE (1.0 / 256)

            // As PictureEdges.cs has them.
            #define SMOOTH 1
            #define FINE 2
            #define MEAN 3

            // Within how much of a pixel of the window one square goes over into the next: less than ASIDE.
            #define SHARP (1.0 / 1024)

            // Keeps from dividing by nothing where a part has no size.
            #define LEAST_REACH 1e-6

            // Of so many pixels of the picture the mean is taken at most, in each direction.
            #define MOST_IN_MEAN 8

            // As WindowSides in Cutout.cs has them.
            #define TO_RIGHT 1
            #define TO_ALL 2

            // As Piece.cs has them.
            struct Corner
            {
                float2 place;
                float4 color;
            };

            struct Piece
            {
                Corner corners[4];
                float2 partFrom;
                float2 partTo;
                float isFree;
                float sides;
            };

            StructuredBuffer<Piece> _Pieces;
            Texture2D<float4> _Picture;
            int _First;
            int _Edges;

            // The size of the window in pixels, and 1 where its upper rim is that of the clip space, else -1.
            float3 _Window;

            // The pixels of the window to the left of the game's screen and above it, its scale, and the pixels to the
            // right of it.
            float4 _Screen;

            // Whether pieces go to their sides of the window; 0 when all stay on the game's screen.
            int _GoesToSides;

            struct Seen
            {
                float4 place : SV_POSITION;
                float4 color : COLOR;

                // In the pixels of the picture, as the next one, which has the first and the last ones of the part.
                float2 inPicture : TEXCOORD0;
                nointerpolation float4 part : TEXCOORD1;

                // Less than 0 beyond a side of the game's screen, or of where that would be.
                float4 inside : SV_ClipDistance;
            };

            // Of one with less than a pixel that pixel.
            float4 PixelsOf(Piece piece)
            {
                float2 size;
                _Picture.GetDimensions(size.x, size.y);
                float2 first = clamp(floor(min(piece.partFrom, piece.partTo)), 0, size - 1);
                float2 last = clamp(ceil(max(piece.partFrom, piece.partTo)) - 1, first, size - 1);
                return float4(first, last);
            }

            // Where a place of a piece is in the window, in pixels from its upper left corner.
            float2 InWindow(Piece piece, float2 place)
            {
                int sides = _GoesToSides ? (int)piece.sides : 0;
                if (sides == TO_ALL)
                {
                    return place / SCREEN * _Window.xy;
                }

                float2 onScreen = _Screen.xy + place * _Screen.z;
                return sides == TO_RIGHT ? onScreen + float2(_Screen.w, 0) : onScreen;
            }

            Seen Vertex(uint number : SV_VertexID)
            {
                Piece piece = _Pieces[_First + number / CORNERS_DRAWN];
                uint index = CORNERS[number % CORNERS_DRAWN];
                Corner corner = piece.corners[index];
                float2 inWindow = (InWindow(piece, corner.place) - ASIDE) / _Window.xy;

                Seen seen;
                seen.place = float4(inWindow.x * 2 - 1, (1 - inWindow.y * 2) * _Window.z, 0.5, 1);
                seen.color = saturate(corner.color);
                seen.inPicture.x = index == 0 || index == 3 ? piece.partFrom.x : piece.partTo.x;
                seen.inPicture.y = index < 2 ? piece.partFrom.y : piece.partTo.y;
                seen.part = PixelsOf(piece);
                seen.inside = piece.isFree > 0 ? 1 : float4(corner.place, SCREEN - corner.place);
                return seen;
            }

            // The mean of what lies under a pixel of the window, or of as much as one pixel of the picture if that is more.
            // What is not seen has no part in the colour.
            float4 MeanOf(Seen seen)
            {
                float2 size = clamp(fwidth(seen.inPicture), 1, MOST_IN_MEAN);
                float2 from = seen.inPicture - size / 2;
                float2 to = from + size;
                float4 sum = 0;
                for (float y = floor(from.y); y < to.y; y++)
                {
                    for (float x = floor(from.x); x < to.x; x++)
                    {
                        float2 at = float2(x, y);
                        float2 under = min(at + 1, to) - max(at, from);
                        float4 color = _Picture.Load(int3(clamp(at, seen.part.xy, seen.part.zw), 0));
                        sum += float4(color.rgb * color.a, color.a) * (under.x * under.y);
                    }
                }

                return float4(sum.rgb / max(sum.a, LEAST_REACH), sum.a / (size.x * size.y));
            }

            float4 Fragment(Seen seen) : SV_Target
            {
                if (_Edges == MEAN)
                {
                    return MeanOf(seen) * seen.color;
                }

                // How wide the band is, in pixels of the picture, in which one of them goes over into the next.
                float2 reach = 1;
                if (_Edges != SMOOTH)
                {
                    reach = fwidth(seen.inPicture) * (_Edges == FINE ? 1 : SHARP);
                }

                // The pixels on both sides of the nearest border, and how much there is of the second.
                float2 border = floor(seen.inPicture + 0.5);
                float2 share = saturate((seen.inPicture - border) / max(reach, LEAST_REACH) + 0.5);
                int2 before = int2(clamp(border - 1, seen.part.xy, seen.part.zw));
                int2 after = int2(clamp(border, seen.part.xy, seen.part.zw));
                float4 upper = lerp(
                    _Picture.Load(int3(before, 0)), _Picture.Load(int3(after.x, before.y, 0)), share.x);
                float4 lower = lerp(
                    _Picture.Load(int3(before.x, after.y, 0)), _Picture.Load(int3(after, 0)), share.x);
                return lerp(upper, lower, share.y) * seen.color;
            }
            ENDHLSL
        }
    }
}
