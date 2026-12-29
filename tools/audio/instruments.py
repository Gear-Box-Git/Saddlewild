"""Playable voices built on dsp: bells, plucks, winds, strings, drums, wooden cubes and animal throats."""
import numpy as np
from dsp import *

# Partial ratios of a church bell tuned in the usual way (hum, prime, minor third, fifth, nominal, upper partials).
BELL = [(0.5, .55, 1.6), (1, 1, 1), (1.2, .7, .75), (1.5, .35, .6), (2, .8, .5), (2.51, .3, .3), (3.01, .28, .24), (4.1, .18, .16), (5.4, .1, .1)]


def harmonics(p, gains):
    """Sum of gains[k-1] * sin(k * p). One complex multiply per harmonic is several times faster than a sine."""
    z = np.exp(1j * p)
    zk, x = np.ones(len(p), complex), np.zeros(len(p))
    for g in gains:
        zk *= z
        x += (zk * g).imag
    return x


def bell(f, sec, rng, tau=1.6, bright=1.0, strike=0.3):
    t = tt(sec)
    x = np.zeros(len(t))
    for r, a, d in BELL:
        if f * r > 16000:
            continue
        beat = rng.uniform(0.2, 0.9)
        for off in (-beat / 2, beat / 2):       # each partial is a close pair, which gives the slow shimmer
            x += 0.5 * a * (bright if r > 1.5 else 1) * np.exp(-t / (tau * d)) * np.sin(TAU * (f * r + off) * t + rng.uniform(0, TAU))
    x += strike * filt(rng.standard_normal(len(t)), "bp", min(f * 6, 9000), 1.2) * np.exp(-t / 0.012)
    return fade(x * np.clip(t / 0.0015, 0, 1), 0, min(0.2, sec / 4))


def pluck(f, sec, rng, bright=0.5, tau=0.9, pick=0.23):
    """String with a pick position; high harmonics fade first."""
    t = tt(sec)
    x = np.zeros(len(t))
    for k in range(1, int(min(28, 12000 / f)) + 1):
        a = np.sin(np.pi * k * pick) / k ** (1.9 - bright)
        fk = f * k * np.sqrt(1 + 0.00012 * k * k)
        x += a * np.exp(-t * (1 + 0.32 * (k - 1) * (1.3 - bright)) / tau) * np.sin(TAU * fk * t)
    x += 0.10 * filt(rng.standard_normal(len(t)), "bp", 2500, 0.8) * np.exp(-t / 0.006)
    return fade(x * np.clip(t / 0.001, 0, 1), 0, min(0.08, sec / 4))


def flute(f, sec, rng, slide=None, air=0.10):
    """Wooden whistle-flute: few harmonics, breath, vibrato that arrives late."""
    total = sec + 0.12
    t = tt(total)
    vib = np.clip((t - 0.25) / 0.4, 0, 1) * 0.0055 * np.sin(TAU * 5.1 * t + rng.uniform(0, 6))
    start = f * 0.985 if slide is None else slide
    fr = (f + (start - f) * np.exp(-t / 0.028)) * (1 + vib)
    p = phase(fr)
    e = curve(total, (0, 0), (0.055, 1), (0.16, 0.86), (max(0.17, sec - 0.03), 0.8), (total, 0))
    x = np.sin(p) + 0.32 * e * np.sin(2 * p + 0.4) + 0.16 * e * np.sin(3 * p) + 0.05 * np.sin(4 * p)
    breath = filt(rng.standard_normal(len(t)), "bp", min(f * 2, 6000), 1.5)
    chiff = filt(rng.standard_normal(len(t)), "bp", min(f * 3, 8000), 2) * np.exp(-t / 0.03)
    return (x + air * breath) * e * (1 + 6 * vib) + 0.18 * chiff * np.clip(t / 0.004, 0, 1)


def strings(f, sec, rng, bright=1800, attack=0.35, release=0.6, voices=5):
    """Bowed section, stereo: detuned voices spread left to right."""
    total = sec + release
    t = tt(total)
    e = curve(total, (0, 0), (attack, 1), (max(attack + .01, sec), 0.9), (total, 0))
    out = np.zeros((2, len(t)))
    for v in range(voices):
        det = 1 + (v - (voices - 1) / 2) * 0.0021 + rng.uniform(-3e-4, 3e-4)
        p = phase(f * det * (1 + 0.0025 * np.sin(TAU * rng.uniform(4.6, 5.6) * t + rng.uniform(0, 6))))
        ph = rng.uniform(0, TAU, 40)
        x = harmonics(p, [np.exp(1j * ph[k]) / k / np.sqrt(1 + (k * f / bright) ** 4) for k in range(1, int(min(24, 9000 / f)) + 1)])
        out += pan(x * e, (v / max(1, voices - 1) - 0.5) * 1.3)
    return out / voices


def brass(f, sec, rng, push=1.0):
    """Low horn stab: brightness follows loudness."""
    total = sec + 0.12
    t = tt(total)
    e = curve(total, (0, 0), (0.035, 1), (0.14, 0.7), (max(0.15, sec), 0.55), (total, 0))
    p = phase(f * (1 - 0.02 * np.exp(-t / 0.02)))
    dark = -f / (300 + 1500 * push * e)
    return e * harmonics(p, [np.exp(k * dark) / k ** 0.6 for k in range(1, int(min(26, 9000 / f)) + 1)])


