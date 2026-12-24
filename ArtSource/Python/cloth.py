"""Garment builders: fitted shells from the body SDF, lofted skirts / sleeves / capes, trims and ornaments, plus rig weights."""

from hair import *


def sstep(a, b, x):
    t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def theta(V):
    return np.arctan2(V[:, 0], -(V[:, 1] - 0.01))


def bones():
    J, R = hand_joints()
    b = [
        ("Root", None, (0, 0, 0), (0, 0, 0.15)),
        ("Hips", "Root", (0, 0.012, 0.935), (0, 0.012, 1.0)),
        ("Spine", "Hips", (0, 0.012, 1.0), (0, 0.012, 1.105)),
        ("Chest", "Spine", (0, 0.012, 1.105), (0, 0.014, 1.225)),
        ("UpperChest", "Chest", (0, 0.014, 1.225), (0, 0.018, 1.385)),
        ("Neck", "UpperChest", (0, 0.018, 1.385), (0, 0.01, 1.487)),
        ("Head", "Neck", (0, 0.01, 1.487), (0, 0.01, 1.72)),
    ]
    for s, sg in (("L", 1), ("R", -1)):
        m = np.array([sg, 1, 1.0])
        q = lambda v: tuple(np.asarray(v) * m)
        b += [
            ("Shoulder." + s, "UpperChest", q((0.022, 0.016, 1.362)), q(SH)),
            ("UpperArm." + s, "Shoulder." + s, q(SH), q(EL)),
            ("LowerArm." + s, "UpperArm." + s, q(EL), q(WR)),
            ("Hand." + s, "LowerArm." + s, q(WR), q(WR + HANDX * 0.085)),
        ]
        for f in J:
            for i, seg in enumerate(("1", "2", "3")):
                b.append(
                    (f + seg + "." + s, "Hand." + s if i == 0 else f + str(i) + "." + s, q(J[f][i]), q(J[f][i + 1]))
                )
        b += [
            ("UpperLeg." + s, "Hips", q(HIP), q(KN)),
            ("LowerLeg." + s, "UpperLeg." + s, q(KN), q(AN)),
            ("Foot." + s, "LowerLeg." + s, q(AN), q(BALL)),
            ("Toes." + s, "Foot." + s, q(BALL), q(TOE)),
        ]
    return b


