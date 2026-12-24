"""Golem, slime, eclipse eye, villagers and small props that use the character pipeline."""

from extras import *
import c_knight


def rock_noise(P, f, seed):
    r = np.random.RandomState(seed)
    o = np.zeros(len(P))
    for i in range(5):
        k = norm(r.randn(3)) * f * (1 + i * 0.55)
        o += np.sin(P @ k + r.rand() * 6.28) / (1 + i * 0.6)
    return o / 2.2


def rock(c, r, m, seed=0, R=None, sub=3, amp=0.16, facet_=0.55, f=6.0, uvs=1.0):
    """chunky boulder: subdivided icosphere pushed onto random planes"""
    import trimesh

    S = trimesh.creation.icosphere(subdivisions=sub)
    V = S.vertices.copy()
    F_ = S.faces.astype(np.int32)
    rg = np.random.RandomState(seed)
    pl = norm(rg.randn(14, 3))
    d = V @ pl.T
    lim = 0.72 + 0.22 * rg.rand(14)
    s = np.min(np.where(d > 0.05, lim / np.maximum(d, 0.001), 9), 1)
    V = V * (1 - facet_ + facet_ * np.minimum(s, 1.05))[:, None]
    V *= (1 + amp * 0.5 * rock_noise(V, f, seed + 1))[:, None]
    V = V * np.asarray(r)
    if R is not None:
        V = V @ np.asarray(R).T
    V = V + np.asarray(c)
    N = vnormals(V, F_)
    ax = np.abs(N).argmax(1)
    uv = np.where(ax[:, None] == 0, V[:, [1, 2]], np.where(ax[:, None] == 1, V[:, [0, 2]], V[:, [0, 1]])) * uvs * 1.6
    M = Mesh(V, F_, m, uv, N, tag="rock", ol=0.8)
    return M


def rock_tex(base="#7d8896", moss="#6f9a4a", glow=None, seed=2):
    N = 1024
    r = np.random.RandomState(seed)
    y, x = np.mgrid[0:N, 0:N] / N * 2 * np.pi
    h = np.zeros((N, N))
    for o in range(1, 7):
        for k in range(5):
            a, b = r.randint(-(2**o), 2**o + 1, 2)
            h += np.sin(a * x + b * y + r.rand() * 6.28) / 2 ** (o * 0.85)
    h = (h - h.min()) / (h.max() - h.min())
    c = np.array([int(base[i : i + 2], 16) for i in (1, 3, 5)], float)
    q = np.floor(h * 6) / 6 * 0.5 + h * 0.5
    im = c[None, None] * (0.62 + 0.62 * q)[..., None]
    g = np.abs(np.gradient(h)[0]) + np.abs(np.gradient(h)[1])
    im *= (1 - np.clip(g * 22, 0, 0.45))[..., None]
    cv = Cv(N, N, "#000000")
    e = None
    if glow:
        for i in range(12):
            u, v = r.rand(2)
            pts = [(u, v)]
            a = r.rand() * 6.28
            for k in range(5):
                a += (r.rand() - 0.5) * 1.6
                u += np.cos(a) * 0.05
                v += np.sin(a) * 0.05
                pts.append((u, v))
            cv.poly(pts, glow, 0.4, w=0.024, close=False)
            cv.poly(pts, glow, 1, w=0.01, close=False)
            cv.poly(pts, "#ffffff", 0.9, w=0.003, close=False)
        e = cv.np()
        m = e[..., :3].max(2, keepdims=True) / 255.0
        im = im * (1 - m * 0.9) + e[..., :3] * 0.95
    return (np.dstack([np.clip(im, 0, 255), np.full((N, N), 255)]).astype(np.uint8), e)


