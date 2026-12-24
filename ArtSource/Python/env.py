"""Environment models: trees, foliage, rocks, houses, ruins, props. Units metres, Z up. Vertex colour R=AO G=phase B=sway."""

from paths import ART
from extras import *
from c_misc import rock, rock_noise
from weapons import curve

ASSETS = {}


def reg(name, *lods, col="mesh", kind="prop"):
    ASSETS[name] = dict(lods=lods, col=col, kind=kind)


def buv(M, s=0.5):
    a = np.abs(M.N).argmax(1)
    V = M.V * s
    M.UV = np.where(a[:, None] == 0, V[:, [1, 2]], np.where(a[:, None] == 1, V[:, [0, 2]], V[:, [0, 1]]))
    return M


def flat(T, mat, s=0.5, uv=None):
    T = np.asarray(T, float).reshape(-1, 3, 3)
    n = norm(np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]) + 1e-15)
    M = Mesh(T.reshape(-1, 3), np.arange(len(T) * 3).reshape(-1, 3), mat, uv, np.repeat(n, 3, 0))
    return M if uv is not None else buv(M, s)


def quad(a, b, c, d, mat, s=0.5, uv=None):
    T = [[a, b, c], [a, c, d]]
    return flat(T, mat, s, None if uv is None else np.array([uv[0], uv[1], uv[2], uv[0], uv[2], uv[3]], float))


def box(c, h, mat, s=0.5, R=None, taper=0, skip=()):
    c, h = (np.asarray(c, float), np.asarray(h, float))
    k = 1 - taper
    P = np.array(
        [
            [x * h[0] * (k if z > 0 else 1), y * h[1] * (k if z > 0 else 1), z * h[2]]
            for x in (-1, 1)
            for y in (-1, 1)
            for z in (-1, 1)
        ]
    )
    F_ = {
        "-x": (0, 1, 3, 2),
        "+x": (4, 6, 7, 5),
        "-y": (0, 4, 5, 1),
        "+y": (2, 3, 7, 6),
        "-z": (0, 2, 6, 4),
        "+z": (1, 5, 7, 3),
    }
    T = []
    for k_, f in F_.items():
        if k_ not in skip:
            T += [[P[f[0]], P[f[1]], P[f[2]]], [P[f[0]], P[f[2]], P[f[3]]]]
    M = flat(T, mat, s)
    M.V = M.V + 0
    if R is not None:
        M.V = M.V @ np.asarray(R).T
        M.N = M.N @ np.asarray(R).T
    M.V = M.V + c
    return M


def beam(a, b, w, mat, s=1.0, up=(0, 0, 1)):
    a, b = (np.asarray(a, float), np.asarray(b, float))
    d = norm(b - a)
    u = np.asarray(up, float)
    if abs(d.dot(u)) > 0.95:
        u = np.array([1.0, 0, 0])
    x = norm(np.cross(d, u))
    y = np.cross(x, d)
    w = (w, w) if np.isscalar(w) else w
    M = box((0, 0, 0), (w[0], w[1], np.linalg.norm(b - a) / 2), mat, s, np.stack([x, y, d], 1))
    M.V += (a + b) / 2
    return M


def lathe(prof, mat, n=20, s=0.5, c=(0, 0, 0), smooth=True, flute=0, fl=0.0):
    pr = np.asarray(prof, float)
    a = np.arange(n) / n * 2 * np.pi
    r = pr[:, :1] * (1 - fl * (np.abs(np.sin(a * flute / 2)) if flute else 0))
    G = np.stack([np.cos(a) * r, np.sin(a) * r, np.repeat(pr[:, 1:], n, 1)], -1) + np.asarray(c)
    M = loft(G, mat, True)
    ci = np.repeat(np.stack([0 * pr[:, 0], 0 * pr[:, 0], pr[:, 1]], 1), n + 1, 0) + np.asarray(c)
    if ((M.V - ci) * M.N).sum() < 0:
        M.F = M.F[:, ::-1].copy()
        M.N = -M.N
    L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(pr, axis=0), axis=1))]
    R0 = pr[:, 0].max()
    M.UV = np.stack(
        [np.tile(np.arange(n + 1) / n * max(1, round(2 * np.pi * R0 * s)), len(pr)), np.repeat(L * s, n + 1)], 1
    )
    if not smooth:
        T = M.V[M.F]
        uv = M.UV[M.F].reshape(-1, 2)
        M = flat(T, mat, s, uv)
    return M


def tubem(P, r, mat, n=10, s=0.6):
    P = np.asarray(P, float)
    r = np.asarray(r, float) * np.ones(len(P))
    M = sweep(P, ellprof(1, 1, n), mat, up=(1, 0, 0.01), scale=np.stack([r, r], 1), uvs=s)
    M.UV[:, 0] *= 2
    return M


def setsw(M, sw, ph=0.0):
    M.sw = np.clip(np.asarray(sw, float) * np.ones(len(M.V)), 0, 1)
    M.ol = np.full(len(M.V), float(ph))
    return M


