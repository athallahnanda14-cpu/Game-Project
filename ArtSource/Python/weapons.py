"""Weapon meshes in socket space: X = cutting edge side, Y = blade direction, Z = flat normal. Origin at the grip centre."""

from cloth import *


def prism(outline, th, mat, bevel=0.0, tag="weapon"):
    """blade from outline [(y, xL, xR)] with diamond section: centre ridge thickness th(y)"""
    O = np.asarray(outline, float)
    n = len(O)
    V = []
    F = []
    for y, a, b, t in O:
        V += [(a, y, 0), ((a + b) / 2, y, t), (b, y, 0), ((a + b) / 2, y, -t)]
    for i in range(n - 1):
        for j in range(4):
            k = (j + 1) % 4
            p, q, r, s = (i * 4 + j, i * 4 + k, i * 4 + 4 + k, i * 4 + 4 + j)
            F += [(p, q, r), (p, r, s)]
    V = np.array(V)
    F = np.array(F)
    T = V[F]
    nrm = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])
    c = T.mean(1)
    fl = nrm[:, 2] * np.sign(c[:, 2] + 1e-09) < 0
    F[fl] = F[fl][:, ::-1]
    T = V[F]
    nrm = norm(np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]) + 1e-12)
    y0, y1 = (O[0, 0], O[-1, 0])
    uv = np.stack([0.5 + T[..., 0].ravel() * 6, (T[..., 1].ravel() - y0) / (y1 - y0)], 1)
    return Mesh(T.reshape(-1, 3), np.arange(len(F) * 3).reshape(-1, 3), mat, uv, np.repeat(nrm, 3, 0), tag=tag, ol=0.6)


def rod(y0, y1, r, mat, n=12, prof=None):
    ys = np.linspace(y0, y1, 9) if prof is None else np.array([p[0] for p in prof])
    rs = np.full(9, r) if prof is None else np.array([p[1] for p in prof])
    P = np.stack([0 * ys, ys, 0 * ys], 1)
    return sweep(P, ellprof(1, 1, n), mat, up=(0, 0, 1), scale=np.stack([rs, rs], 1), uvs=10, ol=0.6)


def curve(pts, r, mat, taper=(1, 1, 0.2), n=16, flat=0.6):
    P = spline(np.array(pts, float), n)
    s = np.interp(np.linspace(0, 1, n), np.linspace(0, 1, len(taper)), taper)
    return sweep(P, ellprof(r, r * flat, 8), mat, up=(0, 0, 1), scale=np.stack([s, s], 1), ol=0.6)


def sword(blade="blade", edge="gold", grip="grip", gem="gem", L=0.82, w=0.026, style=0):
    ms = [
        prism(
            [
                (0.105, -w * 0.75, w * 0.75, 0.0062),
                (0.16, -w, w, 0.006),
                (L * 0.55, -w * 0.86, w * 0.86, 0.005),
                (L * 0.86, -w * 0.8, w * 0.8, 0.0042),
                (L + 0.1, 0, 0, 0.0004),
            ],
            0,
            blade,
        ),
        prism(
            [(0.1, -w * 0.34, w * 0.34, 0.0078), (L * 0.3, -w * 0.26, w * 0.26, 0.0072), (L * 0.52, 0, 0, 0.0052)],
            0,
            edge,
        ),
        rod(-0.095, 0.07, 0.0125, grip),
        ell_mesh((0, -0.112, 0), (0.018, 0.02, 0.016), edge),
        facet((0, 0.092, 0.015), 0.016, gem, (0, 0, 1), up=(0, 1, 0), elong=1.4),
        facet((0, 0.092, -0.015), 0.016, gem, (0, 0, -1), up=(0, 1, 0), elong=1.4),
    ]
    for s in (1, -1):
        ms += [
            curve(
                [(0, 0.08, 0), (s * 0.045, 0.085, 0), (s * 0.088, 0.108, 0), (s * 0.108, 0.15, 0)],
                0.014,
                edge,
                (1.1, 1, 0.8, 0.12),
            ),
            curve([(s * 0.012, 0.1, 0), (s * 0.034, 0.128, 0), (s * 0.03, 0.175, 0)], 0.009, edge, (1, 0.8, 0.1)),
        ]
    return ms


