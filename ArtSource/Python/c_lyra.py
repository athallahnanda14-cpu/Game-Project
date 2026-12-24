"""Lyra Astravelle - star knight. White / navy / gold."""

from charbase import *

W_, NV, LB, GD, DK = ("#f7f8fd", "#26336f", "#8cc0f2", "#e6b85a", "#1a2148")


def tex_bodice():
    c = Cv(2048, 1024, W_)
    c.grad([(0, ("#c9d3f0", 0.9)), (0.35, ("#ffffff", 0)), (1, ("#ffffff", 0))])
    U = lambda deg: 0.5 + deg / 360
    pan = [
        (U(-15), 1.02),
        (U(-13), 0.72),
        (U(-8.5), 0.46),
        (U(-13), 0.16),
        (U(-7), -0.02),
        (U(7), -0.02),
        (U(13), 0.16),
        (U(8.5), 0.46),
        (U(13), 0.72),
        (U(15), 1.02),
    ]
    c.poly(pan, NV)
    c.poly(pan, GD, w=0.011)
    inn = [
        (U(d) * 0.82 + 0.5 * 0.18, v)
        for d, v in [
            (-15, 1.0),
            (-13, 0.72),
            (-8.5, 0.46),
            (-13, 0.18),
            (0, 0.04),
            (13, 0.18),
            (8.5, 0.46),
            (13, 0.72),
            (15, 1.0),
        ]
    ]
    c.poly(inn, LB, 0.55, w=0.004)
    for v, r in ((0.62, 0.045), (0.5, 0.03), (0.38, 0.045), (0.26, 0.03)):
        c.star(U(0), v, r, GD, asp=1.35)
    for sg in (1, -1):
        c.scroll(U(sg * 9), 0.8, 0.034, GD, w=0.005, flip=sg)
        c.poly(
            [(U(sg * 22), 1.0), (U(sg * 20), 0.7), (U(sg * 15), 0.46), (U(sg * 21), 0.15), (U(sg * 17), 0)],
            LB,
            0.8,
            w=0.007,
            close=False,
            curve=True,
        )
        c.poly(
            [(U(sg * 40), 1.0), (U(sg * 38), 0.66), (U(sg * 30), 0.44), (U(sg * 40), 0.15), (U(sg * 38), 0)],
            "#b9c4e6",
            0.8,
            w=0.004,
            close=False,
            curve=True,
        )
        c.poly([(U(sg * 80), 1.0), (U(sg * 76), 0.5), (U(sg * 82), 0)], NV, 0.9, w=0.012, close=False, curve=True)
        c.poly(
            [(U(sg * 80) + 0.008, 1.0), (U(sg * 76) + 0.008, 0.5), (U(sg * 82) + 0.008, 0)],
            GD,
            0.9,
            w=0.005,
            close=False,
            curve=True,
        )
        c.poly(
            [(U(sg * 120), 1.0), (U(sg * 128), 0.5), (U(sg * 118), 0)], "#b9c4e6", 0.8, w=0.004, close=False, curve=True
        )
    c.poly([(U(180 - 10), 1), (U(180 - 10), 0)], "#b9c4e6", 0.8, w=0.004, close=False)
    return c.np()


def tex_over():
    c = Cv(2048, 1024, W_)
    c.grad([(0, ("#dfe8fb", 1)), (0.5, ("#ffffff", 0)), (1, ("#ffffff", 0))])
    c.border(0.085, 0.1, GD, NV, "star", 22, LB)
    c.hline(0.155, 0.006, LB)
    c.hline(0.17, 0.004, GD)
    for i in range(22):
        u = (i + 0.5) / 22
        c.scroll(u, 0.215, 0.02, GD, w=0.0035, flip=1)
        c.scroll(u, 0.215, 0.02, GD, w=0.0035, flip=-1)
        c.star(u, 0.275, 0.022, GD, asp=1.5)
        c.star(u + 0.5 / 22, 0.225, 0.012, LB)
    for i in range(3):
        c.vline([0.012, 0.988, 0.5][i], 0.008, GD, a=1 if i < 2 else 0)
    c.rect(0, 0, 0.01, 1, NV)
    c.rect(0.99, 0, 1, 1, NV)
    return c.np()


