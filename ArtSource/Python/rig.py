"""Pose solver (spine FK + limb IK + grips) used to author all animation clips."""

from cloth import *
from scipy.interpolate import PchipInterpolator as PC

MX = np.array([-1.0, 1, 1])
mr = lambda v: np.asarray(v, float) * MX


def ax_rot(a, t):
    a = norm(a)
    K = np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]])
    return np.eye(3) + np.sin(t) * K + (1 - np.cos(t)) * K @ K


def eul(y, p, r):
    return rotz(np.radians(y)) @ rotx(np.radians(p)) @ roty(np.radians(r))


def fr(d, h):
    d = norm(d)
    h = norm(h - d * np.dot(h, d))
    return np.stack([d, h, np.cross(d, h)], 1)


def slerpR(A, B, t):
    R = A.T @ B
    c = np.clip((np.trace(R) - 1) / 2, -1, 1)
    an = np.arccos(c)
    if an < 1e-05:
        return A
    ax = np.array([R[2, 1] - R[1, 2], R[0, 2] - R[2, 0], R[1, 0] - R[0, 1]])
    n = np.linalg.norm(ax)
    if n < 1e-06:
        return A
    return A @ ax_rot(ax / n, an * t)


_J, _ = hand_joints()
SOCK = WR + HANDX * 0.06 + HANDZ * 0.0215


def all_bones():
    b = bones()
    for s, m in (("L", np.ones(3)), ("R", MX)):
        b.append(("Weapon." + s, "Hand." + s, tuple(SOCK * m), tuple((SOCK + norm(HANDY + HANDX * 0.22) * 0.12) * m)))
    b.append(("Back", "UpperChest", (0, 0.115, 1.27), (0, 0.115, 1.37)))
    return b


def sock_roll():
    """desired bone Z axis for the socket bones (X = cutting edge, Y = blade / up)"""
    r = {"Back": (0, 1, 0)}
    for s, m in (("L", np.ones(3)), ("R", MX)):
        y = norm(HANDY + HANDX * 0.22) * m
        x = norm(HANDX * m - y * (HANDX * m).dot(y))
        r["Weapon." + s] = tuple(np.cross(x, y))
    return r


BONES = all_bones()
BIDX = {b[0]: i for i, b in enumerate(BONES)}
REST = {b[0]: np.array(b[2], float) for b in BONES}
PAR = {b[0]: b[1] for b in BONES}
DEF = dict(
    hip=(0, 0, 0),
    hr=(0, 0, 0),
    sp=(0, 0, 0),
    hd=(0, 0, 0),
    rh=(-0.3, 0.06, 0.98),
    rb=(0, 0.25, -1),
    lh=(0.3, 0.06, 0.98),
    lb=(0, 0.25, -1),
    rf=(-0.085, 0.075, 0, -6, 0),
    lf=(0.085, 0.075, 0, 6, 0),
    rg=(0.35,),
    lg=(0.35,),
    re=(-0.7, -0.5, -0.6),
    le=(0.7, -0.5, -0.6),
    rk=(-0.1, 1, 0),
    lk=(0.1, 1, 0),
    rt=(0,),
    lt=(0,),
    two=(0,),
    br=(0,),
)
KEYS_ = list(DEF)
PIV = np.array([0, -0.02, 1.28])
W3 = lambda v: np.array([v[0], -v[1], v[2]], float)


def limb(A, T, l1, l2, pole):
    d = T - A
    D = np.linalg.norm(d)
    D = np.clip(D, abs(l1 - l2) + 0.01, (l1 + l2) * 0.9985)
    d = d / (np.linalg.norm(d) + 1e-09)
    a = np.arccos(np.clip((l1 * l1 + D * D - l2 * l2) / (2 * l1 * D), -1, 1))
    p = pole - d * pole.dot(d)
    p = norm(p)
    m = A + d * np.cos(a) * l1 + p * np.sin(a) * l1
    e = A + d * D
    return (m, e, np.cross(d, p))


