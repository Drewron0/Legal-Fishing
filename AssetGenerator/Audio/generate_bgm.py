#!/usr/bin/env python3
"""
Two seamlessly looping Nusantara coastal BGM tracks in a clear 4/4 meter (user 2026-12-03: "lagunya dibuat 4/4").
The old dock track changed chord every 5 beats and the sea flute had no fixed grid, so neither felt like 4/4.

Every track here is built on one grid:
  * 8 bars of 4 beats, one chord per bar, chord changes exactly on beat 1
  * kendang: low "dung" on beats 1 and 3, light "tak" on beats 2 and 4, soft shaker on the eighths
  * bass on beat 1 (and beat 3), arpeggio / strum on eighth notes with accents on 1 and 3
  * melody notes start on beats or half beats; the loop is exactly 8 bars so it wraps on a downbeat

  bgm_dock_calm.wav      80 BPM, C major pentatonic marimba, pad, bamboo flute (dock and main menu)
  bgm_sea_adventure.wav  100 BPM, D dorian plucked groove and flute (at sea)

Writes My project (1)/Assets/Resources/Audio/.     python AssetGenerator/Audio/generate_bgm.py
Needs numpy.
"""
from pathlib import Path
import wave
import numpy as np

ROOT = Path(__file__).resolve().parents[2]
OUT_DIR = ROOT / "My project (1)" / "Assets" / "Resources" / "Audio"
RATE = 22050
rng = np.random.default_rng(3)


def hz(m):
    return 440.0 * 2.0 ** ((m - 69.0) / 12.0)


