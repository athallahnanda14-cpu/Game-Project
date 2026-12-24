"""Original soundtrack of Lumenfall, written as code: chords, motifs and patterns -> MIDI -> FluidSynth -> OGG loops."""

import mido, os, sys, subprocess, random, wave, numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
SF = "/usr/share/sounds/sf2/FluidR3_GM.sf2"
PPQ = 480
NN = dict(C=0, D=2, E=4, F=5, G=7, A=9, B=11)


def pc(s):
    return (NN[s[0]] + s.count("#") - s[1:].count("b")) % 12


def note(s):
    i = next((k for k, c in enumerate(s) if c.isdigit()))
    return 12 * (int(s[i:]) + 1) + pc(s[:i])


QUAL = {
    "": (0, 4, 7),
    "m": (0, 3, 7),
    "7": (0, 4, 7, 10),
    "maj7": (0, 4, 7, 11),
    "m7": (0, 3, 7, 10),
    "sus4": (0, 5, 7),
    "sus2": (0, 2, 7),
    "add9": (0, 4, 7, 14),
    "m9": (0, 3, 7, 14),
    "dim": (0, 3, 6),
    "5": (0, 7, 12),
}


def chord(s):
    b = None
    if "/" in s:
        s, b = s.split("/")
    k = 2 if len(s) > 1 and s[1] in "#b" else 1
    r = pc(s[:k])
    return (r, QUAL[s[k:]], pc(b) if b else r)


