#!/usr/bin/env python3
"""
山厅（Z1 闽西客家）五件器物的近距离音效合成。

为什么不用 CC0 采样：器物的声音要跟「刷了同一套色板」的模型一样可控——
夯杵的闷响要多低、研磨要多粗糙，采样件里找不到能对上号的，
而错一个音色，观众听到的是「别人的展馆」。这里是纯合成，来源登记为自建。

每个片段都做成一进范围就能循环的短纹理，不写旋律、不加人声，
避免跟厅级环境声（山风）抢频段。

输出：Assets/_Project/Resources/Audio/z1_*.wav → 由 ffmpeg 转 ogg。
"""

import wave
import numpy as np

SR = 44100
OUT = "Assets/_Project/Resources/Audio"


def envelope(n, attack=0.005, decay=0.4, sr=SR):
    """快速起音 + 指数衰减，用来做敲击类。"""
    t = np.arange(n) / sr
    a = np.clip(t / max(attack, 1e-4), 0, 1)
    return a * np.exp(-t / max(decay, 1e-4))


def noise(n, seed):
    rng = np.random.default_rng(seed)
    return rng.normal(0, 1, n)


def lowpass(x, cutoff, sr=SR):
    """一阶 IIR 低通，够用且不用 scipy。"""
    a = np.exp(-2 * np.pi * cutoff / sr)
    y = np.empty_like(x)
    acc = 0.0
    for i, v in enumerate(x):
        acc = a * acc + (1 - a) * v
        y[i] = acc
    return y


def highpass(x, cutoff, sr=SR):
    return x - lowpass(x, cutoff, sr)


def bandpass(x, low, high, sr=SR):
    return lowpass(highpass(x, low, sr), high, sr)


def place(buf, clip, at, gain=1.0):
    """把片段叠到缓冲里，超界截断。"""
    i = int(at * SR)
    n = min(len(clip), len(buf) - i)
    if n > 0:
        buf[i:i + n] += clip[:n] * gain


def edge_fade(x, ms=15, sr=SR):
    """首尾淡入淡出，循环接缝处不出咔哒声。"""
    k = int(sr * ms / 1000)
    if len(x) < 2 * k:
        return x
    r = np.linspace(0, 1, k)
    x[:k] *= r
    x[-k:] *= r[::-1]
    return x


def normalize(x, peak=0.85):
    m = np.max(np.abs(x))
    return x * (peak / m) if m > 1e-9 else x


def write(name, x):
    x = normalize(edge_fade(x.astype(np.float64)))
    pcm = np.int16(np.clip(x, -1, 1) * 32767)
    with wave.open(f"{OUT}/{name}.wav", "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(SR)
        f.writeframes(pcm.tobytes())
    print(f"{name}.wav  {len(x)/SR:.2f}s")


def rammer():
    """夯杵落土：两次闷响，低频为主，土屑落地作尾音。"""
    dur = 4.0
    buf = np.zeros(int(SR * dur))
    for at, gain in ((0.18, 1.0), (2.15, 0.72)):
        n = int(SR * 0.9)
        t = np.arange(n) / SR
        # 55 Hz 主体，带一点点 110 Hz 让杵头有「石」的硬度
        body = np.sin(2 * np.pi * 55 * t) * 0.8 + np.sin(2 * np.pi * 110 * t) * 0.22
        thud = body * envelope(n, 0.004, 0.28)
        grit = lowpass(noise(n, int(at * 100)), 900) * envelope(n, 0.002, 0.09) * 0.5
        place(buf, thud + grit, at, gain)
        # 土屑：闷响后 0.15 秒起的细碎噪声
        n2 = int(SR * 0.5)
        dust = highpass(noise(n2, 7), 2200) * envelope(n2, 0.01, 0.18) * 0.10
        place(buf, dust, at + 0.14, gain)
    return buf


def grind():
    """擂茶研磨：连续的粗颗粒摩擦，3.6 次/秒的往复调制。"""
    dur = 4.0
    n = int(SR * dur)
    t = np.arange(n) / SR
    base = bandpass(noise(n, 11), 280, 2600)
    # 往复调制：不是正弦，取 0..1 的尖峰，模拟一下推一下的力道
    mod = np.clip(np.sin(2 * np.pi * 3.6 * t), 0, 1) ** 0.6
    body = base * mod
    # 低频「沙沙」的底子，避免只有高频像在刮玻璃
    body += lowpass(noise(n, 12), 400) * 0.25 * mod
    return body * 0.9


def cloth():
    """蓝衫布料：三段稀疏的摩擦，不是连续噪声。"""
    dur = 3.0
    buf = np.zeros(int(SR * dur))
    for at, gain in ((0.25, 0.9), (1.3, 0.55), (2.05, 0.75)):
        n = int(SR * 0.55)
        swish = highpass(noise(n, int(at * 50) + 3), 1800)
        # 两段包络叠加，做出「抖一下再抖一下」的手感
        t = np.arange(n) / SR
        env = np.exp(-t / 0.16) + 0.6 * np.exp(-np.maximum(t - 0.18, 0) / 0.10)
        place(buf, swish * env * 0.35, at, gain)
    return buf


def box():
    """族谱箱：木扣一声，加轻微的木轴吱呀。"""
    dur = 3.0
    buf = np.zeros(int(SR * dur))
    n = int(SR * 0.6)
    t = np.arange(n) / SR
    knock = (np.sin(2 * np.pi * 190 * t) * 0.6 + np.sin(2 * np.pi * 330 * t) * 0.35) * envelope(n, 0.002, 0.13)
    knock += lowpass(noise(n, 5), 1400) * envelope(n, 0.001, 0.05) * 0.4
    place(buf, knock, 0.35, 1.0)
    # 吱呀：频率缓慢下滑的窄带噪声，很轻
    n2 = int(SR * 1.1)
    t2 = np.arange(n2) / SR
    creak = np.sin(2 * np.pi * (620 - 260 * t2) * t2) * 0.12 * envelope(n2, 0.08, 0.45)
    place(buf, creak, 1.25, 0.8)
    return buf


def bamboo():
    """竹编谷箩：篾条互相摩擦的细碎声，加一次轻磕。"""
    dur = 3.5
    n = int(SR * dur)
    rustle = highpass(noise(n, 21), 2600) * 0.18
    # 疏密不匀：用随机包络让篾条听起来是一根一根蹭
    rng = np.random.default_rng(22)
    env = lowpass(np.abs(rng.normal(0, 1, n)), 60)
    env = np.clip(env / (np.max(env) + 1e-9), 0, 1) ** 1.5
    buf = rustle * env
    # 竹子的中频「咚咚」，很轻
    n2 = int(SR * 0.4)
    t2 = np.arange(n2) / SR
    tap = np.sin(2 * np.pi * 420 * t2) * envelope(n2, 0.002, 0.07) * 0.30
    place(buf, tap, 1.1, 1.0)
    return buf


if __name__ == "__main__":
    import os
    os.makedirs(OUT, exist_ok=True)
    write("z1_rammer", rammer())
    write("z1_grind", grind())
    write("z1_cloth", cloth())
    write("z1_box", box())
    write("z1_bamboo", bamboo())
