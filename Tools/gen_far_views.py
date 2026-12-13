# -*- coding: utf-8 -*-
"""
生成两张远景图（C2《海厅/厝厅 远景》）：
  FarSea_Sky.png   2048x640  海厅北望的"海天一线"
  Skywell_Sky.png  1024x1024 厝厅天井仰视的天顶

全部 numpy 手算，不联网、不依赖任何生成服务。价值不在"画得多细"，
在于：可重跑、参数可调、真·无缝（value noise 横向按周期取值）。
"""

import os
import numpy as np
from PIL import Image, ImageFilter

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                   "repo", "Assets", "_Project", "Art", "Textures", "Generated")


# ---------- 基础噪声 ----------

def smoothstep(t):
    return t * t * (3 - 2 * t)


def quintic(t):
    # 五次曲线（C2 连续）：三次平滑在格点处只有 C1，相位一放大，
    # 每个格点边界会留一道折痕，整张图看起来像被切成一条一条
    return t * t * t * (t * (t * 6 - 15) + 10)


def vnoise(h, w, gh, gw, seed):
    """格子随机值 + 五次插值。横向取值按 gw 取模，保证左右可无缝平铺。"""
    rng = np.random.default_rng(seed)
    g = rng.random((gh + 1, gw)).astype(np.float32)
    g[-1, :] = g[0, :]  # 上下也闭合，免得天空顶部有接缝

    yy = np.arange(h, dtype=np.float32) * gh / h
    xx = np.arange(w, dtype=np.float32) * gw / w
    y0 = np.floor(yy).astype(np.int32)
    x0 = np.floor(xx).astype(np.int32)
    fy = quintic(yy - y0)
    fx = quintic(xx - x0)

    y1 = y0 + 1
    x1 = (x0 + 1) % gw

    top = g[np.ix_(y0, x0)] * (1 - fx)[None, :] + g[np.ix_(y0, x1)] * fx[None, :]
    bot = g[np.ix_(y1, x0)] * (1 - fx)[None, :] + g[np.ix_(y1, x1)] * fx[None, :]
    return (top * (1 - fy)[:, None] + bot * fy[:, None]).astype(np.float32)


def fbm(h, w, octaves, base, seed, gain=0.5):
    out = np.zeros((h, w), dtype=np.float32)
    amp = 1.0
    total = 0.0
    for o in range(octaves):
        gh = max(1, int(round(base * (2 ** o))))
        gw = max(2, int(round(gh * w / h)))
        out += amp * vnoise(h, w, gh, gw, seed + o * 131)
        total += amp
        amp *= gain
    return out / total


def tint(img, color, mask):
    """把整张图按 mask 往某个纯色拉。mask 可以是 (h,w)，也可以是 (h,1)。"""
    h, w = img.shape[:2]
    m = np.asarray(mask, dtype=np.float32)
    if m.ndim == 1:
        m = m[:, None]
    m = np.broadcast_to(m, (h, w)).astype(np.float32)[..., None]
    c = np.asarray(color, dtype=np.float32).reshape(1, 1, 3)
    return img * (1.0 - m) + c * m


def save(img, name):
    data = (np.clip(img, 0.0, 1.0) * 255.0 + 0.5).astype(np.uint8)
    path = os.path.join(OUT, name)
    os.makedirs(OUT, exist_ok=True)
    Image.fromarray(data).save(path, optimize=True)
    print(f"[IMG] {name} {data.shape[1]}x{data.shape[0]} {os.path.getsize(path)} bytes")


# ---------- 海厅：海天一线 ----------