def greatsword(blade="blade", edge="gold", grip="grip", gem="gem", L=1.2, w=0.062):
    ms = [
        prism(
            [
                (0.17, -w * 0.55, w * 0.55, 0.012),
                (0.24, -w * 1.05, w * 1.05, 0.012),
                (0.32, -w * 0.82, w * 0.82, 0.0115),
                (L * 0.8, -w * 1.0, w * 1.0, 0.0095),
                (L * 0.93, -w * 1.12, w * 1.12, 0.0085),
                (L + 0.14, 0, 0, 0.0008),
            ],
            0,
            blade,
        ),
        prism(
            [
                (0.17, -w * 0.3, w * 0.3, 0.015),
                (0.36, -w * 0.34, w * 0.34, 0.0142),
                (L * 0.82, -w * 0.22, w * 0.22, 0.0118),
                (L * 0.96, 0, 0, 0.0088),
            ],
            0,
            edge,
        ),
        rod(-0.24, 0.13, 0.015, grip),
        ell_mesh((0, -0.262, 0), (0.026, 0.03, 0.022), edge),
        facet((0, 0.165, 0.02), 0.03, gem, (0, 0, 1), up=(0, 1, 0), elong=1.3),
        facet((0, 0.165, -0.02), 0.03, gem, (0, 0, -1), up=(0, 1, 0), elong=1.3),
    ]
    for s in (1, -1):
        ms += [
            curve(
                [(0, 0.145, 0), (s * 0.07, 0.135, 0), (s * 0.14, 0.165, 0), (s * 0.165, 0.245, 0)],
                0.022,
                edge,
                (1.1, 1, 0.8, 0.1),
            ),
            curve([(s * 0.02, 0.17, 0), (s * 0.07, 0.2, 0), (s * 0.085, 0.29, 0)], 0.015, edge, (1, 0.8, 0.1)),
        ]
    return ms


def spear(blade="blade", edge="gold", grip="grip", gem="gem", L=1.0):
    ms = [
        rod(-0.85, 0.78, 0.0115, grip),
        prism(
            [
                (0.8, -0.012, 0.012, 0.008),
                (0.86, -0.036, 0.036, 0.0085),
                (0.92, -0.026, 0.026, 0.008),
                (1.16, 0, 0, 0.0006),
            ],
            0,
            blade,
        ),
        rod(0.74, 0.82, 0.02, edge, prof=[(0.7, 0.013), (0.73, 0.021), (0.77, 0.017), (0.81, 0.024), (0.84, 0.012)]),
        rod(
            -0.9, -0.8, 0.02, edge, prof=[(-0.93, 0.002), (-0.88, 0.016), (-0.84, 0.012), (-0.8, 0.016), (-0.78, 0.012)]
        ),
        facet((0, 0.825, 0.018), 0.014, gem, (0, 0, 1), up=(0, 1, 0), elong=1.4),
        facet((0, 0.825, -0.018), 0.014, gem, (0, 0, -1), up=(0, 1, 0), elong=1.4),
    ]
    for s in (1, -1):
        ms += [
            curve(
                [(0, 0.8, 0), (s * 0.055, 0.8, 0), (s * 0.085, 0.86, 0), (s * 0.06, 0.95, 0)],
                0.011,
                edge,
                (1, 1, 0.7, 0.1),
            )
        ]
    for y in (-0.3, 0.25):
        ms.append(rod(y - 0.02, y + 0.02, 0.015, edge))
    return ms


