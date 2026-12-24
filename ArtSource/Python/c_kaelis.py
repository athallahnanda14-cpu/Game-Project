"""Kaelis Ignirose - flame greatsword duelist. Black / crimson / gold."""

from extras import *

BK, RD, GD, DR = ("#1d1a24", "#c3203a", "#efb653", "#6e1024")


def tex_bod():
    c = Cv(2048, 1024, BK)
    c.grad([(0, "#15131b"), (0.5, "#25212e"), (1, "#1b1822")])
    U = lambda d: 0.5 + d / 360
    c.poly([(U(-20), 1.05), (U(-11), 0.55), (U(-15), 0.0), (U(15), 0.0), (U(11), 0.55), (U(20), 1.05)], RD)
    c.poly([(U(-20), 1.05), (U(-11), 0.55), (U(-15), 0.0)], GD, w=0.01, close=False)
    c.poly([(U(20), 1.05), (U(11), 0.55), (U(15), 0.0)], GD, w=0.01, close=False)
    for i in range(7):
        v = 0.1 + i * 0.115
        w = 9 + 2.5 * abs(v - 0.5)
        c.poly([(U(-w), v), (U(w), v + 0.075)], GD, w=0.007, close=False)
        c.poly([(U(w), v), (U(-w), v + 0.075)], GD, w=0.007, close=False)
        c.dot(U(-w), v, 0.009, GD)
        c.dot(U(w), v, 0.009, GD)
    for s in (1, -1):
        for d, a in ((30, 0.9), (44, 0.7), (62, 0.9), (100, 0.6), (130, 0.9)):
            c.poly(
                [(U(s * d), 1), (U(s * d * 0.86), 0.5), (U(s * d), 0)],
                RD if a > 0.8 else "#3a3446",
                a,
                w=0.007,
                close=False,
                curve=True,
            )
        c.scroll(U(s * 38), 0.72, 0.05, GD, w=0.006, flip=s)
        c.scroll(U(s * 38), 0.3, 0.04, GD, w=0.005, flip=-s)
    return c.np()


def tex_skirt():
    c = Cv(2048, 1024, BK)
    c.grad([(0, "#3a1420"), (0.45, BK), (1, "#17141c")])
    c.border(0.085, 0.12, GD, DR, "flame", 26, RD)
    c.hline(0.165, 0.007, RD)
    c.hline(0.182, 0.004, GD)
    for i in range(13):
        c.scroll((i + 0.5) / 13, 0.27, 0.045, GD, w=0.005, flip=1)
        c.scroll((i + 0.5) / 13, 0.27, 0.045, GD, w=0.005, flip=-1)
        c.poly([((i + 0.5) / 13 - 0.008, 0.25), ((i + 0.5) / 13, 0.4), ((i + 0.5) / 13 + 0.008, 0.25)], RD, curve=True)
    return c.np()


def tex_red():
    c = Cv(1024, 1024, RD)
    c.grad([(0, "#ff7a45"), (0.35, "#d92a3e"), (1, "#7c1128")])
    c.hline(0.03, 0.02, GD)
    for i in range(18):
        c.rect(i / 18, 0, i / 18 + 0.012, 1, "#5e0c20", 0.35)
    return c.np()


def tex_boot():
    c = Cv(1024, 1024, BK)
    c.grad([(0, "#121017"), (1, "#2a2533")])
    [
        c.poly(
            [(0.5 - 0.06 + 0.0 * i, 0.18 + i * 0.085), (0.5, 0.24 + i * 0.085), (0.5 + 0.06, 0.18 + i * 0.085)],
            GD,
            w=0.008,
            close=False,
        )
        for i in range(9)
    ]
    c.vline(0.25, 0.012, RD, 0.05, 1)
    c.vline(0.75, 0.012, RD, 0.05, 1)
    c.vline(0, 0.02, RD)
    c.vline(1, 0.02, RD)
    return c.np()


