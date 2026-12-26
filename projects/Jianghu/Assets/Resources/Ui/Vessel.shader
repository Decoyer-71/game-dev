// 게이지의 속 — 유리 대롱이나 호리병 안에서 출렁이는 기운(Relics.cs 의 Vessel).
// 바탕 그림은 속의 모양(하얀 자리)이다. 굵은 칸으로 끊어 도트로 보이게 하고, 차오른 끝에 물결을 세운다.
Shader "Jianghu/Vessel"
{
    Properties
    {
        [PerRendererData] _MainTex ("Shape", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Fill ("Fill", Range(0,1)) = 1
        _Late ("Late", Range(0,1)) = 1
        _Span ("Hole (x0, x1, y0, y1)", Vector) = (0,1,0,1)
        _Cells ("Cells", Vector) = (160,14,0,0)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 world : TEXCOORD1; };
            sampler2D _MainTex; fixed4 _Color; float _Fill, _Late; float4 _Span, _Cells, _ClipRect;
            v2f vert(appdata v) { v2f o; o.world = v.vertex; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
            fixed4 frag(v2f i) : SV_Target
            {
                fixed shape = tex2D(_MainTex, i.uv).a;
                float2 at = float2((i.uv.x - _Span.x) / (_Span.y - _Span.x), (i.uv.y - _Span.z) / (_Span.w - _Span.z));
                float2 p = (floor(at * _Cells.xy) + 0.5) / _Cells.xy;
                float t = floor(_Time.y * 12) / 12;
                float ripe = saturate(min(_Fill, 1 - _Fill) * 14);                                   // 가득 차거나 비면 출렁이지 않는다
                float edge = _Fill + ripe * (sin(p.y * 7 + t * 4.2) * 0.55 + sin(p.y * 13 - t * 6.1) * 0.35) * (2.2 / _Cells.x);
                fixed3 deep = i.color.rgb * 0.52, body = i.color.rgb, light = lerp(i.color.rgb, fixed3(1, 0.97, 0.86), 0.55);
                fixed3 c = p.y > 0.78 ? light : p.y < 0.26 ? deep : body;
                float flow = sin(p.x * _Cells.x * 0.16 - t * 2.6 + sin(p.y * 6 + t) * 1.4);
                c = flow > 0.72 && p.y > 0.3 && p.y < 0.78 ? lerp(c, light, 0.42) : c;
                c = p.x > edge - 1.6 / _Cells.x ? light : c;
                fixed a = 1;
                if (p.x > edge)
                {
                    bool late = p.x < _Late;
                    c = late ? fixed3(1, 0.93, 0.78) : (p.y > 0.8 ? fixed3(0.10, 0.10, 0.13) : fixed3(0.012, 0.011, 0.016));
                    a = late ? 0.9 : 0.94;
                }
                fixed4 o = fixed4(c, a * shape * i.color.a);
                #ifdef UNITY_UI_CLIP_RECT
                o.a *= UnityGet2DClipping(i.world.xy, _ClipRect);
                #endif
                return o;
            }
            ENDCG
        }
    }
}