def leafcards(centres, radii, n, size, mat, seed=0, zs=0.85, sway=(0.25, 0.8), hz=(2, 8), droop=0.0):
    """cards scattered on blobs with spherical normals for soft anime shading"""
    r = np.random.RandomState(seed)
    V, N, U, S, P, A = ([], [], [], [], [], [])
    C = np.asarray(centres, float)
    R = np.asarray(radii, float)
    w = R**2 / np.sum(R**2)
    allc = np.average(C, axis=0, weights=w)
    for c, rad, ww in zip(C, R, w):
        for i in range(max(3, int(n * ww))):
            d = norm(r.randn(3))
            d[2] = d[2] * 0.85 + 0.12
            d = norm(d)
            k = rad * (0.72 + 0.3 * r.rand())
            p = c + d * k * [1, 1, zs]
            s = size * (0.75 + 0.5 * r.rand())
            nn = norm(d + r.randn(3) * 0.45)
            u = norm(np.cross(nn, r.randn(3)))
            v = np.cross(nn, u)
            q = np.array([p - u * s - v * s, p + u * s - v * s, p + u * s + v * s, p - u * s + v * s]) - np.array(
                [0, 0, droop * s]
            )
            V.append(q)
            sn = norm(norm(q - c) * 0.62 + norm(q - allc) * 0.55 + [0, 0, 0.16])
            N.append(sn)
            U.append([(0, 0), (1, 0), (1, 1), (0, 1)])
            hgt = np.clip((q[:, 2] - hz[0]) / (hz[1] - hz[0]), 0, 1)
            S.append(sway[0] + (sway[1] - sway[0]) * hgt)
            ph = r.rand()
            P.append(np.full(4, ph))
            depth = np.clip(np.linalg.norm(q - allc, axis=1) / (np.linalg.norm(c - allc) + rad), 0, 1)
            up = np.clip((q[:, 2] - (allc[2] - rad)) / (2.2 * rad), 0, 1)
            A.append(np.clip(0.42 + 0.4 * depth + 0.22 * up, 0, 1))
    V, N, U = (np.concatenate(V), np.concatenate(N), np.array(U, float).reshape(-1, 2))
    k = np.arange(len(V) // 4) * 4
    F = np.concatenate([np.stack([k, k + 1, k + 2], 1), np.stack([k, k + 2, k + 3], 1)])
    M = Mesh(V, F, mat, U, N, ao=np.concatenate(A), cull=0, tag="foliage")
    M.sw = np.concatenate(S)
    M.ol = np.concatenate(P)
    return M


def trunk(seed, H, r0, mat, lean=0.1, nb=6, spread=2.0, z0=0.45, bark=0.5, rise=0.75):
    r = np.random.RandomState(seed)
    t = np.linspace(0, 1, 9)
    P = np.stack([np.cumsum(r.randn(9)) * lean * 0.5 * t, np.cumsum(r.randn(9)) * lean * 0.5 * t, t * H], 1)
    P[0, :2] = 0
    rad = r0 * (1 - t) ** 0.75 * 0.92 + r0 * 0.1
    rad[0] = r0 * 1.55
    ms = [setsw(tubem(spline(P, 14), np.interp(np.linspace(0, 1, 14), t, rad), mat, 10, bark), 0)]
    ms[0].sw = np.clip(ms[0].V[:, 2] / H, 0, 1) ** 2 * 0.22
    tips = []
    for i in range(5):
        a = i / 5 * 6.283 + r.rand()
        d = np.array([np.cos(a), np.sin(a), 0])
        ms.append(
            setsw(
                tubem(
                    np.array(
                        [
                            d * r0 * 0.3 + [0, 0, 0.35 * H * 0.12],
                            d * r0 * 1.4 + [0, 0, 0.05],
                            d * r0 * 2.6 + [0, 0, -0.18],
                        ]
                    ),
                    [r0 * 0.55, r0 * 0.38, r0 * 0.1],
                    mat,
                    7,
                    bark,
                ),
                0,
            )
        )
    for i in range(nb):
        u = z0 + (1 - z0) * (i + 0.4) / nb * 0.92
        b = np.array([np.interp(u, t, P[:, k]) for k in range(3)])
        a = i * 2.4 + r.rand() * 0.8
        L = spread * (1.15 - 0.55 * u) * (0.8 + 0.4 * r.rand())
        d = np.array([np.cos(a), np.sin(a), 0])
        tip = b + d * L + [0, 0, L * rise]
        mid = b + d * L * 0.5 + [0, 0, L * rise * 0.28]
        q = spline(np.array([b, mid, tip]), 7)
        m = setsw(tubem(q, np.linspace(r0 * 0.42 * (1.1 - u * 0.6), r0 * 0.08, 7), mat, 6, bark), 0)
        m.sw = np.clip(m.V[:, 2] / H, 0, 1) ** 2 * 0.3
        ms.append(m)
        tips.append(tip)
    return (ms, np.array(tips), P[-1])


def broad(name, leaf, bark, seed, H=6.2, r0=0.24, spread=2.5, crown=1.75, nleaf=620, size=0.58, nb=7):

    def make(nl, sz, cut):
        ms, tips, top = trunk(seed, H, r0, bark, nb=nb, spread=spread)
        r = np.random.RandomState(seed + 5)
        C = np.vstack([tips + [0, 0, 0.25], top + [0, 0, 0.35], (tips + top) / 2 + [0, 0, 0.3]])
        R = np.r_[
            np.full(len(tips), crown * 0.78) * (0.8 + 0.35 * r.rand(len(tips))),
            crown * 1.05,
            np.full(len(tips), crown * 0.62),
        ]
        return ms[: 1 if cut else None] + [leafcards(C, R, nl, sz, leaf, seed, hz=(H * 0.35, H * 1.35))]

    reg(
        name,
        make(nleaf, size, 0),
        make(int(nleaf * 0.34), size * 1.62, 1),
        make(int(nleaf * 0.09), size * 2.7, 1),
        col="trunk",
        kind="tree",
    )


def pine(name, seed, H=9.5, snow=False):

    def make(rows, per, ly):
        r = np.random.RandomState(seed)
        ms = [
            setsw(
                tubem(
                    np.array([[0, 0, -0.2], [0, 0, H * 0.3], [0.05, 0, H * 0.7], [0, 0, H]]),
                    [0.26, 0.2, 0.11, 0.02],
                    "S_Bark",
                    9,
                ),
                0,
            )
        ]
        ms[0].sw = np.clip(ms[0].V[:, 2] / H, 0, 1) ** 2 * 0.3
        V, N, U, S, P, A = ([], [], [], [], [], [])
        for i in range(rows):
            t = i / (rows - 1)
            z = H * (0.14 + 0.82 * t)
            L = 2.55 * (1 - t) ** 0.82 + 0.38
            n = max(4, int(per * (1 - t * 0.55)))
            for k in range(n):
                a = (k + 0.5 * (i % 2)) / n * 6.283 + r.rand() * 0.35
                d = np.array([np.cos(a), np.sin(a), 0])
                s = np.array([-d[1], d[0], 0])
                dr = 0.34 + 0.16 * r.rand()
                w = L * 0.42
                p0 = np.array([0, 0, z]) + d * 0.02
                p1 = p0 + d * L * 0.55 + [0, 0, -L * dr * 0.3]
                p2 = p0 + d * L + [0, 0, -L * dr]
                q = np.array([p0 - s * w, p0 + s * w, p1 + s * w, p1 - s * w, p2 + s * w * 1.0, p2 - s * w * 1.0])
                q[[0, 1, 2, 3, 4, 5], 2] -= np.array([0.5, 0.5, 0.5, 0.5, 0.55, 0.55]) * w * 0.32
                q = np.vstack([q, [p0, p1, p2]])
                V.append(q)
                nn = norm(
                    np.stack([d * 0.75 + [0, 0, 0.55]] * 9)
                    + np.array([-s, s, s, -s, s, -s, 0 * s, 0 * s, 0 * s]) * 0.35
                )
                N.append(nn)
                U.append([(0, 0), (0, 1), (0.55, 1), (0.55, 0), (1, 1), (1, 0), (0, 0.5), (0.55, 0.5), (1, 0.5)])
                S.append(np.array([0.05, 0.05, 0.35, 0.35, 0.8, 0.8, 0.05, 0.35, 0.8]) * (0.35 + 0.65 * t))
                P.append(np.full(9, r.rand()))
                A.append(np.array([0.45, 0.45, 0.75, 0.75, 1, 1, 0.45, 0.75, 1.0]) * (0.8 + 0.2 * t))
        nV = len(V)
        F0 = np.array([(0, 6, 7), (0, 7, 3), (6, 1, 2), (6, 2, 7), (3, 7, 8), (3, 8, 5), (7, 2, 4), (7, 4, 8)])
        F = np.concatenate([F0 + 9 * i for i in range(nV)])
        M = Mesh(
            np.concatenate(V),
            F,
            "F_Pine" + ("Snow" if snow else ""),
            np.array(U, float).reshape(-1, 2),
            np.concatenate(N),
            ao=np.concatenate(A),
            cull=0,
        )
        M.sw = np.concatenate(S)
        M.ol = np.concatenate(P)
        return ms + [M]

    reg(name, make(15, 11, 0), make(9, 8, 1), make(6, 5, 2), col="trunk", kind="tree")


def crystal_tree(name, seed):
    r = np.random.RandomState(seed)
    ms, tips, top = trunk(seed, 4.6, 0.22, "S_AshBark", nb=8, spread=2.2, rise=0.9, lean=0.35)
    for p in tips:
        for k in range(3):
            d = norm(r.randn(3) * [1, 1, 0.5] + [0, 0, 0.7])
            L = 0.35 + 0.35 * r.rand()
            ms.append(shard(p + d * 0.05, d, L, 0.07, "M_CrystalRed"))
    reg(name, ms, ms[:14], col="trunk", kind="tree")


def shard(c, d, L, r, mat, n=6):
    d = norm(d)
    u = norm(np.cross(d, (0.3, 0.8, 0.1)))
    v = np.cross(d, u)
    a = np.arange(n) / n * 2 * np.pi
    ring = lambda z, k: np.asarray(c) + d * z + (np.cos(a)[:, None] * u + np.sin(a)[:, None] * v) * r * k
    A, B, tip, bot = (ring(L * 0.08, 0.8), ring(L * 0.62, 1.0), np.asarray(c) + d * L, np.asarray(c) - d * L * 0.1)
    T = []
    for i in range(n):
        j = (i + 1) % n
        T += [[A[i], A[j], B[j]], [A[i], B[j], B[i]], [B[i], B[j], tip], [A[j], A[i], bot]]
    T = np.array(T)
    nn = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])
    cen = T.mean(1) - (np.asarray(c) + d * np.clip((T.mean(1) - np.asarray(c)) @ d, 0, L)[:, None])
    f = (nn * cen).sum(1) < 0
    T[f] = T[f][:, ::-1]
    return flat(T, mat, 1.0)