def body_weights(V, cloth=False):
    V = np.asarray(V, float)
    n = len(V)
    W = {}
    x, y, z = V.T
    ax = np.abs(x)
    side = {"L": sstep(-0.01, 0.01, x), "R": 1 - sstep(-0.01, 0.01, x)}
    P = np.stack([ax, y, z], 1)
    hipline = 0.845 + np.minimum(ax, 0.14) * 0.72
    lg = sstep(-0.055, 0.06, hipline - z)
    s = (P - SH) @ ARM
    reg = sstep(0.09, 0.134, ax + (z - 1.3) * 0.4) * sstep(0.86, 0.94, z + ax * 0.35)
    ar = sstep(-0.05, 0.058, s) * reg
    far = sstep(0.16, 0.2, ax) * sstep(0.9, 0.96, z + ax * 0.3)
    ar = np.maximum(ar, far)
    sh = sstep(0.03, 0.115, ax) * sstep(1.27, 1.335, z) * (1 - sstep(1.392, 1.442, z)) * (1 - ar) * 0.55
    tor = (1 - lg) * (1 - ar) * (1 - sh)
    lg = lg * (1 - ar)
    nodes = [
        ("Hips", 1.0, 0.035),
        ("Spine", 1.105, 0.04),
        ("Chest", 1.225, 0.04),
        ("UpperChest", 1.4 + 0 * z, 0.02),
        ("Neck", 1.487 + np.clip(-(y - 0.0), 0, 0.05) * -0.35 + np.clip(y, 0, 0.09) * 0.45, 0.016),
    ]
    c = np.ones(n)
    for nm, zz, w in nodes:
        up = sstep(-w, w, z - zz)
        W[nm] = c * (1 - up) * tor
        c = c * up
    W["Head"] = c * tor
    kn = sstep(-0.05, 0.045, KN[2] - z)
    an = sstep(-0.03, 0.028, AN[2] + 0.008 + np.maximum((y - AN[1]) * 0.55, -0.045) - z)
    to = sstep(-0.014, 0.014, -(y - BALL[1])) * sstep(0.1, 0.06, z)
    for sd, sw in side.items():
        W["UpperLeg." + sd] = lg * sw * (1 - kn)
        W["LowerLeg." + sd] = lg * sw * kn * (1 - an)
        W["Foot." + sd] = lg * sw * kn * an * (1 - to)
        W["Toes." + sd] = lg * sw * kn * an * to
        W["Shoulder." + sd] = sh * sw
        el = sstep(-0.034, 0.034, (P - EL) @ norm(ARM + FA))
        wr = sstep(-0.02, 0.016, (P - WR) @ FA)
        W["UpperArm." + sd] = ar * sw * (1 - el)
        W["LowerArm." + sd] = ar * sw * el * (1 - wr)
        hw_ = ar * sw * el * wr
        W["Hand." + sd] = hw_.copy()
        m = hw_ > 0.001
        if m.any() and (not cloth):
            J, R = hand_joints()
            Q = P[m]
            D = []
            T = []
            names = list(J)
            for f in names:
                pts = np.array(J[f])
                best = np.full(len(Q), 1000000000.0)
                par = np.zeros(len(Q))
                for i in range(3):
                    a, b = (pts[i], pts[i + 1])
                    ab = b - a
                    t = np.clip((Q - a) @ ab / ab.dot(ab), -0.6 if i == 0 else 0, 1)
                    d = np.linalg.norm(Q - a - np.clip(t, 0, 1)[:, None] * ab, axis=1)
                    u = d < best
                    best[u] = d[u]
                    par[u] = i + t[u]
                D.append(best)
                T.append(par)
            D = np.array(D)
            T = np.array(T)
            k = D.argmin(0)
            pr = T[k, np.arange(len(Q))]
            dist = D[k, np.arange(len(Q))]
            on = sstep(-0.22, 0.16, pr) * (dist < 0.02)
            hv = hw_[m]
            W["Hand." + sd][m] = hv * (1 - on)
            for fi, f in enumerate(names):
                g = (k == fi) * on * hv
                a1 = sstep(0.86, 1.14, pr)
                a2 = sstep(1.86, 2.14, pr)
                for nm, val in ((f + "1.", g * (1 - a1)), (f + "2.", g * a1 * (1 - a2)), (f + "3.", g * a2)):
                    arr = np.zeros(n)
                    arr[m] = val
                    W[nm + sd] = arr
    return {k: v for k, v in W.items() if v.max() > 0.0001}


def rigid(M, bone):
    M.W = {bone: np.ones(len(M.V))}
    return M


def skin(M, cloth=True):
    M.W = body_weights(M.V, cloth)
    return M


class Chains:
    """dynamic bone chains for hair / skirts / capes."""

    def __init__(s):
        s.c = []

    def add(s, name, parent, pts):
        s.c.append((name, parent, np.asarray(pts, float)))
        return s


def chain_weights(V, chains, base=None, lat=2.0, blend=0.5, start_soft=0.03):
    """weights to dynamic chains. each chain: (name,parent,pts). base: weights dict used before the first joint"""
    V = np.asarray(V, float)
    n = len(V)
    D = []
    T = []
    for nm, par, pts in chains:
        best = np.full(n, 1000000000.0)
        pr = np.zeros(n)
        L = np.linalg.norm(np.diff(pts, axis=0), axis=1)
        for i in range(len(pts) - 1):
            a, b = (pts[i], pts[i + 1])
            ab = b - a
            t = (V - a) @ ab / ab.dot(ab)
            tc = np.clip(t, 0, 1)
            d = np.linalg.norm(V - a - tc[:, None] * ab, axis=1)
            u = d < best - 1e-06
            best[u] = d[u]
            pr[u] = i + (t[u] if i == 0 else tc[u]) * 1.0
        D.append(best)
        T.append(pr)
    D = np.array(D)
    T = np.array(T)
    o = np.argsort(D, 0)
    k = min(2, len(chains))
    W = {}
    dsel = np.take_along_axis(D, o[:k], 0)
    w = 1 / np.maximum(dsel, 0.001) ** lat
    w /= w.sum(0)
    for r in range(k):
        for ci, (nm, par, pts) in enumerate(chains):
            m = o[r] == ci
            if not m.any():
                continue
            p = T[ci][m]
            nb = len(pts) - 1
            ww = w[r][m]
            st = sstep(-start_soft * 6, 0.35, p)
            rem = 1 - st
            if base is None:
                W.setdefault(par, np.zeros(n))[m] += ww * rem
            else:
                for bk, bv in base.items():
                    W.setdefault(bk, np.zeros(n))[m] += ww * rem * bv[m]
            c = np.ones(m.sum())
            for i in range(nb):
                up = sstep(i + 1 - blend * 0.5, i + 1 + blend * 0.5, p) if i < nb - 1 else np.zeros(m.sum())
                W.setdefault("%s_%d" % (nm, i + 1), np.zeros(n))[m] += ww * st * c * (1 - up)
                c = c * up
    return {k: v for k, v in W.items() if v.max() > 0.0001}


