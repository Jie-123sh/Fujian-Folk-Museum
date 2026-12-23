#!/usr/bin/env python
# -*- coding: utf-8 -*-
"""《山海八闽》介绍片四条轨混音：旁白 / 配乐床 / 环境床 / 动作器物音。

照《博物馆介绍片_大纲》§5.2–§5.8 的时间码与电平，在 numpy 里按样本拼轨，
再交给 ffmpeg 做 loudnorm 并合回无声画面。

用法：
    python Tools/mix_film_audio.py            # 出 Tools/film_audio/master.wav + 带音轨 mp4
    python Tools/mix_film_audio.py --dry      # 只出 wav，不合视频
"""
import json
import os
import subprocess
import sys
import wave

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
PROJ = os.path.dirname(HERE)
AUD = os.path.join(HERE, "film_audio")
NAR = os.path.join(AUD, "narration")
SFX = os.path.join(AUD, "sfx")
AMB = os.path.join(PROJ, "Assets", "_Project", "Resources", "Audio")
FS = 48000
TOTAL = 281.30

VIDEO_DIR = os.path.join(PROJ, "..", "..", "03_Submission", "03_Video", "english")
VIDEO = os.path.join(VIDEO_DIR, "ShanhaiBamin_walkthrough_full_english.mp4")
MASTER = os.path.join(AUD, "master.wav")


def ffmpeg_exe():
    cand = os.path.join(os.environ.get("LOCALAPPDATA", ""), "Microsoft", "WinGet", "Packages")
    if os.path.isdir(cand):
        for root, _dirs, files in os.walk(cand):
            if "ffmpeg.exe" in files:
                return os.path.join(root, "ffmpeg.exe")
    return "ffmpeg"


FF = ffmpeg_exe()


def decode(path, stereo=True):
    """任意音频 → float32 (n, 2) @48k。"""
    cmd = [FF, "-v", "error", "-i", path, "-f", "f32le", "-ac", "2" if stereo else "1",
           "-ar", str(FS), "-"]
    raw = subprocess.run(cmd, capture_output=True, check=True).stdout
    x = np.frombuffer(raw, dtype="<f4").astype(np.float64)
    if stereo:
        return x.reshape(-1, 2)
    return np.repeat(x.reshape(-1, 1), 2, axis=1)


def n_of(t):
    return int(round(t * FS))


def ramp(arr, t0, t1, v0, v1, base=1.0):
    """在 arr（长度=总样本，时间轴=全片）上把 [t0,t1] 线性从 v0 拉到 v1。"""
    i0, i1 = max(0, n_of(t0)), min(len(arr), n_of(t1))
    if i1 > i0:
        arr[i0:i1] = np.linspace(v0, v1, i1 - i0, dtype=np.float64)


def tile(x, need, xfade=0.05):
    """把短素材无缝拼到 need 长（接缝处交叉淡化）。"""
    if len(x) >= need:
        return x[:need].copy()
    k = int(xfade * FS)
    out = np.zeros((need, 2))
    pos = 0
    while pos < need:
        seg = x[: min(len(x), need - pos)]
        end = pos + len(seg)
        if pos > 0 and k > 0 and len(seg) > k:
            w = np.linspace(0, 1, k).reshape(-1, 1)
            seg = seg.copy()
            seg[:k] = seg[:k] * w + x[-k:][::-1][:k] * (1 - w) * 0  # 只留本段，避免叠前段尾
        out[pos:end] += seg
        pos = end
    return out


def place(dst, clip, t, gain=1.0, fin=0.0, fout=0.0):
    """把 clip 叠到 dst 的 t 秒处；fin/fout 为秒。"""
    i = n_of(t)
    n = len(clip)
    if i >= len(dst):
        return
    n = min(n, len(dst) - i)
    c = clip[:n].copy()
    if fin > 0:
        m = min(n, n_of(fin))
        c[:m] *= np.linspace(0, 1, m).reshape(-1, 1)
    if fout > 0:
        m = min(n, n_of(fout))
        c[n - m:] *= np.linspace(1, 0, m).reshape(-1, 1)
    dst[i:i + n] += c * gain