def grass(name, mat, seed, n=34, H=0.52, w=0.02, R=0.42, bend=0.45, seg=4, lod=2):

    def make(n, seg, wk):
        r = np.random.RandomState(seed)
        V, N, U, S, P, F = ([], [], [], [], [], [])
        o = 0
        for i in range(n):
            a, q = (r.rand() * 6.283, np.sqrt(r.rand()))
            b = np.array([np.cos(a) * q * R, np.sin(a) * q * R, -0.03])
            h = H * (0.55 + 0.6 * r.rand())
            d = r.rand() * 6.283
            d = np.array([np.cos(d), np.sin(d), 0])
            s = np.array([-d[1], d[0], 0])
            ph = r.rand()
            bd = bend * (0.5 + r.rand())
            for k in range(seg + 1):
                t = k / seg
                p = b + d * h * bd * t**2 + [0, 0, h * (t - 0.18 * bd * t**2)]
                ww = w * wk * (1 - t**1.6)
                nn = norm(np.array([0, 0, 1.0]) + d * 0.12)
                if k < seg:
                    V += [p - s * ww, p + s * ww]
                    U += [(0, t), (1, t)]
                    N += [norm(nn - s * 0.25), norm(nn + s * 0.25)]
                    S += [t**1.4] * 2
                    P += [ph] * 2
                else:
                    V.append(p)
                    U.append((0.5, 1))
                    N.append(nn)
                    S.append(1.0)
                    P.append(ph)
            for k in range(seg - 1):
                j = o + k * 2
                F += [(j, j + 1, j + 3), (j, j + 3, j + 2)]
            j = o + (seg - 1) * 2
            F.append((j, j + 1, j + 2))
            o += seg * 2 + 1
        V = np.array(V)
        M = Mesh(V, np.array(F), mat, np.array(U), np.array(N), ao=0.45 + 0.55 * np.clip(V[:, 2] / H, 0, 1), cull=0)
        M.sw = np.array(S)
        M.ol = np.array(P)
        return [M]

    reg(name, make(n, seg, 1), make(n // 2, 2, 1.9), col="none", kind="grass")


def flower(name, petal, centre, seed, n=7, H=0.42, pr=0.055, np_=5):
    r = np.random.RandomState(seed)
    up = np.array([0, 0, 1.0])
    V, N, U, S, P, F, mt = ({}, {}, {}, {}, {}, {}, [])

    def tri(m, pts, sw, ph, uv, nn=up):
        for d, x in ((V, pts), (N, [nn] * 3), (U, uv), (S, sw), (P, [ph] * 3)):
            d.setdefault(m, []).extend(x)

    for i in range(n):
        a, q = (r.rand() * 6.283, np.sqrt(r.rand()) * 0.34)
        b = np.array([np.cos(a) * q, np.sin(a) * q, -0.02])
        h = H * (0.65 + 0.5 * r.rand())
        d = r.randn(3) * [0.1, 0.1, 0]
        top = b + d + [0, 0, h]
        ph = r.rand()
        s = np.array([0.006, 0, 0])
        g = "F_GrassBlade"
        tri(g, [b - s, b + s, top], [0, 0, 1], ph, [(0.5, 0), (0.5, 0), (0.5, 0.5)])
        for sd in (1, -1):
            e = b + d * 0.3 + [0, 0, h * 0.28]
            o = np.array([np.cos(ph * 9) * sd, np.sin(ph * 9) * sd, 0.75])
            w = np.array([-o[1], o[0], 0]) * 0.022
            tri(g, [e, e + o * 0.06 + w, e + o * 0.12], [0.3, 0.4, 0.5], ph, [(0.5, 0.3), (0.5, 0.4), (0.5, 0.6)])
            tri(g, [e, e + o * 0.12, e + o * 0.06 - w], [0.3, 0.5, 0.4], ph, [(0.5, 0.3), (0.5, 0.6), (0.5, 0.4)])
        ax = norm(d * 2 + [r.randn() * 0.25, r.randn() * 0.25, 1])
        u = norm(np.cross(ax, (1, 0, 0)))
        v = np.cross(ax, u)
        for k in range(np_):
            t = k / np_ * 6.283 + ph * 6
            pd = norm(np.cos(t) * u + np.sin(t) * v)
            sd = np.cross(ax, pd)
            tip = top + pd * pr * 1.15 + ax * pr * 0.42
            m1, m2 = (
                top + pd * pr * 0.62 + sd * pr * 0.42 + ax * pr * 0.3,
                top + pd * pr * 0.62 - sd * pr * 0.42 + ax * pr * 0.3,
            )
            tri(petal, [top, m1, tip], [1, 1, 1], ph, [(0.5, 0), (1, 0.6), (0.5, 1)], norm(ax - pd * 0.15))
            tri(petal, [top, tip, m2], [1, 1, 1], ph, [(0.5, 0), (0.5, 1), (0, 0.6)], norm(ax - pd * 0.15))
        for k in range(5):
            t0, t1 = (k / 5 * 6.283, (k + 1) / 5 * 6.283)
            c = lambda t: top + (np.cos(t) * u + np.sin(t) * v) * pr * 0.26 + ax * pr * 0.1
            tri(centre, [c(t0), c(t1), top + ax * pr * 0.3], [1, 1, 1], ph, [(0.5, 0.5)] * 3)
    ms = []
    for m in V:
        M = Mesh(np.array(V[m]), np.arange(len(V[m])).reshape(-1, 3), m, np.array(U[m], float), np.array(N[m]))
        M.sw = np.array(S[m], float)
        M.ol = np.array(P[m], float)
        M.cull = 0
        M.ao = 0.6 + 0.4 * np.clip(M.V[:, 2] / H, 0, 1)
        ms.append(M)
    reg(name, ms, col="none", kind="grass")


def mushroom():
    ms = []
    r = np.random.RandomState(3)
    for i in range(6):
        a, q = (i * 1.3, 0.1 + 0.22 * r.rand())
        c = np.array([np.cos(a) * q, np.sin(a) * q, -0.02])
        k = 0.6 + 0.8 * r.rand()
        ms += [
            lathe([(0.03 * k, 0), (0.022 * k, 0.1 * k), (0.026 * k, 0.2 * k)], "M_Stem", 9, 1, c),
            lathe(
                [
                    (0.0, 0.27 * k),
                    (0.05 * k, 0.262 * k),
                    (0.1 * k, 0.225 * k),
                    (0.118 * k, 0.18 * k),
                    (0.105 * k, 0.168 * k),
                    (0.02 * k, 0.185 * k),
                ],
                "M_GlowCap",
                14,
                1,
                c,
            ),
        ]
    for m in ms:
        setsw(m, 0)
    reg("Mushrooms", ms, col="none", kind="grass")


def fern():
    ms = []
    r = np.random.RandomState(4)
    for i in range(9):
        a = i / 9 * 6.283 + r.rand() * 0.3
        d = np.array([np.cos(a), np.sin(a), 0])
        L = 0.62 + 0.2 * r.rand()
        t = np.linspace(0, 1, 7)
        P = d[None] * (L * t)[:, None] + np.array([0, 0, 1.0])[None] * (L * (0.95 * t - 0.85 * t**2.2))[:, None]
        s = np.array([-d[1], d[0], 0])
        w = 0.16
        G = np.stack([P - s * w, P, P + s * w], 1)
        G[:, [0, 2], 2] -= 0.03
        M = loft(G, "F_Pine", False)
        M.UV = np.stack([np.repeat(t, 3), np.tile([0, 0.5, 1], 7)], 1)
        M.N = norm(M.N * np.sign(M.N[:, 2:3] + 1e-09) * 0.4 + [0, 0, 0.8])
        M.cull = 0
        M.sw = np.repeat(t**1.3, 3)
        M.ol = np.full(21, r.rand())
        M.ao = 0.5 + 0.5 * np.repeat(t, 3)
        ms.append(M)
    reg("Fern", ms, col="none", kind="grass")


def roof(w, d, z, h, ov, mat, curve=0.1, along="y", th=0.1, segs=6, c=(0, 0)):
    """gabled roof ridge along axis; w = half span, d = half length"""
    ms = []
    t = np.linspace(0, 1, segs + 1)
    W, D = (w + ov, d + ov)
    for s in (1, -1):
        x = s * W * (1 - t)
        zz = z - ov * h / w + (h + ov * h / w) * (t - curve * np.sin(t * np.pi))
        L = np.r_[0, np.cumsum(np.hypot(np.diff(x), np.diff(zz)))]
        for i in range(segs):
            P = [
                (x[i], -D * s, zz[i]),
                (x[i], D * s, zz[i]),
                (x[i + 1], D * s, zz[i + 1]),
                (x[i + 1], -D * s, zz[i + 1]),
            ]
            u = [
                (-D * s * 0.5, L[i] * 0.5),
                (D * s * 0.5, L[i] * 0.5),
                (D * s * 0.5, L[i + 1] * 0.5),
                (-D * s * 0.5, L[i + 1] * 0.5),
            ]
            ms.append(quad(*P, mat, uv=u))
            Q = [np.array(p) - [0, 0, th] for p in P]
            ms.append(quad(Q[3], Q[2], Q[1], Q[0], "S_Plank"))
            for e in (-1, 1):
                a, b = (np.array([x[i], e * D, zz[i]]), np.array([x[i + 1], e * D, zz[i + 1]]))
                f = [a, b, b - [0, 0, th * 1.6], a - [0, 0, th * 1.6]]
                f = f if e * s > 0 else f[::-1]
                ms.append(quad(*f, "S_Timber", 1.0))
        a, b = (np.array([x[0], -D, zz[0]]), np.array([x[0], D, zz[0]]))
        f = [a, b, b - [0, 0, th], a - [0, 0, th]]
        ms.append(quad(*(f if s < 0 else f[::-1]), "S_Timber", 1.0))
    ms.append(box((0, 0, z + h + 0.02), (0.11, D + 0.05, 0.09), "S_Timber", 1.0))
    M = ms
    for m in M:
        if along == "x":
            m.V = m.V @ rotz(np.pi / 2).T
            m.N = m.N @ rotz(np.pi / 2).T
        m.V[:, :2] += c
    return M


def window(c, n, w=0.42, h=0.55, flower_=False, lit="M_Window"):
    n = np.asarray(n, float)
    s = np.cross((0, 0, 1), n)
    c = np.asarray(c, float)
    R = np.stack([s, n, (0, 0, 1)], 1)
    ms = [box(c + n * 0.02, (w, 0.02, h), lit, 1, R)]
    t = 0.055
    for a, b in ((-w, 0), (w, 0)):
        ms.append(box(c + s * a + n * 0.05, (t, 0.06, h + t), "S_Timber", 1, R))
    ms += [
        box(c + [0, 0, h] + n * 0.05, (w + t * 2, 0.07, t), "S_Timber", 1, R),
        box(c - [0, 0, h] + n * 0.07, (w + t * 2.4, 0.11, t), "S_Timber", 1, R),
        box(c + n * 0.04, (0.022, 0.03, h), "S_Timber", 1, R),
        box(c + n * 0.04, (w, 0.03, 0.022), "S_Timber", 1, R),
    ]
    for sd in (1, -1):
        ms.append(box(c + s * sd * (w * 1.52) + n * 0.05, (w * 0.46, 0.025, h), "M_Shutter", 1, R))
    if flower_:
        ms.append(box(c - [0, 0, h + 0.2] + n * 0.22, (w, 0.12, 0.1), "S_Plank", 1, R))
        r = np.random.RandomState(int(abs(c.sum() * 100)) % 999)
        for i in range(9):
            p = c - [0, 0, h + 0.06] + n * (0.22 + 0.06 * r.randn()) + s * ((i - 4) / 4 * w * 0.9)
            ms.append(
                ell_mesh(p, (0.075, 0.075, 0.07), ("M_PetalRed", "M_PetalYellow", "M_LeafFlat")[i % 3], nu=8, nv=6)
            )
    return ms


def door(c, n, w=0.52, h=1.05):
    n = np.asarray(n, float)
    s = np.cross((0, 0, 1), n)
    c = np.asarray(c, float)
    R = np.stack([s, n, (0, 0, 1)], 1)
    ms = [box(c + [0, 0, h] + n * 0.03, (w, 0.04, h), "M_Door", 0.8, R)]
    for sd in (1, -1):
        ms.append(box(c + s * sd * (w + 0.07) + [0, 0, h] + n * 0.06, (0.08, 0.1, h + 0.08), "S_Timber", 1, R))
    ms += [
        box(c + [0, 0, 2 * h + 0.1] + n * 0.08, (w + 0.22, 0.14, 0.1), "S_Timber", 1, R),
        ell_mesh(c + s * w * 0.72 + [0, 0, h] + n * 0.1, (0.035, 0.035, 0.035), "S_Gold"),
        box(c + [0, 0, -0.06] + n * 0.35, (w + 0.25, 0.35, 0.1), "S_StoneBrick", 0.5, R),
    ]
    for z in (0.45, 1.55):
        ms.append(box(c + [0, 0, z] + n * 0.075, (w * 0.92, 0.012, 0.045), "S_Iron", 1, R))
    return ms


def lantern(c, s=1.0):
    c = np.asarray(c, float)
    return [
        lathe(
            [(0.0, 0.3 * s), (0.03 * s, 0.27 * s), (0.13 * s, 0.2 * s), (0.11 * s, 0.18 * s)], "S_Iron", 6, 1, c, False
        ),
        lathe([(0.075 * s, 0.18 * s), (0.095 * s, 0.09 * s), (0.075 * s, 0.0)], "M_LampGlow", 6, 1, c, False),
        lathe([(0.1 * s, 0.01 * s), (0.085 * s, -0.03 * s), (0.0, -0.05 * s)], "S_Iron", 6, 1, c, False),
    ]


def frame_wall(ms, x0, x1, y, z0, z1, n, posts, diag=True, mat="S_Timber"):
    """timber frame pattern on a wall plane; along x with normal n (y dir) or along y"""
    ax = abs(n[1]) > 0.5
    P = lambda a, z: np.array([a, y, z]) if ax else np.array([y, a, z])
    off = np.asarray(n, float) * 0.04
    b = lambda a, z, a2, z2, w=0.075: ms.append(
        beam(P(a, z) + off, P(a2, z2) + off, (w, 0.055) if ax else (0.055, w), mat)
    )
    for a in np.linspace(x0, x1, posts):
        ms.append(
            box(P(a, (z0 + z1) / 2) + off, (0.09, 0.06, (z1 - z0) / 2) if ax else (0.06, 0.09, (z1 - z0) / 2), mat, 1)
        )
    for z in (z0 + 0.06, z1 - 0.06):
        ms.append(
            box(P((x0 + x1) / 2, z) + off, ((x1 - x0) / 2, 0.06, 0.085) if ax else (0.06, (x1 - x0) / 2, 0.085), mat, 1)
        )
    if diag:
        q = np.linspace(x0, x1, posts)
        for i in (0, posts - 2):
            a, b_ = (q[i], q[i + 1]) if i == 0 else (q[i + 1], q[i])
            ms.append(beam(P(a, z0 + 0.1) + off, P(b_, z1 - 0.1) + off, (0.05, 0.06), mat))


def house(name, w, d, floors, rf, seed, wing=False, flowers=True):
    """half sizes w (x) and d (y); door faces -y"""
    ms = []
    H1 = 2.55
    r = np.random.RandomState(seed)
    ms.append(box((0, 0, 0.15), (w + 0.1, d + 0.1, 0.45), "S_StoneBrick", 0.5))
    z = 0.6
    for f in range(floors):
        e = 0.22 * f
        W, D = (w + e, d + e)
        ms.append(box((0, 0, z + H1 / 2), (W, D, H1 / 2), "S_Plaster", 0.4, skip=("-z", "+z") if f == 0 else ("+z",)))
        if f:
            ms.append(box((0, 0, z + 0.02), (W + 0.06, D + 0.06, 0.1), "S_Timber", 1))
            [
                ms.append(box((x, sy * (D + 0.02), z - 0.12), (0.07, 0.16, 0.08), "S_Timber", 1))
                for x in np.linspace(-W + 0.2, W - 0.2, 7)
                for sy in (-1, 1)
            ]
        np_ = max(3, int(W * 1.2))
        frame_wall(ms, -W, W, -D, z, z + H1, (0, -1, 0), np_ + 1)
        frame_wall(ms, -W, W, D, z, z + H1, (0, 1, 0), np_ + 1)
        frame_wall(ms, -D, D, W, z, z + H1, (1, 0, 0), max(3, int(D * 1.2)) + 1)
        frame_wall(ms, -D, D, -W, z, z + H1, (-1, 0, 0), max(3, int(D * 1.2)) + 1)
        xs = np.linspace(-W + 0.95, W - 0.95, max(2, int(W / 1.1) + 1))
        for x in xs:
            if f == 0 and abs(x) < 1.0:
                continue
            ms += window((x, -D - 0.02, z + 1.42), (0, -1, 0), flower_=flowers)
            ms += window((x, D + 0.02, z + 1.42), (0, 1, 0))
        for y in (0,) if D < 2.6 else (-D * 0.45, D * 0.45):
            ms += window((W + 0.02, y, z + 1.42), (1, 0, 0))
            ms += window((-W - 0.02, y, z + 1.42), (-1, 0, 0))
        z += H1
    ms += door((0, -d - 0.02, 0.6), (0, -1, 0))
    ms += lantern((0.95, -d - 0.3, 2.35))
    ms.append(beam((0.95, -d, 2.72), (0.95, -d - 0.34, 2.72), 0.03, "S_Iron"))
    W, D = (w + 0.22 * (floors - 1), d + 0.22 * (floors - 1))
    h = W * 1.05 if W < D else D * 1.05
    al = "y" if W <= D else "x"
    hs, hl = (W, D) if al == "y" else (D, W)
    ms += roof(hs, hl, z, h, 0.55, rf, along=al)
    for s in (1, -1):
        a, b, t = (np.array([-hs, s * hl, z]), np.array([hs, s * hl, z]), np.array([0, s * hl, z + h * 0.97]))
        T = [[a, b, t]] if s < 0 else [[b, a, t]]
        g = [flat(T, "S_Plaster", 0.4)]
        frame = [
            beam(np.array([0, s * (hl + 0.04), z]), t + [0, s * 0.04, -0.1], (0.08, 0.05), "S_Timber"),
            beam(
                np.array([-hs * 0.5, s * (hl + 0.04), z]),
                np.array([-hs * 0.5, s * (hl + 0.04), z + h * 0.33]),
                (0.07, 0.05),
                "S_Timber",
            ),
            beam(
                np.array([hs * 0.5, s * (hl + 0.04), z]),
                np.array([hs * 0.5, s * (hl + 0.04), z + h * 0.33]),
                (0.07, 0.05),
                "S_Timber",
            ),
            beam(
                np.array([-hs * 0.54, s * (hl + 0.04), z + h * 0.32]),
                np.array([hs * 0.54, s * (hl + 0.04), z + h * 0.32]),
                (0.05, 0.07),
                "S_Timber",
            ),
        ]
        q = g + frame
        for m in q:
            if al == "x":
                m.V = m.V @ rotz(np.pi / 2).T
                m.N = m.N @ rotz(np.pi / 2).T
        ms += q
    cx, cy = (w * 0.55, d * 0.35)
    ms += [
        box((cx, cy, z + h * 0.62), (0.32, 0.32, h * 0.62), "S_StoneBrick", 0.5),
        box((cx, cy, z + h * 1.25), (0.4, 0.4, 0.1), "S_StoneBrick", 0.5),
        box((cx, cy, z + h * 1.36), (0.18, 0.18, 0.1), "S_Iron", 1),
    ]
    if wing:
        for sx in (1, -1):
            ms.append(box((sx * 1.5, -d - 1.7, 1.55), (0.09, 0.09, 1.35), "S_Timber", 1))
        ms += roof(1.75, 0.95, 2.9, 0.95, 0.25, rf, along="y", c=(0, -d - 0.95))
        ms += [box((0, -d - 1.0, 0.1), (1.9, 1.05, 0.2), "S_StoneBrick", 0.5)]
    reg(name, ms, kind="building")


def tower(name, R, H, rf, seed):
    ms = [
        lathe(
            [(R * 1.18, -0.4), (R * 1.18, 0.5), (R * 1.05, 0.7), (R, 1.0), (R * 0.96, H * 0.5), (R * 0.96, H)],
            "S_StoneBrick",
            18,
            0.5,
        ),
        lathe(
            [(R * 0.96, H), (R * 1.22, H + 0.35), (R * 1.22, H + 0.55), (R * 1.16, H + 0.55), (R * 1.16, H + 3.0)],
            "S_Plaster",
            18,
            0.4,
        ),
    ]
    z = H + 0.55
    for i in range(9):
        a = i / 9 * 6.283
        d = np.array([np.cos(a), np.sin(a), 0])
        ms.append(beam(d * R * 1.18 + [0, 0, z], d * R * 1.18 + [0, 0, z + 2.45], 0.09, "S_Timber"))
    for i in range(0, 9):
        a = (i + 0.5) / 9 * 6.283
        d = np.array([np.cos(a), np.sin(a), 0])
        ms += window(d * R * 1.12 + [0, 0, z + 1.25], d, 0.3, 0.52) if i % 2 == 0 else []
    ms.append(
        lathe(
            [
                (R * 1.75, z + 2.05),
                (R * 1.35, z + 2.75),
                (R * 0.95, z + 3.7),
                (R * 0.55, z + 5.0),
                (R * 0.22, z + 6.3),
                (0.03, z + 7.4),
            ],
            rf,
            18,
            0.5,
        )
    )
    ms.append(lathe([(R * 1.75, z + 2.05), (R * 1.16, z + 2.35)], "S_Plank", 18, 0.5))
    ms += [
        star((0, 0, z + 7.9), 0.45, "S_Gold", (0, -1, 0), pts=4, inner=0.3),
        ell_mesh((0, 0, z + 7.42), (0.12, 0.12, 0.14), "S_Gold"),
    ]
    ms += door((0, -R * 1.1, 0.55), (0, -1, 0))
    ms += lantern((0.9, -R * 1.05, 2.4))
    for i in range(3):
        a = -1.0 + i * 2.1
        d = np.array([np.cos(a), np.sin(a), 0])
        ms += window(d * R * 0.97 + [0, 0, 2.6 + i * 1.6], d, 0.26, 0.45)
    reg(name, ms, kind="building")


def windmill():
    ms = [
        lathe([(2.5, -0.4), (2.5, 0.4), (2.35, 0.6), (1.55, 6.6)], "S_Plaster", 14, 0.4),
        lathe([(2.6, -0.4), (2.6, 0.9), (2.42, 1.0)], "S_StoneBrick", 14, 0.5),
        lathe([(1.95, 6.5), (1.5, 7.3), (0.8, 8.3), (0.03, 9.0)], "S_RoofRed", 14, 0.5),
        lathe([(1.95, 6.5), (1.5, 6.6)], "S_Plank", 14),
    ]
    ms += door((0, -2.28, 0.55), (0, -1, 0))
    for z, a in ((3.2, -0.6), (4.6, 1.4), (3.4, 2.6)):
        d = np.array([np.cos(a), np.sin(a), 0])
        ms += window(d * np.interp(z, [0.6, 6.6], [2.33, 1.56]) + [0, 0, z], d, 0.28, 0.42)
    for i in range(7):
        a = i / 7 * 6.283
        d = np.array([np.cos(a), np.sin(a), 0])
        ms.append(beam(d * 2.36 + [0, 0, 0.9], d * 1.6 + [0, 0, 6.55], 0.07, "S_Timber"))
    ms.append(beam((0, -1.0, 6.1), (0, -2.35, 6.1), 0.12, "S_Timber"))
    reg("Windmill", ms, kind="building")
    bl = [ell_mesh((0, 0, 0), (0.24, 0.24, 0.24), "S_Timber")]
    for i in range(4):
        a = i * np.pi / 2
        d = np.array([np.sin(a), 0, np.cos(a)])
        s = np.array([np.cos(a), 0, -np.sin(a)])
        bl.append(beam(d * 0.1, d * 4.3, 0.06, "S_Timber"))
        for k in range(8):
            bl.append(beam(d * (0.8 + k * 0.48), d * (0.8 + k * 0.48) + s * 0.95, 0.025, "S_Timber"))
        q = [d * 0.8, d * 4.2, d * 4.2 + s * 0.95, d * 0.8 + s * 0.95]
        o = np.array([0, 0.02, 0])
        bl += [quad(*[p + o for p in q], "S_Awning", 0.5), quad(*[p + o for p in q[::-1]], "S_Awning", 0.5)]
    reg("WindmillBlades", bl, col="none", kind="building")


def props():
    reg(
        "LampPost",
        [
            lathe(
                [(0.2, 0), (0.2, 0.12), (0.1, 0.2), (0.055, 0.4), (0.045, 2.7), (0.07, 2.75), (0.0, 2.8)],
                "S_Iron",
                10,
                1,
            ),
            beam((0, 0, 2.62), (0.55, 0, 2.72), 0.025, "S_Iron"),
            curve([(0, 0, 2.2), (0.25, 0, 2.45), (0.5, 0, 2.68)], 0.02, "S_Iron"),
        ]
        + lantern((0.55, 0, 2.28), 1.35),
        col="trunk",
    )
    f = [box((0, 0, 0.5), (0.07, 0.07, 0.62), "S_Timber", 1), box((2.0, 0, 0.5), (0.07, 0.07, 0.62), "S_Timber", 1)] + [
        beam((-0.05, 0.02, z), (2.05, -0.02, z + 0.04), (0.055, 0.03), "S_Plank") for z in (0.42, 0.82)
    ]
    reg("Fence", f)
    reg(
        "Crate",
        [box((0, 0, 0.4), (0.4, 0.4, 0.4), "S_Plank", 1)]
        + [box((x * 0.4, y * 0.4, 0.4), (0.05, 0.05, 0.42), "S_Timber", 1) for x in (1, -1) for y in (1, -1)]
        + [box((0, y * 0.4, z), (0.42, 0.035, 0.05), "S_Timber", 1) for y in (1, -1) for z in (0.05, 0.76)]
        + [box((x * 0.4, 0, z), (0.035, 0.42, 0.05), "S_Timber", 1) for x in (1, -1) for z in (0.05, 0.76)],
    )
    reg(
        "Barrel",
        [
            lathe(
                [
                    (0.0, 0.0),
                    (0.27, 0.0),
                    (0.34, 0.25),
                    (0.36, 0.45),
                    (0.34, 0.65),
                    (0.27, 0.9),
                    (0.25, 0.88),
                    (0.0, 0.86),
                ],
                "S_Plank",
                16,
                1.2,
            )
        ]
        + [lathe([(0.325 + 0.02, z - 0.03), (0.332 + 0.02, z + 0.03)], "S_Iron", 16, 1) for z in (0.2, 0.7)]
        + [lathe([(0.285, 0.02), (0.3, 0.08)], "S_Iron", 16, 1), lathe([(0.3, 0.82), (0.285, 0.88)], "S_Iron", 16, 1)],
    )
    reg(
        "Well",
        [
            lathe(
                [(1.0, -0.2), (1.0, 0.75), (1.06, 0.75), (1.06, 0.9), (0.78, 0.9), (0.78, 0.1), (0.0, 0.1)],
                "S_StoneBrick",
                16,
                0.5,
            ),
            box((0.92, 0, 1.6), (0.08, 0.08, 1.0), "S_Timber", 1),
            box((-0.92, 0, 1.6), (0.08, 0.08, 1.0), "S_Timber", 1),
            beam((-0.95, 0, 1.75), (0.95, 0, 1.75), 0.06, "S_Timber"),
            lathe([(0.16, 1.1), (0.19, 1.45), (0.17, 1.45), (0.15, 1.15), (0, 1.12)], "S_Plank", 10, 1),
            beam((0, 0, 1.4), (0, 0, 1.75), 0.012, "S_Plank"),
        ]
        + roof(0.8, 0.95, 2.45, 0.75, 0.22, "S_RoofRed", along="x"),
    )
    st = [
        box((x, y, 1.15), (0.06, 0.06, 1.15 + (0.2 if y > 0 else 0)), "S_Timber", 1)
        for x in (-1.5, 1.5)
        for y in (-0.8, 0.8)
    ] + [box((0, 0, 0.85), (1.55, 0.75, 0.05), "S_Plank", 1), box((0, -0.72, 0.45), (1.5, 0.04, 0.42), "S_Plank", 1)]
    a, b, c, d = ((-1.75, -1.35, 2.05), (1.75, -1.35, 2.05), (1.75, 0.95, 2.75), (-1.75, 0.95, 2.75))
    uv = [(0, 0), (3.5 * 0.5, 0), (3.5 * 0.5, 1.2), (0, 1.2)]
    st += [quad(a, b, c, d, "S_Awning", uv=uv), quad(d, c, b, a, "S_Awning", uv=uv[::-1])]
    r = np.random.RandomState(2)
    for i in range(26):
        x, y = (-1.3 + 2.6 * r.rand(), -0.5 + 1.0 * r.rand())
        st.append(
            ell_mesh(
                (x, y, 0.97),
                (0.085, 0.085, 0.08),
                ("M_PetalRed", "M_PetalYellow", "M_LeafFlat", "M_FruitOrange")[int((x + 1.3) / 0.66) % 4],
                nu=8,
                nv=6,
            )
        )
    reg("MarketStall", st)
    reg(
        "Bench",
        [box((0, 0, 0.45), (0.85, 0.22, 0.04), "S_Plank", 1), box((0, 0.22, 0.8), (0.85, 0.03, 0.16), "S_Plank", 1)]
        + [box((x, 0, 0.22), (0.05, 0.2, 0.22), "S_Timber", 1) for x in (-0.7, 0.7)],
    )
    reg(
        "SignPost",
        [
            box((0, 0, 1.0), (0.07, 0.07, 1.1), "S_Timber", 1),
            box((0.35, -0.02, 1.75), (0.5, 0.03, 0.16), "S_Plank", 1),
            box((-0.3, -0.02, 1.35), (0.45, 0.03, 0.14), "S_Plank", 1),
        ],
    )
    br = []
    n = 14
    for i in range(n):
        t = i / (n - 1)
        y = -4 + 8 * t
        z = 1.0 * np.sin(t * np.pi)
        br.append(box((0, y, z), (1.3, 0.29, 0.06), "S_Plank", 1, rotx(np.cos(t * np.pi) * np.pi / 8)))
    for s in (1, -1):
        P = np.array([[s * 1.25, -4 + 8 * t, 1.0 * np.sin(t * np.pi)] for t in np.linspace(0, 1, 15)])
        br += [tubem(P - [0, 0, 0.12], 0.11, "S_Timber", 6), tubem(P + [0, 0, 0.95], 0.06, "S_Timber", 6)] + [
            box(P[k] + [0, 0, 0.45], (0.05, 0.05, 0.52), "S_Timber", 1) for k in range(0, 15, 2)
        ]
    reg("Bridge", br)
    reg(
        "Banner",
        [
            box((0, 0, 1.9), (0.045, 0.045, 1.9), "S_Timber", 1),
            box((0, -0.05, 3.55), (0.55, 0.03, 0.03), "S_Timber", 1),
            quad(
                (-0.45, -0.07, 3.5),
                (0.45, -0.07, 3.5),
                (0.45, -0.07, 1.75),
                (-0.45, -0.07, 1.75),
                "M_Banner",
                uv=[(0, 1), (1, 1), (1, 0), (0, 0)][::1],
            ),
            quad(
                (-0.45, -0.065, 1.75),
                (0.45, -0.065, 1.75),
                (0.45, -0.065, 3.5),
                (-0.45, -0.065, 3.5),
                "M_Banner",
                uv=[(0, 0), (1, 0), (1, 1), (0, 1)],
            ),
            ell_mesh((0, 0, 3.85), (0.07, 0.07, 0.09), "S_Gold"),
        ],
    )
    cb = (
        [
            box((0, 0, 0.26), (0.55, 0.36, 0.26), "M_ChestWood", 1, skip=("+z",)),
            box((0, 0, 0.1), (0.5, 0.31, 0.02), "S_Gold", 1),
        ]
        + [box((x, y, 0.26), (0.05, 0.05, 0.28), "S_Gold", 1) for x in (-0.54, 0.54) for y in (-0.35, 0.35)]
        + [box((0, y * 0.355, z), (0.56, 0.025, 0.035), "S_Gold", 1) for y in (1, -1) for z in (0.05, 0.49)]
        + [box((x * 0.545, 0, z), (0.025, 0.36, 0.035), "S_Gold", 1) for x in (1, -1) for z in (0.05, 0.49)]
    )
    reg("ChestBody", cb)
    a = np.linspace(0, np.pi, 9)
    ld = []
    for x0, x1, m, k in (
        (-0.55, 0.55, "M_ChestWood", 1),
        (-0.57, -0.47, "S_Gold", 1.05),
        (0.47, 0.57, "S_Gold", 1.05),
        (-0.06, 0.06, "S_Gold", 1.05),
    ):
        G = np.array([[(x, -0.36 * np.cos(q) * k - 0.36, 0.26 * np.sin(q) * k) for q in a] for x in (x0, x1)])
        T = []
        for i in range(8):
            T += [[G[0, i], G[1, i], G[1, i + 1]], [G[0, i], G[1, i + 1], G[0, i + 1]]]
        for e, s in ((0, 1), (1, -1)):
            T += [[G[e, i + 1], G[e, i], np.array([(x0, x1)[e], -0.36, 0])][::s] for i in range(8)]
        T = np.array(T)
        nn = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])
        cc = T.mean(1) - [(x0 + x1) / 2, -0.36, 0.08]
        f = (nn * cc).sum(1) < 0
        T[f] = T[f][:, ::-1]
        ld.append(flat(T, m, 1))
    ld += [
        star((0, -0.76, 0.02), 0.1, "S_Gold", (0, -1, 0)),
        facet((0, -0.78, 0.02), 0.035, "M_CrystalBlue", (0, -1, 0)),
    ]
    reg("ChestLid", ld, col="none")
    wp = [
        lathe(
            [
                (1.5, -0.3),
                (1.5, 0.12),
                (1.38, 0.2),
                (1.2, 0.2),
                (1.2, 0.34),
                (0.8, 0.4),
                (0.62, 0.55),
                (0.5, 0.6),
                (0.0, 0.6),
            ],
            "S_Marble",
            12,
            0.5,
            smooth=False,
        ),
        lathe([(1.28, 0.205), (1.24, 0.23), (1.2, 0.205)], "M_RuneBlue", 24, 1),
    ]
    for i in range(4):
        t = i * np.pi / 2 + np.pi / 4
        d = np.array([np.cos(t), np.sin(t), 0])
        wp += [
            curve(
                np.array(
                    [d * 1.05 + [0, 0, 0.3], d * 1.15 + [0, 0, 1.0], d * 0.85 + [0, 0, 1.7], d * 0.55 + [0, 0, 2.05]]
                ),
                0.09,
                "S_Gold",
                (1, 1, 0.8, 0.1),
                14,
                0.7,
            )
        ]
    reg("Waypoint", wp)
    reg(
        "WaypointCrystal",
        [
            shard((0, 0, -0.55), (0, 0, 1), 1.15, 0.24, "M_CrystalBlue"),
            torus((0, 0, 0), 0.52, 0.022, "S_Gold", (0.2, -0.2, 1), n=40),
        ],
        col="none",
    )