def golem():
    C = Char("Golem")
    C.ms = []
    T, E = rock_tex(glow="#58e6ff")
    s_ = dict(s1=(0.6, 0.6, 0.76), s2=(0.4, 0.41, 0.56))
    C.mat("rock", "cloth", "#ffffff", tex=T, spec=0.4, **s_)
    C.mats["rock"]["etex"] = E
    C.mat("moss", "cloth", "#7fae4e", spec=0.2, **s_)
    C.mat("gem", "gem", "#4fe0ff")
    C.mat("glow", "flat", "#d8fbff", emis=2.0)
    C.mats["glow"]["glow"] = "#4fe0ff"
    A = lambda M, b: C.add(rigid(M, b))
    mv = lambda n, r, c, sd: None
    A(rock((0, 0.02, 1.26), (0.3, 0.22, 0.24), "rock", 1, amp=0.2), "UpperChest")
    A(rock((0, 0.02, 1.02), (0.2, 0.16, 0.14), "rock", 2), "Spine")
    A(rock((0, 0.02, 0.9), (0.23, 0.17, 0.13), "rock", 3), "Hips")
    A(rock((0, -0.02, 1.545), (0.125, 0.13, 0.125), "rock", 4), "Head")
    A(rock((0, -0.075, 1.5), (0.1, 0.07, 0.05), "rock", 5), "Head")
    for sg in (1, -1):
        A(ell_mesh((sg * 0.048, -0.135, 1.565), (0.022, 0.012, 0.014), "glow", nu=12, nv=8), "Head")
    A(facet((0, -0.205, 1.25), 0.055, "gem", elong=1.3, h=0.7), "UpperChest")
    A(torus((0, -0.19, 1.25), 0.066, 0.014, "rock", sy=1.3), "UpperChest")
    for s_n, sg in (("L", 1), ("R", -1)):
        m = np.array([sg, 1, 1.0])
        Q = lambda c: np.asarray(c) * m
        for c, r, b, sd in (
            (SH + [0.03, 0, 0.04], (0.135, 0.13, 0.125), "UpperArm.", 11),
            (SH + ARM * 0.16, (0.085, 0.085, 0.11), "UpperArm.", 12),
            (EL + FA * 0.05, (0.1, 0.1, 0.1), "LowerArm.", 13),
            (EL + FA * 0.165, (0.135, 0.135, 0.15), "LowerArm.", 14),
            (WR + HANDX * 0.075, (0.115, 0.115, 0.115), "Hand.", 15),
            (HIP - [0, 0, 0.13], (0.12, 0.125, 0.21), "UpperLeg.", 16),
            (KN + [0, -0.01, 0.02], (0.085, 0.09, 0.085), "LowerLeg.", 17),
            ((0.082, 0.012, 0.28), (0.105, 0.11, 0.17), "LowerLeg.", 18),
            ((0.082, -0.03, 0.07), (0.115, 0.17, 0.075), "Foot.", 19),
        ):
            d = ARM if b == "UpperArm." else FA
            R = np.stack([np.cross((0, 1, 0), d), (0, 1, 0), d], 1) if "Arm" in b else np.eye(3)
            M = rock(c, r, "rock", sd, R=R)
            if sg < 0:
                M = M.mirror()
            A(M, b + s_n)
        for k in range(3):
            M = rock(
                SH + [0.02 + 0.04 * k, 0.03 - 0.04 * k, 0.135 - 0.03 * k],
                (0.055, 0.06, 0.035),
                "moss",
                30 + k,
                amp=0.3,
                sub=2,
            )
            M = M if sg > 0 else M.mirror()
            A(M, "UpperArm." + s_n)
    for k in range(6):
        a = k / 6 * 6.28
        A(
            rock(
                (0.15 * np.cos(a), 0.03 + 0.1 * np.sin(a), 1.455), (0.07, 0.07, 0.035), "moss", 40 + k, amp=0.3, sub=2
            ),
            "UpperChest",
        )
    A(rock((0, 0.02, 1.655), (0.085, 0.09, 0.035), "moss", 50, amp=0.3, sub=2), "Head")
    return C


