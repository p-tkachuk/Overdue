// A face of the map: its picture, times its brightness, times its light, and with the fog.
Shader "Overdue/Levels/Surface"
{
    Properties
    {
        [NoScaleOffset] _Picture ("Picture", 2D) = "white" {}
        [NoScaleOffset] _Light ("Light of all faces", 2D) = "white" {}
        _Opacity ("Opacity", Float) = 1

        // How far the picture has moved to the right and down, in pictures.
        _Drift ("Drift", Vector) = (0, 0, 0, 0)

        // The brightness, and what a unit of a wave's height adds to it.
        _Shade ("Shade", Vector) = (1, 0, 0, 0)

        // The angles that the time adds: to the waves along X and Y, and to the ripples of the picture.
        _Phases ("Phases", Vector) = (0, 0, 0, 0)

        // How many meters a unit of a wave's height lifts the water, and how many it is lifted besides.
        _Lift ("Lift", Vector) = (0, 0, 0, 0)

        [HideInInspector] _Shown ("Share of its own colour", Float) = 1
        [HideInInspector] _Kept ("Share of what was there", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            ZTest LEqual
            Blend [_Shown] [_Kept]

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_local_vertex _ _WATER
            #pragma multi_compile_local_fragment _ _CUT_OUT _SEE_THROUGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Fog.hlsl"

            // Water: how many pixels its picture takes up, how far that ripples, and how many of them make a radian.
            #define WATER_SIZE 64.0
            #define RIPPLE 4.0
            #define PIXELS_PER_RADIAN 8.0

            // How high each of the waves goes.
            #define WAVE 4.0

            // The alpha from which on a pixel of a grate is there.
            #define LEAST_ALPHA 0.5

            TEXTURE2D(_Picture);
            SAMPLER(sampler_Picture);
            TEXTURE2D(_Light);
            SAMPLER(sampler_Light);

            CBUFFER_START(UnityPerMaterial)
                float4 _Picture_TexelSize;
                float4 _Light_TexelSize;
                float4 _Drift;
                float4 _Shade;
                float4 _Phases;
                float4 _Lift;
                float _Opacity;
                float _Shown;
                float _Kept;
            CBUFFER_END

            struct Corner
            {
                float3 place : POSITION;

                // On the picture, in pixels.
                float2 onPicture : TEXCOORD0;

                // On the light of all faces, in samples, and the middles of the outer samples of this face: the lowest
                // and the highest.
                float2 onLight : TEXCOORD1;
                float4 rim : TEXCOORD2;

                // The angles of the waves along X and Y at the time 0, and the sine that the time does not change.
                float3 wave : TEXCOORD3;
            };

            struct Seen
            {
                float4 position : SV_POSITION;

                // On the picture, in pictures.
                float2 onPicture : TEXCOORD0;
                float2 onLight : TEXCOORD1;
                nointerpolation float4 rim : TEXCOORD2;
                float2 shadeAndAhead : TEXCOORD3;
            };

            Seen Vertex(Corner corner)
            {
                Seen seen;
                float3 place = corner.place;
                float shade = _Shade.x;
            #if defined(_WATER)
                float height = WAVE * (sin(corner.wave.x + _Phases.x) + sin(corner.wave.y + _Phases.y) + corner.wave.z);
                place.y += height * _Lift.x + _Lift.y;
                shade += height * _Shade.y;
                float2 rippled = corner.onPicture
                    + RIPPLE * sin(corner.onPicture / PIXELS_PER_RADIAN + _Phases.z);
                seen.onPicture = rippled / WATER_SIZE - _Drift.xy;
            #else
                seen.onPicture = corner.onPicture * _Picture_TexelSize.xy - _Drift.xy;
            #endif
                float3 inLevel = TransformObjectToWorld(place);
                seen.position = TransformWorldToHClip(inLevel);
                seen.onLight = corner.onLight;
                seen.rim = corner.rim;
                seen.shadeAndAhead = float2(shade, -TransformWorldToView(inLevel).z);
                return seen;
            }

            float4 Fragment(Seen seen) : SV_Target
            {
                float4 picture = SAMPLE_TEXTURE2D(_Picture, sampler_Picture, seen.onPicture);
                float opacity = 1;
            #if defined(_CUT_OUT)
                clip(picture.a - LEAST_ALPHA);
            #elif defined(_SEE_THROUGH)
                opacity = saturate(picture.a * _Opacity);
                if (opacity <= 0)
                {
                    discard;
                }
            #endif
                // Within the middles of its own outer samples no light of another face is blended in.
                float2 onLight = clamp(seen.onLight, seen.rim.xy, seen.rim.zw) * _Light_TexelSize.xy;
                float3 light = SAMPLE_TEXTURE2D_LOD(_Light, sampler_Light, onLight, 0).rgb;
                float3 color = saturate(picture.rgb * seen.shadeAndAhead.x) * light;
                return float4(WithFog(color, seen.shadeAndAhead.y), opacity);
            }
            ENDHLSL
        }
    }
}
