// 무협 캐릭터용 툰 셰이더 (URP 17.0.4 / Unity 6000.0)
// ⚠ 설계 근거는 docs/concepts/character-animation-pipeline.md §2-3 — 2D Renderer 는 3D 메시를
//    조명하지 않으므로, 이 셰이더는 **Universal Renderer(3D)** 로 그려지는 카메라에서만 의미가 있다.
// 패스 2개:
//   1) Outline — 역법선 외곽선(inverted hull). 앞면을 잘라내고 정점을 법선 방향으로 밀어
//      뒷면만 남긴다. 폭을 클립공간 w 로 곱해 **거리와 무관한 화면 두께**를 낸다.
//   2) ForwardLit — NdotL 을 밴드로 계단화한 램프 + 림라이트. 밴드 수가 "셀 룩"의 핵심이다.
Shader "Jianghu/Toon"
{
    Properties
    {
        _BaseMap        ("Base Map", 2D) = "white" {}
        _BaseColor      ("Base Color", Color) = (1,1,1,1)

        [Header(Toon Ramp)]
        _Bands          ("Shade Bands", Range(2,6)) = 3
        _RampSmooth     ("Band Softness", Range(0.001,0.25)) = 0.03
        _ShadowTint     ("Shadow Tint", Color) = (0.47,0.52,0.66,1)
        _ShadowStrength ("Shadow Strength", Range(0,1)) = 0.45
        _AmbientLift    ("Ambient Lift", Range(0,1)) = 0.30

        [Header(Rim)]
        _RimColor       ("Rim Color", Color) = (0.85,0.92,1,1)
        _RimPower       ("Rim Power", Range(0.5,12)) = 4
        _RimStrength    ("Rim Strength", Range(0,1)) = 0.25

        [Header(Specular)]
        _SpecColor2     ("Spec Color", Color) = (1,1,1,1)
        _SpecGloss      ("Spec Sharpness", Range(8,256)) = 48
        _SpecStrength   ("Spec Strength", Range(0,1)) = 0.12

        [Header(Outline)]
        _OutlineColor   ("Outline Color", Color) = (0.11,0.10,0.13,1)
        _OutlineWidth   ("Outline Width (px)", Range(0,8)) = 1.6
        _OutlineTintBase("Outline Tints From Base", Range(0,1)) = 0.35
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        // ---------------------------------------------------------------- 1) 외곽선
        Pass
        {
            Name "Outline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ DOTS_INSTANCING_ON
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float  _Bands, _RampSmooth;
                float4 _ShadowTint;
                float  _ShadowStrength, _AmbientLift;
                float4 _RimColor;
                float  _RimPower, _RimStrength;
                float4 _SpecColor2;
                float  _SpecGloss, _SpecStrength;
                float4 _OutlineColor;
                float  _OutlineWidth, _OutlineTintBase;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings   { float4 positionCS : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert (Attributes IN)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 nWS   = TransformObjectToWorldNormal(IN.normalOS);
                float4 posCS = TransformWorldToHClip(posWS);
                float3 nCS   = TransformWorldToHClipDir(nWS);

                // 화면 픽셀 기준 두께: w 를 곱해 원근 축소를 상쇄한다
                float2 off = normalize(nCS.xy) * (_OutlineWidth * 2.0 / _ScreenParams.y) * posCS.w;
                posCS.xy += off;
                o.positionCS = posCS;
                return o;
            }

            half4 frag (Varyings IN) : SV_Target { return _OutlineColor; }
            ENDHLSL
        }

        // ---------------------------------------------------------------- 2) 툰 조명
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float  _Bands, _RampSmooth;
                float4 _ShadowTint;
                float  _ShadowStrength, _AmbientLift;
                float4 _RimColor;
                float  _RimPower, _RimStrength;
                float4 _SpecColor2;
                float  _SpecGloss, _SpecStrength;
                float4 _OutlineColor;
                float  _OutlineWidth, _OutlineTintBase;
            CBUFFER_END

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            struct Attributes {
                float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings {
                float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1; float3 positionWS : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert (Attributes IN)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                o.positionWS = posWS;
                o.positionCS = TransformWorldToHClip(posWS);
                o.normalWS   = normalize(TransformObjectToWorldNormal(IN.normalOS));
                o.uv         = TRANSFORM_TEX(IN.uv, _BaseMap);
                return o;
            }

            // NdotL 을 _Bands 단계로 계단화한다. 경계만 smoothstep 으로 살짝 풀어
            // 계단이 톱니로 보이지 않게 한다.
            float ToonRamp(float ndl, float bands, float soft)
            {
                float b = max(2.0, floor(bands));
                float x = saturate(ndl) * b;
                float i = floor(x);
                float f = frac(x);
                float e = smoothstep(0.5 - soft * b, 0.5 + soft * b, f);
                return (i + e) / b;
            }

            half4 frag (Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                half4 baseTex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;
                float3 albedo = baseTex.rgb;

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light main = GetMainLight(shadowCoord);
                float3 L = normalize(main.direction);

                float ndl   = dot(N, L) * 0.5 + 0.5;                  // half-lambert: 뒤쪽이 새까맣지 않다
                float ramp  = ToonRamp(ndl, _Bands, _RampSmooth);
                float shade = lerp(1.0, ramp, _ShadowStrength) * lerp(0.6, 1.0, main.shadowAttenuation);
                shade = saturate(shade + _AmbientLift * (1.0 - shade));

                float3 shadowed = albedo * _ShadowTint.rgb;
                float3 col = lerp(shadowed, albedo, shade) * main.color;

                // 환경광 — SH 를 그대로 더하면 밴드가 뭉개지므로 약하게만
                col += albedo * SampleSH(N) * 0.35;

                // 스페큘러도 계단화한다 (셀 하이라이트)
                float3 H = normalize(L + V);
                float spec = pow(saturate(dot(N, H)), _SpecGloss);
                spec = smoothstep(0.35, 0.45, spec) * _SpecStrength;
                col += spec * _SpecColor2.rgb * main.color;

                // 림라이트 — 실루엣을 배경에서 떼어 놓는다
                float rim = pow(1.0 - saturate(dot(N, V)), _RimPower);
                rim *= saturate(dot(N, L) * 0.5 + 0.5);               // 빛 받는 쪽만
                col += rim * _RimStrength * _RimColor.rgb;

                return half4(col, 1.0);
            }
            ENDHLSL
        }

        // 그림자 투사 — 없으면 캐릭터가 바닥에 그림자를 못 떨군다
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            // ⚠ Shadows.hlsl 만 넣으면 D3D 에서 'LerpWhiteTo' 미선언으로 깨진다 (2026-12-20 실측).
            //   그 함수는 CommonMaterial.hlsl 에 있고, Lighting.hlsl 이 의존성을 전부 끌어온다.
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float  _Bands, _RampSmooth;
                float4 _ShadowTint;
                float  _ShadowStrength, _AmbientLift;
                float4 _RimColor;
                float  _RimPower, _RimStrength;
                float4 _SpecColor2;
                float  _SpecGloss, _SpecStrength;
                float4 _OutlineColor;
                float  _OutlineWidth, _OutlineTintBase;
            CBUFFER_END

            float3 _LightDirection;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings   { float4 positionCS : SV_POSITION; };

            Varyings ShadowPassVertex (Attributes IN)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(IN);
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 nWS   = TransformObjectToWorldNormal(IN.normalOS);
                float4 cs    = TransformWorldToHClip(ApplyShadowBias(posWS, nWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = cs;
                return o;
            }
            half4 ShadowPassFragment (Varyings IN) : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