def ruins():

    def col(H, broken=0, seed=0, c=(0, 0, 0)):
        ms = [
            box(np.array(c) + [0, 0, 0.12], (0.55, 0.55, 0.14), "S_Marble", 0.5),
            lathe([(0.5, 0.26), (0.52, 0.34), (0.46, 0.42), (0.4, 0.46)], "S_Marble", 20, 0.5, c),
        ]
        pr = [(0.38, 0.44), (0.385, H * 0.3), (0.36, H * 0.7), (0.33, H - 0.6 if not broken else H)]
        ms.append(lathe(pr, "S_Marble", 40, 0.5, c, flute=20, fl=0.09))
        if not broken:
            ms += [
                lathe(
                    [(0.33, H - 0.62), (0.38, H - 0.56), (0.36, H - 0.5), (0.44, H - 0.34), (0.54, H - 0.22)],
                    "S_Marble",
                    20,
                    0.5,
                    c,
                ),
                box(np.array(c) + [0, 0, H - 0.1], (0.58, 0.58, 0.12), "S_Marble", 0.5),
                torus(np.array(c) + [0, 0, H - 0.55], 0.375, 0.022, "S_Gold", (0, 0, 1), n=26, m=6),
            ]
        else:
            ms.append(rock(np.array(c) + [0, 0, H - 0.02], (0.36, 0.36, 0.2), "S_Marble", seed, sub=2, uvs=0.5))
        return ms

    reg("Column", col(5.0))
    reg("ColumnBroken", col(2.3, 1, 5))
    ly = [m for m in col(3.4, 1, 6)]
    R = rotx(np.pi / 2 * 0.97)
    for m in ly:
        m.V = m.V @ R.T + [0, 1.7, 0.42]
        m.N = m.N @ R.T
    reg("ColumnFallen", ly)
    ar = col(4.0, c=(-1.9, 0, 0)) + col(4.0, c=(1.9, 0, 0))
    a = np.linspace(0, np.pi, 13)
    for i in range(12):
        p, q = (a[i] + 0.012, a[i + 1] - 0.012)
        T = []
        P = np.array(
            [[(np.cos(t) * r_, y, np.sin(t) * r_ + 4.05) for t in (p, q)] for r_ in (1.55, 2.25) for y in (-0.42, 0.42)]
        ).reshape(8, 3)
        c_ = P.mean(0)
        fs = [(0, 1, 5, 4), (2, 6, 7, 3), (0, 2, 3, 1), (4, 5, 7, 6), (0, 4, 6, 2), (1, 3, 7, 5)]
        T = [[P[f[0]], P[f[1]], P[f[2]]] for f in fs] + [[P[f[0]], P[f[2]], P[f[3]]] for f in fs]
        T = np.array(T)
        nn = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])
        f_ = (nn * (T.mean(1) - c_)).sum(1) < 0
        T[f_] = T[f_][:, ::-1]
        ar.append(flat(T, "S_Marble", 0.5))
    ar += [star((0, -0.5, 5.98), 0.42, "S_Gold", (0, -1, 0), pts=4, inner=0.3, elong=1.3)]
    reg("Arch", ar)
    r = np.random.RandomState(8)
    w = []
    for i in range(7):
        h = 3.2 - 1.9 * abs(np.sin(i * 1.7 + 0.4)) * (0.5 + 0.5 * r.rand())
        w.append(box((-3 + i, 0, h / 2 - 0.2), (0.5, 0.32, h / 2 + 0.2), "S_Marble", 0.5))
    w += [box((0, 0, 0.05), (3.6, 0.45, 0.22), "S_Marble", 0.5)] + [
        rock(
            (-3.2 + 6.4 * r.rand(), (r.rand() - 0.5) * 2.4, 0.12),
            (0.3 + 0.2 * r.rand(), 0.28, 0.2),
            "S_Marble",
            20 + i,
            sub=2,
            uvs=0.5,
        )
        for i in range(6)
    ]
    reg("RuinWall", w)
    reg(
        "FloorSlab",
        [
            box((0, 0, -0.2), (2.0, 2.0, 0.25), "S_Marble", 0.5),
            box((0, 0, 0.055), (1.55, 1.55, 0.012), "S_Gold", 1),
            box((0, 0, 0.062), (1.5, 1.5, 0.012), "S_Marble", 0.5),
        ],
    )
    reg(
        "Stairs",
        [box((0, i * 0.42, -0.3 + i * 0.11), (2.2, 0.24 + 0 * i, 0.3 + i * 0.11), "S_Marble", 0.5) for i in range(8)],
    )
    ob = [
        box((0, 0, 0.15), (1.0, 1.0, 0.35), "S_Marble", 0.5),
        box((0, 0, 0.6), (0.72, 0.72, 0.18), "S_Marble", 0.5),
        box((0, 0, 3.0), (0.45, 0.45, 2.3), "S_Marble", 0.5, taper=0.35),
    ]
    ob.append(
        flat(
            [
                [np.array([x1, y1, 5.3]) * [0.65, 0.65, 1], np.array([x2, y2, 5.3]) * [0.65, 0.65, 1], (0, 0, 5.95)]
                for (x1, y1), (x2, y2) in (
                    ((-0.45, -0.45), (0.45, -0.45)),
                    ((0.45, -0.45), (0.45, 0.45)),
                    ((0.45, 0.45), (-0.45, 0.45)),
                    ((-0.45, 0.45), (-0.45, -0.45)),
                )
            ],
            "S_Gold",
            1,
        )
    )
    for i in range(4):
        R = rotz(i * np.pi / 2)
        ob += [
            m
            for z in (1.6, 2.5, 3.4, 4.2)
            for m in [
                star(
                    R @ np.array([0, -0.47 + (z - 0.7) * 0.034, z]),
                    0.16,
                    "M_RuneBlue",
                    R @ np.array([0, -1, 0.0]),
                    pts=4,
                    inner=0.25,
                    h=0.1,
                )
            ]
        ]
    reg("Obelisk", ob)
    al = [
        lathe(
            [
                (2.6, -0.3),
                (2.6, 0.15),
                (2.4, 0.22),
                (2.2, 0.22),
                (2.2, 0.42),
                (2.0, 0.48),
                (0.9, 0.48),
                (0.8, 0.6),
                (0.62, 0.7),
                (0.55, 1.15),
                (0.85, 1.32),
                (0.85, 1.42),
                (0.0, 1.42),
            ],
            "S_Marble",
            16,
            0.5,
            smooth=False,
        ),
        lathe([(2.3, 0.225), (2.26, 0.25), (2.22, 0.225)], "M_RuneBlue", 32, 1),
        torus((0, 0, 1.36), 0.86, 0.035, "S_Gold", (0, 0, 1), 36, 6),
    ]
    reg("Altar", al)
    arena = [
        lathe([(22, -3.5), (22, -0.35), (21.6, -0.25), (21, -0.25), (21, 0.0), (0, 0.0)], "M_ArenaStone", 48, 0.25),
        lathe([(20.4, 0.01), (20.2, 0.035), (19.9, 0.035), (19.7, 0.01)], "S_Gold", 64, 0.5),
        lathe([(12.4, 0.01), (12.3, 0.03), (12.1, 0.03), (12.0, 0.01)], "M_RuneRed", 64, 0.5),
        lathe([(6.4, 0.01), (6.3, 0.03), (6.0, 0.03), (5.9, 0.01)], "S_Gold", 48, 0.5),
    ]
    for i in range(8):
        t = i / 8 * 6.283
        d = np.array([np.cos(t), np.sin(t), 0])
        arena += [beam(d * 6.3 + [0, 0, 0.012], d * 12.1 + [0, 0, 0.012], (0.1, 0.012), "M_RuneRed")]
    reg("BossArena", arena)
    sp = [
        shard(
            (np.cos(a) * 0.5, np.sin(a) * 0.5, -0.4),
            (np.cos(a) * 0.5, np.sin(a) * 0.5, 1),
            2.2 + 1.6 * (i % 3),
            0.34 + 0.1 * (i % 2),
            "M_CrystalRed",
        )
        for i, a in enumerate(np.linspace(0, 6.283, 6)[:-1])
    ] + [shard((0, 0, -0.5), (0.05, 0, 1), 5.6, 0.62, "M_CrystalRed")]
    reg("CrystalSpire", sp)
    sb = [
        shard(
            (np.cos(a) * 0.3, np.sin(a) * 0.3, -0.2),
            (np.cos(a) * 0.55, np.sin(a) * 0.55, 1),
            0.7 + 0.55 * (i % 3),
            0.12 + 0.04 * (i % 2),
            "M_CrystalBlue",
        )
        for i, a in enumerate(np.linspace(0, 6.283, 8)[:-1])
    ] + [shard((0, 0, -0.2), (0, 0.05, 1), 1.9, 0.2, "M_CrystalBlue")]
    reg("CrystalCluster", sb)
    th = [
        box((0, 0, 0.3), (2.4, 1.8, 0.35), "M_ArenaStone", 0.5),
        box((0, 0, 0.8), (1.8, 1.3, 0.25), "M_ArenaStone", 0.5),
        box((0, 0.2, 1.5), (0.9, 0.8, 0.5), "M_ArenaStone", 0.5),
        box((0, 1.0, 3.2), (1.1, 0.22, 2.2), "M_ArenaStone", 0.5, taper=0.2),
    ] + [box((s * 1.05, 0.1, 1.9), (0.18, 0.85, 0.9), "M_ArenaStone", 0.5) for s in (1, -1)]
    for s in (1, -1):
        th += [
            curve(
                [(s * 0.7, 1.0, 4.9), (s * 1.6, 1.0, 5.4), (s * 2.0, 0.95, 6.4), (s * 1.6, 0.8, 7.4)],
                0.22,
                "S_Gold",
                (1, 0.9, 0.6, 0.05),
                18,
            ),
            curve([(s * 1.0, 1.0, 4.0), (s * 1.9, 1.0, 4.3), (s * 2.3, 0.9, 5.0)], 0.15, "S_Gold", (1, 0.8, 0.05), 14),
        ]
    th += [
        facet((0, 0.72, 4.4), 0.42, "M_CrystalRed", (0, -1, 0), elong=1.4),
        torus((0, 0.76, 4.4), 0.52, 0.07, "S_Gold", sy=1.4),
    ]
    reg("Throne", th)
    gt = [box((s * 3.0, 0, 3.2), (0.9, 0.9, 3.6), "M_ArenaStone", 0.5, taper=0.12) for s in (1, -1)] + [
        box((0, 0, 7.1), (4.2, 0.8, 0.6), "M_ArenaStone", 0.5)
    ]
    for s in (1, -1):
        gt += [
            curve(
                [(s * 3.6, 0, 7.5), (s * 4.6, 0, 8.4), (s * 4.7, 0, 9.8), (s * 3.9, 0, 11.0)],
                0.34,
                "S_Gold",
                (1, 0.9, 0.6, 0.05),
                18,
            ),
            shard((s * 3.0, -0.95, 3.0), (0, -0.3, 1), 1.4, 0.2, "M_CrystalRed"),
        ]
    reg("EclipseGate", gt)


