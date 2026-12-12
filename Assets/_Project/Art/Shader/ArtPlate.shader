// 展框画芯：程序化图案，六种做法对应走廊挂展的六类非物品展项。
// 用 Plane 的 UV（0..1）画，不依赖贴图与世界坐标——每幅画独立一块材质。
// 0 木版年画（门神，左右对称）  1 剪纸  2 漆线雕挂屏
// 3 文书（侨批/图谱/墨线图）    4 航线图  5 世系图
Shader "ShanhaiBamin/ArtPlate"
{
    Properties
    {
        // 哑纹理：surface shader 的 uv_MainTex 只在有同名贴图属性时才会生成，
        // 没有它 UV 是未定义的，整面会渲染成单一颜色（12/12 晚踩过）。
        _MainTex ("-", 2D) = "white" {}
        _Pattern ("图案", Float) = 0
        _Glossiness ("光滑度", Range(0, 1)) = 0.15
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        float _Pattern;
        half _Glossiness;

        struct Input
        {
            float2 uv_MainTex;
        };

        float hash21(float2 p)
        {
            return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
        }

        float valueNoise(float2 p)
        {
            float2 i = floor(p);
            float2 f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), f.x),
                        lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), f.x), f.y);
        }

        float fbm(float2 p)
        {
            float v = 0.0;
            v += valueNoise(p) * 0.5;
            v += valueNoise(p * 2.13) * 0.25;
            v += valueNoise(p * 4.31) * 0.125;
            return v;
        }

        // 木版年画：门神，左右对称，红底金边
        fixed3 Nianhua(float2 uv)
        {
            float x = abs(uv.x - 0.5) * 2.0; // 0 在中线，1 在边缘
            float v = uv.y;

            fixed3 red = fixed3(0.62, 0.16, 0.11);
            fixed3 green = fixed3(0.16, 0.38, 0.24);
            fixed3 gold = fixed3(0.85, 0.66, 0.28);
            fixed3 skin = fixed3(0.88, 0.72, 0.55);
            fixed3 ink = fixed3(0.12, 0.10, 0.10);

            fixed3 c = red * (0.92 + fbm(uv * 9.0) * 0.16);

            // 靠边两溜绿袍 + 金色滚边
            c = lerp(c, green, smoothstep(0.62, 0.72, x));
            c = lerp(c, gold, smoothstep(0.90, 0.94, x) * (1.0 - smoothstep(0.97, 1.0, x)));

            // 甲片：胸前三道金弧
            float armor = smoothstep(0.010, 0.004, abs(v - (0.40 + x * 0.10)) - x * 0.06);
            c = lerp(c, gold, armor * step(x, 0.55) * 0.85);

            // 脸：圆脸 + 宽眉 + 立目（简化成几何）
            float2 faceC = float2(0.0, 0.72);
            float face = smoothstep(0.115, 0.100, length((float2(x, v) - faceC) * float2(1.0, 1.15)));
            c = lerp(c, skin, face);
            // 眉眼：两条粗黑横杠
            float brow = (1.0 - smoothstep(0.008, 0.016, abs(v - 0.735))) * step(x, 0.085) * step(0.012, x);
            c = lerp(c, ink, max(brow, face * (1.0 - smoothstep(0.004, 0.012, abs(x - 0.045))) * step(abs(v - 0.700), 0.012)));
            // 胡须
            c = lerp(c, ink, (1.0 - smoothstep(0.035, 0.055, abs(v - 0.645))) * step(x, 0.075) * step(0.008, x));

            return c;
        }

        // 剪纸：白纸红样，对称卷草纹
        fixed3 Papercut(float2 uv)
        {
            float x = abs(uv.x - 0.5) * 2.0;
            float v = uv.y;

            fixed3 paper = fixed3(0.93, 0.91, 0.86) * (0.96 + fbm(uv * 14.0) * 0.08);
            fixed3 red = fixed3(0.72, 0.14, 0.12);

            // 对称卷草：噪声阈值 + 中心团花
            float n = fbm(float2(x, v) * 7.0 + float2(0.0, v * 3.0));
            float vine = step(0.52, n) * step(n, 0.62);

            float r = length(float2(x - 0.5, v - 0.5));
            float rosette = (1.0 - smoothstep(0.28, 0.30, r)) * (0.5 + 0.5 * sin(r * 60.0));

            float pattern = saturate(vine * 0.8 + rosette);
            // 边框一圈红
            float border = (uv.x < 0.05 || uv.x > 0.95 || v < 0.05 || v > 0.95) ? 1.0 : 0.0;

            return lerp(paper, red, saturate(pattern + border * 0.9));
        }

        // 漆线雕：黑漆底，金线盘绕
        fixed3 LacquerGold(float2 uv)
        {
            fixed3 lacquer = fixed3(0.055, 0.05, 0.06) * (0.9 + fbm(uv * 11.0) * 0.35);
            fixed3 gold = fixed3(0.83, 0.66, 0.30);

            // 三条不同周期的金线交织
            float w = 0.0;
            w += 0.5 * smoothstep(0.030, 0.012, abs(uv.y - 0.5 - 0.22 * sin(uv.x * 18.85)));
            w += 0.5 * smoothstep(0.024, 0.010, abs(uv.y - 0.5 + 0.16 * sin(uv.x * 12.57 + 1.3)));
            w += 0.4 * smoothstep(0.018, 0.008, abs(uv.y - 0.5 - 0.30 * sin(uv.x * 25.13 + 2.1)));

            fixed3 c = lerp(lacquer, gold, saturate(w));
            c += gold * 0.12 * smoothstep(0.45, 0.5, valueNoise(uv * 30.0)); // 金粉微光
            return c;
        }

        // 文书：旧纸、竖行墨字、朱印
        fixed3 Document(float2 uv)
        {
            fixed3 paper = fixed3(0.87, 0.79, 0.62) * (0.90 + fbm(uv * 6.0) * 0.18);
            paper *= 0.95 + valueNoise(uv * 40.0) * 0.08; // 纸纹

            fixed3 ink = fixed3(0.16, 0.14, 0.13);

            // 竖行：12 列，每列一串墨块（字），行距不齐才像手写
            float col = floor(uv.x * 12.0);
            float cu = frac(uv.x * 12.0);
            float glyph = step(0.18, cu) * step(cu, 0.82);
            float rows = step(0.08, frac(uv.y * 15.0 + hash21(float2(col, 7.0)) * 0.9));
            float chars = glyph * rows * step(0.06, uv.x) * step(uv.x, 0.94) * step(0.05, uv.y) * step(uv.y, 0.92);

            fixed3 c = lerp(paper, ink, chars * 0.82);

            // 朱印：右下一方红章
            float seal = step(0.80, uv.x) * step(uv.x, 0.93) * step(0.10, uv.y) * step(uv.y, 0.23);
            c = lerp(c, fixed3(0.66, 0.15, 0.13), seal * 0.85);
            c = lerp(c, paper, seal * step(0.5, valueNoise(uv * 24.0)) * 0.35); // 印泥斑驳

            return c;
        }

        // 航线图：羊皮纸底、陆块、虚线航线、港口点
        fixed3 RouteMap(float2 uv)
        {
            fixed3 parch = fixed3(0.85, 0.76, 0.58) * (0.92 + fbm(uv * 5.0) * 0.16);
            fixed3 land = fixed3(0.62, 0.55, 0.40);
            fixed3 ink = fixed3(0.30, 0.24, 0.18);

            // 两块陆：左上岸线、右下一角，用 fbm 阈值勾边
            float n1 = fbm(uv * float2(3.0, 4.0) + float2(1.7, 0.3));
            float land1 = smoothstep(0.52, 0.56, n1 + (0.5 - uv.x) * 0.55);
            float n2 = fbm(uv * 3.4 + float2(4.2, 2.9));
            float land2 = smoothstep(0.55, 0.58, n2 + uv.y * 0.5) * step(0.72, uv.x) * step(uv.y, 0.30);

            fixed3 c = lerp(parch, land, max(land1, land2) * 0.8);

            // 航线：一条横贯的虚线弧（line 是 HLSL 保留字，改叫 route）
            float route = abs(uv.y - (0.42 + 0.18 * sin(uv.x * 4.5)));
            float dash = step(0.5, frac(uv.x * 22.0));
            c = lerp(c, fixed3(0.45, 0.14, 0.12), (1.0 - smoothstep(0.004, 0.012, route)) * dash);

            // 港口：三个点
            float d0 = length(uv - float2(0.18, 0.50));
            float d1 = length(uv - float2(0.52, 0.62));
            float d2 = length(uv - float2(0.84, 0.44));
            c = lerp(c, ink, smoothstep(0.022, 0.010, min(d0, min(d1, d2))));

            // 罗盘：右上一个小圆环 + 内十字
            float2 cp = float2(0.86, 0.80);
            float cd = length(uv - cp);
            float ring = (1.0 - smoothstep(0.074, 0.080, cd)) * smoothstep(0.058, 0.064, cd);
            float crossIn = ((1.0 - smoothstep(0.002, 0.005, abs(uv.x - cp.x))) + (1.0 - smoothstep(0.002, 0.005, abs(uv.y - cp.y)))) * step(cd, 0.062);
            c = lerp(c, ink, saturate(ring + crossIn) * 0.85);

            return c;
        }

        // 世系图：纸底、方框名字、连线。线条要粗，远处才不会糊成一张白纸
        fixed3 GenealogyTree(float2 uv)
        {
            fixed3 paper = fixed3(0.88, 0.82, 0.68) * (0.93 + fbm(uv * 7.0) * 0.12);
            fixed3 ink = fixed3(0.16, 0.13, 0.12);
            fixed3 red = fixed3(0.60, 0.16, 0.14);

            fixed3 c = paper;

            for (int row = 0; row < 5; row++)
            {
                float ry = 0.86 - row * 0.185;
                int count = (row == 0) ? 1 : ((row < 3) ? 3 : 4);
                for (int k = 0; k < 4; k++)
                {
                    if (k >= count) continue;
                    float cx = 0.5 + (k - (count - 1) * 0.5) * 0.21;
                    float dx = abs(uv.x - cx);
                    float dy = abs(uv.y - ry);
                    float inBox = step(dx, 0.075) * step(dy, 0.055);
                    // 框线加宽到 0.012，另加红色世代号条
                    float edge = inBox * (1.0 - smoothstep(0.060, 0.066, dx) * smoothstep(0.040, 0.046, dy));
                    float nameBar = inBox * (1.0 - smoothstep(0.018, 0.024, dy));
                    float sealBar = inBox * (1.0 - smoothstep(0.044, 0.048, dx)) * (1.0 - smoothstep(0.038, 0.042, dy));
                    c = lerp(c, ink, saturate(edge * 0.95 + nameBar * 0.85));
                    c = lerp(c, red, sealBar * 0.55);
                }
                if (row > 0)
                {
                    float link = (1.0 - smoothstep(0.004, 0.010, abs(uv.x - 0.5))) * step(ry, uv.y) * step(uv.y, ry + 0.185);
                    c = lerp(c, ink, link * 0.8);
                }
            }

            return c;
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 uv = IN.uv_MainTex;
            fixed3 c;

            if (_Pattern < 0.5)      c = Nianhua(uv);
            else if (_Pattern < 1.5) c = Papercut(uv);
            else if (_Pattern < 2.5) c = LacquerGold(uv);
            else if (_Pattern < 3.5) c = Document(uv);
            else if (_Pattern < 4.5) c = RouteMap(uv);
            else if (_Pattern < 5.5) c = GenealogyTree(uv);
            else
            {
                // 调试图案 6：把 UV 网格和取值范围直接画出来
                c = fixed3(0, 0, 0);
                if (uv.x > 0.5) c.r = 0.8;
                if (uv.y > 0.5) c.g = 0.8;
                c.b = frac(uv.x * 4.0) < 0.5 ? 0.3 : 0.0;
                c += frac(uv.y * 4.0) < 0.5 ? 0.15 : 0.0;
            }

            o.Albedo = c;
            o.Smoothness = _Glossiness;
            o.Alpha = 1.0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
