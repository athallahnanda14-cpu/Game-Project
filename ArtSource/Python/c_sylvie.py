"""Sylvie Verdance - wind elf lancer. Forest green / cream / leather / gold."""

from extras import *

GR, LG, CR, GD, LE = ("#2f7d4f", "#9fdc86", "#fdf9ec", "#e9bf62", "#7a4b2c")


def tex_bod():
    c = Cv(2048, 1024, CR)
    c.grad([(0, "#d8ecc4"), (0.5, "#f8f8e4"), (1, CR)])
    U = lambda d: 0.5 + d / 360
    for s in (1, -1):
        c.poly(
            [
                (U(s * 13), 1.05),
                (U(s * 9), 0.72),
                (U(s * 17), 0.42),
                (U(s * 9), 0),
                (U(s * 62), 0),
                (U(s * 54), 0.42),
                (U(s * 72), 0.62),
            ],
            GR,
            1,
            curve=False,
        )
        c.poly([(U(s * 13), 1.05), (U(s * 9), 0.72), (U(s * 17), 0.42), (U(s * 9), 0)], GD, w=0.009, close=False)
        c.poly([(U(s * 62), 0), (U(s * 54), 0.42), (U(s * 72), 0.62), (U(s * 13), 1.05)], GD, w=0.007, close=False)
        c.scroll(U(s * 30), 0.4, 0.06, LG, w=0.006, flip=s)
        c.scroll(U(s * 34), 0.16, 0.045, LG, w=0.005, flip=-s)
        c.poly([(U(s * 120), 1), (U(s * 128), 0.5), (U(s * 118), 0)], LG, w=0.007, close=False, curve=True)
    for i in range(6):
        v = 0.08 + i * 0.125
        c.poly([(U(-8), v), (U(8), v + 0.07)], LE, w=0.009, close=False)
        c.poly([(U(8), v), (U(-8), v + 0.07)], LE, w=0.009, close=False)
    return c.np()


def tex_leaf(a, b, vein):
    c = Cv(512, 1024, a)
    c.grad([(0, b), (0.55, a), (1, a)])
    c.poly([(0.5, 0), (0.5, 1)], vein, w=0.012, close=False)
    for i in range(9):
        v = 0.06 + i * 0.1
        [
            c.poly(
                [(0.5, v), (0.5 + s * 0.26, v + 0.012), (0.5 + s * 0.5, v - 0.055)],
                vein,
                0.75,
                w=0.006,
                close=False,
                curve=True,
            )
            for s in (1, -1)
        ]
    c.poly([(0.03, 1), (0.03, 0.5), (0.5, 0.01), (0.97, 0.5), (0.97, 1)], GD, 0)
    return c.np()


def tex_skirt():
    c = Cv(2048, 512, CR)
    c.grad([(0, "#bfe3a6"), (0.5, CR), (1, CR)])
    c.border(0.14, 0.2, GD, GR, "leaf", 30, LG)
    return c.np()


def tex_cape():
    c = Cv(2048, 1024, GR)
    c.grad([(0, "#7fd08a"), (0.25, "#3d9a62"), (1, "#1f5c3c")])
    c.border(0.075, 0.085, GD, "#184a30", "leaf", 22, LG)
    for i in range(11):
        u = (i + 0.5) / 11
        c.scroll(u, 0.185, 0.034, GD, w=0.0045, flip=1)
        c.scroll(u, 0.185, 0.034, GD, w=0.0045, flip=-1)
        c.poly([(u, 0.22), (u + 0.01, 0.27), (u, 0.33), (u - 0.01, 0.27)], LG, curve=True)
    return c.np()


def tex_boot():
    c = Cv(1024, 1024, LE)
    c.grad([(0, "#5b3620"), (0.5, LE), (1, "#8f5c37")])
    c.poly([(0.5 - 0.1, 1.0), (0.5 - 0.03, 0.55), (0.5, 0.42), (0.5 + 0.03, 0.55), (0.5 + 0.1, 1.0)], GR)
    c.poly(
        [(0.5 - 0.1, 1.0), (0.5 - 0.03, 0.55), (0.5, 0.42), (0.5 + 0.03, 0.55), (0.5 + 0.1, 1.0)],
        GD,
        w=0.008,
        close=False,
    )
    [c.hline(v, 0.01, "#4a2a18") for v in (0.3, 0.36, 0.86)]
    return c.np()


