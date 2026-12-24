"""Freya Glacielle - frost captain. Ice blue / white / navy coat with fur."""

from extras import *

IC, NV, WH_, SV, DN = ("#a9d8f7", "#24406e", "#f8fbff", "#dbe6f6", "#152746")


def tex_coat():
    c = Cv(2048, 1024, NV)
    c.grad([(0, DN), (0.4, NV), (1, "#2d5088")])
    U = lambda d: 0.5 + d / 360
    c.poly([(U(-20), 1.05), (U(-13), 0.5), (U(-16), 0), (U(16), 0), (U(13), 0.5), (U(20), 1.05)], WH_)
    for s in (1, -1):
        c.poly([(U(s * 20), 1.05), (U(s * 13), 0.5), (U(s * 16), 0)], "#f0c869", w=0.011, close=False)
        for i in range(5):
            v = 0.1 + i * 0.165
            q = 14.5 + 3.0 * abs(v - 0.5)
            c.poly([(U(0), v), (U(s * q), v + 0.03)], "#f0c869", w=0.012, close=False)
            c.dot(U(s * (q - 1)), v + 0.03, 0.021, "#f0c869")
            c.dot(U(s * (q - 1)), v + 0.034, 0.012, "#fff2c0")
        for d, a in ((38, 1), (70, 0.9), (122, 0.9)):
            c.poly(
                [(U(s * d), 1), (U(s * d * 0.84), 0.5), (U(s * d * 0.96), 0)], IC, a, w=0.007, close=False, curve=True
            )
    return c.np()


def tex_tail():
    c = Cv(2048, 1024, NV)
    c.grad([(0, "#4d86c4"), (0.3, NV), (1, DN)])
    c.border(0.08, 0.095, "#f0c869", DN, "snow", 26, IC)
    c.hline(0.145, 0.006, IC)
    r = np.random.RandomState(3)
    for i in range(46):
        u, v, q = (r.rand(), 0.18 + 0.65 * r.rand() ** 1.5, 0.008 + 0.012 * r.rand())
        for k in range(3):
            t = k * np.pi / 3 + 0.3
            c.poly(
                [(u - np.cos(t) * q * 0.5, v - np.sin(t) * q), (u + np.cos(t) * q * 0.5, v + np.sin(t) * q)],
                "#e8f5ff",
                0.75,
                w=0.0024,
                close=False,
            )
    return c.np()


def tex_pleat():
    c = Cv(2048, 512, WH_)
    c.grad([(0, "#cfe3f8"), (0.6, WH_), (1, WH_)])
    c.hline(0.085, 0.04, NV)
    c.hline(0.145, 0.012, "#f0c869")
    for i in range(20):
        u = (i + 0.05) / 20
        c.rect(u, 0, u + 0.006, 1, "#7d93b8", 0.7)
        c.rect(u + 0.006, 0, u + 0.016, 1, "#7d93b8", 0.28)
    return c.np()


def tex_boot():
    c = Cv(1024, 1024, DN)
    c.grad([(0, "#0f1c34"), (1, "#223c68")])
    c.poly([(0.5 - 0.06, 1.0), (0.5, 0.4), (0.5 + 0.06, 1.0)], WH_)
    c.poly([(0.5 - 0.06, 1.0), (0.5, 0.4), (0.5 + 0.06, 1.0)], "#f0c869", w=0.008, close=False)
    c.star(0.5, 0.8, 0.04, "#f0c869", n=6, inner=0.4)
    c.vline(0, 0.02, IC)
    c.vline(1, 0.02, IC)
    return c.np()