def db(v):
    return 10 ** (v / 20.0)


def warp_to_cut(x):
    """把按剧本时间（§5.3）铺好的音轨，映射到实际录出来的段切点时间轴上。

    每段实际帧数总比整数秒多 1-2 帧，累计到片尾会差 0.4 s 左右；
    按 Tools/film_audio/cut_points.json 的 planned/actual 分段线性映射，声画就对齐了。
    """
    p = os.path.join(AUD, "cut_points.json")
    if not os.path.exists(p):
        return x
    cp = json.load(open(p, encoding="utf-8"))
    P = np.array(cp["planned"], dtype=np.float64)
    A = np.array(cp["actual"], dtype=np.float64)
    n_out = int(round(A[-1] * FS))
    t = np.arange(n_out) / FS
    src = np.empty_like(t)
    for k in range(len(P) - 1):
        m = (t >= A[k]) & (t < A[k + 1])
        if not m.any():
            continue
        src[m] = P[k] + (t[m] - A[k]) * (P[k + 1] - P[k]) / (A[k + 1] - A[k])
    src[t >= A[-1]] = P[-1]
    idx = src * FS
    i0 = np.clip(idx.astype(np.int64), 0, len(x) - 2)
    frac = (idx - i0).reshape(-1, 1)
    return x[i0] * (1 - frac) + x[i0 + 1] * frac


