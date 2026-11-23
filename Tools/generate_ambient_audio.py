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


def gen_door_open() -> list[float]:
    rng = random.Random(511)
    n = int(0.85 * SAMPLE_RATE)
    buf = [0.0] * n
    # Crisp handle latch release (t=0..0.14) + low dampened door mass thump
    for i in range(int(0.14 * SAMPLE_RATE)):
        t = i / float(SAMPLE_RATE)
        buf[i] += math.exp(-t / 0.015) * (0.45 * math.sin(2.0 * math.pi * 1450.0 * t) + 0.35 * math.sin(2.0 * math.pi * 320.0 * t))
    lp = 0.0
    for i in range(int(0.06 * SAMPLE_RATE), int(0.58 * SAMPLE_RATE)):
        t = (i - int(0.06 * SAMPLE_RATE)) / float(SAMPLE_RATE)
        lp = lp * 0.965 + rng.uniform(-1.0, 1.0) * 0.035
        buf[i] += lp * math.exp(-t / 0.16) * 0.70
    return buf


def gen_door_close() -> list[float]:
    n = int(0.75 * SAMPLE_RATE)
    buf = [0.0] * n
    # Soft damped heavy door frame bump + crisp latch click
    for i in range(int(0.28 * SAMPLE_RATE)):
        t = i / float(SAMPLE_RATE)
        buf[i] += math.exp(-t / 0.038) * 0.75 * math.sin(2.0 * math.pi * (82.0 - 20.0 * t) * t)
    click_off = int(0.085 * SAMPLE_RATE)
    for i in range(int(0.12 * SAMPLE_RATE)):
        t = i / float(SAMPLE_RATE)
        buf[click_off + i] += math.exp(-t / 0.012) * 0.42 * math.sin(2.0 * math.pi * 1780.0 * t)
    return buf


def gen_sliding_door() -> list[float]:
    rng = random.Random(622)
    n = int(0.95 * SAMPLE_RATE)
    buf = [0.0] * n
    lp = 0.0
    hp = 0.0
    # Smooth anodized track brush glide + damped stopper thump at end
    for i in range(n):
        t = i / float(SAMPLE_RATE)
        w = rng.uniform(-1.0, 1.0)
        lp = lp * 0.92 + w * 0.08
        hp = hp * 0.80 + (w - lp) * 0.20
        glide_env = math.sin(min(1.0, t / 0.85) * math.pi)
        buf[i] = (lp * 0.45 + hp * 0.22) * glide_env * 0.40
        if i >= int(0.74 * SAMPLE_RATE):
            dt = (i - int(0.74 * SAMPLE_RATE)) / float(SAMPLE_RATE)
            buf[i] += math.exp(-dt / 0.028) * 0.35 * math.sin(2.0 * math.pi * 98.0 * dt)
    return buf


def gen_shower_loop(duration_sec: float = 8.0) -> list[float]:
    rng = random.Random(733)
    n = int(duration_sec * SAMPLE_RATE)
    buf = [0.0] * n
    lp1, lp2 = 0.0, 0.0
    for i in range(n):
        w = rng.uniform(-1.0, 1.0)
        lp1 = lp1 * 0.86 + w * 0.14
        lp2 = lp2 * 0.55 + w * 0.45
        mod = 0.94 + 0.06 * math.sin(2.0 * math.pi * i / (SAMPLE_RATE * 2.5))
        buf[i] = (lp1 * 0.42 + lp2 * 0.58) * mod
    # Soft water drops hitting wet ceramic tile
    for _ in range(55):
        start = rng.randint(0, n - 3000)
        f = rng.uniform(950.0, 2200.0)
        for j in range(1800):
            buf[start + j] += 0.09 * math.exp(-j / 220.0) * math.sin(2.0 * math.pi * f * j / SAMPLE_RATE)
    return crossfade_loop(buf, 1.4)


def gen_bath_fill_loop(duration_sec: float = 8.0) -> list[float]:
    rng = random.Random(844)
    n = int(duration_sec * SAMPLE_RATE)
    buf = [0.0] * n
    lp1 = 0.0
    for i in range(n):
        w = rng.uniform(-1.0, 1.0)
        lp1 = lp1 * 0.93 + w * 0.07
        buf[i] = lp1 * 0.65
    # Warm rising bubbles & deep ceramic water resonance
    for _ in range(70):
        start = rng.randint(0, n - 4000)
        f0 = rng.uniform(260.0, 520.0)
        for j in range(2800):
            t = j / float(SAMPLE_RATE)
            freq = f0 * (1.0 + 4.5 * t)
            buf[start + j] += 0.18 * math.exp(-j / 620.0) * math.sin(2.0 * math.pi * freq * t)
    return crossfade_loop(buf, 1.4)


def gen_washer_loop(duration_sec: float = 6.0) -> list[float]:
    rng = random.Random(955)
    n = int(duration_sec * SAMPLE_RATE)
    buf = [0.0] * n
    lp = 0.0
    # Gentle low inverter drum tumble + soft swishing water cycle
    for i in range(n):
        t = i / float(SAMPLE_RATE)
        w = rng.uniform(-1.0, 1.0)
        lp = lp * 0.96 + w * 0.04
        swish = 0.45 + 0.55 * (0.5 + 0.5 * math.sin(2.0 * math.pi * t / 1.5))
        motor = 0.18 * math.sin(2.0 * math.pi * 62.0 * t) + 0.08 * math.sin(2.0 * math.pi * 124.0 * t)
        buf[i] = lp * swish * 0.72 + motor
    return crossfade_loop(buf, 1.2)