class Fit:
    """cached offset volume of the clothing friendly body"""

    def __init__(s, B, h=0.0045):
        s.B = B
        s.h = h
        s.b0 = (-0.6, -0.2, -0.02)
        ax, G = grid(s.b0, (0.6, 0.2, 1.5), h)
        s.ax = ax
        s.v = B.suit(G.reshape(-1, 3)).reshape(G.shape[:3])
        s.bl = {}

    def soft(s, sig):
        if sig not in s.bl:
            s.bl[sig] = np.minimum(s.v, ndimage.gaussian_filter(s.v, sig)) if sig > 0 else s.v
        return s.bl[sig]

    def samp(s, vol, P):
        return ndimage.map_coordinates(vol, ((np.asarray(P) - np.array(s.b0)) / s.h).T, order=1, mode="nearest")

    def shell(s, off, lo, hi, masks, mat, tris=6000, sig=1.6, uv=None, extra=None, tag="", ol=1.0, keepside=None):
        """offset surface clipped by scalar masks (>0 kept). returns mesh and list of border polylines per mask"""
        i0 = [max(0, int((lo[i] - s.b0[i]) / s.h) - 1) for i in range(3)]
        i1 = [int((hi[i] - s.b0[i]) / s.h) + 2 for i in range(3)]
        vol = s.soft(sig) - off
        if extra is not None:
            vol = extra(vol, s)
        sub = vol[i0[0] : i1[0], i0[1] : i1[1], i0[2] : i1[2]]
        org = np.array(s.b0) + np.array(i0) * s.h
        V, F = march(sub, org, s.h)
        m = np.ones(len(V))
        eps = s.h * 1.2
        e = [V[:, i] - (org[i] + eps) for i in range(3)] + [
            org[i] + (sub.shape[i] - 1) * s.h - eps - V[:, i] for i in range(3)
        ]
        V, F = simplify(V, F, tris)
        B_ = []
        for fn in masks:
            V, F, _, E = clip(V, F, fn(V))
            B_.append([(V[c].copy(), cl) for c, cl in chains(E)])
            if len(F) == 0:
                raise ValueError("mask removed everything: " + tag)
        g = np.stack([s.samp(vol, V + d) - s.samp(vol, V - d) for d in np.eye(3) * 0.006], 1)
        N = norm(g)
        UV = uv(V) if uv else cyl_uv(V, lo[2], hi[2])
        return (fix_seam(Mesh(V, F, mat, UV, N, tag=tag, ol=ol)), B_)

    def radius(s, th, z, c=(0, 0.01), sig=1.6, rmax=0.32):
        """outermost body radius around the vertical axis (metres)"""
        th, z = np.broadcast_arrays(np.asarray(th, float), np.asarray(z, float))
        r = np.linspace(rmax, 0, 220)
        P = np.stack(
            [
                c[0] + np.sin(th)[..., None] * r,
                c[1] - np.cos(th)[..., None] * r,
                np.broadcast_to(z[..., None], th.shape + (220,)),
            ],
            -1,
        )
        d = s.samp(s.soft(sig), P.reshape(-1, 3)).reshape(th.shape + (220,))
        lat = np.abs(P[..., 0]) > np.where(P[..., 2] > 1.02, 0.135, 0.3)
        d = np.where(lat, 1, d)
        k = (d < 0).argmax(-1)
        hit = (d < 0).any(-1)
        return np.where(hit, r[k], 0)


