// One colour over the whole picture of the level.
Shader "Overdue/Interface/Veil"
{
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    float4 _Color;

    float4 Vertex(uint number : SV_VertexID) : SV_POSITION
    {
        return GetFullScreenTriangleVertexPosition(number);
    }

    float4 Fragment() : SV_Target
    {
        return saturate(_Color);
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        ZTest Always
        ColorMask RGB

        // The numbers of the passes are in Veil.cs.
        Pass
        {
            Name "Mixed"
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            ENDHLSL
        }

        Pass
        {
            Name "Added"
            Blend SrcAlpha One

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            ENDHLSL
        }
    }
}