def gen_washer_chime() -> list[float]:
    # Gentle Korean smart appliance 4-note startup/finish bell (C5 -> E5 -> G5 -> C6)
    n = int(1.6 * SAMPLE_RATE)
    buf = [0.0] * n
    notes = [(0.02, 523.25), (0.20, 659.25), (0.38, 783.99), (0.58, 1046.50)]
    for t0, f in notes:
        i0 = int(t0 * SAMPLE_RATE)
        dur = int(0.85 * SAMPLE_RATE)
        for j in range(dur):
            if i0 + j < n:
                t = j / float(SAMPLE_RATE)
                env = min(1.0, t / 0.012) * math.exp(-t / 0.28)
                buf[i0 + j] += 0.30 * env * (math.sin(2.0 * math.pi * f * t) + 0.22 * math.sin(4.0 * math.pi * f * t) * math.exp(-t / 0.1))
    return buf


def gen_distant_ocean_waves(duration_sec: float = 18.0) -> list[float]:
    """Distant Jeju coastal ocean surf: warm air-absorbed low-passed swells rolling across the hillside."""
    rng = random.Random(2028)
    n = int(duration_sec * SAMPLE_RATE)
    buf = [0.0] * n
    # Multi-stage cascaded low-pass filters simulate long-distance atmospheric HF absorption (~450-850 Hz)
    lp_sub1, lp_sub2 = 0.0, 0.0
    lp_mid1, lp_mid2, lp_mid3 = 0.0, 0.0, 0.0
    lp_foam1, lp_foam2 = 0.0, 0.0
    for i in range(n):
        t = i / float(SAMPLE_RATE)
        w = rng.uniform(-1.0, 1.0)
        # Sub-bass distant coastal swell rumble
        lp_sub1 = lp_sub1 * 0.992 + w * 0.008
        lp_sub2 = lp_sub2 * 0.985 + lp_sub1 * 0.015
        # Warm distant surf body (heavy air-absorbed low-pass)
        lp_mid1 = lp_mid1 * 0.945 + w * 0.055
        lp_mid2 = lp_mid2 * 0.920 + lp_mid1 * 0.080
        lp_mid3 = lp_mid3 * 0.880 + lp_mid2 * 0.120
        # Faint distant foam sigh (softened high-mid, never harsh hiss)
        lp_foam1 = lp_foam1 * 0.78 + w * 0.22
        lp_foam2 = lp_foam2 * 0.82 + (lp_foam1 - lp_mid2) * 0.18

        # Two overlapping asymmetric natural ocean wave cycles (period 9.0s & 6.0s -> exact loop in 18.0s!)
        ph1 = (t / 9.0) % 1.0
        swell1 = math.pow(math.sin(math.pi * ph1), 1.65)
        crest1 = math.exp(-((ph1 - 0.56) ** 2) / 0.022)

        ph2 = ((t + 3.8) / 6.0) % 1.0
        swell2 = math.pow(math.sin(math.pi * ph2), 1.90) * 0.58
        crest2 = math.exp(-((ph2 - 0.52) ** 2) / 0.026) * 0.52

        body_env = 0.30 + 0.52 * swell1 + 0.34 * swell2
        crest_env = 0.14 + 0.65 * crest1 + 0.45 * crest2
        buf[i] = lp_sub2 * (2.60 * body_env) + lp_mid3 * (1.85 * body_env) + lp_foam2 * (0.36 * crest_env)
    return crossfade_loop(buf, 2.2)


if __name__ == "__main__":
    os.makedirs(OUT_AUDIO_DIR, exist_ok=True)
    save_mono_wav(os.path.join(OUT_AUDIO_DIR, "ambient_rain.wav"), gen_rain(), peak=0.50)
    save_mono_wav(os.path.join(OUT_AUDIO_DIR, "ambient_night_crickets.wav"), gen_crickets(), peak=0.45)
    save_mono_wav(os.path.join(OUT_AUDIO_DIR, "ambient_jeju_breeze.wav"), gen_jeju_breeze(), peak=0.50)
    save_mono_wav(os.path.join(OUT_AUDIO_DIR, "ambient_ocean_waves_distant.wav"), gen_distant_ocean_waves(), peak=0.52)
    save_mono_wav(os.path.join(OUT_AUDIO_DIR, "bgm_cozy_lofi.wav"), gen_cozy_lofi(), peak=0.55)
    save_mono_wav(os.path.join(OUT_AUDIO_DIR, "sfx_door_open.wav"), gen_door_open(), peak=0.55)
    save_mono_wav(os.path.join(OUT_AUDIO_DIR, "sfx_door_close.wav"), gen_door_close(), peak=0.58)
    save_mono_wav(os.path.join(OUT_AUDIO_DIR, "sfx_sliding_door.wav"), gen_sliding_door(), peak=0.52)
    save_mono_wav(os.path.join(OUT_AUDIO_DIR, "sfx_shower_loop.wav"), gen_shower_loop(), peak=0.46)
    save_mono_wav(os.path.join(OUT_AUDIO_DIR, "sfx_bath_fill_loop.wav"), gen_bath_fill_loop(), peak=0.48)
    save_mono_wav(os.path.join(OUT_AUDIO_DIR, "sfx_washer_loop.wav"), gen_washer_loop(), peak=0.44)
    save_mono_wav(os.path.join(OUT_AUDIO_DIR, "sfx_washer_chime.wav"), gen_washer_chime(), peak=0.52)
    print("[generate_ambient_audio] COMPLETE")
