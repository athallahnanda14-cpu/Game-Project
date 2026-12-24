"""Armoured enemies on the shared skeleton: Husk (common), and Vharos the Eclipse Knight (boss)."""

from extras import *


def armor_tex(base, dark, trimc, glow, seed=1, cracks=16, gold=True):
    c = Cv(1024, 1024, base)
    c.grad([(0, dark), (0.45, base), (1, base)])
    r = np.random.RandomState(seed)
    for i in range(260):
        u, v = r.rand(2)
        q = 0.01 + 0.05 * r.rand()
        a = r.rand() * 3.14
        c.poly(
            [(u, v), (u + np.cos(a) * q, v + np.sin(a) * q)],
            "#ffffff" if r.rand() < 0.4 else "#000000",
            0.05 + 0.12 * r.rand(),
            w=0.0015 + 0.002 * r.rand(),
            close=False,
        )
    for u in (0.0, 0.25, 0.5, 0.75):
        c.vline(u + 0.125, 0.006, dark, a=0.8)
        c.vline(u + 0.131, 0.003, "#ffffff", a=0.18)
    for v in (0.22, 0.48, 0.74):
        c.hline(v, 0.01, dark, 0.8)
        c.hline(v - 0.008, 0.004, "#ffffff", 0.16)
    if gold:
        for u in (0.0, 0.5):
            c.scroll(u + 0.25, 0.6, 0.055, trimc, w=0.007)
            c.scroll(u + 0.25, 0.6, 0.055, trimc, w=0.007, flip=-1)
            c.star(u + 0.25, 0.86, 0.05, trimc)
    im = c.np().copy()
    e = Cv(1024, 1024, "#000000")
    for i in range(cracks):
        u, v = r.rand(2)
        pts = [(u, v)]
        a = r.rand() * 6.28
        for k in range(6):
            a += (r.rand() - 0.5) * 1.5
            q = 0.018 + 0.03 * r.rand()
            u += np.cos(a) * q
            v += np.sin(a) * q
            pts.append((u, v))
        e.poly(pts, glow, 0.35, w=0.018, close=False)
        e.poly(pts, glow, 1, w=0.007, close=False)
        e.poly(pts, "#ffffff", 0.9, w=0.0025, close=False)
    g = e.np()
    m = g[..., :3].max(2, keepdims=True) / 255.0
    im[..., :3] = np.clip(im[..., :3] * (1 - m * 0.9) + g[..., :3] * 0.95, 0, 255)
    return (im, g)


def cloth_tex(a, b, tr):
    c = Cv(1024, 1024, a)
    c.grad([(0, b), (0.6, a), (1, a)])
    c.hline(0.16, 0.02, tr, 0.8)
    c.hline(0.2, 0.006, tr, 0.8)
    r = np.random.RandomState(4)
    for i in range(24):
        u = r.rand()
        c.poly([(u, 0.5 * r.rand()), (u + 0.01, 0.5 + 0.5 * r.rand())], "#000000", 0.25, w=0.004, close=False)
    im = c.np().copy()
    H, W = im.shape[:2]
    x = np.arange(W) / W
    edge = 0.05 + 0.05 * np.abs(np.sin(x * 40 + np.sin(x * 97) * 2)) + 0.07 * np.maximum(np.sin(x * 23 + 1), 0) ** 6
    v = 1 - np.arange(H)[:, None] / H
    im[..., 3] = np.where(v < edge[None], 0, 255)
    return im


