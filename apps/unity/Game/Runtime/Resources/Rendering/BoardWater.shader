Shader "Catnight/Board Water"
{
    Properties
    {
        _Shallows("Shallows", Color) = (0.10, 0.50, 0.48, 1)
        _Deep("Deep water", Color) = (0.015, 0.12, 0.23, 1)
        _Foam("Ripples", Color) = (0.40, 0.68, 0.66, 1)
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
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
                float wave = sin(dot(p, float2(1.8, 3.2)) - time * 1.2 + sin(p.x * 2.1 + time * .4));
                float crossing = sin(dot(p, float2(-3.5, 1.1)) + time * .7);
                float depth = smoothstep(.26, .49, length(input.positionOS.xz));
                half3 base = lerp(_Shallows.rgb, _Deep.rgb, depth);
                half glint = smoothstep(.92, .995, wave) * smoothstep(-.10, .93, crossing) * (.13 + depth * .10);
                return half4(lerp(_Deep.rgb * .64, lerp(base, _Foam.rgb, glint), input.top), 1);
            }
            ENDHLSL
        }
    }
}