class Track:
    def __init__(self, bpm, bars=8, beats_per_bar=4):
        self.beat = 60.0 / bpm
        self.bar = self.beat * beats_per_bar
        self.bars = bars
        self.n = int(round(self.bar * bars * RATE))
        self.buf = np.zeros(self.n, np.float64)

    def t(self, bar, beat=0.0):
        """Start time in seconds of a position (bar 0.., beat 0..3.5)."""
        return bar * self.bar + beat * self.beat

    def add(self, start_sec, sig):
        s0 = int(round(start_sec * RATE)) % self.n
        idx = (s0 + np.arange(len(sig))) % self.n  # tails wrap to the loop start: seamless
        np.add.at(self.buf, idx, sig)

    # ---------------------------------------------------------------- instruments
    def marimba(self, at, midi, dur, amp):
        t = np.arange(int(dur * RATE)) / RATE
        f = hz(midi)
        env = np.sin(np.minimum(1, t / 0.012) * np.pi / 2) * np.exp(-t * 4.2)
        sig = (np.sin(2 * np.pi * f * t) * 0.72 + np.sin(2 * np.pi * f * 2 * t) * 0.20 * np.exp(-t * 8)
               + np.sin(2 * np.pi * f * 4 * t) * 0.08 * np.exp(-t * 14))
        self.add(at, sig * env * amp)

    def pluck(self, at, midi, dur, amp):
        """Nylon-ish pluck: bright attack, quick decay (Karplus-like spectrum)."""
        t = np.arange(int(dur * RATE)) / RATE
        f = hz(midi)
        env = np.minimum(1, t / 0.004) * np.exp(-t * 5.5)
        sig = sum(np.sin(2 * np.pi * f * k * t) * (0.9 / k) * np.exp(-t * (2 + k * 2.5)) for k in range(1, 6))
        self.add(at, sig * env * amp)

    def bass(self, at, midi, dur, amp):
        t = np.arange(int(dur * RATE)) / RATE
        f = hz(midi)
        env = np.minimum(1, t / 0.01) * np.exp(-t * 2.2)
        sig = np.sin(2 * np.pi * f * t) + 0.25 * np.sin(2 * np.pi * f * 2 * t)
        self.add(at, sig * env * amp)

    def flute(self, at, midi, dur, amp):
        t = np.arange(int(dur * RATE)) / RATE
        f = hz(midi)
        atk = np.minimum(1, t / 0.07)
        rel = np.clip((dur - t) / 0.14, 0, 1)
        vib = 1 + 0.004 * np.sin(2 * np.pi * 5.2 * t) * np.minimum(1, t / 0.4)
        ph = 2 * np.pi * f * np.cumsum(vib) / RATE
        breath = rng.normal(0, 0.02, len(t)) * atk
        sig = np.sin(ph) * 0.78 + np.sin(2 * ph) * 0.16 + np.sin(3 * ph) * 0.04 + breath
        self.add(at, sig * atk * rel * amp)

    def pad(self, at, midis, dur, amp):
        t = np.arange(int(dur * RATE)) / RATE
        atk = np.minimum(1, t / 0.45)
        rel = np.clip((dur - t) / 0.6, 0, 1)
        sig = sum(np.sin(2 * np.pi * hz(m) * t) + 0.22 * np.sin(2 * np.pi * hz(m) * 2 * t) for m in midis) / len(midis)
        self.add(at, sig * atk * rel * amp)

    def dung(self, at, amp):
        """Low kendang stroke: pitched membrane that drops in pitch."""
        t = np.arange(int(0.45 * RATE)) / RATE
        f = 95 * (1 + 0.6 * np.exp(-t * 30))
        sig = np.sin(2 * np.pi * np.cumsum(f) / RATE) * np.exp(-t * 9)
        self.add(at, sig * amp)

    def tak(self, at, amp):
        """Short slap on the small kendang head: band of noise + a high tone."""
        t = np.arange(int(0.12 * RATE)) / RATE
        noise = rng.normal(0, 1, len(t))
        noise = np.convolve(noise, [1, -1], mode="same")  # crude high-pass
        sig = (noise * 0.5 + np.sin(2 * np.pi * 420 * t)) * np.exp(-t * 45)
        self.add(at, sig * amp)

    def shaker(self, at, amp):
        t = np.arange(int(0.06 * RATE)) / RATE
        noise = np.convolve(rng.normal(0, 1, len(t)), [1, -1], mode="same")
        self.add(at, noise * np.exp(-t * 70) * amp)

    def kendang_bar(self, bar, dung_amp, tak_amp, shaker_amp, extra_dung_on_and_of_3=False):
        for b in range(4):
            if b in (0, 2): self.dung(self.t(bar, b), dung_amp * (1.0 if b == 0 else 0.8))
            else: self.tak(self.t(bar, b), tak_amp)
            for half in (0.0, 0.5):
                self.shaker(self.t(bar, b + half), shaker_amp * (1.0 if half == 0 else 0.6))
        if extra_dung_on_and_of_3: self.dung(self.t(bar, 2.5), dung_amp * 0.55)

    def write(self, path):
        x = self.buf / max(1e-6, np.abs(self.buf).max()) * 0.78
        pcm = (np.clip(x, -1, 1) * 32767).astype("<i2")
        with wave.open(str(path), "wb") as wf:
            wf.setnchannels(1); wf.setsampwidth(2); wf.setframerate(RATE)
            wf.writeframes(pcm.tobytes())
        print(f"wrote {path.name}: {len(x) / RATE:.2f} s, {self.bars} bars of 4/4 at {60 / self.beat:.0f} BPM")


ACCENT = [1.0, 0.55, 0.8, 0.55]  # beat 1 strongest, beat 3 medium, 2 and 4 light