def slime():
    """static mesh, about 1 m wide. squash and stretch is done in game"""
    nu, nv = (48, 26)
    a = np.arange(nu) / nu * 2 * np.pi
    t = np.linspace(0, 1, nv)
    z = np.interp(t, [0, 0.06, 0.2, 0.45, 0.7, 0.88, 0.96, 1], [0, 0.012, 0.1, 0.33, 0.55, 0.66, 0.715, 0.74])
    r = np.interp(t, [0, 0.06, 0.2, 0.45, 0.7, 0.88, 0.96, 1], [0.3, 0.44, 0.52, 0.49, 0.33, 0.14, 0.045, 0.0])
    from scipy.interpolate import PchipInterpolator as P_

    z = P_([0, 0.08, 0.22, 0.45, 0.7, 0.88, 0.96, 1], [0, 0.01, 0.1, 0.33, 0.55, 0.67, 0.725, 0.75])(t)
    r = P_([0, 0.08, 0.22, 0.45, 0.7, 0.88, 0.96, 1], [0.34, 0.46, 0.525, 0.49, 0.33, 0.12, 0.04, 0.0])(t)
    G = np.zeros((nv, nu, 3))
    for i in range(nv):
        w = 1 + 0.035 * np.cos(a * 6 + 1) * (1 - t[i]) ** 2
        G[i] = np.stack([np.sin(a) * r[i] * w, -np.cos(a) * r[i] * w, np.full(nu, z[i])], 1)
    B_ = loft(G[::-1], "slime", True)
    if (B_.V * [1, 1, 0.5] * B_.N).sum() < 0:
        B_.F = B_.F[:, ::-1].copy()
        B_.N = -B_.N
    ms = [B_]
    core = ell_mesh((0, 0, 0.27), (0.15, 0.15, 0.15), "core", nu=20, nv=14)
    ms.append(core)
    yf = lambda x, z_: -np.sqrt(max(np.interp(z_, z, r) ** 2 - x * x, 0)) - 0.006
    for sg in (1, -1):
        x, zz = (sg * 0.155, 0.34)
        n = norm((x, yf(x, zz), 0.12))
        R = np.stack([np.cross((0, 0, 1), n) * -1, n, np.cross(n, np.cross((0, 0, 1), n))], 1)
        R = np.stack([norm(np.cross(n, (0, 0, 1))), n, norm(np.cross(np.cross(n, (0, 0, 1)), n))], 1)
        ms += [
            ell_mesh((x, yf(x, zz), zz), (0.052, 0.014, 0.075), "dark", R=R, nu=18, nv=12),
            ell_mesh(
                np.array([x, yf(x, zz), zz]) + n * 0.012 + [sg * -0.014, 0, 0.03],
                (0.018, 0.006, 0.022),
                "white",
                R=R,
                nu=12,
                nv=8,
            ),
        ]
    q = np.linspace(-1, 1, 11)
    mp = np.array([[0.055 * k, yf(0.055 * k, 0.235 + 0.022 * k * k), 0.235 + 0.022 * k * k] for k in q])
    ms.append(sweep(mp, ellprof(0.0085, 0.0085, 6), "dark", up=(0, -1, 0)))
    for sg in (1, -1):
        ms.append(
            ell_mesh(
                (sg * 0.27, yf(sg * 0.27, 0.25) - 0.002, 0.25),
                (0.045, 0.012, 0.024),
                "blush",
                R=np.stack(
                    [
                        norm(np.cross(norm((sg * 0.27, yf(sg * 0.27, 0.25), 0)), (0, 0, 1))),
                        norm((sg * 0.27, yf(sg * 0.27, 0.25), 0)),
                        (0, 0, 1),
                    ],
                    1,
                ),
            )
        )
    return dict(
        name="Slime",
        ms=ms,
        mats=dict(
            slime=mat("gem", "#6fd0ff"),
            core=mat("flat", "#ffffff"),
            dark=mat("flat", "#1d2240"),
            white=mat("flat", "#ffffff"),
            blush=mat("flat", "#ff9db0"),
        ),
    )


