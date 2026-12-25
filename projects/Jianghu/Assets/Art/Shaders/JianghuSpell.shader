// 카메라를 보고 선 이펙트 한 장. 도트 그림은 알파로 자르고(One Zero), 빛 그림은 뒤에 더한다(One One).
Shader "Jianghu/Spell"
{
    Properties
    {
        _BaseMap ("그림", 2D) = "white" {}
        _BaseColor ("빛깔", Vector) = (1, 1, 1, 1)
        _Cutoff ("자르는 알파", Float) = 0.35
        _SrcBlend ("Src", Float) = 1
        _DstBlend ("Dst", Float) = 0
        _ZWrite ("ZWrite", Float) = 1
        _Footed ("땅 위로 당긴다. 화면을 다 덮는 배경판은 끈다", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "JianghuFooting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _BaseColor;
            float _Cutoff, _SrcBlend, _DstBlend, _ZWrite, _Footed;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
        struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
        Varyings Vert(Attributes input)
        {
            Varyings output;
            float3 world = TransformObjectToWorld(input.positionOS.xyz);
            output.positionCS = _Footed > 0.5 ? AboveGround(world) : TransformWorldToHClip(world);
            output.uv = input.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
            return output;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings input) : SV_Target
            {
                half4 dot = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                clip(dot.a - _Cutoff);
                return half4(dot.rgb * _BaseColor.rgb, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half Frag(Varyings input) : SV_Target
            {
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a - _Cutoff);
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
}
