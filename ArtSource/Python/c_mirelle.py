"""Mirelle Aquaria - tide scholar with a floating tome. White / aqua / pearl."""

from extras import *

AQ, TL, WH_, GD, PK = ("#7fdcea", "#1f8fae", "#fbfeff", "#ecc777", "#ffc7d6")


def tex_tier():
    c = Cv(2048, 512, WH_)
    c.grad([(0, "#58c7e0"), (0.35, "#a9ecf5"), (0.75, "#f4fdff"), (1, WH_)])
    c.hline(0.05, 0.035, WH_)
    c.hline(0.1, 0.012, GD)
    for i in range(40):
        c.dot((i + 0.5) / 40, 0.05, 0.02, "#d8f6fb")
    for i in range(20):
        u = (i + 0.5) / 20
        c.poly(
            [(u - 0.022, 0.17), (u - 0.011, 0.235), (u, 0.17), (u + 0.011, 0.115), (u + 0.022, 0.17)],
            "#ffffff",
            0.85,
            w=0.014,
            close=False,
            curve=True,
        )
    return c.np()


def tex_over():
    c = Cv(2048, 1024, TL)
    c.grad([(0, "#0f6f93"), (0.3, "#2aa7c4"), (0.65, "#7edbe8"), (1, "#d6f7fb")])
    c.border(0.07, 0.085, GD, "#0f5f80", "wave", 22, "#ffffff")
    r = np.random.RandomState(2)
    for i in range(70):
        u, v, q = (r.rand(), 0.14 + 0.7 * r.rand() ** 1.6, 0.004 + 0.012 * r.rand() ** 2)
        c.dot(u, v, q, "#ffffff", 0.55, w=0.0022)
        c.dot(u - q * 0.15, v + q * 0.35, q * 0.22, "#ffffff", 0.8)
    for i in range(11):
        c.scroll((i + 0.5) / 11, 0.175, 0.03, GD, w=0.004, flip=1)
        c.scroll((i + 0.5) / 11, 0.175, 0.03, GD, w=0.004, flip=-1)
        c.dot((i + 0.5) / 11, 0.235, 0.008, "#ffffff")
    return c.np()


def tex_bod():
    c = Cv(2048, 1024, WH_)
    c.grad([(0, "#a6e6f0"), (0.45, "#eefcfe"), (1, WH_)])
    U = lambda d: 0.5 + d / 360
    c.poly([(U(-17), 1.05), (U(-9), 0.5), (U(-13), 0), (U(13), 0), (U(9), 0.5), (U(17), 1.05)], "#36aeca")
    for s in (1, -1):
        c.poly([(U(s * 17), 1.05), (U(s * 9), 0.5), (U(s * 13), 0)], GD, w=0.01, close=False)
        c.poly([(U(s * 26), 1), (U(s * 18), 0.5), (U(s * 24), 0)], AQ, w=0.008, close=False, curve=True)
        c.poly([(U(s * 66), 1), (U(s * 60), 0.5), (U(s * 68), 0)], AQ, w=0.008, close=False, curve=True)
        c.poly([(U(s * 120), 1), (U(s * 128), 0.5), (U(s * 118), 0)], AQ, 0.8, w=0.006, close=False, curve=True)
        c.scroll(U(s * 40), 0.7, 0.045, GD, w=0.005, flip=s)
    for i in range(5):
        c.dot(U(0), 0.12 + i * 0.17, 0.017, WH_)
        c.dot(U(0) - 0.001, 0.125 + i * 0.17, 0.007, "#ffffff")
        c.poly(
            [(U(-8), 0.04 + i * 0.17), (U(0), 0.085 + i * 0.17), (U(8), 0.04 + i * 0.17)],
            "#c9f4fa",
            w=0.007,
            close=False,
        )
    return c.np()


def tex_sleeve():
    c = Cv(1024, 1024, WH_)
    c.grad([(0, "#37b1cc"), (0.35, "#a5e9f3"), (0.8, "#f6feff"), (1, WH_)])
    c.border(0.055, 0.07, GD, "#1580a2", "wave", 12, "#ffffff")
    return c.np()


