"""Reusable costume pieces shared by several characters."""

from charbase import *

SHARP = dict(
    up=[(1.85, -2.3), (2.25, -1.2), (3.05, -0.42), (4.05, -0.22), (4.95, -0.55), (5.55, -1.12)],
    lo=[(1.85, -2.3), (2.3, -2.78), (3.05, -3.06), (3.95, -2.98), (4.85, -2.25), (5.55, -1.12)],
    blink=[(1.85, -2.38), (2.35, -2.68), (3.1, -2.92), (4.0, -2.86), (4.9, -2.4), (5.6, -1.66)],
    iris=(3.52, -1.72, 1.25, 1.55),
)
SOFT = dict(
    up=[(1.72, -1.95), (2.12, -0.9), (2.95, -0.12), (3.95, -0.12), (4.8, -0.86), (5.25, -1.88)],
    lo=[(1.72, -1.95), (2.1, -2.72), (2.9, -3.22), (3.8, -3.26), (4.65, -2.8), (5.25, -1.88)],
    iris=(3.36, -1.64, 1.33, 1.68),
)
CALM = dict(
    up=[(1.75, -2.15), (2.2, -1.18), (3.05, -0.52), (4.05, -0.46), (4.92, -0.92), (5.45, -1.58)],
    lo=[(1.75, -2.15), (2.2, -2.74), (3.0, -3.06), (3.92, -3.02), (4.8, -2.48), (5.45, -1.58)],
    iris=(3.44, -1.72, 1.27, 1.56),
)


def tail_hair(
    base,
    dir0,
    n,
    length,
    w=2.4,
    spread=5.5,
    drop=1.0,
    out=6.0,
    seed=1,
    wave=0.9,
    wl=1.1,
    mat="hair",
    back=0.0,
    tipc=2.0,
    thick=1.0,
    lenv=0.18,
):
    """bunch of locks leaving a tie point (head cm space) then falling. returns locks and centre line"""
    rng = np.random.RandomState(seed)
    b = np.asarray(base, float)
    d = norm(dir0)
    s = norm(np.cross(d, (0, 0, 1)))
    u = np.cross(s, d)
    L = []

    def path(ox, oy, ln, k=1.0):
        return [
            b,
            b + d * 2.2 + (s * ox + u * oy) * 0.35,
            b + d * (out * 0.75) + (s * ox + u * oy) * 0.8 + [0, 0, 0.8],
            b + d * out + (s * ox + u * oy) * 1.05 + [0, -back * 0.1, -ln * 0.14],
            b + d * (out * 1.02) + (s * ox + u * oy) * 1.15 + [0, -back * 0.4, -ln * 0.42],
            b + d * (out * 0.92) + (s * ox + u * oy) * 1.0 + [0, -back * 0.75, -ln * 0.74],
            b + d * (out * 0.8) + (s * ox * 0.8 + u * oy * 0.8) + [tipc * np.sign(d[0] + 1e-06), -back, -ln],
        ]

    for i in range(n):
        a = i / n * 2 * np.pi + rng.rand() * 0.4
        r = spread * (0.55 + 0.45 * rng.rand()) if i < n * 0.7 else spread * 0.25
        ln = length * (1 - lenv * rng.rand())
        L.append(
            lock(
                path(np.cos(a) * r, np.sin(a) * r, ln),
                w * (0.85 + 0.4 * rng.rand()) * thick,
                n=int(16 + length / 3.4),
                root=0.3,
                peak=0.42,
                tip=2.0,
                seed=seed * 7 + i,
                wave=wave,
                wl=wl * ln / 40,
                th=0.36,
                mat=mat,
                sph=0.35,
                dens=1.1,
            )
        )
    return (L, np.array(path(0, 0, length)))


def tail_chain(name, line, joints=5, skip=0.12):
    q = spline(line, 60)
    q = q[int(60 * skip) :]
    return (name, "Head", np.array([hw(*p) for p in resample(q, joints + 1)]))


