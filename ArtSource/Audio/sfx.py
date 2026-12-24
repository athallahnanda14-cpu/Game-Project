"""Every sound effect of Lumenfall, synthesised from scratch."""

import numpy as np, os, wave, sys
from scipy.signal import butter, sosfilt, fftconvolve

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "sfx")
R = np.random.RandomState(7)
tau = 2 * np.pi
T = lambda d: np.arange(int(SR * d)) / SR


def flt(x, lo=None, hi=None, o=2):
    sos = (
        butter(o, [lo, hi], "band", fs=SR, output="sos")
        if lo and hi
        else butter(o, lo or hi, "high" if lo else "low", fs=SR, output="sos")
    )
    return sosfilt(sos, x)


N = lambda n: R.randn(n)


def ad(t, a, d, p=1.0):
    return np.clip(t / max(a, 0.0001), 0, 1) * np.exp(-np.maximum(t - a, 0) / d) ** p


def swp(t, f0, f1, k=1.0):
    f = f0 + (f1 - f0) * (t / t[-1]) ** k
    return np.sin(tau * np.cumsum(f) / SR)


def nb(t, fc, bw):
    e = flt(N(len(t)), hi=max(bw, 20))
    q = flt(N(len(t)), hi=max(bw, 20))
    ph = tau * np.cumsum(fc * np.ones(len(t))) / SR
    x = e * np.cos(ph) + q * np.sin(ph)
    return x / (np.abs(x).max() + 1e-09)


def bell(t, f, partials=((1, 1, 1), (2.76, 0.5, 0.6), (5.4, 0.28, 0.35), (8.93, 0.16, 0.22)), d=0.6):
    return sum((a * np.sin(tau * f * r * t + R.rand() * 6) * np.exp(-t / (d * k)) for r, a, k in partials))


def rev(x, d=1.2, wet=0.3, lo=300):
    n = int(SR * d * 1.5)
    ir = N(n) * np.exp(-np.arange(n) / SR / (d / 3.2))
    ir = flt(ir, lo=lo)
    ir /= np.sqrt((ir**2).sum())
    y = np.pad(x, (0, n))
    w = fftconvolve(x, ir)[: len(y)]
    return y + np.pad(w, (0, len(y) - len(w))) * wet


def mix(*xs):
    n = max((len(x) for x in xs))
    o = np.zeros(n)
    [o.__setitem__(slice(0, len(x)), o[: len(x)] + x) for x in xs]
    return o


def at(x, s):
    return np.concatenate([np.zeros(int(SR * s)), x])


def sat(x, g=1.5):
    return np.tanh(x * g) / np.tanh(g)


