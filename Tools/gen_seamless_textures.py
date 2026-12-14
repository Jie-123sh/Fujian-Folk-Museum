# -*- coding: utf-8 -*-
"""
C1 无缝贴图 5 种 —— 用 numpy 程序合成，自建，无外部采样。

平铺无接缝的原理：所有噪声都用周期格点插值（格点下标对 cells 取模），
图案公式本身在 x / y 两个方向都是周期的，所以任意平移整数边长后严丝合缝，
不需要靠镜像或羽化"凑"出接缝。

输出到 Assets/_Project/Art/Textures/Generated/：
  Seamless_Plaster.png     白灰墙   —— 墙板主体（对应 Surface 图案 0）
  Seamless_FloorTile.png   青灰方砖 —— 地面（对应 Surface 图案 1）
  Seamless_WoodPlank.png   穿斗木构 —— 梁椽、平顶望板（对应 Surface 图案 2/4）
  Seamless_RammedEarth.png 夯土墙   —— 土楼墙（对应 Surface 图案 3）
  Seamless_RedBrick.png    闽南红砖 —— 墙裙（对应 Surface 图案 0 的砖裙）
预览图写到 fj-museum/c1-textures/preview/（不进仓库）。

用法: python Tools/gen_seamless_textures.py
"""
import os
import sys

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(HERE)
OUT_DIR = os.path.join(REPO, "Assets", "_Project", "Art", "Textures", "Generated")
PREVIEW_DIR = os.path.abspath(os.path.join(HERE, "..", "..", "c1-textures", "preview"))

SIZE = 1024


def _smooth(t):
    return t * t * (3.0 - 2.0 * t)


def _grid_axis(n, cells):
    """返回 (i0, i1, t)，i0/i1 已对 cells 取模 —— 这就是平铺无缝的关键。"""
    u = np.arange(n, dtype=np.float32) * cells / n
    i0 = np.floor(u).astype(np.int32)
    t = _smooth(u - i0)
    return i0 % cells, (i0 + 1) % cells, t


def vnoise(rows, cols, n=1, cells=4, seed=0, cells_y=None, cells_x=None):
    """periodic value noise：格点在 cells_y×cells_x 上循环，i0/i1 取模。"""
    rng = np.random.default_rng(seed)
    cy = int(max(1, cells_y if cells_y else cells))
    cx = int(max(1, cells_x if cells_x else cells))
    g = rng.random((cy, cx), dtype=np.float32)
    ry = np.arange(rows, dtype=np.float32) * cy / rows
    rx = np.arange(cols, dtype=np.float32) * cx / cols
    y0 = np.floor(ry).astype(np.int32)
    x0 = np.floor(rx).astype(np.int32)
    fy = _smooth(ry - y0)
    fx = _smooth(rx - x0)
    y1 = (y0 + 1) % cy
    x1 = (x0 + 1) % cx
    y0 %= cy
    x0 %= cx
    a = g[y0][:, x0]
    b = g[y0][:, x1]
    c = g[y1][:, x0]
    d = g[y1][:, x1]
    top = a + (b - a) * fx[None, :]
    bot = c + (d - c) * fx[None, :]
    return top + (bot - top) * fy[:, None]


def fbm(size, cells, octaves, seed):
    v = np.zeros((size, size), dtype=np.float32)
    amp = 1.0
    tot = 0.0
    for o in range(octaves):
        v += amp * vnoise(size, size, cells=cells * (2 ** o), seed=seed + o * 17)
        tot += amp
        amp *= 0.5
    return v / tot


def grain(size, seed, amount=0.03):
    rng = np.random.default_rng(seed)
    return (rng.random((size, size), dtype=np.float32) - 0.5) * 2.0 * amount