def build():
    st = EyeStyle(lash=0.36, wing=0.7, **SHARP)
    C = Char(
        "Kaelis",
        eye=st,
        bust=1.03,
        hip=1.02,
        skin="#ffe3d3",
        eyetex=eye_texture("#7a1420", "#e8642a", "#ffd76a", "#3c0a14", "#2a060c", "#fff3c0", st=st),
        hair="#8f1d33",
        lip="#f0606c",
    )
    B, F = (C.B, C.F)
    dk = dict(s1=(0.62, 0.55, 0.72), s2=(0.45, 0.4, 0.58))
    C.mat("bod", "cloth", "#ffffff", tex=tex_bod(), spec=0.8, **dk)
    C.mat("skirt", "cloth", "#ffffff", tex=tex_skirt(), **dk)
    C.mat("red", "cloth", "#ffffff", tex=tex_red(), s1=(0.7, 0.52, 0.62), s2=(0.5, 0.34, 0.46))
    C.mat("crim", "cloth", RD, s1=(0.7, 0.52, 0.62), s2=(0.5, 0.34, 0.46))
    C.mat("blk", "cloth", "#26222e", spec=0.7, **dk)
    C.mat("glove", "cloth", "#25202c", spec=1.0, **dk)
    C.mat("stock", "cloth", "#2b2430", spec=0.7, **dk)
    C.mat("boot", "cloth", "#ffffff", tex=tex_boot(), spec=1.0, **dk)
    C.mat("sole", "cloth", RD, spec=0.6)
    C.mat("gem", "gem", "#ff3b3b")
    C.mat("rose", "cloth", "#d8233f", s1=(0.62, 0.4, 0.52), s2=(0.42, 0.25, 0.38))
    C.mat("leaf", "cloth", "#2a2030")
    zt = ztab([0, 10, 28, 50, 78, 100, 135, 180], [1.232, 1.262, 1.3, 1.296, 1.258, 1.225, 1.15, 1.11])
    bodice(C, zt, "bod")
    a = np.radians(np.linspace(-178, 178, 220))
    z = np.interp(
        np.degrees(np.abs(a)), [0, 10, 28, 50, 78, 100, 135, 180], [1.232, 1.262, 1.3, 1.296, 1.258, 1.225, 1.15, 1.11]
    )
    r = F.radius(a, z, sig=2.2) + 0.004
    P = np.stack([np.sin(a) * r, 0.01 - np.cos(a) * r, z], 1)
    U = np.stack([np.sin(a), -np.cos(a), 0 * a], 1)
    M = ruffle(P, U, 0.02, "crim", 46, 0.0035, down=(0, 0, 1), flare=0.35)
    C.add(skin(solidify(M, 0.001)))
    M, bd = band(F, 0.004, 1.432, 1.452, "blk", 0.002, sig=0, masks=[lambda V: 0.07 - np.abs(V[:, 0])])
    C.add(M)
    [C.add(trim(b, 0.0017, 0.0016, "gold", B, off=0.004)) for b in bd[:2]]
    y = -0.0365
    C.add(
        [
            rigid(m, "Neck")
            for m in (
                facet((0, y, 1.43), 0.01, "gem", elong=1.35),
                torus((0, y + 0.002, 1.43), 0.0115, 0.0022, "gold", sy=1.35),
                facet((0, y, 1.405), 0.0055, "gem", elong=1.6),
            )
        ]
    )
    C.add(mir(pauldron("blk", "gold", "gem", 3, m2="crim")))
    M, bd = band(F, 0.0085, 1.03, 1.058, "crim", 0.004, sig=2.5)
    C.add(M)
    [C.add(trim(b, 0.0028, 0.0026, "gold", B, off=0.0095)) for b in bd[:2]]
    y0 = -F.radius(0, 1.045).item() + 0.01 - 0.013
    C.add([rigid(m, "Spine") for m in rose((0, y0 + 0.004, 1.045), 0.024, "rose", (0, -1, 0))])
    S = skirt(
        F,
        1.028,
        [(0, 58), (0.05, 44), (0.12, 28), (0.235, 20)],
        "red",
        0.006,
        folds=16,
        amp=0.013,
        nu=200,
        nv=10,
        power=0.7,
    )
    ch = skirt_rig(S, 8, 2, "SkirtIn")
    C.chains += ch
    S.W = chain_weights(S.V, ch, start_soft=0.02)
    C.add(S)
    L = lining(S, "crim", 0.0016)
    C.add(L)
    hem = lambda th: np.interp(
        np.degrees(np.abs((th + np.pi) % (2 * np.pi) - np.pi)),
        [0, 25, 60, 100, 140, 180],
        [0.4, 0.44, 0.56, 0.78, 0.95, 1.0],
    ) * (1 + 0.035 * np.cos(th * 22))
    O = skirt(
        F,
        1.034,
        [(0, 60), (0.06, 46), (0.18, 30), (0.4, 22), (0.7, 16)],
        "skirt",
        0.01,
        folds=13,
        amp=0.03,
        hem=hem,
        span=(20, 340),
        nu=190,
        nv=26,
        jit=0.4,
        seed=5,
        margin=0.022,
        power=1.2,
        over=outer_of(S),
        gap=0.004,
    )
    ch = skirt_rig(O, 7, 5, "Coat", ths=(30, 75, 125, 180, 235, 285, 330))
    C.chains += ch
    O.W = chain_weights(O.V, ch, start_soft=0.02)
    C.add(O)
    L = lining(O, "red")
    L.W = O.W
    C.add(L)
    T = rimtrim(O, "gold")
    T.W = chain_weights(T.V, ch, start_soft=0.02)
    C.add(T)
    C.add(shorts(C, "blk"))
    M, bd = F.shell(
        0.0022,
        (-0.2, -0.15, 0.36),
        (0.2, 0.15, 0.76),
        [
            lambda V: 0.725 + 0.012 * np.cos(np.arctan2(np.abs(V[:, 0]) - 0.076, -V[:, 1])) - V[:, 2],
            lambda V: V[:, 2] - 0.4,
        ],
        "stock",
        7000,
        sig=0,
    )
    C.add(skin(M))
    C.add(trim(bd[0], 0.0075, 0.0024, "crim", B, off=0.003))
    C.add(trim([(p - [0, 0, 0.01], c) for p, c in bd[0]], 0.0018, 0.0018, "gold", B, off=0.004))
    for sd in (1, -1):
        for x, yy in ((0.052, -1), (0.112, -1)):
            p = np.array([(x, -0.1, 0.86), (x, -0.09, 0.8), (x, -0.085, 0.728)])
            R = ribbon(p, 0.0052, "blk", (0, -1, 0), n=8, th=0.0012)
            R.V[:, 1] = (
                R.V[:, 1] * 0
                + np.array([-np.sqrt(max(0.074**2 - (x - 0.0755) ** 2, 1e-05)) - 0.004 + 0.0 * v[2] for v in R.V])
                + (R.V[:, 1] - np.interp(R.V[:, 2], [0.728, 0.8, 0.86], [-0.085, -0.09, -0.1]))
            )
            s_ = [skin(R)]
            C.add(s_ if sd > 0 else mir(s_))
    C.add(boots(C, 0.475, vfront=0.03))
    at = gloves(C, 0.62, "glove")
    C.gl = True
    backbow(C, "crim", 0.12, 1.05, 0.55)
    C.body(
        hide=hide_std(
            zt,
            0.71,
            extra=lambda V: np.where(
                (np.abs(V[:, 0]) > 0.13) & (V[:, 2] > 0.9) & (at(V) > 0.68) & (at(V) < 1.98), -1, 0.1
            ),
        )
    )
    for m in C.ms:
        if m.tag == "hand":
            m.mat = "glove"
    C.face(brow_pts=((1.85, 0.95), (2.8, 1.52), (3.95, 1.82), (5.0, 1.66), (5.8, 1.02)), mouth=dict(smile=0.16))
    C.hair(
        hair_texture("#6d0f28", "#d42a3f", "#ff9a4a", line="#5a0a20", stop=0.45, tipstart=0.72, light="#ffb0a0"),
        s1=(0.7, 0.5, 0.62),
        s2=(0.5, 0.32, 0.46),
    )
    G = []
    G += [
        bang(*b, s=i + 20)
        for i, b in enumerate(
            [
                (-0.2, 8.8, -0.9, -2.1, 1.15, 0.4),
                (1.4, 8.8, 1.2, 0.3, 1.35, 0.3),
                (-2.0, 8.7, -2.6, 0.2, 1.4, -0.4),
                (3.0, 8.5, 3.7, 0.1, 1.5, 0.7),
                (-3.5, 8.4, -4.5, -0.2, 1.5, -0.7),
                (4.7, 7.7, 6.1, -2.2, 1.55, 0.7),
                (-4.9, 7.6, -6.2, -2.0, 1.55, -0.7),
                (0.6, 9.2, 0.3, 1.2, 0.8, 0.2),
                (6.0, 6.6, 7.1, -5.0, 1.4, 0.3),
                (-6.0, 6.6, -7.1, -4.8, 1.4, -0.3),
                (2.4, 9.0, 2.3, 1.5, 0.8, 0.4),
                (-2.8, 9.0, -3.4, 1.6, 0.8, -0.5),
            ]
        )
    ]
    for sd in (1, -1):
        G.append(
            side_lock(
                sd, 62, 1.5, [(8.0, 4.4, -9), (7.9, 5.6, -15), (6.6, 6.4, -20)], s=31 + sd, n=22, wave=0.5, v1=0.75
            )
        )
        G.append(
            side_lock(sd, 72, 0.7, [(8.6, 3.4, -9), (9.2, 4.6, -15), (9.6, 4.6, -20)], 1.7, s=35 + sd, n=20, v1=0.75)
        )
    for sd in (1, -1):
        tie = PT(sd * 112, 6.2, 1.9)
        for i, (az, z0) in enumerate(
            [
                (78, 1.0),
                (92, -2.0),
                (110, -4.8),
                (132, -7.2),
                (155, -8.6),
                (174, -8.4),
                (100, 9.5),
                (130, 10.4),
                (155, 10.6),
                (175, 10.6),
                (172, 3.5),
                (150, 0.5),
            ]
        ):
            a = PT(sd * az, z0, 0.75)
            m_ = PT(sd * (az * 0.5 + 112 * 0.5), (z0 + 6.2) / 2, 1.35)
            G.append(
                lock(
                    [a, m_, tie + norm(tie * [1, 1, 0]) * -0.2],
                    2.0,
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
        L, ln = tail_hair(
            tie, (sd * 0.92, -0.3, 0.28), 15, 74, 2.5, 4.6, out=8.5, seed=11 + sd, wave=1.5, wl=1.0, back=5, tipc=3
        )
        c = [tail_chain("HairT%s" % ("L" if sd > 0 else "R"), ln, 6)]
        C.chains += c
        for m in L:
            m.W = chain_weights(m.V, c, start_soft=0.03)
        C.add(L)
        p = hw(*tie + norm((sd, -0.25, 0.3)) * 0.9)
        ax = norm((sd * 0.95, 0.3, 0.25))
        headgear(C, bow(p, 0.062, "blk", ax, tails=1.5, knot="gold") + rose(p + ax * 0.012, 0.021, "rose", ax, "leaf"))
    G.append(ahoge(-1, 0.5))
    C.add([rigid(m, "Head") for m in G])
    return C


if __name__ == "__main__":
    finish(build(), "Kaelis")