class Song:

    def __init__(s, bpm, beats=4, seed=1):
        s.bpm = bpm
        s.bt = beats
        s.ev = []
        s.prog = {}
        s.vol = {}
        s.pan = {}
        s.r = random.Random(seed)
        s.len = 0

    def inst(s, ch, prog, vol=90, pan=64, rv=60):
        s.prog[ch] = prog
        s.vol[ch] = (vol, rv)
        s.pan[ch] = pan

    def n(s, ch, t, d, p, v):
        v = int(max(1, min(127, v + s.r.randint(-5, 5))))
        t = max(0, t + s.r.uniform(-0.012, 0.012))
        s.ev.append((t, 1, ch, int(p), v))
        s.ev.append((t + max(d * 0.96, 0.03), 0, ch, int(p), 0))
        s.len = max(s.len, t + d)

    def voicing(s, c, lo):
        r, q, b = chord(c)
        return sorted((lo + (r + i - lo) % 12 + (12 if i > 11 else 0) for i in q))

    def pad(s, ch, prog, t0, lo=55, v=60, spread=False):
        for i, c in enumerate(prog):
            if c == "-":
                continue
            for k, p in enumerate(s.voicing(c, lo)):
                s.n(ch, t0 + i * s.bt, s.bt, p + (12 if spread and k == 1 else 0), v)

    def bass(s, ch, prog, t0, pat=((0, 2), (2, 2)), lo=36, v=80, alt=True):
        for i, c in enumerate(prog):
            if c == "-":
                continue
            r, q, b = chord(c)
            root = lo + (b - lo) % 12
            for j, (o, d) in enumerate(pat):
                s.n(ch, t0 + i * s.bt + o, d, root + (7 if alt and j % 2 else 0), v)

    def arp(s, ch, prog, t0, step=0.5, lo=60, v=62, shape=(0, 1, 2, 3, 2, 1), dur=None, octs=2):
        for i, c in enumerate(prog):
            if c == "-":
                continue
            r, q, b = chord(c)
            base = [lo + (r + x - lo) % 12 for x in q[:3]]
            ns = sorted(base) + [x + 12 for x in sorted(base)][: 3 * (octs - 1)]
            m = int(round(s.bt / step))
            for k in range(m):
                s.n(
                    ch,
                    t0 + i * s.bt + k * step,
                    dur or step * 1.6,
                    ns[shape[k % len(shape)] % len(ns)],
                    v + (8 if k == 0 else 0),
                )

    def mel(s, ch, t0, line, v=88, tr=0):
        t = t0
        for tok in line.split():
            if tok == "|":
                continue
            p, d = tok.split(":")
            d = float(d)
            if p != "r":
                [s.n(ch, t, d, note(x) + tr, v + (4 if (t - t0) % s.bt < 0.01 else 0)) for x in p.split("+")]
            t += d
        return t - t0

    def drum(s, t0, bars, pat, v=90):
        for b in range(bars):
            for key, hits in pat.items():
                for h in hits:
                    o, a = h if isinstance(h, tuple) else (h, 1.0)
                    s.n(9, t0 + b * s.bt + o, 0.2, key, v * a)

    def ost(s, ch, prog, t0, rhythm, lo=48, v=80, degs=(0, 0, 7, 0, 3, 0, 7, 0), d=0.22):
        for i, c in enumerate(prog):
            r, q, b = chord(c)
            root = lo + (r - lo) % 12
            third = q[1] if q[1] in (3, 4) else 5
            for k, o in enumerate(rhythm):
                g = degs[k % len(degs)]
                g = third if g == 3 else g
                s.n(ch, t0 + i * s.bt + o, d, root + g, v + (12 if o % 1 == 0 else 0))

    def render(s, name, gain=0.55, q=4.5):
        mf = mido.MidiFile(ticks_per_beat=PPQ)
        tr = mido.MidiTrack()
        mf.tracks.append(tr)
        tr.append(mido.MetaMessage("set_tempo", tempo=mido.bpm2tempo(s.bpm), time=0))
        for ch, p in s.prog.items():
            tr.append(mido.Message("program_change", channel=ch, program=p, time=0))
            tr.append(mido.Message("control_change", channel=ch, control=7, value=s.vol[ch][0], time=0))
            tr.append(mido.Message("control_change", channel=ch, control=10, value=s.pan[ch], time=0))
            tr.append(mido.Message("control_change", channel=ch, control=91, value=s.vol[ch][1], time=0))
        last = 0
        for t, on, ch, p, v in sorted(s.ev, key=lambda e: (e[0], e[1])):
            k = int(t * PPQ)
            tr.append(
                mido.Message(
                    "note_on" if on else "note_off", channel=ch, note=min(127, max(0, p)), velocity=v, time=k - last
                )
            )
            last = k
        mid = f"/tmp/{name}.mid"
        wv = f"/tmp/{name}.wav"
        mf.save(mid)
        subprocess.run(
            [
                "fluidsynth",
                "-ni",
                "-F",
                wv,
                "-r",
                "44100",
                "-g",
                str(gain),
                "-R",
                "1",
                "-C",
                "1",
                "-o",
                "synth.reverb.room-size=0.72",
                "-o",
                "synth.reverb.level=0.75",
                "-o",
                "synth.reverb.damp=0.25",
                "-o",
                "synth.polyphony=512",
                SF,
                mid,
            ],
            capture_output=True,
            check=True,
        )
        w = wave.open(wv)
        x = np.frombuffer(w.readframes(w.getnframes()), "<i2").reshape(-1, 2).astype(np.float32) / 32768
        total = int(round(np.ceil(s.len / s.bt - 0.001) * s.bt * 60 / s.bpm * 44100))
        y = np.zeros((total, 2), np.float32)
        m = min(total, len(x))
        y[:m] = x[:m]
        tail = x[total : total + int(4 * 44100)]
        k = min(len(tail), total)
        y[:k] += tail[:k] * np.linspace(1, 0, k)[:, None]
        rms = np.sqrt((y**2).mean())
        y *= 0.115 / max(rms, 1e-05)
        pk = np.abs(y).max()
        y = np.tanh(y * 1.02) if pk > 0.98 else y
        o = wave.open(wv, "wb")
        o.setnchannels(2)
        o.setsampwidth(2)
        o.setframerate(44100)
        o.writeframes((np.clip(y, -1, 1) * 32767).astype("<i2").tobytes())
        o.close()
        subprocess.run(
            [
                "ffmpeg",
                "-y",
                "-loglevel",
                "error",
                "-i",
                wv,
                "-c:a",
                "libvorbis",
                "-q:a",
                str(q),
                f"{HERE}/music/{name}.ogg",
            ],
            check=True,
        )
        print(name, round(total / 44100, 1), "s  peak", round(float(pk), 2), " rms-in", round(float(rms), 3))


(
    PIANO,
    EP,
    CEL,
    GLOCK,
    MBOX,
    VIB,
    NGT,
    PIZZ,
    HARP,
    TIMP,
    STR,
    SLOW,
    CHOIR,
    OOH,
    BRASS,
    TPT,
    HORN,
    OBOE,
    CLAR,
    FLUTE,
    PAN,
    OCA,
    ACC,
    VLN,
    VLA,
    CELLO,
    TREM,
    PADW,
    HALO,
    KOTO,
    ORG,
    TBN,
    BELLS,
) = (
    0,
    4,
    8,
    9,
    10,
    11,
    24,
    45,
    46,
    47,
    48,
    49,
    52,
    53,
    61,
    56,
    60,
    68,
    71,
    73,
    75,
    79,
    21,
    40,
    41,
    42,
    44,
    89,
    94,
    107,
    19,
    57,
    14,
)
M1 = "A4:1 D5:1 E5:1 F#5:1 | A5:2 G5:1 F#5:1 | E5:1.5 F#5:.5 E5:1 C#5:1 | D5:3 r:1"
M2 = "B4:1 D5:1 F#5:1 A5:1 | B5:2 A5:1 F#5:1 | G5:1.5 F#5:.5 E5:1 F#5:1 | E5:3 r:1"
M3 = "D5:1 F#5:1 A5:1 D6:1 | C#6:2 A5:1 F#5:1 | B5:1.5 A5:.5 G5:1 E5:1 | F#5:2 E5:1 C#5:1"
M4 = "A4:1 D5:1 E5:1 F#5:1 | B5:2 A5:1 G5:1 | F#5:1 E5:1 D5:1 C#5:1 | D5:4"
P1 = "D A/C# Bm G D/F# G A D".split()
P2 = "Bm G D A Bm G A A".split()