def _save(img, name):
    os.makedirs(OUT_DIR, exist_ok=True)
    p = os.path.join(OUT_DIR, name)
    Image.fromarray(np.clip(img * 255.0 + 0.5, 0, 255).astype(np.uint8)).save(p)
    os.makedirs(PREVIEW_DIR, exist_ok=True)
    # 2×2 平铺预览：接缝就该看不出来
    t = Image.fromarray(np.clip(img * 255.0 + 0.5, 0, 255).astype(np.uint8))
    t = t.resize((512, 512), Image.LANCZOS)
    sheet = Image.new("RGB", (1024, 1024))
    for yy in range(2):
        for xx in range(2):
            sheet.paste(t, (xx * 512, yy * 512))
    sheet.save(os.path.join(PREVIEW_DIR, name.replace(".png", "_2x2.png")))
    print(f"[TEX] {name}  {os.path.getsize(p)} bytes")


def plaster():
    S = SIZE
    mott = fbm(S, 4, 4, 11)
    fine = fbm(S, 36, 2, 12)
    # 纵向抹灰刀路：x 方向变化快、y 方向变化慢，形成竖条纹
    streak = vnoise(S, S, cells_y=4, cells_x=64, seed=13)
    base = np.array([0.865, 0.845, 0.79], dtype=np.float32)
    c = base[None, None, :] * (0.90 + 0.22 * mott[..., None]) * (0.97 + 0.06 * fine[..., None])
    c += ((streak - 0.5) * 0.035)[..., None]
    c += grain(S, 14, 0.012)[..., None]
    return c


def floor_tile():
    S = SIZE
    N = 4  # 4×4 块砖
    cell = S // N
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    ty = np.floor(yy / cell).astype(np.int32) % N
    tx = np.floor(xx / cell).astype(np.int32) % N
    ly = yy - np.floor(yy / cell) * cell
    lx = xx - np.floor(xx / cell) * cell
    # 砖缝：到最近网格线的距离，8 px 半宽
    gy = np.minimum(ly, cell - 1 - ly)
    gx = np.minimum(lx, cell - 1 - lx)
    edge = np.minimum(gx, gy)
    grout = edge < 7.0

    # 每块砖单独一个明暗（periodic 的格点值）
    tile_tone = vnoise(N, N, cells=N, seed=31)[ty, tx]
    n = fbm(S, 8, 3, 32)
    # 参考 Surface 的青灰方砖色 #8A867C
    base = np.array([0.545, 0.535, 0.495], dtype=np.float32)
    c = base[None, None, :] * (0.86 + 0.22 * n[..., None]) * (0.90 + 0.18 * tile_tone[..., None])
    # 砖面磨边：靠近缝处压暗一点
    shade = np.clip(1.0 - (edge - 7.0) / 26.0, 0.0, 1.0) * 0.10
    c *= (1.0 - shade)[..., None]
    # 砖缝
    grout_col = np.array([0.30, 0.29, 0.265], dtype=np.float32)
    c[grout] = grout_col * (0.85 + 0.3 * n[grout][:, None])
    c += grain(S, 33, 0.010)[..., None]
    return c


def wood_plank():
    S = SIZE
    N = 4  # 4 条板
    cell = S // N
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    pi = np.floor(yy / cell).astype(np.int32) % N
    ly = yy - np.floor(yy / cell) * cell
    # 板缝
    seam = np.minimum(ly, cell - 1 - ly) < 4.0
    # 木纹：沿 x 拉长（y 方向变化快、x 方向变化慢）的各向异性噪声
    grain_long = (vnoise(S, S, cells_y=48, cells_x=6, seed=42) * 0.55
                  + vnoise(S, S, cells_y=128, cells_x=10, seed=43) * 0.30
                  + vnoise(S, S, cells_y=32, cells_x=4, seed=44) * 0.15)
    plank_tone = vnoise(N, 1, cells=N, seed=45)[pi, 0]
    # 参考 Surface 的穿斗木色 #A89676
    base = np.array([0.66, 0.59, 0.465], dtype=np.float32)
    c = base[None, None, :] * (0.80 + 0.32 * grain_long[..., None])
    c *= (0.90 + 0.20 * plank_tone[..., None])
    # 木节：稀疏暗斑（周期格点）
    knots = vnoise(S, S, cells=6, seed=46)
    knot_mask = np.clip((knots - 0.86) / 0.10, 0.0, 1.0)
    c *= (1.0 - 0.35 * knot_mask)[..., None]
    # 板缝压深
    c[seam] *= 0.35
    c += grain(S, 47, 0.010)[..., None]
    return c


