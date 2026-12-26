// 도트 무대의 빛 — URP Lit 의 재질 값을 그대로 받되, 빛을 부드럽게 번지게 하지 않고 단으로 나눈다.
// 등불의 웅덩이 · 그늘의 가장자리 · 몸의 굴곡이 모두 계단처럼 끊긴다.
// _SNAP_ON 이면 물건의 밑자리를 화면 칸에 맞춘다. 카메라가 움직여도 도트가 자글거리지 않는다.
Shader "Jianghu/Dot"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (1,1,1,1)
        _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.5
        _BumpScale("Scale", Float) = 1.0
        _BumpMap("Normal Map", 2D) = "bump" {}
        [HDR] _EmissionColor("Emission", Color) = (0,0,0)
        _EmissionMap("Emission Map", 2D) = "white" {}
        [Toggle(_SNAP_ON)] _Snap("Snap", Float) = 0.0
        [Toggle(_ROUND_ON)] _Round("Round", Float) = 0.0      // 켠 재질은 _DotRound 가 1 일 때(절초) 계단진 도트의 모서리를 빗금으로 깎아 매끈하게 그린다
        _ClearCoatMask("Opens for the hero", Float) = 0.0      // 1 이면 주인공 앞을 가릴 때 그 둘레가 성기게 뚫린다. URP 의 안 쓰는 칸을 빌린다(묶음 그리기를 깨지 않게)
        [HideInInspector] _Smoothness("Smoothness", Float) = 0.0
        [HideInInspector] _Metallic("Metallic", Float) = 0.0
        [HideInInspector] _Surface("__surface", Float) = 0.0
        [HideInInspector] _Blend("__blend", Float) = 0.0
        [HideInInspector] _Cull("__cull", Float) = 2.0
        [HideInInspector] _AlphaClip("__clip", Float) = 0.0
        [HideInInspector] _SrcBlend("__src", Float) = 1.0
        [HideInInspector] _DstBlend("__dst", Float) = 0.0
        [HideInInspector] _ZWrite("__zw", Float) = 1.0
    }

    HLSLINCLUDE
    // 물건의 밑자리가 떨어지는 화면 칸으로 몸 전체를 옮긴다. 옮기는 거리는 반 칸을 넘지 않는다.
    #define SNAP_TO_CELL(clip) \
        { \
            float4 root = mul(UNITY_MATRIX_VP, float4(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23, 1.0)); \
            if (root.w > 0.0) \
            { \
                float2 cells = (root.xy / root.w * 0.5 + 0.5) * _ScaledScreenParams.xy; \
                clip.xy += (round(cells) - cells) / _ScaledScreenParams.xy * 2.0 * clip.w; \
            } \
        }

    // 주인공의 가슴(xyz, 세계) · 구멍의 크기(w, 화면 높이에 대한 비). w 가 0 이면 뚫지 않는다.
    float4 _DotHole;

    // 주인공보다 가까운 것을 그 둘레에서 격자로 솎아 낸다. 눈앞에 바짝 붙은 것일수록 넓게 걷는다.
    #define OPEN_FOR_HERO(at) \
        { \
            float4 hero = mul(UNITY_MATRIX_VP, float4(_DotHole.xyz, 1.0)); \
            float before = hero.w - at.w - 0.35; \
            if (_ClearCoatMask > 0.5 && _DotHole.w > 0.0 && before > 0.0) \
            { \
                float2 off = (at.xy / _ScaledScreenParams.xy - float2(0.5 + 0.5 * hero.x / hero.w, 0.5 - 0.5 * hero.y / hero.w)) * float2(_ScaledScreenParams.x / _ScaledScreenParams.y, 1.0); \
                float reach = _DotHole.w * (1.0 + 3.6 * smoothstep(0.16, 0.42, before / hero.w)); \
                uint2 cell = uint2(at.xy) / 2 % 4; \
                const float grid[16] = { 0.03, 0.53, 0.16, 0.66, 0.78, 0.28, 0.91, 0.41, 0.22, 0.72, 0.09, 0.59, 0.97, 0.47, 0.84, 0.34 }; \
                clip(smoothstep(reach * 0.62, reach, length(off)) - grid[cell.y * 4 + cell.x]); \
            } \
        }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend][_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DotVertex
            #pragma fragment DotFragment
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_vertex _SNAP_ON
            #pragma shader_feature_local_fragment _ROUND_ON
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local_fragment _SURFACE_TYPE_TRANSPARENT
            #pragma shader_feature_local_fragment _EMISSION
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            #define SHADE_STEPS 6.0
            #define SHADOW_STEPS 3.0
            #define LAMP_STEPS 6.0

            Varyings DotVertex(Attributes input)
            {
                Varyings output = LitPassVertex(input);
                #if defined(_SNAP_ON)
                SNAP_TO_CELL(output.positionCS)
                #endif
                return output;
            }

            // 나뭇잎 사이로 드는 볕. 해의 방향을 따라 땅의 한 점으로 내려 읽으므로 땅과 벽과 사람의 얼룩이 이어진다. 1m 에 32칸이다.
            TEXTURE2D(_DappleMap);
            float _Dapple;

            half Dappled(float3 at, float3 toSun)
            {
                if (_Dapple <= 0.0) return 1.0h;
                float2 down = at.xz - toSun.xz * (at.y / max(toSun.y, 0.25));
                float2 sway = float2(sin(_Time.y * 0.7 + down.y * 0.35), sin(_Time.y * 0.53 + down.x * 0.3)) * 0.09;
                return 1.0h - _Dapple * (1.0h - SAMPLE_TEXTURE2D_LOD(_DappleMap, sampler_PointRepeat, (down + sway) / 16.0, 0).r);
            }

            half Stair(half value, half steps) { return round(value * steps) / steps; }

            #if defined(_ROUND_ON)
            float _DotRound;

            // 저장된 그림은 도트 하나가 두 점이다. 도트의 자리로 읽는다.
            half4 DotAt(int2 at, int2 size)
            {
                half4 c = LOAD_TEXTURE2D(_BaseMap, clamp(at, 0, size - 1) * 2);
                c.rgb *= c.a;
                return c;
            }

            half Alike(half4 a, half4 b) { return step(dot(abs(a - b), half4(1, 1, 1, 1.5)), 0.17h); }

            // 모서리를 낀 두 이웃이 같고 나와 다르면, 그 귀퉁이를 이웃의 색으로 비스듬히 깎는다.
            half4 Rounded(float2 uv)
            {
                uint w, h;
                _BaseMap.GetDimensions(w, h);
                int2 size = int2(w, h) / 2;
                float2 p = uv * size, f = frac(p);
                int2 cell = int2(floor(p)), side = int2(f.x > 0.5 ? 1 : -1, f.y > 0.5 ? 1 : -1);
                float2 d = abs(f - 0.5) * 2.0;
                half4 me = DotAt(cell, size), across = DotAt(cell + int2(side.x, 0), size), over = DotAt(cell + int2(0, side.y), size);
                half4 back = DotAt(cell - int2(side.x, 0), size), under = DotAt(cell - int2(0, side.y), size);
                half cutting = Alike(across, over) * (1 - Alike(me, across)) * (1 - Alike(across, back) * Alike(over, under));
                // 완만한 비탈은 귀퉁이를 길게 깎는다
                half4 a2 = DotAt(cell + int2(side.x, -side.y), size), o2 = DotAt(cell + int2(-side.x, side.y), size);
                half longX = Alike(over, o2) * (1 - Alike(across, a2)), longY = Alike(across, a2) * (1 - Alike(over, o2));
                float along = d.x * lerp(1.0, 0.5, longX) + d.y * lerp(1.0, 0.5, longY), from = lerp(1.0, 0.75, max(longX, longY));
                float soft = max(fwidth(p.x) + fwidth(p.y), 0.02);
                half4 c = lerp(me, over, cutting * smoothstep(from - soft, from + soft, along));
                c.rgb /= max(c.a, 0.001h);
                return c;
            }
            #endif

            half4 DotFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                OPEN_FOR_HERO(input.positionCS)
                SurfaceData surface;
                #if defined(_ROUND_ON)
                if (_DotRound > 0.5)
                {
                    half4 dotted = Rounded(input.uv);
                    surface = (SurfaceData)0;
                    surface.alpha = Alpha(dotted.a, _BaseColor, _Cutoff);
                    surface.albedo = dotted.rgb * _BaseColor.rgb;
                    surface.emission = dotted.rgb * _EmissionColor.rgb;
                    surface.normalTS = SampleNormal(input.uv, TEXTURE2D_ARGS(_BumpMap, sampler_BumpMap), _BumpScale);
                    surface.occlusion = 1;
                }
                else
                #endif
                InitializeStandardLitSurfaceData(input.uv, surface);
                InputData at;
                InitializeInputData(input, surface.normalTS, at);

                // 해 — 평평한 면의 밝기는 그대로 두고, 굴곡이 더하고 빼는 몫과 그늘만 단으로 나눈다. 고을의 밝기가 바뀌지 않는다.
                Light sun = GetMainLight(at.shadowCoord, at.positionWS, half4(1, 1, 1, 1));
                half flatLit = saturate(dot(normalize(input.normalWS), sun.direction));
                half lit = saturate(flatLit + Stair(saturate(dot(at.normalWS, sun.direction)) - flatLit, SHADE_STEPS));
                half3 light = sun.color * (lit * sun.distanceAttenuation * Stair(sun.shadowAttenuation, SHADOW_STEPS) * Dappled(at.positionWS, sun.direction));

                // 등불 — 다 더한 뒤에 나눈다. 따로 나누면 겹친 자리에 금이 여럿 간다.
                half3 lamps = 0;
                #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
                InputData inputData = at;       // LIGHT_LOOP_BEGIN 이 이 이름을 찾는다
                #if USE_FORWARD_PLUS
                for (uint i = 0; i < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); i++)
                {
                    Light other = GetAdditionalLight(i, at.positionWS, half4(1, 1, 1, 1));
                    light += other.color * (other.distanceAttenuation * saturate(dot(at.normalWS, other.direction)));
                }
                #endif
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light lamp = GetAdditionalLight(lightIndex, at.positionWS, half4(1, 1, 1, 1));
                    lamps += lamp.color * (lamp.distanceAttenuation * lamp.shadowAttenuation * saturate(dot(at.normalWS, lamp.direction)));
                LIGHT_LOOP_END
                #endif
                half peak = max(lamps.r, max(lamps.g, lamps.b));
                if (peak > 0.0001h)
                {
                    half stair = Stair(sqrt(peak), LAMP_STEPS);     // 어두운 쪽을 촘촘히 나눈다. 눈이 그쪽에 밝다
                    lamps *= stair * stair / peak;
                }

                half3 color = surface.albedo * (light + lamps + SampleSH(at.normalWS)) + surface.emission;
                color = MixFog(color, at.fogCoord);
                #if defined(_SURFACE_TYPE_TRANSPARENT)
                return half4(color, surface.alpha);
                #else
                return half4(color, 1);
                #endif
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DotDepthVertex
            #pragma fragment DotDepthFragment
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local_vertex _SNAP_ON
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"

            Varyings DotDepthVertex(Attributes input)
            {
                Varyings output = DepthOnlyVertex(input);
                #if defined(_SNAP_ON)
                SNAP_TO_CELL(output.positionCS)
                #endif
                return output;
            }

            half DotDepthFragment(Varyings input) : SV_TARGET
            {
                OPEN_FOR_HERO(input.positionCS)
                return DepthOnlyFragment(input);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