def main():
    cues = json.load(open(os.path.join(AUD, "narration_cues.json"), encoding="utf-8"))
    N = n_of(TOTAL)
    t = np.arange(N) / FS

    # ---------- 旁白 ----------
    nar = np.zeros((N, 2))
    for c in cues:
        p = os.path.join(NAR, c["id"] + ".mp3")
        if not os.path.exists(p):
            print("缺旁白", c["id"])
            continue
        place(nar, decode(p), c["start"], 1.0, fin=0.05, fout=0.10)

    # ---------- 旁白压底的包络（音乐/环境共用）：0.18→0.10 即 ×0.556 ----------
    duck = np.ones(N)
    for c in cues:
        s, e = c["start"], c["end"]
        a0, a1 = n_of(s), n_of(s + 0.2)
        b1, b2 = n_of(e + 0.5), n_of(e + 1.1)
        duck[a0:a1] = np.minimum(duck[a0:a1], np.linspace(1.0, 0.556, max(1, a1 - a0)))
        duck[a1:b1] = np.minimum(duck[a1:b1], 0.556)
        duck[b1:b2] = np.minimum(duck[b1:b2], np.linspace(0.556, 1.0, max(1, b2 - b1)))
    amb_duck = 1.0 - (1.0 - duck) * (1.0 - db(-3.0)) / (1.0 - 0.556)  # 环境只压 3 dB
    amb_duck = np.clip(amb_duck, db(-3.0), 1.0)

    # ---------- 环境床（§5.4） ----------
    amb = np.zeros((N, 2))

    def amb_seg(t0, t1, name, level, fin=1.5, fout=1.5, shape=None):
        clip = tile(decode(os.path.join(AMB, name + ".ogg")), n_of(t1 - t0))
        g = np.full(len(clip), level)
        if shape is not None:
            g *= shape(len(clip))
        clip = clip * g.reshape(-1, 1)
        place(amb, clip, t0, 1.0, fin=fin, fout=fout)

    def cold_sea(n):
        tt = np.arange(n) / FS
        g = np.full(n, 0.28)
        i0, i1 = n_of(0.8), n_of(3.5)
        g[i0:i1] = np.linspace(0.28, 0.16, i1 - i0)
        g[i1:] = 0.16
        return g

    def tide(n):
        tt = np.arange(n) / FS + 147.0
        g = np.full(n, 0.28)
        g = np.where((tt >= 177.5) & (tt < 180.5), 0.28 + (0.10 - 0.28) * (tt - 177.5) / 3.0, g)
        g = np.where((tt >= 180.5) & (tt < 182.5), 0.10, g)
        g = np.where((tt >= 182.5) & (tt < 185.5), 0.10 + (0.28 - 0.10) * (tt - 182.5) / 3.0, g)
        g = np.where(tt >= 185.5, 0.28, g)
        return g

    def fire_bump(n):
        tt = np.arange(n) / FS + 76.0
        g = np.ones(n)
        m = (tt > 84.0) & (tt < 88.5)
        g[m] = 1.0 + 0.41 * np.clip(1 - np.abs(tt[m] - 86.2) / 2.2, 0, 1)
        return g

    amb_seg(0.00, 3.70, "amb_sea", 1.0, fin=0.05, fout=0.15, shape=cold_sea)
    amb_seg(5.00, 30.00, "amb_intro", 0.28, fin=0.50, fout=1.50)
    amb_seg(28.50, 73.50, "amb_wind", 0.26, fin=1.50, fout=1.50)
    amb_seg(71.50, 78.50, "amb_rain", 0.28, fin=1.50, fout=1.50)
    amb_seg(76.00, 110.50, "amb_fire", 0.28, fin=1.50, fout=1.50, shape=fire_bump)
    amb_seg(108.50, 113.00, "amb_rain", 0.28, fin=1.50, fout=1.50)
    amb_seg(111.00, 145.50, "amb_wind", 0.16, fin=1.50, fout=1.50)  # 厝厅：天井过风，不用 amb_crowd（像人声）
    amb_seg(143.00, 148.00, "amb_rain", 0.28, fin=1.50, fout=1.50)
    amb_seg(147.00, 194.00, "amb_sea", 1.0, fin=1.50, fout=2.50, shape=tide)
    amb_seg(211.00, 241.00, "amb_intro", 0.15, fin=2.00, fout=1.50)  # 商店：室内底噪，不用 amb_crowd（像人声）
    amb_seg(239.00, 246.00, "amb_rain", 0.28, fin=1.50, fout=1.50)
    amb_seg(243.50, TOTAL, "amb_intro", 0.28, fin=1.50, fout=1.50)
    amb_seg(255.00, TOTAL, "amb_wind", 0.08, fin=2.00, fout=1.00)
    amb *= amb_duck.reshape(-1, 1)

    # ---------- 配乐床（§5.5） ----------
    mus = np.zeros((N, 2))
    a = tile(decode(os.path.join(AMB, "music_a.ogg")), n_of(192.0 - 9.5))
    g = np.full(len(a), 0.18)
    ga = np.arange(len(a)) / FS + 9.5
    g = np.where(ga > 190.6, 0.18 * np.clip((192.0 - ga) / 1.4, 0, 1), g)
    place(mus, a * g.reshape(-1, 1), 9.5, 1.0, fin=1.50)
    b = tile(decode(os.path.join(AMB, "music_b.ogg")), n_of(TOTAL - 190.6))
    gb = np.arange(len(b)) / FS + 190.6
    g = np.full(len(b), 0.18)
    g = np.where((gb >= 192.0) & (gb < 193.0), 0.18 + 0.12 * (gb - 192.0), g)
    g = np.where((gb >= 193.0) & (gb < 210.0), 0.30, g)
    g = np.where((gb >= 210.0) & (gb < 211.0), 0.30 - 0.12 * (gb - 210.0), g)
    g = np.where(gb >= 274.0, 0.18 * np.clip((279.0 - gb) / 5.0, 0, 1), g)
    place(mus, b * g.reshape(-1, 1), 190.6, 1.0, fin=1.40)
    mus *= duck.reshape(-1, 1)

    # ---------- 动作 / 器物音（§5.6） ----------
    sfx = np.zeros((N, 2))
    cache = {}

    def s(name, t, gain_db=0.0, fin=0.0, fout=0.0):
        if name not in cache:
            p = os.path.join(SFX, name + ".wav")
            if not os.path.exists(p):
                p = os.path.join(AMB, name + ".ogg")
            cache[name] = decode(p)
        place(sfx, cache[name], t, db(gain_db), fin=fin, fout=fout)

    def steps(t0, count, gap, gain_db, variant_from=0):
        for i in range(count):
            s("step_%d" % (1 + (variant_from + i) % 3), t0 + i * gap, gain_db)

    s("wheel_crank", 0.80, -10)
    s("wheel_crank", 2.00, -10)
    s("z0_bell", 4.60, 0, fout=0.3)
    for tt in (16.2, 17.4, 18.6):
        s("ui_blip", tt, -16)
    for tt in (19.0, 20.6):
        s("ui_panel", tt, -14)
    s("ui_card", 22.30, -12)
    steps(23.2, 4, 1.2, -22)
    steps(29.2, 3, 1.3, -22, 1)
    s("z1_rammer", 42.0, -6)
    s("z1_rammer", 42.8, -3)
    s("ui_pick", 49.5, -12)
    s("ui_put", 57.5, -12)
    s("z1_grind", 62.0, -6)
    s("z1_grind", 65.0, -3)
    steps(68.5, 3, 1.4, -22, 2)
    steps(73.0, 5, 1.0, -24)
    s("z2_roaster", 85.5, -7.5)
    s("z2_roaster", 88.0, -3)
    s("z2_bowl", 91.5, -7.5)
    s("z2_bowl", 96.5, -3)
    s("z2_bowl", 102.5, -7.5)
    steps(103.6, 5, 1.45, -22, 1)
    steps(110.6, 4, 1.3, -22, 2)
    s("z3_brick", 122.5, -7.5)
    s("z3_brick", 124.0, -3)
    s("z3_ridge", 128.5, -7.5)
    s("z3_ridge", 133.0, -4.5)
    s("z3_ridge", 138.5, -7.5)
    steps(139.2, 9, 1.15, -22)
    s("wheel_crank", 175.5, -10)
    s("wheel_crank", 177.2, -10)
    s("wheel_crank", 182.5, -10)
    s("wheel_crank", 184.2, -10)
    steps(188.2, 6, 1.45, -22, 1)
    steps(211.4, 3, 1.4, -22)
    s("ui_pick", 216.5, -12)
    s("ui_thud", 218.0, -18)
    s("ui_pick", 220.0, -12)
    s("ui_thud", 221.5, -15)
    s("ui_pick", 223.2, -12)
    s("ui_thud", 224.7, -12)
    s("ui_scan", 228.0, -10)
    s("ui_pay", 233.0, -10)
    steps(238.6, 7, 0.85, -22, 2)
    s("ui_tele", 244.5, -10)
    s("ui_switch", 251.0, -10)
    s("ui_switch", 254.0, -10)
    s("ui_blip_low", 260.5, -16)
    s("ui_blip_low", 263.5, -16)

    master = nar + amb + mus + sfx
    master = warp_to_cut(master)
    peak = float(np.max(np.abs(master)))
    print("旁白/环境/配乐/器物 峰值 %.3f（合计）" % peak)
    if peak > 0.98:
        master *= 0.95 / peak
        print("  已压 0.95 防削波")
    pcm = np.clip(master * 32767.0, -32768, 32767).astype("<i2")
    with wave.open(MASTER, "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(FS)
        w.writeframes(pcm.tobytes())
    print("master.wav  %.2f s  %.1f MB" % (len(master) / FS, os.path.getsize(MASTER) / 1e6))

    if "--dry" in sys.argv:
        return
    # 画面：后期烧好字幕的合成片（引擎已不出字），见 Tools/gen_film_ass.py
    pic = os.path.join(PROJ, "Builds", "film_post_full_cc.mp4")
    if not os.path.exists(pic):
        pic = os.path.join(VIDEO_DIR, "_master_silent.mp4")
    out = os.path.join(VIDEO_DIR, "_post_vo.mp4")
    cmd = [FF, "-y", "-v", "error", "-i", pic, "-i", MASTER,
           "-map", "0:v", "-map", "1:a", "-c:v", "copy",
           "-af", "loudnorm=I=-16:TP=-1.5:LRA=11", "-ar", "48000",
           "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", out]
    subprocess.run(cmd, check=True)
    print("出片:", out, "%.1f MB" % (os.path.getsize(out) / 1e6))


if __name__ == "__main__":
    main()
