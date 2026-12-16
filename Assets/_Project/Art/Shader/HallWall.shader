// 展厅整墙墙纸 + 主题墙脚。
//
// 与 Surface.shader 的分工：Surface 负责地板/天花/夯土与旧的通用白灰墙；
// 这个 shader 专门给每个厅的上墙皮换主题墙纸，同时保留（或换成）该厅自己的墙脚、
// 深色木柱与檐口线。
//
// 两种贴图映射：
//   0 世界坐标平铺：砖石、蚵壳、灰泥这类自然材质，四面墙按米算、转角不倒不花；
//   1 绕房间一圈展开：门厅/茶厅/尾厅的山水长卷，沿四面墙周长连续铺开，
//     门楣、门洞两侧墙段用同一个周长坐标，跨过拐角/门洞接得上。
//
// 颜色仍乘全局 _AmbientTint，与 Gallery/Surface 保持同一套换厅光色。
Shader "ShanhaiBamin/HallWall"
{
    Properties
    {
        _MainTex ("墙纸贴图", 2D) = "white" {}
        _Color ("墙纸色调", Color) = (1, 1, 1, 1)
        _Saturation ("墙纸饱和度", Range(0, 1.5)) = 1
        _Tint2 ("木构/压顶色", Color) = (0.29, 0.22, 0.16, 1)
        _BaseColor ("墙脚主色", Color) = (0.62, 0.60, 0.55, 1)
        _BaseColor2 ("墙脚次色", Color) = (0.44, 0.43, 0.40, 1)
        _BaseHeight ("墙脚高度", Float) = 0.8
        _BaseCap ("压顶高度", Float) = 0.05
        _BaseStyle ("墙脚样式 0条石 1木板", Float) = 0
        _Mapping ("映射 0平铺 1环绕 2天花", Float) = 0
        _MirrorUV ("天花镜像平铺", Float) = 0
        _TileSize ("平铺尺寸(m)", Vector) = (2, 2, 0, 0)
        _RepeatU ("环绕横向重复次数", Float) = 1
        _MirrorU ("环绕镜像重复", Float) = 0
        _RoomMin ("房间最小XZ", Vector) = (0, 0, 0, 0)
        _RoomSize ("房间宽深高", Vector) = (10, 10, 4, 0)
        _PostSpacing ("木柱间距 0关闭", Float) = 3.2
        _PostWidth ("木柱宽", Float) = 0.16
        _CorniceY ("檐口高度 0关闭", Float) = 0
        _CorniceW ("檐口宽度", Float) = 0.10
        _Glossiness ("光滑度", Range(0, 1)) = 0.05
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull Off
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        half _Saturation;
        fixed4 _Tint2;
        fixed4 _BaseColor;
        fixed4 _BaseColor2;
        half _BaseHeight;
        half _BaseCap;
        half _BaseStyle;
        half _Mapping;
        half _MirrorUV;
        float4 _TileSize;
        half _RepeatU;
        half _MirrorU;
        float4 _RoomMin;
        float4 _RoomSize;
        half _PostSpacing;
        half _PostWidth;
        half _CorniceY;
        half _CorniceW;
        half _Glossiness;

        fixed4 _AmbientTint;

        struct Input
        {
            float3 viewDir;
            float3 worldNormal;
            float3 worldPos;
        };

        float hash21(float2 p)
        {
            p = frac(p * float2(127.1, 311.7));
            p += dot(p, p + 34.23);
            return frac(p.x * p.y);
        }

        float valueNoise(float2 p)
        {
            float2 i = floor(p);
            float2 f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            float a = hash21(i);
            float b = hash21(i + float2(1, 0));
            float c = hash21(i + float2(0, 1));
            float d = hash21(i + float2(1, 1));
            return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
        }

        float fbm(float2 p)
        {
            float s = 0.0;
            float w = 0.5;
            for (int i = 0; i < 4; i++)
            {
                s += valueNoise(p) * w;
                p *= 2.03;
                w *= 0.5;
            }
            return s;
        }

        // 墙面的水平坐标：取墙法线的水平切线，斜墙也不会逐像素跳轴。
        float WallU(float3 wp, float3 n)
        {
            float2 t = (abs(n.y) > 0.7) ? float2(1.0, 0.0) : normalize(float2(-n.z, n.x));
            return dot(wp.xz, t);
        }

        // 条石墙脚：22 cm 一层、每块约 72 cm，错缝，灰白缝。
        fixed3 StoneBase(float u, float v)
        {
            const float rowH = 0.22;
            float row = floor(v / rowH);
            float shift = hash21(float2(row, 5.2)) * 0.85;
            const float len = 0.74;
            float bx = (u + shift) / len;
            float col = floor(bx);
            float fx = frac(bx) * len;
            float fy = frac(v / rowH) * rowH;

            float d = min(min(fx, len - fx), min(fy, rowH - fy));
            float joint = 1.0 - smoothstep(0.006, 0.014, d);

            float h = hash21(float2(col, row));
            fixed3 c = _BaseColor.rgb * (0.82 + h * 0.26);
            c *= 0.94 + fbm(float2(u * 9.0, v * 9.0)) * 0.11;
            // 每块石上沿略亮一点，像被磨过的棱
            c *= 0.97 + smoothstep(0.0, rowH, fy) * 0.06;
            fixed3 jc = lerp(_BaseColor2.rgb, _BaseColor.rgb, 0.30) * 1.05;
            return lerp(c, jc, joint * 0.82);
        }

        // 杉木板壁墙裙：16 cm 宽竖板，板缝压深，木纹竖向拉长。
        fixed3 WoodBase(float u, float v)
        {
            const float bw = 0.16;
            float bx = u / bw;
            float bi = floor(bx);
            float fx = frac(bx) * bw;
            float seam = 1.0 - smoothstep(0.004, 0.010, min(fx, bw - fx));

            float h = hash21(float2(bi, 9.7));
            fixed3 c = _BaseColor.rgb * (0.84 + h * 0.20);
            c *= 0.90 + fbm(float2(u * 26.0, v * 2.6)) * 0.17;
            c *= 0.95 + fbm(float2(u * 7.0, v * 14.0)) * 0.10;
            return lerp(c, _BaseColor2.rgb, seam * 0.82);
        }

        fixed3 WallColor(float3 wp, float3 n)
        {
            float absNy = abs(n.y);
            float vertical = 1.0 - smoothstep(0.55, 0.85, absNy);

            // _Mapping=2：天花模式。按世界 XZ 平面铺整套顶面（含厝厅天井四周四块顶板），
            // 可选三角形波镜像采样，贴图边界连续、无接缝，也不需要贴图本身四方连续。
            if (_Mapping > 1.5)
            {
                float2 cuv = float2(
                    (wp.x - _RoomMin.x) / max(_TileSize.x, 0.01),
                    (wp.z - _RoomMin.y) / max(_TileSize.y, 0.01));
                if (_MirrorUV > 0.5)
                {
                    float2 f = frac(cuv);
                    cuv = 1.0 - abs(f * 2.0 - 1.0);
                }
                else
                {
                    cuv = frac(cuv);
                }
                fixed3 cc = tex2D(_MainTex, cuv).rgb;
                half lum2 = dot(cc, fixed3(0.299, 0.587, 0.114));
                cc = lerp(fixed3(lum2, lum2, lum2), cc, _Saturation);
                cc *= _Color.rgb;
                cc *= 0.965 + fbm(wp.xz * 1.7) * 0.07;
                return cc;
            }

            // 水平朝下的门楣底面：做深色木过梁，避免把墙纸扯成一条横带。
            if (vertical < 0.5)
            {
                fixed3 soffit = _Tint2.rgb * (0.82 + fbm(float2(wp.x * 4.0, wp.z * 4.0)) * 0.18);
                return soffit;
            }

            float u = WallU(wp, n);
            float v = wp.y;

            float baseH = max(_BaseHeight, 0.001);
            float capH = max(_BaseCap, 0.001);
            float baseTop = baseH + capH;

            // ---------- 上墙皮墙纸 ----------
            float2 uv;
            if (_Mapping < 0.5)
            {
                uv = float2(u / max(_TileSize.x, 0.01), v / max(_TileSize.y, 0.01));
            }
            else
            {
                float minX = _RoomMin.x;
                float minZ = _RoomMin.y;
                float W = max(_RoomSize.x, 0.1);
                float D = max(_RoomSize.y, 0.1);
                float H = max(_RoomSize.z, baseTop + 0.1);
                float per = 2.0 * (W + D);

                // 从西南角起，沿西墙→北墙→东墙→南墙顺时针展开。
                float uu;
                if (abs(n.x) > abs(n.z))
                {
                    if (n.x > 0.0) uu = wp.z - minZ;                            // 西墙
                    else           uu = D + W + (minZ + D - wp.z);              // 东墙
                }
                else
                {
                    if (n.z < 0.0) uu = D + (wp.x - minX);                      // 北墙
                    else           uu = 2.0 * D + W + (minX + W - wp.x);        // 南墙
                }

                float x = frac(uu / per) * max(_RepeatU, 1.0);
                float fi = floor(x);
                float f = frac(x);
                if (_MirrorU > 0.5 && (fmod(fi, 2.0) > 0.5))
                {
                    f = 1.0 - f;
                }
                uv.x = f;
                uv.y = saturate((v - baseTop) / max(H - baseTop, 0.1));
            }

            fixed3 c = tex2D(_MainTex, uv).rgb;
            // 饱和度压暗（出砖入石这类高对比纹理用）；再乘材质色调。
            half lum = dot(c, fixed3(0.299, 0.587, 0.114));
            c = lerp(fixed3(lum, lum, lum), c, _Saturation);
            c *= _Color.rgb;
            // 纸面/灰面颗粒：大尺度墙纸自带纹理之外再压一层很轻的世界噪点，
            // 近看墙面不像一张发亮的塑料膜。
            c *= 0.965 + fbm(float2(u * 2.2, v * 2.2)) * 0.07;

            // ---------- 墙脚 / 墙裙 ----------
            fixed3 baseC = (_BaseStyle < 0.5) ? StoneBase(u, v) : WoodBase(u, v);
            float isBase = 1.0 - smoothstep(baseH - 0.004, baseH + 0.004, v);
            c = lerp(c, baseC, isBase);

            // 压顶石/压顶木线
            float isCap = smoothstep(baseH - 0.004, baseH + 0.004, v)
                        * (1.0 - smoothstep(baseTop - 0.004, baseTop + 0.004, v));
            fixed3 capC = (_BaseStyle < 0.5)
                ? _BaseColor.rgb * 1.10
                : _Tint2.rgb * 1.02;
            c = lerp(c, capC, isCap);

            // 压顶下面一道浅浅的落影，让墙脚有厚度
            if (v > baseH - 0.14 && v < baseH)
            {
                float shadow = smoothstep(baseH - 0.14, baseH, v);
                c *= lerp(1.0, 0.86, shadow);
            }

            // ---------- 深色木柱 ----------
            if (_PostSpacing > 0.5)
            {
                float pu = frac(u / _PostSpacing) * _PostSpacing;
                float halfW = _PostWidth * 0.5;
                float post = 1.0 - smoothstep(halfW - 0.008, halfW + 0.008,
                    min(pu, _PostSpacing - pu));
                fixed3 postC = _Tint2.rgb * (0.86 + fbm(float2(u * 21.0, v * 1.5)) * 0.24);
                // 柱面一点受光侧
                postC *= 0.96 + smoothstep(0.0, _PostSpacing * 0.5, pu) * 0.06;
                c = lerp(c, postC, post);
            }

            // ---------- 檐口压边 ----------
            if (_CorniceY > 0.1)
            {
                float band = 1.0 - smoothstep(_CorniceW * 0.5, _CorniceW * 0.5 + 0.012,
                    abs(v - _CorniceY));
                c = lerp(c, _Tint2.rgb * 0.90, band * 0.62);
            }

            return c;
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed3 tint = _AmbientTint.rgb;
            if (dot(tint, tint) < 0.0001)
            {
                tint = fixed3(1, 1, 1);
            }

            float3 n = normalize(IN.worldNormal);
            fixed3 c = WallColor(IN.worldPos, n);
            fixed3 albedo = c * tint;

            half rim = 1.0 - saturate(dot(normalize(IN.viewDir), n));

            o.Albedo = albedo;
            o.Metallic = 0.0;
            o.Smoothness = _Glossiness;
            o.Alpha = 1.0;
            o.Emission = albedo * rim * 0.10 + albedo * 0.02;
        }
        ENDCG
    }

    FallBack "Diffuse"
}