#!/usr/bin/env python
# -*- coding: utf-8 -*-
"""生成《博物馆介绍片》§5.7 的待补合成音（噪声 + 正弦分音 + 指数包络）。

输出：Tools/film_audio/sfx/*.wav（48 kHz / 16 bit / 单声道），不进 Assets。
用法：python Tools/gen_film_sfx.py
"""
import os
import wave

import numpy as np

FS = 48000
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "film_audio", "sfx")


def noise(n, seed):
    return np.random.default_rng(seed).standard_normal(n).astype(np.float64)


def biquad(x, b, a):
    y = np.zeros_like(x)
    x1 = x2 = y1 = y2 = 0.0
    for i, v in enumerate(x):
        o = b[0] * v + b[1] * x1 + b[2] * x2 - a[1] * y1 - a[2] * y2
        x2, x1 = x1, v
        y2, y1 = y1, o
        y[i] = o
    return y


def bp(x, f0, q=0.9):
    w0 = 2 * np.pi * f0 / FS
    al = np.sin(w0) / (2 * q)
    b = np.array([al, 0.0, -al])
    a = np.array([1 + al, -2 * np.cos(w0), 1 - al])
    return biquad(x, b / a[0], a / a[0])


def decay(n, tau_ms, attack_ms=3.0):
    t = np.arange(n) / FS
    env = np.exp(-t / (tau_ms / 1000.0))
    at = max(1, int(attack_ms / 1000.0 * FS))
    env[:at] *= np.linspace(0.0, 1.0, at)
    return env


def tone(freq, n, tau_ms, phase=0.0):
    t = np.arange(n) / FS
    return np.sin(2 * np.pi * freq * t + phase) * decay(n, tau_ms)


def dur(s):
    return int(round(s * FS))


def write(name, x, peak=0.85):
    x = np.asarray(x, dtype=np.float64)
    m = np.max(np.abs(x)) or 1.0
    x = x / m * peak
    pcm = np.clip(x * 32767.0, -32768, 32767).astype("<i2")
    path = os.path.join(OUT, name + ".wav")
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(FS)
        w.writeframes(pcm.tobytes())
    return path, len(x) / FS


def step(seed, f0, length=0.22):
    n = dur(length)
    x = bp(noise(n, seed), f0, 1.4) * decay(n, 55, 4)
    x += 0.5 * bp(noise(n, seed + 100), f0 * 2.2, 2.0) * decay(n, 25, 2)
    x += 0.35 * np.sin(2 * np.pi * 88 * np.arange(n) / FS) * decay(n, 40, 3)
    return x


def main():
    os.makedirs(OUT, exist_ok=True)
    made = []

    made.append(write("step_1", step(11, 520, 0.20)))
    made.append(write("step_2", step(22, 680, 0.23)))
    made.append(write("step_3", step(33, 430, 0.25)))

    n = dur(0.08)
    made.append(write("ui_card", tone(1200, n, 18) + 0.8 * tone(1800, n, 14, 0.7)))

    n = dur(0.12)
    made.append(write("ui_pick", bp(noise(n, 41), 1500, 3.0) * decay(n, 22, 2)
                      + 0.3 * tone(900, n, 15)))
    made.append(write("ui_put", bp(noise(n, 42), 1200, 2.4) * decay(n, 28, 3)
                      + 0.45 * np.sin(2 * np.pi * 210 * np.arange(n) / FS) * decay(n, 30, 3)))

    n = dur(0.04)
    made.append(write("ui_blip", tone(1500, n, 9)))
    made.append(write("ui_blip_low", tone(750, n, 10)))

    n = dur(0.25)
    t = np.arange(n) / FS
    sweep = bp(noise(n, 51), 1400, 1.2) * (0.35 + 0.65 * t / t[-1]) * decay(n, 90, 60)
    made.append(write("ui_panel", sweep + 0.25 * bp(noise(n, 52), 2400, 1.5) * decay(n, 70, 80)))

    n = dur(0.12)
    x = np.zeros(n)
    for off in (0.0, 0.06):
        m = dur(0.006)
        seg = bp(noise(m, 61), 3000, 2.0) * decay(m, 1.2, 0.2)
        i = dur(off)
        x[i:i + m] += seg * (1.0 if off == 0 else 0.75)
    made.append(write("ui_switch", x))

    n = dur(0.15)
    made.append(write("ui_scan", tone(1800, n, 45)))

    n = dur(0.90)
    made.append(write("ui_pay", tone(2200, n, 300, 0.0) + 0.3 * tone(3300, n, 220, 0.4)
                      + 0.5 * tone(1100, n, 350, 1.1)))

    n = dur(0.80)
    x = noise(n, 71)
    y = np.zeros(n)
    prev = 0.0
    for i in range(n):
        f = 2000.0 * (200.0 / 2000.0) ** (i / (n - 1))
        aa = np.exp(-2 * np.pi * f / FS)
        prev = aa * prev + (1 - aa) * x[i]
        y[i] = prev
    y *= decay(n, 420, 30)
    made.append(write("ui_tele", y))

    n = dur(1.5)
    t = np.arange(n) / FS
    am = (0.5 + 0.5 * np.sin(2 * np.pi * 1.6 * t - np.pi / 2)) ** 2
    creak = (0.6 * np.sin(2 * np.pi * 105 * t) + 0.3 * np.sin(2 * np.pi * 158 * t)) * am
    creak += 0.5 * bp(noise(n, 81), 2500, 1.6) * am
    edge = np.ones(n)
    e = dur(0.05)
    edge[:e] = np.linspace(0, 1, e)
    edge[-e:] = np.linspace(1, 0, e)
    made.append(write("wheel_crank", creak * edge, 0.8))

    n = dur(0.20)
    made.append(write("ui_thud", np.sin(2 * np.pi * 155 * np.arange(n) / FS) * decay(n, 45, 2)
                      + 0.4 * bp(noise(n, 91), 190, 1.5) * decay(n, 35, 2)))

    for p, d in made:
        print("%-22s %5.2f s" % (os.path.basename(p), d))
    print("共 %d 个样本 → %s" % (len(made), OUT))


if __name__ == "__main__":
    main()
