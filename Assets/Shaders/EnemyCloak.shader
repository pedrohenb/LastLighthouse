Shader "LastLighthouse/EnemyCloak"
{
    Properties
    {
        _DistortionStrength ("Distortion Strength", Range(0, 0.1)) = 0.02
        _DistortionSpeed ("Distortion Speed", Float) = 3.0
        _TintColor ("Tint Color", Color) = (0.3, 0.3, 0.5, 0.15)
        _FresnelPower ("Fresnel Power", Range(0.5, 5)) = 2.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+100"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "CloakDistortion"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float4 screenPos   : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float3 viewDirWS   : TEXCOORD2;
                float3 worldPos    : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                float _DistortionStrength;
                float _DistortionSpeed;
                float4 _TintColor;
                float _FresnelPower;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs vpi = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = vpi.positionCS;
                o.screenPos = ComputeScreenPos(o.positionCS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.worldPos = vpi.positionWS;
                o.viewDirWS = GetWorldSpaceNormalizeViewDir(vpi.positionWS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 screenUV = i.screenPos.xy / i.screenPos.w;

                float distort = sin(_Time.y * _DistortionSpeed + i.worldPos.x * 8.0) *
                                cos(_Time.y * _DistortionSpeed * 0.7 + i.worldPos.z * 6.0);
                float2 offset = float2(distort, distort * 0.7) * _DistortionStrength;

                half3 scene = SampleSceneColor(screenUV + offset);

                float fresnel = pow(1.0 - saturate(dot(normalize(i.normalWS), normalize(i.viewDirWS))), _FresnelPower);

                half3 color = lerp(scene, _TintColor.rgb, fresnel * _TintColor.a);
                float alpha = saturate(fresnel * 0.4 + _TintColor.a * 0.3);

                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
