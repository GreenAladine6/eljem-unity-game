"""Generate layered environmental ambience, footsteps, transition, and Roman arena crowd WAV assets."""
from pathlib import Path
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, filtfilt

SR = 22050
ROOT = Path(__file__).resolve().parent.parent / "Assets" / "Resources" / "ElJemAudio"
AMB_DIR = ROOT / "Ambience"
CROWD_DIR = ROOT / "Crowd"
AMB_DIR.mkdir(parents=True, exist_ok=True)
CROWD_DIR.mkdir(parents=True, exist_ok=True)


def save_wav(path: Path, data: np.ndarray):
    peak = np.max(np.abs(data))
    if peak > 0.92:
        data = data * (0.90 / peak)
    pcm = np.clip(data * 32767.0, -32767, 32767).astype(np.int16)
    wavfile.write(str(path), SR, pcm)
    print(f"Wrote {path.name} ({len(pcm)/SR:.2f}s)")


def bandpass(x, low, high, order=3):
    nyq = 0.5 * SR
    b, a = butter(order, [max(0.001, low / nyq), min(0.99, high / nyq)], btype="band")
    return filtfilt(b, a, x)


def lowpass(x, cutoff, order=3):
    nyq = 0.5 * SR
    b, a = butter(order, min(0.99, cutoff / nyq), btype="low")
    return filtfilt(b, a, x)


def loop_crossfade(x, fade_sec=0.6):
    n = int(fade_sec * SR)
    if n * 2 >= len(x):
        return x
    w = np.linspace(0.0, 1.0, n)
    out = x.copy()
    out[:n] = x[:n] * w + x[-n:] * (1.0 - w)
    return out[:-n]


