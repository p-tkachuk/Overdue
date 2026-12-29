// The interface's pictures and letters. Like Unity's own UI drawing (vertex colour times the picture, masks and
// clipping), with two additions of ours:
// - Each piece samples only inside its own part of the picture (TEXCOORD1, the centres of its outer pixels), so that
//   a smoothed character or frame piece takes nothing from what lies beside it in the sheet.
// - With _Sharp at 1 (the choice "Improved graphics"), smoothing keeps each pixel of the picture one even block
//   and blends only across the one screen pixel where two of them meet, instead of across the whole pixel.
Shader "Hidden/Overdue/Interface"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Sharp ("Sharp smoothing", Float) = 0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent"
            "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct Attributes
            {
                float4 position : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 part : TEXCOORD1;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 part : TEXCOORD1;
                float4 local : TEXCOORD2;
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _TextureSampleAdd;
            float4 _Color;
            float4 _ClipRect;
            float _Sharp;

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.local = input.position;
                output.position = UnityObjectToClipPos(input.position);
                output.color = input.color * _Color;
                output.uv = input.uv;
                output.part = input.part;
                return output;
            }

            float4 Fragment(Varyings input) : SV_Target
            {
                float2 size = _MainTex_TexelSize.zw;
                float2 texel = input.uv * size;
                if (_Sharp > 0.5)
                {
                    // Towards the nearest edge between two pixels; past half a screen pixel from it, the centre.
                    float2 edge = floor(texel + 0.5);
                    float2 screenPixel = max(fwidth(texel), 1e-5);
                    texel = edge + clamp((texel - edge) / screenPixel, -0.5, 0.5);
                }

                texel = clamp(texel, input.part.xy * size, input.part.zw * size);
                float4 color = (tex2D(_MainTex, texel / size) + _TextureSampleAdd) * input.color;

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(input.local.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif

                return color;
            }
            ENDCG
        }
    }
}