def rocks():
    for i, (n, sz) in enumerate(
        (
            ("RockA", (1.0, 0.8, 0.65)),
            ("RockB", (0.75, 0.95, 0.85)),
            ("RockC", (1.35, 0.9, 0.55)),
            ("RockD", (0.55, 0.5, 0.42)),
        )
    ):
        reg(
            n,
            [rock((0, 0, sz[2] * 0.55), sz, "G_Rock", 60 + i, sub=4, amp=0.2, uvs=0.3)],
            [rock((0, 0, sz[2] * 0.55), sz, "G_Rock", 60 + i, sub=2, amp=0.2, uvs=0.3)],
            kind="rock",
        )
    for i, (n, sz) in enumerate(
        (("CliffA", (5.5, 3.2, 6.5)), ("CliffB", (3.8, 3.4, 8.5)), ("CliffC", (7.5, 3.6, 4.6)))
    ):
        reg(
            n,
            [rock((0, 0, sz[2] * 0.45), sz, "G_Rock", 80 + i, sub=5, amp=0.3, facet_=0.7, f=7, uvs=0.12)],
            [rock((0, 0, sz[2] * 0.45), sz, "G_Rock", 80 + i, sub=3, amp=0.3, facet_=0.7, f=7, uvs=0.12)],
            kind="rock",
        )
    M = rock((0, 0, -3.2), (7.5, 6.5, 5.4), "G_Rock", 95, sub=5, amp=0.32, facet_=0.55, f=6, uvs=0.12)
    z = M.V[:, 2]
    k = np.clip((-z - 0.5) / 8, 0, 1)
    M.V[:, :2] *= (1.12 - 0.85 * k**1.2)[:, None]
    M.V[:, 2] = np.where(z > 0, z * 0.22, z * 1.35)
    M.N = vnormals(M.V, M.F)
    top = M.N[:, 2] > 0.62
    F = M.F
    tf = top[F].all(1) & (M.V[F][:, :, 2].mean(1) > -0.8)
    A = Mesh(M.V, F[~tf], "G_Rock", M.UV, M.N)
    B = Mesh(M.V + [0, 0, 0.02], F[tf], "G_Grass", M.V[:, :2] * 0.3, M.N)
    reg("FloatingIsland", [A, B], kind="rock")


