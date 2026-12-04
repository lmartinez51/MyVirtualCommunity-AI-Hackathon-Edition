Shader "Remanencia/TemporalOpticalReveal"
{
    Properties
    {
        _MessageTex ("Message Mask Texture", 2D) = "black" {}
        _ModulationActive ("Modulation Active (0=Neutral, 1=Active)", Float) = 0
        _Polarity ("Temporal Polarity (-1 or +1)", Float) = 0
        _BgColor ("Neutral Background Color", Color) = (0.214, 0.214, 0.214, 1)
        _LowColor ("Phase Low Color", Color) = (0.177, 0.177, 0.177, 1)
        _HighColor ("Phase High Color", Color) = (0.251, 0.251, 0.251, 1)
        _BezelColor ("Side/Back Bezel Color", Color) = (0.04, 0.04, 0.05, 1)
        _SurfaceAspect ("Screen Aspect (W/H)", Float) = 1.60975
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "RemanenciaOpticalRevealForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalOS : TEXCOORD1;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_MessageTex);
            SAMPLER(sampler_MessageTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MessageTex_ST;
                float _ModulationActive;
                float _Polarity;
                float4 _BgColor;
                float4 _LowColor;
                float4 _HighColor;
                float4 _BezelColor;
                float _SurfaceAspect;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.normalOS = IN.normalOS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _MessageTex);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Emit optical output strictly on the visible front screen face (-Z in Laptop_DisplayScreen local space)
                if (IN.normalOS.z > -0.5)
                {
                    return half4(_BezelColor.rgb, 1.0);
                }

                // Fail-closed neutral state when modulation is inactive or polarity is zero
                if (_ModulationActive < 0.5 || abs(_Polarity) < 0.001)
                {
                    return half4(_BgColor.rgb, 1.0);
                }

                float2 sampleUV = IN.uv;
                if (_SurfaceAspect > 1.001)
                {
                    sampleUV.x = (IN.uv.x - 0.5) * _SurfaceAspect + 0.5;
                }

                float inBounds = step(0.0, sampleUV.x) * step(sampleUV.x, 1.0) *
                                 step(0.0, sampleUV.y) * step(sampleUV.y, 1.0);
                float mask = SAMPLE_TEXTURE2D(_MessageTex, sampler_MessageTex, saturate(sampleUV)).r * inBounds;

                bool isFrameA = (_Polarity > 0.0);
                float3 insideCol = isFrameA ? _HighColor.rgb : _LowColor.rgb;
                float3 outsideCol = isFrameA ? _LowColor.rgb : _HighColor.rgb;
                float3 finalCol = lerp(outsideCol, insideCol, mask);

                return half4(saturate(finalCol), 1.0);
            }
            ENDHLSL
        }
    }
}