def cyl_uv(V, z0, z1):
    return np.stack([0.5 + theta(V) / (2 * np.pi), (V[:, 2] - z0) / (z1 - z0)], 1)


def not_arm(cut=0.112, sl=0.25):
    return lambda V: np.where(V[:, 2] > 1.13, cut - (np.abs(V[:, 0]) * 0.97 + (V[:, 2] - 1.3) * sl), 0.1)


def trim(border, w, t, mat="gold", B=None, close=None, n=None, off=0.0, tag="trim", cloth=True, prof=None, smooth=6):
    """raised piping along border polylines; border: list of (pts, closed)"""
    out = []
    for P, cl in border:
        if len(P) < 5:
            continue
        L = np.linalg.norm(np.diff(P, axis=0), axis=1).sum()
        if L < 0.03:
            continue
        Q = smooth_line(resample(P, n or max(12, int(L / 0.008)), cl), smooth, cl)
        up = grad(lambda q: B.suit(q), Q, 0.003)
        Q = Q + up * off
        pr = ellprof(t, w, 8, 2.6) if prof is None else prof
        out.append(skin(sweep(Q, pr, mat, up=up, closed=cl, uvs=8, tag=tag, ol=0.6), cloth))
    return out


def band(
    F, off, z0, z1, mat, th=0.003, tilt=0, legs=False, tris=5000, uv=None, sig=2.0, side=None, tag="band", masks=()
):
    """belt like ring around torso (or both legs)"""
    f0 = z0 if callable(z0) else lambda V: z0 + tilt * V[:, 0]
    f1 = z1 if callable(z1) else lambda V: z1 + tilt * V[:, 0]
    a = min((f0(np.array([[x, 0, 1.0]])).min() for x in (-0.2, 0, 0.2)))
    b = max((f1(np.array([[x, 0, 1.0]])).max() for x in (-0.2, 0, 0.2)))
    lim = 0.2 if not legs else 0.2
    ms = (
        list(masks)
        + [lambda V: V[:, 2] - f0(V), lambda V: f1(V) - V[:, 2]]
        + ([lambda V: V[:, 0] * side] if side else [])
    )
    if not legs:
        ms.append(lambda V: np.where(V[:, 2] > 1.13, 0.126 - np.abs(V[:, 0]), 0.1))
    M, Bd = F.shell(off, (-lim, -0.19, a - 0.02), (lim, 0.19, b + 0.02), ms, mat, tris, sig, uv, tag=tag)
    return (skin(solidify(M, th)), Bd[len(masks) :])


def loft(P, mat, closed=True, uv=None, flip=False, tag="", ol=1.0, thick=None):
    """P: (nv, nu, 3) grid; v runs down. creates outward facing surface"""
    nv, nu = P.shape[:2]
    u = np.arange(nu) / (nu if closed else nu - 1)
    v = np.linspace(0, 1, nv)
    UV = np.stack([np.tile(u, nv), np.repeat(1 - v, nu)], 1) if uv is None else uv.reshape(-1, 2)
    V = P.reshape(-1, 3)
    F = gridfaces(nu, nv, closed, flip)
    if closed:
        V2 = np.concatenate([P, P[:, :1]], 1)
        u = np.arange(nu + 1) / nu
        UV = np.stack([np.tile(u, nv), np.repeat(1 - v, nu + 1)], 1)
        V = V2.reshape(-1, 3)
        F = gridfaces(nu + 1, nv, False, flip)
    M = Mesh(V, F, mat, UV, tag=tag, ol=ol)
    if closed:
        k = np.arange(nv) * (nu + 1)
        a = norm(M.N[k] + M.N[k + nu])
        M.N[k] = a
        M.N[k + nu] = a
    return M