def envelope_fade(n, fade_in=0.02, fade_out=0.08):
    env = np.ones(n)
    fi = min(n // 3, int(fade_in * SR))
    fo = min(n // 2, int(fade_out * SR))
    if fi > 0:
        env[:fi] = np.linspace(0.0, 1.0, fi)
    if fo > 0:
        env[-fo:] = np.linspace(1.0, 0.0, fo)
    return env


rng = np.random.default_rng(238)

# 1. Present-day light Mediterranean wind loop (10s)
dur = 10.6
t = np.linspace(0, dur, int(dur * SR), endpoint=False)
noise = rng.normal(0, 1, len(t))
wind_low = lowpass(noise, 340) * (0.45 + 0.35 * np.sin(2 * np.pi * t / 4.8) + 0.2 * np.sin(2 * np.pi * t / 2.7))
wind_air = bandpass(noise, 320, 920) * (0.12 + 0.10 * np.sin(2 * np.pi * t / 3.4 + 1.1))
wind = loop_crossfade((wind_low * 0.55 + wind_air * 0.35) * 0.45, 0.6)
save_wav(AMB_DIR / "AMB_PresentWind.wav", wind)

# 2. Present-day distant museum visitors + courtyard birds (10s)
dur = 10.6
t = np.linspace(0, dur, int(dur * SR), endpoint=False)
n_vis = rng.normal(0, 1, len(t))
murmur = bandpass(n_vis, 260, 1150) * (0.14 + 0.08 * np.sin(2 * np.pi * t * 0.8))
# Subtle distant bird chirps (2-3 gentle Mediterranean sparrow/swift chirps)
birds = np.zeros_like(t)
for onset in [1.7, 4.9, 8.1]:
    idx = int(onset * SR)
    clen = int(0.18 * SR)
    ct = np.linspace(0, 0.18, clen, endpoint=False)
    freq = 2850 + 650 * np.sin(2 * np.pi * ct * 14)
    chirp = np.sin(2 * np.pi * np.cumsum(freq) / SR) * np.hanning(clen) * 0.07
    birds[idx:idx + clen] += chirp
save_wav(AMB_DIR / "AMB_DistantVisitors.wav", loop_crossfade(murmur + birds, 0.6))

# 3. Footsteps (stone & sand)
for name, lp_cut, tone_f, amp in [("SFX_Footstep_Stone.wav", 1600, 145, 0.52), ("SFX_Footstep_Sand.wav", 950, 88, 0.42)]:
    n = int(0.13 * SR)
    ft = np.linspace(0, 0.13, n, endpoint=False)
    step = lowpass(rng.normal(0, 1, n), lp_cut) * np.exp(-ft * 26.0)
    thump = np.sin(2 * np.pi * tone_f * ft) * np.exp(-ft * 34.0) * 0.35
    save_wav(AMB_DIR / name, (step + thump) * envelope_fade(n, 0.004, 0.025) * amp)

# 4. Historical Flashback / Era Transition sound (2.6s warm resonant swell + shimmer)
dur = 2.6
t = np.linspace(0, dur, int(dur * SR), endpoint=False)
pad = (np.sin(2 * np.pi * 110 * t) * 0.35 + np.sin(2 * np.pi * 164.81 * t) * 0.25 + np.sin(2 * np.pi * 220 * t) * 0.2)
air = bandpass(rng.normal(0, 1, len(t)), 280, 1400) * 0.18
swell = np.sin(np.pi * t / dur) ** 1.4
save_wav(AMB_DIR / "SFX_EraTransition.wav", (pad + air) * swell * 0.55)


def make_crowd_layer(duration_s, low_hz, high_hz, mod_hz, base_amp, seed=101, swell_shape=None, loop=False):
    r = np.random.default_rng(seed)
    total = duration_s + (0.6 if loop else 0.0)
    tt = np.linspace(0, total, int(total * SR), endpoint=False)
    raw = r.normal(0, 1, len(tt))
    bed = bandpass(raw, low_hz, high_hz, order=2)
    voices = bandpass(r.normal(0, 1, len(tt)), 420, 2100, order=2)
    claps = np.zeros_like(tt)
    if mod_hz > 0:
        clap_rate = int(total * mod_hz)
        for cpos in r.integers(int(0.05 * SR), len(tt) - int(0.08 * SR), size=clap_rate):
            cl = int(0.045 * SR)
            ct = np.linspace(0, 0.045, cl, endpoint=False)
            claps[cpos:cpos + cl] += bandpass(r.normal(0, 1, cl), 900, 3200, order=2) * np.exp(-ct * 55) * 0.45
    sig = bed * 0.65 + voices * 0.45 + claps * 0.35
    if swell_shape is not None:
        sig = sig * swell_shape(tt / total)
    sig = sig * base_amp
    return loop_crossfade(sig, 0.6) if loop else sig * envelope_fade(len(sig), 0.04, 0.18)


# 5. Roman Crowd Audio Layers
save_wav(CROWD_DIR / "CROWD_Murmur_Loop.wav",
         make_crowd_layer(9.0, 180, 950, 1.5, 0.42, seed=201, loop=True))

save_wav(CROWD_DIR / "CROWD_Excitement_Loop.wav",
         make_crowd_layer(8.0, 240, 1950, 9.0, 0.55, seed=202, loop=True))

save_wav(CROWD_DIR / "CROWD_EntranceCheer.wav",
         make_crowd_layer(3.6, 220, 2300, 16.0, 0.72, seed=203,
                          swell_shape=lambda u: np.sin(np.pi * np.clip(u, 0, 1)) ** 0.75))

save_wav(CROWD_DIR / "CROWD_HitReact_01.wav",
         make_crowd_layer(1.5, 280, 2400, 14.0, 0.72, seed=204,
                          swell_shape=lambda u: np.exp(-u * 2.4) * np.sin(np.minimum(u * 6, 1.0) * np.pi * 0.5)))

save_wav(CROWD_DIR / "CROWD_HitReact_02.wav",
         make_crowd_layer(1.6, 260, 2200, 12.0, 0.70, seed=205,
                          swell_shape=lambda u: np.exp(-u * 2.2) * np.sin(np.minimum(u * 5, 1.0) * np.pi * 0.5)))

save_wav(CROWD_DIR / "CROWD_DodgeReact_01.wav",
         make_crowd_layer(1.4, 340, 2500, 10.0, 0.65, seed=206,
                          swell_shape=lambda u: np.sin(np.pi * u) ** 0.9))

save_wav(CROWD_DIR / "CROWD_LionTension.wav",
         make_crowd_layer(2.4, 150, 1100, 3.0, 0.60, seed=207,
                          swell_shape=lambda u: 0.45 + 0.55 * np.sin(np.pi * u)))

save_wav(CROWD_DIR / "CROWD_VictoryRoar.wav",
         make_crowd_layer(5.2, 200, 2600, 24.0, 0.84, seed=208,
                          swell_shape=lambda u: (0.65 + 0.35 * np.sin(u * np.pi * 3)) * np.sin(np.pi * np.clip(u, 0, 1)) ** 0.55))

save_wav(CROWD_DIR / "CROWD_DefeatGasp.wav",
         make_crowd_layer(2.8, 160, 1200, 1.0, 0.62, seed=209,
                          swell_shape=lambda u: np.exp(-u * 1.4)))

print("Done generating El Jem ambience & crowd audio beds.")
