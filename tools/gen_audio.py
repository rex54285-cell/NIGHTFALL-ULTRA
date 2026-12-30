#!/usr/bin/env python3
"""
NIGHTFALL ULTRA v0.3.0 - Procedural Horror Audio Generator
Synthesizes 24 original 16-bit PCM 44.1kHz WAV sound effects and seamless loops.
100% original procedural synthesis (MIT license). No third-party or copyrighted audio.
"""
import math
import os
import random
import struct
import wave

SR = 44100


def clamp(v):
    return -1.0 if v < -1.0 else (1.0 if v > 1.0 else v)


def save_wav(path, samples):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    peak = max((abs(s) for s in samples), default=1.0)
    scale = 0.88 / peak if peak > 0.88 else 1.0
    data = struct.pack("<" + "h" * len(samples), *(int(clamp(s * scale) * 32767) for s in samples))
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(data)


def lp(samples, alpha):
    out = [0.0] * len(samples)
    y = 0.0
    for i, x in enumerate(samples):
        y += alpha * (x - y)
        out[i] = y
    return out


def hp(samples, alpha):
    low = lp(samples, alpha)
    return [samples[i] - low[i] for i in range(len(samples))]


def crossfade_loop(samples, fade_s=0.25):
    n = int(SR * fade_s)
    total = len(samples)
    out = samples[:]
    for i in range(n):
        t = i / n
        out[i] = samples[i] * t + samples[total - n + i] * (1.0 - t)
    return out[: total - n]


def gen_rain(out):
    rng = random.Random(10)
    n = int(SR * 4.25)
    raw = [rng.uniform(-1, 1) for _ in range(n)]
    body = lp(hp(raw, 0.06), 0.34)
    # add subtle droplet ticks
    for _ in range(280):
        idx = rng.randint(0, n - 400)
        amp = rng.uniform(0.12, 0.38)
        f = rng.uniform(1200, 3200)
        for k in range(320):
            body[idx + k] += math.sin(math.tau * f * k / SR) * math.exp(-k / 45.0) * amp
    save_wav(os.path.join(out, "ambience_rain.wav"), crossfade_loop([s * 0.65 for s in body]))


def gen_drone(out):
    n = int(SR * 6.25)
    out_s = []
    for i in range(n):
        t = i / SR
        mod = 0.5 + 0.5 * math.sin(math.tau * 0.16 * t)
        s = (
            0.35 * math.sin(math.tau * 46.25 * t)
            + 0.25 * math.sin(math.tau * 46.7 * t)
            + 0.18 * math.sin(math.tau * 69.3 * t + 0.5)
            + 0.10 * mod * math.sin(math.tau * 110.0 * t)
            + 0.06 * math.sin(math.tau * 146.8 * t)
        )
        out_s.append(s * 0.72)
    save_wav(os.path.join(out, "ambience_horror_drone.wav"), crossfade_loop(out_s))


def gen_gunshot(out, name, dur, punch_f0, punch_f1, noise_decay, thump_amp):
    rng = random.Random(hash(name) & 0xFFFF)
    n = int(SR * dur)
    samples = []
    phase = 0.0
    for i in range(n):
        t = i / SR
        f = punch_f1 + (punch_f0 - punch_f1) * math.exp(-t * 28.0)
        phase += math.tau * f / SR
        thump = math.sin(phase) * math.exp(-t * 18.0) * thump_amp
        noise = rng.uniform(-1, 1) * math.exp(-t * noise_decay)
        tail = rng.uniform(-1, 1) * math.exp(-t * (noise_decay * 0.35)) * 0.18
        samples.append(thump + noise + tail)
    samples = lp(samples, 0.55)
    save_wav(os.path.join(out, name), samples)


def gen_click(out, name, f0, dur=0.07):
    rng = random.Random(hash(name) & 0xFFFF)
    n = int(SR * dur)
    s = [
        (0.6 * math.sin(math.tau * f0 * i / SR) + 0.4 * rng.uniform(-1, 1)) * math.exp(-i / (SR * 0.012))
        for i in range(n)
    ]
    save_wav(os.path.join(out, name), s)


def gen_reload(out):
    rng = random.Random(42)
    n = int(SR * 0.9)
    s = [0.0] * n
    events = [(0.05, 820, 0.055), (0.42, 620, 0.065), (0.68, 1250, 0.08)]
    for t0, f, d in events:
        i0 = int(t0 * SR)
        ln = int(d * SR)
        for k in range(ln):
            if i0 + k < n:
                env = math.exp(-k / (SR * 0.016))
                s[i0 + k] += (0.55 * math.sin(math.tau * f * k / SR) + 0.45 * rng.uniform(-1, 1)) * env
    save_wav(os.path.join(out, "sfx_reload.wav"), s)


def gen_footstep(out, name, stone=True):
    rng = random.Random(hash(name) & 0xFFFF)
    n = int(SR * 0.18)
    raw = [rng.uniform(-1, 1) * math.exp(-i / (SR * (0.025 if stone else 0.045))) for i in range(n)]
    s = lp(raw, 0.28 if stone else 0.14)
    f = 160 if stone else 95
    for i in range(n):
        s[i] += 0.35 * math.sin(math.tau * f * i / SR) * math.exp(-i / (SR * 0.022))
    save_wav(os.path.join(out, name), s)


def gen_pickup(out):
    n = int(SR * 0.32)
    s = []
    for i in range(n):
        t = i / SR
        v = 0.45 * math.sin(math.tau * 587.33 * t) * math.exp(-t * 10)
        if t > 0.08:
            v += 0.55 * math.sin(math.tau * 880.0 * (t - 0.08)) * math.exp(-(t - 0.08) * 9)
        s.append(v)
    save_wav(os.path.join(out, "sfx_pickup.wav"), s)