def rammed_earth():
    S = SIZE
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    # 夯层：用周期函数构造水平层带（周期 = 整数条层）
    layers = 10
    band = 0.5 + 0.5 * np.sin(yy / S * np.pi * 2.0 * layers + 0.6 * np.sin(xx / S * np.pi * 2.0))
    band2 = 0.5 + 0.5 * np.sin(yy / S * np.pi * 2.0 * (layers * 2) + 1.3)
    n_lo = fbm(S, 6, 4, 51)
    n_hi = fbm(S, 40, 2, 52)
    # 参考 Surface 的夯土色 #C4A377
    base = np.array([0.77, 0.645, 0.47], dtype=np.float32)
    dark = np.array([0.60, 0.49, 0.35], dtype=np.float32)
    layer_t = np.clip(band * 0.6 + band2 * 0.25 + 0.15, 0, 1)
    c = base[None, None, :] * (1.0 - layer_t[..., None] * 0.35) \
        + dark[None, None, :] * (layer_t[..., None] * 0.35)
    c *= (0.86 + 0.28 * n_lo[..., None]) * (0.96 + 0.08 * n_hi[..., None])
    # 草茎：稀疏短亮条（周期包裹）
    rng = np.random.default_rng(53)
    straw = np.zeros((S, S), dtype=np.float32)
    for _ in range(140):
        y = int(rng.integers(0, S))
        x = int(rng.integers(0, S))
        ln = int(rng.integers(4, 16))
        ang = rng.uniform(-0.6, 0.6)
        for k in range(ln):
            yy2 = int(y + np.sin(ang) * k) % S
            xx2 = int(x + np.cos(ang) * k) % S
            straw[yy2, xx2] = 1.0
    c = c * (1.0 - straw[..., None] * 0.5) + np.array([0.84, 0.76, 0.55], dtype=np.float32) * (straw[..., None] * 0.5)
    c += grain(S, 54, 0.012)[..., None]
    return c


def red_brick():
    S = SIZE
    rows = 8
    bh = S // rows
    bw = 256  # 4 块/皮
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    row = np.floor(yy / bh).astype(np.int32) % rows
    off = (row % 2) * (bw // 2)
    xr = (xx + off) % (bw * (S // bw))  # 保证周期
    col = np.floor(xr / bw).astype(np.int32) % 4
    ly = yy - np.floor(yy / bh) * bh
    lx = xr - np.floor(xr / bw) * bw
    m = 6.0
    edge = np.minimum(np.minimum(ly, bh - 1 - ly), np.minimum(lx, bw - 1 - lx))
    mortar = edge < m
    # 每块砖的明暗（周期格点）
    tone_rng = np.random.default_rng(61)
    tones = tone_rng.random((rows, 4), dtype=np.float32)
    tone = tones[row, col]
    n = fbm(S, 12, 3, 62)
    # 参考 #97432E
    base = np.array([0.60, 0.265, 0.185], dtype=np.float32)
    c = base[None, None, :] * (0.82 + 0.28 * n[..., None]) * (0.86 + 0.24 * tone[..., None])
    # 砖面细裂/斑点
    spot = fbm(S, 70, 1, 63)
    c *= (0.94 + 0.12 * spot[..., None])
    # 砂浆缝
    mortar_col = np.array([0.62, 0.58, 0.50], dtype=np.float32)
    c[mortar] = mortar_col * (0.85 + 0.25 * n[mortar][:, None])
    c += grain(S, 64, 0.011)[..., None]
    return c


def main():
    jobs = [
        ("Seamless_Plaster.png", plaster),
        ("Seamless_FloorTile.png", floor_tile),
        ("Seamless_WoodPlank.png", wood_plank),
        ("Seamless_RammedEarth.png", rammed_earth),
        ("Seamless_RedBrick.png", red_brick),
    ]
    for name, fn in jobs:
        img = fn()
        _save(img, name)
    print("[TEX] done")


if __name__ == "__main__":
    main()
