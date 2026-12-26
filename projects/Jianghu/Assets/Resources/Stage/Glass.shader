// 유리처럼 굳은 몸의 조각(Stage/Glass.cs). 조각마다 비치는 빛이 다르고, 금 간 가장자리가 하얗게 선다.
// 깊이를 쓴다 — 안 쓰면 뒤의 먼 배경과 함께 흐려져 금이 안개처럼 번진다(2026-12-26).
// 색은 조각의 빛(rgb)과 남은 정도(a), 둘째 좌표는 모서리까지의 거리(xyz)와 금이 간 정도(w)다.
Shader "Jianghu/Glass"
{
    Properties
    {
        _BaseMap ("Body", 2D) = "white" {}
        _Ice ("Ice", Color) = (0.72, 0.86, 1, 1)
        _Freeze ("Freeze", Range(0,1)) = 0.6
        _Air ("Empty Air", Float) = 0          // 1 이면 그림 없이 얇은 유리판만 그린다
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest+20" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
        Cull Off ZWrite On ZTest LEqual
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float4 edge : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float4 edge : TEXCOORD1; };
            sampler2D _BaseMap; float4 _BaseMap_ST, _Ice; float _Freeze, _Air;
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv * _BaseMap_ST.xy + _BaseMap_ST.zw; o.color = v.color; o.edge = v.edge; return o; }
            float4 frag(v2f i) : SV_Target
            {
                float rim = min(i.edge.x, min(i.edge.y, i.edge.z));
                float crack = step(rim, fwidth(rim) * (_Air > 0.5 ? 0.75 : 1.3)) * i.edge.w;
                float3 white = float3(1.3, 1.45, 1.65);
                if (_Air > 0.5)
                {
                    float seen = max(i.color.a, crack * 0.85);
                    clip(seen - 0.04);
                    return float4(lerp(i.color.rgb, white, crack), seen);
                }
                float4 body = tex2D(_BaseMap, i.uv);
                clip(body.a - 0.5);
                float shine = dot(body.rgb, float3(0.3, 0.6, 0.1));
                float3 iced = lerp(body.rgb, _Ice.rgb * (0.36 + shine * 1.1), _Freeze) * i.color.rgb;
                return float4(lerp(iced, white, crack * 0.9), i.color.a);
            }
            ENDCG
        }
    }
}
