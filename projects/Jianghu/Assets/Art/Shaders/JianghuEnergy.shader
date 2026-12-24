// 터져 나오는 기운의 구름. 그림 없이 그린다 — 흰 심지를 짙은 빛깔이 감싸고, 삭으며 조각난다. 도트 칸과 네 단의 빛으로 끊는다.
Shader "Jianghu/Energy"
{
    Properties
    {
        [HDR] _Tint ("기운의 빛깔", Color) = (1, 0.5, 0.1, 1)
        _Age ("0 터짐 - 1 스러짐", Float) = 0
        _Seed ("모양", Float) = 0
        _Cells ("칸", Float) = 72
        _Rise ("위로 솟는 정도", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #include "JianghuFooting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Age, _Seed, _Cells, _Rise;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = AboveGround(TransformObjectToWorld(input.positionOS.xyz));
                output.uv = input.uv;
                return output;
            }

            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }

            float Noise(float2 p)
            {
                float2 cell = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x), lerp(Hash(cell + float2(0, 1)), Hash(cell + float2(1, 1)), f.x), f.y);
            }

            float Billow(float2 p) { return Noise(p) * 0.5 + Noise(p * 2.1 + 7.3) * 0.3 + Noise(p * 4.3 + 19.1) * 0.2; }

            float4 Frag(Varyings input) : SV_Target
            {
                float2 uv = (floor(input.uv * _Cells) + 0.5) / _Cells * 2 - 1;
                float grown = 1 - pow(1 - saturate(_Age * 2.6), 3);
                float2 from = float2(uv.x, lerp(uv.y, (uv.y + 1) * 0.5, _Rise));
                float far = length(from * float2(lerp(1, 1.7, _Rise), 1));
                float2 way = uv / max(0.001, length(uv));
                // 불길은 바깥으로(솟을 때는 위로) 밀려 나간다.
                float2 flow = lerp(way * _Age * 1.6, float2(0, _Age * 2.6), _Rise);
                float rough = Billow(uv * 2.6 - flow * 2 + _Seed);
                float thick = 1 - far / max(0.05, grown * 0.86) + (rough - 0.5) * 1.5 - _Age * _Age * 1.5;
                float edge = 1 - smoothstep(0.86, 1, max(abs(uv.x), abs(uv.y)));       // 네모난 판의 끝이 드러나지 않게
                thick *= edge;
                clip(thick - 0.02);
                float heat = thick * (1.25 - _Age * 0.9);
                float3 hue = heat > 0.72 ? lerp(_Tint.rgb, 1, 0.8) * 2.0 : heat > 0.44 ? lerp(_Tint.rgb, 1, 0.22) * 1.5 : heat > 0.18 ? _Tint.rgb * 1.05 : _Tint.rgb * 0.42;
                return float4(hue, heat > 0.16 ? 0.94 : 0.6);
            }
            ENDHLSL
        }
    }
}