def tex_night():
    c = Cv(1024, 1024, NV)
    c.grad([(0, "#3a55a8"), (0.5, NV), (1, DK)])
    r = np.random.RandomState(4)
    for i in range(140):
        c.dot(r.rand(), r.rand(), 0.0015 + 0.003 * r.rand() ** 3, "#ffffff", 0.35 + 0.6 * r.rand())
    for i in range(16):
        c.star(r.rand(), r.rand(), 0.01 + 0.012 * r.rand(), "#dfeaff", 0.9, inner=0.16)
    return c.np()


def tex_pleat():
    c = Cv(2048, 512, NV)
    c.grad([(0, "#2f4290"), (0.6, NV), (1, DK)])
    c.hline(0.075, 0.03, GD)
    c.hline(0.135, 0.012, LB)
    c.hline(0.02, 0.02, GD)
    for i in range(20):
        u = (i + 0.05) / 20
        c.rect(u, 0, u + 0.006, 1, "#0d1433", 0.75)
        c.rect(u + 0.006, 0.0, u + 0.016, 1, "#0d1433", 0.3)
        c.rect(u - 0.01, 0.0, u, 1, "#6f8be0", 0.28)
    return c.np()


def tex_sleeve():
    c = Cv(1024, 1024, W_)
    c.grad([(0, ("#8fb6f2", 1)), (0.45, ("#ffffff", 0)), (1, ("#ffffff", 0))])
    c.border(0.07, 0.09, GD, NV, "star", 12, LB)
    c.hline(0.14, 0.008, GD)
    for i in range(12):
        c.star((i + 0.5) / 12, 0.2, 0.022, GD, asp=1.6)
    return c.np()


def tex_boot():
    c = Cv(1024, 1024, W_)
    c.grad([(0, ("#ccd6f2", 1)), (0.3, ("#ffffff", 0)), (1, ("#ffffff", 0))])
    c.poly([(0.5 - 0.07, 1.0), (0.5 - 0.035, 0.62), (0.5, 0.4), (0.5 + 0.035, 0.62), (0.5 + 0.07, 1.0)], NV)
    c.poly(
        [(0.5 - 0.07, 1.0), (0.5 - 0.035, 0.62), (0.5, 0.4), (0.5 + 0.035, 0.62), (0.5 + 0.07, 1.0)],
        GD,
        w=0.008,
        close=False,
    )
    c.star(0.5, 0.74, 0.045, GD, asp=1.0, inner=0.25)
    for u in (0.25, 0.75):
        c.vline(u, 0.012, NV, 0.2, 1)
        c.vline(u + 0.012, 0.005, GD, 0.2, 1)
    c.vline(0.0, 0.02, NV, 0, 1)
    c.vline(1.0, 0.02, NV, 0, 1)
    return c.np()


