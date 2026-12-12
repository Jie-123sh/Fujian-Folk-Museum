#!/usr/bin/env python3
"""
门厅「入馆序」的开馆磬：玩家一进馆，先听三声磬，灯在这几秒里从暗到亮。

为什么自己合成而不是找采样：磬的音高和余音长度决定了「入馆」的仪式感，
采样件的余音不是太长（盖过第一件展品的讲解）就是太短（像敲门）。
三声的节奏也写死在脚本里：两短一长，最后一声压低八度收尾。

输出：Assets/_Project/Resources/Audio/z0_bell.wav → 由 ffmpeg 转 ogg 后删除。
"""

import wave
import numpy as np

SR = 44100
OUT = "Assets/_Project/Resources/Audio"


def partials(f0, ratios, gains, dur, decay, seed_noise=0.0):
    """一个磬的余音：基频加几个非谐分音，各自按自己的衰减速度消失。"""
    n = int(SR * dur)
    t = np.arange(n) / SR
    buf = np.zeros(n)
    for r, g, d in zip(ratios, gains, decay if len(decay) == len(ratios) else [decay] * len(ratios)):
        buf += np.sin(2 * np.pi * f0 * r * t) * g * np.exp(-t / d)
    # 一点点敲击噪声让起音不那么"电子"
    if seed_noise > 0:
        rng = np.random.default_rng(7)
        buf += rng.normal(0, 1, n) * np.exp(-t / 0.012) * seed_noise
    return buf


def echo(x, delay_s, gain, taps=2):
    """简易回声：磬在空厅里的拖尾。"""
    d = int(SR * delay_s)
    out = np.copy(x)
    for i in range(1, taps + 1):
        out[d * i:] += x[: len(x) - d * i] * (gain ** i)
    return out


def bell():
    dur = 9.0
    buf = np.zeros(int(SR * dur))

    def place(x, t0, g):
        s = int(SR * t0)
        buf[s: s + len(x)] += x * g

    # 两短一长：前两声亮、余音短，第三声低八度、拖得长
    s_short = partials(520, [1.0, 2.76, 5.40], [1.0, 0.35, 0.12], 2.2,
                       [0.9, 0.45, 0.25], seed_noise=0.25)
    s_long = partials(260, [1.0, 2.76, 5.40], [1.0, 0.30, 0.10], 4.5,
                      [1.8, 0.9, 0.4], seed_noise=0.25)

    place(echo(s_short, 0.16, 0.30), 0.15, 0.42)
    place(echo(s_short, 0.16, 0.30), 2.05, 0.42)
    place(echo(s_long, 0.16, 0.30), 4.05, 0.55)
    return buf


def edge_fade(x, sec=0.05):
    n = int(SR * sec)
    x[:n] *= np.linspace(0, 1, n)
    x[-n:] *= np.linspace(1, 0, n)
    return x


def normalize(x, peak=0.85):
    m = np.max(np.abs(x)) + 1e-9
    return x / m * peak


def write(name, x):
    x = normalize(edge_fade(x.astype(np.float64)))
    pcm = np.int16(np.clip(x, -1, 1) * 32767)
    with wave.open(f"{OUT}/{name}.wav", "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(SR)
        f.writeframes(pcm.tobytes())
    print(f"{name}.wav  {len(x)/SR:.2f}s")


if __name__ == "__main__":
    import os
    os.makedirs(OUT, exist_ok=True)
    write("z0_bell", bell())