def rose(c, r, m, axis, leaf=None, layers=3):
    ax = norm(axis)
    u = norm(np.cross(ax, (0, 0, 1)) if abs(ax[2]) < 0.9 else np.cross(ax, (1, 0, 0)))
    v = np.cross(ax, u)
    out = []
    c = np.asarray(c, float)
    for l in range(layers):
        k = 3 + l * 2
        R = r * (0.35 + 0.33 * l)
        for i in range(k):
            a = (i + l * 0.5) / k * 2 * np.pi
            d = np.cos(a) * u + np.sin(a) * v
            t = np.cross(ax, d)
            gu = np.linspace(-1, 1, 7)
            gv = np.linspace(0, 1, 5)
            G = np.zeros((5, 7, 3))
            for j, q in enumerate(gv):
                wd = R * 0.95 * np.sin(np.clip(0.25 + q * 0.62, 0, 1) * np.pi) ** 0.6
                G[j] = (
                    c
                    + d * (R * (0.25 + 0.85 * q**1.4) - np.abs(gu)[:, None] ** 2 * R * 0.28)
                    + t * (gu[:, None] * wd)
                    + ax * (r * (0.62 - 0.16 * l) * (1 - 0.35 * q**2) * 1.0 + (q - 0.5) * r * (0.35 - 0.28 * l))
                )
            M = loft(G, m, False, ol=0.5, tag="rose")
            if (M.N * (M.V - c)).sum() < 0:
                M.F = M.F[:, ::-1].copy()
                M.N = -M.N
            out.append(solidify(M, r * 0.03))
    out.append(ell_mesh(c + ax * r * 0.45, (r * 0.3, r * 0.3, r * 0.3), m))
    if leaf:
        for a in (0.4, 2.3, 4.3):
            d = np.cos(a) * u + np.sin(a) * v
            out.append(leafm(c + d * r * 0.7, d, ax, r * 0.9, r * 0.36, leaf))
    return out


def leafm(p, d, n, L, w, m, cup=0.18):
    d = norm(d)
    n = norm(np.asarray(n, float) - d * np.dot(n, d))
    s = np.cross(n, d)
    t = np.linspace(0, 1, 9)
    q = np.linspace(-1, 1, 5)
    G = np.array(
        [
            p
            + d * (L * a)
            + s[None] * (q[:, None] * w * np.sin(np.pi * min(a**0.75, 1)) ** 0.9)
            + n * (np.abs(q)[:, None] * w * cup + L * 0.1 * np.sin(a * np.pi))
            for a in t
        ]
    )
    M = loft(G, m, False, ol=0.5, tag="leaf")
    if (M.N @ n).sum() < 0:
        M.F = M.F[:, ::-1].copy()
        M.N = -M.N
    return solidify(M, 0.0012)


def pearls(pts, r, m, n=None, closed=False):
    L = np.linalg.norm(np.diff(np.asarray(pts), axis=0), axis=1).sum()
    n = n or max(3, int(L / (r * 2.05)))
    return [ell_mesh(p, (r, r, r), m, nu=8, nv=6) for p in resample(spline(np.asarray(pts, float), 80), n, closed)]


def crescent(c, R, m, axis, up=(0, 0, 1), rot=0, w=0.32, th=0.1, open_=0.18, n=30, elong=1.0):
    ax = norm(axis)
    v = norm(np.asarray(up, float) - ax * np.dot(up, ax))
    u = np.cross(v, ax)
    a = np.linspace(open_ * np.pi, (2 - open_) * np.pi, n) + np.pi / 2 + rot
    P = np.asarray(c) + (np.cos(a)[:, None] * u + np.sin(a)[:, None] * v * elong) * R
    s = np.sin(np.linspace(0, np.pi, n)) ** 0.8 + 0.03
    return sweep(
        P,
        ellprof(R * th, R * w * 0.5, 8, 2.2),
        m,
        up=np.tile(ax, (n, 1)),
        scale=np.stack([s * 0.6 + 0.4 * s, s], 1),
        ol=0.6,
    )


def gloves(C, t0, m, off=0.0018, trimm="gold", w=0.0045, sig=0, z_uv=None):
    """fitted arm covers from arm parameter t0 (0 shoulder,1 elbow,2 wrist) down to the wrist"""
    F = C.F
    at = lambda V: np.where(
        (np.abs(V[:, 0]) - SH[0]) * ARM[0] + (V[:, 2] - SH[2]) * ARM[2] < 0.262,
        ((np.abs(V[:, 0]) - SH[0]) * ARM[0] + (V[:, 2] - SH[2]) * ARM[2]) / 0.262,
        1 + (np.stack([np.abs(V[:, 0]), V[:, 1], V[:, 2]], 1) - EL) @ FA / 0.232,
    )
    out = []
    M, bd = F.shell(
        off,
        (0.1, -0.12, 0.96),
        (0.58, 0.12, 1.42),
        [lambda V: at(V) - t0, lambda V: 2.02 - at(V), lambda V: V[:, 0] - 0.13],
        m,
        4200,
        sig=sig,
    )
    M.UV = np.stack([np.arctan2(M.V[:, 1] - 0.01, M.V[:, 2] - 1.2) / 6.28 + 0.5, 1 - (at(M.V) - t0) / (2.02 - t0)], 1)
    out.append(skin(M))
    if trimm:
        out += trim(bd[0], w, 0.0024, trimm, C.B, off=off)
    C.add(out, mir(out))
    C.glove_t = at
    return at