def statue():
    """marble goddess statue from Lyra posed with a raised sword, decimated"""
    from rig import Puppet, solve, weapon_attach
    import weapons as WP
    import clips2 as CL

    P = Puppet(ART + "/out/pkl/Lyra.pkl")
    c = {x.name: x for x in CL.C}["SwordUlt"]
    D, pos = solve(c.pose(1.1))
    ms = P.pose(D, pos) + weapon_attach(WP.sword())(D, pos)
    keep = [
        m
        for m in ms
        if m.mat not in ("eye", "lash", "crease", "brow", "mouth", "mline", "lipsh", "gem") and m.ol.max() > 0
    ]
    V = np.concatenate([m.V for m in keep])
    o = 0
    Fs = []
    for m in keep:
        Fs.append(m.F + o)
        o += len(m.V)
    V, F = simplify(V, np.concatenate(Fs), 26000)
    V = V * 2.4 + [0, 0, 1.28]
    M = buv(Mesh(V, F, "S_Marble"), 0.3)
    reg(
        "Statue",
        [
            M,
            lathe(
                [
                    (1.7, -0.3),
                    (1.7, 0.25),
                    (1.5, 0.35),
                    (1.35, 0.4),
                    (1.25, 0.95),
                    (1.45, 1.1),
                    (1.45, 1.25),
                    (0.0, 1.25),
                ],
                "S_Marble",
                12,
                0.5,
                smooth=False,
            ),
            torus((0, 0, 1.05), 1.36, 0.04, "S_Gold", (0, 0, 1), 36, 6),
        ],
    )


