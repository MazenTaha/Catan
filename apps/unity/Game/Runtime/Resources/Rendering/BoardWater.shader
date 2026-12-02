Shader "Catnight/Board Water"
{
    Properties
    {
        _Shallows("Shallows", Color) = (0.10, 0.50, 0.48, 1)
        _Deep("Deep water", Color) = (0.015, 0.12, 0.23, 1)
        _Foam("Ripples", Color) = (0.40, 0.68, 0.66, 1)
        _Shore("Shoreline distance", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Shore);
            SAMPLER(sampler_Shore);
            CBUFFER_START(UnityPerMaterial)
            half4 _Shallows, _Deep, _Foam;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 positionOS : TEXCOORD1; half top : TEXCOORD2; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.positionOS = input.positionOS.xyz;
                output.top = saturate(input.normalOS.y);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.positionWS.xz;
                float time = _Time.y;
                float source = SAMPLE_TEXTURE2D(_Shore, sampler_Shore, input.positionOS.xz + .5).r;
                float depth = smoothstep(.03, .88, source);
                float swell = dot(p, float2(1.12, 1.90)) - time * .59 + sin(p.x * .68 + p.y * .44) * 1.49;
                float crossWave = dot(p, float2(-3.17, 1.22)) + time * .47 + sin(p.y * .74) * .7;
                float choppy = cos(swell) * .66 + cos(crossWave) * .34;
                half3 color = lerp(_Shallows.rgb, _Deep.rgb, depth) * (.97 + .078 * choppy);
                float foamLine = abs(source - (.045 + sin(swell) * .015));
                float filterWidth = .5 * fwidth(foamLine);
                half foam = (1 - smoothstep(.006, .024 + filterWidth, foamLine)) * (.45 + .20 * cos(crossWave));
                float crest = cos(swell);
                half glint = smoothstep(.94 - .6 * fwidth(crest), .995, crest) *
                    smoothstep(.44, .97, cos(crossWave)) * (.061 + .021 * depth);
                color = lerp(color, _Foam.rgb, foam * .54 + glint);
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                color *= lerp(.63, 1, sun.shadowAttenuation);
                return half4(lerp(_Deep.rgb * .64, color, input.top), 1);
            }
            ENDHLSL
        }
    }
}