def eye():
    ms = [ell_mesh((0, 0, 0), (0.3, 0.3, 0.3), "shell", nu=36, nv=24)]
    c = Cv(512, 512, "#ffe8c0")
    c.dot(0.5, 0.5, 0.46, "#ff7a2a")
    c.dot(0.5, 0.5, 0.36, "#c81e3c")
    [
        c.poly(
            [
                (0.5 + np.cos(t) * 0.12, 0.5 + np.sin(t) * 0.12),
                (0.5 + np.cos(t + 0.06) * 0.42, 0.5 + np.sin(t + 0.06) * 0.42),
            ],
            "#ffd36a",
            0.8,
            w=0.008,
            close=False,
        )
        for t in np.linspace(0, 6.28, 40)
    ]
    c.poly([(0.5, 0.5 + 0.3), (0.5 + 0.07, 0.5), (0.5, 0.5 - 0.3), (0.5 - 0.07, 0.5)], "#1a0510", curve=True)
    g = np.linspace(-1, 1, 25)
    X, Z = np.meshgrid(g, g[::-1])
    q = np.sqrt(np.maximum(1 - X**2 / 2, 0))
    X2, Z2 = (X * q * 0.2, Z * np.sqrt(np.maximum(1 - X**2 / 2, 0)) * 0.2)
    X2 = X * np.sqrt(1 - Z**2 / 2) * 0.2
    Z2 = Z * np.sqrt(1 - X**2 / 2) * 0.2
    Y = -np.sqrt(np.maximum(0.312**2 - X2**2 - Z2**2, 0))
    M = loft(np.stack([X2, Y, Z2], -1), "iris", False)
    M.UV = np.stack([0.5 + X2.ravel() / 0.42, 0.5 + Z2.ravel() / 0.42], 1)
    if M.N[:, 1].sum() > 0:
        M.F = M.F[:, ::-1].copy()
        M.N = -M.N
    ms.append(M)
    for sg in (1, -1):
        p = np.array(
            [
                [
                    np.sin(t) * 0.235,
                    -np.sqrt(max(0.318**2 - (np.sin(t) * 0.235) ** 2 - (0.215 * np.cos(t) * 0.9) ** 2, 0)),
                    sg * 0.215 * np.cos(t) * 0.9,
                ]
                for t in np.linspace(-1.5, 1.5, 24)
            ]
        )
        ms.append(
            sweep(
                p,
                ellprof(0.02, 0.028, 8),
                "metal",
                up=norm(p),
                scale=np.repeat((0.35 + 0.65 * np.cos(np.linspace(-1.4, 1.4, 24)))[:, None], 2, 1),
            )
        )
    for k in range(9):
        a = k / 9 * 6.283
        d = np.array([np.sin(a), 0.35, np.cos(a)])
        d = norm(d)
        ms.append(
            sweep(
                spline(np.array([d * 0.27, d * 0.42, d * (0.56 + 0.08 * (k % 2)) + [0, 0.1, 0]]), 10),
                ellprof(0.045, 0.045, 8),
                "metal",
                up=(0, -1, 0),
                scale=np.repeat((1 - np.linspace(0, 1, 10) ** 1.2 * 0.97)[:, None], 2, 1),
            )
        )
    ms.append(torus((0, 0, 0), 0.58, 0.018, "glow", (0.25, -1, 0.2), n=64))
    return dict(
        name="EclipseEye",
        ms=ms,
        mats=dict(
            shell=mat("cloth", "#2a1b33", spec=1.4, s1=(0.6, 0.55, 0.75)),
            iris=mat("flat", "#ffffff", tex=c.np()),
            metal=mat("metal", "#c79a55"),
            glow=mat("flat", "#ffb05a"),
        ),
    )


