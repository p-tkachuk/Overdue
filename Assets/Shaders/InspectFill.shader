// Flat colour for the inspection drawing: the faint or see-through filling of a thing's triangles, and, grown
// along the normals, the rim around its outline. The material chooses the depth test: Always shows it through
// walls. With a stencil bit, the triangles that share the bit tint each pixel once, however many of them lie over
// each other there, and the rim, which tests the same bit, stays outside what they filled.
// The colour is drawn as it is given. No fog.
Shader "Hidden/Overdue/Inspect Fill"
{
    Properties
    {
        _Color ("Colour", Vector) = (1, 1, 1, 0.35)
        _ExpandPixels ("Growth along the normals, in pixels of a picture 1080 high", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 8
        _Pull ("How much nearer it counts for the depth test, as a part of its distance", Float) = 0
        _StencilBit ("Stencil bit, 0 for none", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _StencilComp ("Stencil test", Float) = 8
        [Enum(UnityEngine.Rendering.StencilOp)] _StencilPass ("Stencil write", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+150" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "InspectFill"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest [_ZTest]
            // Both sides: a mirrored model turns its triangles round, and a zone is looked at from inside too.
            Cull Off
            // The picture's alpha stays as it was.
            Blend SrcAlpha OneMinusSrcAlpha, Zero One

            Stencil
            {
                Ref [_StencilBit]
                ReadMask [_StencilBit]
                WriteMask [_StencilBit]
                Comp [_StencilComp]
                Pass [_StencilPass]
            }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _ExpandPixels;
                float _Pull;
            CBUFFER_END

            struct Attributes
            {
                float3 position : POSITION;
                // 0 where there is nothing to grow along.
                float3 normal : NORMAL;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 positionVS = TransformWorldToView(TransformObjectToWorld(input.position));
                // Towards the eye, which stays at the same place on the screen. A tint that lies on what the map
                // draws needs it, so as not to flicker in and out of it.
                output.position = TransformWViewToHClip(positionVS * (1.0 - _Pull));
                if (_ExpandPixels > 0.0 && output.position.w > 0.0)
                {
                    float3 normalWS = TransformObjectToWorldDir(input.normal, false);
                    float4 along = mul(GetWorldToHClipMatrix(), float4(normalWS, 0.0));
                    // Which way a step along the normal moves the vertex on the screen, perspective and all.
                    float2 outward =
                        (along.xy * output.position.w - output.position.xy * along.w) * _ScreenParams.xy;
                    float outwardLength = length(outward);
                    if (outwardLength > 0.000001)
                    {
                        float pixels = _ExpandPixels * max(1.0, _ScreenParams.y / 1080.0);
                        // A pixel is two parts of the picture's width or height in clip space.
                        output.position.xy +=
                            outward / outwardLength * (2.0 * pixels / _ScreenParams.xy) * output.position.w;
                    }
                }

                return output;
            }

            float4 Fragment(Varyings input) : SV_Target
            {
                return _Color;
            }
            ENDHLSL
        }
    }
}