def push_out(B, V, m, it=2):
    """move points that sit inside (or too close to) the body to distance m outside of it"""
    V = np.array(V, float)
    sh = V.shape
    V = V.reshape(-1, 3)
    for _ in range(it):
        d = B.suit(V)
        k = d < m
        if not k.any():
            break
        V[k] += grad(B.suit, V[k], 0.002) * (m - d[k])[:, None]
    return V.reshape(sh)


def cape(
    F,
    z0,
    L,
    mat,
    span=(95, 265),
    off=0.03,
    folds=7,
    amp=0.022,
    prof=None,
    hem=None,
    nu=90,
    nv=22,
    seed=1,
    r0=None,
    over=None,
    sh=1.0,
):
    """cape hanging from the shoulders at the back. starts on the neck base and rolls over the shoulder line"""
    th = np.radians(np.linspace(span[0], span[1], nu))
    G = np.zeros((nv, nu, 3))
    rng = np.random.RandomState(seed)
    pj = rng.rand(3) * 6.28
    h = np.ones(nu) if hem is None else hem(np.degrees(th))
    t = np.linspace(0, 1, nv)
    a = np.abs(np.degrees(th) - 180) / 90
    xk = np.sin(th)
    yk = -np.cos(th)
    top = np.stack([xk * (0.078 + 0.062 * a**1.5), 0.01 + yk * 0.062 + 0.0 * a, z0 - 0.012 * a**2], 1)
    sho = np.stack([xk * (0.135 + 0.035 * a) * sh, 0.03 + yk * 0.068 + 0.012, z0 - 0.05 - 0.018 * a], 1)
    for i, q in enumerate(t):
        if q < 0.14:
            k = q / 0.14
            P = top * (1 - k) ** 2 + 2 * k * (1 - k) * ((top + sho) / 2 + [0, 0.018, 0.018]) + sho * k**2
        else:
            k = (q - 0.14) / 0.86
            fl = 1 + 0.55 * k**1.2
            P = sho * [fl, 1, 1] + np.stack([0 * th, (0.03 + 0.11 * k**1.2) * np.ones(nu), -L * h * k], 1)
            w = np.cos(th * folds + pj[0]) + 0.35 * np.cos(th * folds * 2 + pj[1])
            P[:, 1] += amp * k**0.8 * w
            P[:, 0] += amp * 0.5 * k * np.sin(th * folds + pj[0])
            zc = np.clip(P[:, 2], 0.02, 1.4)
        if q >= 0.14:
            rb = F.radius(np.pi, zc)
            P[:, 1] = np.maximum(P[:, 1], np.sqrt(np.maximum(rb**2 - (P[:, 0] * 0.55) ** 2, 0)) + 0.01 + off)
        G[i] = P
    G = push_out(F.B, G, 0.006)
    M = loft(G, mat, False, tag="cape")
    if M.N[:, 1].sum() < 0:
        M.F = M.F[:, ::-1].copy()
        M.N = -M.N
    M.G = G
    M.th = th
    return M


def cape_rig(M, n=5, joints=5, name="Cape", start=0.16):
    G = M.G
    nv, nu = G.shape[:2]
    return [
        ("%s%d" % (name, i), "UpperChest", resample(G[int(nv * start) :, int((i + 0.5) / n * nu)], joints + 1))
        for i in range(n)
    ]


def lining(M, mat, d=0.0022):
    L = M.copy()
    L.F = L.F[:, ::-1].copy()
    L.V = L.V - M.N * d
    L.N = -M.N
    L.mat = mat
    L.ol[:] = 0
    return L


def rimtrim(M, m, a=0.0024, b=0.0042, sides=True, bottom=True, W=None, every=1):
    G = M.G
    nv, nu = G.shape[:2]
    closed = len(M.V) != nv * nu
    N = M.N.reshape(nv, -1, 3)[:, :nu]
    if closed:
        P, U = (G[-1], N[-1])
    elif sides:
        P = np.concatenate([G[:, 0], G[-1, 1:-1], G[::-1, -1]])
        U = np.concatenate([N[:, 0], N[-1, 1:-1], N[::-1, -1]])
    else:
        P, U = (G[-1], N[-1])
    return sweep(P, ellprof(a, b, 6, 2.5), m, up=U, closed=closed, tag="trim", ol=0.5)