def build_all():
    broad("TreeOak", "F_LeafGreen", "S_Bark", 1)
    broad("TreeOakB", "F_LeafGreen", "S_Bark", 7, H=7.4, r0=0.3, spread=3.1, crown=2.1, nleaf=760, size=0.64, nb=8)
    broad("TreeBlossom", "F_Blossom", "S_Bark", 3, H=5.2, r0=0.24, spread=3.0, crown=1.7, nleaf=760, size=0.56, nb=8)
    broad(
        "TreeSilver",
        "F_LeafTeal",
        "S_BarkSilver",
        11,
        H=7.6,
        r0=0.19,
        spread=1.9,
        crown=1.55,
        nleaf=560,
        size=0.56,
        nb=7,
    )
    broad("TreeGold", "F_LeafGold", "S_Bark", 15, H=6.0, r0=0.25, spread=2.6, crown=1.75, nleaf=620)
    pine("TreePine", 21)
    pine("TreePineSnow", 25, 10.5, True)
    crystal_tree("TreeAsh", 31)
    r = np.random.RandomState(2)
    reg(
        "Bush",
        [
            leafcards(
                [(0, 0, 0.35), (0.45, 0.2, 0.3), (-0.4, 0.25, 0.28), (0.05, -0.42, 0.27)],
                [0.55, 0.42, 0.42, 0.4],
                150,
                0.34,
                "F_Bush",
                3,
                hz=(0, 1.2),
                sway=(0.05, 0.6),
            )
        ],
        [
            leafcards(
                [(0, 0, 0.35), (0.3, 0.1, 0.3)], [0.62, 0.55], 40, 0.55, "F_Bush", 3, hz=(0, 1.2), sway=(0.05, 0.6)
            )
        ],
        col="none",
        kind="bush",
    )
    grass("GrassA", "F_GrassBlade", 1)
    grass("GrassB", "F_GrassBlade", 2, 26, 0.74, 0.022, 0.4, 0.6)
    grass("GrassMeadow", "F_GrassMeadow", 3, 32, 0.6, 0.019, 0.42, 0.55)
    grass("GrassAsh", "F_GrassAsh", 4, 18, 0.44, 0.024, 0.4, 0.7)
    grass("GrassSnow", "F_GrassSnow", 5, 16, 0.3, 0.02, 0.4, 0.5)
    flower("FlowerWhite", "M_PetalWhite", "M_PetalYellow", 1)
    flower("FlowerBlue", "M_PetalBlue", "M_PetalWhite", 2)
    flower("FlowerPink", "M_PetalPink", "M_PetalYellow", 3)
    flower("FlowerGlow", "M_GlowPetal", "M_PetalWhite", 4, n=5, pr=0.075, np_=6)
    mushroom()
    fern()
    rocks()
    house("HouseCottageA", 3.0, 2.6, 1, "S_RoofRed", 1)
    house("HouseCottageB", 3.4, 2.7, 1, "S_RoofBlue", 2, wing=True)
    house("HouseTownA", 3.6, 3.0, 2, "S_RoofRed", 3)
    house("HouseTownB", 3.2, 3.6, 2, "S_RoofGreen", 4)
    house("GuildHall", 5.6, 4.0, 2, "S_RoofBlue", 5, wing=True)
    tower("MageTower", 2.1, 7.0, "S_RoofBlue", 6)
    windmill()
    props()
    ruins()
    statue()
    return ASSETS