def save(name, x, peak=0.88, fade=0.012):
    x = np.asarray(x, float)
    x = x - x.mean() if len(x) > 4000 else x
    e = np.where(np.abs(x) > 0.002 * np.abs(x).max())[0]
    x = x[: min(len(x), e[-1] + 800)] if len(e) else x
    k = min(int(SR * fade), len(x) // 3)
    x[-k:] *= np.linspace(1, 0, k)
    x[:32] *= np.linspace(0, 1, 32)
    x = x / (np.abs(x).max() + 1e-09) * peak
    with wave.open(f"{OUT}/{name}.wav", "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())


def whoosh(d, f0, f1, f2, bw, sharp=2.2, low=0):
    t = T(d)
    u = t / d
    fc = np.interp(u, [0, 0.45, 1], [f0, f1, f2])
    a = np.sin(np.pi * u**0.8) ** sharp
    x = nb(t, fc, bw) * a + 0.5 * nb(t, fc * 1.9, bw * 1.6) * a**1.5
    return x + (low * swp(t, 140, 55) * a if low else 0)


def thump(d, f0, f1, k=0.4):
    t = T(d)
    return swp(t, f0, f1, k) * ad(t, 0.002, d / 3.2)


def crack(d, lo, hi):
    t = T(d)
    return flt(N(len(t)), lo, hi) * ad(t, 0.0008, d / 4)


def metal(fs, d, dec):
    t = T(d)
    return sum(
        (
            1
            / (i + 1) ** 0.55
            * np.sin(tau * f * t * (1 + 0.0004 * np.sin(tau * 5 * t)) + R.rand() * 6)
            * np.exp(-t / (dec / (1 + i * 0.22)))
            for i, f in enumerate(fs)
        )
    )


def shimmer(notes, d, step, dec=0.5, up=2):
    return mix(
        *[
            at(bell(T(dec * 3), 440 * 2 ** ((n - 69) / 12), d=dec) * (0.9 - 0.02 * i), i * step)
            for i, n in enumerate(notes)
        ]
    )


def vox(d, f, form, grow=0.0, rough=0.35):
    t = T(d)
    fr = f(t / d) * (1 + 0.02 * np.sin(tau * 6 * t)) * (1 + rough * 0.12 * flt(N(len(t)), hi=60) / 0.1 * 0.2)
    ph = np.cumsum(fr) / SR
    s = 2 * (ph % 1) - 1
    s = s * (1 - rough * 0.5 + rough * 0.5 * np.sin(tau * 31 * t)) + 0.25 * N(len(t))
    return sum((a * flt(s, fc * 0.82, fc * 1.18, 2) for fc, a in form))


def make():
    for i, (a, b, c) in enumerate(((700, 2600, 900), (800, 3000, 1000), (620, 2300, 800))):
        save(f"swing_light{i + 1}", whoosh(0.2, a, b, c, 420))
    for i in range(2):
        save(f"swing_medium{i + 1}", whoosh(0.28, 480, 1900 + i * 250, 600, 380, low=0.12))
    for i in range(3):
        save(f"swing_heavy{i + 1}", sat(whoosh(0.42, 260, 1150 + i * 130, 260, 330, 2.0, low=0.45), 1.2))
    for i in range(4):
        p = 1 + (i - 1.5) * 0.07
        t = T(0.22)
        save(
            f"hit_cut{i + 1}",
            sat(
                mix(
                    crack(0.05, 2500, 9000) * 1.1,
                    crack(0.16, 500 * p, 2600) * 0.8,
                    thump(0.16, 210 * p, 70) * 1.0,
                    at(whoosh(0.13, 2600 * p, 5200, 3000, 700) * 0.5, 0.012),
                ),
                1.6,
            ),
        )
    for i in range(3):
        p = 1 - i * 0.08
        save(
            f"hit_heavy{i + 1}",
            rev(
                sat(
                    mix(
                        crack(0.07, 1500, 8000),
                        crack(0.3, 180, 1500) * 0.9,
                        thump(0.38, 170 * p, 38) * 1.5,
                        metal([820 * p, 1370 * p, 2210 * p], 0.3, 0.07) * 0.25,
                    ),
                    2.0,
                ),
                0.5,
                0.18,
            ),
        )
    save(
        "hit_finisher",
        rev(
            sat(
                mix(
                    crack(0.1, 1200, 9000),
                    crack(0.6, 90, 900),
                    thump(0.9, 150, 26, 0.3) * 1.8,
                    at(metal([980, 1630, 2710, 3950], 1.2, 0.4) * 0.35, 0.01),
                ),
                2.2,
            ),
            1.4,
            0.35,
        ),
    )
    save("crit", mix(metal([3150, 4720, 6300, 8400], 0.5, 0.12), crack(0.03, 5000, 14000) * 0.6))
    for i in range(2):
        p = 1 + i * 0.06
        save(
            f"parry{i + 1}",
            rev(
                mix(
                    crack(0.035, 3000, 15000) * 1.4,
                    metal([1480 * p, 2330 * p, 3570 * p, 4920 * p, 6480 * p, 8150 * p], 1.4, 0.42) * 0.9,
                    thump(0.16, 260, 90) * 0.7,
                    at(metal([2960 * p, 4440 * p], 0.9, 0.3) * 0.35, 0.03),
                ),
                1.3,
                0.3,
            ),
        )
    save(
        "guard",
        rev(mix(crack(0.05, 1200, 6000), metal([640, 1130, 1870, 2650], 0.5, 0.11), thump(0.2, 190, 70)), 0.5, 0.15),
    )
    save("guard_up", mix(whoosh(0.14, 900, 2100, 1500, 400) * 0.6, at(metal([1900, 2900], 0.2, 0.05) * 0.3, 0.05)))
    t = T(1.5)
    save(
        "perfect_dodge",
        rev(
            mix(
                whoosh(0.5, 300, 3200, 700, 500, 1.6),
                at(sum((np.sin(tau * f * t) * np.exp(-t / 0.45) for f in (880, 1318.5, 1760, 2637))) * 0.2, 0.05),
                swp(T(0.9), 420, 60, 0.5) * ad(T(0.9), 0.01, 0.3) * 0.7,
            ),
            1.6,
            0.4,
        ),
    )
    save("dash", whoosh(0.26, 420, 2100, 520, 520, 1.5, low=0.18))
    for i in range(2):
        save(f"jump{i + 1}", mix(whoosh(0.18, 380, 1100 + 120 * i, 600, 300) * 0.7, thump(0.09, 170, 90) * 0.4))
    save("land", mix(thump(0.14, 130, 48), crack(0.1, 200, 1800) * 0.5))
    save(
        "land_heavy",
        sat(mix(thump(0.45, 110, 30) * 1.4, crack(0.35, 90, 1400) * 0.8, at(crack(0.4, 500, 3500) * 0.16, 0.05)), 1.7),
    )
    save("climb", mix(crack(0.09, 400, 2600) * 0.7, thump(0.07, 160, 90) * 0.5))
    save(
        "glide_open",
        rev(mix(whoosh(0.5, 260, 900, 420, 260, 1.3), at(shimmer([84, 88, 91], 0, 0.05, 0.25) * 0.12, 0.08)), 0.8, 0.2),
    )
    for i in range(4):
        t = T(0.17)
        save(
            f"step_grass{i + 1}",
            nb(t, 2400 + 500 * R.rand(), 1500) * ad(t, 0.012, 0.035) + 0.4 * thump(0.17, 110, 60)[: len(t)],
        )
        save(
            f"step_stone{i + 1}",
            mix(crack(0.03, 1500, 6000), crack(0.07, 500, 2200) * 0.6, thump(0.06, 190, 110) * 0.6),
        )
        t = T(0.2)
        save(f"step_sand{i + 1}", nb(t, 3300, 2400) * ad(t, 0.03, 0.045))
        save(
            f"step_snow{i + 1}",
            flt(N(len(t)) * (R.rand(len(t)) > 0.55), 900, 5200) * ad(t, 0.02, 0.05)
            + thump(0.2, 95, 60)[: len(t)] * 0.3,
        )
        save(f"step_wood{i + 1}", mix(thump(0.1, 230 + 20 * i, 130), crack(0.04, 700, 2600) * 0.5))
    t = T(0.9)
    bub = (
        sum(
            (
                (
                    at(np.sin(tau * np.cumsum(np.linspace(f, f * 1.8, 1800)) / SR) * np.hanning(1800), s)[: len(t)]
                    if len(at(np.zeros(1800), s)) <= len(t)
                    else 0
                )
                for f, s in zip(R.rand(14) * 700 + 350, R.rand(14) * 0.7)
            )
        )
        if False
        else 0
    )
    save(
        "splash",
        rev(
            mix(
                nb(T(0.9), 1300, 1700) * ad(T(0.9), 0.01, 0.22),
                thump(0.3, 160, 60) * 0.6,
                *[
                    at(np.sin(tau * np.cumsum(np.linspace(f, f * 1.9, 1600)) / SR) * np.hanning(1600) * 0.25, s)
                    for f, s in zip(R.rand(16) * 700 + 320, R.rand(16) * 0.6)
                ],
            ),
            0.6,
            0.2,
        ),
    )
    save(
        "swim",
        mix(
            nb(T(0.5), 800, 900) * np.sin(np.pi * T(0.5) / 0.5) ** 1.5 * 0.8,
            *[
                at(np.sin(tau * np.cumsum(np.linspace(f, f * 1.7, 1300)) / SR) * np.hanning(1300) * 0.3, s)
                for f, s in zip(R.rand(6) * 500 + 300, R.rand(6) * 0.35)
            ],
        ),
    )
    save(
        "wave",
        rev(
            nb(T(1.1), np.interp(T(1.1), [0, 0.4, 1.1], [500, 1500, 400]), 1100) * np.sin(np.pi * T(1.1) / 1.1) ** 1.4,
            1.0,
            0.25,
        ),
    )
    save(
        "switch",
        rev(mix(whoosh(0.22, 600, 2600, 1300, 500) * 0.7, shimmer([79, 86, 91], 0, 0.035, 0.18) * 0.3), 0.5, 0.2),
    )
    save(
        "charge",
        rev(
            mix(
                swp(T(0.5), 180, 760, 1.6) * np.linspace(0, 1, len(T(0.5))) ** 1.5 * 0.5,
                nb(T(0.5), np.linspace(500, 3200, len(T(0.5))), 500) * np.linspace(0, 1, len(T(0.5))) ** 2 * 0.6,
            ),
            0.4,
            0.15,
        ),
    )
    save(
        "finisher_start",
        rev(
            mix(whoosh(0.6, 200, 2400, 900, 420, 1.2, low=0.5), at(metal([1480, 2220, 3330], 0.9, 0.3) * 0.4, 0.3)),
            1.0,
            0.3,
        ),
    )
    save(
        "cast_shot1",
        rev(
            mix(whoosh(0.24, 900, 2600, 700, 500) * 0.7, swp(T(0.24), 1300, 420, 0.6) * ad(T(0.24), 0.004, 0.08) * 0.6),
            0.5,
            0.18,
        ),
    )
    save(
        "cast_shot2",
        rev(
            mix(
                whoosh(0.24, 1000, 2900, 800, 520) * 0.7, swp(T(0.24), 1480, 480, 0.6) * ad(T(0.24), 0.004, 0.08) * 0.6
            ),
            0.5,
            0.18,
        ),
    )
    for i in range(3):
        save(
            f"cast_hit{i + 1}",
            rev(
                mix(
                    crack(0.08, 900, 6000) * 0.8,
                    swp(T(0.28), 900 + 90 * i, 160, 0.5) * ad(T(0.28), 0.002, 0.09),
                    shimmer([88 + i, 95 + i], 0, 0.02, 0.09) * 0.22,
                ),
                0.6,
                0.2,
            ),
        )
    a = lambda d: ad(T(d), 0.02, d / 3)
    save(
        "skill_lux",
        rev(
            mix(
                shimmer([72, 76, 79, 84, 88, 91, 96], 0, 0.055, 0.5) * 0.42,
                whoosh(0.9, 700, 4200, 1500, 900, 1.2) * 0.5,
            ),
            2.0,
            0.45,
        ),
    )
    save(
        "star_fall",
        rev(
            mix(
                swp(T(0.35), 2800, 700, 0.8) * ad(T(0.35), 0.004, 0.13) * 0.5,
                at(mix(crack(0.15, 700, 7000), thump(0.35, 150, 42), shimmer([91, 98], 0, 0.03, 0.2) * 0.3), 0.1),
            ),
            1.0,
            0.3,
        ),
    )
    save(
        "skill_ignis",
        rev(
            sat(
                mix(
                    nb(T(1.2), np.interp(T(1.2), [0, 0.3, 1.2], [260, 900, 200]), 700) * a(1.2) * 1.3,
                    flt(N(len(T(1.2))) * (R.rand(len(T(1.2))) > 0.985) * 6, 700, 6000) * a(1.2) * 0.8,
                    thump(0.7, 120, 32),
                ),
                1.6,
            ),
            0.9,
            0.25,
        ),
    )
    save(
        "explosion",
        rev(
            sat(
                mix(
                    crack(0.05, 1000, 9000),
                    nb(T(1.1), np.linspace(700, 90, len(T(1.1))), 600) * ad(T(1.1), 0.005, 0.25) * 1.4,
                    thump(0.9, 120, 24, 0.35) * 1.7,
                ),
                2.4,
            ),
            1.2,
            0.3,
        ),
    )
    save(
        "skill_umbra",
        rev(
            mix(
                sum((np.sin(tau * f * T(1.4) * (1 - 0.1 * T(1.4))) for f in (110, 116.5, 164.8, 174.6)))
                * 0.24
                * np.sin(np.pi * T(1.4) / 1.4) ** 0.7,
                nb(T(1.4), np.interp(T(1.4), [0, 0.7, 1.4], [2400, 500, 1600]), 420)
                * np.sin(np.pi * T(1.4) / 1.4)
                * 0.6,
                at(
                    vox(0.8, lambda u: 90 + 30 * u, ((500, 0.6), (900, 0.4)), rough=0.6)
                    * np.hanning(len(T(0.8)))
                    * 0.3,
                    0.3,
                ),
            ),
            1.8,
            0.45,
        ),
    )
    save(
        "skill_aqua",
        rev(
            mix(
                nb(T(1.2), np.interp(T(1.2), [0, 0.5, 1.2], [420, 1700, 500]), 900)
                * np.sin(np.pi * T(1.2) / 1.2)
                * 0.7,
                shimmer([76, 81, 83, 88, 93], 0, 0.07, 0.35) * 0.3,
                *[
                    at(np.sin(tau * np.cumsum(np.linspace(f, f * 2, 1500)) / SR) * np.hanning(1500) * 0.22, s)
                    for f, s in zip(R.rand(18) * 800 + 380, R.rand(18) * 0.9)
                ],
            ),
            1.4,
            0.4,
        ),
    )
    save(
        "skill_ventus",
        rev(
            mix(
                whoosh(1.2, 300, 2100, 500, 520, 1.1),
                at(whoosh(0.7, 900, 3300, 1200, 480, 1.2) * 0.6, 0.25),
                shimmer([79, 81, 86, 88, 93], 0, 0.08, 0.22) * 0.16,
            ),
            1.2,
            0.3,
        ),
    )
    save(
        "skill_glacies",
        rev(
            mix(
                shimmer([84, 91, 95, 98, 103], 0, 0.04, 0.4) * 0.4,
                flt(N(len(T(1.0))) * (R.rand(len(T(1.0))) > 0.97) * 4, 3000, 12000) * a(1.0) * 0.7,
                whoosh(0.5, 1500, 5200, 2600, 900) * 0.5,
            ),
            1.8,
            0.45,
        ),
    )
    save(
        "ice1",
        rev(
            mix(
                crack(0.05, 3000, 13000),
                flt(N(len(T(0.4))) * (R.rand(len(T(0.4))) > 0.95) * 3, 2500, 11000) * ad(T(0.4), 0.002, 0.1),
                shimmer([96, 103, 107], 0, 0.015, 0.12) * 0.4,
                thump(0.15, 200, 90) * 0.5,
            ),
            0.9,
            0.28,
        ),
    )
    save(
        "ice2",
        rev(
            mix(
                crack(0.05, 2600, 12000),
                flt(N(len(T(0.4))) * (R.rand(len(T(0.4))) > 0.94) * 3, 2100, 9000) * ad(T(0.4), 0.002, 0.12),
                shimmer([93, 101, 105], 0, 0.02, 0.12) * 0.4,
            ),
            0.9,
            0.28,
        ),
    )
    save(
        "ult_charge",
        rev(
            mix(
                swp(T(1.3), 90, 420, 1.8) * np.linspace(0.2, 1, len(T(1.3))) * 0.6,
                nb(T(1.3), np.linspace(400, 5200, len(T(1.3))), 700) * np.linspace(0, 1, len(T(1.3))) ** 2 * 0.7,
                shimmer([67, 72, 74, 79, 84, 86, 91, 96], 0, 0.14, 0.3) * 0.25,
                at(metal([1318, 1975, 2637], 0.8, 0.35) * 0.35, 0.0),
            ),
            1.6,
            0.4,
        ),
    )
    save(
        "ult_burst",
        rev(
            sat(
                mix(
                    crack(0.12, 800, 10000),
                    thump(1.6, 130, 22, 0.3) * 2,
                    nb(T(1.8), np.linspace(1500, 120, len(T(1.8))), 1100) * ad(T(1.8), 0.01, 0.5),
                    shimmer([60, 67, 72, 79, 84, 91], 0, 0.03, 0.9) * 0.3,
                ),
                2.0,
            ),
            2.6,
            0.42,
        ),
    )
    save(
        "time_stop",
        rev(
            mix(
                swp(T(1.4), 900, 40, 0.35) * ad(T(1.4), 0.01, 0.6),
                at(metal([523, 784, 1175], 1.4, 0.8) * 0.3, 0.05),
                *[at(crack(0.02, 2500, 6000) * 0.5, s) for s in (0.1, 0.35, 0.62, 0.92)],
            ),
            2.0,
            0.5,
        ),
    )
    save(
        "reaction",
        rev(
            mix(crack(0.08, 600, 5000), shimmer([77, 84, 89], 0, 0.025, 0.22) * 0.4, thump(0.3, 180, 60) * 0.8),
            0.8,
            0.25,
        ),
    )
    save(
        "break",
        rev(
            sat(
                mix(
                    crack(0.1, 1500, 13000) * 1.3,
                    flt(N(len(T(0.7))) * (R.rand(len(T(0.7))) > 0.93) * 3, 1800, 11000) * ad(T(0.7), 0.003, 0.16),
                    metal([1170, 1890, 2980, 4410], 1.0, 0.3) * 0.5,
                    thump(0.6, 160, 34) * 1.3,
                ),
                1.8,
            ),
            1.3,
            0.35,
        ),
    )
    for i in range(3):
        save(
            f"hurt{i + 1}",
            mix(crack(0.09, 400, 3200) * 0.7, thump(0.16, 180, 80), whoosh(0.12, 900, 1600, 800, 400) * 0.4),
        )
        save(
            f"enemy_hurt{i + 1}",
            sat(
                vox(0.24, lambda u: 150 - 50 * u + 12 * i, ((480, 1), (1050, 0.5), (2300, 0.2)), rough=0.8)
                * ad(T(0.24), 0.01, 0.08),
                2.0,
            ),
        )
    save("hurt_heavy", sat(mix(crack(0.2, 200, 2600), thump(0.4, 150, 36) * 1.4), 2.0))
    save("fallen", rev(mix(thump(0.8, 130, 30), shimmer([76, 72, 67, 60], 0, 0.17, 0.6) * 0.35), 1.8, 0.4))
    save(
        "enemy_alert",
        rev(
            sat(
                vox(0.55, lambda u: 120 + 70 * np.sin(np.pi * u), ((600, 1), (1250, 0.6), (2600, 0.25)), rough=0.9)
                * np.sin(np.pi * T(0.55) / 0.55) ** 0.6,
                2.2,
            ),
            0.7,
            0.2,
        ),
    )
    save(
        "enemy_death",
        rev(
            sat(vox(0.9, lambda u: 170 - 115 * u, ((520, 1), (1100, 0.5)), rough=0.9) * ad(T(0.9), 0.02, 0.3), 2.0),
            1.0,
            0.3,
        ),
    )
    save(
        "enemy_spawn",
        rev(
            mix(
                swp(T(1.0), 60, 190, 1.4) * np.sin(np.pi * T(1.0)) * 0.8,
                nb(T(1.0), np.linspace(300, 1700, len(T(1.0))), 400) * np.sin(np.pi * T(1.0)) * 0.6,
            ),
            1.2,
            0.35,
        ),
    )
    save(
        "glint",
        rev(
            mix(metal([3520, 5270, 7040], 0.5, 0.14), swp(T(0.12), 2500, 5200) * np.hanning(len(T(0.12))) * 0.4),
            0.7,
            0.25,
        ),
    )
    save(
        "glint_red",
        rev(
            mix(metal([740, 1108, 1480, 2217], 0.7, 0.2), swp(T(0.25), 900, 420) * ad(T(0.25), 0.005, 0.1) * 0.7),
            0.8,
            0.25,
        ),
    )
    save("golem_hurt", sat(mix(crack(0.16, 250, 2800), thump(0.22, 140, 60)), 2.0))
    save(
        "slam",
        rev(
            sat(
                mix(
                    crack(0.06, 700, 6000),
                    thump(0.9, 105, 24, 0.35) * 1.9,
                    nb(T(0.7), np.linspace(600, 120, len(T(0.7))), 500) * ad(T(0.7), 0.004, 0.16),
                ),
                2.2,
            ),
            1.0,
            0.25,
        ),
    )
    for i in range(2):
        t = T(0.26)
        save(
            f"slime_hop{i + 1}",
            swp(t, 190 + 40 * i, 520, 0.7) * np.sin(np.pi * t / 0.26) * 0.8 + nb(t, 700, 500) * ad(t, 0.01, 0.05) * 0.4,
        )
    t = T(0.2)
    save("slime_hurt", swp(t, 560, 210) * ad(t, 0.005, 0.07) + nb(t, 900, 700) * ad(t, 0.004, 0.04) * 0.6)
    t = T(0.6)
    save(
        "slime_death",
        rev(
            swp(t, 620, 70, 0.5) * ad(t, 0.005, 0.2) * (1 + 0.5 * np.sin(tau * 22 * t))
            + nb(t, 700, 600) * ad(t, 0.004, 0.12) * 0.8,
            0.5,
            0.2,
        ),
    )
    save(
        "eye_hurt",
        rev(
            vox(0.3, lambda u: 320 + 180 * np.sin(np.pi * u * 3), ((900, 1), (1900, 0.7)), rough=0.5)
            * ad(T(0.3), 0.01, 0.1),
            0.6,
            0.25,
        ),
    )
    save(
        "eye_charge",
        rev(
            mix(
                swp(T(0.75), 220, 900, 1.5) * np.linspace(0, 1, len(T(0.75))) * 0.5,
                nb(T(0.75), np.linspace(600, 2600, len(T(0.75))), 260) * np.linspace(0, 1, len(T(0.75))) * 0.6,
            ),
            0.6,
            0.25,
        ),
    )
    save(
        "boss_hurt1",
        sat(
            vox(0.42, lambda u: 92 - 22 * u, ((420, 1), (820, 0.6), (2100, 0.2)), rough=1.0) * ad(T(0.42), 0.015, 0.15),
            2.4,
        ),
    )
    save(
        "boss_hurt2",
        sat(
            vox(0.38, lambda u: 104 - 30 * u, ((460, 1), (900, 0.6), (2100, 0.2)), rough=1.0)
            * ad(T(0.38), 0.015, 0.13),
            2.4,
        ),
    )
    d = 2.2
    save(
        "boss_roar",
        rev(
            sat(
                mix(
                    vox(
                        d,
                        lambda u: 70 + 45 * np.sin(np.pi * u**0.7),
                        ((380, 1.2), (760, 0.9), (1500, 0.4), (2700, 0.2)),
                        rough=1.0,
                    )
                    * np.sin(np.pi * np.clip(T(d) / d, 0, 1) ** 0.55) ** 0.8,
                    vox(d, lambda u: 47 + 25 * np.sin(np.pi * u**0.7), ((220, 1), (520, 0.6)), rough=1.0)
                    * np.sin(np.pi * T(d) / d)
                    * 0.7,
                ),
                3.0,
            ),
            2.2,
            0.45,
        ),
    )
    d = 2.8
    save(
        "boss_death",
        rev(
            sat(
                vox(d, lambda u: 110 - 75 * u, ((380, 1.1), (760, 0.8), (1600, 0.3)), rough=1.0) * ad(T(d), 0.05, 0.9),
                2.6,
            ),
            2.6,
            0.5,
        ),
    )
    save(
        "boss_cast",
        rev(
            mix(
                sum((np.sin(tau * f * T(1.4)) for f in (73.4, 110, 155.6))) * 0.3 * np.sin(np.pi * T(1.4) / 1.4),
                nb(T(1.4), np.linspace(300, 2400, len(T(1.4))), 420) * np.sin(np.pi * T(1.4) / 1.4) * 0.6,
            ),
            1.8,
            0.45,
        ),
    )
    b = lambda n, d=0.12, v=1.0: bell(T(d * 4), 440 * 2 ** ((n - 69) / 12), d=d) * v
    save("ui_hover", b(93, 0.03) * 0.5, 0.35)
    save("ui_click", mix(b(88, 0.05), crack(0.008, 2000, 8000) * 0.2), 0.6)
    save("ui_back", mix(b(83, 0.05), at(b(78, 0.06), 0.045)), 0.6)
    save(
        "ui_open",
        rev(mix(b(79, 0.1, 0.7), at(b(86, 0.12, 0.7), 0.05), whoosh(0.22, 900, 2600, 1500, 500) * 0.25), 0.5, 0.2),
        0.65,
    )
    save(
        "ui_error",
        mix(
            np.sign(np.sin(tau * 210 * T(0.09))) * ad(T(0.09), 0.003, 0.05) * 0.5,
            at(np.sign(np.sin(tau * 165 * T(0.12))) * ad(T(0.12), 0.003, 0.06) * 0.5, 0.1),
        ),
        0.45,
    )
    save("type", mix(b(91, 0.012) * 0.5, crack(0.006, 2500, 7000) * 0.2), 0.35)
    save("pickup", rev(mix(b(84, 0.1), at(b(91, 0.16), 0.06)), 0.7, 0.25))
    save("levelup", rev(shimmer([72, 76, 79, 84, 88, 91], 0, 0.07, 0.45), 1.4, 0.35))
    save("rank_up", rev(mix(b(81, 0.08), at(b(88, 0.12), 0.05), whoosh(0.2, 800, 3000, 2000, 500) * 0.3), 0.5, 0.2))
    save("quest_step", rev(mix(b(76, 0.15), at(b(83, 0.22), 0.1)), 0.9, 0.3))
    save("quest_complete", rev(shimmer([67, 71, 74, 79, 83, 86, 91], 0, 0.09, 0.7), 2.0, 0.4))
    save(
        "banner", rev(mix(shimmer([74, 81], 0, 0.12, 0.5) * 0.8, whoosh(0.7, 500, 1700, 700, 400, 1.2) * 0.3), 1.6, 0.4)
    )
    save("heal", rev(shimmer([79, 83, 86, 90, 95], 0, 0.06, 0.3), 1.2, 0.35))
    save(
        "forge",
        rev(
            mix(*[at(mix(metal([1230, 2010, 3260], 0.5, 0.13), crack(0.03, 1500, 7000)), s) for s in (0, 0.24, 0.48)]),
            0.8,
            0.2,
        ),
    )
    save(
        "chest_open",
        rev(
            mix(
                crack(0.12, 250, 1600) * 0.7,
                at(whoosh(0.5, 300, 1300, 700, 300, 1.2) * 0.4, 0.06),
                at(shimmer([72, 76, 79, 83, 86, 91], 0, 0.06, 0.55) * 0.6, 0.22),
            ),
            1.6,
            0.4,
        ),
    )
    save(
        "waypoint_on",
        rev(
            mix(
                swp(T(1.2), 140, 560, 1.4) * np.sin(np.pi * T(1.2) / 1.2) * 0.4,
                shimmer([62, 69, 74, 78, 81, 86, 90, 93], 0, 0.1, 0.9) * 0.6,
            ),
            2.6,
            0.5,
        ),
    )
    save(
        "teleport",
        rev(
            mix(whoosh(0.9, 300, 3600, 1200, 600, 1.1) * 0.7, shimmer([91, 86, 81, 74], 0, 0.06, 0.4) * 0.35), 1.6, 0.4
        ),
    )
    m = 2.6
    t = T(m)
    save(
        "gacha_meteor",
        rev(
            mix(
                nb(t, np.interp(t, [0, 1.6, 2.0, m], [2600, 1200, 700, 300]), 900)
                * np.interp(t, [0, 1.5, 1.85, m], [0.05, 0.8, 1, 0])
                * 0.8,
                shimmer([84, 88, 91, 95, 98, 103], 0, 0.24, 0.5) * 0.25,
                swp(t, 60, 330, 2.2) * np.interp(t, [0, 1.75, 1.95, m], [0, 0.8, 0.1, 0]) * 0.6,
                at(mix(crack(0.2, 600, 9000), thump(0.9, 140, 26) * 1.6), 1.8),
            ),
            2.2,
            0.4,
        ),
    )
    save("gacha_reveal3", rev(mix(b(79, 0.2), at(b(86, 0.3), 0.07)), 1.0, 0.3))
    save(
        "gacha_reveal4",
        rev(mix(shimmer([74, 78, 81, 86, 90], 0, 0.06, 0.6), whoosh(0.5, 700, 2800, 1300, 500) * 0.3), 1.8, 0.4),
    )
    save(
        "gacha_reveal5",
        rev(
            mix(
                thump(0.8, 120, 34) * 0.8,
                crack(0.1, 1500, 9000) * 0.5,
                shimmer([62, 69, 74, 78, 81, 86, 90, 93, 98], 0, 0.055, 1.1) * 0.7,
                at(shimmer([98, 102, 105, 110], 0, 0.09, 0.6) * 0.25, 0.55),
            ),
            3.0,
            0.5,
        ),
    )
    save("gacha_summary", rev(shimmer([79, 83, 86, 91], 0, 0.045, 0.4), 1.2, 0.3))


def loop(name, d, f, peak=0.6):
    x = f(d + 2)
    k = 2 * SR
    n = int(d * SR)
    y = x[:n].copy()
    w = np.linspace(0, 1, k)
    y[:k] = y[:k] * np.sqrt(w) + x[n : n + k] * np.sqrt(1 - w)
    y = y / np.abs(y).max() * peak
    wave_ = wave.open(f"{OUT}/{name}.wav", "wb")
    wave_.setnchannels(1)
    wave_.setsampwidth(2)
    wave_.setframerate(SR)
    wave_.writeframes((y * 32767).astype("<i2").tobytes())
    wave_.close()


def slow(n, hz):
    k = max(4, int(n / SR * hz) + 4)
    return np.interp(np.linspace(0, k - 1, n), np.arange(k), R.rand(k))


def loops():
    loop(
        "loop_wind",
        16,
        lambda d: (
            lambda t: nb(t, 300 + 260 * slow(len(t), 0.35), 170) * (0.35 + 0.65 * slow(len(t), 0.3))
            + 0.35 * nb(t, 900 + 500 * slow(len(t), 0.4), 260) * slow(len(t), 0.3) ** 2
        )(T(d)),
    )
    loop(
        "loop_ocean",
        18,
        lambda d: (
            lambda t: flt(N(len(t)), 90, 900) * (0.22 + 0.78 * np.sin(np.pi * (t / 6 % 1)) ** 2.4)
            + 0.5 * flt(N(len(t)), 1500, 6500) * np.sin(np.pi * ((t / 6 + 0.92) % 1)) ** 5
        )(T(d)),
    )

    def birds(d):
        t = T(d)
        x = 0.1 * nb(t, 2600 + 900 * slow(len(t), 0.5), 1500) * (0.4 + 0.6 * slow(len(t), 0.4))
        for _ in range(26):
            s = R.rand() * (d - 1.2)
            f = 2300 + R.rand() * 2600
            v = 0.15 + 0.5 * R.rand() ** 2
            for j in range(R.randint(2, 7)):
                q = T(0.05 + 0.06 * R.rand())
                c = (
                    np.sin(
                        tau * np.cumsum(f * (1 + 0.16 * np.sin(np.pi * np.arange(len(q)) / len(q) * (1 + j % 2)))) / SR
                    )
                    * np.hanning(len(q))
                    * v
                )
                i = int((s + j * 0.115) * SR)
                x[i : i + len(c)] += c[: max(0, len(x) - i)]
        return x

    loop("loop_forest", 22, birds, 0.5)

    def night(d):
        t = T(d)
        x = 0.06 * nb(t, 500 + 200 * slow(len(t), 0.4), 300)
        return x + sum(
            (
                0.2
                * np.sin(tau * f * t)
                * np.clip(np.sin(tau * r * t + p), 0, 1) ** 3
                * (np.sin(tau * g * t + p) > 0.1)
                * (0.5 + 0.5 * slow(len(t), 0.3))
                for f, r, g, p in ((4100, 17, 0.5, 0), (4650, 21, 0.36, 2), (3780, 14, 0.27, 4))
            )
        )

    loop("loop_night", 20, night, 0.42)


if __name__ == "__main__":
    make()
    loops()
    print(len(os.listdir(OUT)), "sounds")