def fur(P, up, r, m, n=60, seed=1, L=1.6, closed=True):
    """fluffy collar made of many short locks around a closed line (world space)"""
    rng = np.random.RandomState(seed)
    out = []
    Q = resample(P, n, closed)
    U = resample(up, n, closed)
    T, N, B = frames(Q, U, closed)
    for i in range(n):
        for k in range(5):
            a = (k - 2) * 0.62 + rng.rand() * 0.3
            d = norm(N[i] * np.cos(a) + B[i] * np.sin(a) + T[i] * (rng.rand() - 0.5) * 1.1)
            p0 = Q[i] - d * r * 0.25
            p1 = Q[i] + d * r * (0.7 + 0.3 * rng.rand())
            p2 = p1 + (d * 0.45 + np.array([0, 0, -0.55]) + T[i] * (rng.rand() - 0.5) * 0.8) * r * L * 0.5
            q = [(x - HC) * [100 / HS, -100 / HS, 100 / HS] for x in (p0, p1, p2)]
            q = [np.array([x[0], x[1], x[2]]) for x in q]
            M = lock(
                q,
                r * 100 / HS * 0.36,
                n=6,
                root=0.8,
                peak=0.3,
                tip=1.6,
                m=5,
                up=d + 0.001,
                seed=i + k,
                th=0.5,
                sph=0,
                mat=m,
                tag="fur",
            )
            M.N = norm(M.N * 0.5 + np.tile(d, (len(M.V), 1)))
            M.ol *= 0.6
            out.append(M)
    return merge(out)


def ruffle(P, up, w, m, waves=30, amp=0.008, down=(0, 0, -1), closed=True, nv=5, flare=0.5, tag="ruffle", nper=8):
    """gathered frill along a closed line"""
    n = waves * nper
    Q = resample(P, n, closed)
    U = norm(resample(up, n, closed))
    dn = norm(np.asarray(down, float))
    a = np.arange(n) / nper * 2 * np.pi
    G = np.zeros((nv, n, 3))
    for i, t in enumerate(np.linspace(0, 1, nv)):
        G[i] = Q + dn * w * t * (1 - 0.12 * flare) + U * (flare * w * t**1.3 + amp * t**0.8 * np.cos(a))[:, None]
    M = loft(G, m, closed, tag=tag, ol=0.6)
    s = (
        M.N
        * np.repeat(np.concatenate([U, U[:1]]) if closed else U, 1, 0)[np.tile(np.arange(n + (1 if closed else 0)), nv)]
    ).sum()
    if s < 0:
        M.F = M.F[:, ::-1].copy()
        M.N = -M.N
    M.G = G
    M.UV[:, 0] *= waves
    return M


def tights(C, m, top=1.0, bottom=0.05, tris=9000, off=0.0016):
    M, bd = C.F.shell(
        off,
        (-0.2, -0.2, max(bottom, 0.0)),
        (0.2, 0.19, top + 0.01),
        [lambda V: top - V[:, 2], lambda V: V[:, 2] - bottom],
        m,
        tris,
        sig=0,
    )
    return skin(M)


def shorts(C, m, z0=0.826, z1=0.97, off=0.003):
    M, bd = C.F.shell(
        off,
        (-0.2, -0.19, z0 - 0.06),
        (0.2, 0.19, z1 + 0.03),
        [lambda V: V[:, 2] - z0, lambda V: z1 - V[:, 2]],
        m,
        5000,
        sig=0.6,
    )
    return skin(M)


def bodice(
    C, ztop, m, off=0.0042, cut=0.108, sl=0.25, uv=(0.97, 1.31), z0=0.838, tris=9000, sig=2.2, trimm="gold", w=0.0052
):
    M, bd = C.F.shell(
        off,
        (-0.2, -0.19, z0 - 0.06),
        (0.2, 0.19, 1.4),
        [
            lambda V: ztop(V) - V[:, 2],
            not_arm(cut, sl),
            lambda V: V[:, 2] - (z0 + np.maximum(np.abs(V[:, 0]) - 0.02, 0) * 0.62),
        ],
        m,
        tris,
        sig=sig,
        uv=lambda V: cyl_uv(V, *uv),
    )
    C.add(skin(M))
    if trimm:
        C.add(trim(bd[0], w, 0.0032, trimm, C.B, off=off))
    return bd


def ztab(d, z):
    return lambda V: np.interp(np.degrees(np.abs(theta(V))), d, z)