def scythe(blade="blade", edge="gold", grip="grip", gem="gem"):
    ms = [
        rod(-0.8, 0.86, 0.0125, grip),
        rod(0.8, 0.95, 0.02, edge, prof=[(0.78, 0.014), (0.82, 0.024), (0.88, 0.018), (0.93, 0.026), (0.98, 0.003)]),
        rod(-0.9, -0.8, 0.02, edge, prof=[(-0.9, 0.002), (-0.85, 0.017), (-0.8, 0.012), (-0.77, 0.015)]),
    ]
    t = np.linspace(0, 1, 26)
    cx = 0.015 + t * 0.62
    cy = 0.895 + 0.16 * np.sin(t * 2.0) - 0.34 * t**2.2
    wd = 0.072 * (1 - t**1.7) + 0.001
    d = np.stack([np.gradient(cx), np.gradient(cy)], 1)
    d /= np.linalg.norm(d, axis=1)[:, None]
    nx = np.stack([-d[:, 1], d[:, 0]], 1)
    V = []
    F = []
    for i in range(26):
        a = np.array([cx[i], cy[i]]) + nx[i] * wd[i] * 0.45
        b = np.array([cx[i], cy[i]]) - nx[i] * wd[i] * 0.75
        m = np.array([cx[i], cy[i]]) + nx[i] * wd[i] * 0.18
        V += [(*a, 0.004 * (1 - t[i])), (*m, 0.009 * (1 - t[i] * 0.9)), (*b, 0), (*m, -0.009 * (1 - t[i] * 0.9))]
    for i in range(25):
        for j in range(4):
            k = (j + 1) % 4
            p, q, r, s = (i * 4 + j, i * 4 + k, i * 4 + 4 + k, i * 4 + 4 + j)
            F += [(p, q, r), (p, r, s)]
    V = np.array(V)
    F = np.array(F)
    T = V[F]
    n = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])
    fl = n[:, 2] * np.sign(T.mean(1)[:, 2] + 1e-09) < 0
    F[fl] = F[fl][:, ::-1]
    T = V[F]
    n = norm(np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]) + 1e-12)
    ms.append(
        Mesh(
            T.reshape(-1, 3),
            np.arange(len(F) * 3).reshape(-1, 3),
            blade,
            np.stack([T[..., 0].ravel(), T[..., 1].ravel()], 1),
            np.repeat(n, 3, 0),
            ol=0.6,
        )
    )
    ms += [
        facet((0, 0.9, 0.024), 0.024, gem, (0, 0, 1), up=(0, 1, 0), elong=1.3),
        facet((0, 0.9, -0.024), 0.024, gem, (0, 0, -1), up=(0, 1, 0), elong=1.3),
        curve([(0, 0.9, 0), (-0.06, 0.93, 0), (-0.13, 0.9, 0), (-0.17, 0.82, 0)], 0.016, edge, (1, 1, 0.7, 0.05)),
        curve([(0, 0.94, 0), (-0.03, 1.0, 0), (-0.02, 1.08, 0)], 0.012, edge, (1, 0.7, 0.05)),
    ]
    return ms


