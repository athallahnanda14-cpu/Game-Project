"""Seraphine Nocturne - moon scythe mage. Night violet / silver / gold."""

from extras import *

VI, NI, GD, LV, SV = ("#3a2468", "#171233", "#e8c06a", "#b79af0", "#dfe4ff")


def stars(c, n, seed=1, v0=0, v1=1, big=0.012, a=0.9):
    r = np.random.RandomState(seed)
    for i in range(n):
        c.dot(r.rand(), v0 + (v1 - v0) * r.rand(), 0.0012 + 0.003 * r.rand() ** 4, "#ffffff", 0.25 + 0.7 * r.rand())
    for i in range(n // 9):
        c.star(r.rand(), v0 + (v1 - v0) * r.rand(), big * (0.5 + 0.7 * r.rand()), SV, a, inner=0.14, asp=1.3)


def tex_dress():
    c = Cv(2048, 2048, NI)
    c.grad([(0, "#8a5fd6"), (0.16, "#5a3aa6"), (0.42, VI), (0.8, NI), (1, NI)])
    stars(c, 420, 3, 0, 0.8)
    c.border(0.045, 0.055, GD, "#241a4e", "star", 26, LV)
    c.hline(0.088, 0.004, GD)
    for i in range(13):
        u = (i + 0.5) / 13
        c.dot(u, 0.135, 0.02, GD)
        c.dot(u + 0.0045, 0.139, 0.0175, "#5f3fae")
        c.star(u, 0.175, 0.012, GD, asp=1.5)
        c.star(u + 0.5 / 13, 0.12, 0.008, SV)
    return c.np()


def tex_bod():
    c = Cv(2048, 1024, NI)
    c.grad([(0, VI), (0.5, "#241b4c"), (1, NI)])
    U = lambda d: 0.5 + d / 360
    stars(c, 120, 5, 0, 1, 0.02)
    c.poly(
        [(U(-24), 1.05), (U(-8), 0.62), (U(-5), 0.3), (U(0), 0.0), (U(5), 0.3), (U(8), 0.62), (U(24), 1.05)], "#cfc6f2"
    )
    c.poly(
        [(U(-24), 1.05), (U(-8), 0.62), (U(-5), 0.3), (U(0), 0.0), (U(5), 0.3), (U(8), 0.62), (U(24), 1.05)],
        GD,
        w=0.01,
        close=False,
    )
    c.dot(U(0), 0.66, 0.04, GD)
    c.dot(U(0) + 0.006, 0.675, 0.033, "#cfc6f2")
    for s in (1, -1):
        for d, col, w in ((32, GD, 0.006), (36, LV, 0.004), (70, GD, 0.006), (74, LV, 0.004), (125, GD, 0.005)):
            c.poly(
                [(U(s * d), 1), (U(s * d * 0.8), 0.48), (U(s * d * 0.96), 0)], col, 0.9, w=w, close=False, curve=True
            )
    return c.np()


def tex_sleeve():
    c = Cv(1024, 1024, NI)
    c.grad([(0, "#7c55cc"), (0.3, VI), (1, NI)])
    stars(c, 130, 9, 0, 0.9, 0.014)
    c.border(0.06, 0.075, GD, "#241a4e", "diamond", 14, LV)
    c.hline(0.115, 0.005, GD)
    return c.np()


def tex_boot():
    c = Cv(1024, 1024, "#221a45")
    c.grad([(0, "#17122f"), (1, VI)])
    c.poly([(0.5 - 0.05, 1.0), (0.5, 0.3), (0.5 + 0.05, 1.0)], LV, 0.9)
    c.poly([(0.5 - 0.05, 1.0), (0.5, 0.3), (0.5 + 0.05, 1.0)], GD, w=0.008, close=False)
    c.star(0.5, 0.78, 0.04, GD)
    return c.np()


def build():
    st = EyeStyle(lash=0.36, wing=0.68, **CALM)
    C = Char(
        "Seraphine",
        eye=st,
        bust=1.0,
        skin="#fdeae6",
        eyetex=eye_texture("#2a1466", "#8a4fe0", "#f0b8ff", "#170a3a", "#12062c", "#ffe9ff", star="#ffe08a", st=st),
        hair="#4a3a78",
        lip="#e8748c",
        blush="#ff8fa6",
    )
    B, F = (C.B, C.F)
    dk = dict(s1=(0.64, 0.58, 0.8), s2=(0.46, 0.42, 0.66))
    C.mat("dress", "cloth", "#ffffff", tex=tex_dress(), **dk)
    C.mat("bod", "cloth", "#ffffff", tex=tex_bod(), spec=0.7, **dk)
    C.mat("sleeve", "cloth", "#ffffff", tex=tex_sleeve(), **dk)
    C.mat("violet", "cloth", "#6a47b8", **dk)
    C.mat("lav", "cloth", "#d9cffa", s1=(0.7, 0.64, 0.84))
    C.mat("nite", "cloth", "#211842", spec=0.7, **dk)
    C.mat("stock", "cloth", "#2a2050", spec=0.9, **dk)
    C.mat("boot", "cloth", "#ffffff", tex=tex_boot(), spec=1.0, **dk)
    C.mat("sole", "cloth", "#120d28", spec=0.6)
    C.mat("gem", "gem", "#a05cff")
    zt = ztab([0, 12, 30, 52, 78, 100, 135, 180], [1.205, 1.255, 1.318, 1.318, 1.27, 1.235, 1.17, 1.14])
    bodice(C, zt, "bod")
    M, bd = band(
        F,
        0.006,
        lambda V: 1.432 - 0.034 * np.maximum(np.cos(theta(V)), 0) ** 1.5 - 0.016 * np.maximum(-np.cos(theta(V)), 0),
        lambda V: 1.466 - 0.018 * np.cos(theta(V)),
        "nite",
        0.003,
        sig=1.0,
        masks=[lambda V: 0.085 - np.abs(V[:, 0])],
    )
    C.add(M)
    [C.add(trim(b, 0.0026, 0.0024, "gold", B, off=0.006)) for b in bd[:2]]
    for sg in (1, -1):
        P = np.array(
            [
                (sg * 0.03, -0.03, 1.405),
                (sg * 0.052, -0.056, 1.368),
                (sg * 0.064, -0.082, 1.335),
                (sg * 0.066, -0.098, 1.305),
            ]
        )
        C.add(
            skin(
                ribbon(
                    P,
                    [0.012, 0.013, 0.015, 0.018],
                    "nite",
                    np.array([(sg * 0.3, -1, 0.5), (sg * 0.2, -1, 0.5), (sg * 0.1, -1, 0.5), (0, -1, 0.2)]),
                    n=12,
                )
            )
        )
    C.add(
        [
            rigid(m, "Neck")
            for m in [
                crescent((0, -0.047, 1.412), 0.017, "gold", (0, -1, 0.1), rot=np.pi * 0.5 + 0.6),
                facet((0, -0.048, 1.412), 0.0065, "gem"),
            ]
        ]
    )
    C.add(
        [
            rigid(m, "UpperChest")
            for m in [
                crescent((0, -0.09, 1.205), 0.024, "gold", (0, -1, 0.15), rot=np.pi * 0.5 + 0.6),
                facet((0, -0.094, 1.205), 0.01, "gem", (0, -1, 0.15), elong=1.3),
            ]
            + [star((0, -0.088, 1.16), 0.014, "gold", (0, -1, 0.1), elong=1.8)]
        ]
    )
    for sd in (1, -1):
        hm = lambda a: 0.9 * np.clip(-np.sin(a), -1, 1)
        pr = [
            (0.52, 0.044, 0),
            (0.7, 0.049, 0.002),
            (1.0, 0.056, 0.008),
            (1.35, 0.074, 0.024),
            (1.7, 0.098, 0.05),
            (2.0, 0.12, 0.078),
            (2.16, 0.13, 0.094),
        ]
        S1 = sleeve(pr, "sleeve", 1, 52, folds=5, amp=0.05, ph=0.7)
        S2 = sleeve([(t, r - 0.0022, d) for t, r, d in pr], "violet", 1, 52, folds=5, amp=0.05, ph=0.7)
        S2.F = S2.F[:, ::-1].copy()
        S2.N = -S2.N
        S2.ol[:] = 0
        G1 = sleeve([(0.5, 0.0385, 0), (0.51, 0.045, 0), (0.55, 0.046, 0), (0.56, 0.04, 0)], "gold", 1, 28)
        E = S1.V.reshape(-1, 53, 3)[-1, :52]
        T = sweep(E, ellprof(0.0026, 0.0036, 6), "gold", up=norm(E - E.mean(0)), closed=True, ol=0.5)
        IN = sleeve([(1.45, 0.034, 0), (1.6, 0.0315, 0), (1.85, 0.0275, 0), (1.98, 0.0235, 0)], "lav", 1, 24)
        G2 = sleeve([(1.93, 0.023, 0), (1.94, 0.0262, 0), (1.99, 0.025, 0), (2.0, 0.0215, 0)], "gold", 1, 24)
        ms = [skin(m) for m in (S1, S2, G1, T, IN, G2)]
        C.add(ms if sd > 0 else mir(ms))
        q = [
            skin(m)
            for m in pearls(
                [
                    SH + ARM * 0.262 * 0.36 + [0, -0.038, -0.004],
                    SH + ARM * 0.262 * 0.52 + [0, -0.044, -0.012],
                    SH + ARM * 0.262 * 0.52 + [0, 0.044, -0.012],
                ],
                0.004,
                "gold",
                9,
            )
        ]
    M, bd = band(F, 0.009, 1.005, 1.075, "violet", 0.004, sig=2.8)
    C.add(M)
    [C.add(trim(b, 0.003, 0.0028, "gold", B, off=0.01)) for b in bd[:2]]
    M, bd = band(F, 0.0125, 1.032, 1.047, "gold", 0.003, sig=2.8)
    C.add(M)
    y0 = -F.radius(0, 1.04).item() + 0.01 - 0.018
    C.add(
        [
            rigid(m, "Spine")
            for m in [
                crescent((0, y0, 1.04), 0.03, "gold", (0, -1, 0), rot=np.pi * 0.5 + 0.6),
                facet((0, y0 - 0.002, 1.04), 0.012, "gem", elong=1.25),
                star((0, y0, 0.998), 0.013, "gold", elong=1.6),
            ]
        ]
    )
    zb = 1.012
    f1 = skirt(
        F,
        zb,
        [(0, 30), (0.1, 22), (0.3, 9), (0.62, 5)],
        "dress",
        0.008,
        folds=8,
        amp=0.006,
        span=(-19, 19),
        nu=26,
        nv=22,
        margin=0.014,
        power=1.2,
    )
    c1 = skirt_rig(f1, 2, 5, "Panel", ths=(-9, 9))
    C.chains += c1
    f1.UV[:, 0] = 0.5 + (f1.UV[:, 0] - 0.5) * 0.16
    hem = lambda th: np.interp(
        np.degrees(np.abs((th + np.pi) % (2 * np.pi) - np.pi)),
        [0, 30, 70, 110, 150, 180],
        [0.8, 0.84, 0.92, 0.98, 1.0, 1.0],
    )
    O = skirt(
        F,
        zb,
        [(0, 40), (0.08, 28), (0.3, 16), (0.6, 15), (0.86, 24)],
        "dress",
        0.01,
        folds=9,
        amp=0.03,
        hem=hem,
        span=(38, 322),
        nu=170,
        nv=32,
        jit=0.4,
        seed=8,
        margin=0.02,
        power=1.5,
    )
    ch = skirt_rig(O, 7, 6, "Coat", ths=(46, 85, 130, 180, 230, 275, 314))
    C.chains += ch
    for M_, c_, li in ((f1, c1, "violet"), (O, ch, "violet")):
        M_.W = chain_weights(M_.V, c_, start_soft=0.02)
        L = lining(M_, li)
        L.W = M_.W
        T = rimtrim(M_, "gold")
        T.W = chain_weights(T.V, c_, start_soft=0.02)
        C.add(M_, L, T)
    ih = skirt(
        F,
        1.02,
        [(0, 34), (0.06, 24), (0.16, 14), (0.26, 10)],
        "lav",
        0.004,
        folds=16,
        amp=0.007,
        nu=150,
        nv=9,
        margin=0.008,
    )
    c2 = skirt_rig(ih, 8, 2, "SkirtIn")
    C.chains += c2
    ih.W = chain_weights(ih.V, c2, start_soft=0.02)
    L = lining(ih, "lav")
    L.W = ih.W
    C.add(ih, L, shorts(C, "nite"))
    M, bd = F.shell(
        0.0022,
        (-0.2, -0.15, 0.36),
        (0.2, 0.15, 0.74),
        [
            lambda V: 0.69 + 0.01 * np.cos(np.arctan2(np.abs(V[:, 0]) - 0.076, -V[:, 1])) - V[:, 2],
            lambda V: V[:, 2] - 0.3,
        ],
        "stock",
        7000,
        sig=0,
    )
    C.add(skin(M))
    C.add(trim(bd[0], 0.0055, 0.0024, "gold", B, off=0.003))
    C.add(boots(C, 0.36, vfront=0.028))
    backbow(C, "violet", 0.115, 1.045, 0.62, tw=(0.016, 0.03, 0.038, 0.044, 0.05))
    C.body(hide=hide_std(zt, 0.68))
    C.face(brow_pts=((1.85, 1.1), (2.8, 1.5), (3.95, 1.62), (5.0, 1.34), (5.75, 0.78)), mouth=dict(smile=0.08, w=0.95))
    C.hair(
        hair_texture("#1c1536", "#3a2a66", "#9a6af0", line="#120c28", stop=0.45, tipstart=0.74, light="#a98cff"),
        s1=(0.62, 0.56, 0.8),
        s2=(0.42, 0.38, 0.62),
        spec=1.2,
    )
    G = []
    r = np.random.RandomState(2)
    for i, x in enumerate(np.linspace(-6.4, 6.4, 13)):
        G.append(
            bang(
                x * 0.95,
                8.6 - abs(x) * 0.33,
                x * 1.06,
                -0.05 - 0.15 * abs(x) * 0.3 + 0.18 * r.rand(),
                1.05,
                0.05 * np.sign(x),
                s=i + 10,
                d=1.35 + 0.1 * (i % 2),
            )
            if False
            else lock(
                [
                    WH + [x * 0.17, 0.8, -0.05],
                    WH + [x * 0.62, 4.0, -0.55 - abs(x) * 0.1],
                    PF(x * 0.95, 8.6 - abs(x) * 0.33, 1.75 + 0.08 * (i % 2)),
                    PF(x, 4.6, 1.62 + 0.08 * (i % 2)),
                    PF(x * 1.03, 1.6, 1.42 + 0.06 * (i % 2)),
                    PF(x * 1.04, 0.35 + 0.2 * r.rand(), 1.25),
                ],
                0.98,
                n=16,
                root=0.25,
                peak=0.85,
                tip=4.5,
                seed=i + 10,
                v1=0.45,
                th=0.22,
                tipw=0.45,
            )
        )
    for sd in (1, -1):
        for j, th in enumerate((60, 69, 78)):
            a = np.radians(th) * sd
            G.append(
                lock(
                    [
                        WH + [np.sin(a) * 0.9, 1.0 + np.cos(a) * 0.6, -0.03],
                        WH + [np.sin(a) * 3.2, 2.0 + np.cos(a) * 2.0, -0.75],
                        WH + [np.sin(a) * 5.7, 2.3 + np.cos(a) * 3.2, -2.45],
                        PT(sd * (th - 2), 7, 1.6),
                        PT(sd * th, 2, 1.65),
                        PT(sd * th, -3.2, 1.5),
                        PW(sd * (7.9 + j * 0.45), 5.0 - j * 1.7, -8.0),
                        PW(sd * (7.8 + j * 0.45), 5.0 - j * 1.7, -10.6 - 0.3 * j),
                    ],
                    1.25,
                    n=22,
                    root=0.25,
                    peak=0.8,
                    tip=5,
                    seed=30 + j,
                    v1=0.5,
                    th=0.24,
                    tipw=0.5,
                )
            )
    H = back_hair(17, 3, 92, w=2.7, wave=0.35, wl=1.0, seed=6, tipcurl=1.5, lenvar=0.06, shape=lambda a: 1 - 0.1 * a**2)
    ch = [
        ("HairB%d" % i, "Head", np.array([hw(*env(th, z, LONG)) for z in (-7, -20, -34, -50, -66, -84)]))
        for i, th in enumerate((108, 145, 180, 215, 252))
    ]
    C.chains += ch
    for m in H:
        m.W = chain_weights(m.V, ch, start_soft=0.03)
    SL = []
    hs = []
    for i, sd in enumerate((1, -1)):
        SL.append(
            side_lock(
                sd,
                84,
                1.5,
                [(9.3, 1.6, -11), (11.2, 2.4, -20), (11.6, 6.0, -31), (10.4, 7.4, -46), (9.6, 7.0, -58)],
                1.7,
                s=71 + sd,
                n=30,
            )
        )
        SL.append(
            side_lock(
                sd,
                76,
                1.1,
                [(9.0, 2.6, -11), (10.4, 4.2, -20), (10.6, 7.6, -31), (9.6, 8.6, -44)],
                1.75,
                s=75 + sd,
                n=28,
            )
        )
        hs.append(
            (
                "HairS%d" % i,
                "Head",
                np.array(
                    [
                        hw(sd * x, f, z)
                        for x, f, z in ((8.6, 2.4, -6), (10.6, 3.4, -17), (11.0, 6.8, -30), (9.8, 7.8, -48))
                    ]
                ),
            )
        )
    C.chains += hs
    for m in SL:
        m.W = chain_weights(m.V, hs + ch, start_soft=0.03, lat=3)
    C.add([rigid(m, "Head") for m in G], H, SL)
    a = np.radians(np.linspace(-62, 62, 30))
    P = np.array([hw(*PT(np.degrees(q), 6.2 + 1.5 * np.cos(q * 1.4), 1.95)) for q in a])
    O_ = [sweep(P, ellprof(0.0022, 0.0036, 6), "gold", up=norm(P - HC), ol=0.5)]
    p = hw(*PF(0, 7.6, 2.25))
    O_ += [
        crescent(p + [0, -0.002, 0.012], 0.02, "gold", (0, -1, 0.35), rot=np.pi * 0.5 + 0.6),
        facet(p + [0, -0.004, 0.012], 0.0085, "gem", (0, -1, 0.35), elong=1.5),
        facet(p + [0, 0.001, -0.013], 0.0055, "gem", (0, -1, 0.2), elong=2.0),
    ]
    for sd in (1, -1):
        q = hw(*PT(sd * 38, 7.0, 2.1))
        O_.append(star(q, 0.011, "gold", norm(q - HC), elong=1.5))
        e = hw(*PT(sd * 84, -4.2, 2.6))
        O_ += [
            crescent(e, 0.011, "gold", (sd, -0.6, 0), rot=np.pi * 0.5 + 0.6),
            facet(e - [0, 0, 0.021], 0.0045, "gem", (sd, -0.6, 0), elong=2.2),
        ]
    hc = HC + [0, 0.15, 0.055]
    O_ += [crescent(hc, 0.155, "gold", (0, -1, 0.1), rot=np.pi * 0.5 + 0.62, w=0.24, th=0.04, open_=0.14, n=56)] + [
        star(hc + [np.cos(t) * 0.155, 0, np.sin(t) * 0.155], s_, "gold", (0, -1, 0.1), elong=1.5)
        for t, s_ in ((0.35, 0.02), (0.75, 0.026), (1.15, 0.018))
    ]
    headgear(C, O_)
    return C


if __name__ == "__main__":
    finish(build(), "Seraphine")