def solve(p):
    """p: pose dict. returns global delta rotations per bone and hips offset"""
    D = {}
    g = lambda k: np.asarray(p.get(k, DEF[k]), float)
    hip = W3(g("hip"))
    H = eul(*g("hr"))
    D["Root"] = np.eye(3)
    D["Hips"] = H
    s = g("sp")
    br = g("br")[0]
    r1, r2, r3 = (eul(*s * 0.3), eul(*s * 0.35 + [0, -br * 0.6, 0]), eul(*s * 0.35 + [0, -br * 0.4, 0]))
    D["Spine"] = H @ r1
    D["Chest"] = D["Spine"] @ r2
    D["UpperChest"] = D["Chest"] @ r3
    hd = eul(*g("hd"))
    D["Head"] = hd
    D["Neck"] = slerpR(D["UpperChest"], hd, 0.5)
    pos = {"Root": np.zeros(3), "Hips": REST["Hips"] + hip}

    def put(b):
        q = PAR[b]
        pos[b] = pos[q] + D[q] @ (REST[b] - REST[q])
        return pos[b]

    for b in ("Spine", "Chest", "UpperChest", "Neck", "Head"):
        put(b)
    UC = D["UpperChest"]
    grip = {}
    for sd, m in (("R", MX), ("L", np.ones(3))):
        lo = sd.lower()
        T = W3(g(lo + "h"))
        bl = norm(W3(g(lo + "b")))
        two = g("two")[0]
        TW = sd == "L" and abs(two) > 0.01
        if TW:
            bR = D["Hand.R"] @ norm((HANDY + HANDX * 0.22) * MX)
            gR = pos["Weapon.R"] + bR * two
            bl = bR
            T = gR - norm(gR - pos["UpperChest"]) * 0.055
        sh0 = put("Shoulder." + sd)
        SHr = SH * m
        ANr = [SH * m, EL * m, WR * m]
        c0 = pos["UpperChest"] + UC @ (SHr - REST["UpperChest"])
        t = UC.T @ norm(T - c0)
        up = np.clip(t[2] * 0.32 + 0.1, -0.05, 0.42)
        fw = np.clip(-t[1] * 0.22, -0.12, 0.26)
        sg = m[0]
        S = UC @ ax_rot((0, 1, 0), -up * sg) @ ax_rot((0, 0, 1), -fw * sg * 1.0)
        D["Shoulder." + sd] = S
        A = put("UpperArm." + sd)
        l1, l2 = (np.linalg.norm(EL - SH), np.linalg.norm(WR - EL))
        pole = W3(g(lo + "e"))
        pole = UC @ pole * 0.5 + pole * 0.5
        e, w, hx = limb(A, T, l1, l2, pole)
        if TW:
            for _ in range(3):
                f_ = norm(w - e)
                y_ = norm(HANDY + HANDX * 0.22)
                x_ = norm(HANDX - y_ * HANDX.dot(y_))
                x1_ = f_ - bl * f_.dot(bl)
                x1_ = norm(x1_ if np.linalg.norm(x1_) > 0.2 else x1_ + UC @ np.array([0, -0.3, 0]))
                R_ = np.stack([x1_, bl, np.cross(x1_, bl)], 1) @ np.stack([x_, y_, np.cross(x_, y_)], 1).T
                T = gR - R_ @ (SOCK - WR)
                e, w, hx = limb(A, T, l1, l2, pole)
        h0 = norm(np.cross(ANr[2] - ANr[0], np.array([sg * 0.5, 0.6, -0.6])))
        d0u, d0l = (norm(ANr[1] - ANr[0]), norm(ANr[2] - ANr[1]))
        D["UpperArm." + sd] = fr(e - A, hx) @ fr(d0u, h0).T
        Dl = fr(w - e, hx) @ fr(d0l, h0).T
        X0, Y0, Z0 = (HANDX * m, HANDY * m, HANDZ * m)
        f = norm(w - e)
        G = 1.0 if TW else g(lo + "g")[0]
        if G > 0.5:
            y0 = norm(Y0 + X0 * 0.22)
            x0 = norm(X0 - y0 * X0.dot(y0))
            x1 = f - bl * f.dot(bl)
            if np.linalg.norm(x1) < 0.25:
                x1 = (
                    x1
                    + (D["UpperChest"] @ np.array([0, -1, 0]) - bl * (D["UpperChest"] @ np.array([0, -1, 0])).dot(bl))
                    * 0.5
                )
            x1 = norm(x1)
            tw = np.radians(g(lo + "t")[0]) * sg
            x1 = ax_rot(bl, tw) @ x1
            F1 = np.stack([x1, bl, np.cross(x1, bl)], 1)
            F0 = np.stack([x0, y0, np.cross(x0, y0)], 1)
            DH = F1 @ F0.T
        else:
            x1 = norm(f * 0.55 + bl * 0.45)
            base = fr(x1, hx) @ fr(X0, h0).T
            DH = ax_rot(x1, np.radians(g(lo + "t")[0]) * sg) @ base
        rel = Dl.T @ DH
        a = d0l
        q = np.array([rel[2, 1] - rel[1, 2], rel[0, 2] - rel[2, 0], rel[1, 0] - rel[0, 1]])
        tw = 2 * np.arctan2(q.dot(a) / 2, 1 + np.trace(rel)) if abs(1 + np.trace(rel)) > 1e-06 else 0
        tw = 2 * np.arctan2(q.dot(a), 1 + np.trace(rel))
        tw = np.clip(tw, -2.4, 2.4)
        D["LowerArm." + sd] = Dl @ ax_rot(a, tw * 0.5)
        D["Hand." + sd] = DH
        put("LowerArm." + sd)
        put("Hand." + sd)
        D["Weapon." + sd] = DH
        put("Weapon." + sd)
        cu = G if G > 0.5 else G * 0.6
        for f_ in ("Index", "Middle", "Ring", "Little", "Thumb"):
            pts = [q_ * m for q_ in _J[f_]]
            Q = DH
            for i in range(3):
                d_ = norm(pts[i + 1] - pts[i])
                ax_ = np.cross(d_, Z0)
                ax_ = norm(ax_)
                amt = (0.95, 1.45, 0.95)[i] * cu if f_ != "Thumb" else (0.3, 0.55, 0.55)[i] * cu
                if G <= 0.5:
                    amt = (0.22, 0.3, 0.22)[i] * cu * (
                        1 + 0.25 * ("Index", "Middle", "Ring", "Little", "Thumb").index(f_)
                    ) - 0.06
                if f_ == "Thumb" and G > 0.5 and (i == 0):
                    Q = Q @ ax_rot(X0, -0.55 * sg)
                Q = Q @ ax_rot(ax_, amt)
                D[f_ + "%d." % (i + 1) + sd] = Q
                put(f_ + "%d." % (i + 1) + sd)
        ft = g(lo + "f")
        put("UpperLeg." + sd)
        BA, AA, TT = (BALL * m, AN * m, TOE * m)
        Rf = rotz(np.radians(ft[3])) @ rotx(np.radians(ft[4]))
        bp = np.array([ft[0], -ft[1], BA[2] + ft[2]])
        an = bp + Rf @ (AA - BA)
        hp = pos["UpperLeg." + sd]
        kp = W3(g(lo + "k"))
        kp = rotz(np.radians(ft[3] * 0.6 + g("hr")[0] * 0.4)) @ kp
        k, a2, hx = limb(hp, an, np.linalg.norm(KN - HIP), np.linalg.norm(AN - KN), kp)
        K, HP = (KN * m, HIP * m)
        h0 = norm(np.cross(AA - HP, np.array([0, -1.0, 0])))
        D["UpperLeg." + sd] = fr(k - hp, hx) @ fr(K - HP, h0).T
        D["LowerLeg." + sd] = fr(a2 - k, hx) @ fr(AA - K, h0).T
        D["Foot." + sd] = Rf
        D["Toes." + sd] = rotz(np.radians(ft[3])) @ rotx(
            np.radians(9 + ft[4] * (0.12 if ft[4] > 0 and ft[2] < 0.05 else 0.9))
        )
        put("LowerLeg." + sd)
        put("Foot." + sd)
        put("Toes." + sd)
    D["Back"] = UC
    put("Back")
    return (D, pos)


