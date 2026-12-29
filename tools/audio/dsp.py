"""Signal building blocks. numpy only; every sound in the game starts from sines and seeded noise made here."""
import numpy as np

SR = 44100
TAU = 2 * np.pi


def n(sec): return int(round(sec * SR))
def tt(sec): return np.arange(n(sec)) / SR
def db(x): return 10 ** (x / 20)
def hz(midi): return 440.0 * 2 ** ((midi - 69) / 12)


def curve(sec, *pts):
    """Smooth-stepped curve through (time, value) points."""
    t = tt(sec)
    xs, ys = zip(*pts)
    i = np.clip(np.searchsorted(xs, t, side="right") - 1, 0, len(xs) - 2)
    xs, ys = np.array(xs, float), np.array(ys, float)
    u = np.clip((t - xs[i]) / np.maximum(xs[i + 1] - xs[i], 1e-9), 0, 1)
    u = u * u * (3 - 2 * u)
    return ys[i] + (ys[i + 1] - ys[i]) * u


def decay(sec, tau, attack=0.001):
    t = tt(sec)
    return np.exp(-t / tau) * np.clip(t / attack, 0, 1)


def phase(freq): return TAU * np.cumsum(freq) / SR


def tone(sec, f0, f1=None, bend=0.03):
    """Sine that falls (or rises) from f0 to f1 with time constant bend."""
    f1 = f0 if f1 is None else f1
    return np.sin(phase(f1 + (f0 - f1) * np.exp(-tt(sec) / bend)))


def response(f, kind, fc, q=0.707):
    s = 1j * f / fc
    den = 1 + s / q + s * s
    return {"lp": 1 / den, "hp": s * s / den, "bp": (s / q) / den}[kind]


def filt(x, kind, fc, q=0.707, circular=False):
    """Causal two-pole filter applied in the frequency domain (last axis is time)."""
    m = x.shape[-1]
    size = m if circular else m + 4096
    f = np.fft.rfftfreq(size, 1 / SR)
    return np.fft.irfft(np.fft.rfft(x, size) * response(f, kind, fc, q), size)[..., :m]


def sweep(x, kind, fc, q=0.707, block=512):
    """Filter whose corner follows the array fc."""
    m, size = len(x), block * 6
    out = np.zeros(m + size)
    win = np.hanning(block * 2 + 1)[:-1]
    f = np.fft.rfftfreq(size, 1 / SR)
    pad = np.concatenate([np.zeros(block), x, np.zeros(block * 2)])
    for a in range(0, m + block, block):
        c = fc[min(max(a, 0), m - 1)]
        y = np.fft.irfft(np.fft.rfft(pad[a:a + 2 * block] * win, size) * response(f, kind, c, q), size)
        lo = a - block
        y, lo = (y[-lo:], 0) if lo < 0 else (y, lo)
        k = min(len(y), len(out) - lo)
        out[lo:lo + k] += y[:k]
    return out[:m]


def place(buf, x, at, gain=1.0, wrap=False):
    """Mix x into buf (time on the last axis) starting at `at` seconds."""
    i, m = n(at), buf.shape[-1]
    if wrap:
        i, done = i % m, 0
        while done < x.shape[-1]:
            k = min(m - i, x.shape[-1] - done)
            buf[..., i:i + k] += x[..., done:done + k] * gain
            i, done = 0, done + k
        return
    if i >= m:
        return
    k = min(x.shape[-1], m - i)
    buf[..., i:i + k] += x[..., :k] * gain


def pan(x, p):
    a = (p + 1) * np.pi / 4
    return np.stack([x * np.cos(a), x * np.sin(a)])


def fade(x, a=0.002, b=0.01):
    x = x.copy()
    i, j = min(n(a), x.shape[-1]), min(n(b), x.shape[-1])
    x[..., :i] *= np.linspace(0, 1, i)
    x[..., x.shape[-1] - j:] *= np.linspace(1, 0, j)
    return x


def room(sec, rng, tau=0.5, bright=5000, predelay=0.012, channels=2):
    """Synthetic impulse response: early taps plus noise whose top end dies first."""
    m = n(sec)
    t = tt(sec)
    x = rng.standard_normal((channels, m))
    low = filt(x, "lp", bright * 0.3) * np.exp(-t / tau)
    high = filt(filt(x, "lp", bright), "hp", bright * 0.3) * np.exp(-t / (tau * 0.45))
    ir = low * 1.6 + high
    ir *= np.clip(t / 0.02, 0, 1)
    ir = filt(ir, "hp", 160)
    ir /= np.sqrt((ir ** 2).sum(axis=1, keepdims=True))
    for c in range(channels):
        for d in rng.uniform(0.006, 0.05, 6):
            ir[c, n(d)] += rng.uniform(0.1, 0.25) * rng.choice([-1, 1])
    return np.pad(ir, ((0, 0), (n(predelay), 0)))


def convolve(x, ir, circular=False):
    m = x.shape[-1]
    size = m if circular else m + ir.shape[-1]
    return np.fft.irfft(np.fft.rfft(x, size) * np.fft.rfft(ir, size), size)[..., :m]


def loop_noise(sec, rng, tilt=0.0, channels=1):
    """Noise with no seam: built from whole cycles of the loop length. tilt is dB per octave."""
    m = n(sec)
    f = np.fft.rfftfreq(m, 1 / SR)
    mag = np.where(f > 20, (np.maximum(f, 20) / 1000) ** (tilt / 6.02), 0)
    spec = mag * np.exp(1j * rng.uniform(0, TAU, (channels, len(f))))
    x = np.fft.irfft(spec, m)
    return x / x.std()


def loop_wander(sec, rng, cycles=8, lo=0.0, hi=1.0):
    """Slow random curve that joins up with itself."""
    t = tt(sec) / sec
    x = sum(rng.uniform(0.4, 1) / np.sqrt(k) * np.sin(TAU * (k * t + rng.uniform())) for k in range(1, cycles + 1))
    x = (x - x.min()) / (x.max() - x.min())
    return lo + (hi - lo) * x


def kweight(x):
    """Approximate loudness weighting: roll off the lows, lift the presence range."""
    m = x.shape[-1]
    f = np.fft.rfftfreq(m, 1 / SR)
    shelf = 1 + 0.585 * f ** 2 / (f ** 2 + 1500.0 ** 2)
    return np.fft.irfft(np.fft.rfft(x) * response(f, "hp", 60, 0.5) * shelf, m)


def loudness(x, window=0.4):
    """Loudest window in dB (about LUFS). Short sounds are padded with silence, as the ear does."""
    x = np.atleast_2d(x)
    w = n(window)
    p = (kweight(np.pad(x, ((0, 0), (0, max(0, w - x.shape[1]))))) ** 2).sum(axis=0)
    c = np.concatenate([[0], np.cumsum(p)])
    return -0.691 + 10 * np.log10(max((c[w:] - c[:-w]).max() / w, 1e-12))


def limit(x, ceiling=0.84):
    """Soft knee above 70% of the ceiling, so peaks round off and never clip."""
    k = ceiling * 0.7
    a = np.abs(x)
    return np.where(a <= k, x, np.sign(x) * (k + (ceiling - k) * np.tanh((a - k) / (ceiling - k))))


def level(x, target):
    """Bring to target loudness, then limit."""
    for _ in range(3):
        x = limit(x * db(target - loudness(x)))
    return x