def page_art(ink="#2b3f78", accent="#c9a24a", glow=None, seed=3):
    """bitmap untuk dua halaman terbuka: lingkaran sihir di kiri, baris tulisan di kanan"""
    from paint import Cv

    r = np.random.default_rng(seed)
    W, H = (1024, 768)
    out = []
    for layer in (0, 1) if glow else (0,):
        c = Cv(W, H, "#000000" if layer else "#fbf3de")
        I = glow if layer else ink
        A = glow if layer else accent
        if not layer:
            for k in range(24):
                c.rect(0.5 - 0.055 * (1 - k / 24), 0, 0.5 + 0.055 * (1 - k / 24), 1, "#8c7452", 0.018)
            for u0 in (0.035, 0.535):
                [
                    c.poly(
                        [
                            (u0 + d, 0.05 + d * 1.33),
                            (u0 + 0.43 - d, 0.05 + d * 1.33),
                            (u0 + 0.43 - d, 0.95 - d * 1.33),
                            (u0 + d, 0.95 - d * 1.33),
                        ],
                        accent,
                        a,
                        w=w,
                    )
                    for d, w, a in ((0, 0.007, 0.9), (0.012, 0.0025, 0.8))
                ]
        u, v = (0.25, 0.53)
        for q, w in ((0.262, 0.006), (0.236, 0.0025), (0.152, 0.0035), (0.058, 0.0035)):
            c.dot(u, v, q, I, 0.9, w=w)
        for k in range(24):
            t = k * np.pi / 12
            c.poly(
                [
                    (u + np.cos(t) * 0.239 * 0.75, v + np.sin(t) * 0.239),
                    (u + np.cos(t) * 0.257 * 0.75, v + np.sin(t) * 0.257),
                ],
                I,
                0.9,
                w=0.004,
                close=False,
            )
        for k in range(2):
            c.poly(
                [
                    (
                        u + np.cos(k * np.pi + np.pi / 2 + j * 2.0944) * 0.234 * 0.75,
                        v + np.sin(k * np.pi + np.pi / 2 + j * 2.0944) * 0.234,
                    )
                    for j in range(3)
                ],
                I,
                0.85,
                w=0.0045,
            )
        c.star(u, v, 0.14, A, 0.95, n=8, inner=0.42)
        c.star(u, v, 0.052, I if layer else "#fbf3de", 1, n=4, inner=0.35)
        for k in range(6):
            t = k * np.pi / 3 + np.pi / 6
            c.star(u + np.cos(t) * 0.194 * 0.75, v + np.sin(t) * 0.194, 0.022, A, 0.95)
        if not layer:
            c.star(0.592, 0.845, 0.045, accent, 1, n=4, inner=0.34)
            for i in range(11):
                y = 0.858 - i * 0.066
                x = 0.632 if i < 2 else 0.572
                end = 0.925 if i % 4 != 3 else 0.8
                while x < end - 0.02:
                    q = min(float(r.uniform(0.018, 0.06)), end - x)
                    c.poly(
                        [(x, y), (x + q * 0.35, y + 0.006), (x + q * 0.7, y - 0.005), (x + q, y + 0.002)],
                        ink,
                        0.8,
                        w=0.0105,
                        close=False,
                        curve=True,
                    )
                    x += q + 0.012
            c.star(0.75, 0.105, 0.026, accent, 1)
            [c.star(0.75 + d, 0.105, 0.014, accent, 1) for d in (-0.05, 0.05)]
        out.append(c.np())
    return out if glow else out[0]