def build_dock_calm():
    tr = Track(bpm=80)
    # one chord per bar: Cmaj7 | Am7 | Fmaj7 | G6 | Cmaj7 | Em7 | Fmaj7 | G
    chords = [[48, 55, 60, 64], [45, 52, 57, 60], [41, 48, 53, 57], [43, 50, 55, 59],
              [48, 55, 60, 64], [40, 47, 52, 55], [41, 48, 53, 57], [43, 50, 55, 59]]
    # pentatonic arpeggio cells (eighth notes) that fit each chord
    arps = [[72, 76, 79, 76, 74, 76, 72, 67], [69, 72, 76, 72, 74, 72, 69, 67],
            [69, 72, 77, 72, 74, 72, 69, 65], [67, 71, 74, 71, 76, 74, 71, 67],
            [72, 76, 79, 81, 79, 76, 74, 72], [71, 74, 76, 79, 76, 74, 71, 67],
            [69, 72, 77, 76, 74, 72, 69, 72], [67, 71, 74, 79, 77, 74, 71, 74]]
    for bar, ch in enumerate(chords):
        tr.pad(tr.t(bar), ch, tr.bar + 0.3, 0.20)
        tr.bass(tr.t(bar, 0), ch[0] - 12, tr.beat * 1.8, 0.42)
        tr.bass(tr.t(bar, 2), ch[0] - 12 + 7, tr.beat * 1.6, 0.26)
        for i, m in enumerate(arps[bar]):
            beat = i * 0.5
            acc = ACCENT[int(beat)] * (1.0 if i % 2 == 0 else 0.7)
            tr.marimba(tr.t(bar, beat), m, 0.9, 0.26 * acc)
        tr.kendang_bar(bar, dung_amp=0.30, tak_amp=0.10, shaker_amp=0.035)
    # bamboo flute: (bar, beat, midi, beats)
    melody = [(0, 0, 84, 2), (0, 2, 81, 1), (0, 3, 79, 1), (1, 0, 81, 3),
              (2, 0, 84, 1.5), (2, 1.5, 81, 0.5), (2, 2, 79, 2), (3, 0, 74, 2), (3, 2, 79, 2),
              (4, 0, 84, 2), (4, 2, 86, 1), (4, 3, 84, 1), (5, 0, 83, 3),
              (6, 0, 81, 1.5), (6, 1.5, 79, 0.5), (6, 2, 77, 2), (7, 0, 79, 4)]
    for bar, beat, m, beats in melody:
        tr.flute(tr.t(bar, beat), m, beats * tr.beat * 0.95, 0.15)
    tr.write(OUT_DIR / "bgm_dock_calm.wav")
    return tr


def build_sea_adventure():
    tr = Track(bpm=100)
    # D dorian groove, one chord per bar: Dm7 | C | Bbmaj7 | C | Dm7 | C | Bbmaj7 | A7sus
    roots = [50, 48, 46, 48, 50, 48, 46, 45]
    chords = [[50, 57, 60, 65], [48, 55, 60, 64], [46, 53, 57, 62], [48, 55, 60, 64],
              [50, 57, 60, 65], [48, 55, 60, 64], [46, 53, 57, 62], [45, 52, 57, 62]]
    for bar in range(8):
        r = roots[bar]
        tr.pad(tr.t(bar), chords[bar], tr.bar + 0.2, 0.14)
        # driving bass: 1, and-of-2, 3, 4
        for beat, off, a in [(0, 0, 0.45), (1.5, 0, 0.28), (2, 7, 0.36), (3, 12, 0.26)]:
            tr.bass(tr.t(bar, beat), r - 12 + off, tr.beat * 0.9, a)
        # guitar strum on eighths, accents on 1 and 3
        for i in range(8):
            beat = i * 0.5
            acc = ACCENT[int(beat)] * (1.0 if i % 2 == 0 else 0.65)
            for k, m in enumerate(chords[bar][1:]):
                tr.pluck(tr.t(bar, beat) + k * 0.008, m + 12, 0.45, 0.10 * acc)
        tr.kendang_bar(bar, dung_amp=0.34, tak_amp=0.16, shaker_amp=0.05, extra_dung_on_and_of_3=True)
    melody = [(0, 0, 74, 1), (0, 1, 77, 1), (0, 2, 81, 1.5), (0, 3.5, 79, 0.5),
              (1, 0, 79, 2), (1, 2, 76, 1), (1, 3, 72, 1),
              (2, 0, 74, 1), (2, 1, 77, 1), (2, 2, 81, 1), (2, 3, 84, 1), (3, 0, 83, 3), (3, 3, 79, 1),
              (4, 0, 81, 1.5), (4, 1.5, 79, 0.5), (4, 2, 77, 1), (4, 3, 74, 1),
              (5, 0, 76, 2), (5, 2, 79, 2),
              (6, 0, 77, 1), (6, 1, 74, 1), (6, 2, 72, 1), (6, 3, 70, 1), (7, 0, 69, 3), (7, 3, 73, 1)]
    for bar, beat, m, beats in melody:
        tr.flute(tr.t(bar, beat), m, beats * tr.beat * 0.92, 0.20)
    tr.write(OUT_DIR / "bgm_sea_adventure.wav")
    return tr


if __name__ == "__main__":
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    build_dock_calm()
    build_sea_adventure()