def title():
    s = Song(76)
    [
        s.inst(*a)
        for a in (
            (0, PIANO, 92),
            (1, SLOW, 70, 54, 90),
            (2, CHOIR, 62, 74, 100),
            (3, FLUTE, 88, 58, 90),
            (4, VLN, 84, 70, 90),
            (5, HARP, 74, 44, 80),
            (6, CELLO, 76, 60, 80),
            (7, GLOCK, 54, 80, 90),
            (8, HORN, 66, 50, 90),
            (10, TIMP, 74, 64, 90),
        )
    ]
    b = 4
    s.arp(0, P1, 0, 0.5, 50, 56, (0, 2, 3, 4, 5, 4, 3, 2))
    s.pad(1, P1, 0, 55, 38)
    s.arp(0, P1, 32, 0.5, 50, 60, (0, 2, 3, 4, 5, 4, 3, 2))
    s.pad(1, P1, 32, 55, 50)
    s.bass(6, P1, 32, ((0, 4),), 38, 66)
    s.mel(3, 32, M1 + " | " + M2, 84)
    s.pad(2, P2, 64, 57, 52)
    s.arp(5, P2, 64, 0.25, 50, 54, (0, 1, 2, 3, 4, 5, 4, 3))
    s.pad(1, P2, 64, 55, 62)
    s.bass(6, P2, 64, ((0, 4),), 38, 78)
    s.mel(4, 64, M3 + " | " + M2, 92)
    s.mel(7, 64, M3, 50, 12)
    s.pad(2, P1, 96, 57, 66)
    s.pad(1, P1, 96, 55, 74, True)
    s.arp(5, P1, 96, 0.25, 50, 60, (0, 1, 2, 3, 4, 5, 4, 3))
    s.bass(6, P1, 96, ((0, 2), (2, 2)), 38, 86)
    s.mel(4, 96, M1 + " | " + M4, 100, 0)
    s.mel(8, 96, M1 + " | " + M4, 78, -12)
    s.bass(10, P1, 96, ((0, 0.5), (3.5, 0.5)), 38, 74, False)
    s.arp(0, P1[:4], 128, 0.5, 50, 50, (0, 2, 3, 4, 5, 4, 3, 2))
    s.pad(1, P1[:4], 128, 55, 36)
    s.render("music_title")


def meadow():
    s = Song(104)
    G = "G D/F# Em C G/B C D D".split()
    H = "Em C G D Em C Am7 D".split()
    [
        s.inst(*a)
        for a in (
            (0, NGT, 88, 50),
            (1, STR, 58, 64, 90),
            (2, FLUTE, 90, 60, 80),
            (3, VLN, 78, 74, 80),
            (4, HARP, 66, 80, 70),
            (5, 32, 80, 64, 30),
            (6, CLAR, 72, 54, 70),
            (7, GLOCK, 46, 84, 90),
        )
    ]
    a = "D5:1 G5:1 A5:1 B5:1 | D6:2 C6:1 B5:1 | A5:1.5 B5:.5 A5:1 F#5:1 | G5:3 r:1 | E5:1 G5:1 B5:1 D6:1 | E6:2 D6:1 B5:1 | C6:1 B5:1 A5:1 G5:1 | A5:3 r:1"
    b2 = "B5:1.5 A5:.5 G5:2 | C6:1 B5:1 G5:1 E5:1 | D5:1 G5:1 B5:1 D6:1 | A5:3 r:1 | B5:1.5 C6:.5 D6:2 | E6:1 D6:1 C6:1 B5:1 | A5:1 B5:.5 A5:.5 G5:1 E5:1 | F#5:2 A5:2"
    for k, t in enumerate(range(0, 192, 32)):
        pr = H if k in (2, 4) else G
        s.arp(0, pr, t, 0.5, 52, 62, (0, 2, 3, 4, 3, 2, 4, 3))
        s.pad(1, pr, t, 55, 40 + 5 * (k > 1))
        s.bass(5, pr, t, ((0, 1.5), (2, 1.5)), 31, 66)
        (
            s.drum(t, 8, {70: [(0.5, 0.5), (1.5, 0.5), (2.5, 0.5), (3.5, 0.5)], 75: [(1, 0.4), (3, 0.4)]}, 62)
            if k > 0
            else None
        )
        k in (3, 4, 5) and s.arp(4, pr, t, 0.25, 60, 42, (0, 1, 2, 3, 4, 5, 4, 3))
    s.mel(2, 32, a, 86)
    s.mel(3, 64, b2, 78)
    s.mel(2, 64, b2, 60, 0)
    s.mel(2, 96, a, 90)
    s.mel(6, 96, a, 62, -12)
    s.mel(3, 128, b2, 88)
    s.mel(7, 128, b2, 40, 12)
    s.mel(2, 160, a, 78)
    s.render("music_meadow")