def skirt(
    F,
    z0,
    prof,
    mat,
    off=0.006,
    folds=10,
    amp=0.018,
    ph=0.0,
    hem=None,
    span=None,
    nu=120,
    nv=16,
    style="soft",
    jit=0.0,
    seed=0,
    margin=0.01,
    tag="skirt",
    power=1.2,
    minr=True,
    z0f=None,
    over=None,
    gap=0.01,
):
    """prof: list of (length s, angle deg from vertical) controlling the bell; hem(theta)->length multiplier; span: (th0,th1) degrees for open panels"""
    S = np.array([p[0] for p in prof], float)
    A = np.radians([p[1] for p in prof])
    Lt = S[-1]
    ss = np.linspace(0, 1, 60)
    an = np.interp(ss * Lt, S, A)
    dx = np.r_[0, np.cumsum((np.sin(an)[1:] + np.sin(an)[:-1]) / 2 * Lt / 59)]
    dz = np.r_[0, np.cumsum((np.cos(an)[1:] + np.cos(an)[:-1]) / 2 * Lt / 59)]
    closed = span is None
    th = np.linspace(-np.pi, np.pi, nu + 1)[:-1] if closed else np.radians(np.linspace(span[0], span[1], nu))
    rng = np.random.RandomState(seed)
    pj = rng.rand(4) * 6.28
    h = np.ones(nu) if hem is None else hem(th)
    zt = z0 * np.ones(nu) if z0f is None else z0f(th)
    r0 = F.radius(th, zt) + off
    t = np.linspace(0, 1, nv) ** 0.92
    G = np.zeros((nv, nu, 3))
    f = th * folds + ph
    if style == "soft":
        wv = np.cos(f) + 0.3 * np.cos(2 * f + pj[0]) + jit * np.cos(th * (folds * 0.5 + 0.5) + pj[1])
    elif style == "pleat":
        q = f / (2 * np.pi) % 1
        wv = np.where(q < 0.82, -1 + 2 * q / 0.82, 1 - 2 * (q - 0.82) / 0.18)
    else:
        wv = np.sign(np.cos(f)) * np.abs(np.cos(f)) ** 0.5
    for i, tt in enumerate(t):
        q = tt * h
        r = r0 + np.interp(np.clip(q, 0, 1.0), ss, dx) + np.maximum(q - 1, 0) * (dx[-1] - dx[-2]) * 59
        z = zt - np.interp(np.clip(q, 0, 1.0), ss, dz) - np.maximum(q - 1, 0) * (dz[-1] - dz[-2]) * 59
        if minr:
            r = np.maximum(r, F.radius(th, z) + margin)
        if over is not None:
            r = np.maximum(r, over(th, z) + gap + amp * tt**power * (1 if style == "soft" else 0.6))
        r = r + amp * tt**power * wv
        G[i] = np.stack([np.sin(th) * r, 0.01 - np.cos(th) * r, z], 1)
    M = loft(G, mat, closed, tag=tag)
    if M.N[:, :2].ravel().dot(np.stack([M.V[:, 0], M.V[:, 1] - 0.01], 1).ravel()) < 0:
        M.F = M.F[:, ::-1].copy()
        M.N = -M.N
    M.G = G
    M.th = th
    return M


def outer_of(M):
    """radius lookup of an existing lofted skirt so that another layer can be placed outside of it"""
    R = np.linalg.norm(M.G[..., :2] - [0, 0.01], axis=-1).max(1)
    Z = M.G[..., 2].mean(1)
    o = np.argsort(Z)
    return lambda th, z: np.where(z < Z.min() - 0.004, 0, np.interp(z, Z[o], R[o]))


def skirt_rig(M, n=10, joints=4, name="Skirt", z0=None, L=None, ths=None, parent="Hips", base=None, lat=2.0):
    """dynamic chains running down a lofted grid"""
    G = M.G
    nv, nu = G.shape[:2]
    cols = (
        np.linspace(0, nu, n, endpoint=False).astype(int)
        if ths is None
        else [int(np.abs((M.th - np.radians(t) + np.pi) % (2 * np.pi) - np.pi).argmin()) for t in ths]
    )
    ch = []
    for i, c in enumerate(cols):
        ch.append(("%s%02d" % (name, i), parent, resample(G[1:, c], joints + 1)))
    return ch


