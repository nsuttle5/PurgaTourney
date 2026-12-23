
Shader "Purga/Memory Lit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Painted Texture", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)

        [Header(Fading Colour)]
        _Saturation ("Saturation", Range(0, 1)) = 0.3
        _ShadowTint ("Shadow Tint (cool)", Color) = (0.30, 0.33, 0.45, 1)
        _LightTint ("Light Tint (warm paper)", Color) = (1.0, 0.96, 0.88, 1)
        _ShadeThreshold ("Shade Threshold", Range(0, 1)) = 0.45
        _ShadeSoftness ("Shade Softness", Range(0.001, 0.5)) = 0.12
        _AmbientLift ("Ambient Lift (darkest shadow)", Range(0, 1)) = 0.2

        [Header(Charcoal Hatching)]
        _CharcoalColor ("Charcoal", Color) = (0.07, 0.07, 0.10, 1)
        _HatchStrength ("Hatch Strength", Range(0, 1)) = 0.65
        _HatchScale ("Hatch Density (lines per mesh unit)", Float) = 40
        _HatchWidth ("Hatch Line Width", Range(0.05, 0.9)) = 0.35
        _HatchThreshold ("Hatching Starts Below This Light", Range(0.1, 1)) = 0.6
        _HatchWobble ("Hand-Drawn Wobble", Range(0, 2)) = 0.6
        _BoilAmount ("Boil Amount (0 = static lines)", Range(0, 1)) = 0.25
        _BoilFPS ("Boil Frames Per Second", Range(1, 24)) = 6

        [Header(Chalk Grit)]
        _GritStrength ("Grit Strength", Range(0, 1)) = 0.25
        _GritScale ("Grit Scale", Float) = 60

        [Header(Spectral Rim)]
        [HDR] _RimColor ("Rim Colour", Color) = (0.7, 0.8, 1.0, 1)
        _RimPower ("Rim Sharpness", Range(0.5, 8)) = 3
        _RimStrength ("Rim Strength", Range(0, 3)) = 1

        [Header(Outline)]
        _OutlineColor ("Outline Colour", Color) = (0.03, 0.03, 0.05, 1)
        _OutlineWidth ("Outline Width (0 = off)", Range(0, 0.05)) = 0.012

        [Header(Soul Dissolve)]
        _Dissolve ("Dissolve", Range(0, 1)) = 0
        _DissolveScale ("Dissolve Noise Scale", Float) = 6
        _DissolveEdgeWidth ("Edge Width", Range(0.01, 0.3)) = 0.08
        [HDR] _DissolveEdgeColor ("Edge Colour", Color) = (0.6, 0.9, 1.0, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }

        // Shared by every pass, so the material layout is identical (keeps the SRP Batcher working for hordes)
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _BaseColor;
            float _Saturation;
            float4 _ShadowTint;
            float4 _LightTint;
            float _ShadeThreshold, _ShadeSoftness, _AmbientLift;
            float4 _CharcoalColor;
            float _HatchStrength, _HatchScale, _HatchWidth, _HatchThreshold, _HatchWobble, _BoilAmount, _BoilFPS;
            float _GritStrength, _GritScale;
            float4 _RimColor;
            float _RimPower, _RimStrength;
            float4 _OutlineColor;
            float _OutlineWidth;
            float _Dissolve, _DissolveScale, _DissolveEdgeWidth;
            float4 _DissolveEdgeColor;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS   : NORMAL;
            float2 uv         : TEXCOORD0;
        };

        float Hash11(float x)
        {
            x = frac(x * 0.1031);
            x *= x + 33.33;
            x *= x + x;
            return frac(x);
        }

        float Hash13(float3 p)
        {
            p = frac(p * 0.1031);
            p += dot(p, p.zyx + 31.32);
            return frac((p.x + p.y) * p.z);
        }

        // Smooth value noise, 0..1
        float Noise3(float3 p)
        {
            float3 i = floor(p);
            float3 f = frac(p);
            f = f * f * (3.0 - 2.0 * f);

            float n000 = Hash13(i + float3(0, 0, 0));
            float n100 = Hash13(i + float3(1, 0, 0));
            float n010 = Hash13(i + float3(0, 1, 0));
            float n110 = Hash13(i + float3(1, 1, 0));
            float n001 = Hash13(i + float3(0, 0, 1));
            float n101 = Hash13(i + float3(1, 0, 1));
            float n011 = Hash13(i + float3(0, 1, 1));
            float n111 = Hash13(i + float3(1, 1, 1));

            return lerp(lerp(lerp(n000, n100, f.x), lerp(n010, n110, f.x), f.y),
                        lerp(lerp(n001, n101, f.x), lerp(n011, n111, f.x), f.y), f.z);
        }

        // A repeating line: 1 on the line, 0 between lines. 'width' is the fraction of each period that is inked.
        float HatchLine(float x, float width)
        {
            float f = frac(x);
            float d = min(f, 1.0 - f);                 // distance to the nearest line centre, 0..0.5
            float aa = fwidth(x) * 0.75;
            return 1.0 - smoothstep(width * 0.5 - aa, width * 0.5 + aa, d);
        }
        ENDHLSL

        // ------------------------------------------------------------------ Main lit pass
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float3 positionOS : TEXCOORD3;
            };

            static const float3 HATCH_DIR_1 = float3(0.7071, 0.5657, 0.4243);
            static const float3 HATCH_DIR_2 = float3(-0.4685, 0.7809, 0.4160);

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(OUT.positionWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.positionOS = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Dissolve first, so discarded pixels cost nothing more
                float dissolveNoise = Noise3(IN.positionOS * _DissolveScale);
                clip(dissolveNoise - _Dissolve);

                // Faded painted colour
                float3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb * _BaseColor.rgb;
                float lum = dot(albedo, float3(0.299, 0.587, 0.114));
                albedo = lerp(lum.xxx, albedo, _Saturation);

                // Light amount: main light + shadows, lifted by ambient, then split into soft bands
                float3 N = normalize(IN.normalWS);
                float3 V = SafeNormalize(GetWorldSpaceViewDir(IN.positionWS));
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float direct = saturate(dot(N, mainLight.direction)) * mainLight.shadowAttenuation;
                float amount = lerp(_AmbientLift, 1.0, direct);
                float band = smoothstep(_ShadeThreshold - _ShadeSoftness, _ShadeThreshold + _ShadeSoftness, amount);
                float3 col = albedo * lerp(_ShadowTint.rgb, _LightTint.rgb, band);

                // Chalk grit
                float grit = Noise3(IN.positionOS * _GritScale);
                col *= 1.0 + (grit - 0.5) * _GritStrength;

                // Charcoal hatching: one set of lines in mid-shadow, a crossing set in deep shadow
                float dark = saturate((_HatchThreshold - amount) / max(_HatchThreshold, 0.001));
                float boil = Hash11(floor(_Time.y * _BoilFPS)) * _BoilAmount;
                float wobble = (Noise3(IN.positionOS * 2.5) - 0.5) * _HatchWobble;
                float x1 = dot(IN.positionOS, HATCH_DIR_1) * _HatchScale + wobble + boil;
                float x2 = dot(IN.positionOS, HATCH_DIR_2) * _HatchScale + wobble - boil;
                float hatch = max(HatchLine(x1, _HatchWidth) * saturate(dark * 2.0),
                                  HatchLine(x2, _HatchWidth) * saturate(dark * 2.0 - 1.0));
                col = lerp(col, _CharcoalColor.rgb, hatch * _HatchStrength);

                // Spectral rim, added after shading so it stays visible in shadow
                float rim = pow(1.0 - saturate(dot(N, V)), _RimPower) * _RimStrength;
                col += _RimColor.rgb * rim;

                // Glowing edge where the soul is dissolving away
                float edge = (1.0 - smoothstep(0.0, _DissolveEdgeWidth, dissolveNoise - _Dissolve)) * step(0.0001, _Dissolve);
                col += _DissolveEdgeColor.rgb * edge;

                return half4(col, 1.0);
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------ Ink outline (inverted hull)
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posOS = IN.positionOS.xyz + normalize(IN.normalOS) * _OutlineWidth;
                OUT.positionCS = TransformObjectToHClip(posOS);
                OUT.positionOS = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                clip(Noise3(IN.positionOS * _DissolveScale) - _Dissolve);   // outline dissolves with the body
                return half4(_OutlineColor.rgb, 1.0);
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------ Shadow caster
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            // Set by URP when rendering shadow maps.
            // If you get a "redefinition of _LightDirection" error on your URP version, delete these two lines.
            float3 _LightDirection;
            float3 _LightPosition;

            float4 vert(Attributes IN) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(IN.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return positionCS;
            }

            half4 frag(float4 positionCS : SV_POSITION) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------ Depth (for depth texture / SSAO / soft particles)
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.positionOS = IN.positionOS.xyz;
                return OUT;
            }

            half frag(Varyings IN) : SV_Target
            {
                clip(Noise3(IN.positionOS * _DissolveScale) - _Dissolve);
                return 0;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
