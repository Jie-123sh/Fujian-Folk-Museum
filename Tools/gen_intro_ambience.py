#!/usr/bin/env python3
"""
门厅「序厅」背景底噪：安静、没有歌词与人声的暖色铺底。

原来的门厅挂着 amb_crowd（人群喧哗采样）：门厅是观众出生后的第一站，
一进场先听见一片喊话声，压过了开馆磬，也把「入馆」的气氛变成了菜市场。
这里改成纯合成：极低音量的暖色长音铺底 + 一点点空气感噪声，
响度压得很低（峰值约 0.30），不抢开馆磬和讲解。

循环做法：生成 26 s 后把末尾 2 s 等功率交叠到开头，得到 24 s 无缝循环。
输出：Assets/_Project/Resources/Audio/amb_intro.ogg（48 kHz 单声道 Vorbis）。
"""

import os
import subprocess
import shutil
import sys
import wave
import numpy as np

SR = 48000
OUT = "Assets/_Project/Resources/Audio"
FFMPEG = "--ffmpeg"


def noise_bed(n, seed, f_lo=180.0, f_hi=1800.0, tilt=0.0):
    """FFT 域塑形噪声：门厅的「空气声」，带 1/f^tilt 衰减。"""
    rng = np.random.default_rng(seed)
    spec = np.fft.rfft(rng.normal(0, 1, n))
    freqs = np.fft.rfftfreq(n, 1.0 / SR)
    shape = np.zeros_like(freqs)
    band = (freqs >= f_lo) & (freqs <= f_hi)
    shape[band] = 1.0 / np.power(np.maximum(freqs[band], 1.0), tilt)
    # 两端各留 8% 的软肩，避免频带边缘硬切产生铃声
    edge = (freqs > f_hi * 0.85) & (freqs <= f_hi)
    shape[edge] *= np.linspace(1.0, 0.0, int(edge.sum()))
    out = np.fft.irfft(spec * shape, n)
    return out / (np.std(out) + 1e-9)


def lfo(n, rate_hz, phase, sr=SR):
    """慢速起伏：0.55~1 之间摆，不想让长音听起来一动不动。"""
    t = np.arange(n) / sr
    return 0.55 + 0.45 * (0.5 + 0.5 * np.sin(2 * np.pi * rate_hz * t + phase))


def intro_pad():
    dur = 26.0
    n = int(SR * dur)
    t = np.arange(n) / SR

    # 暖色长音：D 大调的空五度 + 三音，音高都在低中区；
    # 每个音由两个略微失谐的正弦叠加，产生很慢的拍频（chorus），不会像电子音。
    voices = [
        (73.42, 0.50, 0.031, 0.0),    # D2
        (110.00, 0.34, 0.052, 1.3),   # A2
        (146.83, 0.30, 0.043, 2.1),   # D3
        (185.00, 0.18, 0.061, 0.7),   # F#3
        (293.66, 0.08, 0.074, 3.4),   # D4，很轻的高音泛光
    ]
    buf = np.zeros(n)
    for f, gain, rate, phase in voices:
        detune = 0.28 + 0.4 * rate * 10.0
        voice = (np.sin(2 * np.pi * (f - detune) * t)
                 + np.sin(2 * np.pi * (f + detune) * t + 0.6)) * 0.5
        buf += voice * gain * lfo(n, rate, phase)

    # 厅堂空气声：低电平、带 1/f 倾斜，只在 180~1800 Hz，像空厅里的呼吸
    air = noise_bed(n, seed=14, f_lo=180.0, f_hi=1800.0, tilt=0.85)
    buf += air * 0.045 * lfo(n, 0.023, 0.4)
    return buf


def loop_crossfade(x, xfade_s=2.0):
    """末尾 2 s 等功率交叠进开头：循环点听不出接缝。"""
    k = int(SR * xfade_s)
    a = x[:-k].copy()
    head = x[:k]
    tail = x[-k:]
    w = np.linspace(0.0, 1.0, k)
    # 等功率：cos/sin 权重，避免中段叠加处出现能量凹陷
    a[:k] = head * np.sin(w * np.pi / 2) + tail * np.cos(w * np.pi / 2)
    return a


def normalize(x, peak=0.30):
    m = np.max(np.abs(x)) + 1e-9
    return x / m * peak


def write(name, x, ffmpeg):
    x = normalize(loop_crossfade(x.astype(np.float64)))
    pcm = np.int16(np.clip(x, -1, 1) * 32767)
    wav_path = os.path.join(OUT, name + ".wav")
    ogg_path = os.path.join(OUT, name + ".ogg")
    with wave.open(wav_path, "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(SR)
        f.writeframes(pcm.tobytes())
    subprocess.run([ffmpeg, "-y", "-loglevel", "error", "-i", wav_path,
                    "-c:a", "libvorbis", "-q:a", "4", "-ar", str(SR), "-ac", "1", ogg_path],
                   check=True)
    os.remove(wav_path)
    rms = float(np.sqrt(np.mean(x * x)))
    print(f"[AUDIO] {name}.ogg  {len(x)/SR:.1f}s  peak={np.max(np.abs(x)):.2f}  rms={rms:.3f}  {os.path.getsize(ogg_path)} bytes")


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    ffmpeg = None
    if FFMPEG in sys.argv:
        ffmpeg = sys.argv[sys.argv.index(FFMPEG) + 1]
    if not ffmpeg:
        ffmpeg = shutil.which("ffmpeg") or (r"D:\oopz\ffmpeg.exe" if os.path.exists(r"D:\oopz\ffmpeg.exe") else None)
    if not ffmpeg:
        sys.exit("找不到 ffmpeg，请用 --ffmpeg 指定")
    write("amb_intro", intro_pad(), ffmpeg)