def sph(v):
    d = np.asarray(v, float) - PIV * [1, -1, 1]
    r = np.linalg.norm(d)
    return np.array([np.arctan2(d[0], d[1]), np.arcsin(np.clip(d[2] / max(r, 1e-06), -1, 1)), r])


def unsph(s):
    a, e, r = s
    return np.array([np.sin(a) * np.cos(e) * r, np.cos(a) * np.cos(e) * r, np.sin(e) * r]) + PIV * [1, -1, 1]


class Clip:
    """keys: [(time, {pose overrides})]; each key inherits from the previous one unless reset=base"""

    def __init__(s, name, keys, base=None, loop=False, fps=60, lead=(0.035, 0.018), speed=1.0, fn=None, dur=None):
        s.name, s.loop, s.fps = (name, loop, fps)
        s.fn = fn
        b = dict(DEF)
        b.update(base or {})
        K = []
        cur = b
        for t, o in keys:
            cur = {**cur, **o}
            K.append((t / speed, cur))
        s.K = K
        s.dur = dur or (K[-1][0] if K else 1.0)
        s.I = {}
        T = np.array([k[0] for k in K])
        if len(K) > 1:
            for q in KEYS_:
                A = np.array([np.asarray(k[1][q], float) for k in K])
                if q in ("rh", "lh"):
                    A = np.array([sph(a) for a in A])
                    A[:, 0] = np.unwrap(A[:, 0])
                if q in ("rb", "lb"):
                    A = norm(A)
                if loop:
                    A[-1] = (
                        A[0]
                        if q not in ("rh", "lh")
                        else A[0] + [round((A[-1, 0] - A[0, 0]) / (2 * np.pi)) * 2 * np.pi, 0, 0]
                    )
                s.I[q] = PC(T, A, axis=0)
        s.lead = lead

    def pose(s, t):
        if s.fn:
            return s.fn(t)
        T1 = s.K[-1][0]
        p = {}
        for q, f in s.I.items():
            u = t + (s.lead[0] if q in ("hip", "hr") else s.lead[1] if q in ("sp",) else 0) if not s.loop else t
            v = f(np.clip(u, 0, T1))
            p[q] = unsph(v) if q in ("rh", "lh") else v
        return p

    def frames(s):
        n = max(2, int(round(s.dur * s.fps)) + 1)
        return np.linspace(0, s.dur, n)

    def bake(s):
        R = []
        for t in s.frames():
            D, pos = solve(s.pose(t))
            R.append((D, pos["Hips"] - REST["Hips"]))
        return R