def wings():
    """glider wings attached between the shoulder blades (UpperChest local rest space)"""
    ms = []
    for sg in (1, -1):
        for i in range(9):
            a = np.radians(68 - i * 15.5)
            L = 1.05 - 0.055 * i
            b = np.array([sg * 0.05, 0.13, 1.27])
            d = np.array([sg * np.cos(a), 0.12, np.sin(a)])
            mid = b + d * L * 0.5 + [sg * 0.03, 0.03, 0.05]
            tip = b + d * L + np.array([sg * 0.02, 0.06, -0.1 - 0.02 * i])
            ln = spline(np.array([b, mid, tip]), 14)
            ms.append(
                ribbon(
                    ln,
                    [0.03, 0.075, 0.095, 0.08, 0.016],
                    "featherA" if i % 2 else "featherB",
                    np.array([0, -1, 0.15]),
                    n=16,
                    th=0.004,
                    tag="wing",
                )
            )
        P = np.array(
            [[sg * 0.04, 0.125, 1.24], [sg * 0.16, 0.13, 1.42], [sg * 0.36, 0.14, 1.62], [sg * 0.52, 0.16, 1.8]]
        )
        ms.append(
            sweep(
                spline(P, 20),
                ellprof(0.017, 0.013, 8),
                "gold",
                up=(0, -1, 0),
                scale=np.repeat((1 - np.linspace(0, 1, 20) ** 2 * 0.85)[:, None], 2, 1),
            )
        )
    ms += [
        star((0, 0.115, 1.27), 0.05, "gold", (0, 1, 0), elong=1.4),
        facet((0, 0.124, 1.27), 0.02, "gem", (0, 1, 0), elong=1.4),
    ]
    R = np.array([[-1, 0, 0], [0, 0, 1], [0, 1, 0]], float).T
    h = np.array([0, 0.115, 1.27])
    for m in ms:
        m.V = (m.V - h) @ R
        m.N = m.N @ R
    return dict(
        name="GliderWings",
        ms=ms,
        mats=dict(
            featherA=mat("cloth", "#eaf4ff"),
            featherB=mat("cloth", "#a9d2ff"),
            gold=mat("metal", "#f3c566"),
            gem=mat("gem", "#3f9bff"),
        ),
    )


