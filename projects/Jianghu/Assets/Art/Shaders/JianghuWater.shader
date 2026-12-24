// 물 — 두 겹으로 흐르는 납작한 결, 하늘빛, 둘레의 비침, 해와 등불의 반짝임, 물가의 거품 띠, 빗방울의 동심원.
// 하늘빛 · 해 · 안개는 모두 무대의 빛에서 받는다. 때와 날씨가 바뀌면 물빛도 따라 바뀐다.
// 화면이 540줄 도트라 결 하나를 가로 9칸 · 세로 3칸 안팎으로 잡고, 밝기는 단으로 나눈다. 더 잘게 하면 자글거린다.
Shader "Jianghu/Water"
{
    Properties
    {
        _Ground("Ground (alpha 0 = water)", 2D) = "black" {}
        _Lay("Shore, things, flow", 2D) = "white" {}
        _Area("Left, near, wide, deep", Vector) = (0,0,1,1)
        _Deep("Deep", Color) = (0.018, 0.115, 0.165, 1)
        _Shallow("Shallow", Color) = (0.085, 0.36, 0.38, 1)
        _Radius("Basin radius (0 = field)", Float) = 0
        _Rain("Rain", Float) = 0
        _Picture("Painted backdrop", 2D) = "black" {}
        _Horizon("Horizon in the picture", Float) = 0.3
        _Moon("Light in the picture (x, power, boats)", Vector) = (0.5, 1, 0, 0)
        _Tint("Brightness of the picture", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-50" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Water"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local_fragment _ _FALL_ON _PAINTED_ON
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            TEXTURE2D(_Ground);  SAMPLER(sampler_point_clamp);
            TEXTURE2D(_Lay);     SAMPLER(sampler_linear_clamp);
            TEXTURE2D(_Picture);
            CBUFFER_START(UnityPerMaterial)
            float4 _Area, _Deep, _Shallow, _Moon, _Tint;
            float _Radius, _Rain, _Horizon;
            CBUFFER_END

            struct Point { float4 at : POSITION; float2 uv : TEXCOORD0; };
            struct Span { float4 clip : SV_POSITION; float3 world : TEXCOORD0; float2 uv : TEXCOORD1; float fog : TEXCOORD2; };

            Span Vert(Point v)
            {
                Span o;
                o.world = TransformObjectToWorld(v.at.xyz);
                o.clip = TransformWorldToHClip(o.world);
                o.uv = v.uv;
                o.fog = ComputeFogFactor(o.clip.z);
                return o;
            }

            // ─────────────── 잡음 ───────────────

            float Hash(float2 p) { float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1.0), f.x), f.y);
            }

            float Square(float value) { return value * value; }
            float Stair(float value, float steps) { return round(value * steps) / steps; }

            // 물결의 높이. 옆으로 길고 앞뒤로 납작하다. 큰 결과 잔결이 서로 조금 다른 빠르기로 흐른다.
            float Swell(float2 p, float2 run, float t)
            {
                float a = Noise((p - run * t) * float2(2.1, 7.0)), b = Noise((p - run * t * 1.55 + float2(t * 0.05, 7.3)) * float2(4.4, 12.0));
                return a * 0.55 + b * 0.45;
            }

            // 자리마다 흐르는 쪽이 다르면 무늬가 끝없이 늘어난다. 두 벌을 번갈아 되감아 늘어나기 전에 바꾼다.
            float Surface(float2 p, float2 run, float t)
            {
                const float turn = 3.2;
                float s = t / turn + Noise(p * 0.35) * 0.22, first = frac(s), second = frac(s + 0.5);
                float a = Swell(p + floor(s) * 3.7, run, (first - 0.5) * turn), b = Swell(p + 19.1 + floor(s + 0.5) * 5.3, run, (second - 0.5) * turn);
                float mix = abs(first * 2.0 - 1.0);
                return (lerp(a, b, mix) - 0.5) / sqrt(mix * mix + (1.0 - mix) * (1.0 - mix)) * 0.86 + 0.5;     // 겹치는 동안에도 결이 옅어지지 않게
            }

            // 떨어진 빗방울 하나가 번지는 동그라미
            float Drops(float2 p, float t)
            {
                float2 cell = floor(p);
                float ring = 0;
                float when = t * 1.1 + Hash(cell) * 7.0, age = frac(when);
                float2 spot = cell + 0.25 + 0.5 * float2(Hash(cell + floor(when)), Hash(cell + floor(when) + 9.7));
                float far = length(p - spot) - age * 0.42;
                ring = smoothstep(0.075, 0.03, abs(far)) * (1.0 - age) * step(0.52, Hash(cell + floor(when) * 1.3 + 6.0));
                return ring;
            }

            // 켜졌다 꺼지는 빛 알갱이. 칸마다 하나씩, 제 박자로 반짝인다.
            float Glint(float2 p, float t, float share)
            {
                float2 cell = floor(p), f = frac(p);
                float h = Hash(cell + 3.1), when = t * (0.55 + h * 0.8) + h * 31.0, beat = floor(when);
                float2 spot = 0.25 + 0.5 * float2(Hash(cell + beat), Hash(cell - beat * 1.7));
                float2 off = abs(f - spot);
                float on = step(1.0 - share, Hash(cell + beat * 0.37 + 5.0)), pulse = sin(frac(when) * PI);
                float wide = Hash(cell + beat + 2.2) > 0.72 ? 0.17 : 0.075;                  // 거의 다 점이고 가끔 길게 번진다
                return on * pulse * pulse * step(off.x, wide) * step(off.y, 0.15);
            }

            // ─────────────── 비침 ───────────────

            float EyeAt(float2 uv) { return LinearEyeDepth(SAMPLE_TEXTURE2D_X_LOD(_CameraDepthTexture, sampler_point_clamp, uv, 0).r, _ZBufferParams); }
            half3 SeenAt(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_CameraOpaqueTexture, sampler_linear_clamp, uv, 0).rgb; }

            float2 Screen(float3 world, out float eye)
            {
                float4 c = mul(UNITY_MATRIX_VP, float4(world, 1.0));
                eye = c.w;
                return float2(0.5 + 0.5 * c.x / c.w, 0.5 - 0.5 * c.y / c.w);
            }

            // 물 위에 선 것들이 비친다. 화면에 이미 그려진 것을 되짚어 찾으므로 값이 싸다.
            float4 Mirror(float3 world, float3 way)
            {
                float4 found = 0;
                const int steps = 26;
                float before = 0.0;
                for (int i = 0; i < steps; i++)
                {
                    float reach = 6.5 * pow((i + 0.5) / steps, 1.5) + 0.04, eye;
                    float2 at = Screen(world + way * reach, eye);
                    if (at.y < 0.0 || at.y > 1.0 || at.x < 0.0 || at.x > 1.0) break;
                    float behind = eye - EyeAt(at);
                    if (behind > 0.0 && behind < 0.35 + (reach - before) * 1.2)
                    {
                        float2 edge = smoothstep(0.0, 0.07, min(at, 1.0 - at));
                        found = float4(SeenAt(at), edge.x * edge.y * saturate(1.25 - reach / 6.5));
                        break;
                    }
                    before = reach;
                }
                return found;
            }

            #if defined(_PAINTED_ON)
            // ─────────────── 그림 속의 먼 물 ───────────────
            half4 Frag(Span i) : SV_Target
            {
                clip(_Horizon - i.uv.y);
                float t = _Time.y, down = saturate((_Horizon - i.uv.y) / _Horizon);
                float u = abs(i.uv.x); u = u > 1.0 ? 2.0 - u : u;                        // 뒷그림은 양옆으로 뒤집어 이어 붙인다
                half4 own = SAMPLE_TEXTURE2D(_Picture, sampler_point_clamp, float2(u, i.uv.y));
                if (_Moon.z > 0.5) clip(own.b - own.r * 1.05 + 0.02);                  // 물 위의 배는 푸르지 않다
                float far = 1.0 / (down + 0.07);                                       // 수평선으로 갈수록 결이 잘아진다
                float2 p = float2((i.uv.x - 0.5) * 34.0 * lerp(1.0, far * 0.22, 0.45), far * 5.0);
                float swell = Surface(p * float2(0.12, 0.60), float2(1.6, 0.0), t), slope = swell - 0.5;
                float2 mirrored = float2(u + slope * 0.022 * (0.3 + down), _Horizon + (_Horizon - i.uv.y) * 1.15 + slope * 0.03 * (0.2 + down));
                half3 sky = SAMPLE_TEXTURE2D_LOD(_Picture, sampler_linear_clamp, mirrored, 1.5).rgb;
                // 그려진 물빛을 바탕에 두고 하늘과 산은 셋에 하나만 얹는다. 다 비추면 물이 아니라 안개로 보인다
                half3 hue = SAMPLE_TEXTURE2D_LOD(_Picture, sampler_linear_clamp, float2(0.5, _Horizon * 0.4), 5.0).rgb;
                half3 body = lerp(hue * (1.0 - 0.35 * down), sky, 0.30 * (1.0 - 0.6 * down));
                body *= 0.80 + 0.40 * Stair(saturate((swell - 0.5) * 1.7 + 0.5), 4.0);
                float road = exp(-Square((u - _Moon.x) / (0.030 + 0.075 * down)));
                float spark = Glint(float2(i.uv.x * 74.0, down * 17.0), t, 0.05 + 0.45 * road * _Moon.y) * (1.0 - down * 0.3);
                half3 shine = lerp(sky * 1.3, half3(1.0, 0.92, 0.74), 0.5);
                body += shine * (road * _Moon.y * 0.16 * step(0.54, swell) + spark * (7.0 + 16.0 * road * _Moon.y));     // 뒤는 초점이 흐리다. 드문드문 세게 켜야 흐려져도 알갱이로 남는다
                body += sky * 0.35 * smoothstep(0.05, 0.0, down);
                return half4(MixFog(body * _Tint.rgb, i.fog), 1);
            }

            #elif defined(_FALL_ON)
            // ─────────────── 떨어지는 물 ───────────────
            half4 Frag(Span i) : SV_Target
            {
                float t = _Time.y, side = abs(i.uv.x * 2.0 - 1.0), x = i.uv.x * _Area.z, y = i.uv.y * _Area.w;
                float drop = t * 3.1 + (1.0 - i.uv.y) * 1.2;                            // 아래로 갈수록 빨라진다
                float broad = Noise(float2(x * 2.6, y * 0.42 + drop * 0.42)), fine = Noise(float2(x * 8.5 + 5.0, y * 0.9 + drop));
                float strand = broad * 0.55 + fine * 0.45, ragged = Noise(float2(y * 1.3 + drop, 3.0 + step(0.5, i.uv.x) * 9.0));
                float hold = 1.0 - smoothstep(0.80, 0.98, side + ragged * 0.22);
                clip(hold - 0.35);
                Light sun = GetMainLight();
                half3 light = sun.color * 0.55 + SampleSH(half3(0, 0.4, -0.9));
                float tone = Stair(saturate((strand - 0.22) * 1.6), 5.0);
                half3 color = lerp(_Shallow.rgb * 0.75, half3(0.80, 0.93, 0.98), tone * tone) * light;
                float spray = smoothstep(0.24, 0.0, i.uv.y + (fine - 0.5) * 0.16);
                color = lerp(color, half3(0.92, 0.98, 1.0) * light, Stair(spray, 3.0) * 0.8);
                return half4(MixFog(color, i.fog), saturate(0.70 + tone * 0.4 + spray));
            }

            #else
            // ─────────────── 고이고 흐르는 물 ───────────────
            half4 Frag(Span i) : SV_Target
            {
                float t = _Time.y;
                float2 p = i.world.xz, run;
                float shore, thing;
                if (_Radius > 0.0)
                {
                    shore = (1.0 - length(i.uv * 2.0 - 1.0)) * _Radius;
                    clip(shore);
                    thing = 9.0;
                    run = float2(0.05, 0.02);
                }
                else
                {
                    float2 uv = (p - _Area.xy) / _Area.zw;
                    clip(0.5 - SAMPLE_TEXTURE2D_LOD(_Ground, sampler_point_clamp, uv, 0).a);
                    float4 lay = SAMPLE_TEXTURE2D_LOD(_Lay, sampler_linear_clamp, uv, 0);
                    shore = lay.r * 4.0;
                    thing = lay.g * 2.0;
                    run = (lay.ba - 0.5) * 2.0;
                }

                // 결과 기울기
                float swell = Surface(p, run, t);
                float2 slope = float2(Surface(p + float2(0.07, 0), run, t) - swell, Surface(p + float2(0, 0.03), run, t) - swell);
                float wet = 0;
                if (_Rain > 0.0)
                {
                    wet = max(Drops(p * float2(1.9, 1.9), t), Drops(p * 2.7 + 11.3, t * 1.2 + 0.4)) * _Rain;
                    slope += wet * 0.12;
                }

                float3 look = normalize(i.world - _WorldSpaceCameraPos);
                float3 up = normalize(float3(-slope.x * 0.55, 1.0, -slope.y * 0.40));
                float3 way = reflect(look, up);
                way.y = max(way.y, 0.06);
                float grazing = 1.0 - saturate(-look.y), sheen = saturate(0.08 + 0.95 * pow(grazing, 2.1));

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world), i.world, half4(1, 1, 1, 1));
                half shade = lerp(1.0, Stair(sun.shadowAttenuation, 3.0), 0.55);
                half3 light = sun.color * (saturate(sun.direction.y) * shade) + SampleSH(half3(0, 1, 0));

                light = lerp(light, dot(light, half3(0.3, 0.55, 0.15)).xxx, 0.45);         // 누런 땅의 주황빛을 다 받으면 청록이 검게 죽는다

                // 몸 — 얕은 데는 바닥이 비치고 깊은 데는 가라앉는다
                float depth = saturate(shore / 1.9), tone = Stair(saturate((swell - 0.5) * 2.1 + 0.5), 5.0);
                half3 body = lerp(_Shallow.rgb, _Deep.rgb, Stair(smoothstep(0.0, 1.0, depth + (swell - 0.5) * 0.18), 6.0));
                float2 here = i.clip.xy / _ScaledScreenParams.xy, bent = here + slope * float2(0.022, 0.03);
                if (EyeAt(bent) < i.clip.w - 0.05) bent = here;
                half3 bed = SeenAt(bent) * lerp(half3(0.62, 0.92, 0.92), half3(0.25, 0.5, 0.6), depth);
                half3 color = lerp(body * light, bed, 0.62 * exp(-shore * 2.4));
                color *= 0.50 + 0.98 * tone;

                // 하늘빛이 넓게 비친다. 구름 같은 얼룩이 천천히 지나간다
                // 안개 낀 땅의 하늘은 잿빛이라 그대로 비추면 물이 시멘트가 된다. 밝기만 받고 빛깔은 물의 것을 섞는다
                half3 low = unity_FogColor.rgb * half3(0.66, 0.90, 1.02), high = unity_AmbientSky.rgb * half3(0.80, 1.10, 1.35);
                float gray = 1.0 - saturate((max(low.r, max(low.g, low.b)) - min(low.r, min(low.g, low.b))) * 3.0);
                low = lerp(low, dot(low, half3(0.3, 0.5, 0.2)) * half3(0.42, 0.88, 1.12), 0.80 + 0.08 * gray);      // 노을이 다 덮으면 흙탕물이 된다. 노을은 반짝임이 맡는다
                high = lerp(high, dot(high, half3(0.3, 0.5, 0.2)) * half3(0.42, 0.90, 1.20), 0.50);
                half3 sky = lerp(low, high, saturate(way.y * 1.5));
                float cloud = Noise(p * float2(0.16, 0.30) - run * t * 0.12 + t * 0.018) * 0.65 + Noise(p * float2(0.45, 0.9) - run * t * 0.3) * 0.35;
                float facet = saturate(0.5 + slope.y * 3.2 + (swell - 0.5) * 0.7);
                sheen *= lerp(0.30, 1.15, smoothstep(0.30, 0.72, cloud)) * (0.06 + 1.50 * Stair(facet, 5.0));
                color = lerp(color, sky, saturate(sheen));

                // 노을과 누런 하늘 — 골은 남빛으로 가라앉고, 눈 쪽을 향한 결만 하늘의 붉은빛을 띤다. 고르게 물들이면 흙탕물이 된다
                float warm = saturate((unity_FogColor.r - unity_FogColor.b) * 3.0);
                half3 ember = unity_FogColor.rgb / max(max(unity_FogColor.r, max(unity_FogColor.g, unity_FogColor.b)), 0.01);
                color *= lerp(half3(1, 1, 1), half3(1.05, 1.35, 2.10), warm);
                color += ember * half3(1.0, 0.70, 0.66) * (warm * dot(light, half3(0.33, 0.33, 0.33)) * 0.26 * Stair(smoothstep(0.52, 0.86, facet), 3.0) * lerp(0.25, 1.0, smoothstep(0.32, 0.66, cloud)));

                // 둘레의 것이 흔들리며 비친다
                float4 mirror = Mirror(i.world, normalize(way + float3(slope.x * 0.35, 0, 0)));
                color = lerp(color, mirror.rgb * half3(0.66, 0.82, 0.88), mirror.a * saturate(0.50 + sheen * 0.8) * (0.60 + 0.40 * tone));

                // 해가 부서지는 길 — 해는 등 뒤에 있지만 눈에 보이도록 앞쪽 하늘로 옮겨 비춘다
                float3 from = normalize(float3(sun.direction.x, sun.direction.y * 0.45, abs(sun.direction.z)));
                float road = pow(saturate(dot(normalize(way + float3(0, -0.02, 0)), from)), 14.0) * shade, gather = smoothstep(0.42, 0.70, cloud);
                half3 spark = sun.color * Glint(p * float2(3.6, 7.0) - run * t * 1.2, t, 0.02 + 0.16 * gather + 0.55 * road) * (1.6 + 3.2 * road);
                spark += sun.color * (road * 0.22 * step(0.57, swell));

                // 등불 — 불빛이 눈 쪽으로 길게 늘어져 결마다 끊긴다
                half3 lamps = 0;
                #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
                InputData inputData = (InputData)0;
                inputData.positionWS = i.world;
                inputData.normalizedScreenSpaceUV = here;
                float2 flat = normalize(look.xz);
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light lamp = GetAdditionalLight(lightIndex, i.world, half4(1, 1, 1, 1));
                    float line1 = dot(normalize(lamp.direction.xz + 0.0001), normalize(flat + slope.x * float2(0.9, 0.0)));
                    float strip = pow(saturate(line1), 70.0) * exp(-abs(lamp.direction.y - way.y) * 1.6);
                    lamps += lamp.color * lamp.distanceAttenuation * (0.05 * body + 0.05 * tone * half3(0.5, 0.9, 1.0) * 0.6 + strip * (0.10 + 0.9 * step(0.52, swell)));
                LIGHT_LOOP_END
                lamps = min(lamps, 2.4);
                #endif

                // 물가 — 숨 쉬듯 밀려왔다 빠지는 흰 띠와, 그 바깥에 한 번 더 이는 옅은 줄
                float ragged = Noise(p * 2.6 + float2(t * 0.12, 0)), breath = sin(t * 1.1 + ragged * 7.0);
                float near = min(shore, thing + 0.05);
                float lip = max(step(shore, 0.060 + 0.035 * breath + 0.05 * ragged), 0.7 * step(thing, 0.045 + 0.02 * breath) * step(0.35, Noise(p * 6.0 - run * t)));
                float line2 = 0.30 + 0.09 * sin(t * 0.8 + ragged * 5.0), second = step(abs(near - line2 - ragged * 0.14), 0.024) * step(0.46, Noise(p * 3.4 - run * t * 0.6 + 4.0));
                float wash = smoothstep(0.42, 0.0, near) * step(0.50, swell) * 0.30;
                half3 foam = half3(0.80, 0.93, 0.97) * light * 0.72;
                color = lerp(color, foam, saturate(lip * 0.85 + second * 0.42 + wash * 0.6));

                color += spark + lamps + wet * (light * 0.22 + sky * 0.25);
                return half4(lerp(color, MixFog(color, i.fog), 0.35), 1);                 // 안개는 셋에 하나만. 다 받으면 결이 지워진다
            }
            #endif
            ENDHLSL
        }
    }
    FallBack Off
}