def build(fast=False):
    st = EyeStyle(lash=0.32, wing=0.55)
    C = Char(
        "Lyra",
        eye=st,
        bust=0.95,
        eyetex=eye_texture("#16307c", "#3f83e8", "#a5f0ff", "#121a48", "#0a1034", "#eafcff", star="#bfe9ff", st=st),
        hair="#8a93b8",
    )
    B, F = (C.B, C.F)
    C.mat("white", "cloth", "#ffffff", tex=tex_bodice())
    C.mat("over", "cloth", "#ffffff", tex=tex_over())
    C.mat("night", "cloth", "#ffffff", tex=tex_night(), s1=(0.7, 0.66, 0.82))
    C.mat("pleat", "cloth", "#ffffff", tex=tex_pleat(), s1=(0.7, 0.66, 0.82))
    C.mat("sleeve", "cloth", "#ffffff", tex=tex_sleeve())
    C.mat("puff", "cloth", "#fbfcff")
    C.mat("navy", "cloth", NV, s1=(0.7, 0.66, 0.82))
    C.mat("stock", "cloth", "#222a55", spec=0.8, s1=(0.66, 0.62, 0.8))
    C.mat("boot", "cloth", "#ffffff", tex=tex_boot(), spec=0.9)
    C.mat("sole", "cloth", DK, spec=0.6)
    C.mat("gem", "gem", "#3f9bff")
    C.mat("rib", "cloth", "#86bdf5", spec=0.5)
    ztop = lambda V: np.interp(
        np.degrees(np.abs(theta(V))),
        [0, 8, 26, 48, 78, 100, 135, 180],
        [1.246, 1.262, 1.302, 1.3, 1.262, 1.24, 1.19, 1.165],
    )
    M, bd = F.shell(
        0.0042,
        (-0.2, -0.19, 0.78),
        (0.2, 0.19, 1.36),
        [
            lambda V: ztop(V) - V[:, 2],
            not_arm(0.108),
            lambda V: V[:, 2] - (0.838 + np.maximum(np.abs(V[:, 0]) - 0.02, 0) * 0.62),
        ],
        "white",
        9000,
        sig=2.2,
        uv=lambda V: cyl_uv(V, 0.97, 1.31),
    )
    C.add(skin(M))
    C.add(trim(bd[0], 0.0052, 0.0032, "gold", B, off=0.004))
    M, bd = band(
        F,
        0.005,
        lambda V: 1.418 - 0.012 * np.cos(theta(V)),
        lambda V: 1.452 - 0.01 * np.cos(theta(V)),
        "navy",
        0.003,
        sig=1.0,
        masks=[lambda V: 0.07 - np.abs(V[:, 0])],
    )
    C.add(M)
    [C.add(trim(b, 0.0024, 0.0022, "gold", B, off=0.005)) for b in bd[:2]]
    for sg in (1, -1):
        R = ribbon(
            [
                (sg * 0.026, -0.028, 1.418),
                (sg * 0.038, -0.052, 1.372),
                (sg * 0.05, -0.082, 1.325),
                (sg * 0.058, -0.103, 1.288),
            ],
            [0.01, 0.011, 0.013, 0.016],
            "navy",
            np.array([(sg * 0.3, -1, 0.2), (sg * 0.2, -1, 0.5), (sg * 0.1, -1, 0.5), (0, -1, 0.2)]),
            n=12,
        )
        C.add(skin(R))
    gy = -0.0405
    C.add(
        rigid(star((0, gy, 1.418), 0.021, "gold", pts=4, inner=0.42, h=0.2, elong=1.25), "Neck"),
        rigid(facet((0, gy - 0.004, 1.418), 0.0085, "gem", elong=1.25), "Neck"),
    )
    C.add(
        rigid(
            star((0, -0.098, 1.236), 0.03, "gold", pts=4, inner=0.34, h=0.16, elong=1.35, axis=(0, -1, 0.12)),
            "UpperChest",
        ),
        rigid(facet((0, -0.103, 1.236), 0.011, "gem", elong=1.3, axis=(0, -1, 0.12)), "UpperChest"),
    )
    for sd in (1, -1):
        pf = [
            (0.16, 0.046, 0),
            (0.185, 0.054, 0),
            (0.25, 0.0615, 0.002),
            (0.35, 0.064, 0.004),
            (0.45, 0.059, 0.004),
            (0.53, 0.048, 0.002),
            (0.585, 0.04, 0),
        ]
        P = sleeve(pf, "puff", 1, 54, folds=9, amp=0.055)
        G1 = sleeve([(0.145, 0.0455, 0), (0.155, 0.0485, 0), (0.185, 0.0485, 0), (0.195, 0.0455, 0)], "gold", 1, 28)
        G2 = sleeve([(0.585, 0.0375, 0), (0.595, 0.0405, 0), (0.635, 0.04, 0), (0.645, 0.037, 0)], "gold", 1, 28)
        S1 = sleeve(
            [
                (1.02, 0.033, 0),
                (1.1, 0.035, 0.001),
                (1.35, 0.04, 0.004),
                (1.65, 0.052, 0.013),
                (1.9, 0.067, 0.028),
                (2.12, 0.08, 0.044),
            ],
            "sleeve",
            1,
            44,
            folds=7,
            amp=0.05,
        )
        S2 = sleeve(
            [
                (1.02, 0.031, 0),
                (1.35, 0.038, 0.004),
                (1.65, 0.0495, 0.013),
                (1.9, 0.0645, 0.028),
                (2.115, 0.0775, 0.044),
            ],
            "navy",
            1,
            44,
            folds=7,
            amp=0.05,
        )
        S2.F = S2.F[:, ::-1].copy()
        S2.N = -S2.N
        S2.ol[:] = 0
        G3 = sleeve([(1.0, 0.0315, 0), (1.01, 0.0355, 0), (1.05, 0.0365, 0), (1.06, 0.0325, 0)], "gold", 1, 28)
        ms = [skin(m) for m in (P, G1, G2, S1, S2, G3)]
        C.add(ms if sd > 0 else mir(ms))
    M, bd = band(F, 0.0085, 1.028, 1.062, "navy", 0.004, tilt=0.0, sig=2.5)
    C.add(M)
    [C.add(trim(b, 0.003, 0.0028, "gold", B, off=0.0095)) for b in bd[:2]]
    y0 = -F.radius(0, 1.045).item() + 0.01 - 0.013
    C.add(
        rigid(star((0, y0, 1.045), 0.034, "gold", pts=8, inner=0.42, h=0.16, sub=0.62), "Spine"),
        rigid(facet((0, y0 - 0.006, 1.045), 0.0125, "gem"), "Spine"),
    )
    S = skirt(
        F,
        1.03,
        [(0, 46), (0.05, 34), (0.12, 22), (0.235, 18)],
        "pleat",
        0.006,
        folds=20,
        amp=0.012,
        style="pleat",
        nu=220,
        nv=10,
        power=0.6,
    )
    base = body_weights(S.V, True)
    ch = skirt_rig(S, 8, 2, "SkirtIn")
    C.chains += ch
    S.W = chain_weights(S.V, ch, start_soft=0.02)
    C.add(S)
    Si = S.copy()
    Si.F = Si.F[:, ::-1].copy()
    Si.N = -Si.N
    Si.V = Si.V - S.N * 0.0015
    Si.mat = "navy"
    Si.ol[:] = 0
    C.add(Si)
    hem = lambda th: np.interp(
        np.degrees(np.abs((th + np.pi) % (2 * np.pi) - np.pi)),
        [0, 30, 60, 100, 140, 180],
        [0.52, 0.54, 0.66, 0.84, 0.97, 1.0],
    )
    O = skirt(
        F,
        1.036,
        [(0, 48), (0.06, 36), (0.2, 24), (0.4, 18), (0.66, 14)],
        "over",
        0.01,
        folds=11,
        amp=0.026,
        hem=hem,
        span=(33, 327),
        nu=150,
        nv=26,
        jit=0.35,
        seed=3,
        margin=0.022,
        power=1.35,
        over=outer_of(S),
        gap=0.004,
    )
    ch = skirt_rig(O, 7, 5, "Coat", ths=(40, 80, 125, 180, 235, 280, 320))
    C.chains += ch
    O.W = chain_weights(O.V, ch, start_soft=0.02)
    C.add(O)
    L = O.copy()
    L.F = L.F[:, ::-1].copy()
    L.N = -L.N
    L.V = L.V - O.N * 0.0025
    L.mat = "night"
    L.ol[:] = 0
    C.add(L)
    G = O.G
    nv, nu = G.shape[:2]
    rim = np.concatenate([G[:, 0], G[-1, 1:-1], G[::-1, -1]])
    up = np.concatenate(
        [O.N.reshape(nv, nu, 3)[:, 0], O.N.reshape(nv, nu, 3)[-1, 1:-1], O.N.reshape(nv, nu, 3)[::-1, -1]]
    )
    Tm = sweep(rim, ellprof(0.0026, 0.0045, 6, 2.5), "gold", up=up, tag="trim", ol=0.5)
    Tm.W = chain_weights(Tm.V, ch, start_soft=0.02)
    C.add(Tm)
    M, bd = F.shell(
        0.003,
        (-0.2, -0.19, 0.72),
        (0.2, 0.19, 1.0),
        [lambda V: V[:, 2] - 0.826, lambda V: 0.97 - V[:, 2]],
        "navy",
        5000,
        sig=0.6,
    )
    C.add(skin(M))
    M, bd = F.shell(
        0.0022,
        (-0.2, -0.15, 0.36),
        (0.2, 0.15, 0.74),
        [
            lambda V: 0.7 + 0.01 * np.cos(np.arctan2(np.abs(V[:, 0]) - 0.076, -V[:, 1])) - V[:, 2],
            lambda V: V[:, 2] - 0.4,
        ],
        "stock",
        7000,
        sig=0,
    )
    C.add(skin(M))
    C.add(trim(bd[0], 0.006, 0.0026, "gold", B, off=0.003))
    C.add(trim([(p - [0, 0, 0.016], c) for p, c in bd[0]], 0.0022, 0.0018, "gold", B, off=0.0026))
    C.add(boots(C, 0.435, trim_mat="gold", vfront=0.03))
    for sd in (1, -1):
        s_ = [
            star((0.0745, -0.046, 0.428), 0.017, "gold", pts=4, inner=0.36, h=0.2, elong=1.2),
            facet((0.0745, -0.0495, 0.428), 0.0062, "gem", elong=1.2),
        ]
        s_ = [rigid(m, "LowerLeg.L") for m in s_]
        C.add(s_ if sd > 0 else mir(s_))
    bk = F.radius(np.pi, 1.045).item() + 0.01 + 0.014
    bw = bow((0, bk, 1.05), 0.105, "rib", axis=(0, 1, 0.1), tails=0, gem="gem")
    C.add([rigid(m, "Spine") for m in bw])
    tl = []

    def back(th, z):
        sel = np.abs((O.th - th + np.pi) % (2 * np.pi) - np.pi) < 0.26
        rr = np.linalg.norm(O.G[:, sel, :2] - [0, 0.01], axis=-1)
        zz = O.G[:, sel, 2]
        return max((np.interp(z, zz[::-1, k], rr[::-1, k]) for k in range(rr.shape[1])))

    for i, sg in enumerate((1, -1)):
        pts = []
        nr = []
        for z, x in ((1.046, 0.01), (1.0, 0.026), (0.93, 0.044), (0.84, 0.06), (0.73, 0.073), (0.6, 0.083)):
            r = back(np.pi - sg * x / 0.22, z) + (0.016 if z > 1.02 else 0.011)
            y = np.sqrt(r * r - x * x)
            pts.append((sg * x, 0.01 + y, z))
            nr.append((sg * x, y, 0.02))
        R = ribbon(
            np.array(pts),
            [0.013, 0.022, 0.028, 0.033, 0.037, 0.041],
            "rib",
            np.array(nr),
            n=30,
            notch=0.024,
            tag="tail",
        )
        R.W = chain_weights(R.V, ch, start_soft=0.02)
        C.add(R)
    C.body(
        hide=lambda V: np.where(
            (V[:, 2] < 1.03) & (np.abs(V[:, 0]) < 0.3) & (V[:, 2] > 0.85),
            -1,
            np.where(
                V[:, 2] < 0.69,
                -1,
                np.where((V[:, 2] > 1.0) & (V[:, 2] < ztop(V) - 0.012) & (np.abs(V[:, 0]) < 0.104), -1, 0.1),
            ),
        )
    )
    C.face()
    C.hair(hair_texture("#97a3cc", "#e9eefb", "#9fd0ff", line="#8591c0", stop=0.5, tipstart=0.7))
    H = []
    bh = back_hair(17, 3, 68, w=2.75, wave=0.75, wl=1.1, seed=3, tipcurl=2.5, lenvar=0.12)
    H += bh
    BG = [
        (-0.3, 8.8, 0.75, -1.7, 1.15, -0.45),
        (-1.9, 8.8, -1.35, 0.3, 1.45, -0.45),
        (1.7, 8.8, 2.1, 0.6, 1.45, 0.45),
        (-3.3, 8.4, -3.7, 0.2, 1.6, -0.6),
        (3.3, 8.4, 4.2, 0.1, 1.6, 0.6),
        (-4.9, 7.6, -6.0, -1.5, 1.6, -0.6),
        (4.9, 7.6, 6.15, -1.9, 1.6, 0.6),
        (0.7, 9.2, -0.5, 1.5, 0.8, 0.2),
        (-3.0, 8.9, -2.5, 1.6, 0.9, -0.4),
        (3.1, 8.9, 3.1, 1.9, 0.9, 0.5),
        (-6.0, 6.6, -6.9, -3.6, 1.4, -0.2),
        (6.0, 6.6, 7.0, -4.2, 1.4, 0.2),
    ]
    bg = [bang(*b, s=i + 40) for i, b in enumerate(BG)] + [ahoge()]
    C.add([rigid(m, "Head") for m in bg])
    SL = []
    for sd in (1, -1):
        SL.append(
            side_lock(sd, 62, 1.4, [(8.1, 4.6, -10), (8.8, 6.4, -18), (8.6, 8.8, -27), (7.4, 9.4, -36)], s=61 + sd)
        )
        SL.append(
            side_lock(
                sd, 74, 1.7, [(8.9, 2.6, -11), (10.2, 4.6, -20), (10.4, 8.0, -31), (9.2, 9.0, -44)], 1.7, s=71 + sd
            )
        )
        SL.append(
            side_lock(
                sd,
                90,
                1.9,
                [(9.6, -1.0, -11), (11.4, -5.6, -20), (12.8, -8.2, -32), (12.8, -8.8, -46), (12.0, -8.6, -58)],
                1.75,
                s=81 + sd,
            )
        )
        SL.append(side_lock(sd, 66, 0.55, [(8.5, 4.4, -9), (9.9, 6.0, -16), (10.6, 6.8, -23)], 1.75, s=91 + sd, n=20))
    ch = []
    for i, th in enumerate((110, 145, 180, 215, 250)):
        ch.append(("HairB%d" % i, "Head", np.array([hw(*env(th, z, LONG)) for z in (-7, -19, -32, -46, -62)])))
    hs = [
        (
            "HairS%d" % i,
            "Head",
            np.array(
                [hw(sd * x, f, z) for x, f, z in ((8.0, 3.8, -4), (9.2, 4.8, -14), (9.6, 7.4, -25), (8.6, 8.8, -38))]
            ),
        )
        for i, sd in enumerate((1, -1))
    ]
    C.chains += ch + hs
    for m in H:
        m.W = chain_weights(m.V, ch, start_soft=0.03)
    for m in SL:
        m.W = chain_weights(m.V, hs + ch, start_soft=0.03, lat=3)
    C.add(H, SL)
    p = hw(*PT(52, 5.4, 2.35))
    ax = norm(np.array([0.8, -0.62, 0.25]))
    o = [
        star(p, 0.03, "gold", ax, 4, 0.3, 0.2, elong=1.3),
        facet(p + ax * 0.006, 0.0095, "gem", ax, elong=1.3),
        star(p + np.array([0.004, 0.03, -0.026]), 0.016, "gold", ax, 4, 0.3, 0.2),
        star(p + np.array([-0.012, -0.012, -0.04]), 0.012, "gold", ax, 4, 0.3, 0.2),
    ]
    C.add([rigid(m, "Head") for m in o])
    p = hw(*PT(-118, 4.6, 2.6))
    ax = norm(np.array([-0.88, 0.47, 0.12]))
    C.add([rigid(m, "Head") for m in bow(p, 0.058, "rib", ax, tails=2.0, gem="gem")])
    return C


if __name__ == "__main__":
    import time

    t = time.time()
    C = build()
    print("build", time.time() - t)
    C.bake()
    C.shot(OUT + "/lyra_full.png")
    C.shot(OUT + "/lyra_mid.png", (-20, 25), W=900, H=1000, target=(0, 0, 1.18), fov=7.2, dist=6)
    C.dump()
    print(time.time() - t, C.tris(), len(C.ms))