def villager(name, dress, apron, hairc, eyec, style, trimc="#8a5a34", skinc="#ffe2d0"):
    st = EyeStyle(lash=0.28, wing=0.42, **SOFT if style != 1 else CALM)
    C = Char(name, eye=st, bust=0.9, skin=skinc, eyetex=eye_texture(*eyec, st=st), hair=hairc[0])
    B, F = (C.B, C.F)
    d2 = hairc

    def tx(base, dark, band_):
        c = Cv(1024, 512, base)
        c.grad([(0, dark), (0.5, base), (1, base)])
        c.hline(0.07, 0.03, band_)
        c.hline(0.13, 0.01, band_)
        [c.star((i + 0.5) / 16, 0.2, 0.025, band_, 0.9) for i in range(16)]
        return c.np()

    C.mat("dress", "cloth", "#ffffff", tex=tx(dress[0], dress[1], trimc))
    C.mat("bod", "cloth", dress[1])
    C.mat("white", "cloth", "#fbf7ee", s1=(0.74, 0.72, 0.78))
    C.mat("apron", "cloth", apron, s1=(0.74, 0.7, 0.76))
    C.mat("leather", "cloth", "#6e452b", spec=0.8)
    C.mat("boot", "cloth", "#5d3a26", spec=0.8)
    C.mat("sole", "cloth", "#33200f")
    zt = ztab([0, 15, 40, 70, 100, 180], [1.352, 1.36, 1.376, 1.385, 1.39, 1.395])
    M, bd = F.shell(
        0.005,
        (-0.2, -0.19, 0.92),
        (0.2, 0.19, 1.44),
        [
            lambda V: zt(V) - V[:, 2],
            lambda V: np.where(V[:, 2] > 1.13, 0.176 - (np.abs(V[:, 0]) * 0.9 + (V[:, 2] - 1.3) * 0.42), 0.1),
            lambda V: V[:, 2] - 0.96,
        ],
        "white",
        7000,
        sig=2.6,
    )
    C.add(skin(M))
    C.add(trim(bd[0], 0.0045, 0.003, "apron", B, off=0.005))
    z2 = ztab([0, 20, 45, 80, 180], [1.215, 1.235, 1.262, 1.225, 1.185])
    M, bd = F.shell(
        0.0095,
        (-0.2, -0.19, 0.92),
        (0.2, 0.19, 1.36),
        [lambda V: z2(V) - V[:, 2], not_arm(0.112), lambda V: V[:, 2] - 0.98],
        "bod",
        7000,
        sig=2.6,
    )
    C.add(skin(M))
    C.add(trim(bd[0], 0.004, 0.003, "leather", B, off=0.0095))
    for sg in (1, -1):
        C.add(
            skin(
                ribbon(
                    [
                        (sg * 0.058, -0.113, 1.213),
                        (sg * 0.061, -0.115, 1.238),
                        (sg * 0.064, -0.1085, 1.264),
                        (sg * 0.07, -0.0795, 1.32),
                        (sg * 0.078, -0.018, 1.392),
                        (sg * 0.076, 0.05, 1.396),
                        (sg * 0.072, 0.083, 1.352),
                        (sg * 0.066, 0.095, 1.29),
                        (sg * 0.06, 0.09, 1.2),
                    ],
                    0.011,
                    "bod",
                    np.array(
                        [
                            (0, -1, 0),
                            (0, -1, 0.1),
                            (0, -1, 0.3),
                            (0, -1, 0.5),
                            (0, -0.2, 1),
                            (0, 0.6, 0.8),
                            (0, 1, 0.5),
                            (0, 1, 0.3),
                            (0, 1, 0.1),
                        ]
                    ),
                    n=34,
                )
            )
        )
    for sd in (1, -1):
        S1 = sleeve(
            [
                (-0.02, 0.049, 0),
                (0.2, 0.052, 0.001),
                (0.6, 0.05, 0.003),
                (0.9, 0.048, 0.004),
                (1.05, 0.052, 0.006),
                (1.2, 0.044, 0.004),
                (1.24, 0.034, 0),
            ],
            "white",
            1,
            40,
            folds=7,
            amp=0.05,
        )
        G = sleeve([(1.2, 0.034, 0), (1.21, 0.04, 0), (1.27, 0.0395, 0), (1.28, 0.033, 0)], "apron", 1, 24)
        ms = [skin(S1), skin(G)]
        C.add(ms if sd > 0 else mir(ms))
    S = skirt(
        F,
        1.018,
        [(0, 44), (0.08, 30), (0.3, 18), (0.66, 12)],
        "dress",
        0.01,
        folds=11,
        amp=0.026,
        nu=150,
        nv=22,
        margin=0.02,
        jit=0.4,
        seed=3,
    )
    ch = skirt_rig(S, 8, 4, "Coat")
    C.chains += ch
    S.W = chain_weights(S.V, ch, start_soft=0.02)
    L = lining(S, "white")
    L.W = S.W
    C.add(S, L)
    A = skirt(
        F,
        1.02,
        [(0, 44), (0.08, 30), (0.3, 18), (0.5, 13)],
        "apron",
        0.014,
        folds=5,
        amp=0.012,
        span=(-46, 46),
        nu=40,
        nv=16,
        margin=0.024,
        over=outer_of(S),
        gap=0.006,
        hem=lambda th: 1 - 0.2 * np.abs(th / 0.8) ** 3,
    )
    A.W = chain_weights(A.V, ch, start_soft=0.02)
    L = lining(A, "apron")
    L.W = A.W
    C.add(A, L)
    M, bd = band(F, 0.0135, 1.004, 1.036, "leather", 0.004, sig=2.8)
    C.add(M)
    C.add(shorts(C, "white"))
    C.add(boots(C, 0.3, trim_mat=None))
    C.body(
        hide=lambda V: np.where(
            (V[:, 2] < 1.34) & (V[:, 2] > 0.6) & (np.abs(V[:, 0]) < 0.14),
            -1,
            np.where((np.abs(V[:, 0]) > 0.15) & (V[:, 2] > 1.19) & (V[:, 2] < 1.325) | (V[:, 2] < 0.24), -1, 0.1),
        )
    )
    C.face()
    C.hair(hair_texture(*hairc, line=hairc[0]), s1=(0.68, 0.6, 0.7), s2=(0.48, 0.42, 0.54))
    BG = [
        (-0.6, 8.8, 0.3, -0.8, 1.3, -0.4),
        (1.2, 8.8, 2.2, 0.2, 1.45, 0.5),
        (-2.2, 8.7, -2.3, 0.3, 1.45, -0.5),
        (3.0, 8.5, 4.2, -0.2, 1.6, 0.7),
        (-3.7, 8.3, -4.5, -0.3, 1.6, -0.7),
        (4.9, 7.6, 6.4, -2.8, 1.55, 0.6),
        (-5.0, 7.6, -6.4, -2.8, 1.55, -0.6),
        (6.0, 6.4, 7.1, -5.4, 1.35, 0.3),
        (-6.0, 6.4, -7.1, -5.4, 1.35, -0.3),
    ]
    G = [bang(*b, s=i + 20) for i, b in enumerate(BG)]
    if style == 0:
        tie = PT(180, -3.0, 2.2)
        G += [
            lock(
                [PT(sd * az, z0, 0.75), PT(sd * (az * 0.5 + 90), (z0 - 3) / 2, 1.3), tie],
                2.2,
                n=12,
                root=0.55,
                peak=0.45,
                tip=5,
                seed=i,
                v1=0.4,
                tipw=0.35,
            )
            for sd in (1, -1)
            for i, (az, z0) in enumerate(
                ((75, 3), (90, 7), (110, 9.6), (140, 10.8), (165, 11), (90, -2), (120, -6), (155, -8))
            )
        ]
        G += [
            lock(
                [
                    tie + [np.cos(a) * 1.2, -0.6, np.sin(a) * 1.2],
                    tie + [np.cos(a + 0.9) * 3.4, -2.2, np.sin(a + 0.9) * 3.4],
                    tie + [np.cos(a + 2.2) * 2.6, -4.2, np.sin(a + 2.2) * 2.6],
                    tie + [0, -4.4, 0],
                ],
                1.9,
                n=10,
                root=0.6,
                peak=0.5,
                tip=3,
                seed=int(a * 9),
                v0=0.3,
                v1=0.6,
                th=0.5,
            )
            for a in np.linspace(0, 6.28, 9)[:-1]
        ]
    elif style == 1:
        H = back_hair(15, 3, 30, w=2.8, wave=0.7, wl=1.2, seed=5)
        G += H
        G += [
            side_lock(sd, 68, 1.6, [(8.4, 3.6, -10), (9.2, 4.4, -18), (8.6, 5.6, -27)], 1.6, s=9 + sd, n=22)
            for sd in (1, -1)
        ]
    else:
        tie = PT(180, 7.6, 1.8)
        G += [
            lock(
                [PT(sd * az, z0, 0.75), PT(sd * (az * 0.52 + 86), (z0 + 7.6) / 2, 1.3), tie],
                2.2,
                n=12,
                root=0.55,
                peak=0.45,
                tip=5,
                seed=i,
                v1=0.35,
                tipw=0.35,
            )
            for sd in (1, -1)
            for i, (az, z0) in enumerate(
                ((70, 2.5), (84, -1.5), (100, -4.2), (122, -6.6), (145, -8.2), (168, -8.8), (75, 8.2), (105, 9.6))
            )
        ]
        LK, ln = tail_hair(tie, (0, -0.85, 0.4), 11, 40, 2.3, 4.0, out=7.5, seed=8, wave=0.8)
        c = [tail_chain("HairT", ln, 5)]
        C.chains += c
        for m in LK:
            m.W = chain_weights(m.V, c, start_soft=0.03)
        C.add(LK)
    C.add([rigid(m, "Head") for m in G])
    return C