def tome(cover="grip", edge="gold", page="page", gem="gem", side="pagesside", ribbon_="ribbon"):
    """floating spell book, centred on origin, opens towards +Z"""
    ms = []
    w, h = (0.122, 0.088)

    def flat(T, mat, uv=None):
        n = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])
        n = norm(n + 1e-14)
        return Mesh(T.reshape(-1, 3), np.arange(len(T) * 3).reshape(-1, 3), mat, uv, np.repeat(n, 3, 0), ol=0.6)

    def box(x0, x1, y0, y1, z0, z1, mat):
        V = np.array([(X, Y, Z) for X in (x0, x1) for Y in (y0, y1) for Z in (z0, z1)])
        F = np.array(
            [
                (0, 1, 3),
                (0, 3, 2),
                (4, 6, 7),
                (4, 7, 5),
                (0, 4, 5),
                (0, 5, 1),
                (2, 3, 7),
                (2, 7, 6),
                (0, 2, 6),
                (0, 6, 4),
                (1, 5, 7),
                (1, 7, 3),
            ]
        )
        T = V[F]
        n = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])
        fl = ((T.mean(1) - V.mean(0)) * n).sum(1) < 0
        F[fl] = F[fl][:, ::-1]
        return flat(V[F], mat)

    u = np.linspace(0, 1, 18)
    top = 0.003 + 0.0175 * u**0.42 * (1 - 0.52 * u)
    bot = np.full(18, -0.0075)
    X = u * w
    sl = np.gradient(top, X)
    for s in (1, -1):
        a = 0.24 * s
        c, sn = (np.cos(a), np.sin(a))
        R = np.array([[c, 0, sn], [0, 1, 0], [-sn, 0, c]])
        L = []
        V = np.array([(s * X[i], y, top[i]) for i in range(18) for y in (-h, h)])
        N = norm(np.array([(-s * sl[i], 0, 1) for i in range(18) for _ in (0, 1)]))
        UV = np.array([(0.5 + s * 0.5 * u[i], q) for i in range(18) for q in (0, 1)])
        F = np.array([f for i in range(17) for f in ((i * 2, i * 2 + 2, i * 2 + 3), (i * 2, i * 2 + 3, i * 2 + 1))])
        L.append(Mesh(V, F if s > 0 else F[:, ::-1].copy(), page, UV, N, ol=0.6))
        T = []
        for y in (-h, h):
            for i in range(17):
                q = [
                    (s * X[i], y, bot[i]),
                    (s * X[i + 1], y, bot[i + 1]),
                    (s * X[i + 1], y, top[i + 1]),
                    (s * X[i], y, top[i]),
                ]
                q = q if (y < 0) == (s > 0) else q[::-1]
                T += [(q[0], q[1], q[2]), (q[0], q[2], q[3])]
        q = [(s * w, -h, -0.0075), (s * w, h, -0.0075), (s * w, h, top[-1]), (s * w, -h, top[-1])]
        q = q if s > 0 else q[::-1]
        T += [(q[0], q[1], q[2]), (q[0], q[2], q[3])]
        L.append(flat(np.array(T, float), side))
        x = lambda p, q: sorted((s * p, s * q))
        L.append(box(*x(0, 0.132), -0.097, 0.097, -0.014, -0.008, cover))
        for y in (-1, 1):
            L.append(box(*x(0.106, 0.1345), *sorted((y * 0.073, y * 0.0995)), -0.0155, -0.0066, edge))
        L += [
            box(*x(0.128, 0.1335), -0.074, 0.074, -0.0148, -0.0072, edge),
            box(*x(0.03, 0.034), -0.0975, 0.0975, -0.015, -0.0074, edge),
        ]
        for m in L:
            m.V = m.V @ R.T
            m.N = m.N @ R.T
            ms.append(m)
    ms += [
        rod(
            -0.0985,
            0.0985,
            0.0085,
            edge,
            prof=[
                (-0.1, 0.002),
                (-0.0965, 0.0095),
                (-0.08, 0.0085),
                (0, 0.008),
                (0.08, 0.0085),
                (0.0965, 0.0095),
                (0.1, 0.002),
            ],
        )
    ]
    ms[-1].V = ms[-1].V + [0, 0, -0.012]
    ms.append(
        sweep(
            spline(
                np.array(
                    [
                        (0.012, 0.06, 0.0165),
                        (0.016, -0.03, 0.017),
                        (0.02, -0.094, 0.0145),
                        (0.026, -0.128, -0.004),
                        (0.022, -0.156, -0.02),
                    ]
                ),
                22,
            ),
            ellprof(0.0062, 0.001, 8),
            ribbon_,
            up=(0, 0, 1),
            ol=0.5,
        )
    )
    ms.append(facet((0, 0, -0.0225), 0.02, gem, (0, 0, -1), up=(0, 1, 0), elong=1.4))
    return ms


WM = dict(
    blade=mat("metal", "#cfe0f7", rim=0.9),
    grip=mat("cloth", "#2a2f55", spec=0.5),
    page=mat("cloth", "#fdf6e2"),
    gold=mat("metal", "#f3c566", rim=0.8),
    gem=mat("gem", "#3f9bff"),
)
