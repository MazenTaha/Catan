Shader "Catnight/Coastal Water"
{
    Properties
    {
        _Shallow("Shallows", Color) = (.18,.68,.59,1)
        _Deep("Open water", Color) = (.055,.31,.46,1)
        _Horizon("Sea haze", Color) = (.67,.79,.81,1)
        _Sun("Sun direction", Vector) = (.5,.65,.5,0)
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
            half4 _Shallow, _Deep, _Horizon;
            float4 _Sun;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; };
            Varyings Vert(float4 vertex : POSITION)
            {
                Varyings output;
                output.world = TransformObjectToWorld(vertex.xyz);
                output.position = TransformWorldToHClip(output.world);
                return output;
            }
            float ShoreDistance(float2 p)
            {
                float south = p.y + 24 - 2.8 * sin(p.x * .09) - 1.1 * sin(p.x * .27);
                float side = 68 - abs(p.x - 7) + 4 * sin(p.y * .17);
                float north = 68 - p.y + 4 * sin(p.x * .12);
                return min(south, min(side, north));
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.world.xz;
                float t = _Time.y;
                float coast = ShoreDistance(p);
                float distance = length(_WorldSpaceCameraPos - input.world);
                float a = dot(p,float2(.70,1.6)) - t * 1.55 + sin(p.x * .24 + p.y * .08) * 1.8;
                float b = dot(p,float2(-1.8,.55)) + t * 1.09 + sin(p.y * .33) * 1.25;
                float c = dot(p,float2(2.7,2.3)) - t * 1.4;
                half detail = 1 - smoothstep(32,120,distance);
                float2 chop = float2(.065,.115) * cos(a) + detail * (float2(-.074,.052) * cos(b) + float2(.035,.025) * cos(c));
                float3 normal = normalize(float3(chop.x, 1, chop.y));
                float3 view = normalize(_WorldSpaceCameraPos - input.world);
                half fresnel = pow(1 - saturate(dot(view, normal)), 4);
                half3 color = lerp(_Shallow.rgb, _Deep.rgb, smoothstep(.1,19,-coast));
                color *= .96 + detail * (sin(a) * .037 + sin(b) * .025);
                color = lerp(color, _Horizon.rgb * .83, fresnel * .45);
                half sun = pow(saturate(dot(normal, normalize(view + _Sun.xyz))), 116);
                color += half3(1,.78,.42) * (sun * .32 * detail);
                float breakers = .46 + .28 * sin(t * 1.15 + p.x * .32) + sin(b) * .23;
                half wash = 1 - smoothstep(.0,.54,abs(coast - breakers));
                wash *= (.70 + .20*sin(c) + .10*cos(a + b)) * (1 - smoothstep(65,155,distance));
                color = lerp(color, half3(.78,.90,.84), wash * .76);
                color = lerp(color, _Horizon.rgb, smoothstep(140,550,distance));
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
