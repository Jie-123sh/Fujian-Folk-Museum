// 准星专用：透明、双面、永远画在最前面。
//
// 为什么不直接用 Unlit/Transparent：那是内置着色器，项目里没有任何材质引用它时
// 打包会被剥掉，Shader.Find 返回 null，代码退回 ShanhaiBamin/Gallery（不透明）——
// 表现就是准星变成两圈实心白环糊在墙上（12/14 界面预览里出现过）。
// 这个文件放在 Resources 下，随包一起带，不依赖引用计数。
Shader "ShanhaiBamin/Reticle"
{
    Properties
    {
        _MainTex ("贴图", 2D) = "white" {}
        _Color ("颜色", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Overlay" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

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

            sampler2D _MainTex;
            fixed4 _Color;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // 贴图是白色形状 + alpha 遮罩，颜色与透明度都从 _Color 乘进来
                fixed4 tex = tex2D(_MainTex, i.uv);
                return fixed4(_Color.rgb, tex.a * _Color.a);
            }
            ENDCG
        }
    }

    Fallback Off
}