def sky_layer(h, w):
    # 天顶深蓝 → 中段淡蓝 → 近地平线米白，三段插值，比两段更像海边天光
    v = np.linspace(0.0, 1.0, h, dtype=np.float32)  # 0 顶 1 底
    deep = np.array([0.30, 0.51, 0.66], dtype=np.float32)
    mid = np.array([0.58, 0.74, 0.85], dtype=np.float32)
    pale = np.array([0.93, 0.90, 0.83], dtype=np.float32)

    t1 = smoothstep(np.clip(v / 0.62, 0, 1))[:, None]
    t2 = smoothstep(np.clip((v - 0.62) / 0.38, 0, 1))[:, None]
    top = deep[None, :] + (mid[None, :] - deep[None, :]) * t1
    img = top + (pale[None, :] - top) * t2
    img = np.repeat(img[:, None, :], w, axis=1)

    # 云：两层低频噪声相乘，做出"成团"的块状云，而不是一层均匀的雾
    a = fbm(h, w, 4, 4, 11)
    b = fbm(h, w, 3, 7, 23)
    cloud = np.clip((a * 0.65 + b * 0.35 - 0.42) / 0.30, 0, 1)

    # 云只在离地平线 25%~85% 的高度最浓，贴地平线那一条要留白给雾；
    # 顶边 6% 也留白——远景板上沿要跟相机背景色对接，那里有云就露馅
    vv = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    band = np.exp(-((vv - 0.42) / 0.30) ** 2) * smoothstep(np.clip((vv - 0.06) / 0.10, 0, 1))
    cloud = cloud * band

    # 太阳附近的亮边：云顶比云底亮，才有体积
    glow = np.exp(-((vv - 0.30) / 0.45) ** 2)
    cloud_lit = np.clip(cloud * (0.55 + 0.75 * glow), 0, 1)
    img = tint(img, (1.0, 1.0, 1.0), cloud_lit * 0.55)

    # 地平线上的米白雾带：把海和天"粘"在一起，接缝就看不出来
    haze = np.exp(-((vv - 0.52) / 0.055) ** 2)
    img = tint(img, (0.95, 0.93, 0.87), haze * 0.62)
    return img


def sea_layer(h, w, horizon):
    # 从地平线往下 120 px 才压到近处的深色：压太快的话，
    # 紧贴地平线会留出一条亮带，看着像海面在发光
    s = np.clip((np.arange(h, dtype=np.float32) - horizon) / 120.0, 0, 1)[:, None]
    far = np.array([0.56, 0.70, 0.72], dtype=np.float32)
    near = np.array([0.13, 0.25, 0.31], dtype=np.float32)
    s3 = np.repeat(s, w, axis=1)[..., None]
    img = far.reshape(1, 1, 3) + (near.reshape(1, 1, 3) - far.reshape(1, 1, 3)) * s3
    img = np.repeat(img, 1, axis=1).astype(np.float32)

    vv = np.zeros((h, 1), dtype=np.float32)
    for y in range(h):
        if y >= horizon:
            vv[y, 0] = (y - horizon) / (h - horizon)

    waves = np.zeros((h, w), dtype=np.float32)
    for i, (freq, amp, seed) in enumerate(((16.0, 1.00, 101), (34.0, 0.45, 202), (68.0, 0.22, 303))):
        phase = (fbm(h, w, 2, 3, seed) - 0.5) * 3.0
        crest = 1.0 - np.abs(1.0 - 2.0 * np.mod(vv * freq + phase, 1.0))
        waves += amp * crest ** 3
    waves /= 1.67

    # 越远浪越平、越密；越近越粗
    wet = (vv > 0).astype(np.float32)
    amp = (0.03 + 0.55 * (1 - s)) * wet
    img = img + (waves[..., None] - 0.35) * amp[..., None] * np.array([0.16, 0.20, 0.22], dtype=np.float32)

    shade = fbm(h, w, 3, 5, 404)
    img = img * (1.0 + (shade - 0.5) * 0.28 * wet)[..., None]
    return img


