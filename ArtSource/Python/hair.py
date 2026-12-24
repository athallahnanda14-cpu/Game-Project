"""Hair built from tapered locks that follow splines around the head."""

from face import *


def headR(th, z):
    """radius of head section at azimuth th (rad, 0=front, + = character left) and height z cm: returns x,f of surface and outward dir"""
    th = np.asarray(th, float)
    z = np.asarray(z, float)
    zc = np.clip(z, -9.5, 11.5)
    w = np.sqrt(np.maximum(_pw(zc), 0.001))
    c = _pc(zc)
    D = np.where(np.cos(th) > 0, np.sqrt(np.maximum(_pf(zc), 0.001)), np.sqrt(np.maximum(_pb(zc), 0.001)))
    s, k = (np.sin(th), np.cos(th))
    n = 2.25
    r = 1 / ((np.abs(s) / w) ** n + (np.abs(k) / D) ** n) ** (1 / n)
    return (s * r, c + k * r)


from body import _pw, _pf, _pb, _pc


def PT(th, z, d=1.0):
    """point at azimuth degrees, height z, offset d outside the head (cm head space)"""
    t = np.radians(th)
    x, f = headR(t, z)
    zz = np.clip((z - 5.5) / 6.4, 0, 1) ** 1.6
    hx, hf = (np.sin(t) * (1 - zz * 0.8), np.cos(t) * (1 - zz * 0.8))
    return np.array([x + hx * d, f + hf * d, z + zz * d])


def PF(x, z, d=1.0):
    """front projected point"""
    f = surf_front(x, z)
    n = np.array([x / 9.0, 1.0, max(z - 5, 0) / 6])
    n /= np.linalg.norm(n)
    return np.array([x + n[0] * d * 0.6, f + n[1] * d, z + n[2] * d * 0.5])


def surf_front(x, z):
    zc = np.clip(z, -10.5, 11.6)
    w = np.sqrt(_pw(zc))
    q = min(abs(x) / w, 0.97)
    return float(_pc(zc) + np.sqrt(_pf(zc)) * (1 - q**2.25) ** (1 / 2.25))


def PW(x, f, z):
    return np.array([x, f, z], float)


