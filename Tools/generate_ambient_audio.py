"""Generate seamless crossfaded ambient WAV loops using Python stdlib only."""

import math
import os
import random
import struct
import wave

PROJ_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
OUT_AUDIO_DIR = os.path.join(PROJ_ROOT, "Assets", "JejuCozyLoft", "Audio")
SAMPLE_RATE = 44100


def crossfade_loop(samples: list[float], fade_sec: float = 1.5) -> list[float]:
    n = len(samples)
    fade_len = min(int(fade_sec * SAMPLE_RATE), n // 4)
    out = list(samples)
    for i in range(fade_len):
        alpha = i / float(fade_len)
        tail_idx = n - fade_len + i
        blended = samples[i] * alpha + samples[tail_idx] * (1.0 - alpha)
        out[i] = blended
        out[tail_idx] = samples[tail_idx] * alpha + samples[i] * (1.0 - alpha)
    return out


def save_mono_wav(path: str, samples: list[float], peak: float = 0.65) -> None:
    mx = max((abs(s) for s in samples), default=1e-6)
    scale = (32767.0 * peak) / max(mx, 1e-6)
    pcm = bytearray()
    for s in samples:
        v = max(-32767, min(32767, int(s * scale)))
        pcm.extend(struct.pack("<h", v))
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SAMPLE_RATE)
        wf.writeframes(bytes(pcm))
    print(f"[Audio] Wrote {os.path.basename(path)} ({os.path.getsize(path) // 1024} KB)")


def gen_rain(duration_sec: float = 12.0) -> list[float]:
    rng = random.Random(42)
    n = int(duration_sec * SAMPLE_RATE)
    buf = [0.0] * n
    lp1 = 0.0
    lp2 = 0.0
    for i in range(n):
        white = rng.uniform(-1.0, 1.0)
        lp1 = lp1 * 0.94 + white * 0.06
        lp2 = lp2 * 0.80 + white * 0.20
        slow_mod = 0.88 + 0.12 * math.sin(2.0 * math.pi * i / (SAMPLE_RATE * 6.0))
        buf[i] = (lp1 * 0.65 + lp2 * 0.35) * slow_mod
    # Soft eaves water droplet plinks
    for _ in range(42):
        start = rng.randint(0, n - 4500)
        freq = rng.uniform(620.0, 1380.0)
        amp = rng.uniform(0.05, 0.14)
        for j in range(3600):
            env = math.exp(-j / 550.0)
            buf[start + j] += amp * env * math.sin(2.0 * math.pi * freq * j / SAMPLE_RATE)
    return crossfade_loop(buf, 1.8)


def gen_crickets(duration_sec: float = 12.0) -> list[float]:
    rng = random.Random(108)
    n = int(duration_sec * SAMPLE_RATE)
    buf = [0.0] * n
    lp = 0.0
    for i in range(n):
        lp = lp * 0.96 + rng.uniform(-1.0, 1.0) * 0.04
        buf[i] = lp * 0.18
    # Gentle stylized crickets (non-piercing ~3.4kHz soft pulses)
    chirp_centers = [0.8, 1.15, 2.7, 3.05, 5.2, 5.55, 7.6, 7.95, 9.8, 10.15]
    for c_sec in chirp_centers:
        c_idx = int(c_sec * SAMPLE_RATE)
        for pulse in range(3):
            p0 = c_idx + pulse * int(0.055 * SAMPLE_RATE)
            plen = int(0.032 * SAMPLE_RATE)
            for j in range(plen):
                if p0 + j < n:
                    env = math.sin(math.pi * j / plen)
                    buf[p0 + j] += 0.14 * env * math.sin(2.0 * math.pi * 3350.0 * j / SAMPLE_RATE)
    return crossfade_loop(buf, 1.5)