def sleeve(prof, mat, sd=1, n=28, a0=SH, a1=None, bend=True, folds=6, amp=0.0, droop=0.0, tag="sleeve", ph=0, hem=None):
    """prof rows: t along arm (0 shoulder .. 1 elbow .. 2 wrist .. 2.4), radius, extra droop"""
    pr = np.asarray(prof, float)
    rows = []
    a = np.arange(n) / n * 2 * np.pi
    for t, r, dr in pr:
        if t <= 1:
            c = SH + (EL - SH) * t
            d = ARM
        elif t <= 2:
            c = EL + (WR - EL) * (t - 1)
            d = FA
        else:
            c = WR + FA * 0.232 * (t - 2)
            d = FA
        s = norm(np.cross(d, (0, 1, 0)))
        f = np.array([0, 1, 0.0])
        f = norm(f - d * f.dot(d))
        s = np.cross(d, f)
        rr = r * (1 + amp * np.cos(a * folds + ph) * min(1, dr * 12 + 0.15))
        ring = c + (np.cos(a)[:, None] * f + np.sin(a)[:, None] * s) * rr[:, None]
        ring = ring + np.array([0, 0, -1]) * dr
        if hem is not None:
            ring = ring + d * (hem(a) * (dr > 0) * dr)[:, None]
        rows.append(ring)
    M = loft(np.array(rows), mat, True, tag=tag)
    c = np.array(rows).mean(1)
    ci = np.repeat(c, n + 1, 0)
    if ((M.V - ci) * M.N).sum() < 0:
        M.F = M.F[:, ::-1].copy()
        M.N = -M.N
    if sd < 0:
        M = M.mirror()
    return M


def ell_mesh(c, r, mat, R=None, nu=16, nv=10, tag=""):
    a = np.arange(nu) / nu * 2 * np.pi
    b = np.linspace(0, np.pi, nv)
    P = np.stack([np.outer(np.sin(b), np.cos(a)), np.outer(np.sin(b), np.sin(a)), np.outer(np.cos(b), np.ones(nu))], -1)
    V = P.reshape(-1, 3) * np.asarray(r)
    if R is not None:
        V = V @ np.asarray(R).T
    M = orient(Mesh(V + np.asarray(c), gridfaces(nu, nv, True), mat, tag=tag, ol=0.6), [c])
    return M


def torus(c, R0, r, mat, axis=(0, -1, 0), n=28, m=8, sx=1, sy=1, tag=""):
    ax = norm(axis)
    u = norm(np.cross(ax, (0, 0, 1)) if abs(ax[2]) < 0.9 else np.cross(ax, (1, 0, 0)))
    v = np.cross(ax, u)
    t = np.arange(n) / n * 2 * np.pi
    P = np.asarray(c) + np.cos(t)[:, None] * u * R0 * sx + np.sin(t)[:, None] * v * R0 * sy
    return sweep(P, ellprof(r, r, m), mat, up=np.tile(ax, (n, 1)), closed=True, tag=tag, ol=0.6)


def facet(c, r, mat, axis=(0, -1, 0), sides=8, h=0.6, elong=1.0, tag="gem", up=(0, 0, 1)):
    """faceted cabochon with flat normals"""
    ax = norm(axis)
    v = norm(np.asarray(up, float) - ax * np.dot(up, ax))
    u = np.cross(v, ax)
    t = (np.arange(sides) + 0.5) / sides * 2 * np.pi
    ring = (
        lambda k, d: np.asarray(c) + (np.cos(t)[:, None] * u * k + np.sin(t)[:, None] * v * k * elong) * r + ax * d * r
    )
    a, b, top = (ring(1, 0), ring(0.62, h * 0.75), np.asarray(c) + ax * r * h)
    T = []
    for i in range(sides):
        j = (i + 1) % sides
        T += [[a[i], a[j], b[j]], [a[i], b[j], b[i]], [b[i], b[j], top]]
    T = np.array(T)
    n = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])
    fl = n @ ax < 0
    T[fl] = T[fl][:, ::-1]
    n[fl] *= -1
    V = T.reshape(-1, 3)
    return Mesh(V, np.arange(len(V)).reshape(-1, 3), mat, N=np.repeat(norm(n), 3, 0), tag=tag, ol=0)