def build():
    st = EyeStyle(lash=0.32, wing=0.55, **SHARP)
    C = Char(
        "Sylvie",
        ears="elf",
        eye=st,
        bust=0.9,
        hip=0.98,
        skin="#ffeadb",
        eyetex=eye_texture("#1b5a33", "#55b85a", "#e9ffa0", "#0d3420", "#0a2718", "#fbffe0", st=st),
        hair="#9a9a58",
        lip="#f58a86",
    )
    B, F = (C.B, C.F)
    gs = dict(s1=(0.62, 0.66, 0.74), s2=(0.44, 0.48, 0.6))
    C.mat("bod", "cloth", "#ffffff", tex=tex_bod(), **gs)
    C.mat("skirt", "cloth", "#ffffff", tex=tex_skirt(), **gs)
    C.mat("petal", "cloth", "#ffffff", tex=tex_leaf("#3c9a5e", "#a6e58a", "#d7f7ae"), **gs)
    C.mat("petal2", "cloth", "#ffffff", tex=tex_leaf("#246b45", "#4fae6c", "#8fdc98"), **gs)
    C.mat("cape", "cloth", "#ffffff", tex=tex_cape(), **gs)
    C.mat("cream", "cloth", CR, s1=(0.74, 0.72, 0.76))
    C.mat("green", "cloth", GR, **gs)
    C.mat("leather", "cloth", LE, spec=1.0, s1=(0.62, 0.54, 0.62), s2=(0.44, 0.38, 0.5))
    C.mat("stock", "cloth", "#f4efe0", spec=0.6, s1=(0.78, 0.74, 0.78))
    C.mat("boot", "cloth", "#ffffff", tex=tex_boot(), spec=1.1, s1=(0.62, 0.54, 0.62), s2=(0.44, 0.38, 0.5))
    C.mat("sole", "cloth", "#3d2415", spec=0.6)
    C.mat("gem", "gem", "#7dff9a")
    C.mat("leaf", "cloth", "#7ed06d", **gs)
    C.mat("leafg", "metal", "#f3c566")
    zt = ztab([0, 12, 30, 52, 78, 100, 135, 180], [1.285, 1.292, 1.305, 1.302, 1.268, 1.245, 1.235, 1.235])
    bodice(C, zt, "bod")
    M, bd = band(F, 0.0045, 1.43, 1.455, "green", 0.002, sig=0, masks=[lambda V: 0.07 - np.abs(V[:, 0])])
    C.add(M)
    [C.add(trim(b, 0.0018, 0.0018, "gold", B, off=0.0045)) for b in bd[:2]]
    Cp = cape(
        F,
        1.405,
        0.52,
        "cape",
        (62, 298),
        off=0.028,
        folds=6,
        amp=0.018,
        hem=lambda d: np.interp(np.abs(d - 180), [0, 50, 90, 118], [1.0, 0.92, 0.72, 0.55])
        * (1 + 0.03 * np.cos(np.radians(d) * 14)),
        nu=110,
        nv=24,
        seed=3,
    )
    ch = cape_rig(Cp, 5, 5)
    C.chains += ch
    bw = body_weights(Cp.V, True)
    Cp.W = chain_weights(Cp.V, ch, start_soft=0.04)
    C.add(Cp)
    L = lining(Cp, "cream")
    L.W = Cp.W
    T = rimtrim(Cp, "gold")
    T.W = chain_weights(T.V, ch, start_soft=0.04)
    C.add(L, T)
    a = np.radians(np.linspace(-180, 180, 120, endpoint=False))
    P = np.stack(
        [
            np.sin(a) * 0.086,
            0.016 - np.cos(a) * np.where(np.cos(a) > 0, 0.078, 0.066),
            1.398 - 0.03 * np.maximum(np.cos(a), 0) ** 1.5 + 0.01 * np.maximum(-np.cos(a), 0),
        ],
        1,
    )
    P = push_out(B, project(B.suit, P), 0.0125)
    U = norm(np.stack([np.sin(a), -np.cos(a), 0.5 + 0 * a], 1))
    for k in range(14):
        t = (k + 0.5) / 14 * 2 * np.pi - np.pi
        i = int((t + np.pi) / (2 * np.pi) * 120) % 120
        p = P[i]
        o = np.array([np.sin(t), -np.cos(t), 0])
        lf = leafm(
            p - o * 0.004 + [0, 0, 0.006],
            o * 0.62 + np.array([0, 0, -0.72]),
            o + np.array([0, 0, 0.8]),
            0.074 + 0.012 * (k % 2),
            0.024,
            "petal" if k % 2 else "petal2",
            cup=0.12,
        )
        lf.V = push_out(B, lf.V, 0.0045)
        lf.N = vnormals(lf.V, lf.F)
        C.add(skin(lf))
    T = sweep(P, ellprof(0.0036, 0.0062, 7), "gold", up=U, closed=True, ol=0.5)
    C.add(skin(T))
    y = P[60][1]
    C.add(
        [
            rigid(m, "UpperChest")
            for m in (
                facet((0, y - 0.01, P[60][2] - 0.004), 0.013, "gem", (0, -1, 0.3), elong=1.3),
                torus((0, y - 0.008, P[60][2] - 0.004), 0.0155, 0.0032, "gold", (0, -1, 0.3), sy=1.3),
                *[
                    leafm((s * 0.01, y - 0.006, P[60][2] + 0.0), (s, -0.1, 0.25), (0, -1, 0.2), 0.04, 0.012, "leafg")
                    for s in (1, -1)
                ],
            )
        ]
    )
    M, bd = band(F, 0.009, 1.01, 1.05, "leather", 0.004, sig=2.5)
    C.add(M)
    [C.add(trim(b, 0.0022, 0.0024, "gold", B, off=0.01)) for b in bd[:2]]
    y0 = -F.radius(0, 1.03).item() + 0.01 - 0.014
    C.add(
        [
            rigid(m, "Spine")
            for m in (
                facet((0, y0, 1.03), 0.014, "gem", elong=1.15),
                torus((0, y0 + 0.002, 1.03), 0.0175, 0.0038, "gold", sy=1.15),
            )
        ]
    )
    M, bd = band(
        F, 0.017, lambda V: 0.985 - V[:, 0] * 0.28, lambda V: 1.003 - V[:, 0] * 0.28, "leather", 0.004, sig=2.5
    )
    C.add(M)
    px = 0.118
    pc = np.array([px + 0.03, 0.01, 0.945])
    C.add(
        [
            rigid(m, "Hips")
            for m in (
                ell_mesh(pc, (0.018, 0.036, 0.034), "leather", nu=14, nv=10),
                ell_mesh(pc + [0.004, 0, 0.012], (0.018, 0.037, 0.022), "green", nu=14, nv=10),
                facet(pc + [0.021, 0, 0.004], 0.007, "gem", (1, 0, 0)),
            )
        ]
    )
    S = skirt(
        F,
        1.02,
        [(0, 50), (0.05, 38), (0.12, 26), (0.215, 20)],
        "skirt",
        0.006,
        folds=18,
        amp=0.011,
        nu=220,
        nv=10,
        power=0.8,
    )
    c1 = skirt_rig(S, 8, 2, "SkirtIn")
    C.chains += c1
    S.W = chain_weights(S.V, c1, start_soft=0.02)
    L = lining(S, "cream", 0.0015)
    C.add(S, L)
    ot = outer_of(S)
    for lay, (n, L_, wd, m, z0, g) in enumerate(
        ((9, 0.4, 40, "petal2", 1.026, 0.01), (9, 0.3, 36, "petal", 1.03, 0.018))
    ):
        for k in range(n):
            cen = -180 + 360 * (k + (0.5 if lay == 0 else 0)) / n
            f_ = abs((cen + 180) % 360 - 180)
            LL = L_ * np.interp(f_, [0, 60, 180], [0.62, 0.8, 1.15])
            if lay == 0 and f_ < 24:
                continue
            Pt = skirt(
                F,
                z0,
                [(0, 52), (0.06, 38), (0.18, 26), (max(LL, 0.2), 16)],
                m,
                0.01 + g * 0.4,
                folds=0,
                amp=0,
                span=(cen - wd / 2, cen + wd / 2),
                nu=11,
                nv=13,
                margin=0.016 + g,
                over=ot,
                gap=g,
                hem=lambda th: np.ones_like(th),
            )
            G = Pt.G
            q = np.linspace(-1, 1, 11)
            mid = G[:, 5:6]
            for i, t in enumerate(np.linspace(0, 1, 13)):
                sh = np.sin(np.clip(0.3 + 0.7 * (1 - t), 0, 1) * np.pi * 0.5) ** 0.8 * (1 - max(t - 0.45, 0) ** 2 * 3.1)
                G[i] = mid[i] + (G[i] - mid[i]) * max(sh, 0.02)
                G[i] += (
                    norm(mid[i, 0] - [0, 0.01, mid[i, 0, 2]])[None] * (-(q**2) * 0.01 * t)[:, None]
                    + np.array([0, 0, 0.012]) * (q**2 * t)[:, None]
                )
            V = G.reshape(-1, 3)
            Pt.V = V
            Pt.N = vnormals(V, Pt.F)
            Pt.W = chain_weights(V, c1, start_soft=0.02) if lay == 1 else None
            C.add(Pt) if lay == 1 else None
            if lay == 0:
                cc = [("Petal%02d" % k, "Hips", resample(G[1:, 5], 5))]
                C.chains += cc
                Pt.W = chain_weights(V, cc, start_soft=0.02)
                C.add(Pt)
            Lg = lining(Pt, "cream", 0.0014)
            Lg.W = Pt.W
            C.add(Lg)
    C.add(shorts(C, "cream"))
    M, bd = F.shell(
        0.002,
        (-0.2, -0.15, 0.4),
        (0.2, 0.15, 0.72),
        [
            lambda V: 0.672 + 0.008 * np.cos(np.arctan2(np.abs(V[:, 0]) - 0.076, -V[:, 1])) - V[:, 2],
            lambda V: V[:, 2] - 0.44,
        ],
        "stock",
        6000,
        sig=0,
    )
    C.add(skin(M))
    C.add(trim(bd[0], 0.005, 0.0024, "green", B, off=0.003))
    C.add(boots(C, 0.5, vfront=0.035))
    for sd in (1, -1):
        G1 = sleeve(
            [(1.22, 0.0325, 0), (1.25, 0.036, 0), (1.55, 0.0325, 0), (1.9, 0.0255, 0), (1.95, 0.022, 0)],
            "leather",
            1,
            28,
        )
        G2 = sleeve([(1.2, 0.032, 0), (1.21, 0.0375, 0), (1.27, 0.0372, 0), (1.28, 0.032, 0)], "gold", 1, 28)
        G3 = sleeve([(1.88, 0.023, 0), (1.89, 0.0272, 0), (1.95, 0.0258, 0), (1.96, 0.0215, 0)], "gold", 1, 28)
        p = EL + FA * 0.232 * 0.55 + np.array([0.012, -0.03, 0.012])
        L1 = leafm(p - FA * 0.035, FA, (0.5, -0.8, 0.4), 0.075, 0.017, "leafg")
        P2 = sleeve(
            [(0.16, 0.042, 0), (0.2, 0.05, 0), (0.34, 0.054, 0.003), (0.46, 0.05, 0.003), (0.55, 0.0405, 0)],
            "cream",
            1,
            50,
            folds=10,
            amp=0.05,
        )
        G4 = sleeve([(0.53, 0.0365, 0), (0.54, 0.041, 0), (0.58, 0.0405, 0), (0.59, 0.036, 0)], "green", 1, 28)
        ms = [skin(m) for m in (G1, G2, G3, L1, P2, G4)]
        C.add(ms if sd > 0 else mir(ms))
    C.body(hide=hide_std(zt, 0.665))
    C.face(brow_pts=((1.8, 1.02), (2.75, 1.52), (3.9, 1.76), (5.0, 1.58), (5.75, 1.0)), mouth=dict(smile=0.22))
    C.hair(
        hair_texture("#b9a24a", "#f1e08c", "#a6e08f", line="#a48a3a", stop=0.45, tipstart=0.7, light="#fffbe0"),
        s1=(0.76, 0.68, 0.7),
        s2=(0.58, 0.5, 0.56),
    )
    G = [
        bang(*b, s=i + 20)
        for i, b in enumerate(
            [
                (0.4, 8.8, -0.6, -1.5, 1.2, 0.5),
                (-1.3, 8.8, -2.2, 0.1, 1.45, -0.4),
                (2.0, 8.8, 2.2, 0.3, 1.45, 0.4),
                (-2.9, 8.5, -4.0, -0.3, 1.6, -0.6),
                (3.5, 8.4, 4.4, -0.1, 1.6, 0.7),
                (-4.6, 7.7, -6.1, -2.4, 1.6, -0.6),
                (5.0, 7.5, 6.3, -2.5, 1.55, 0.6),
                (-0.6, 9.2, 0.8, 1.3, 0.8, -0.2),
                (3.0, 9.0, 3.3, 1.7, 0.9, 0.5),
                (-2.4, 9.0, -3.0, 1.6, 0.9, -0.5),
                (6.0, 6.4, 7.1, -5.4, 1.35, 0.3),
                (-6.0, 6.4, -7.1, -5.4, 1.35, -0.3),
            ]
        )
    ] + [ahoge(1, 0.45), ahoge(-1, 0.32, 5)]
    BOB = [
        (-3, 9.2, 10.8, -0.8),
        (-8, 9.6, 10.6, -1.4),
        (-13, 8.9, 9.6, -1.6),
        (-18, 7.8, 8.6, -1.6),
        (-30, 6.8, 7.4, -1.8),
    ]
    H = back_hair(17, 3, 15.5, w=2.6, tab=BOB, th0=98, wave=0.35, wl=1.5, seed=9, tipcurl=-1.2, lenvar=0.12)
    for i, th in enumerate((104, 128, 152, 208, 232, 256)):
        H.append(
            lock(
                [
                    PT(th, 1.0, 1.7),
                    PT(th, -4, 1.9),
                    env(th, -9, BOB) * [1.08, 1.05, 1],
                    env(th, -12.5, BOB) * [1.32, 1.22, 1],
                ],
                1.1,
                n=14,
                seed=i,
                root=0.3,
                v0=0.3,
                v1=0.7,
            )
        )
    SL = [
        side_lock(sd, 66, 1.4, [(8.2, 4.2, -9), (8.0, 5.0, -14), (7.0, 5.4, -18.5)], s=31 + sd, n=22, wave=0.4, v1=0.75)
        for sd in (1, -1)
    ]
    hs = []
    for i, sd in enumerate((1, -1)):
        path = spline(
            np.array(
                [
                    PT(sd * 74, -1.0, 1.9),
                    PT(sd * 73, -6.0, 2.1),
                    PW(sd * 9.4, 4.2, -13),
                    PW(sd * 10.0, 6.6, -21),
                    PW(sd * 9.2, 8.8, -31),
                    PW(sd * 8.2, 9.2, -43),
                    PW(sd * 7.8, 9.0, -52),
                ]
            ),
            46,
        )
        bm = []
        for k in range(0, 42, 2):
            for q in (1, -1):
                t = 1 - 0.35 * k / 46
                o = np.array([0.55 * q, 0.25, 0]) * t
                bm.append(
                    lock(
                        [
                            path[k] + o * 1.1,
                            (path[k] + path[min(k + 2, 45)]) / 2 + o * 1.7,
                            path[min(k + 4, 45)] - o * 0.5,
                        ],
                        0.62 * t,
                        n=6,
                        root=0.6,
                        peak=0.5,
                        tip=2.4,
                        th=0.8,
                        seed=k,
                        v0=0.2 + k / 70,
                        v1=0.3 + k / 70,
                        sph=0.2,
                    )
                )
        bm.append(
            lock([path[42], path[45], path[45] + [0, 0, -4.5]], 0.75, n=8, root=0.4, peak=0.35, tip=1.8, v0=0.8, v1=1)
        )
        hs.append(("HairS%d" % i, "Head", np.array([hw(*p) for p in path[[3, 13, 23, 33, 44]]])))
        pc = hw(*path[43])
        tie = [
            torus(pc, 0.0075, 0.0032, "gold", (0, 0, 1), 14, 6),
            leafm(pc, (sd * 0.5, -0.3, -0.8), (sd * 0.3, -1, 0.3), 0.034, 0.01, "leaf"),
            leafm(pc, (-sd * 0.4, -0.4, -0.8), (0, -1, 0.3), 0.03, 0.009, "leaf"),
        ]
        SL += bm
        C._tie = tie
        for m in tie:
            m.W = chain_weights(m.V, [hs[-1]], start_soft=0.03)
            C.add(m)
    C.chains += hs
    for m in SL:
        m.W = chain_weights(m.V, hs, start_soft=0.03)
    C.add([rigid(m, "Head") for m in G + H], SL)
    O_ = []
    for sd in (1, -1):
        for k, (q, z, L_) in enumerate(
            ((30, 7.3, 0.034), (44, 6.3, 0.04), (58, 5.1, 0.044), (72, 3.7, 0.04), (84, 2.1, 0.034))
        ):
            p = hw(*PT(sd * q, z, 1.75))
            n_ = norm(p - HC)
            d = norm(np.array([sd * np.cos(np.radians(q)), np.sin(np.radians(q)), -0.35 + 0.5 * (k % 2)]))
            O_.append(leafm(p, d, n_, L_, L_ * 0.28, "leaf" if k % 2 else "leafg"))
    p = hw(*PF(0, 7.4, 2.15))
    O_ += [facet(p, 0.0085, "gem", (0, -1, 0.4), elong=1.5)]
    a = np.radians(np.linspace(-84, 84, 40))
    PP = np.array([hw(*PT(np.degrees(q), 7.7 - 5.6 * (abs(q) / 1.47) ** 1.8, 1.7)) for q in a])
    O_.append(sweep(PP, ellprof(0.0015, 0.0022, 6), "gold", up=norm(PP - HC), ol=0.4))
    headgear(C, O_)
    return C


if __name__ == "__main__":
    finish(build(), "Sylvie")