VILL = [
    (
        "VillagerA",
        ("#b9653c", "#7d3a22"),
        "#fff3dc",
        ("#5a3420", "#8a5634", "#a8703f"),
        ("#4a2a14", "#9a5a2a", "#f0c080", "#2a160a", "#180c05", "#fff0d0"),
        0,
    ),
    (
        "VillagerB",
        ("#4f7d92", "#2f5468"),
        "#f4ead2",
        ("#2c2a38", "#4b4a62", "#6a6a88"),
        ("#26324a", "#5578a0", "#bfe0f0", "#141c2c", "#0c1220", "#f0fbff"),
        1,
    ),
    (
        "VillagerC",
        ("#7a9a4a", "#4d6a2c"),
        "#ffeccb",
        ("#a8602c", "#dc8c44", "#f0b060"),
        ("#2c5a2a", "#6aa04a", "#e0f0a0", "#16301a", "#0c1c0e", "#fcffe0"),
        2,
    ),
    (
        "VillagerD",
        ("#7a62a8", "#4c3a78"),
        "#efe8f6",
        ("#8d84ac", "#c3bade", "#e6def4"),
        ("#3c2a5e", "#8a6cc4", "#e4d0ff", "#1e1432", "#120c20", "#f8f0ff"),
        1,
    ),
    (
        "VillagerE",
        ("#59565e", "#37343c"),
        "#a8764a",
        ("#5c1a1c", "#96302a", "#c85a40"),
        ("#5a3a10", "#c08a2c", "#ffe08a", "#2c1c08", "#1a1004", "#fff6d0"),
        2,
    ),
    (
        "VillagerF",
        ("#5aa3c8", "#35708f"),
        "#fff6e4",
        ("#b98c3c", "#e8c468", "#fbe49c"),
        ("#1f5a6a", "#4aa8b8", "#c8f4f0", "#0f2e38", "#081c22", "#f0ffff"),
        0,
    ),
]