def star(c, r, mat, axis=(0, -1, 0), pts=4, inner=0.32, h=0.22, up=(0, 0, 1), rot=0, elong=1.0, tag="star", sub=None):
    ax = norm(axis)
    v = norm(np.asarray(up, float) - ax * np.dot(up, ax))
    u = np.cross(v, ax)
    k = pts * 2
    t = np.arange(k) / k * 2 * np.pi + rot + np.pi / 2
    R = np.where(np.arange(k) % 2 == 0, 1.0, inner)
    if sub:
        R = np.where(np.arange(k) % 4 == 2, sub, R)
    rim = np.asarray(c) + (np.cos(t) * R)[:, None] * u * r + (np.sin(t) * R * elong)[:, None] * v * r
    T = []
    for sgn in (1, -1):
        ap = np.asarray(c) + ax * h * r * sgn
        for i in range(k):
            j = (i + 1) % k
            T.append([rim[i], rim[j], ap] if sgn > 0 else [rim[j], rim[i], ap])
    T = np.array(T)
    n = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])
    s = np.sign(((T.mean(1) - np.asarray(c)) * ax).sum(1))
    fl = n @ ax * s < 0
    T[fl] = T[fl][:, ::-1]
    n[fl] *= -1
    V = T.reshape(-1, 3)
    return Mesh(V, np.arange(len(V)).reshape(-1, 3), mat, N=np.repeat(norm(n), 3, 0), tag=tag, ol=0.5)


def ribbon(P, w, mat, up, th=0.0016, n=20, taper=None, tag="ribbon", notch=0, uvs=1.0):
    """flat band along control points P. up = facing direction (array or vector)"""
    Q = spline(np.asarray(P, float), n)
    U = np.asarray(up, float)
    U = (
        np.tile(U, (n, 1))
        if U.ndim == 1
        else np.stack([np.interp(np.linspace(0, 1, n), np.linspace(0, 1, len(U)), U[:, i]) for i in range(3)], 1)
    )
    T, N, B = frames(Q, U)
    t = np.linspace(0, 1, n)
    ww = (w if np.isscalar(w) else np.interp(t, np.linspace(0, 1, len(w)), w)) * np.ones(n)
    cols = np.linspace(-1, 1, 5)
    G = (
        Q[:, None]
        + B[:, None] * (ww[:, None, None] * cols[None, :, None])
        - N[:, None] * (np.abs(cols) ** 2 * 0.1)[None, :, None] * ww[:, None, None]
    )
    if notch:
        G[-1] = G[-1] - T[-1] * ((1 - np.abs(cols)) * notch)[:, None]
    M = loft(G, mat, False, tag=tag, ol=0.7)
    s = (M.N * np.repeat(N, 5, 0)).sum()
    if s < 0:
        M.F = M.F[:, ::-1].copy()
        M.N = -M.N
    M.UV = np.stack([np.tile((cols + 1) / 2, n), np.repeat(1 - t, 5)], 1)
    M.N = vnormals(M.V, M.F)
    return solidify(M, th)


def bow(
    c,
    s,
    mat,
    axis=(0, -1, 0),
    up=(0, 0, 1),
    knot="gold",
    tails=1.6,
    tail_w=0.34,
    droop=0.35,
    asym=0,
    tag="bow",
    gem=None,
):
    """two loops, knot and tails. s: overall half size (m)"""
    ax = norm(axis)
    v = norm(np.asarray(up, float) - ax * np.dot(up, ax))
    u = np.cross(v, ax)
    c = np.asarray(c, float)
    out = []
    L = lambda x, y, z: c + (u * x + v * y + ax * z) * s
    for sg in (1, -1):
        dz = -droop * 0.3
        pts = [
            L(0, 0, 0.12),
            L(sg * 0.28, 0.05, 0.3),
            L(sg * 0.68, 0.13 + dz * 0.5, 0.4),
            L(sg * 1.06, 0.18 + dz, 0.22),
            L(sg * 1.1, 0.17 + dz, 0.02),
            L(sg * 0.7, 0.1 + dz * 0.5, -0.08),
            L(sg * 0.25, 0.03, -0.02),
            L(0, 0, 0.02),
        ]
        upv = [ax, ax * 0.95 - u * sg * 0.3, ax, u * sg + ax * 0.5, u * sg - ax * 0.5, -ax, -ax, -ax]
        out.append(
            ribbon(
                np.array(pts),
                [0.09 * s, 0.24 * s, 0.38 * s, 0.42 * s, 0.42 * s, 0.36 * s, 0.22 * s, 0.09 * s],
                mat,
                np.array(upv),
                n=24,
                tag=tag,
            )
        )
        if tails:
            out.append(
                ribbon(
                    [
                        L(0, -0.02, 0.06),
                        L(sg * 0.22, -0.5, 0.16),
                        L(sg * (0.42 + asym * sg), -1.0 * tails * 0.7, 0.12),
                        L(sg * (0.4 + asym * sg), -tails, 0.2),
                    ],
                    [tail_w * 0.45 * s, tail_w * 0.85 * s, tail_w * s, tail_w * 1.1 * s],
                    mat,
                    ax,
                    n=16,
                    tag=tag + "tail",
                    notch=0.16 * s,
                )
            )
    if gem:
        out += [facet(L(0, 0, 0.16), 0.17 * s, gem, ax), torus(L(0, 0, 0.15), 0.19 * s, 0.035 * s, knot, ax, 20, 6)]
    else:
        out.append(ell_mesh(L(0, 0, 0.14), (0.15 * s, 0.15 * s, 0.15 * s), knot))
    return out


