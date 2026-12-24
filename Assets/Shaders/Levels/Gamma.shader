// The finished picture with each colour raised to a power.
Shader "Overdue/Levels/Gamma"
{
    Properties
    {
        _Power ("Power", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _Power;

            float4 Fragment(Varyings seen) : SV_Target
            {
                float4 drawn = FragBilinear(seen);
                return float4(pow(saturate(drawn.rgb), _Power), drawn.a);
            }
            ENDHLSL
        }
    }
}