def village():
    s = Song(126, 3)
    C = "C G/B Am Em F C/E Dm G".split()
    D = "F G Em Am Dm G C C".split()
    [
        s.inst(*a)
        for a in (
            (0, PIZZ, 92, 50),
            (1, ACC, 58, 74, 60),
            (2, CLAR, 90, 60, 60),
            (3, FLUTE, 80, 70, 70),
            (4, NGT, 80, 44),
            (5, 32, 84, 64, 20),
            (6, GLOCK, 50, 84, 80),
            (7, STR, 50, 64, 80),
        )
    ]
    a = "E5:2 G5:1 | D5:2 G5:1 | C5:1 E5:1 A5:1 | G5:3 | A5:2 F5:1 | G5:2 E5:1 | F5:1 E5:1 D5:1 | D5:2 G4:1"
    b2 = "A5:1 C6:1 A5:1 | B5:1 D6:1 B5:1 | G5:1 B5:1 G5:1 | A5:3 | F5:1 A5:1 D6:1 | C6:1 B5:1 A5:1 | G5:2 E5:1 | C5:3"
    for k, t in enumerate(range(0, 144, 24)):
        pr = D if k in (2, 4) else C
        for i, c in enumerate(pr):
            (
                s.pad(4, [c], t + i * 3 + 1, 55, 46)
                if False
                else [s.n(4, t + i * 3 + o, 0.8, p, 50) for o in (1, 2) for p in s.voicing(c, 55)]
            )
        s.bass(5, pr, t, ((0, 1),), 36, 78, False)
        s.pad(7, pr, t, 57, 34)
        k > 0 and s.pad(1, pr, t, 60, 30)
        s.drum(t, 8, {54: [(1, 0.5), (2, 0.5)], 76: [(0, 0.5)]}, 60) if k > 1 else None
    s.mel(2, 24, a, 88)
    s.mel(3, 48, b2, 84)
    s.mel(0, 48, b2, 60, -12)
    s.mel(2, 72, a, 88)
    s.mel(3, 72, a, 66, 12)
    s.mel(2, 96, b2, 86)
    s.mel(6, 96, b2, 46, 12)
    s.mel(3, 120, a, 80)
    s.render("music_village")


def forest():
    s = Song(84)
    E = "Em9 D Cmaj7 D Em9 G A Bm".replace("Em9", "Em").split()
    F_ = "Cmaj7 D Em Em Am7 Bm7 Cmaj7 D".split()
    [
        s.inst(*a)
        for a in (
            (0, HARP, 86, 50, 90),
            (1, PADW, 56, 64, 100),
            (2, PAN, 88, 58, 100),
            (3, CEL, 66, 78, 100),
            (4, SLOW, 52, 64, 100),
            (5, CELLO, 70, 54, 80),
            (6, OCA, 80, 70, 100),
        )
    ]
    a = "B4:1.5 E5:.5 F#5:2 | A5:1 F#5:1 D5:2 | E5:1.5 G5:.5 B5:2 | A5:3 r:1 | B5:1.5 A5:.5 G5:1 E5:1 | D5:2 G5:2 | E5:1 C#5:1 A4:2 | B4:3 r:1"
    b2 = "G5:3 B5:1 | A5:2 F#5:2 | G5:1 E5:1 B4:2 | E5:3 r:1 | C5:1 E5:1 G5:1 A5:1 | B5:3 A5:1 | G5:2 E5:2 | F#5:3 r:1"
    for k, t in enumerate(range(0, 160, 32)):
        pr = F_ if k in (2, 4) else E
        s.arp(0, pr, t, 0.5, 52, 58, (0, 3, 2, 4, 3, 5, 4, 2))
        s.pad(1, pr, t, 57, 44)
        k > 0 and s.pad(4, pr, t, 55, 38)
        s.bass(5, pr, t, ((0, 4),), 40, 54)
        s.arp(3, pr, t, 1, 72, 40, (2, 0, 3, 1)) if k > 1 else None
    s.mel(2, 32, a, 82)
    s.mel(6, 64, b2, 80)
    s.mel(2, 96, a, 86)
    s.mel(6, 96, a, 54, 12)
    s.mel(2, 128, b2, 78)
    s.render("music_forest")


