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
        _SurfaceAspect ("Screen Aspect (W/H)", Float) = 1.61111
        _FrontFaceNormalSign ("Front Face Local Z Sign (+1=+Z, -1=-Z)", Float) = 1.0
        _FlipX ("Flip Horizontal UV (0/1)", Float) = 1.0
        _UseLockedClipMatrix ("Use Locked Clip Matrix (0/1)", Float) = 0.0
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
                float _FrontFaceNormalSign;
                float _FlipX;
                float _UseLockedClipMatrix;
                float4x4 _LockedObjectToClip;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                if (_UseLockedClipMatrix > 0.5)
                {
                    OUT.positionHCS = mul(_LockedObjectToClip, float4(IN.positionOS.xyz, 1.0));
                }
                else
                {
                    OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                }
                OUT.normalOS = IN.normalOS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _MessageTex);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Emit optical output strictly on the configured visible front face (+Z for CCTV, -Z for Laptop)
                float normalSign = (_FrontFaceNormalSign >= 0.0) ? 1.0 : -1.0;
                if (IN.normalOS.z * normalSign < 0.5)
                {
                    return half4(_BezelColor.rgb, 1.0);
                }

                if (_ModulationActive < 0.5 || abs(_Polarity) < 0.001)
                {
                    return half4(_BgColor.rgb, 1.0);
                }

                float2 sampleUV = IN.uv;
                if (_FlipX > 0.5)
                {
                    sampleUV.x = 1.0 - sampleUV.x;
                }
                if (_SurfaceAspect > 1.001)
                {
                    sampleUV.x = (sampleUV.x - 0.5) * _SurfaceAspect + 0.5;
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