def build(name="Husk", boss=False):
    C = Char(name, bust=0.85, hip=1.0, skin="#5a5560")
    B, F = (C.B, C.F)
    C.emis = {}
    if boss:
        T, E = armor_tex("#2a2430", "#0f0c14", "#d8a245", "#ff5a2a", 5, 12)
        mt = "#e0aa4c"
        cl, clb = ("#5c1220", "#23060c")
        gem = "#ff6a2a"
    else:
        T, E = armor_tex("#4a5262", "#1f2430", "#8d7a55", "#b46bff", 3, 16, False)
        mt = "#8f7d5a"
        cl, clb = ("#3a3050", "#191426")
        gem = "#b46bff"
    s_ = dict(s1=(0.58, 0.56, 0.72), s2=(0.36, 0.35, 0.5))
    C.mat("plate", "cloth", "#ffffff", tex=T, spec=1.6, rim=1.0, **s_)
    C.mats["plate"]["etex"] = E
    C.mat("trimm", "metal", mt)
    C.mat("under", "cloth", "#1c1a22", spec=0.6, **s_)
    C.mat("cloth", "cloth", "#ffffff", tex=cloth_tex(cl, clb, mt), **s_)
    C.mat("gem", "gem", gem)
    C.mat("glow", "flat", "#ffd9a0" if boss else "#e9c8ff", emis=2.0)
    C.mats["glow"]["glow"] = gem
    C.gold = "trimm"
    M, bd = F.shell(
        0.004,
        (-0.6, -0.19, 0.06),
        (0.6, 0.19, 1.47),
        [lambda V: 1.455 - V[:, 2], lambda V: 0.5 - np.abs(V[:, 0]), lambda V: V[:, 2] - 0.1],
        "under",
        9000,
        sig=0.8,
    )
    C.add(skin(M))
    p = Prims()
    p.ell((0, 0.006, 1.255), (0.172, 0.128, 0.165), k=0)
    p.ell((0, 0.008, 1.075), (0.118, 0.098, 0.115), k=0.05)
    p.cone((-0.09, 0.012, 1.355), (0.09, 0.012, 1.355), 0.07, 0.07, k=0.05, mir=0)
    p.box((0, -0.118, 1.24), (0.012, 0.03, 0.1), rd=0.01, k=0.045)
    fn = p.ev
    V, Fc = region(fn, (-0.21, -0.19, 0.96), (0.21, 0.18, 1.46), 0.006)
    V, Fc = simplify(V, Fc, 9000)
    th = theta(V)
    top = lambda V: 1.405 + 0.03 * np.maximum(-np.cos(theta(V)), 0) - 0.03 * np.maximum(np.cos(theta(V)), 0) - V[:, 2]
    hole = (
        lambda V: np.linalg.norm(
            np.stack([np.abs(V[:, 0]) - 0.175, (V[:, 1] - 0.012) * 0.95, (V[:, 2] - 1.335) * 0.85], 1), axis=1
        )
        - 0.083
    )
    bot = lambda V: V[:, 2] - (1.0 + 0.02 * np.cos(theta(V) * 2))
    neck = lambda V: np.linalg.norm(np.stack([V[:, 0], V[:, 1] - 0.012], 1), axis=1) - 0.073
    bds = []
    for m in (top, hole, bot):
        V, Fc, _, e = clip(V, Fc, m(V))
        bds.append([(V[c].copy(), cl_) for c, cl_ in chains(e)])
    M = fix_seam(Mesh(V, Fc, "plate", cyl_uv(V, 0.98, 1.42), grad(fn, V, 0.003)))
    C.add(skin(solidify(M, 0.006)))
    for b in bds:
        for P, c_ in b:
            if len(P) > 6:
                Q = smooth_line(resample(P, 60, c_), 4, c_)
                C.add(
                    skin(sweep(Q, ellprof(0.0052, 0.0075, 7), "trimm", up=grad(fn, Q, 0.003), closed=c_, uvs=8, ol=0.6))
                )
    y = -0.158
    C.add(
        [
            rigid(m, "UpperChest")
            for m in (
                facet((0, y, 1.275), 0.026 if boss else 0.018, "gem", elong=1.4),
                torus((0, y + 0.004, 1.275), 0.031 if boss else 0.022, 0.006, "trimm", sy=1.4),
            )
        ]
    )
    M, bd = band(
        F,
        0.014,
        1.405,
        lambda V: 1.478 - 0.02 * np.cos(theta(V)),
        "plate",
        0.004,
        sig=1.2,
        masks=[lambda V: 0.085 - np.abs(V[:, 0])],
    )
    C.add(M)
    C.add(trim(bd[1], 0.004, 0.004, "trimm", B, off=0.014))
    hc = np.array([0, 0.002, 1.605])
    h = Prims()
    h.ell(hc, (0.098, 0.122, 0.132), k=0)
    h.cone(hc + [0, -0.05, -0.02], hc + [0, -0.085, -0.095], 0.07, 0.03, k=0.05, mir=0)
    h.box(hc + [0, -0.112, -0.012], (0.005, 0.016, 0.062), rd=0.005, k=0.028)
    h.ell(hc + [0, -0.15, -0.006], (0.072, 0.05, 0.0135), k=0.008, op=1)
    hf = h.ev
    V, Fc = region(hf, (-0.13, -0.2, 1.44), (0.13, 0.16, 1.78), 0.0042)
    V, Fc = simplify(V, Fc, 9000)
    V, Fc, _, e = clip(V, Fc, V[:, 2] - (1.488 + np.maximum(V[:, 1] + 0.02, 0) * 0.3))
    M = Mesh(
        V,
        Fc,
        "plate",
        np.stack([0.5 + np.arctan2(V[:, 0], -V[:, 1]) / 6.283, (V[:, 2] - 1.45) / 0.32], 1),
        grad(hf, V, 0.002),
    )
    C.add(rigid(fix_seam(M), "Head"))
    for P, c_ in [(V[c], cl_) for c, cl_ in chains(e)]:
        if len(P) > 8:
            Q = smooth_line(resample(P, 50, c_), 3, c_)
            C.add(rigid(sweep(Q, ellprof(0.005, 0.006, 6), "trimm", up=grad(hf, Q, 0.003), closed=c_, ol=0.6), "Head"))
    ey = ell_mesh(hc + [0, -0.103, -0.006], (0.066, 0.012, 0.0095), "glow", nu=20, nv=8)
    C.add(rigid(ey, "Head"))
    q = np.linspace(0, 1, 16)
    cr = np.stack([0 * q, hc[1] - 0.118 + 0.24 * q, hc[2] + 0.055 + 0.098 * np.sin(q * np.pi * 0.86 + 0.12)], 1)
    C.add(
        rigid(
            sweep(
                cr,
                ellprof(0.012, 0.006, 8),
                "trimm",
                up=(0, 0, 1),
                scale=np.stack([0.5 + np.sin(q * np.pi), 0.6 + 0.4 * np.sin(q * np.pi)], 1),
            ),
            "Head",
        )
    )

    def horn(P, r, m="trimm"):
        return rigid(
            sweep(
                spline(np.array(P, float), 20),
                ellprof(r, r, 9),
                m,
                up=(0, -1, 0),
                scale=np.repeat((1 - np.linspace(0, 1, 20) ** 1.5 * 0.97)[:, None], 2, 1),
            ),
            "Head",
        )

    for sg in (1, -1):
        if boss:
            C.add(
                horn(
                    [
                        (sg * 0.07, -0.02, 1.665),
                        (sg * 0.135, -0.02, 1.7),
                        (sg * 0.175, -0.035, 1.775),
                        (sg * 0.165, -0.075, 1.87),
                        (sg * 0.12, -0.115, 1.93),
                    ],
                    0.024,
                ),
                horn([(sg * 0.05, -0.07, 1.69), (sg * 0.075, -0.095, 1.735), (sg * 0.08, -0.115, 1.79)], 0.012),
                horn([(sg * 0.085, 0.02, 1.6), (sg * 0.13, 0.03, 1.6), (sg * 0.16, 0.045, 1.63)], 0.014),
            )
        else:
            C.add(horn([(sg * 0.08, 0.0, 1.64), (sg * 0.125, 0.015, 1.665), (sg * 0.15, 0.05, 1.72)], 0.014))
    Pd = pauldron(
        "plate",
        "trimm",
        "gem" if boss else None,
        3,
        r=0.092 if boss else 0.08,
        sharp=0.28 if boss else 0.16,
        span=112,
        grow=0.22 if boss else 0.1,
    )
    if boss:
        for k in range(3):
            s0 = norm(np.cross(ARM, (0, 1, 0)))
            up = -s0 if (-s0)[2] > 0 else s0
            b0 = SH + ARM * (0.0 + 0.045 * k) + up * 0.085
            Pd.append(
                sweep(
                    spline(np.array([b0, b0 + up * 0.05 + ARM * 0.01, b0 + up * (0.1 - 0.015 * k) + ARM * 0.05]), 10),
                    ellprof(0.016 - 0.003 * k, 0.012 - 0.002 * k, 8),
                    "trimm",
                    up=(0, 1, 0),
                    scale=np.repeat((1 - np.linspace(0, 1, 10) ** 1.3 * 0.97)[:, None], 2, 1),
                )
            )
            Pd[-1].W = {"Shoulder.L": np.full(len(Pd[-1].V), 0.5), "UpperArm.L": np.full(len(Pd[-1].V), 0.5)}
    C.add(Pd, mir(Pd))
    ms = []
    pr = [
        ([(0.38, 0.046, 0), (0.42, 0.052, 0), (0.7, 0.05, 0), (0.86, 0.044, 0), (0.88, 0.04, 0)], "plate"),
        (
            [(1.1, 0.046, 0), (1.14, 0.056, 0), (1.4, 0.052, 0), (1.8, 0.041, 0), (2.02, 0.046, 0), (2.03, 0.04, 0)],
            "plate",
        ),
        ([(1.08, 0.046, 0), (1.09, 0.06, 0), (1.14, 0.061, 0), (1.15, 0.05, 0)], "trimm"),
        ([(2.0, 0.042, 0), (2.01, 0.0495, 0), (2.05, 0.0495, 0), (2.06, 0.042, 0)], "trimm"),
        ([(0.36, 0.044, 0), (0.37, 0.055, 0), (0.41, 0.055, 0), (0.42, 0.046, 0)], "trimm"),
    ]
    for q_, m in pr:
        ms.append(skin(sleeve(q_, m, 1, 26)))
    ms.append(rigid(ell_mesh(EL + [0.012, 0.018, 0.006], (0.044, 0.04, 0.044), "plate"), "LowerArm.L"))
    hk = WR + HANDX * 0.045 - HANDZ * 0.016
    ms.append(rigid(ell_mesh(hk, (0.05, 0.04, 0.016), "plate", R=np.stack([HANDX, HANDY, HANDZ], 1)), "Hand.L"))
    C.add(ms, mir(ms))
    M, bd = band(F, 0.02, 1.01, 1.05, "under", 0.005, sig=3)
    C.add(M)
    [C.add(trim(b, 0.0045, 0.004, "trimm", B, off=0.022)) for b in bd[:2]]
    y0 = -F.radius(0, 1.03).item() + 0.01 - 0.03
    C.add(
        [
            rigid(m, "Spine")
            for m in (star((0, y0, 1.03), 0.036, "trimm", pts=8, inner=0.6), facet((0, y0 - 0.005, 1.03), 0.014, "gem"))
        ]
    )
    n = 7
    for lay in range(2):
        for k in range(n):
            cen = (k + 0.5 * lay) / n * 360 - 180
            f_ = abs(cen)
            if f_ > 128:
                continue
            L_ = (0.17 if lay else 0.24) * (1.25 if boss else 1)
            P = skirt(
                F,
                1.018,
                [(0, 36), (0.08, 26), (L_, 14)],
                "plate",
                0.022 + lay * 0.01,
                folds=0,
                amp=0,
                span=(cen - 27, cen + 27),
                nu=11,
                nv=7,
                margin=0.024 + lay * 0.01,
            )
            G = P.G
            q_ = np.linspace(-1, 1, 11)
            G[-1] += np.array([0, 0, 0.032]) * (np.abs(q_) ** 1.5)[:, None]
            P.V = G.reshape(-1, 3)
            P.N = vnormals(P.V, P.F)
            sd = "L" if np.sin(np.radians(cen)) > 0 else "R"
            fw = lambda V: {
                "Hips": 1 - np.clip((1.0 - V[:, 2]) / 0.22, 0, 1) * 0.55,
                "UpperLeg." + sd: np.clip((1.0 - V[:, 2]) / 0.22, 0, 1) * 0.55,
            }
            P.W = fw(P.V)
            Q = solidify(P, 0.004)
            T_ = rimtrim(P, "trimm", 0.003, 0.0045)
            T_.W = fw(T_.V)
            C.add(Q, T_)
    O = skirt(
        F,
        1.012,
        [(0, 30), (0.1, 20), (0.5 if not boss else 0.62, 9)],
        "cloth",
        0.014,
        folds=8,
        amp=0.016,
        span=(26, 334),
        nu=90,
        nv=16,
        margin=0.02,
        seed=4,
    )
    ch = skirt_rig(O, 6, 4, "Coat", ths=(38, 90, 145, 215, 270, 322))
    C.chains += ch
    O.W = chain_weights(O.V, ch, start_soft=0.02)
    L = lining(O, "cloth")
    L.W = O.W
    C.add(O, L)
    f1 = skirt(
        F,
        1.012,
        [(0, 24), (0.1, 14), (0.46, 5)],
        "cloth",
        0.016,
        folds=0,
        amp=0,
        span=(-17, 17),
        nu=12,
        nv=12,
        margin=0.022,
    )
    c1 = skirt_rig(f1, 1, 4, "Panel", ths=(0,))
    C.chains += c1
    f1.W = chain_weights(f1.V, c1, start_soft=0.02)
    L = lining(f1, "cloth")
    L.W = f1.W
    C.add(f1, L)

    def leg(rows, m, bone):
        P = np.array([[x, y_, z] for x, y_, z, r in rows])
        r = np.array([q[3] for q in rows])
        a = np.arange(24) / 24 * 2 * np.pi
        G = P[:, None] + np.stack([np.sin(a), -np.cos(a), 0 * a], 1)[None] * r[:, None, None] * [1, 1.06, 1]
        M = loft(G, m, True)
        ci = np.repeat(P, 25, 0)

    ms = []
    for rows, m, bone in (
        (
            [
                (0.08, 0.004, 0.8, 0.083),
                (0.08, 0.0, 0.72, 0.08),
                (0.0775, -0.003, 0.6, 0.064),
                (0.077, -0.004, 0.585, 0.056),
            ],
            "plate",
            "UpperLeg.L",
        ),
        (
            [
                (0.075, -0.004, 0.455, 0.058),
                (0.0748, 0.008, 0.42, 0.06),
                (0.0745, 0.012, 0.34, 0.056),
                (0.0725, 0.02, 0.22, 0.042),
                (0.0712, 0.024, 0.155, 0.043),
                (0.0712, 0.024, 0.148, 0.036),
            ],
            "plate",
            "LowerLeg.L",
        ),
        (
            [
                (0.075, -0.004, 0.462, 0.055),
                (0.075, -0.004, 0.46, 0.0635),
                (0.075, -0.004, 0.44, 0.0635),
                (0.075, -0.004, 0.438, 0.056),
            ],
            "trimm",
            "LowerLeg.L",
        ),
    ):
        P = np.array([r[:3] for r in rows])
        rr = np.array([r[3] for r in rows])
        a = np.arange(24) / 24 * 2 * np.pi
        G = P[:, None] + np.stack([np.sin(a), -np.cos(a), 0 * a], 1)[None] * rr[:, None, None] * np.array([1, 1.06, 1])
        M = loft(G, m, True)
        ci = np.repeat(P, 25, 0)
        if ((M.V - ci) * M.N).sum() < 0:
            M.F = M.F[:, ::-1].copy()
            M.N = -M.N
        ms.append(rigid(M, bone))
    kn = [
        ell_mesh((0.0748, -0.05, 0.512), (0.04, 0.024, 0.048), "plate"),
        star((0.0748, -0.074, 0.512), 0.034, "trimm", pts=4, inner=0.45, elong=1.3),
    ]
    kn = [rigid(m, "LowerLeg.L") for m in kn]
    C.add(ms, mir(ms), kn, mir(kn))
    C.add(boots(C, 0.2, "plate", "under", loose=0.012, trim_mat=None))
    Cp = cape(
        F,
        1.402,
        0.92 if boss else 0.55,
        "cloth",
        (92, 268),
        off=0.05,
        folds=6,
        amp=0.026,
        nu=80,
        nv=24,
        sh=1.25 if boss else 1.1,
    )
    ch = cape_rig(Cp, 5, 5)
    C.chains += ch
    Cp.W = chain_weights(Cp.V, ch, start_soft=0.04)
    L = lining(Cp, "cloth")
    L.W = Cp.W
    C.add(Cp, L)
    if boss:
        FR = fur(
            push_out(
                B,
                np.array(
                    [(np.sin(a) * 0.15, 0.03 + -np.cos(a) * 0.08, 1.415) for a in np.radians(np.linspace(80, 280, 40))]
                ),
                0.02,
            ),
            norm(np.array([(np.sin(a), -np.cos(a), 0.8) for a in np.radians(np.linspace(80, 280, 40))])),
            0.05,
            "cloth2",
            n=34,
            seed=2,
            L=1.7,
            closed=False,
        )
        C.mat("cloth2", "cloth", "#2a1016", **s_)
        FR.W = body_weights(FR.V, True)
        C.add(FR)
    (
        C.body(hide=lambda V: np.where(np.abs(V[:, 0]) < 0.474, -1, 0.1) if True else None, body_tris=200)
        if False
        else None
    )
    V, Fc = region(lambda P: B.full(P), (0.463, -0.12, 0.82), (0.7, 0.08, 1.12), 0.0019)
    V, Fc, _, _ = clip(V, Fc, V[:, 0] - 0.475)
    V, Fc = simplify(V, Fc, 4200)
    HM = Mesh(V, Fc, "under", None, grad(lambda P: B.full(P), V, 0.0006))
    HM.W = body_weights(V)
    HM.V = HM.V + HM.N * 0.0035
    C.add(HM, mir(HM))
    return C


def go(nm, boss):
    C = build(nm, boss)
    C.bake()
    C.shot(OUT + f"/{nm}_full.png", (15, 50, 180), W=560, H=1240, target=(0, 0, 0.95), fov=19.2)
    C.dump()
    print(nm, C.tris(), len(C.ms))


if __name__ == "__main__":
    go("Husk", False)
    go("Vharos", True)