def lake():
    s = Song(70)
    E = "Fmaj7 G Em7 Am7 Fmaj7 G C Cmaj7".split()
    [
        s.inst(*a)
        for a in (
            (0, EP, 80, 56, 80),
            (1, HALO, 44, 64, 110),
            (2, OBOE, 80, 60, 90),
            (3, CEL, 70, 80, 110),
            (4, HARP, 74, 44, 100),
            (5, SLOW, 56, 64, 100),
            (6, VLN, 70, 72, 100),
        )
    ]
    a = "C5:1 E5:1 G5:1 B5:1 | A5:2 G5:1 D5:1 | E5:1.5 G5:.5 D5:2 | C5:3 r:1 | A4:1 C5:1 E5:1 A5:1 | B5:2 A5:1 G5:1 | G5:1.5 E5:.5 C5:2 | B4:3 r:1"
    for k, t in enumerate(range(0, 128, 32)):
        s.arp(0, E, t, 0.5, 53, 52, (0, 2, 3, 4, 5, 4, 3, 2))
        s.pad(1, E, t, 60, 40)
        s.pad(5, E, t, 55, 34 + 6 * k)
        k % 2 and s.arp(4, E, t, 0.25, 53, 40, (0, 1, 2, 3, 4, 5, 4, 3))
        s.arp(3, E, t, 2, 76, 40, (2, 0))
    s.mel(2, 32, a, 78)
    s.mel(6, 64, a, 72, 12)
    s.mel(2, 96, a, 80)
    s.mel(3, 96, a, 42, 12)
    s.render("music_lake")


def temple():
    s = Song(72)
    E = "Am F Dm E Am G F E".split()
    H = "Dm Am F C Dm Am E E".split()
    [
        s.inst(*a)
        for a in (
            (0, HARP, 78, 44, 110),
            (1, CHOIR, 66, 64, 120),
            (2, CELLO, 88, 58, 100),
            (3, BELLS, 54, 78, 120),
            (4, SLOW, 60, 64, 110),
            (5, FLUTE, 74, 70, 110),
            (10, TIMP, 62, 64, 110),
        )
    ]
    a = "E5:2 A5:1 B5:1 | C6:2 A5:2 | F5:1 A5:1 G5:1 F5:1 | E5:3 r:1 | A5:1.5 B5:.5 C6:1 E6:1 | D6:2 B5:2 | C6:1 B5:1 A5:1 F5:1 | G#5:3 r:1"
    for k, t in enumerate(range(0, 128, 32)):
        pr = H if k == 2 else E
        s.arp(0, pr, t, 0.5, 52, 54, (0, 1, 2, 3, 4, 3, 2, 1))
        s.pad(4, pr, t, 52, 42)
        k > 0 and s.pad(1, pr, t, 57, 50)
        (
            s.bass(3, pr[::2], t, ((0, 4),), 57, 44, False)
            if False
            else [s.n(3, t + i * 8, 6, 57 + (chord(c)[0] - 57) % 12, 46) for i, c in enumerate(pr[::2])]
        )
        k > 1 and s.bass(10, pr, t, ((0, 1),), 40, 58, False)
    s.mel(2, 32, a, 84, -12)
    s.mel(
        5,
        64,
        "D5:2 F5:1 A5:1 | C6:3 A5:1 | A5:1 G5:1 F5:1 E5:1 | G5:4 | F5:1 A5:1 D6:2 | C6:1 B5:1 A5:2 | B5:2 G#5:1 E5:1 | E5:4",
        74,
    )
    s.mel(2, 96, a, 88, -12)
    s.mel(5, 96, a, 60)
    s.render("music_temple")


def snow():
    s = Song(80)
    E = "C#m A E B C#m A F#m G#".split()
    [
        s.inst(*a)
        for a in (
            (0, MBOX, 78, 72, 110),
            (1, SLOW, 62, 64, 110),
            (2, OBOE, 76, 56, 100),
            (3, HARP, 66, 44, 100),
            (4, CHOIR, 48, 64, 120),
            (5, CELLO, 70, 60, 90),
            (6, VLN, 74, 74, 110),
        )
    ]
    a = "G#4:1 C#5:1 D#5:1 E5:1 | G#5:2 F#5:1 E5:1 | B4:1.5 E5:.5 F#5:1 G#5:1 | F#5:3 r:1 | E5:1 G#5:1 C#6:1 B5:1 | A5:2 G#5:1 E5:1 | F#5:1 A5:1 G#5:1 F#5:1 | G#5:2 B#4:2"
    a = a.replace("B#4", "C5")
    for k, t in enumerate(range(0, 128, 32)):
        s.arp(0, E, t, 0.5, 68, 52, (0, 2, 1, 3, 2, 4, 3, 1))
        s.pad(1, E, t, 52, 40 + 5 * k)
        s.bass(5, E, t, ((0, 4),), 37, 56)
        k > 1 and s.pad(4, E, t, 60, 44)
        k % 2 and s.arp(3, E, t, 0.5, 56, 44, (0, 1, 2, 3, 4, 5, 4, 3))
    s.mel(2, 32, a, 78)
    s.mel(6, 64, a, 78, 12)
    s.mel(2, 96, a, 82)
    s.mel(0, 96, a, 52, 12)
    s.render("music_snow")