class Puppet:

    def __init__(s, pkl, chains=True):
        d = pickle.load(open(pkl, "rb"))
        s.ms = d["ms"]
        s.mats = d["mats"]
        s.par = dict(PAR)
        s.rest = dict(REST)
        for nm, par, pts in d["chains"]:
            p = par
            for i in range(len(pts) - 1):
                b = "%s_%d" % (nm, i + 1)
                s.par[b] = p
                s.rest[b] = pts[i]
                p = b
        s.V = np.concatenate([m.V for m in s.ms])
        s.N = np.concatenate([m.N for m in s.ms])
        names = sorted(set((k for m in s.ms if m.W for k in m.W)))
        s.names = names
        s.W = np.concatenate(
            [np.stack([m.W.get(k, np.zeros(len(m.V))) if m.W else np.zeros(len(m.V)) for k in names], 1) for m in s.ms]
        ).astype(np.float32)
        s.W /= np.maximum(s.W.sum(1, keepdims=True), 1e-06)

    def pose(s, D, pos):
        D = dict(D)
        pos = dict(pos)
        for b, p in s.par.items():
            if b not in D:
                D[b] = D[p]
                pos[b] = pos[p] + D[p] @ (s.rest[b] - s.rest[p])
        A = np.array([D[k] for k in s.names])
        t = np.array([pos[k] - D[k] @ s.rest[k] for k in s.names])
        M = np.einsum("vb,bij->vij", s.W, A)
        V = np.einsum("vij,vj->vi", M, s.V) + s.W @ t
        N = norm(np.einsum("vij,vj->vi", M, s.N))
        o = 0
        out = []
        for m in s.ms:
            c = Mesh.__new__(Mesh)
            c.__dict__.update(m.__dict__)
            n = len(m.V)
            c.V = V[o : o + n]
            c.N = N[o : o + n]
            out.append(c)
            o += n
        return out

    def shot(s, p, extra=None, mats=None, **k):
        D, pos = solve(p)
        ms = s.pose(D, pos)
        if extra:
            ms = ms + extra(D, pos)
        kw = dict(W=300, H=380, yaw=30, pitch=8, target=(0, 0, 0.88), dist=6, fov=22, ss=1)
        kw.update(k)
        return render(ms, {**s.mats, **(mats or {})}, **kw)


import pickle


def weapon_attach(ms, sd="R", off=np.zeros(3)):
    """weapon meshes in socket space (X edge, Y blade, Z flat) -> posed world"""
    m = MX if sd == "R" else np.ones(3)
    y = norm(HANDY + HANDX * 0.22) * m
    x = norm(HANDX * m - y * (HANDX * m).dot(y))
    z = np.cross(x, y)
    R0 = np.stack([x, y, z], 1)
    b = "Weapon." + sd

    def f(D, pos):
        out = []
        for q in ms:
            c = q.copy()
            c.V = (q.V + off) @ (D[b] @ R0).T + pos[b]
            c.N = q.N @ (D[b] @ R0).T
            out.append(c)
        return out

    return f
