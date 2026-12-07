#!/usr/bin/env python3
"""
Checks that the BGM loops are in 4/4 (QA K1, Docs/14). Detects the tempo from the audio itself, snaps the beat grid to
the loop length, then measures per beat (a) the strength of low hits (kendang, bass) and (b) how much the harmony
changes. A 4/4 track has its strongest low hits every 4 beats (periodicity score near 1 at 4, negative at 3 and 5).
Writes a chart next to the evidence folder.

  python Tools/Audio/check_bgm_meter.py [wav ...]
"""
from pathlib import Path
import sys, wave, numpy as np
def load(p):
    w = wave.open(p); n = w.getnframes(); r = w.getframerate()
    x = np.frombuffer(w.readframes(n), '<i2').astype(float) / 32768; return x, r
def onset_env(x, r, hop=256, win=1024):
    frames = np.lib.stride_tricks.sliding_window_view(np.concatenate([x, x[:win]]), win)[::hop]
    mag = np.abs(np.fft.rfft(frames * np.hanning(win), axis=1))
    flux = np.maximum(0, np.diff(np.log1p(mag * 50), axis=0)).sum(1)
    flux = np.concatenate([[0], flux]); flux -= flux.mean(); return flux, r / hop
def analyse(p):
    x, r = load(p); env, fps = onset_env(x, r)
    n = len(env); ac = np.fft.irfft(np.abs(np.fft.rfft(env, 2 * n)) ** 2)[:n]  # circular-ish (loop)
    lags = np.arange(n) / fps
    ok = (lags > 60 / 180) & (lags < 60 / 55)
    beat = lags[ok][np.argmax(ac[ok])]
    def acat(sec):
        i = int(round(sec * fps)); return ac[max(0, i - 2):i + 3].max() / ac[0]
    meters = {m: acat(beat * m) for m in (3, 4, 5, 6)}
    # accent per beat inside the bar (assume 4/4 grid from detected beat), phase = strongest beat
    beats = int(len(x) / r / beat + 0.5)
    beat = len(x) / r / beats  # snap the grid to the loop length (a loop holds a whole number of beats)
    strength = [env[int(round(b * beat * fps)) % n: int(round(b * beat * fps)) % n + 3].max() for b in range(beats)]
    return dict(file=p.split('/')[-1], seconds=round(len(x) / r, 2), bpm=round(60 / beat, 1), beats=beats,
                beats_div4=beats % 4 == 0, meter_ac={k: round(v, 3) for k, v in meters.items()},
                best_meter=max(meters, key=meters.get), env=env, fps=fps, beat=beat, strength=strength)

import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt

ROOT = Path(__file__).resolve().parents[2]
AUDIO = ROOT / "My project (1)" / "Assets" / "Resources" / "Audio"
OUT = str(ROOT / "Docs" / "presentation" / "process-evidence" / "07-music-meter-comparison.png")
files = sys.argv[1:] or [str(AUDIO / "bgm_dock_calm.wav"), str(AUDIO / "bgm_sea_adventure.wav")]
def per_beat(x, r, beat, nbeats):
    low, chroma = [], []
    for b in range(nbeats):
        s = int(round(b * beat * r)); w = x[s:s + int(0.12 * r)]
        pre = x[max(0, s - int(0.12 * r)):s]
        def lowE(seg):
            if len(seg) < 64: return 0
            sp = np.abs(np.fft.rfft(seg * np.hanning(len(seg)))); f = np.fft.rfftfreq(len(seg), 1 / r)
            return (sp[(f > 30) & (f < 220)] ** 2).sum()
        low.append(max(0.0, lowE(w) - lowE(pre)))
        seg = x[s:s + int(beat * r * 0.9)]
        sp = np.abs(np.fft.rfft(seg * np.hanning(len(seg)))); f = np.fft.rfftfreq(len(seg), 1 / r)
        c = np.zeros(12); ok = (f > 60) & (f < 1500)
        pc = np.round(12 * np.log2(f[ok] / 440) + 69).astype(int) % 12
        np.add.at(c, pc, sp[ok] ** 2); chroma.append(c / (np.linalg.norm(c) + 1e-9))
    low = np.array(low); low = low / (low.max() + 1e-9)
    chroma = np.array(chroma)
    change = np.array([1 - chroma[b] @ chroma[b - 1] for b in range(nbeats)])  # wraps at loop start
    return low, change
def period_score(seq, m):
    s = seq - seq.mean(); return float((s * np.roll(s, m)).sum() / ((s * s).sum() + 1e-9))
rows = []
for p in files:
    a = analyse(p); x, r = load(p)
    low, ch = per_beat(x, r, a['beat'], a['beats'])
    sc_low = {m: round(period_score(low, m), 2) for m in (3, 4, 5)}
    sc_ch = {m: round(period_score(ch, m), 2) for m in (3, 4, 5)}
    top = np.argsort(ch)[-a['beats'] // 4:]  # strongest chord changes
    print(p.split('/')[-2][:8], p.split('/')[-1], 'bpm', a['bpm'], 'beats', a['beats'],
          '| low-hit periodicity', sc_low, '-> meter', max(sc_low, key=sc_low.get),
          '| chord-change periodicity', sc_ch, '-> meter', max(sc_ch, key=sc_ch.get),
          '| chord changes at beat-in-4', sorted(set(int(b) % 4 for b in top)))
    rows.append((p, a, low, ch))
fig, axs = plt.subplots(len(rows), 1, figsize=(13, 2.3 * len(rows)))
for ax, (p, a, low, ch) in zip(axs, rows):
    b = np.arange(len(low))
    ax.bar(b, low, color='#2a9d68', label='pukulan nada rendah (kendang/bass)')
    ax.plot(b, ch / (ch.max() + 1e-9), 'o-', color='#d98a2b', ms=4, label='pergantian akor')
    for k in range(0, len(low) + 1, 4): ax.axvline(k - 0.5, color='#555', lw=0.8, ls='--')
    ax.set_title(('LAMA  ' if 'bgm_old' in p else 'BARU  ') + p.split('/')[-1] + f"  {a['bpm']:.0f} BPM, garis putus = tiap 4 ketukan", fontsize=10)
    ax.set_xlim(-0.6, len(low) - 0.4); ax.set_yticks([])
axs[0].legend(loc='upper right', fontsize=8)
plt.tight_layout(); out = OUT; plt.savefig(out, dpi=90); print('saved', out)