def tex_boot():
    c = Cv(1024, 1024, WH_)
    c.grad([(0, "#a7e4ee"), (0.4, "#f5fdff"), (1, WH_)])
    [
        c.poly([(0.44, 0.3 + i * 0.1), (0.5, 0.36 + i * 0.1), (0.56, 0.3 + i * 0.1)], "#36aeca", w=0.01, close=False)
        for i in range(7)
    ]
    c.vline(0, 0.02, AQ)
    c.vline(1, 0.02, AQ)
    return c.np()


def build():
    st = EyeStyle(lash=0.31, wing=0.48, **SOFT)
    C = Char(
        "Mirelle",
        eye=st,
        bust=1.0,
        skin="#ffeae0",
        eyetex=eye_texture("#0d5a78", "#25b3c4", "#c8fff0", "#083448", "#062b3c", "#f2fffb", st=st),
        hair="#3f9fb4",
        lip="#ff8f9c",
    )
    B, F = (C.B, C.F)
    C.mat("tier", "cloth", "#ffffff", tex=tex_tier(), s1=(0.66, 0.72, 0.84))
    C.mat("over", "cloth", "#ffffff", tex=tex_over(), s1=(0.62, 0.66, 0.82))
    C.mat("bod", "cloth", "#ffffff", tex=tex_bod(), s1=(0.66, 0.72, 0.86))
    C.mat("sleeve", "cloth", "#ffffff", tex=tex_sleeve(), s1=(0.66, 0.72, 0.86))
    C.mat("white", "cloth", WH_, s1=(0.68, 0.74, 0.88))
    C.mat("teal", "cloth", "#2aa3c0", s1=(0.6, 0.62, 0.8))
    C.mat("aqua", "cloth", "#a6ecf4", s1=(0.64, 0.7, 0.84))
    C.mat("boot", "cloth", "#ffffff", tex=tex_boot(), spec=0.9, s1=(0.66, 0.72, 0.86))
    C.mat("sole", "cloth", "#1c7f9c", spec=0.6)
    C.mat("gem", "gem", "#38d6e8")
    C.mat("pearl", "gem", "#fff4ef")
    C.mat("shell", "cloth", PK, spec=0.9, s1=(0.78, 0.66, 0.78))
    zt = ztab([0, 15, 32, 52, 78, 100, 135, 180], [1.262, 1.285, 1.305, 1.3, 1.262, 1.24, 1.215, 1.205])
    bodice(C, zt, "bod")
    a = np.radians(np.linspace(-180, 180, 200, endpoint=False))
    xr = np.sin(a) * 0.176
    yr = 0.012 - np.cos(a) * np.where(np.cos(a) > 0, 0.092, 0.072)
    zr = 1.296 + 0.01 * np.cos(2 * a) - 0.012 * np.cos(a)
    P = np.stack([xr, yr, zr], 1)
    U = norm(np.stack([np.sin(a) * 0.7, -np.cos(a), 0 * a + 0.25], 1))
    for w, m, dz, fl in ((0.105, "aqua", -0.006, 0.42), (0.075, "white", 0.002, 0.6)):
        R = ruffle(P + [0, 0, dz], U, w, m, 26, 0.0085, flare=fl, nv=6)
        R.W = body_weights(R.V, True)
        L = lining(R, m, 0.0014)
        L.W = R.W
        C.add(R, L)
        T = sweep(R.G[-1], ellprof(0.0013, 0.0022, 5), "gold", up=np.resize(U, R.G[-1].shape), closed=True, ol=0.4)
        T.W = body_weights(T.V, True)
        C.add(T)
    T = sweep(P, ellprof(0.003, 0.0062, 6), "teal", up=U, closed=True, ol=0.5)
    T.W = body_weights(T.V, True)
    C.add(T)
    C.add(
        [skin(m) for m in pearls(P[60:141][::2] * 1.0 + U[60:141][::2] * 0.004, 0.0036, "pearl", 0 or 34)]
        if False
        else []
    )
    y = P[100][1]
    bw = bow((0, y - 0.01, P[100][2] - 0.004), 0.052, "teal", (0, -1, 0.15), tails=1.5, knot="gold", gem="gem")
    C.add([rigid(m, "UpperChest") for m in bw])
    n = np.radians(np.linspace(-180, 180, 40, endpoint=False))
    rr = F.radius(n, 1.428 + 0 * n, sig=0)
    Pn = np.stack([np.sin(n) * (rr + 0.003), 0.01 - np.cos(n) * (rr + 0.003), 1.428 - 0.006 * np.cos(n)], 1)
    C.add(
        [rigid(m, "Neck") for m in pearls(Pn, 0.004, "pearl", 30, True)]
        + [
            rigid(m, "Neck")
            for m in (
                facet((0, Pn[20][1] - 0.003, 1.408), 0.0075, "gem", elong=1.6),
                ell_mesh((0, Pn[20][1] - 0.002, 1.391), (0.0042,) * 3, "pearl"),
            )
        ]
    )
    for sd in (1, -1):
        pr = [
            (0.8, 0.0345, 0),
            (0.95, 0.04, 0.002),
            (1.25, 0.052, 0.008),
            (1.55, 0.068, 0.02),
            (1.8, 0.083, 0.036),
            (2.05, 0.094, 0.054),
        ]
        S1 = sleeve(pr, "sleeve", 1, 54, folds=8, amp=0.07)
        S2 = sleeve([(t, r - 0.002, d) for t, r, d in pr], "aqua", 1, 54, folds=8, amp=0.07)
        S2.F = S2.F[:, ::-1].copy()
        S2.N = -S2.N
        S2.ol[:] = 0
        G1 = sleeve([(0.78, 0.031, 0), (0.79, 0.0355, 0), (0.83, 0.036, 0), (0.84, 0.0315, 0)], "gold", 1, 28)
        E = S1.V.reshape(-1, 55, 3)[-1, :54]
        T = sweep(E, ellprof(0.002, 0.003, 6), "gold", up=norm(E - E.mean(0)), closed=True, ol=0.5)
        ms = [skin(m) for m in (S1, S2, G1, T)]
        C.add(ms if sd > 0 else mir(ms))
    M, bd = band(F, 0.0085, 1.022, 1.06, "teal", 0.004, sig=2.5)
    C.add(M)
    [C.add(trim(b, 0.0026, 0.0026, "gold", B, off=0.0095)) for b in bd[:2]]
    y0 = -F.radius(0, 1.041).item() + 0.01 - 0.013
    sh = []
    for i, q in enumerate(np.linspace(-1.05, 1.05, 7)):
        d = np.array([np.sin(q), 0, np.cos(q)])
        sh.append(
            ell_mesh(
                np.array([0, y0, 1.03]) + d * 0.017,
                (0.0065, 0.006, 0.0175),
                "shell",
                R=np.stack([[np.cos(q), 0, -np.sin(q)], [0, 1, 0], d], 1),
                nu=10,
                nv=8,
            )
        )
    sh += [ell_mesh((0, y0 - 0.004, 1.028), (0.0075,) * 3, "pearl")]
    C.add([rigid(m, "Spine") for m in sh])
    prev = None
    for i, (L_, an, wv, am) in enumerate(
        ((0.27, (52, 40, 28, 22), 26, 0.01), (0.19, (56, 46, 36, 30), 26, 0.01), (0.115, (60, 52, 44, 40), 24, 0.009))
    ):
        S = skirt(
            F,
            1.026 + i * 0.002,
            [(0, an[0]), (0.05, an[1]), (0.13, an[2]), (L_, an[3])],
            "tier",
            0.005 + i * 0.003,
            folds=wv,
            amp=am,
            nu=260,
            nv=11,
            power=1.6,
            over=outer_of(prev) if False else None,
            seed=i,
        )
        ch = skirt_rig(S, 8, 2, "SkirtIn") if i == 0 else ch
        if i == 0:
            C.chains += ch
        S.W = chain_weights(S.V, ch, start_soft=0.02)
        C.add(S)
        prev = S if i == 0 else prev
        if i == 0:
            L = lining(S, "aqua", 0.0015)
            C.add(L)
    big = C.ms[-1]
    hem = lambda th: np.interp(
        np.degrees(np.abs((th + np.pi) % (2 * np.pi) - np.pi)),
        [0, 40, 75, 110, 150, 180],
        [0.55, 0.6, 0.74, 0.9, 1.0, 1.0],
    ) * (1 + 0.03 * np.cos(th * 18))
    O = skirt(
        F,
        1.034,
        [(0, 62), (0.06, 54), (0.18, 38), (0.4, 24), (0.72, 16)],
        "over",
        0.012,
        folds=11,
        amp=0.032,
        hem=hem,
        span=(48, 312),
        nu=170,
        nv=26,
        jit=0.4,
        seed=4,
        margin=0.022,
        power=1.3,
        over=outer_of(prev),
        gap=0.006,
    )
    ch2 = skirt_rig(O, 7, 5, "Coat", ths=(56, 90, 135, 180, 225, 270, 304))
    C.chains += ch2
    O.W = chain_weights(O.V, ch2, start_soft=0.02)
    L = lining(O, "aqua")
    L.W = O.W
    T = rimtrim(O, "gold")
    T.W = chain_weights(T.V, ch2, start_soft=0.02)
    C.add(O, L, T)
    C.add(shorts(C, "white"))
    backbow(C, "teal", 0.125, 1.048, 0.6, tw=(0.016, 0.03, 0.04, 0.046, 0.052))
    for sd in (1, -1):
        M, bd = F.shell(
            0.003,
            (0.0, -0.14, 0.64),
            (0.18, 0.15, 0.72),
            [lambda V: 0.6795 - V[:, 2], lambda V: V[:, 2] - 0.6705],
            "teal",
            1500,
            sig=0,
        )
        C.add(skin(M) if sd > 0 else mir(skin(M)))
        bw = [skin(m) for m in bow((0.118, -0.05, 0.676), 0.024, "teal", (0.75, -0.65, 0), tails=1.7, knot="gold")]
        C.add(bw if sd > 0 else mir(bw))
    C.add(boots(C, 0.3, vfront=0.024))
    C.body(hide=hide_std(zt, 0.28))
    C.face(brow_pts=((1.7, 1.32), (2.65, 1.72), (3.8, 1.78), (4.9, 1.4), (5.6, 0.75)), mouth=dict(smile=0.18))
    C.hair(
        hair_texture("#1c7f9a", "#59cfe0", "#d6fff4", line="#17708a", stop=0.4, tipstart=0.72, light="#eaffff"),
        s1=(0.6, 0.66, 0.84),
        s2=(0.42, 0.48, 0.7),
    )
    G = [
        bang(*b, s=i + 20)
        for i, b in enumerate(
            [
                (-1.2, 8.8, -0.4, -1.4, 1.25, -0.7),
                (0.6, 8.8, 1.8, 0.2, 1.4, 0.3),
                (2.4, 8.7, 3.8, 0.0, 1.55, 0.6),
                (4.0, 8.2, 5.4, -0.9, 1.6, 0.7),
                (5.3, 7.4, 6.6, -3.0, 1.55, 0.5),
                (-2.6, 8.7, -2.6, 0.4, 1.4, -0.6),
                (-3.9, 8.2, -4.7, -0.2, 1.55, -0.7),
                (-5.2, 7.4, -6.5, -2.6, 1.55, -0.6),
                (-0.2, 9.2, 0.9, 1.4, 0.8, 0.2),
                (3.2, 9.0, 2.9, 1.5, 0.85, 0.5),
                (6.1, 6.4, 7.2, -5.2, 1.35, 0.3),
                (-6.1, 6.4, -7.2, -5.0, 1.35, -0.3),
            ]
        )
    ] + [ahoge(1, 0.45)]
    H = back_hair(15, 3, 66, w=3.1, wave=2.1, wl=1.25, seed=12, tipcurl=-1.0, lenvar=0.14, spread=1.1)
    ch = [
        ("HairB%d" % i, "Head", np.array([hw(*env(th, z, LONG)) for z in (-7, -19, -32, -46, -62)]))
        for i, th in enumerate((110, 145, 180, 215, 250))
    ]
    C.chains += ch
    for m in H:
        m.W = chain_weights(m.V, ch, start_soft=0.03)
    SL = []
    hs = []
    for i, sd in enumerate((1, -1)):
        for k, (th, w, pts) in enumerate(
            (
                (62, 1.45, [(8.4, 4.6, -10), (9.6, 6.4, -19), (9.2, 9.0, -29), (8.0, 9.4, -38)]),
                (76, 1.8, [(9.2, 2.6, -11), (11.2, 4.4, -20), (11.6, 8.2, -32), (10.2, 9.2, -47)]),
                (
                    90,
                    1.9,
                    [(9.8, -1.0, -11), (11.6, -5.8, -20), (13.2, -8.4, -32), (13.0, -9.0, -46), (12.0, -8.6, -58)],
                ),
            )
        ):
            SL.append(side_lock(sd, th, w, pts, 1.6 + 0.08 * k, s=60 + k * 3 + i, wave=1.1, wl=1.6, n=30))
        hs.append(
            (
                "HairS%d" % i,
                "Head",
                np.array(
                    [
                        hw(sd * x, f, z)
                        for x, f, z in ((8.4, 3.6, -5), (10.2, 5.2, -16), (10.4, 8.4, -28), (9.0, 9.2, -42))
                    ]
                ),
            )
        )
    C.chains += hs
    for m in SL:
        m.W = chain_weights(m.V, hs + ch, start_soft=0.03, lat=3)
    a = np.linspace(-98, 98, 27)
    br = []
    for i, q in enumerate(a[:-1]):
        for s_ in (1, -1):
            z = 7.4 - 2.6 * (abs(q) / 98) ** 2 * 1.0
            p0, p1 = (PT(q, z + s_ * 0.85, 2.0), PT(a[i + 1] + 2, z - s_ * 0.3, 2.35))
            br.append(
                lock(
                    [p0, (p0 + p1) / 2 + norm(p0) * 0.35, p1],
                    0.78,
                    n=7,
                    root=0.55,
                    peak=0.5,
                    tip=2.4,
                    th=0.75,
                    seed=i,
                    v0=0.15,
                    v1=0.4,
                    sph=0.35,
                )
            )
    C.add([rigid(m, "Head") for m in G + br], H, SL)
    O_ = []
    for q, z, s_ in ((40, 4.4, 0.024), (50, 2.6, 0.016)):
        p = hw(*PT(q, z, 2.7))
        ax = norm(p - HC + [0, 0, -0.01])
        up = np.array([0, 0, 1.0])
        u = norm(np.cross(up, ax))
        v = np.cross(ax, u)
        for t in np.linspace(-1.1, 1.1, 7):
            d = u * np.sin(t) + v * np.cos(t)
            O_.append(
                ell_mesh(
                    p + d * s_ * 0.72,
                    (s_ * 0.28, s_ * 0.24, s_ * 0.75),
                    "shell",
                    R=np.stack([np.cross(ax, d) * -1, ax, d], 1),
                    nu=10,
                    nv=8,
                )
            )
        O_.append(ell_mesh(p + ax * 0.003 - v * s_ * 0.1, (s_ * 0.3,) * 3, "pearl"))
    for k in range(3):
        O_.append(ell_mesh(hw(*PT(58 + k * 5, 0.9 - k * 1.5, 2.6)), (0.0052 - 0.0008 * k,) * 3, "pearl"))
    for sd in (1, -1):
        e = hw(*PT(sd * 86, -4.4, 1.0))
        O_ += [ell_mesh(e, (0.0045,) * 3, "pearl"), facet(e - [0, 0, 0.014], 0.0045, "gem", (sd, -0.5, 0), elong=2.2)]
    headgear(C, O_)
    return C


if __name__ == "__main__":
    finish(build(), "Mirelle")