def sea_scene():
    h, w = 640, 2048
    horizon = int(h * 0.515)
    img = sky_layer(h, w)

    sea = sea_layer(h, w, horizon)
    mask = (np.arange(h, dtype=np.float32) >= horizon)[:, None]
    img = np.where(mask[..., None], sea, img)

    # 远处几座岛：贴在地平线上的扁平剪影，越远越灰越透明
    yy = np.arange(h, dtype=np.float32)
    xx = np.arange(w, dtype=np.float32) / w
    isl_mask = np.zeros((h, w), dtype=np.float32)
    for i, (cx, half, height, op) in enumerate((
            (0.10, 0.055, 0.030, 0.85),
            (0.24, 0.035, 0.019, 0.70),
            (0.66, 0.048, 0.026, 0.80),
            (0.83, 0.030, 0.016, 0.60))):
        d = (xx - cx) / half
        dome = np.clip(1.0 - np.abs(d) ** 1.8, 0, 1) ** 0.55
        bump = 0.55 + 0.45 * fbm(1, w, 3, 4.0, 500 + i)[0, :]
        top = (horizon - height * h * dome * bump * 1.6).reshape(-1)
        # 只在地平线上方这一条里画岛：不加这一句，岛会一路拉到底，
        # 变成几根从天上垂到海里的灰柱子
        m = ((yy[:, None] >= top[None, :]) & (yy[:, None] <= horizon + 1.5)).astype(np.float32)
        m *= (np.abs(d) <= 1.0).astype(np.float32)[None, :]
        isl_mask = np.maximum(isl_mask, m * op)

    isl_mask = np.array(Image.fromarray((isl_mask * 255).astype(np.uint8))
                        .filter(ImageFilter.GaussianBlur(2.6)), dtype=np.float32) / 255.0
    img = tint(img, (0.52, 0.60, 0.65), isl_mask * 0.85)

    # 轻微颗粒，压掉 8bit 渐变里的台阶
    rng = np.random.default_rng(7)
    img = img + (rng.random((h, w, 1)).astype(np.float32) - 0.5) * 0.004
    return np.clip(img, 0, 1)


# ---------- 厝厅天井：仰视天顶 ----------

def skywell_scene():
    n = 1024
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    cx = cy = (n - 1) / 2.0
    r = np.sqrt(((xx - cx) / cx) ** 2 + ((yy - cy) / cy) ** 2) / 1.35
    r = np.clip(r, 0, 1)

    # 中心是天顶（最深），越靠边越淡，最后过渡到偏暖的薄雾
    zenith = np.array([0.36, 0.58, 0.74], dtype=np.float32).reshape(1, 1, 3)
    mid = np.array([0.62, 0.77, 0.87], dtype=np.float32).reshape(1, 1, 3)
    edge = np.array([0.86, 0.89, 0.90], dtype=np.float32).reshape(1, 1, 3)

    t1 = smoothstep(np.clip(r / 0.62, 0, 1))[..., None]
    t2 = smoothstep(np.clip((r - 0.62) / 0.38, 0, 1))[..., None]
    img = zenith + (mid - zenith) * t1
    img = img + (edge - img) * t2

    # 云：成团的白，中心留一点，边上密一点
    a = fbm(n, n, 4, 3, 31)
    b = fbm(n, n, 3, 6, 47)
    cloud = np.clip((a * 0.6 + b * 0.4 - 0.46) / 0.26, 0, 1)
    cloud *= (0.25 + 0.75 * smoothstep(np.clip(r / 0.85, 0, 1)))
    img = tint(img, (1.0, 1.0, 1.0), (cloud ** 1.25) * 0.55)

    # 天顶那一点最亮：天井仰视时人眼就盯着这块，稍微提亮更像"天光"
    glow = np.exp(-((r / 0.45) ** 2))
    img = img + glow[..., None] * 0.10

    rng = np.random.default_rng(9)
    img = img + (rng.random((n, n, 1)).astype(np.float32) - 0.5) * 0.004
    return np.clip(img, 0, 1)


if __name__ == "__main__":
    save(sea_scene(), "FarSea_Sky.png")
    save(skywell_scene(), "Skywell_Sky.png")