def dump_static(d):
    pickle.dump(d, open(f"{OUT}/pkl/{d['name']}.pkl", "wb"))


if __name__ == "__main__":
    import sys

    c_knight.go("Husk", False)
    c_knight.go("Vharos", True)
    C = golem()
    C.bake()
    C.shot(OUT + "/Golem_full.png", (20, 160), W=560, H=1000, target=(0, 0, 0.9), fov=18)
    C.dump()
    print("Golem", C.tris())
    for v in VILL:
        C = villager(*v)
        C.bake()
        C.shot(OUT + f"/{v[0]}_full.png", (15, 160), W=460, H=1080)
        C.dump()
        print(v[0], C.tris())
    S = [slime(), eye(), wings()]
    for d in S:
        ao_bake(d["ms"])
        dump_static(d)
    ims = [
        render(S[0]["ms"], S[0]["mats"], W=460, H=460, yaw=20, pitch=8, target=(0, 0, 0.36), dist=5, fov=14),
        render(S[1]["ms"], S[1]["mats"], W=460, H=460, yaw=25, target=(0, 0, 0), dist=5, fov=17),
        render(S[2]["ms"], S[2]["mats"], W=460, H=460, yaw=200, target=(0, 0.1, 1.4), dist=6, fov=24),
    ]
    save(OUT + "/misc.png", sheet(ims))