def gen_jeju_breeze(duration_sec: float = 14.0) -> list[float]:
    rng = random.Random(77)
    n = int(duration_sec * SAMPLE_RATE)
    buf = [0.0] * n
    lp1 = 0.0
    lp2 = 0.0
    for i in range(n):
        w = rng.uniform(-1.0, 1.0)
        lp1 = lp1 * 0.985 + w * 0.015
        lp2 = lp2 * 0.92 + lp1 * 0.08
        swell = 0.55 + 0.45 * math.sin(2.0 * math.pi * i / (SAMPLE_RATE * 7.0))
        buf[i] = lp2 * swell
    # Faint warm bamboo/wood chime intervals
    for t_sec, freq in [(2.2, 523.25), (2.48, 659.25), (8.4, 587.33), (8.75, 783.99)]:
        idx0 = int(t_sec * SAMPLE_RATE)
        dur = int(2.4 * SAMPLE_RATE)
        for j in range(dur):
            if idx0 + j < n:
                env = min(1.0, j / 400.0) * math.exp(-j / (0.65 * SAMPLE_RATE))
                buf[idx0 + j] += 0.045 * env * math.sin(2.0 * math.pi * freq * j / SAMPLE_RATE)
    return crossfade_loop(buf, 2.0)


def gen_cozy_lofi(duration_sec: float = 16.0) -> list[float]:
    """Warm mellow electric-piano maj7 chord progression (Fmaj7 -> Em7 -> Dm9 -> Cmaj7)."""
    n = int(duration_sec * SAMPLE_RATE)
    buf = [0.0] * n
    chords = [
        (0.0, 4.0, [174.61, 220.00, 261.63, 329.63]),   # Fmaj7
        (4.0, 4.0, [164.81, 196.00, 246.94, 293.66]),   # Em7
        (8.0, 4.0, [146.83, 220.00, 261.63, 329.63]),   # Dm9
        (12.0, 4.0, [130.81, 196.00, 246.94, 329.63]),  # Cmaj7
    ]
    for start_s, dur_s, freqs in chords:
        i0 = int(start_s * SAMPLE_RATE)
        ilen = int(dur_s * SAMPLE_RATE)
        for k, f in enumerate(freqs):
            strum_offset = int(k * 0.055 * SAMPLE_RATE)
            for j in range(ilen - strum_offset):
                idx = i0 + strum_offset + j
                if idx >= n:
                    break
                t = j / float(SAMPLE_RATE)
                env = min(1.0, t / 0.045) * math.exp(-t / 1.95)
                tone = (
                    0.75 * math.sin(2.0 * math.pi * f * t)
                    + 0.20 * math.sin(2.0 * math.pi * (f * 2.0) * t) * math.exp(-t / 0.6)
                    + 0.05 * math.sin(2.0 * math.pi * (f * 3.0) * t) * math.exp(-t / 0.25)
                )
                buf[idx] += 0.22 * env * tone
    # Subtle warm vinyl hush underneath
    rng = random.Random(2026)
    lp = 0.0
    for i in range(n):
        lp = lp * 0.94 + rng.uniform(-1.0, 1.0) * 0.06
        buf[i] += lp * 0.018
    return crossfade_loop(buf, 1.0)


if __name__ == "__main__":
    os.makedirs(OUT_AUDIO_DIR, exist_ok=True)
    save_mono_wav(os.path.join(OUT_AUDIO_DIR, "ambient_rain.wav"), gen_rain(), peak=0.50)
    save_mono_wav(os.path.join(OUT_AUDIO_DIR, "ambient_night_crickets.wav"), gen_crickets(), peak=0.45)
    save_mono_wav(os.path.join(OUT_AUDIO_DIR, "ambient_jeju_breeze.wav"), gen_jeju_breeze(), peak=0.50)
    save_mono_wav(os.path.join(OUT_AUDIO_DIR, "bgm_cozy_lofi.wav"), gen_cozy_lofi(), peak=0.55)
    print("[generate_ambient_audio] COMPLETE")
