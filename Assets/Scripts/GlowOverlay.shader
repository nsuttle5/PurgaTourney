// URP additive glow overlay. Add as an EXTRA material slot on a renderer (see GlowEffect.cs),
// it re-draws the mesh on top of the existing material with a rim glow and rising sparkles.
Shader "Rumble/GlowOverlay"
{
    Properties
    {
        [HDR] _GlowColor ("Glow Color", Color) = (1, 0.85, 0.1, 1)
        _Strength ("Overall Strength (fade in/out)", Range(0, 1)) = 1
        _Intensity ("Glow Intensity", Range(0, 8)) = 2
        _BaseGlow ("Base Glow (whole body)", Range(0, 1)) = 0.15
        _FresnelPower ("Rim Sharpness", Range(0.5, 8)) = 2.5
        _Inflate ("Shell Inflate", Range(0, 0.1)) = 0.02
        _PulseSpeed ("Pulse Speed", Float) = 3
        _PulseAmount ("Pulse Amount", Range(0, 1)) = 0.25

        [Header(Sparkles)]
        _SparkleIntensity ("Sparkle Intensity", Range(0, 10)) = 4
        _SparkleDensity ("Sparkle Density (cells per mesh unit)", Float) = 8
        _SparkleSize ("Sparkle Size", Range(0.02, 0.3)) = 0.2
        _SparkleSpeed ("Sparkle Rise Speed", Float) = 1.2
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+10"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "GlowOverlay"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha One   // additive
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _GlowColor;
                float _Strength, _Intensity, _BaseGlow, _FresnelPower, _Inflate;
                float _PulseSpeed, _PulseAmount;
                float _SparkleIntensity, _SparkleDensity, _SparkleSize, _SparkleSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 viewDirWS  : TEXCOORD2;
            };

            float Hash13(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            float3 Hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            // Sparse twinkling dots in a 3D grid that slides upward, so they seem to float up off the model
            float Sparkles(float3 posOS)
            {
                float3 p = posOS * _SparkleDensity;
                p.y -= _Time.y * _SparkleSpeed;

                float3 cell = floor(p);
                float3 f = frac(p);
                float3 center = 0.3 + 0.4 * Hash33(cell);              // random point inside the cell
                float d = distance(f, center);

                float alive = step(0.55, Hash13(cell + 17.0));         // ~45% of cells hold a sparkle
                float phase = Hash13(cell + 3.0);
                float twinkle = pow(saturate(sin(_Time.y * (3.0 + phase * 5.0) + phase * 6.2831) * 0.5 + 0.5), 3.0);

                float dotShape = saturate(1.0 - d / _SparkleSize);
                return dotShape * dotShape * twinkle * alive;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posOS = IN.positionOS.xyz + IN.normalOS * _Inflate;   // slightly fatter than the original mesh
                OUT.positionCS = TransformObjectToHClip(posOS);
                OUT.positionOS = IN.positionOS.xyz;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.viewDirWS = GetWorldSpaceViewDir(TransformObjectToWorld(posOS));
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(IN.viewDirWS);

                float rim = pow(1.0 - saturate(dot(N, V)), _FresnelPower);
                float pulse = 1.0 + sin(_Time.y * _PulseSpeed) * _PulseAmount;
                float glow = (_BaseGlow + rim) * pulse * _Intensity;

                float sparkle = Sparkles(IN.positionOS) * _SparkleIntensity;
                float3 sparkleColor = lerp(_GlowColor.rgb, float3(1, 1, 1), 0.6);

                float3 col = _GlowColor.rgb * glow + sparkleColor * sparkle;
                return half4(col, _Strength);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