def place(ms, fn):
    for m in ms:
        fn(m)
    return ms


def ao_bake(ms, dirs=72, res=420, bias=0.006, power=1.0, seed=1):
    """ambient occlusion from many orthographic depth maps"""
    V = np.concatenate([m.V for m in ms])
    N = np.concatenate([m.N for m in ms])
    o = 0
    Fs = []
    for m in ms:
        Fs.append(m.F + o)
        o += len(m.V)
    F = np.ascontiguousarray(np.concatenate(Fs), np.int32)
    rng = np.random.RandomState(seed)
    i = np.arange(dirs) + 0.5
    ph = np.arccos(1 - 1.55 * i / dirs)
    th = np.pi * (1 + 5**0.5) * i
    D = np.stack([np.cos(th) * np.sin(ph), np.sin(th) * np.sin(ph), np.cos(ph)], 1)
    acc = np.zeros(len(V))
    wt = np.zeros(len(V))
    arr = (CMat * 1)()
    arr[0].type = 5
    arr[0].col[:] = (1, 1, 1)
    arr[0].tex = -1
    arr[0].cull = 0
    c = (V.max(0) + V.min(0)) / 2
    R = np.linalg.norm(V - c, axis=1).max() * 1.02
    foc = res / (2 * R)
    dm = np.zeros(1, np.int32)
    FM = np.zeros(len(F), np.int32)
    Vf = np.ascontiguousarray(V, F32)
    Nf = np.ascontiguousarray(N, F32)
    UV = np.zeros((len(V), 2), F32)
    AO = np.ones((len(V), 4), F32)
    L = np.array([0, 0, 1], F32)
    one = np.ones(3, F32)
    TX = (ctypes.c_void_p * 1)()
    for d in D:
        up = np.array([0, 0, 1.0]) if abs(d[2]) < 0.95 else np.array([1.0, 0, 0])
        r = norm(np.cross(-d, up))
        u = np.cross(r, -d)
        view = np.zeros((3, 4), F32)
        view[0, :3] = r
        view[1, :3] = u
        view[2, :3] = d
        eye = c + d * R * 1.5
        view[:, 3] = -view[:, :3] @ eye
        view = np.ascontiguousarray(view, F32)
        img = np.zeros((res, res, 3), F32)
        z = np.full((res, res), 1000000000.0, F32)
        _L.raster(
            res,
            res,
            _f(img),
            _f(z),
            _f(Vf),
            len(V),
            _f(Nf),
            _f(UV),
            _f(AO),
            _i(F),
            len(F),
            _i(FM),
            arr,
            1,
            TX,
            _i(dm),
            _i(dm),
            _f(view),
            ctypes.c_float(foc),
            _f(L),
            _f(one),
            _f(one),
            0,
            ctypes.c_float(0),
            1,
        )
        p = V + N * bias
        cam = p @ view[:, :3].T + view[:, 3]
        px = np.clip((res * 0.5 + cam[:, 0] * foc).astype(int), 0, res - 1)
        py = np.clip((res * 0.5 - cam[:, 1] * foc).astype(int), 0, res - 1)
        vis = -cam[:, 2] < z[py, px] + 0.004 + 1.6 * R * 2 / res
        w = np.maximum(N @ d, 0)
        acc += vis * w
        wt += w
    ao = np.clip(acc / np.maximum(wt, 0.001), 0, 1) ** power
    o = 0
    for m in ms:
        m.ao = ao[o : o + len(m.V)].copy()
        o += len(m.V)


from core import _L, _f, _i, F32, CMat
