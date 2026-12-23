Shader "Remanencia/PortalFloorSpill"
{
    Properties
    {
        _SpillColor ("Exterior Spill Color", Color) = (0.96, 0.93, 0.86, 1)
        _Intensity ("Spill Intensity", Range(0, 1)) = 0.36
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "PortalFloorSpillPass"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _SpillColor;
                half _Intensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // uv.y = 1 at the doorway sill (East), 0 further inside Room 106-B (West)
                float forwardFalloff = smoothstep(0.0, 1.0, input.uv.y);
                forwardFalloff = pow(forwardFalloff, 1.65);

                // Soft lateral trapezoid flare matching light spilling through a doorway
                float xCentered = abs(input.uv.x - 0.5) * 2.0;
                float widthAtDepth = lerp(1.0, 0.68, input.uv.y);
                float sideMask = 1.0 - smoothstep(widthAtDepth * 0.55, widthAtDepth, xCentered);

                float breath = 0.96 + 0.04 * sin(_Time.y * 1.15);
                half alpha = saturate(forwardFalloff * sideMask * _Intensity * breath);
                return half4(_SpillColor.rgb, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