def ash():
    s = Song(62)
    E = "Dm Bb Gm A Dm C Bb A".split()
    [
        s.inst(*a)
        for a in (
            (0, CELLO, 90, 56, 100),
            (1, SLOW, 66, 64, 110),
            (2, OOH, 60, 64, 120),
            (3, TREM, 54, 70, 100),
            (4, HORN, 70, 50, 110),
            (5, 43, 84, 64, 70),
            (10, TIMP, 84, 64, 110),
            (6, BELLS, 50, 80, 120),
        )
    ]
    a = "D4:2 F4:1 A4:1 | Bb4:3 A4:1 | G4:1 A4:1 Bb4:1 D5:1 | C#5:3 r:1 | D5:2 A4:1 F4:1 | E4:2 G4:2 | F4:1 E4:1 D4:1 F4:1 | E4:3 r:1"
    for k, t in enumerate(range(0, 96, 32)):
        s.pad(1, E, t, 50, 46)
        s.pad(3, E, t, 57, 30 + 8 * k)
        s.bass(5, E, t, ((0, 4),), 26, 66, False)
        s.bass(10, E, t, ((0, 0.5), (0.5, 0.5), (2.5, 0.5)), 38, 58, False)
        k and s.pad(2, E, t, 57, 48)
        [s.n(6, t + i * 8, 7, 62, 40) for i in range(4)]
    s.mel(0, 0, a, 74)
    s.mel(4, 32, a, 76, 0)
    s.mel(0, 64, a, 84)
    s.mel(4, 64, a, 60, 12)
    s.render("music_ash")


def night():
    s = Song(66)
    E = "G D/F# Em Bm C G/B Am7 D".split()
    [
        s.inst(*a)
        for a in (
            (0, PIANO, 88, 60, 90),
            (1, SLOW, 54, 64, 110),
            (2, FLUTE, 66, 70, 110),
            (3, CEL, 56, 80, 110),
            (4, CELLO, 62, 54, 90),
        )
    ]
    for k, t in enumerate(range(0, 128, 32)):
        s.arp(0, E, t, 0.5, 50, 44, (0, 2, 3, 4, 5, 4, 3, 2))
        k and s.pad(1, E, t, 55, 34 + 3 * k)
        k > 1 and s.bass(4, E, t, ((0, 4),), 40, 50)
    q = " | ".join((M1, M2))
    s.mel(0, 0, q, 74, 5)
    s.mel(
        0,
        32,
        "B5:2 D6:1 B5:1 | A5:3 F#5:1 | G5:1 B5:1 A5:1 G5:1 | F#5:3 r:1 | E5:1 G5:1 C6:2 | B5:1 D6:1 G5:2 | A5:1 G5:1 E5:1 C5:1 | D5:3 r:1",
        74,
    )
    s.mel(2, 64, q, 66, 5)
    s.mel(0, 96, q, 76, 5)
    s.mel(3, 96, q, 36, 17)
    s.render("music_night")


