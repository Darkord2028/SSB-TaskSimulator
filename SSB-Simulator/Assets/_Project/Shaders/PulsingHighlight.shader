Shader "Custom/PulsingHighlight"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.85, 0, 1)
        _PulseSpeed ("Pulse Speed", Range(0.5, 10)) = 3
        _MinAlpha ("Min Alpha", Range(0, 1)) = 0.2
        _MaxAlpha ("Max Alpha", Range(0, 1)) = 0.8
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "PulsingHighlight"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _PulseSpeed;
                float _MinAlpha;
                float _MaxAlpha;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float pulse = sin(_Time.y * _PulseSpeed) * 0.5 + 0.5;
                float alpha = lerp(_MinAlpha, _MaxAlpha, pulse);
                return half4(_Color.rgb, alpha);
            }

            ENDHLSL
        }
    }
}