Shader "Remanencia/LiveCctvScreen"
{
    Properties
    {
        _MainTex ("Camera Image", 2D) = "black" {}
        _LightMask ("Tube Light Mask (Linear)", 2D) = "black" {}
        _AnomalyTex ("Optional Anomaly Frame", 2D) = "black" {}
        _OsdTex ("Bitmap OSD Overlay", 2D) = "black" {}
        _Power ("Power On", Range(0, 1)) = 1
        _Lamp ("Fluorescent Lamp", Range(0, 1)) = 1
        _Gain ("Auto Exposure Gain", Range(0.8, 1.5)) = 1
        _Gray ("Grayscale Amount", Range(0, 1)) = 0.86
        _AnomalyBlend ("Anomaly Blend", Range(0, 1)) = 0
        _StaticBurst ("Static Burst", Range(0, 1)) = 0
        _Noise ("CCD Sensor Grain", Range(0, 0.1)) = 0.028
        _Brightness ("Screen Brightness", Range(0.5, 2.0)) = 1.15
        _ScanlineStrength ("Scanline Strength", Range(0, 0.25)) = 0.045
        _VignetteStrength ("Vignette Strength", Range(0, 0.6)) = 0.18
        _Curvature ("CRT Barrel Curvature", Range(0, 0.1)) = 0.022
        _NightTint ("Grayscale Phosphor Tint", Color) = (0.94, 1.00, 0.96, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "LiveCctvUnlit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_LightMask);
            SAMPLER(sampler_LightMask);
            TEXTURE2D(_AnomalyTex);
            SAMPLER(sampler_AnomalyTex);
            TEXTURE2D(_OsdTex);
            SAMPLER(sampler_OsdTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _NightTint;
                half _Power;
                half _Lamp;
                half _Gain;
                half _Gray;
                half _AnomalyBlend;
                half _StaticBurst;
                half _Noise;
                half _Brightness;
                half _ScanlineStrength;
                half _VignetteStrength;
                half _Curvature;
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
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                return output;
            }

            float Hash21(float2 p)
            {
                return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
            }

            float3 LinearToSrgbFast(float3 c)
            {
                c = max(c, 0.0);
                return pow(c, 1.0 / 2.2);
            }

            float3 SrgbToLinearFast(float3 c)
            {
                c = max(c, 0.0);
                return pow(c, 2.2);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // Subtle CRT glass barrel curvature
                float2 centered = input.uv * 2.0 - 1.0;
                float r2 = dot(centered, centered);
                float2 uv = (centered * (1.0 + _Curvature * r2)) * 0.5 + 0.5;

                // Subtle vignette even when powered off (dark glass face)
                float vig = saturate(1.0 - _VignetteStrength * r2 * 0.65);

                if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0)
                {
                    return half4(0.008, 0.009, 0.010, 1.0);
                }

                // Powered-off glass appearance (no glow, no text)
                if (_Power <= 0.001)
                {
                    float3 offGlass = float3(0.016, 0.018, 0.020) * lerp(0.85, 1.0, vig);
                    return half4(offGlass, 1.0);
                }

                // Slight horizontal sync tear during channel switch / signal glitch
                float2 sampleUv = uv;
                float tick = floor(_Time.y * 24.0);
                if (_StaticBurst > 0.01)
                {
                    float rowNoise = Hash21(float2(floor(uv.y * 90.0), tick)) - 0.5;
                    sampleUv.x = saturate(sampleUv.x + rowNoise * 0.065 * _StaticBurst);
                }

                float3 mainSample = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, sampleUv).rgb;
                if (_AnomalyBlend > 0.001)
                {
                    float3 anomSample = SAMPLE_TEXTURE2D(_AnomalyTex, sampler_AnomalyTex, sampleUv).rgb;
                    mainSample = lerp(mainSample, anomSample, _AnomalyBlend);
                }

                // Grade in perceptual sRGB space for authentic CCTV response
                float3 c = LinearToSrgbFast(mainSample);

                // Fluorescent tube dimming driven by linear tube mask
                float m = SAMPLE_TEXTURE2D(_LightMask, sampler_LightMask, sampleUv).r;
                c *= 1.0 - m * (1.0 - _Lamp) * float3(1.0, 0.98, 0.92);

                // Auto-exposure CCD gain & monitor brightness
                c *= _Gain * _Brightness;

                // Desaturation with subtle cool phosphor tint in grayscale/night mode
                float luma = dot(c, float3(0.299, 0.587, 0.114));
                c = lerp(c, luma.xxx * _NightTint.rgb, _Gray);

                // Sensor grain refreshed at 15 fps, intensifying as auto-exposure rises
                float2 grainCoord = floor(uv * float2(640.0, 360.0))
                                  + frac(floor(_Time.y * 15.0) * float2(0.1031, 0.0973)) * 977.0;
                float grain = Hash21(grainCoord) - 0.5;
                float noiseAmp = _Noise * (1.0 + 9.0 * max(_Gain - 1.0, 0.0));
                c += grain * noiseAmp;

                // Channel-switch / signal-hiccup static burst
                if (_StaticBurst > 0.001)
                {
                    float staticN = Hash21(floor(uv * float2(320.0, 180.0)) + tick * 13.37);
                    float band = smoothstep(0.35, 0.9, sin(uv.y * 28.0 + _Time.y * 40.0));
                    c = lerp(c, staticN.xxx * (0.75 + 0.25 * band), saturate(_StaticBurst * 0.85));
                }

                // Composite crisp 1990s bitmap OSD (burned into video signal)
                float4 osd = SAMPLE_TEXTURE2D(_OsdTex, sampler_OsdTex, sampleUv);
                c = lerp(c, osd.rgb, osd.a * (1.0 - _StaticBurst * 0.35));

                // Very fine 240p horizontal scanlines + subtle corner vignette
                float scan = 1.0 - _ScanlineStrength * (0.5 + 0.5 * sin(uv.y * 240.0 * 6.2831853));
                c *= scan * vig;

                c = saturate(c) * _Power;
                return half4(SrgbToLinearFast(c), 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