def battle():
    s = Song(152)
    E = "Em C D Bm Em C Am B".split()
    H = "C D Em Em C D G B".split()
    [
        s.inst(*a)
        for a in (
            (0, STR, 92, 52, 50),
            (1, BRASS, 84, 74, 60),
            (2, VLN, 96, 60, 60),
            (3, 43, 90, 64, 30),
            (4, CHOIR, 60, 64, 90),
            (5, TPT, 74, 70, 60),
            (6, 30, 46, 40, 40),
            (10, TIMP, 88, 64, 60),
            (7, HORN, 78, 50, 70),
        )
    ]
    e8 = [i * 0.5 for i in range(8)]
    a = "B4:1 E5:1 F#5:1 G5:1 | B5:2 A5:1 G5:1 | F#5:1.5 G5:.5 F#5:1 D5:1 | D5:2 F#5:2 | E5:1 G5:1 B5:1 D6:1 | E6:2 D6:1 C6:1 | C6:1 B5:1 A5:1 G5:1 | F#5:2 D#5:1 F#5:1"
    b2 = "G5:1.5 E5:.5 G5:1 C6:1 | A5:1.5 F#5:.5 A5:1 D6:1 | B5:2 G5:1 E5:1 | B5:3 r:1 | C6:1 B5:1 G5:1 E5:1 | D6:1 C6:1 A5:1 F#5:1 | G5:1 B5:1 D6:1 G6:1 | F#6:2 D#6:2"
    kit = {36: [0, (1.5, 0.8), 2, (2.75, 0.6)], 38: [1, 3], 42: [(i * 0.5, 0.6 if i % 2 else 0.9) for i in range(8)]}
    big = {41: [0, (0.75, 0.7), 1.5, (2.5, 0.8), 3], 45: [(3.5, 0.8)], 49: []}
    for k, t in enumerate(range(0, 192, 32)):
        pr = H if k in (2, 5) else E
        s.ost(0, pr, t, e8, 52, 78)
        s.ost(3, pr, t, [0, 0.5, 1.5, 2, 2.5, 3.5], 28, 88, (0, 0, 0, 0, 7, 0), 0.3)
        s.drum(t, 8, kit if k else big, 96)
        k and s.drum(t, 8, big, 78)
        s.drum(t, 1, {49: [0]}, 100)
        s.bass(10, pr, t, ((0, 0.5), (1.5, 0.5), (3, 0.5)), 40, 86, False)
        k > 0 and [
            s.n(1, t + i * 4 + o, 0.4, p, 84) for i, c in enumerate(pr) for o in (0, 1.5, 3) for p in s.voicing(c, 52)
        ]
        k > 1 and s.pad(4, pr, t, 60, 58)
        k > 0 and s.ost(6, pr, t, [0, 0.5, 1.5, 2, 3], 40, 70, (0, 0, 0, 0, 0), 0.4)
    s.mel(2, 32, a, 98)
    s.mel(7, 32, a, 70, -12)
    s.mel(2, 64, b2, 100)
    s.mel(5, 64, b2, 74)
    s.mel(2, 96, a, 102)
    s.mel(5, 96, a, 80)
    s.mel(7, 128, a, 92, -12)
    s.mel(2, 160, b2, 104)
    s.mel(5, 160, b2, 82, 0)
    s.render("music_battle")


def boss():
    s = Song(164)
    E = "Cm Ab Bb G Cm Ab Fm G".split()
    H = "Ab Bb Cm Cm Fm G Ab G".split()
    I = "Cm - Cm - Cm - G -".replace("-", "Cm").split()
    [
        s.inst(*a)
        for a in (
            (0, STR, 94, 52, 50),
            (1, BRASS, 92, 74, 60),
            (2, CHOIR, 92, 64, 90),
            (3, 43, 94, 64, 30),
            (4, ORG, 66, 64, 90),
            (5, TPT, 84, 70, 60),
            (6, 30, 56, 40, 40),
            (10, TIMP, 98, 64, 60),
            (7, TBN, 88, 50, 60),
            (8, VLN, 88, 60, 60),
            (11, BELLS, 62, 80, 90),
        )
    ]
    e8 = [i * 0.5 for i in range(8)]
    a = "G4:1 C5:1 D5:1 Eb5:1 | G5:2 F5:1 Eb5:1 | D5:1.5 Eb5:.5 D5:1 Bb4:1 | B4:2 D5:2 | C5:1 Eb5:1 G5:1 Bb5:1 | C6:2 Bb5:1 Ab5:1 | Ab5:1 G5:1 F5:1 Eb5:1 | D5:2 B4:2"
    b2 = "C6:2 Bb5:1 Ab5:1 | D6:2 C6:1 Bb5:1 | Eb6:3 D6:1 | C6:2 G5:2 | Ab5:1 C6:1 F6:2 | D6:1 B5:1 G5:2 | C6:1 Eb6:1 Ab6:1 G6:1 | G6:2 F6:1 D6:1"
    kit = {36: [0, 0.5, (1, 0.6), 1.5, 2, 2.5, (3, 0.6), 3.5], 38: [1, 3], 42: [(i * 0.5, 0.7) for i in range(8)]}
    tk = {41: [0, 0.75, 1.5, 2.25, 3], 43: [(3.5, 0.9)], 45: [(2.75, 0.7)]}
    for k, t in enumerate(range(0, 224, 32)):
        pr = I if k == 0 else H if k in (3, 6) else E
        s.ost(
            0,
            pr,
            t,
            [i * 0.25 for i in range(16)] if k in (2, 5) else e8,
            48,
            80,
            (0, 0, 7, 0, 3, 0, 7, 0) if k not in (2, 5) else (0, 0, 7, 0, 3, 0, 7, 3),
            0.2,
        )
        s.ost(3, pr, t, e8, 24, 90, (0,) * 8, 0.3)
        s.drum(t, 8, tk, 96)
        k and k != 4 and s.drum(t, 8, kit, 100)
        s.drum(t, 1, {49: [0], 57: [0]}, 104)
        s.bass(10, pr, t, ((0, 0.5), (0.75, 0.5), (1.5, 0.5), (3, 0.5)), 36, 92, False)
        (
            [
                s.n(2, t + i * 4 + o, d, p, 88)
                for i, c in enumerate(pr)
                for o, d in ((0, 1.4), (1.5, 1.4), (3, 0.9))
                for p in s.voicing(c, 60)
            ]
            if k != 4
            else s.pad(2, pr, t, 60, 80)
        )
        k and s.pad(4, pr, t, 48, 60)
        k > 1 and k != 4 and s.ost(6, pr, t, e8, 36, 78, (0,) * 8, 0.25)
        k and [
            s.n(1, t + i * 4 + o, 0.4, p, 88)
            for i, c in enumerate(pr)
            for o in (0, 0.75, 1.5, 3)
            for p in s.voicing(c, 48)
        ]
        s.n(11, t, 8, 60, 60)
    s.mel(7, 32, a, 98, 0)
    s.mel(5, 64, a, 96)
    s.mel(8, 64, a, 90, 12)
    s.mel(5, 96, b2, 92, 0)
    s.mel(7, 96, b2, 84, -12)
    s.mel(8, 128, a, 84)
    s.mel(5, 160, a, 98)
    s.mel(8, 160, a, 92, 12)
    s.mel(7, 160, a, 84, -12)
    s.mel(5, 192, b2, 96)
    s.mel(8, 192, b2, 90)
    s.render("music_boss")


