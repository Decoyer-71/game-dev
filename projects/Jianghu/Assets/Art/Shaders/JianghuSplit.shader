// 큰 타격의 순간 화면의 빛깔이 좌우로 갈라진다. WorldStage.Split 이 세기를 준다(0 이면 그대로 지나간다).
Shader "Jianghu/Split"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off
        Pass
        {
            Name "Split"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _JianghuSplit;       // 화면 너비의 몇 배나 벌어지는가

            float4 At(float2 uv) { return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv); }

            float4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float4 here = At(uv);
                if (_JianghuSplit <= 0.00001) return here;
                // 가운데보다 가장자리가 더 벌어진다. 도트 칸을 넘나들지 않게 칸 단위로 민다.
                float wide = _JianghuSplit * (0.55 + abs(uv.x - 0.5));
                float2 step = float2(max(1.0, round(wide / _BlitTexture_TexelSize.x)) * _BlitTexture_TexelSize.x, 0);
                return float4(At(uv - step).r, here.g, At(uv + step).b, here.a);
            }
            ENDHLSL
        }
    }
}