def hide_std(zt, stock=0.69, torso=True, extra=None):

    def f(V):
        x = np.abs(V[:, 0])
        r = np.where((V[:, 2] < 1.03) & (x < 0.3) & (V[:, 2] > 0.85), -1, np.where(V[:, 2] < stock, -1, 0.1))
        if torso:
            r = np.where((V[:, 2] > 1.0) & (V[:, 2] < zt(V) - 0.012) & (x < 0.104), -1, r)
        if extra is not None:
            r = np.minimum(r, extra(V))
        return r

    return f


def front(F, x, z, off=0.004):
    return np.array([x, 0.01 - np.sqrt(max(F.radius(np.arctan2(x, 0.1), z).item() ** 2 - x * x, 0)) - off, z])


def backbow(
    C, m, s=0.105, z=1.05, tail=0.5, gem="gem", tw=(0.014, 0.026, 0.032, 0.036, 0.04), pre="BowTail", spreadx=0.09
):
    F = C.F
    bk = F.radius(np.pi, z).item() + 0.01 + 0.014
    C.add([rigid(q, "Spine") for q in bow((0, bk, z), s, m, axis=(0, 1, 0.1), tails=0, gem=gem)])
    for i, sg in enumerate((1, -1)):
        k = np.linspace(0, 1, 5)
        pts = np.stack([sg * (0.012 + spreadx * k**0.8), bk + 0.004 + 0.09 * k**0.8, z - 0.005 - tail * k], 1)
        R = ribbon(pts, list(tw), m, (0, 1, 0.1), n=22, notch=0.022, tag="tail")
        c = [("%s%d" % (pre, i), "Spine", resample(spline(pts, 30), 5))]
        C.chains += c
        R.W = chain_weights(R.V, c, start_soft=0.01)
        C.add(R)


def headgear(C, ms):
    C.add([rigid(m, "Head") for m in ms])


def finish(C, nm, face=True):
    C.bake()
    C.shot(OUT + f"/{nm}_full.png", (12, 40, 180), W=560, H=1180)
    C.shot(OUT + f"/{nm}_face.png", (0, 32), W=620, H=720, target=(0, 0, 1.5), fov=13, dist=2.2)
    C.dump()
    print(nm, C.tris(), len(C.ms))


def pauldron(m="gold", trimm="gold", gem="gem", n=3, r=0.056, m2=None, sharp=0.16, span=98, grow=0.1):
    """layered shoulder armour for the left arm (mirror for right)"""
    d = ARM
    sd = norm(np.cross(d, (0, 1, 0)))
    up = -sd if (-sd)[2] > 0 else sd
    fw = np.array([0, -1.0, 0])
    out = []
    nu, nv = (25, 8)
    for i in range(n):
        t0 = -0.16 + i * 0.19
        t1 = t0 + 0.3
        ph = np.radians(np.linspace(-span + i * 6, span - i * 6, nu))
        G = np.zeros((nv, nu, 3))
        pk = (1 - np.abs(np.linspace(-1, 1, nu))) ** 1.3
        for j, q in enumerate(np.linspace(0, 1, nv)):
            t = t0 + (t1 - t0 + sharp * pk) * q
            R = (
                r
                * (1 - 0.03 * i)
                * (np.sin(np.clip(0.32 + q * 0.75, 0, 1) * np.pi * 0.5) ** 0.55 if i == 0 else 0.93 + 0.07 * q)
                * (1 + grow * q**2)
            )
            G[j] = (
                SH + d * (0.262 * t)[:, None] + (np.cos(ph)[:, None] * up + np.sin(ph)[:, None] * fw) * R + up * 0.006
            )
        M = loft(G, m if i % 2 == 0 or m2 is None else m2, False, tag="pauldron", ol=0.8)
        c = SH + d * 0.262 * (t0 + t1) / 2
        if ((M.V - c) * M.N).sum() < 0:
            M.F = M.F[:, ::-1].copy()
            M.N = -M.N
        M.G = G
        out.append(solidify(M, 0.003))
        T = rimtrim(M, trimm, 0.0024, 0.0036)
        out.append(T)
    if gem:
        c = SH + d * 0.035 + up * (r + 0.01) + fw * 0.004
        a = norm(up * 0.8 + fw * 0.6)
        c = SH + d * 0.03 + a * (r + 0.008)
        out += [facet(c, 0.016, gem, a, elong=1.2), torus(c - a * 0.001, 0.018, 0.0034, trimm, a)]
    for m_ in out:
        m_.W = {"Shoulder.L": np.full(len(m_.V), 0.5), "UpperArm.L": np.full(len(m_.V), 0.5)}
    return out
