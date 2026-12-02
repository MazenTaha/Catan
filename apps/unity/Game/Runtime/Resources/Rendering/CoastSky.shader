Shader "Catnight/Coastal Sky"
{
    Properties
    {
        _Sun("Sun direction", Vector) = (.5,.65,.5,0)
        _Zenith("Zenith", Color) = (.21,.51,.75,1)
        _Horizon("Horizon", Color) = (.66,.79,.81,1)
        _Cloud("Cloud", Color) = (.98,.84,.69,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Sun;
            half4 _Zenith, _Horizon, _Cloud;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float3 direction : TEXCOORD0; };
            Varyings Vert(float4 vertex : POSITION)
            {
                Varyings output;
                output.position = TransformObjectToHClip(vertex.xyz);
                output.direction = vertex.xyz;
                return output;
            }
            float Hash(float2 p)
            {
                float3 a = frac(float3(p.xyx) * .1031);
                a += dot(a, a.yzx + 33.33);
                return frac((a.x + a.y) * a.z);
            }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i+float2(1,0)), f.x),
                            lerp(Hash(i+float2(0,1)), Hash(i+1), f.x), f.y);
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float3 ray = normalize(input.direction);
                half glow = pow(saturate(dot(ray, normalize(_Sun.xyz))), 9);
                half3 sky = lerp(_Horizon.rgb, _Zenith.rgb, pow(saturate(ray.y), .55));
                sky = lerp(sky, _Cloud.rgb, glow * .47);
                float2 p = ray.xz / max(ray.y + .37, .21) * 5.5 + float2(.8,2.3) + _Time.y * float2(.010,.004);
                float cover = Noise(p) * .54 + Noise(p * 2.1) * .26 + Noise(p * 4.3) * .14 + Noise(p * 8.8) * .06;
                half cloud = smoothstep(.49,.74,cover) * smoothstep(.01,.25,ray.y);
                half3 lit = lerp(half3(.58,.63,.69), _Cloud.rgb, smoothstep(.56,.74,cover) * .82 + .12);
                return half4(lerp(sky, lit, cloud * .86), 1);
            }
            ENDHLSL
        }
    }
}