def build():
    st = EyeStyle(lash=0.33, wing=0.6, **CALM)
    C = Char(
        "Freya",
        eye=st,
        bust=0.95,
        skin="#fff0ea",
        eyetex=eye_texture("#2b4f86", "#6fb2ea", "#e4fbff", "#16294c", "#0e1c36", "#ffffff", st=st),
        hair="#8fa6c4",
        lip="#f2909c",
    )
    B, F = (C.B, C.F)
    dk = dict(s1=(0.62, 0.62, 0.8), s2=(0.44, 0.45, 0.64))
    C.mat("coat", "cloth", "#ffffff", tex=tex_coat(), spec=0.6, **dk)
    C.mat("tail", "cloth", "#ffffff", tex=tex_tail(), **dk)
    C.mat("pleat", "cloth", "#ffffff", tex=tex_pleat(), s1=(0.7, 0.74, 0.88))
    C.mat("navy", "cloth", NV, **dk)
    C.mat("ice", "cloth", IC, s1=(0.68, 0.74, 0.9))
    C.mat("white", "cloth", WH_, s1=(0.7, 0.74, 0.88))
    C.mat("fur", "cloth", "#f4f8ff", s1=(0.76, 0.8, 0.92), s2=(0.6, 0.64, 0.82))
    C.mat("stock", "cloth", "#eef3fb", spec=0.5, s1=(0.72, 0.75, 0.88))
    C.mat("boot", "cloth", "#ffffff", tex=tex_boot(), spec=1.1, **dk)
    C.mat("sole", "cloth", "#0d172b", spec=0.6)
    C.mat("gem", "gem", "#7fd8ff")
    C.mat("glove", "cloth", "#f2f6fd", spec=0.5, s1=(0.7, 0.74, 0.88))
    zt = ztab([0, 14, 35, 60, 90, 180], [1.372, 1.376, 1.385, 1.392, 1.4, 1.405])
    M, bd = F.shell(
        0.005,
        (-0.2, -0.19, 0.78),
        (0.2, 0.19, 1.44),
        [
            lambda V: zt(V) - V[:, 2],
            lambda V: np.where(V[:, 2] > 1.13, 0.15 - (np.abs(V[:, 0]) * 0.9 + (V[:, 2] - 1.3) * 0.42), 0.1),
            lambda V: V[:, 2] - (0.838 + np.maximum(np.abs(V[:, 0]) - 0.02, 0) * 0.62),
        ],
        "coat",
        10000,
        sig=2.6,
        uv=lambda V: cyl_uv(V, 0.97, 1.39),
    )
    C.add(skin(M))
    C.add(trim(bd[1], 0.005, 0.003, "gold", B, off=0.005))
    M, bd = band(
        F,
        0.006,
        1.405,
        lambda V: 1.462 - 0.016 * np.cos(theta(V)),
        "white",
        0.003,
        sig=1.0,
        masks=[lambda V: 0.075 - np.abs(V[:, 0])],
    )
    C.add(M)
    C.add(trim(bd[1], 0.0022, 0.002, "gold", B, off=0.006))
    y = -0.052
    for k, (w, L_, m) in enumerate(((0.034, 0.105, "ice"), (0.026, 0.07, "white"))):
        R = ribbon(
            [
                (0, y - 0.004 - k * 0.004, 1.415),
                (0, y - 0.03 - k * 0.005, 1.39),
                (0, y - 0.046 - k * 0.006, 1.415 - L_ * 0.62),
                (0, y - 0.052 - k * 0.006, 1.415 - L_),
            ],
            [0.012, w * 0.8, w, w * 1.12],
            m,
            (0, -1, 0.3),
            n=14,
            notch=0.012,
        )
        C.add(rigid(R, "UpperChest"))
    C.add(
        [
            rigid(m, "UpperChest")
            for m in (
                facet((0, y - 0.02, 1.412), 0.0125, "gem", (0, -1, 0.3), elong=1.2),
                torus((0, y - 0.017, 1.412), 0.015, 0.003, "gold", (0, -1, 0.3), sy=1.2),
            )
        ]
    )
    a = np.radians(np.linspace(-180, 180, 100, endpoint=False))
    P = np.stack(
        [
            np.sin(a) * 0.112,
            0.018 - np.cos(a) * np.where(np.cos(a) > 0, 0.07, 0.066),
            1.392 - 0.075 * np.maximum(np.cos(a), 0) ** 2.2 + 0.012 * np.maximum(-np.cos(a), 0),
        ],
        1,
    )
    P = push_out(B, project(B.suit, P), 0.012)
    U = grad(B.suit, P, 0.003)
    fr_ = np.abs(np.degrees(a)) > 14
    Pf = P[fr_]
    Uf = U[fr_]
    k = np.argmax(np.abs(np.diff(np.degrees(a[fr_]))) > 5) + 1 if False else 0
    o = np.argsort(np.where(a[fr_] < 0, a[fr_] + 2 * np.pi, a[fr_]))
    FR = fur(Pf[o], Uf[o], 0.034, "fur", n=58, seed=4, L=1.5, closed=False)
    FR.W = body_weights(FR.V, True)
    C.add(FR)
    for sd in (1, -1):
        E = pauldron("navy", "gold", None, 1, r=0.056, sharp=0.02, span=80, grow=0.05)
        fr2 = []
        for i in range(17):
            ph = np.radians(-74 + i * 148 / 16)
            s_ = norm(np.cross(ARM, (0, 1, 0)))
            up = -s_ if (-s_)[2] > 0 else s_
            d = np.cos(ph) * up + np.sin(ph) * np.array([0, -1.0, 0])
            p = SH + ARM * 0.262 * 0.145 + up * 0.006 + d * 0.056
            fr2.append(
                sweep(
                    np.array(
                        [
                            p,
                            p + ARM * 0.012 + [0, 0, -0.004],
                            p + ARM * 0.02 + [0, 0, -0.022],
                            p + ARM * 0.022 + [0, 0, -0.04],
                        ]
                    ),
                    ellprof(0.0026, 0.0026, 5),
                    "gold",
                    up=(0, 1, 0),
                    ol=0.4,
                )
            )
        for m in fr2:
            m.W = {"Shoulder.L": np.full(len(m.V), 0.5), "UpperArm.L": np.full(len(m.V), 0.5)}
        S1 = sleeve(
            [
                (-0.02, 0.05, 0),
                (0.15, 0.0475, 0),
                (0.5, 0.0425, 0.001),
                (1.0, 0.0385, 0.001),
                (1.4, 0.038, 0.002),
                (1.72, 0.037, 0.002),
            ],
            "navy",
            1,
            30,
            folds=5,
            amp=0.02,
        )
        Cf = sleeve([(1.6, 0.0385, 0), (1.62, 0.044, 0.002), (1.86, 0.05, 0.003), (1.87, 0.048, 0.003)], "white", 1, 30)
        G1 = sleeve(
            [(1.6, 0.0425, 0.001), (1.61, 0.0452, 0.001), (1.65, 0.0458, 0.002), (1.66, 0.043, 0.002)], "gold", 1, 30
        )
        rg = sleeve([(1.86, 0.046, 0.003), (1.87, 0.046, 0.003)], "fur", 1, 40)
        ring = rg.V[:40]
        FC = fur(ring, norm(ring - ring.mean(0)), 0.018, "fur", n=22, seed=7, L=1.0)
        ms = E + fr2 + [skin(m) for m in (S1, Cf, G1, FC)]
        C.add(ms if sd > 0 else mir(ms))
    M, bd = band(F, 0.01, 1.02, 1.06, "white", 0.004, sig=2.8)
    C.add(M)
    [C.add(trim(b, 0.0026, 0.0026, "gold", B, off=0.011)) for b in bd[:2]]
    y0 = -F.radius(0, 1.04).item() + 0.01 - 0.015
    C.add(
        [
            rigid(m, "Spine")
            for m in (
                star((0, y0, 1.04), 0.026, "gold", pts=6, inner=0.55, h=0.16),
                facet((0, y0 - 0.005, 1.04), 0.011, "gem", sides=6),
            )
        ]
    )
    S = skirt(
        F,
        1.026,
        [(0, 46), (0.05, 34), (0.12, 23), (0.235, 18)],
        "pleat",
        0.006,
        folds=20,
        amp=0.012,
        style="pleat",
        nu=220,
        nv=10,
        power=0.6,
    )
    c1 = skirt_rig(S, 8, 2, "SkirtIn")
    C.chains += c1
    S.W = chain_weights(S.V, c1, start_soft=0.02)
    L = lining(S, "white", 0.0015)
    C.add(S, L)
    hem = lambda th: np.interp(
        np.degrees(np.abs((th + np.pi) % (2 * np.pi) - np.pi)),
        [0, 34, 70, 110, 150, 180],
        [0.62, 0.66, 0.8, 0.94, 1.0, 1.0],
    )
    O = skirt(
        F,
        1.034,
        [(0, 46), (0.06, 34), (0.2, 23), (0.45, 17), (0.78, 13)],
        "tail",
        0.012,
        folds=9,
        amp=0.024,
        hem=hem,
        span=(34, 326),
        nu=150,
        nv=28,
        jit=0.3,
        seed=6,
        margin=0.022,
        power=1.4,
        over=outer_of(S),
        gap=0.004,
    )
    ch = skirt_rig(O, 7, 5, "Coat", ths=(41, 82, 128, 180, 232, 278, 319))
    C.chains += ch
    O.W = chain_weights(O.V, ch, start_soft=0.02)
    L = lining(O, "ice")
    L.W = O.W
    T = rimtrim(O, "gold")
    T.W = chain_weights(T.V, ch, start_soft=0.02)
    C.add(O, L, T, shorts(C, "white"))
    M, bd = F.shell(
        0.002,
        (-0.2, -0.15, 0.4),
        (0.2, 0.15, 0.74),
        [
            lambda V: 0.69 + 0.008 * np.cos(np.arctan2(np.abs(V[:, 0]) - 0.076, -V[:, 1])) - V[:, 2],
            lambda V: V[:, 2] - 0.44,
        ],
        "stock",
        6000,
        sig=0,
    )
    C.add(skin(M))
    C.add(trim(bd[0], 0.0052, 0.0024, "navy", B, off=0.003))
    C.add(boots(C, 0.49, vfront=0.032))
    q = []
    for sd in (1, -1):
        q = [
            skin(m)
            for m in (
                star((0.0745, -0.0465, 0.482), 0.014, "gold", pts=6, inner=0.55),
                facet((0.0745, -0.0495, 0.482), 0.0055, "gem", sides=6),
            )
        ]
        C.add(q if sd > 0 else mir(q))
    C.body(
        hide=lambda V: np.where(
            (V[:, 2] < 1.36) & (V[:, 2] > 0.85) & (np.abs(V[:, 0]) < 0.13) | (V[:, 2] < 0.68),
            -1,
            np.where((np.abs(V[:, 0]) > 0.13) & (np.abs(V[:, 0]) < 0.455) & (V[:, 2] > 0.95), -1, 0.1),
        )
    )
    for m in C.ms:
        if m.tag == "hand":
            m.mat = "glove"
    C.face(brow_pts=((1.85, 1.12), (2.8, 1.55), (3.95, 1.7), (5.0, 1.42), (5.75, 0.85)), mouth=dict(smile=0.06, w=0.95))
    C.hair(
        hair_texture("#8ba3c8", "#dfeafa", "#8fd0fb", line="#7f97be", stop=0.45, tipstart=0.7),
        s1=(0.7, 0.74, 0.88),
        s2=(0.52, 0.56, 0.76),
    )
    G = [
        bang(*b, s=i + 20)
        for i, b in enumerate(
            [
                (-1.0, 8.8, 1.0, -1.7, 1.25, 0.3),
                (0.9, 8.8, 3.0, -0.2, 1.5, 0.8),
                (2.6, 8.6, 4.9, -0.6, 1.6, 0.9),
                (4.2, 8.0, 6.3, -2.6, 1.6, 0.8),
                (-2.4, 8.8, -1.9, 0.3, 1.4, -0.2),
                (-3.6, 8.4, -4.0, 0.0, 1.55, -0.6),
                (-4.9, 7.6, -6.2, -2.2, 1.6, -0.6),
                (0, 9.2, 1.9, 1.3, 0.8, 0.4),
                (-2.8, 9.0, -2.9, 1.6, 0.9, -0.3),
                (6.0, 6.4, 7.1, -5.0, 1.35, 0.3),
                (-6.0, 6.4, -7.1, -5.0, 1.35, -0.3),
            ]
        )
    ]
    tie = PT(180, 8.2, 2.0)
    for i, (az, z0) in enumerate(
        [(70, 2.5), (84, -1.5), (100, -4.2), (122, -6.6), (145, -8.2), (168, -8.8), (75, 8.2), (105, 9.6)]
    ):
        for sd in (1, -1):
            p0 = PT(sd * az, z0, 0.75)
            m_ = PT(sd * (az * 0.52 + 180 * 0.48), (z0 + 8.2) / 2 + 0.6, 1.35)
            G.append(
                lock(
                    [p0, m_, tie + [sd * 0.4, 0.3, 0]],
                    2.2,
                    n=12,
                    root=0.55,
                    peak=0.45,
                    tip=5,
                    seed=i + 50,
                    v1=0.35,
                    th=0.28,
                    tipw=0.35,
                )
            )
    for sd in (1, -1):
        G += [
            side_lock(
                sd, 62, 1.4, [(8.1, 4.4, -9), (8.3, 5.6, -15), (7.4, 6.4, -22)], s=31 + sd, n=22, wave=0.35, v1=0.8
            ),
            side_lock(sd, 72, 0.65, [(8.7, 3.4, -9), (9.3, 4.4, -15), (9.4, 4.8, -20)], 1.7, s=35 + sd, n=20, v1=0.7),
        ]
    LK, ln = tail_hair(tie, (0, -0.8, 0.58), 19, 78, 2.7, 5.4, out=10.5, seed=21, wave=1.3, wl=0.95, back=6, tipc=0)
    c = [tail_chain("HairT", ln, 7)]
    C.chains += c
    for m in LK:
        m.W = chain_weights(m.V, c, start_soft=0.03)
    C.add([rigid(m, "Head") for m in G], LK)
    p = hw(*tie + [0, -1.0, 0.8])
    headgear(
        C,
        bow(p, 0.07, "navy", (0, 0.75, 0.55), up=(0, -0.4, 1), tails=1.7, knot="gold", gem="gem")
        + [torus(p - np.array([0, 0.75, 0.55]) * 0.008, 0.026, 0.006, "gold", (0, 0.8, 0.58), 24, 8)],
    )
    O_ = []
    pc = hw(*PT(-50, 5.0, 2.3))
    ax = norm(pc - HC)
    up = np.array([0, 0, 1.0])
    u = norm(np.cross(up, ax))
    v = np.cross(ax, u)
    for k in range(6):
        t = k * np.pi / 3
        d = u * np.sin(t) + v * np.cos(t)
        s_ = np.cross(ax, d)
        O_.append(
            sweep(np.array([pc, pc + d * 0.014, pc + d * 0.027]), ellprof(0.0022, 0.0014, 6), "silver", up=ax, ol=0.4)
        )
        for q_ in (1, -1):
            O_.append(
                sweep(
                    np.array([pc + d * 0.015, pc + d * 0.019 + s_ * q_ * 0.004, pc + d * 0.023 + s_ * q_ * 0.008]),
                    ellprof(0.0015, 0.0012, 5),
                    "silver",
                    up=ax,
                    ol=0.3,
                )
            )
    O_.append(facet(pc + ax * 0.002, 0.0062, "gem", ax, sides=6))
    headgear(C, O_)
    return C


if __name__ == "__main__":
    finish(build(), "Freya")
