Shader "LastLighthouse/Wraith"
{
    Properties
    {
        [Header(Color)]
        _BaseColor      ("Base Color",          Color)          = (0.15, 0.25, 0.45, 0.35)
        _RimColor       ("Rim Color",           Color)          = (0.3, 0.6, 1.0, 1.0)
        _RimPower       ("Rim Power",           Range(0.5, 8))  = 2.5
        _RimIntensity   ("Rim Intensity",       Range(0, 5))    = 1.5

        [Header(Noise)]
        _NoiseScale     ("Noise Scale",         Range(0.5, 20)) = 4.0
        _NoiseSpeed     ("Noise Scroll Speed",  Range(0, 5))    = 0.8
        _NoiseStrength  ("Noise Strength",      Range(0, 1))    = 0.5

        [Header(Dissolve)]
        _DissolveCutoff ("Dissolve Cutoff",     Range(0, 1))    = 0.3
        _DissolveSoft   ("Dissolve Softness",   Range(0.01, 0.5)) = 0.15
        _DissolveEdgeColor ("Dissolve Edge Color", Color)       = (0.5, 0.8, 1.0, 1.0)

        [Header(Vertex Displacement)]
        _WaveAmp        ("Wave Amplitude",      Range(0, 0.5))  = 0.08
        _WaveFreq       ("Wave Frequency",      Range(0, 10))   = 3.0
        _WaveSpeed      ("Wave Speed",          Range(0, 5))    = 1.5
        _FloatAmp       ("Float Amplitude",     Range(0, 0.5))  = 0.1
        _FloatSpeed     ("Float Speed",         Range(0, 5))    = 1.0

        [Header(Pulse)]
        _PulseSpeed     ("Pulse Speed",         Range(0, 8))    = 2.0
        _PulseStrength  ("Pulse Strength",      Range(0, 1))    = 0.2

        [Header(Opacity)]
        _OverallAlpha   ("Overall Alpha",       Range(0, 1))    = 1.0
        _FresnelAlpha   ("Fresnel Alpha Boost", Range(0, 1))    = 0.4
    }

    SubShader
    {
        Tags
        {
            "RenderType"     = "Transparent"
            "Queue"          = "Transparent+50"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector"= "True"
        }

        Pass
        {
            Name "WraithForward"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                float3 viewDirWS  : TEXCOORD1;
                float3 worldPos   : TEXCOORD2;
                float2 uv         : TEXCOORD3;
                float  fogFactor  : TEXCOORD4;
                float  heightOS   : TEXCOORD5;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _RimColor;
                float  _RimPower;
                float  _RimIntensity;
                float  _NoiseScale;
                float  _NoiseSpeed;
                float  _NoiseStrength;
                float  _DissolveCutoff;
                float  _DissolveSoft;
                float4 _DissolveEdgeColor;
                float  _WaveAmp;
                float  _WaveFreq;
                float  _WaveSpeed;
                float  _FloatAmp;
                float  _FloatSpeed;
                float  _PulseSpeed;
                float  _PulseStrength;
                float  _OverallAlpha;
                float  _FresnelAlpha;
            CBUFFER_END

            // ── Procedural noise (no texture needed) ──

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float valueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float a = hash21(i);
                float b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1));
                float d = hash21(i + float2(1, 1));

                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbm(float2 p)
            {
                float val = 0.0;
                float amp = 0.5;
                float freq = 1.0;
                for (int i = 0; i < 4; i++)
                {
                    val += amp * valueNoise(p * freq);
                    freq *= 2.0;
                    amp *= 0.5;
                }
                return val;
            }

            // ── Vertex ──

            Varyings vert(Attributes input)
            {
                Varyings o;

                float3 posOS = input.positionOS.xyz;
                float3 nrmOS = input.normalOS;
                float  h     = posOS.y;

                float wave = sin(h * _WaveFreq + _Time.y * _WaveSpeed) * _WaveAmp;
                wave      += sin(h * _WaveFreq * 1.7 + _Time.y * _WaveSpeed * 0.6) * _WaveAmp * 0.5;
                posOS.xz  += nrmOS.xz * wave;

                posOS.y += sin(_Time.y * _FloatSpeed) * _FloatAmp;

                VertexPositionInputs vpi = GetVertexPositionInputs(posOS);
                o.positionCS = vpi.positionCS;
                o.worldPos   = vpi.positionWS;
                o.normalWS   = TransformObjectToWorldNormal(nrmOS);
                o.viewDirWS  = GetWorldSpaceNormalizeViewDir(vpi.positionWS);
                o.uv         = input.uv;
                o.fogFactor  = ComputeFogFactor(vpi.positionCS.z);
                o.heightOS   = h;

                return o;
            }

            // ── Fragment ──

            half4 frag(Varyings i) : SV_Target
            {
                float3 N = normalize(i.normalWS);
                float3 V = normalize(i.viewDirWS);
                float  NdotV = saturate(dot(N, V));

                // Scrolling noise
                float2 noiseUV = i.worldPos.xz * _NoiseScale * 0.1
                               + float2(_Time.y * _NoiseSpeed * 0.3, _Time.y * _NoiseSpeed * 0.17);
                float noise = fbm(noiseUV);

                // Vertical gradient noise (second layer)
                float2 noiseUV2 = float2(i.worldPos.y * _NoiseScale * 0.2, i.worldPos.x * _NoiseScale * 0.15)
                                + float2(_Time.y * _NoiseSpeed * 0.5, 0);
                float noise2 = fbm(noiseUV2);
                float combinedNoise = lerp(noise, noise2, 0.5);

                // Dissolve edges using noise + height
                float dissolveVal = combinedNoise * _NoiseStrength + (1.0 - _NoiseStrength) * 0.5;
                float dissolveMask = smoothstep(_DissolveCutoff - _DissolveSoft, _DissolveCutoff + _DissolveSoft, dissolveVal);

                // Dissolve edge glow
                float edgeBand = 1.0 - smoothstep(0.0, _DissolveSoft * 2.0, abs(dissolveVal - _DissolveCutoff));

                // Fresnel rim
                float fresnel = pow(1.0 - NdotV, _RimPower);
                float pulse = 1.0 + sin(_Time.y * _PulseSpeed) * _PulseStrength;
                float rim = fresnel * _RimIntensity * pulse;

                // Interior swirl color
                float swirl = combinedNoise * 0.6 + 0.4;
                half3 interiorColor = _BaseColor.rgb * swirl;

                // Combine colors
                half3 rimContrib = _RimColor.rgb * rim;
                half3 edgeContrib = _DissolveEdgeColor.rgb * edgeBand * 2.0;
                half3 color = interiorColor + rimContrib + edgeContrib;

                // Alpha: base alpha + fresnel boost, modulated by dissolve
                float alpha = _BaseColor.a + fresnel * _FresnelAlpha;
                alpha *= dissolveMask;
                alpha *= _OverallAlpha;
                alpha = saturate(alpha);

                // Clip fully dissolved pixels
                clip(alpha - 0.001);

                color = MixFog(color, i.fogFactor);

                return half4(color, alpha);
            }
            ENDHLSL
        }

        // Shadow caster so the wraith can optionally cast soft shadows
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _RimColor;
                float  _RimPower;
                float  _RimIntensity;
                float  _NoiseScale;
                float  _NoiseSpeed;
                float  _NoiseStrength;
                float  _DissolveCutoff;
                float  _DissolveSoft;
                float4 _DissolveEdgeColor;
                float  _WaveAmp;
                float  _WaveFreq;
                float  _WaveSpeed;
                float  _FloatAmp;
                float  _FloatSpeed;
                float  _PulseSpeed;
                float  _PulseStrength;
                float  _OverallAlpha;
                float  _FresnelAlpha;
            CBUFFER_END

            float3 _LightDirection;

            Varyings vertShadow(Attributes input)
            {
                Varyings o;

                float3 posOS = input.positionOS.xyz;

                float wave = sin(posOS.y * _WaveFreq + _Time.y * _WaveSpeed) * _WaveAmp;
                wave      += sin(posOS.y * _WaveFreq * 1.7 + _Time.y * _WaveSpeed * 0.6) * _WaveAmp * 0.5;
                posOS.xz  += input.normalOS.xz * wave;
                posOS.y   += sin(_Time.y * _FloatSpeed) * _FloatAmp;

                float3 posWS = TransformObjectToWorld(posOS);
                float3 nrmWS = TransformObjectToWorldNormal(input.normalOS);

                float4 posCS = TransformWorldToHClip(ApplyShadowBias(posWS, nrmWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    posCS.z = min(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    posCS.z = max(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif

                o.positionCS = posCS;
                return o;
            }

            half4 fragShadow(Varyings i) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }

    Fallback Off
}
