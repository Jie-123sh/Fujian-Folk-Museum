#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
容器馆 D2：器物级音效（z2_* / z3_* / z4_*）程序合成脚本。

全是自建素材：noise + 正弦分音 + 指数衰减包络，不采外部录音。
为了循环播放不出接缝：
  - 底噪和各分音都按整周期长度构造（或整段 FFT 处理，本身是循环的）；
  - 点状事件（轻碰、滴水、铃响）用环形下标写入，尾巴自然绕回开头。
输出 48 kHz 单声道 Vorbis（ffmpeg libvorbis），与仓库里 z1_* 的用法一致。

用法：
    python Tools/gen_artifact_audio.py --ffmpeg "D:/oopz/ffmpeg.exe"
不传 --ffmpeg 时依次找 PATH 里的 ffmpeg 和 D:/oopz/ffmpeg.exe。
"""
import argparse
import os
import shutil
import subprocess
import sys
import wave

import numpy as np

SR = 48000
OUT_DIR = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
                       "Assets", "_Project", "Resources", "Audio")

# 每段 6 s：够长到不像短促 prompted 音效，又不至于在 walk 进来的一瞬间就听出循环
DUR = 6.0


def circ_noise(n, lo, hi, seed):
    """频带限定的白噪，FFT 处理天然周期，循环无接缝。"""
    rng = np.random.default_rng(seed)
    x = rng.standard_normal(n)
    spec = np.fft.rfft(x)
    freqs = np.fft.rfftfreq(n, 1.0 / SR)
    spec *= ((freqs >= lo) & (freqs <= hi)).astype(np.float64)
    y = np.fft.irfft(spec, n)
    return y / (np.max(np.abs(y)) + 1e-9)


def place(buf, sig, start):
    """环形写入：事件尾巴超过结尾会绕回开头，保证循环连续。"""
    n = len(buf)
    idx = (start + np.arange(len(sig))) % n
    np.add.at(buf, idx, sig)


def perc_tone(freq, dur, decay, phase=0.0, detune=0.0):
    t = np.arange(int(dur * SR)) / SR
    f = freq * (1.0 + detune * t / max(dur, 1e-6))
    return np.sin(2 * np.pi * np.cumsum(f) / SR + phase) * np.exp(-t / decay)


def noise_burst(dur, decay, lo, hi, seed):
    n = int(dur * SR)
    x = circ_noise(n, lo, hi, seed)
    t = np.arange(n) / SR
    return x * np.exp(-t / decay)


def jitter(seed, n):
    """把 [0,1) 抖成 -1..1，事件间隔不整齐才不像机器在响。"""
    rng = np.random.default_rng(seed)
    return rng.uniform(-1.0, 1.0, n)


def slow_lfo(n, cycles, depth, seed=1):
    rng = np.random.default_rng(seed)
    t = np.arange(n) / SR
    return 1.0 - depth * (0.5 + 0.5 * np.sin(2 * np.pi * cycles * t / DUR + rng.uniform(0, 6.28)))


# --------------------------------------------------------------------------
# 茶厅（z2_*）
# --------------------------------------------------------------------------

def tea_roaster():
    """焙茶笼：竹笼受热的轻响 + 焙坑炭火的细碎嘶声。"""
    n = int(DUR * SR)
    out = circ_noise(n, 2600, 6200, 21) * 0.035 * slow_lfo(n, 3, 0.4, 211)  # 炭火
    for i in range(7):
        t0 = int((0.6 + i * 0.75 + jitter(22 + i, 1)[0] * 0.25) % DUR * SR)
        f = 190.0 + 60.0 * np.abs(jitter(30 + i, 1)[0])
        creak = perc_tone(f, 0.22, 0.05) * 0.5 + perc_tone(f * 2.02, 0.22, 0.03) * 0.2
        creak += noise_burst(0.22, 0.03, 900, 2600, 40 + i) * 0.25
        place(out, creak * 0.07, t0)
    return out


def tea_sieve():
    """茶筛：手腕一送一收，筛面沙沙作响，偶尔磕到竹圈。"""
    n = int(DUR * SR)
    out = np.zeros(n)
    for k in range(20):  # 5 Hz 来回
        t0 = int((0.1 + k * 0.3) * SR)
        amp = 0.5 + 0.5 * np.sin(2 * np.pi * k / 10.0)
        place(out, noise_burst(0.22, 0.08, 1200, 4200, 50 + k) * 0.09 * amp, t0)
    for i in range(4):
        t0 = int((0.55 + i * 1.45 + jitter(60 + i, 1)[0] * 0.2) % DUR * SR)
        place(out, noise_burst(0.06, 0.012, 500, 1400, 70 + i) * 0.10, t0)
    return out


def jian_bowl():
    """建盏：指节轻敲盏沿，铁胎黑釉的短促金属釉响，尾音向外散。"""
    n = int(DUR * SR)
    out = np.zeros(n)
    partials = [(523.0, 0.55, 1.0), (787.0, 0.40, 0.6), (1176.0, 0.30, 0.35),
                (1569.0, 0.22, 0.22), (2093.0, 0.14, 0.12)]
    for i, base in enumerate((0.7, 3.4)):
        t0 = int((base + jitter(80 + i, 1)[0] * 0.15) % DUR * SR)
        for f, dec, amp in partials:
            place(out, perc_tone(f, 2.4, dec) * amp * 0.10, t0)
        # 敲击那一下的"哒"
        place(out, noise_burst(0.02, 0.004, 1800, 5000, 90 + i) * 0.10, t0)
    out += circ_noise(n, 300, 900, 91) * 0.008 * slow_lfo(n, 2, 0.5, 92)
    return out


def tea_pan():
    """炒茶锅：铁锅的低嗡、锅底余温里茶叶轻爆的噼啪。"""
    n = int(DUR * SR)
    t = np.arange(n) / SR
    out = (np.sin(2 * np.pi * 88.0 * t) * 0.5 + np.sin(2 * np.pi * 176.0 * t) * 0.18
           + np.sin(2 * np.pi * 263.0 * t) * 0.08) * 0.11 * slow_lfo(n, 2, 0.35, 101)
    out += circ_noise(n, 3000, 7500, 102) * 0.025 * slow_lfo(n, 4, 0.5, 103)
    for i in range(12):
        t0 = int(((i * 0.47 + jitter(110 + i, 1)[0] * 0.2) % DUR) * SR)
        place(out, noise_burst(0.015, 0.003, 1800, 4200, 120 + i) * 0.06, t0)
    return out


def tea_basket():
    """竹焙篓：篓身透风、篾条互相挤压的细碎吱呀。"""
    n = int(DUR * SR)
    out = np.zeros(n)
    for i in range(5):
        t0 = int((0.5 + i * 1.15 + jitter(130 + i, 1)[0] * 0.3) % DUR * SR)
        f = 150.0 + 50.0 * np.abs(jitter(140 + i, 1)[0])
        creak = perc_tone(f, 0.35, 0.09) * 0.35 + noise_burst(0.35, 0.08, 700, 2200, 150 + i) * 0.30
        place(out, creak * 0.09, t0)
    out += circ_noise(n, 900, 3000, 160) * 0.02 * slow_lfo(n, 3, 0.4, 161)
    return out


# --------------------------------------------------------------------------
# 厝厅（z3_*）
# --------------------------------------------------------------------------

def swallow_ridge():
    """燕尾脊：翘起的脊尾被风擦过，剪瓷贴片轻轻磕响。"""
    n = int(DUR * SR)
    out = circ_noise(n, 500, 2000, 201) * 0.022 * slow_lfo(n, 2, 0.6, 202)
    for i in range(6):
        t0 = int((0.35 + i * 0.92 + jitter(210 + i, 1)[0] * 0.25) % DUR * SR)
        base = 1350.0 + 380.0 * (i % 3)
        for f, dec, amp in ((base, 0.45, 0.07), (base * 1.51, 0.30, 0.04), (base * 2.27, 0.20, 0.02)):
            place(out, perc_tone(f, 1.6, dec) * amp, t0)
    return out


def red_brick():
    """红砖：两块砖偶尔相碰，干、闷、短，不脆。"""
    n = int(DUR * SR)
    out = np.zeros(n)
    for i in range(4):
        t0 = int((0.9 + i * 1.35 + jitter(220 + i, 1)[0] * 0.3) % DUR * SR)
        f = 300.0 + 90.0 * np.abs(jitter(230 + i, 1)[0])
        hit = perc_tone(f, 0.14, 0.03) * 0.10 + noise_burst(0.14, 0.025, 250, 1300, 240 + i) * 0.16
        place(out, hit, t0)
    out += circ_noise(n, 120, 500, 250) * 0.015 * slow_lfo(n, 1, 0.4, 251)
    return out


def courtyard_stone():
    """天井石：檐口滴水落在青石板上，回声很近。"""
    n = int(DUR * SR)
    out = np.zeros(n)
    for i in range(6):
        t0 = int((0.45 + i * 0.88 + jitter(260 + i, 1)[0] * 0.3) % DUR * SR)
        # 水滴：短促的上滑音 + 一个低频"咚"
        d = 0.10
        t = np.arange(int(d * SR)) / SR
        f = (900.0 - 420.0 * (t / d)) * (1.0 + 0.08 * np.sin(2 * np.pi * 130 * t))
        drop = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.02) * 0.09
        drop += perc_tone(180.0, 0.10, 0.03) * 0.05
        place(out, drop, t0)
        place(out, drop * 0.35, (t0 + int(0.14 * SR)) % n)
    out += circ_noise(n, 300, 1100, 270) * 0.012 * slow_lfo(n, 2, 0.5, 271)
    return out


# --------------------------------------------------------------------------
# 海厅（z4_*）
# --------------------------------------------------------------------------

def fishing_net():
    """渔网：麻线受绷的细响，远处浪头一遍遍推上来。"""
    n = int(DUR * SR)
    t = np.arange(n) / SR
    sea = circ_noise(n, 120, 900, 301) * (0.5 + 0.5 * np.sin(2 * np.pi * 2 * t / DUR + 0.4)) * 0.10
    out = sea
    for i in range(3):
        t0 = int((1.1 + i * 1.8) * SR)
        f = 130.0 + 25.0 * i
        creak = perc_tone(f, 0.45, 0.12) * 0.06 + noise_burst(0.45, 0.10, 500, 1600, 310 + i) * 0.06
        place(out, creak, t0)
    out += circ_noise(n, 2500, 6000, 320) * 0.012 * slow_lfo(n, 3, 0.6, 321)
    return out


def xunpu_headdress():
    """蟳埔女头饰：银簪与贝壳花环碰在一起，细小的叮当。"""
    n = int(DUR * SR)
    out = np.zeros(n)
    rng = np.random.default_rng(330)
    for i in range(9):
        t0 = int(rng.uniform(0, DUR) * SR)
        base = rng.choice([2100.0, 2600.0, 3150.0, 3700.0])
        amp = rng.uniform(0.03, 0.075)
        for f, dec, a in ((base, 0.35, 1.0), (base * 1.47, 0.22, 0.5), (base * 2.09, 0.15, 0.25)):
            place(out, perc_tone(f, 1.0, dec) * amp * a, t0)
    out += circ_noise(n, 1500, 4000, 331) * 0.010 * slow_lfo(n, 2, 0.5, 332)
    return out


CLIPS = {
    "z2_roaster": tea_roaster,
    "z2_sieve": tea_sieve,
    "z2_bowl": jian_bowl,
    "z2_pan": tea_pan,
    "z2_basket": tea_basket,
    "z3_ridge": swallow_ridge,
    "z3_brick": red_brick,
    "z3_stone": courtyard_stone,
    "z4_net": fishing_net,
    "z4_head": xunpu_headdress,
}


def normalize(x, peak=0.50):
    m = float(np.max(np.abs(x)))
    if m < 1e-9:
        return x
    return x * (peak / m) * 0.55  # 再压低一点：展台近场音，不该抢底噪


def write_wav(path, x):
    pcm = np.clip(x, -1.0, 1.0)
    pcm = (pcm * 32767.0).astype(np.int16)
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--ffmpeg", default=None)
    ap.add_argument("--wav-dir", default=None, help="顺便留一份 wav 便于试听")
    args = ap.parse_args()

    ffmpeg = args.ffmpeg or shutil.which("ffmpeg")
    if not ffmpeg and os.path.exists(r"D:\oopz\ffmpeg.exe"):
        ffmpeg = r"D:\oopz\ffmpeg.exe"
    if not ffmpeg:
        sys.exit("找不到 ffmpeg，请用 --ffmpeg 指定")

    os.makedirs(OUT_DIR, exist_ok=True)
    wav_dir = args.wav_dir
    if wav_dir:
        os.makedirs(wav_dir, exist_ok=True)

    for name, fn in CLIPS.items():
        x = normalize(fn())
        wav_path = os.path.join(wav_dir or os.environ.get("TEMP", "."), name + ".wav")
        write_wav(wav_path, x)
        ogg_path = os.path.join(OUT_DIR, name + ".ogg")
        subprocess.run([ffmpeg, "-y", "-loglevel", "error", "-i", wav_path,
                        "-c:a", "libvorbis", "-q:a", "4", "-ar", str(SR), "-ac", "1", ogg_path],
                       check=True)
        rms = float(np.sqrt(np.mean(x ** 2)))
        print(f"[AUDIO] {name}.ogg  {DUR:.1f}s  peak={np.max(np.abs(x)):.2f}  rms={rms:.3f}  {os.path.getsize(ogg_path)} bytes")
        if not wav_dir:
            os.remove(wav_path)


if __name__ == "__main__":
    main()
