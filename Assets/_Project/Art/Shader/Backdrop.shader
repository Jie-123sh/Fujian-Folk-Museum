// 远景板用的不吃光着色器。
//
// 为什么不用 Standard：远景图自己的明暗、雾、地平线都是画好的，
// 一旦经过实时光照，画面会被场景灯再压一层，颜色全变；
// 而且 Standard 会吃实时阴影与 GI，一块 240×75 m 的大板挂在
// 170 m 外，白白多算一遍。
//
// Cull Off：海厅的板从厅里看向 -Z，天井的板从下往上看，
// 两块朝向相反，一份材质两种用法，省得再拆一个双面变体。

Shader "ShanhaiBamin/Backdrop"
{
    Properties
    {
        _MainTex ("远景贴图", 2D) = "white" {}
        _Tint ("色调", Color) = (1,1,1,1)
    }

    SubShader
    {
        // 队列放到 Background：先画，后面所有不透明物体照常做深度测试，
        // 远的板不会因为 depth 精度问题穿到近处物体前面。
        Tags { "RenderType"="Opaque" "Queue"="Background" }
        Cull Off
        ZWrite On

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Tint;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                return tex2D(_MainTex, i.uv) * _Tint;
            }
            ENDCG
        }
    }

    FallBack Off
}