def lock(
    pts,
    w,
    th=0.34,
    n=18,
    root=0.55,
    peak=0.35,
    tip=1.9,
    mat="hair",
    m=8,
    flat=0.3,
    sph=0.55,
    twist=0.0,
    seed=0,
    v0=0.0,
    v1=1.0,
    wave=0,
    wl=1.0,
    up=None,
    tag="hair",
    tipw=0.0,
    lean=0.0,
    dens=1.0,
):
    """tapered lock. w: half width (cm), th: thickness ratio, pts in head cm space"""
    P = spline(np.asarray(pts, float), 160)
    q = np.linspace(0, 1, n) ** dens
    P = np.stack([np.interp(q, np.linspace(0, 1, 160), P[:, i]) for i in range(3)], 1)
    t = q
    if wave:
        d = norm(np.gradient(P, axis=0))
        out = P * [1, 1, 0]
        out = norm(out - [0, -0.5, 0])
        sd = np.cross(d, out)
        ph = seed * 1.7
        P = (
            P
            + sd * (wave * np.sin(t * 2 * np.pi * wl + ph) * t**0.8)[:, None]
            + out * (wave * 0.5 * np.sin(t * 2 * np.pi * wl + ph + 1.5) * t**0.8)[:, None]
        )
    q = np.clip((t - peak) / (1 - peak), 0, 1)
    prof = np.where(t < peak, root + (1 - root) * np.sin(t / peak * np.pi / 2), np.maximum(1 - q**tip, 0) ** 0.82)
    prof = np.maximum(prof, tipw + 0.012)
    W = hw(P[:, 0], P[:, 1], P[:, 2])
    c = np.array([HC[0], HC[1] + 0.005, HC[2] + 0.01])
    o = W - c
    o[:, 2] *= np.clip((P[:, 2] - 2) / 7, 0, 1)
    o[:, 2] += 0.0
    o = norm(o) if up is None else np.tile(np.asarray(up, float), (n, 1))
    T, N, Bn = frames(W, o)
    tw = twist * t + lean
    N, Bn = (N * np.cos(tw)[:, None] + Bn * np.sin(tw)[:, None], Bn * np.cos(tw)[:, None] - N * np.sin(tw)[:, None])
    a = np.arange(m) / m * 2 * np.pi
    cs, sn = (np.cos(a), np.sin(a))
    b = np.sign(cs) * np.abs(cs) ** 0.9
    nn = np.where(sn > 0, sn, sn * flat)
    cm = HS / 100
    hwd = w * prof * cm
    ht = hwd * th * 1.25
    V = (
        W[:, None]
        + Bn[:, None] * (b[None, :, None] * hwd[:, None, None])
        + N[:, None] * (nn[None, :, None] * ht[:, None, None])
        - N[:, None] * (b[None, :, None] ** 2 * (hwd * 0.16)[:, None, None])
    )
    V = V.reshape(-1, 3)
    F = gridfaces(m, n, True)
    F = np.concatenate(
        [
            F,
            [[(n - 1) * m + i, (n - 1) * m + (i + 1) % m, (n - 1) * m + m // 2] for i in range(m)],
            [[(i + 1) % m, i, m // 2] for i in range(m)],
        ]
    ).astype(np.int32)
    L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]
    UV = np.stack(
        [
            np.tile(0.5 + 0.5 * b * (0.42 + 0.1 * (seed * 7 % 5) / 5), n) + seed * 0.137,
            np.repeat(1 - (v0 + (v1 - v0) * t), m),
        ],
        1,
    )
    M = orient(Mesh(V, F, mat, UV, tag=tag, ol=np.repeat(np.clip(prof * 1.6, 0.1, 1), m)), W)
    so = norm(V - c - np.array([0, 0, 0.0]))
    vv = V - c
    vv[:, 2] *= np.where(vv[:, 2] < 0, 0.12, 1)
    so = norm(vv)
    M.N = norm(M.N * (1 - sph) + so * sph)
    M.P = W
    M.T = np.repeat(t, m)
    return M


def cap(B, hairline, off=0.005, mat="hair", h=0.0026):
    """hair shell on the scalp"""
    fn = lambda P: headfn(P, "human" if False else B.ears, eyes=False) - off
    ax, G = grid((-0.115, -0.13, 1.47), (0.115, 0.13, 1.76), h)
    v = fn_noear(G.reshape(-1, 3)).reshape(G.shape[:3]) - off
    V, F = march(v, [a[0] for a in ax], h)
    x = (V[:, 0] - HC[0]) * 100 / HS
    f = -(V[:, 1] - HC[1]) * 100 / HS
    z = (V[:, 2] - HC[2]) * 100 / HS
    th = np.degrees(np.abs(np.arctan2(x, f)))
    hl = np.interp(th, *hairline)
    V, F, _, _ = clip(V, F, (z - hl) * 0.01)
    V, F = simplify(V, F, 3500)
    N = vnormals(V, F)
    x = (V[:, 0] - HC[0]) * 100 / HS
    f = -(V[:, 1] - HC[1]) * 100 / HS
    z = (V[:, 2] - HC[2]) * 100 / HS
    return Mesh(
        V, F, mat, np.stack([np.arctan2(x, f) * 3, 1 - np.clip((11.5 - z) / 60, 0, 1)], 1), N, ol=0.6, tag="hair"
    )


def fn_noear(P):
    x = (P[:, 0] - HC[0]) * 100 / HS
    f = -(P[:, 1] - HC[1]) * 100 / HS
    z = (P[:, 2] - HC[2]) * 100 / HS
    return head_cm(x, f, z) / 100 * HS


HAIRLINE = (
    np.array([0, 25, 45, 62, 78, 95, 115, 140, 180]),
    np.array([7.4, 7.2, 6.0, 3.6, 0.5, 0.2, -4.5, -8.4, -9.0]),
)


def env(th, z, tab):
    """hair envelope for free falling hair. tab rows: z, half width, depth, centre f (head cm)"""
    T = np.asarray(tab, float)
    zz = -T[:, 0]
    W, D, F0 = (np.interp(-z, zz, T[:, i]) for i in (1, 2, 3))
    t = np.radians(th)
    return PW(np.sin(t) * W, F0 + np.cos(t) * D, z)


WH = np.array([0, -2.6, 13.05])
LONG = [
    (-3, 9.0, 10.8, -0.8),
    (-8, 9.4, 10.8, -1.2),
    (-13, 9.8, 10.2, -2.2),
    (-20, 12.0, 8.6, -4.0),
    (-28, 13.6, 7.4, -5.4),
    (-40, 14.2, 7.2, -5.8),
    (-55, 15.6, 8.6, -6.2),
    (-70, 17.4, 10.4, -6.6),
    (-90, 19.5, 12.5, -7.0),
]


def back_hair(
    n,
    layers,
    length,
    w=2.6,
    tab=LONG,
    th0=86,
    wave=0.0,
    wl=1.2,
    seed=1,
    root=(10.6, 0.8),
    vol=1.5,
    tipcurl=0.0,
    lenvar=0.1,
    mat="hair",
    shape=None,
    spread=1.0,
):
    """curtain of locks from crown over the back; length in cm below head centre at the middle"""
    rng = np.random.RandomState(seed)
    out = []
    for li in range(layers):
        k = n - li * 2
        span = 180 - th0
        for i in range(k):
            u = (i + 0.5 * (li % 2)) / (k - 1 + 0.5 * (li % 2)) if k > 1 else 0.5
            th = th0 + (360 - 2 * th0) * u
            a = abs(th - 180) / span
            L = length * (1 - li * 0.16) * (1 + lenvar * (rng.rand() - 0.5) * 2)
            L = L * (shape(a) if shape else 1 - 0.18 * a**2)
            off = vol - li * 0.25
            a0 = np.radians(180 + (th - 180) * 0.9)
            pts = [
                WH + np.array([np.sin(a0) * 0.5, np.cos(a0) * 0.5, 0.0 - li * 0.15]),
                WH + np.array([np.sin(a0) * 3.0, np.cos(a0) * 2.8, -0.62 - li * 0.15]),
                WH + np.array([np.sin(a0) * 5.4, np.cos(a0) * 4.8, -2.15 - li * 0.15]),
                PT(180 + (th - 180) * 0.96, 7.0, off),
                PT(th, 3.0, off + 0.15),
                PT(th, -2.2, off + 0.1),
            ]
            zs = np.linspace(-7, -L, max(4, int(L / 9)))
            for z in zs:
                e = env(th + (rng.rand() - 0.5) * 3, z, tab)
                q = (-z - 7) / max(L - 7, 1)
                e[0] *= 1 + (spread - 1) * q
                e[1] -= tipcurl * q**3
                e[1] += li * 0.5
                pts.append(e)
            out.append(
                lock(
                    pts,
                    w * (1 + 0.25 * (rng.rand() - 0.5)),
                    n=int(17 + L / 3.4),
                    dens=1.45,
                    root=0.22,
                    peak=0.3,
                    tip=2.4,
                    seed=i + li * 13 + seed,
                    wave=wave,
                    wl=wl * L / 40,
                    th=0.3,
                    v1=min(1, 0.35 + L / 90),
                )
            )
    return out


def hair_texture(root, mid, tip, line=None, N=(512, 1024), seed=2, stop=0.55, tipstart=0.72, light=None):
    w, h = N
    s, c = surface(w, h)
    g = cairo.LinearGradient(0, 0, 0, h)
    for t, col in ((0, root), (0.16, mid), (stop, mid), (min(tipstart + 0.18, 0.98), tip), (1, tip)):
        g.add_color_stop_rgba(t, *rgb(col))
    c.set_source(g)
    c.paint()
    rng = np.random.RandomState(seed)
    line = line or root
    light = light or "#ffffff"
    for i in range(150):
        x = rng.rand() * w
        dk = rng.rand() < 0.62
        a = 0.05 + 0.16 * rng.rand() if dk else 0.04 + 0.12 * rng.rand()
        lw = 0.8 + 5.5 * rng.rand() ** 3
        amp = 5 * rng.rand()
        y0 = -20 + (h * 0.5 * rng.rand() if rng.rand() < 0.5 else 0)
        y1 = h * (0.55 + 0.5 * rng.rand())
        for ox in (-w, 0, w):
            c.move_to(x + ox, y0)
            c.curve_to(x + ox + amp, y0 + (y1 - y0) * 0.33, x + ox - amp, y0 + (y1 - y0) * 0.66, x + ox, y1)
            c.line_to(x + ox + lw, y1 - 30)
            c.curve_to(
                x + ox + lw - amp, y0 + (y1 - y0) * 0.66, x + ox + lw + amp, y0 + (y1 - y0) * 0.33, x + ox + lw, y0
            )
            c.close_path()
            c.set_source_rgba(*rgb(line if dk else light, a))
            c.fill()
    return to_np(s)


def bang(rx, rz, tx, tz, w, b=0, d=1.3, s=0, dt=1.05, n=18, mat="hair", x0=None, tipc=0, peak=0.45, v1=0.55):
    """front lock: from the whorl over root (rx,rz) down to tip (tx,tz)"""
    x0 = rx * 0.35 if x0 is None else x0
    pts = [
        WH + [x0 * 0.5, 0.8, -0.05],
        WH + [x0 + rx * 0.3, 4.0, -0.55 - abs(x0 + rx * 0.3) * 0.16],
        PF(rx, rz, d + 0.45),
        PF(rx + (tx - rx) * 0.42 + b, rz + (tz - rz) * 0.42, d + 0.3),
        PF(rx + (tx - rx) * 0.8 + b * 0.65, rz + (tz - rz) * 0.76, d + 0.05),
        PF(tx + tipc, tz, dt),
    ]
    return lock(pts, w, n=n, seed=s, root=0.25, peak=peak, tip=1.9, th=0.3, v1=v1, mat=mat)


def side_lock(sd, th, w, pts2, ds=1.5, s=0, wave=0.3, wl=1.2, n=26, mat="hair", tip=2.0, v1=1.0, peak=0.38):
    """side lock: whorl -> temple azimuth th -> free points (x,f,z)"""
    a = np.radians(th) * sd
    pts = [
        WH + [np.sin(a) * 0.9, 1.0 + np.cos(a) * 0.6, -0.03],
        WH + [np.sin(a) * 3.2, 2.0 + np.cos(a) * 2.0, -0.75],
        WH + [np.sin(a) * 5.7, 2.3 + np.cos(a) * 3.2, -2.45],
        PT(sd * (th - 3), 7.0, ds + 0.1),
        PT(sd * th, 2.0, ds + 0.15),
        PT(sd * (th + 1), -3.2, ds + 0.1),
    ] + [PW(sd * x, f, z) for x, f, z in pts2]
    return lock(
        pts, w, n=n, seed=s, wave=wave, wl=wl, root=0.25, peak=peak, tip=tip, th=0.32, v1=v1, mat=mat, dens=1.25
    )


def ahoge(k=1, w=0.5, s=3):
    return lock(
        [WH + [0.2 * k, 1.5, -0.3], WH + [0.6 * k, 2.6, 1.9], WH + [2.0 * k, 4.2, 3.0], WH + [3.7 * k, 4.8, 1.9]],
        w,
        n=14,
        seed=s,
        sph=0.3,
        v1=0.5,
    )