def gen_door_open(out):
    rng = random.Random(77)
    n = int(SR * 1.1)
    s = []
    phase = 0.0
    for i in range(n):
        t = i / SR
        f = 110 + 45 * math.sin(t * 7.5) - t * 35
        phase += math.tau * max(40, f) / SR
        creak = math.sin(phase) * (0.5 + 0.5 * math.sin(t * 28.0)) * math.exp(-((t - 0.45) ** 2) / 0.12)
        scrape = rng.uniform(-1, 1) * 0.18 * math.sin(math.pi * t / 1.1)
        s.append(creak * 0.65 + scrape)
    save_wav(os.path.join(out, "sfx_door_open.wav"), lp(s, 0.25))


def gen_power_on(out):
    n = int(SR * 1.4)
    s = []
    phase = 0.0
    for i in range(n):
        t = i / SR
        f = 55 + 165 * (t / 1.4) ** 1.4
        phase += math.tau * f / SR
        env = min(1.0, t / 0.15) * (1.0 - max(0.0, (t - 1.1) / 0.3))
        s.append((math.sin(phase) + 0.35 * math.sin(phase * 2.0)) * env * 0.6)
    save_wav(os.path.join(out, "sfx_power_on.wav"), s)


def gen_roar(out, name, dur, base_f):
    rng = random.Random(hash(name) & 0xFFFF)
    n = int(SR * dur)
    s = []
    phase = 0.0
    for i in range(n):
        t = i / SR
        f = base_f * (1.0 - 0.38 * (t / dur)) + 14.0 * math.sin(t * 36.0)
        phase += math.tau * max(28, f) / SR
        env = math.sin(math.pi * min(1.0, t / dur)) ** 0.7
        val = math.tanh(2.4 * (math.sin(phase) + 0.45 * rng.uniform(-1, 1))) * env
        s.append(val * 0.75)
    save_wav(os.path.join(out, name), lp(s, 0.22))


def gen_thunder(out):
    rng = random.Random(555)
    n = int(SR * 3.2)
    raw = [rng.uniform(-1, 1) * math.exp(-i / (SR * 1.05)) for i in range(n)]
    # crack at start + rolling low rumble
    rumble = lp(lp(raw, 0.04), 0.06)
    for i in range(int(SR * 0.18)):
        rumble[i] += rng.uniform(-1, 1) * math.exp(-i / (SR * 0.04)) * 0.55
    for i in range(n):
        rumble[i] *= (0.7 + 0.3 * math.sin(i / SR * 6.5))
    save_wav(os.path.join(out, "sfx_thunder.wav"), rumble)


def gen_heartbeat(out):
    n = int(SR * 0.85)
    s = [0.0] * n
    for offset, amp in [(0.02, 0.9), (0.24, 0.58)]:
        i0 = int(offset * SR)
        for k in range(int(0.16 * SR)):
            if i0 + k < n:
                t = k / SR
                s[i0 + k] += math.sin(math.tau * (58 - t * 140) * t) * math.exp(-t * 24.0) * amp
    save_wav(os.path.join(out, "sfx_heartbeat.wav"), lp(s, 0.25))


def main(repo_root):
    out = os.path.join(repo_root, "Assets", "Audio")
    os.makedirs(out, exist_ok=True)
    print("Generating original horror audio suite...")
    gen_rain(out)
    gen_drone(out)
    gen_gunshot(out, "sfx_pistol.wav", 0.32, 220, 58, 16, 0.72)
    gen_gunshot(out, "sfx_shotgun.wav", 0.65, 165, 38, 7.5, 0.95)
    gen_gunshot(out, "sfx_rifle.wav", 0.38, 250, 62, 13, 0.78)
    gen_click(out, "sfx_empty_click.wav", 1800, 0.06)
    gen_click(out, "sfx_flashlight.wav", 1450, 0.05)
    gen_click(out, "sfx_ui_click.wav", 980, 0.045)
    gen_click(out, "sfx_door_locked.wav", 240, 0.22)
    gen_reload(out)
    gen_footstep(out, "sfx_footstep_stone.wav", stone=True)
    gen_footstep(out, "sfx_footstep_wood.wav", stone=False)
    gen_pickup(out)
    gen_door_open(out)
    gen_power_on(out)
    gen_pickup_alt = lambda: save_wav(
        os.path.join(out, "sfx_puzzle_ok.wav"),
        [(0.45 * math.sin(math.tau * 523.25 * (i / SR)) + 0.45 * math.sin(math.tau * 659.25 * (i / SR))) * math.exp(-i / (SR * 0.22)) for i in range(int(SR * 0.55))],
    )
    gen_pickup_alt()
    save_wav(
        os.path.join(out, "sfx_puzzle_fail.wav"),
        [0.65 * math.sin(math.tau * 138 * (i / SR)) * math.exp(-i / (SR * 0.18)) for i in range(int(SR * 0.4))],
    )
    gen_gunshot(out, "sfx_hit_enemy.wav", 0.16, 150, 50, 28, 0.65)
    gen_gunshot(out, "sfx_hit_player.wav", 0.24, 110, 32, 18, 0.9)
    gen_roar(out, "sfx_enemy_alert.wav", 0.68, 185)
    gen_roar(out, "sfx_boss_roar.wav", 1.45, 92)
    gen_thunder(out)
    gen_heartbeat(out)
    save_wav(
        os.path.join(out, "sfx_heal.wav"),
        lp([random.Random(321 + i).uniform(-1, 1) * math.sin(math.pi * i / (SR * 0.42)) * 0.5 for i in range(int(SR * 0.42))], 0.18),
    )
    print("Audio generation complete (24 WAV files).")


if __name__ == "__main__":
    import sys
    main(sys.argv[1] if len(sys.argv) > 1 else ".")
