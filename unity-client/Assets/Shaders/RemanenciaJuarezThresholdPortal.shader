Shader "Remanencia/JuarezThresholdPortal"
{
    Properties
    {
        _DayTex ("Av. Juarez Day Panorama", 2D) = "white" {}
        _NightTex ("Av. Juarez Night Panorama", 2D) = "black" {}
        _NightBlend ("Night Blend (World Core)", Range(0, 1)) = 0
        _GoldenHour ("Golden Hour Wash", Range(0, 1)) = 0
        _Proximity01 ("Player Proximity Clarity", Range(0, 1)) = 0
        _ParallaxStrength ("3D Parallax Strength", Range(0, 0.35)) = 0.14
        _HorizontalSliceWidth ("Vertical Doorway Slice Width", Range(0.20, 0.65)) = 0.38
        _FlipX ("Flip Horizontal UV", Range(0, 1)) = 0
        _ShimmerAmp ("Heat Shimmer Amplitude", Range(0, 0.02)) = 0.0024
        _MistDensity ("Threshold Mist Density", Range(0, 1)) = 0.44
        _Exposure ("Exterior Exposure", Range(0.5, 2.0)) = 1.12
        _MistColor ("Mist Tint Color", Color) = (0.96, 0.94, 0.88, 1)
        _SmokedGlass ("Smoked Glass Mode", Range(0, 1)) = 0
        _GlassDirt ("Smoked Glass Dust & Smudge", Range(0, 1)) = 0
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
            Name "JuarezThresholdPortalUnlit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_DayTex);
            SAMPLER(sampler_DayTex);
            TEXTURE2D(_NightTex);
            SAMPLER(sampler_NightTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _DayTex_ST;
                half4 _MistColor;
                half _NightBlend;
                half _GoldenHour;
                half _Proximity01;
                half _ParallaxStrength;
                half _HorizontalSliceWidth;
                half _FlipX;
                half _ShimmerAmp;
                half _MistDensity;
                half _Exposure;
                half _SmokedGlass;
                half _GlassDirt;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionHCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.uv = input.uv;
                return output;
            }

            float Hash21(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453123);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float Fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int i = 0; i < 3; i++)
                {
                    v += a * ValueNoise(p);
                    p = p * 2.03 + float2(13.7, 7.3);
                    a *= 0.5;
                }
                return v;
            }

            float3 LinearToSrgbFast(float3 c)
            {
                return pow(max(c, 0.0), 1.0 / 2.2);
            }

            float3 SrgbToLinearFast(float3 c)
            {
                return pow(max(c, 0.0), 2.2);
            }

            float3 SampleStreet(float2 uv, float blurRadius)
            {
                float3 dayCol = SAMPLE_TEXTURE2D(_DayTex, sampler_DayTex, uv).rgb;
                float3 nightCol = SAMPLE_TEXTURE2D(_NightTex, sampler_NightTex, uv).rgb;

                if (blurRadius > 0.0005)
                {
                    float2 o1 = float2(blurRadius, 0.0);
                    float2 o2 = float2(0.0, blurRadius * 0.75);
                    dayCol = dayCol * 0.44
                           + SAMPLE_TEXTURE2D(_DayTex, sampler_DayTex, uv + o1).rgb * 0.14
                           + SAMPLE_TEXTURE2D(_DayTex, sampler_DayTex, uv - o1).rgb * 0.14
                           + SAMPLE_TEXTURE2D(_DayTex, sampler_DayTex, uv + o2).rgb * 0.14
                           + SAMPLE_TEXTURE2D(_DayTex, sampler_DayTex, uv - o2).rgb * 0.14;
                    nightCol = nightCol * 0.44
                             + SAMPLE_TEXTURE2D(_NightTex, sampler_NightTex, uv + o1).rgb * 0.14
                             + SAMPLE_TEXTURE2D(_NightTex, sampler_NightTex, uv - o1).rgb * 0.14
                             + SAMPLE_TEXTURE2D(_NightTex, sampler_NightTex, uv + o2).rgb * 0.14
                             + SAMPLE_TEXTURE2D(_NightTex, sampler_NightTex, uv - o2).rgb * 0.14;
                }

                // Subtle organic night streetlamp breathing (barely perceptible)
                float lampBreath = 1.0 + 0.025 * sin(_Time.y * 1.4) + 0.015 * sin(_Time.y * 3.1);
                nightCol *= lampBreath;

                return lerp(dayCol, nightCol, _NightBlend);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float uDoor = lerp(uv.x, 1.0 - uv.x, _FlipX);

                // World-space view vector for real 3D doorway parallax looking West (-X) -> East (+X)
                float3 toPortalWS = input.positionWS - GetCameraPositionWS();
                float3 viewDirWS = normalize(toPortalWS);
                // When looking East (+X) in Unity left-handed world: viewer's right is South (-Z), up is +Y
                float viewRight = dot(viewDirWS, float3(0.0, 0.0, -1.0));
                float viewUp = dot(viewDirWS, float3(0.0, 1.0, 0.0));

                // Vertical depth profile: foreground pavement shifts more, buildings mid, sky farthest
                float depth = lerp(0.85, 0.22, smoothstep(0.08, 0.78, uv.y));
                float parallaxU = viewRight * depth * _ParallaxStrength;
                float parallaxV = viewUp * (1.0 - depth) * _ParallaxStrength * 0.16;

                // Map vertical doorway [0..1] onto centered slice of wide 16:9 Av. Juarez panorama
                // Clamped strictly inside [0.18..0.84] so far-left night signboard typos stay off-screen
                float panoU = 0.50 + (uDoor - 0.5) * _HorizontalSliceWidth + parallaxU;
                float panoV = 0.50 + (uv.y - 0.5) * 0.88 + parallaxV;

                // Subtle border-desert heat shimmer / air membrane wave (calms slightly as player approaches; off on sealed glass)
                float edgeX = min(uv.x, 1.0 - uv.x);
                float edgeY = min(uv.y, 1.0 - uv.y);
                float edgeMask = 1.0 - smoothstep(0.0, 0.22, min(edgeX, edgeY * 1.15));
                float clarity = lerp(1.0, 0.28, _Proximity01);
                float openFactor = 1.0 - _SmokedGlass;

                float wave = sin(uv.y * 26.0 - _Time.y * 2.1 + uv.x * 8.0) * 0.65
                           + sin(uv.y * 44.0 + _Time.y * 3.3) * 0.35;
                float2 sampleUv = float2(
                    clamp(panoU + wave * _ShimmerAmp * clarity * openFactor * (0.45 + 0.55 * edgeMask), 0.18, 0.84),
                    clamp(panoV + cos(uv.x * 20.0 - _Time.y * 1.7) * _ShimmerAmp * 0.35 * clarity * openFactor, 0.04, 0.96)
                );

                // Subtle distance softness that sharpens to crystal clarity as the player approaches
                float blurRadius = lerp(0.0042, 0.0, smoothstep(0.05, 0.85, _Proximity01));
                float3 colLinear = SampleStreet(sampleUv, blurRadius);
                float3 colSrgb = LinearToSrgbFast(colLinear);

                // Golden hour (dawn / sunset) border warmth grading
                if (_GoldenHour > 0.001)
                {
                    float skyBand = smoothstep(0.42, 0.92, uv.y);
                    float3 goldenWash = lerp(float3(1.08, 0.86, 0.66), float3(1.24, 0.72, 0.42), skyBand);
                    colSrgb = lerp(colSrgb, colSrgb * goldenWash, _GoldenHour * 0.68);
                }

                // Slow drifting atmospheric mist + doorway threshold veil (clears as player trusts & walks closer)
                float2 drift1 = float2(_Time.y * 0.025, _Time.y * 0.008);
                float2 drift2 = float2(-_Time.y * 0.018, _Time.y * 0.012);
                float mistTex = Fbm(uv * float2(3.2, 4.6) + drift1) * 0.6
                              + Fbm(uv * float2(5.4, 7.0) + drift2) * 0.4;
                float centerMist = smoothstep(0.28, 0.86, mistTex) * _MistDensity * clarity * 0.58 * openFactor;
                float rimMist = edgeMask * (0.28 + 0.38 * mistTex) * lerp(0.95, 0.36, _Proximity01) * openFactor;
                float mistAlpha = saturate(centerMist + rimMist);

                float3 mistColSrgb = _MistColor.rgb;
                colSrgb = lerp(colSrgb, mistColSrgb, mistAlpha);

                // Faint luminous threshold glow on the inner rim when stepping close (open portal only)
                float rimGlow = pow(edgeMask, 2.2) * lerp(0.18, 0.42, 1.0 - _NightBlend) * openFactor;
                colSrgb += mistColSrgb * rimGlow * 0.45;

                // Smoked, dusty sealed glass appearance for the permanently blocked Main Entrance
                if (_SmokedGlass > 0.001)
                {
                    float3 smokedTint = lerp(float3(1.0, 1.0, 1.0), float3(0.76, 0.81, 0.84), _SmokedGlass);
                    colSrgb *= smokedTint;

                    // Static dust haze + vertical rain/condensation smudges
                    float dust = Fbm(uv * float2(5.5, 4.2) + float2(2.3, 1.7));
                    float streak = Fbm(uv * float2(18.0, 2.4) + float2(7.1, 0.4));
                    float grimeMask = saturate((dust * 0.65 + streak * 0.35 - 0.25) * 1.4) * _GlassDirt * _SmokedGlass;
                    float3 grimeCol = lerp(float3(0.46, 0.48, 0.49), float3(0.16, 0.18, 0.20), _NightBlend);
                    colSrgb = lerp(colSrgb, grimeCol, grimeMask * 0.42);

                    // Subtle diagonal interior glass reflection sheen (moves softly with view angle)
                    float sheenCoord = uv.x * 0.72 + uv.y * 0.58 + viewRight * 0.18;
                    float sheen = smoothstep(0.48, 0.56, sheenCoord) * (1.0 - smoothstep(0.56, 0.72, sheenCoord));
                    float sheen2 = smoothstep(0.76, 0.80, sheenCoord) * (1.0 - smoothstep(0.80, 0.88, sheenCoord)) * 0.45;
                    colSrgb += float3(0.84, 0.88, 0.86) * (sheen + sheen2) * 0.08 * _SmokedGlass;

                    // Dark edge occlusion near steel door mullions
                    float mullionVig = 1.0 - pow(edgeMask, 1.5) * 0.42 * _SmokedGlass;
                    colSrgb *= mullionVig;
                }

                // Subtle exterior exposure boost so stepping out of dark concrete Room 106-B feels bright & real
                colSrgb *= _Exposure;

                return half4(SrgbToLinearFast(saturate(colSrgb)), 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
