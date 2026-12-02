Shader "Catnight/Coast Vertex"
{
    Properties
    {
        _BaseColor("Tint", Color) = (1,1,1,1)
        _Cutoff("Cutout", Range(0,1)) = 0.01
        _GroundDetail("Ground detail", Float) = 0
        _Specular("Sun sheen", Range(0,1)) = 0
        _Gloss("Gloss", Range(0,1)) = .35
        _GrassDetail("Grass", 2D) = "gray" {}
        _SoilDetail("Soil", 2D) = "gray" {}
        _RockDetail("Rock", 2D) = "gray" {}
        _SandDetail("Sand", 2D) = "gray" {}
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Faces", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull [_Cull]
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor;
        half _Cutoff, _GroundDetail, _Specular, _Gloss;
        CBUFFER_END
        TEXTURE2D(_GrassDetail); SAMPLER(sampler_GrassDetail);
        TEXTURE2D(_SoilDetail); SAMPLER(sampler_SoilDetail);
        TEXTURE2D(_RockDetail); SAMPLER(sampler_RockDetail);
        TEXTURE2D(_SandDetail); SAMPLER(sampler_SandDetail);
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; half4 terrain : TEXCOORD1; };
        struct Varyings {
            float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1;
            half4 terrain : TEXCOORD2; half fog : TEXCOORD3; half4 color : COLOR;
        };
        ENDHLSL
        Pass
        {
            Name "CoastLight"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color * _BaseColor;
                output.terrain = input.terrain;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                clip(input.color.a - _Cutoff);
                half3 normal = normalize(input.normalWS);
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half3 ambient = SampleSH(normal);
                half diffuse = saturate(dot(normal, sun.direction));
                half3 lighting = ambient + diffuse * sun.color * sun.distanceAttenuation * sun.shadowAttenuation;
                half3 color = input.color.rgb;
                if (_GroundDetail > .5)
                {
                    float2 uv = input.positionWS.xz * .42;
                    half4 detail = half4(
                        SAMPLE_TEXTURE2D(_GrassDetail, sampler_GrassDetail, uv).g,
                        SAMPLE_TEXTURE2D(_SoilDetail, sampler_SoilDetail, uv).r,
                        SAMPLE_TEXTURE2D(_RockDetail, sampler_RockDetail, uv * .71).r,
                        SAMPLE_TEXTURE2D(_SandDetail, sampler_SandDetail, uv * 1.2).r);
                    half contrast = dot(detail - half4(.24, .27, .31, .40), input.terrain);
                    color *= clamp(1 + contrast * 2.10, .62, 1.31);
                }
                half3 result = color * lighting;
                if (_Specular > 0)
                {
                    half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                    half3 halfway = SafeNormalize(view + sun.direction);
                    half sheen = pow(saturate(dot(normal, halfway)), lerp(10, 86, _Gloss));
                    half grazing = pow(1 - saturate(dot(view, normal)), 3);
                    result += sun.color * _Specular * (sheen + grazing * .16) * diffuse * sun.shadowAttenuation;
                }
                return half4(MixFog(result, input.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            float3 _LightDirection;
            Varyings ShadowVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                float3 normal = TransformObjectToWorldNormal(input.normalOS);
                output.positionCS = TransformWorldToHClip(ApplyShadowBias(world, normal, _LightDirection));
                #if UNITY_REVERSED_Z
                    output.positionCS.z = min(output.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    output.positionCS.z = max(output.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                output.color = input.color * _BaseColor;
                return output;
            }
            half4 ShadowFrag(Varyings input) : SV_Target { clip(input.color.a - _Cutoff); return 0; }
            ENDHLSL
        }
    }
}
