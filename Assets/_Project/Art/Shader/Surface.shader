// 墙体 / 地面 / 天花板 / 夯土墙的程序化表面。
//
// 为什么不用贴图：全馆二十几面墙、五块地板尺寸各不相同，
// 一张 tiling 贴图要么接缝很明显，要么得为每面墙单独做 UV。
// 这里改用世界坐标算图案：砖缝按米计、木梁按米排，
// 相邻两面墙在拐角处图案自动接上，换厅换尺寸都不用重做贴图。
//
// 与 Gallery.shader 一致：颜色仍乘全局 _AmbientTint，
// 走进哪个厅就自动变成那个厅的色调，材质本身不存颜色。
Shader "ShanhaiBamin/Surface"
{
    Properties
    {
        _Color ("主色", Color) = (0.82, 0.79, 0.72, 1)
        _Tint2 ("次色（木/裙）", Color) = (0.46, 0.36, 0.28, 1)
        _Grout ("缝色", Color) = (0.26, 0.25, 0.23, 1)
        _Brick ("砖色", Color) = (0.58, 0.26, 0.20, 1)
        _Glossiness ("光滑度", Range(0, 1)) = 0.08
        _Pattern ("图案 0墙 1地 2顶(梁椽) 3夯土 4平顶望板", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull Off
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        fixed4 _Color;
        fixed4 _Tint2;
        fixed4 _Grout;
        fixed4 _Brick;
        half _Glossiness;
        float _Pattern;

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

        // 墙面水平坐标：取墙法线的水平切线，再投到世界 xz。
        //
        // 原来写的是 (|n.x| > |n.z|) ? wp.z : wp.x——方正墙没问题，但海厅、厝厅
        // 四角是 45° 切角斜墙，|n.x| 与 |n.z| 几乎相等，逐像素在两条轴之间来回跳，
        // 木柱与砖缝算出来的 u 一会儿是 x 一会儿是 z，整条墙渲成一片点状噪点
        // （实机截图里那几道"虚线柱"）。
        float WallU(float3 wp, float3 n)
        {
            // 水平面（地/顶）没有水平切线，退回 x 轴
            float2 t = (abs(n.y) > 0.7) ? float2(1.0, 0.0) : normalize(float2(-n.z, n.x));
            return dot(wp.xz, t);
        }

        // 白灰墙 + 青灰墙裙 + 竖向木柱
        fixed3 WallColor(float3 wp, float3 n)
        {
            float u = WallU(wp, n);
            float v = wp.y;

            // 两种尺度的斑驳叠着走：大块（约 2.4 m）的墙面不均、小块的灰泥颗粒。
            // 单靠高频噪声白灰墙会像一块塑料板，必须有大尺度色差才像抹上去的。
            fixed3 c = _Color.rgb * (0.90 + fbm(float2(u * 0.42, v * 0.42)) * 0.24);
            c *= 0.98 + fbm(float2(u * 2.6, v * 2.6)) * 0.09;
            // 越靠地面越脏：扫地、潮气、人蹭，都在下段
            c *= lerp(0.93, 1.0, saturate(v / 2.2));

            // 竖向木柱：每 3.2 m 一根，净宽 16 cm，从地面直通顶。
            // 只在竖直面上画——门楣底面、门洞顶这些水平朝下的面，
            // 竖柱会横过来变成一道木条，仰视看就是"贴图贴歪了/叠了一条"。
            float pu = frac(u / 3.2) * 3.2;
            float post = 1.0 - smoothstep(0.070, 0.090, min(pu, 3.2 - pu));
            post *= 1.0 - smoothstep(0.55, 0.85, abs(n.y));
            fixed3 postC = _Tint2.rgb * (0.88 + fbm(float2(u * 22.0, v * 1.6)) * 0.22);
            c = lerp(c, postC, post);

            // 墙裙：1.05 m 以下是清水红砖（闽南"出砖入石"的下段做法），
            // 上面压一道 6 cm 灰石压顶，再往上才是白灰墙。
            float skirt = 1.0 - smoothstep(1.04, 1.06, v);

            float bLength = 0.24;
            float bHeight = 0.06;
            float brow = floor(v / bHeight);
            float bu = u + fmod(brow, 2.0) * (bLength * 0.5);
            float bfU = frac(bu / bLength) * bLength;
            float bfV = frac(v / bHeight) * bHeight;
            float bd = min(min(bfU, bLength - bfU), min(bfV, bHeight - bfV));
            float bJoint = 1.0 - smoothstep(0.006, 0.012, bd);

            float bh = hash21(float2(floor(bu / bLength), brow));
            fixed3 brickC = _Brick.rgb * (0.78 + bh * 0.44);
            // 每块砖下沿略暗，砖面不至于是一块纯色片
            brickC *= 0.95 + smoothstep(0.0, bHeight, bfV) * 0.08;
            brickC *= 0.94 + fbm(float2(bu * 16.0, v * 16.0)) * 0.12;
            // 白灰勾缝：砖缝不是黑的，是灰白色的
            fixed3 jointC = lerp(_Grout.rgb, _Color.rgb, 0.62);
            fixed3 brick = lerp(brickC, jointC, bJoint);

            c = lerp(c, brick, skirt);

            // 压顶石：墙裙顶一条浅灰
            float cap = smoothstep(1.045, 1.060, v) * (1.0 - smoothstep(1.105, 1.120, v));
            c = lerp(c, _Color.rgb * 0.92, cap * 0.85);

            // 顶部一道檐口压边，6.4 m 以上略深，收住墙与顶的交界
            float cornice = smoothstep(6.30, 6.38, v) * (1.0 - smoothstep(6.46, 6.52, v));
            c = lerp(c, _Tint2.rgb * 0.9, cornice * 0.55);

            return c;
        }

        // 青灰方砖地：60 × 60 平铺，1.2 cm 灰缝。
        // 闽南祠堂、馆舍多用这种方砖，比错缝石板安静，也不抢展品。
        fixed3 FloorColor(float3 wp, float aa)
        {
            const float TS = 0.60;

            float fu = frac(wp.x / TS) * TS;
            float fz = frac(wp.z / TS) * TS;
            float d = min(min(fu, TS - fu), min(fz, TS - fz));

            // 固定 1.2 cm 缝；像素足迹大到看不清砖缝时按距离淡出，避免远处闪成摩尔纹
            float seam = 1.0 - smoothstep(0.004, 0.013, d);
            seam *= saturate(1.0 - aa * 26.0);

            float h = hash21(floor(wp.xz / TS));
            fixed3 c = _Color.rgb * (0.90 + h * 0.22);
            c *= 0.96 + fbm(wp.xz * 5.0) * 0.09;

            // 砖面细麻点：近处才有，远处按 aa 淡掉
            float grain = valueNoise(wp.xz * 52.0) - 0.5;
            c *= 1.0 + grain * 0.05 * saturate(0.012 / max(aa, 1e-4));

            return lerp(c, _Grout.rgb, seam * 0.70);
        }

        // 穿斗式木构天花：主梁沿 X 每 3.0 m 一道（18 cm 见方），
        // 梁间密排椽条每 0.25 m 一道，望板是浅木色。
        //
        // 只在水平面上画。天花板是 0.1 m 厚的板，侧壁、门楣下沿、两层不同
        // 高度的顶交头处都是竖直或近竖直的面；这些面上继续按世界坐标排梁椽，
        // 会挤出一排排斜向细线，几块顶叠在一起看就像同一张木梁贴图贴了两三遍
        // （12/14 实机截图里匾额上方那一片）。竖直面上只有木料本身，
        // 用 flat 因子把梁、椽条一起淡掉，只剩望板的木纹。
        fixed3 CeilingColor(float3 wp, float aa, float flat)
        {
            // 12/14 实机：门厅 4.55 m 高、抬头看满是一排排细线，像帘子不像梁。
            // 主梁 3.0 → 4.5 m 一道、椽条 0.30 → 0.55 m 一道，是闽南穿斗
            // 民居的常规料路；间距拉开后每根梁、每根椽的宽度不变，只是不再挤。
            float bz = min(frac(wp.z / 4.5), 1.0 - frac(wp.z / 4.5)) * 4.5;
            float beam = 1.0 - smoothstep(0.098, 0.118, bz);

            float rx = min(frac(wp.x / 0.55), 1.0 - frac(wp.x / 0.55)) * 0.55;
            float rW = clamp(aa * 0.9, 0.005, 0.034);
            float rafter = (1.0 - smoothstep(rW * 0.6, rW * 2.2, rx)) * saturate(1.0 - aa * 22.0);
            rafter *= flat;
            beam *= flat;

            // 望板：浅木，带一点长向纹理
            fixed3 plank = _Color.rgb * (1.00 + fbm(float2(wp.x * 0.6, wp.z * 4.0)) * 0.14);
            fixed3 rafterC = _Tint2.rgb * 0.86;
            plank = lerp(plank, rafterC, rafter * 0.62);

            // 主梁比椽深一档，是天花上唯一强对比的线条
            fixed3 beamC = _Tint2.rgb * (0.76 + fbm(float2(wp.x * 0.9, wp.z * 7.0)) * 0.20);
            return lerp(plank, beamC, beam);
        }

        // 平顶望板：只有一层浅木和长向纹理，不画梁也不画椽。
        // 走廊净高 3.45 m、净宽 3 m，抬头几乎贴着顶，厅里那套 3 m 主梁 +
        // 0.3 m 椽条投在这种窄顶上是几十条线一起收向消失点，密得看不出是梁。
        // 真实馆的走廊多半就是平顶望板，安静，也不跟展品抢。
        fixed3 PlankColor(float3 wp)
        {
            fixed3 c = _Color.rgb * (1.00 + fbm(float2(wp.x * 0.55, wp.z * 0.55)) * 0.12);
            // 板缝：沿长向每 0.6 m 一道，缝很浅
            float seam = min(frac(wp.x / 0.6), 1.0 - frac(wp.x / 0.6)) * 0.6;
            float joint = 1.0 - smoothstep(0.004, 0.011, seam);
            return lerp(c, _Grout.rgb, joint * 0.28);
        }

        // 夯土墙：夯层是宽约 34 cm 的水平带，但层与层之间只差一点点，
        // 挖出来的土墙不会像木饰面那样一条一条清清楚楚，所以层缝压得很轻，
        // 靠大尺度不均和草筋出质感。
        fixed3 EarthColor(float3 wp, float3 n)
        {
            float u = WallU(wp, n);

            float layerIdx = floor(wp.y / 0.34);
            float layer = frac(wp.y / 0.34);

            fixed3 c = _Color.rgb * (0.96 + hash21(float2(layerIdx, 3.7)) * 0.08);
            c *= 0.90 + fbm(float2(u * 1.3, wp.y * 1.3)) * 0.20;
            c *= 0.97 + fbm(float2(u * 4.6, wp.y * 4.6)) * 0.09;
            c = lerp(c, _Tint2.rgb, smoothstep(0.80, 0.98, layer) * 0.20);

            float straw = step(0.988, valueNoise(float2(u * 11.0, wp.y * 11.0)));
            c = lerp(c, fixed3(0.58, 0.51, 0.36), straw * 0.35);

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
            // 一个像素在天花/地板上覆盖多少米，用来把缝隙按距离自适应加宽
            float aa = max(max(fwidth(IN.worldPos.x), fwidth(IN.worldPos.z)), 1e-4);
            // 水平面 = 1，竖直/斜面 = 0；只给天花用，别的图案不关心
            float flat = smoothstep(0.55, 0.85, abs(n.y));
            fixed3 c;

            if (_Pattern < 0.5)      c = WallColor(IN.worldPos, n);
            else if (_Pattern < 1.5) c = FloorColor(IN.worldPos, aa);
            else if (_Pattern < 2.5) c = CeilingColor(IN.worldPos, aa, flat);
            else if (_Pattern < 3.5) c = EarthColor(IN.worldPos, n);
            else                     c = PlankColor(IN.worldPos);

            fixed3 albedo = c * tint;

            half rim = 1.0 - saturate(dot(normalize(IN.viewDir), n));

            o.Albedo = albedo;
            o.Metallic = 0.0;
            o.Smoothness = _Glossiness;
            o.Alpha = 1.0;
            // 环境死角的墙面靠一点边缘光保住层次，别整面糊成一块
            o.Emission = albedo * rim * 0.10 + albedo * 0.02;
        }
        ENDCG
    }

    FallBack "Diffuse"
}
