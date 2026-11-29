#!/usr/bin/env python3
"""
Synthesizes two warm, seamlessly-looping Nusantara coastal acoustic BGM tracks
using pure Python math/wave synthesis (no external libs required):
  - bgm_dock_calm.wav       : Serene Pelog/Pentatonic marimba & warm pad for Dock & Main Menu
  - bgm_sea_adventure.wav   : Upbeat coastal plucked acoustic guitar, flute melody & gentle surf
Outputs into My project (1)/Assets/Resources/Audio/.
"""

import math
import struct
import wave
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT_DIR = ROOT / "My project (1)" / "Assets" / "Resources" / "Audio"
RATE = 22050


def midi_to_hz(m: float) -> float:
    return 440.0 * (2.0 ** ((m - 69.0) / 12.0))


def add_marimba_note(buf, start_sec: float, freq: float, dur: float, amp: float):
    s0 = int(start_sec * RATE)
    n = int(dur * RATE)
    total = len(buf)
    for i in range(n):
        t = i / RATE
        idx = (s0 + i) % total
        env = math.sin(min(1.0, t / 0.012) * math.pi * 0.5) * math.exp(-t * 4.2)
        val = (
            math.sin(2 * math.pi * freq * t) * 0.72
            + math.sin(2 * math.pi * freq * 2.0 * t) * 0.20 * math.exp(-t * 8.0)
            + math.sin(2 * math.pi * freq * 4.0 * t) * 0.08 * math.exp(-t * 14.0)
        )
        buf[idx] += val * env * amp


def add_flute_note(buf, start_sec: float, freq: float, dur: float, amp: float):
    s0 = int(start_sec * RATE)
    n = int(dur * RATE)
    total = len(buf)
    for i in range(n):
        t = i / RATE
        idx = (s0 + i) % total
        atk = min(1.0, t / 0.08)
        rel = min(1.0, (dur - t) / 0.14) if t > dur - 0.14 else 1.0
        env = atk * max(0.0, rel)
        vib = 1.0 + 0.004 * math.sin(2 * math.pi * 5.2 * t)
        val = (
            math.sin(2 * math.pi * freq * vib * t) * 0.78
            + math.sin(2 * math.pi * freq * 2.0 * vib * t) * 0.18
            + math.sin(2 * math.pi * freq * 3.0 * t) * 0.04
        )
        buf[idx] += val * env * amp


def add_pad_chord(buf, start_sec: float, freqs, dur: float, amp: float):
    s0 = int(start_sec * RATE)
    n = int(dur * RATE)
    total = len(buf)
    for i in range(n):
        t = i / RATE
        idx = (s0 + i) % total
        atk = min(1.0, t / 0.45)
        rel = min(1.0, (dur - t) / 0.55) if t > dur - 0.55 else 1.0
        env = atk * max(0.0, rel)
        s = 0.0
        for f in freqs:
            s += math.sin(2 * math.pi * f * t) + 0.22 * math.sin(2 * math.pi * f * 2.0 * t)
        buf[idx] += (s / max(1, len(freqs))) * env * amp


def write_wav(path: Path, buf):
    peak = max((abs(x) for x in buf), default=1.0)
    scale = 0.78 / max(peak, 1e-5)
    pcm = bytearray()
    for x in buf:
        v = max(-32767, min(32767, int(x * scale * 32767)))
        pcm += struct.pack("<h", v)
    with wave.open(str(path), "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(RATE)
        wf.writeframes(pcm)


def build_dock_calm():
    # 16-second loop @ 75 BPM (1 beat = 0.8s, 20 beats total)
    loop_sec = 16.0
    buf = [0.0] * int(loop_sec * RATE)

    # Warm Cmaj7 -> Am7 -> Fmaj7 -> G6 pad chords
    chords = [
        (0.0, 4.0, [48, 55, 60, 64]),
        (4.0, 4.0, [45, 52, 57, 60]),
        (8.0, 4.0, [41, 48, 53, 57]),
        (12.0, 4.0, [43, 50, 55, 59]),
    ]
    for st, d, notes in chords:
        add_pad_chord(buf, st, [midi_to_hz(m) for m in notes], d + 0.35, 0.22)

    # Nusantara pentatonic marimba arpeggio (C D E G A)
    melody = [
        (0.0, 72, 1.1, 0.34), (0.8, 74, 0.9, 0.26), (1.6, 76, 1.2, 0.32), (2.4, 79, 1.2, 0.30),
        (3.2, 76, 0.9, 0.25), (4.0, 69, 1.3, 0.34), (4.8, 72, 1.0, 0.26), (5.6, 74, 1.2, 0.30),
        (6.4, 76, 1.4, 0.34), (8.0, 77, 1.2, 0.32), (8.8, 76, 0.9, 0.25), (9.6, 72, 1.2, 0.30),
        (10.4, 69, 1.2, 0.28), (12.0, 74, 1.2, 0.32), (12.8, 76, 1.0, 0.28), (13.6, 79, 1.4, 0.34),
        (14.8, 74, 1.1, 0.24),
    ]
    for st, m, d, a in melody:
        add_marimba_note(buf, st, midi_to_hz(m), d, a)

    # Soft bamboo flute answer
    add_flute_note(buf, 3.2, midi_to_hz(84), 1.4, 0.16)
    add_flute_note(buf, 11.2, midi_to_hz(81), 1.6, 0.16)
    write_wav(OUT_DIR / "bgm_dock_calm.wav", buf)


def build_sea_adventure():
    # 16-second loop @ 90 BPM (24 eighth-like beats)
    loop_sec = 16.0
    buf = [0.0] * int(loop_sec * RATE)

    # Buoyant D-Dorian / G coastal groove
    chords = [
        (0.0, 4.0, [50, 57, 62, 65]),
        (4.0, 4.0, [48, 55, 60, 64]),
        (8.0, 4.0, [46, 53, 58, 62]),
        (12.0, 4.0, [45, 52, 57, 61]),
    ]
    for st, d, notes in chords:
        add_pad_chord(buf, st, [midi_to_hz(m) for m in notes], d + 0.3, 0.20)

    # Rhythmic plucked maritime ostinato
    bass_pattern = [50, 57, 62, 57, 48, 55, 60, 55, 46, 53, 58, 53, 45, 52, 57, 52]
    for idx, m in enumerate(bass_pattern):
        add_marimba_note(buf, idx * 1.0, midi_to_hz(m), 0.85, 0.30)
        add_marimba_note(buf, idx * 1.0 + 0.5, midi_to_hz(m + 12), 0.55, 0.18)

    # Sea breeze flute melody
    flute = [
        (0.5, 74, 1.3, 0.22), (2.0, 77, 0.9, 0.22), (3.0, 79, 1.2, 0.24),
        (4.5, 76, 1.4, 0.22), (6.5, 74, 1.1, 0.20),
        (8.5, 74, 1.0, 0.22), (9.5, 77, 1.0, 0.24), (10.5, 81, 1.5, 0.26),
        (12.5, 79, 1.2, 0.22), (14.0, 76, 1.4, 0.20),
    ]
    for st, m, d, a in flute:
        add_flute_note(buf, st, midi_to_hz(m), d, a)

    write_wav(OUT_DIR / "bgm_sea_adventure.wav", buf)


def main():
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    build_dock_calm()
    build_sea_adventure()
    print(f"Synthesized bgm_dock_calm.wav & bgm_sea_adventure.wav into {OUT_DIR}")


if __name__ == "__main__":
    main()