def gacha():
    s = Song(112)
    E = "Eb Bb/D Cm Ab Eb/G Ab Bb Bbsus4".split()
    H = "Ab Bb Gm Cm Ab Bb Eb Bb".split()
    [
        s.inst(*a)
        for a in (
            (0, CEL, 86, 70, 100),
            (1, PADW, 60, 64, 110),
            (2, HARP, 80, 46, 90),
            (3, VIB, 72, 78, 90),
            (4, 38, 72, 64, 20),
            (5, FLUTE, 76, 60, 100),
            (6, STR, 60, 64, 90),
            (7, GLOCK, 54, 84, 110),
        )
    ]
    a = "Bb4:1 Eb5:1 F5:1 G5:1 | Bb5:2 Ab5:1 G5:1 | F5:1.5 G5:.5 F5:1 D5:1 | Eb5:3 r:1 | G5:1 Bb5:1 Eb6:1 D6:1 | C6:2 Bb5:1 Ab5:1 | F5:1 G5:1 Ab5:1 Bb5:1 | Bb5:3 r:1"
    for k, t in enumerate(range(0, 160, 32)):
        pr = H if k in (2, 4) else E
        s.arp(2, pr, t, 0.25, 58, 48, (0, 1, 2, 3, 4, 5, 4, 3))
        s.pad(1, pr, t, 58, 44)
        k and s.bass(4, pr, t, ((0, 1.5), (2, 1), (3.5, 0.5)), 39, 72)
        k and s.drum(t, 8, {36: [0, 2], 39: [(1, 0.6), (3, 0.6)], 42: [(i * 0.5, 0.5) for i in range(8)]}, 64)
        k > 1 and s.pad(6, pr, t, 55, 42)
        s.arp(7, pr, t, 1, 82, 34, (2, 0, 1, 3))
    s.mel(0, 32, a, 80)
    s.mel(
        5,
        64,
        "C6:2 Eb6:2 | D6:2 Bb5:2 | Bb5:1 D6:1 G5:2 | G5:3 r:1 | Ab5:1 C6:1 Eb6:2 | D6:1 C6:1 Bb5:1 F5:1 | G5:1 Bb5:1 Eb6:2 | D6:2 Bb5:2",
        78,
    )
    s.mel(0, 96, a, 82)
    s.mel(5, 96, a, 66)
    s.mel(
        3,
        128,
        "C6:2 Eb6:2 | D6:2 Bb5:2 | Bb5:1 D6:1 G5:2 | G5:3 r:1 | Ab5:1 C6:1 Eb6:2 | D6:1 C6:1 Bb5:1 F5:1 | G5:1 Bb5:1 Eb6:2 | D6:2 Bb5:2",
        74,
    )
    s.render("music_gacha")


if __name__ == "__main__":
    A = dict(
        title=title,
        meadow=meadow,
        village=village,
        forest=forest,
        lake=lake,
        temple=temple,
        snow=snow,
        ash=ash,
        night=night,
        battle=battle,
        boss=boss,
        gacha=gacha,
    )
    [A[k]() for k in sys.argv[1:] or A]
