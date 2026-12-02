#!/usr/bin/env python3
"""Zone Zero BR - procedural SFX generator.

Synthesizes all game audio (gunfire, reloads, footsteps, explosion, UI,
ambience, music loop) as 16-bit mono WAVs. Pure numpy, no external files.

Usage:  python3 tools/gen_sounds.py
"""
import os
import wave
import numpy as np

SR = 44100
OUT = os.path.join(os.path.dirname(__file__), "..", "UnityProject", "Assets", "_ZoneZero", "Art", "Audio")
rng = np.random.default_rng(7)


def write_wav(name, x, gain=0.9):
    x = np.asarray(x, dtype=np.float64)
    peak = np.max(np.abs(x)) or 1.0
    x = x / peak * gain
    data = (x * 32767).astype(np.int16)
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())
    print("  +", name + ".wav", f"{len(x)/SR:.2f}s")


def t(dur):
    return np.arange(int(SR * dur)) / SR


def env_exp(dur, k):
    return np.exp(-k * t(dur))


def lowpass(x, alpha):
    alpha = min(float(alpha), 0.999)
    y = np.empty_like(x)
    acc = 0.0
    for i, v in enumerate(x):
        acc += alpha * (v - acc)
        y[i] = acc
    return y


def noise(dur):
    return rng.uniform(-1, 1, int(SR * dur))


def sine(freq, dur, fm=0.0):
    tt = t(dur)
    return np.sin(2 * np.pi * freq * tt + fm * np.sin(2 * np.pi * freq * 0.5 * tt))


def gunshot(name, dur, punch, body_freq, crack=1.0):
    """Layered gunshot: crack (hp noise) + body (lp noise thump) + tail."""
    n = noise(dur)
    crack_n = n - lowpass(n, 0.25)          # high-passed
    body = lowpass(n, 0.06 + body_freq * 0.02)
    thump = sine(body_freq, dur) * env_exp(dur, 18)
    e = env_exp(dur, punch)
    x = (crack_n * 0.9 * crack + body * 1.4 + thump * 0.8) * e
    write_wav(name, x, 0.95)


def click(name, dur=0.05, freq=2400, gain=0.7):
    x = (noise(dur) * 0.4 + sine(freq, dur) * 0.9) * env_exp(dur, 90)
    write_wav(name, x, gain)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    print("Generating SFX ->", os.path.abspath(OUT))

    gunshot("sfx_rifle_shot", 0.22, 26, 110)
    gunshot("sfx_sniper_shot", 0.55, 10, 70, crack=1.2)
    gunshot("sfx_shotgun_shot", 0.35, 14, 85, crack=0.7)
    gunshot("sfx_pistol_shot", 0.16, 34, 150, crack=1.1)
    gunshot("sfx_bot_shot_distant", 0.30, 12, 80, crack=0.5)

    click("sfx_reload_out", 0.07, 1800)
    click("sfx_reload_in", 0.08, 1200)
    click("sfx_reload_bolt", 0.09, 900)
    click("sfx_empty_click", 0.04, 3000, 0.5)
    click("sfx_ui_click", 0.04, 1600, 0.5)

    write_wav("sfx_hit_marker", (sine(2000, 0.06) + sine(2600, 0.06) * 0.5) * env_exp(0.06, 60), 0.55)
    p1 = sine(660, 0.09) * env_exp(0.09, 30)
    p2 = sine(990, 0.12) * env_exp(0.12, 30)
    p2full = np.zeros(int(SR * 0.09) + len(p2))
    p2full[int(SR * 0.08):int(SR * 0.08) + len(p2)] = p2
    n = max(len(p1), len(p2full))
    mix = np.zeros(n)
    mix[:len(p1)] += p1
    mix[:len(p2full)] += p2full
    write_wav("sfx_pickup", mix, 0.6)
    write_wav("sfx_grenade_pin", (noise(0.04) * 0.3 + sine(2600, 0.04)) * env_exp(0.04, 80), 0.6)

    # footstep: soft lowpassed tap
    fs = lowpass(noise(0.09), 0.12) * env_exp(0.09, 40)
    write_wav("sfx_footstep", fs, 0.35)

    # explosion: deep rumble + debris
    dur = 1.4
    n = lowpass(noise(dur), 0.045) * env_exp(dur, 4.5)
    sub = sine(46, dur) * env_exp(dur, 5) * 1.2
    debris = (noise(dur) - lowpass(noise(dur), 0.2)) * env_exp(dur, 7) * 0.4
    write_wav("sfx_explosion", n + sub + debris, 1.0)

    # zone alert: two-tone alarm
    seg = []
    for f in (740, 554):
        seg.append(sine(f, 0.28) * env_exp(0.28, 6))
    write_wav("sfx_zone_alert", np.concatenate(seg + seg), 0.6)

    # healing
    write_wav("sfx_heal", (sine(520, 0.5) + sine(780, 0.5) * 0.6) * env_exp(0.5, 5), 0.45)

    # ambience: loopable wind (crossfaded ends)
    dur = 8.0
    wind = lowpass(noise(dur), 0.02)
    lfo = 0.6 + 0.4 * np.sin(2 * np.pi * 0.15 * t(dur))
    wind = wind * lfo
    fade = int(SR * 0.5)
    ramp = np.linspace(0, 1, fade)
    wind[:fade] *= ramp
    wind[-fade:] *= ramp[::-1]
    write_wav("sfx_ambient_wind", wind, 0.30)

    # menu music loop: dark pad, Am - F - C - G (12 s, loopable)
    chords = [220.0, 174.6, 130.8, 98.0]
    dur = 12.0
    tt = t(dur)
    x = np.zeros_like(tt)
    for i, root in enumerate(chords):
        a, b = i * 3.0, (i + 1) * 3.0
        m = (tt >= a) & (tt < b)
        local = (tt[m] - a) / (b - a)
        e = np.minimum(local * 6, 1) * np.minimum((1 - local) * 6, 1)
        for mult, amp in ((1, 0.9), (1.5, 0.35), (2.0, 0.3), (2.997, 0.12)):
            det = 1.0 + 0.002 * np.sin(2 * np.pi * 0.7 * local)
            x[m] += np.sin(2 * np.pi * root * mult * det * (tt[m])) * amp * e
    x += lowpass(noise(dur), 0.01) * 0.06
    fade = int(SR * 0.8)
    x[:fade] *= np.linspace(0, 1, fade)
    x[-fade:] *= np.linspace(1, 0, fade)
    write_wav("music_menu_loop", x, 0.5)

    # combat music loop: tense pulse
    dur = 8.0
    tt = t(dur)
    pulse = (np.sin(2 * np.pi * 55 * tt) > 0) * (np.sin(2 * np.pi * 2 * tt) > 0)
    bass = sine(55, dur) * (0.4 + 0.6 * pulse)
    arp = np.zeros_like(tt)
    for i, f in enumerate([220, 261.6, 329.6, 261.6]):
        m = (np.floor(tt * 2).astype(int) % 4) == i
        arp[m] = np.sin(2 * np.pi * f * tt[m]) * 0.25
    x = bass * 0.8 + arp + lowpass(noise(dur), 0.03) * 0.08
    fade = int(SR * 0.4)
    x[:fade] *= np.linspace(0, 1, fade)
    x[-fade:] *= np.linspace(1, 0, fade)
    write_wav("music_combat_loop", x, 0.45)
    print("Done.")