def drum(rng, f=70, sec=0.7, tau=0.22, snap=0.4, drop=2.2):
    """Skin drum: a falling fundamental, two skin modes, a stick."""
    t = tt(sec)
    x = tone(sec, f * drop, f, 0.022) * np.exp(-t / tau)
    x += 0.4 * tone(sec, f * drop * 1.59, f * 1.59, 0.018) * np.exp(-t / (tau * 0.45))
    x += 0.22 * tone(sec, f * drop * 2.3, f * 2.3, 0.015) * np.exp(-t / (tau * 0.25))
    x += snap * filt(rng.standard_normal(len(t)), "bp", 1900, 0.7) * np.exp(-t / 0.011)
    return fade(x * np.clip(t / 0.0008, 0, 1), 0, 0.05)


def shaker(rng, sec=0.09, fc=7000):
    return fade(filt(rng.standard_normal(n(sec)), "bp", fc, 1.1) * curve(sec, (0, 0), (sec * 0.3, 1), (sec, 0)))


def cube(rng, f=700, sec=0.09, tau=0.016):
    """One wooden voxel knocking on another: the game's own hit colour."""
    t = tt(sec)
    x = np.zeros(len(t))
    for r, a, d in ((1, 1, 1), (2.57, .5, .6), (4.21, .28, .4), (6.6, .12, .3)):
        if f * r < 15000:
            x += a * np.sin(TAU * f * r * rng.uniform(.985, 1.015) * t) * np.exp(-t / (tau * d))
    x += 0.35 * filt(rng.standard_normal(len(t)), "hp", 3000) * np.exp(-t / 0.0018)
    return fade(x, 0.0003, 0.01)


def scatter(rng, sec, count, first=0.0, f=(420, 1500), curve_pow=1.8, tau=0.014):
    """Cubes flying and landing: many knocks, thinning and quietening."""
    x = np.zeros(n(sec))
    for u in np.sort(rng.uniform(0, 1, count)):
        at = first + (sec - first - 0.1) * u ** curve_pow
        place(x, cube(rng, np.exp(rng.uniform(np.log(f[0]), np.log(f[1]))), 0.08, tau), at, (1 - 0.75 * u) * rng.uniform(.4, 1))
    return x


def whoosh(rng, sec, lo, hi, q=1.4, peak=0.5, floor=0.0):
    """Air moved by something: band-passed noise that brightens to a peak then falls."""
    e = curve(sec, (0, floor), (sec * peak, 1), (sec, 0))
    return sweep(rng.standard_normal(n(sec)), "bp", lo + (hi - lo) * e, q) * e ** 1.5


def splash(rng, sec=0.45, size=1.0):
    t = tt(sec)
    x = filt(filt(rng.standard_normal(len(t)), "lp", 5200), "hp", 500) * decay(sec, 0.055 * size, 0.004)
    for _ in range(int(9 * size)):          # bubbles: short rising sines
        f, d = rng.uniform(500, 1700) / size ** 0.5, rng.uniform(0.02, 0.06)
        place(x, tone(d, f, f * 1.7, d) * np.hanning(n(d)), rng.uniform(0.01, sec * 0.7), rng.uniform(.1, .4))
    return x


def throat(sec, f0, formants, rng, amp=None, breath=0.12, rough=0.0, rough_hz=60, tilt=1.1, jitter=0.006, sub=0.0):
    """Animal voice. f0 is an array; formants is a list of (freq array or number, width, gain).
    Harmonics are shaped by the formants directly, so the mouth can move during a call."""
    t = tt(sec)
    wob = filt(rng.standard_normal(len(t)), "lp", 35)
    f0 = f0 * (1 + jitter * wob / (wob.std() + 1e-9))
    p = phase(f0)

    def mouth(f): return sum(g / (1 + ((f - c) / w) ** 2) for c, w, g in formants) + 0.015
    x = np.zeros(len(t))
    for k in range(1, int(min(60, 14000 / f0.min())) + 1):
        fk = k * f0
        x += mouth(fk) / k ** tilt * np.sin(k * p) * np.clip((15000 - fk) / 2000, 0, 1)
    if sub:
        x += sub * mouth(f0 * 0.5) * np.sin(p * 0.5) + sub * mouth(f0 * 1.5) * 0.7 * np.sin(p * 1.5)
    if rough:
        r = rough_hz * (1 + 0.15 * wob / (wob.std() + 1e-9))
        x *= 1 - rough * (0.5 + 0.5 * np.sin(phase(r))) ** 2
    noise = rng.standard_normal(len(t))
    air = sum(sweep(noise, "bp", np.broadcast_to(np.asarray(c, float), t.shape), max(0.7, np.mean(c) / (2 * w))) * g for c, w, g in formants)
    x = x / (np.abs(x).max() + 1e-9) + breath * air / (air.std() + 1e-9)
    return x * (np.ones(len(t)) if amp is None else amp)
