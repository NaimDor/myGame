"""Sound tools shared by music.py and effects.py. Audio is float arrays, shape (n, 2), 44.1 kHz."""
import subprocess, numpy as np
from scipy.signal import butter, sosfilt, fftconvolve
from scipy.ndimage import maximum_filter1d, uniform_filter1d
SR = 44100

def load(path):
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', str(path), '-f', 'f32le', '-ac', '2', '-ar', str(SR), '-'], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).reshape(-1, 2).astype(np.float64)

def filt(x, kind, hz, order=2): return sosfilt(butter(order, hz, kind, fs=SR, output='sos'), x, axis=0)
def high(x, hz, order=2): return filt(x, 'highpass', hz, order)
def low(x, hz, order=2): return filt(x, 'lowpass', hz, order)

def shelf(x, hz, db):
    """Lifts or lowers everything above hz."""
    top = high(x, hz, 1); return x + top * (10 ** (db / 20) - 1)

def room(seconds, seed=3, dark=5200, early=True):
    """The echo of a small wooden room: a few early bounces, then a smooth tail that loses its brightness."""
    rng = np.random.default_rng(seed); n = int(SR * seconds * 1.3); t = np.arange(n) / SR
    tail = rng.standard_normal((n, 2)) * np.exp(-6.9 * t / seconds)[:, None]; tail = low(high(tail, 220), dark); fade = np.minimum(1, t / 0.012)[:, None]; ir = tail * fade
    if early:
        for k in range(9):
            i = int(SR * rng.uniform(0.006, 0.045)); ir[i, k % 2] += rng.uniform(2, 5) * (1 - i / (SR * 0.06))
    return ir / np.sqrt((ir ** 2).sum(0).mean())

def reverb(x, ir): return np.stack([fftconvolve(x[:, c], ir[:, c]) for c in (0, 1)], 1)

def limit(x, ceiling=0.89, hold=0.004):
    """Keeps the peaks under the ceiling without distortion: turns the level down smoothly just before each peak."""
    peak = np.abs(x).max(1); n = max(3, int(SR * hold)) | 1; need = np.minimum(1, ceiling / np.maximum(maximum_filter1d(peak, n * 2 + 1), 1e-9))
    return x * uniform_filter1d(need, n)[:, None]

def squeeze(x, threshold=0.25, ratio=2.5, attack=0.012, release=0.16):
    """A gentle compressor, so quiet and loud passages sit closer together."""
    e = np.sqrt(uniform_filter1d((x ** 2).mean(1), int(SR * attack) | 1)); step = 256; k = np.maximum.reduceat(e, np.arange(0, len(e), step)); out = np.empty_like(k); fall = np.exp(-step / SR / release); v = 0.0
    for i, a in enumerate(k): v = a if a > v else a + (v - a) * fall; out[i] = v
    env = np.interp(np.arange(len(e)), np.arange(len(out)) * step, out); return x * (np.maximum(env, threshold) / threshold)[:, None] ** (1 / ratio - 1)

def loudness(x):
    import pyloudnorm
    if len(x) < SR * 0.45: x = np.pad(x, ((0, int(SR * 0.45) - len(x)), (0, 0)))
    return pyloudnorm.Meter(SR, block_size=0.4).integrated_loudness(x)

def ogg(x, path, quality=5):
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ac', '2', '-ar', str(SR), '-i', '-', '-c:a', 'libvorbis', '-q:a', str(quality), '-map_metadata', '-1', '-fflags', '+bitexact', '-flags:a', '+bitexact', str(path)], input=x.astype(np.float32).tobytes(), check=True)