EM = {
    "M_Window": ("#ffd98a", 0.8, 0, "#ffb95a", 900),
    "M_Shutter": ("#3f7a72", 0.3, 0, None, 0),
    "M_Door": ("#7a4a2a", 0.3, 0, None, 0),
    "M_PetalRed": ("#e8483f", 0.2, 0, None, 0),
    "M_PetalYellow": ("#ffd452", 0.2, 0, None, 0),
    "M_PetalWhite": ("#fffaf2", 0.2, 0, None, 0),
    "M_PetalBlue": ("#6f9bff", 0.2, 0, None, 0),
    "M_PetalPink": ("#ff9fc4", 0.2, 0, None, 0),
    "M_GlowPetal": ("#9fe8ff", 0.3, 0, "#6fdcff", 1500),
    "M_LeafFlat": ("#6fae48", 0.2, 0, None, 0),
    "M_FruitOrange": ("#ff9d3a", 0.4, 0, None, 0),
    "M_LampGlow": ("#ffe2a6", 0.7, 0, "#ffc46a", 6000),
    "M_Stem": ("#efe6d2", 0.2, 0, None, 0),
    "M_GlowCap": ("#7fe9e0", 0.5, 0, "#4fe0d8", 1200),
    "M_CrystalBlue": ("#7fd4ff", 0.92, 0, "#38a8ff", 1800),
    "M_CrystalRed": ("#ff6a5a", 0.92, 0, "#ff3a2a", 1500),
    "M_RuneBlue": ("#8fe6ff", 0.6, 0, "#49c8ff", 5000),
    "M_RuneRed": ("#ff8a6a", 0.6, 0, "#ff4a2a", 4500),
    "M_ChestWood": ("#8a3d2c", 0.35, 0, None, 0),
}
TX = {
    "M_ArenaStone": ("S_StoneBrick", "#6a6072"),
    "S_AshBark": ("S_Bark", "#5a5060"),
    "F_PineSnow": ("F_Pine", "#eaf6ff"),
    "M_Banner": ("S_Banner", "#ffffff"),
}


def pmats():
    from PIL import Image

    d = {}
    T = ART + "/env/Textures/"
    used = set((m.mat for a in ASSETS.values() for l in a["lods"] for m in l))
    for n in used:
        if n in EM:
            c = EM[n]
            d[n] = mat("cloth", c[0], emis=0.6 if c[3] else 0)
        else:
            t, col = TX.get(n, (n, "#ffffff"))
            d[n] = mat(
                "cloth",
                col,
                tex=np.asarray(Image.open(T + t + "_A.png").convert("RGBA")).copy(),
                cull=0 if n[0] == "F" else 1,
                spec=0.2,
                rim=0.1,
            )
    return d


if __name__ == "__main__":
    import time

    t = time.time()
    build_all()
    for k, a in ASSETS.items():
        for i, l in enumerate(a["lods"]):
            if a["kind"] not in ("tree", "grass", "bush"):
                nt = sum((len(m.F) for m in l))
                if nt < 90000:
                    sw = [getattr(m, "sw", None) for m in l]
                    ao_bake(l, 40, 360, bias=0.02)
    pickle.dump(ASSETS, open(OUT + "/env.pkl", "wb"))
    print(len(ASSETS), time.time() - t)
    print({k: [sum((len(m.F) for m in l)) for l in a["lods"]] for k, a in ASSETS.items()})
