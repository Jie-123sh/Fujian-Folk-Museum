// 海厅观海口的近景海面：低对比的宽缓涌浪 + 零星银亮波斑 + 远处海雾过渡。
// 不吃场景灯，避免厅内暗光把海面压成一块死蓝；仍保留 _Color / _Glossiness，
// 让 TideDirector 通过 MaterialPropertyBlock 退潮时把水面从湿蓝调成干滩色。
Shader "ShanhaiBamin/SeaWater"
{
    Properties
    {
        _Color ("海面颜色", Color) = (0.22, 0.38, 0.48, 1)
        _Glossiness ("光滑度", Range(0, 1)) = 0.55
        _HazeColor ("远处海雾色", Color) = (0.59, 0.71, 0.76, 1)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            half _Glossiness;
            fixed4 _HazeColor;

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 viewVec : TEXCOORD1;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.viewVec = _WorldSpaceCameraPos - o.worldPos;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.worldPos.xz;
                float t = _Time.y;
                float dist = length(i.viewVec);
                float detail = saturate(1.0 - dist / 60.0);

                // 只保留几组低频、互相错开的缓浪：不做规则横条纹，远处直接淡出防闪烁。
                float w1 = sin(p.x * 0.20 + p.y * 0.34 + t * 0.22);
                float w2 = sin(p.x * 0.47 - p.y * 0.33 - t * 0.17);
                float w3 = sin((p.x + p.y) * 0.86 + t * 0.32);
                float swell = (w1 * 0.42 + w2 * 0.34 + w3 * 0.24);

                // 水面明暗：近处只有 ±8% 的缓慢起伏
                float shade = 1.0 + swell * 0.085 * detail;

                // 银亮波斑：两块慢波相乘，只在近处零星出现，避免整条海面拉丝
                float gp1 = saturate(sin(p.x * 0.16 + p.y * 0.43 + t * 0.26) * 0.5 + 0.5);
                float gp2 = saturate(sin(p.x * 0.31 - p.y * 0.29 - t * 0.19) * 0.5 + 0.5);
                float glint = pow(gp1 * gp2, 3.0) * _Glossiness * detail * 0.7;

                fixed3 base = _Color.rgb * shade;
                float far = saturate((dist - 18.0) / 78.0);
                fixed3 col = lerp(base, _HazeColor.rgb, far * 0.84);
                col += glint * fixed3(0.38, 0.52, 0.58) * 0.55;

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }

    FallBack Off
}