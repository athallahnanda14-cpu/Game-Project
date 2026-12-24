"""Anime female base body: SDF torso/limbs/hands + spline driven head. Units metres, Z up, facing -Y, A pose. +X = character's left."""

from core import *

HZ = 1.59
HC = np.array([0, 0.004, HZ])
A_ANG = np.radians(47)
SH = np.array([0.138, 0.014, 1.36])
ARM = np.array([np.sin(A_ANG), 0, -np.cos(A_ANG)])
EL = SH + ARM * 0.262
FA = norm(ARM + np.array([0, -0.07, 0]))
WR = EL + FA * 0.232
HIP = np.array([0.08, 0.006, 0.895])
KN = np.array([0.0745, -0.004, 0.5])
AN = np.array([0.071, 0.026, 0.128])
BALL = np.array([0.076, -0.082, 0.034])
TOE = np.array([0.077, -0.135, 0.024])
HANDX = FA
_pal = norm(np.cross(HANDX, (0, 1, 0)))
HANDZ = norm(np.array([-0.669, 0.02, -0.743]) - HANDX * np.dot((-0.669, 0.02, -0.743), HANDX))
HANDY = np.cross(HANDZ, HANDX)
if HANDY[1] > 0:
    HANDY = -HANDY


def hand_joints():
    """finger joint positions. returns dict name->[4 points], radii"""
    W = WR
    X, Y, Z = (HANDX, HANDY, HANDZ)
    J = {}
    R = {}
    base = {
        "Index": (0.088, 0.0245, 0.001),
        "Middle": (0.092, 0.0075, -0.001),
        "Ring": (0.087, -0.0095, -0.0005),
        "Little": (0.079, -0.0255, 0.002),
    }
    ln = {
        "Index": (0.036, 0.023, 0.019),
        "Middle": (0.041, 0.026, 0.02),
        "Ring": (0.038, 0.024, 0.019),
        "Little": (0.029, 0.018, 0.016),
    }
    sp = {"Index": 0.1, "Middle": 0.02, "Ring": -0.06, "Little": -0.17}
    cu = {"Index": 0.16, "Middle": 0.22, "Ring": 0.28, "Little": 0.32}
    rr = {"Index": 0.0077, "Middle": 0.0079, "Ring": 0.0075, "Little": 0.0066}
    for k in base:
        b = base[k]
        p = W + X * b[0] + Y * b[1] + Z * b[2]
        pts = [p]
        a = cu[k]
        for i, l in enumerate(ln[k]):
            d = norm(X * np.cos(a) + Z * np.sin(a) + Y * sp[k])
            p = p + d * l
            pts.append(p)
            a += cu[k] * (1.1 if i == 0 else 0.7) + 0.05
        J[k] = pts
        R[k] = rr[k]
    p = W + X * 0.022 + Y * 0.023 + Z * 0.004
    pts = [p]
    ds = [
        (norm(X * 0.72 + Y * 0.62 + Z * 0.3), 0.04),
        (norm(X * 0.86 + Y * 0.42 + Z * 0.28), 0.031),
        (norm(X * 0.92 + Y * 0.22 + Z * 0.3), 0.024),
    ]
    for d, l in ds:
        p = p + d * l
        pts.append(p)
    J["Thumb"] = pts
    R["Thumb"] = 0.0092
    return (J, R)


def torso(P, bust=1.0, hip=1.0):
    P.ell((0, 0.01, 1.235), (0.11, 0.078, 0.15), k=0.0)
    P.ell((0, 0.01, 1.08), (0.086, 0.063, 0.115), k=0.05)
    P.ell((0, 0.014, 0.935), (0.126 * hip, 0.088, 0.098), k=0.075)
    P.ell((0, -0.018, 0.985), (0.1, 0.07, 0.085), k=0.05)
    P.cone((0, 0.016, 1.345), (0.11, 0.016, 1.356), 0.05, 0.033, k=0.045)
    P.cone((0, 0.024, 1.36), (0, 0.012, 1.47), 0.036, 0.029, k=0.045, mir=0)
    P.cone((0, 0.012, 1.47), (0, 0.006, 1.545), 0.029, 0.031, k=0.004, mir=0)
    P.cone((0.016, 0.034, 1.402), (0.112, 0.022, 1.368), 0.017, 0.02, k=0.04)
    P.ell((0.06 * hip, 0.046, 0.89), (0.07 * hip, 0.066, 0.082), k=0.045, mir=1)
    b = bust
    P.ell((0.052, -0.034, 1.275), (0.048, 0.043, 0.07), k=0.04, mir=1)
    P.ell((0.0565, -0.06 - 0.012 * (b - 1), 1.228), (0.0525 * b, 0.053 * b, 0.054 * b), R=rotz(0.2), k=0.026, mir=1)
    return P


def tube(P, pts, rs, n=26, k0=0.0, mir=1):
    """smooth limb: dense chain of round cones along a spline with smooth radius"""
    pts = np.asarray(pts, float)
    d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(pts, axis=0), axis=1))]
    d /= d[-1]
    t = np.linspace(0, 1, n)
    C = PchipInterpolator(d, pts, axis=0)(t)
    r = PchipInterpolator(d, rs)(t)
    for i in range(n - 1):
        P.cone(C[i], C[i + 1], r[i], r[i + 1], k=k0 if i == 0 else 0.0015, mir=mir)
    return P


def legs(P):
    tube(
        P,
        [
            (0.0745, 0.01, 0.9),
            (0.0745, 0.006, 0.84),
            (0.0755, 0.002, 0.76),
            (0.076, -0.002, 0.68),
            (0.0755, -0.005, 0.6),
            (0.075, -0.006, 0.54),
            (0.0745, -0.006, 0.5),
            (0.0745, 0.0, 0.455),
            (0.0745, 0.01, 0.4),
            (0.074, 0.014, 0.35),
            (0.073, 0.016, 0.28),
            (0.072, 0.02, 0.21),
            (0.0712, 0.024, 0.16),
            (0.071, 0.026, 0.125),
        ],
        [0.069, 0.0745, 0.0705, 0.064, 0.054, 0.0465, 0.0425, 0.04, 0.0415, 0.041, 0.0345, 0.0275, 0.0243, 0.0245],
        40,
    )
    return P


def feet(P):
    P.cone(AN + [0, 0.012, -0.012], AN + [0.0005, 0.022, -0.042], 0.0285, 0.0235, k=0.02)
    P.cone(AN + [0, 0.004, -0.008], BALL + [0, 0.01, 0.01], 0.029, 0.0265, k=0.03)
    P.ell(BALL + np.array([0, 0, -0.004]), (0.0365, 0.04, 0.0215), k=0.02, mir=1)
    P.cone(BALL + [0, -0.012, -0.006], TOE, 0.0235, 0.015, k=0.02)
    return P


def arms(P, hand=True):
    a = lambda t, off=(0, 0, 0): SH + ARM * 0.262 * t + np.array(off)
    b = lambda t: EL + FA * 0.232 * t
    tube(
        P,
        [a(-0.06), a(0.1), a(0.3), a(0.55), a(0.8), a(0.97), b(0.1), b(0.3), b(0.55), b(0.8), b(1.0)],
        [0.0375, 0.04, 0.0368, 0.033, 0.0292, 0.0272, 0.0278, 0.0282, 0.0246, 0.0203, 0.018],
        40,
    )
    return P


def hands(P):
    J, R = hand_joints()
    X, Y, Z = (HANDX, HANDY, HANDZ)
    Rm = np.stack([X, Y, Z], 1)
    P.cone(WR - X * 0.01, WR + X * 0.018, 0.019, 0.019, k=0.012)
    P.ell(WR + X * 0.046, (0.05, 0.0335, 0.014), R=Rm, k=0.014, mir=1)
    P.ell(WR + X * 0.072, (0.028, 0.0365, 0.0118), R=Rm, k=0.012, mir=1)
    P.ell(WR + X * 0.036 + Y * 0.018 + Z * 0.004, (0.03, 0.016, 0.0135), R=Rm, k=0.012, mir=1)
    for n in ("Index", "Middle", "Ring", "Little", "Thumb"):
        p = J[n]
        r = R[n]
        rs = [r * 1.06, r, r * 0.93, r * 0.72]
        for i in range(3):
            P.cone(p[i], p[i + 1], rs[i], rs[i + 1], k=0.0085 if i == 0 else 0.003)
    return P


_z = np.array(
    [-10.95, -10.62, -9.98, -9.08, -8.0, -7.0, -6.0, -5.0, -4.0, -3.0, -2.0, -1.0, 0, 2, 4, 6, 8, 10, 11.3, 11.9]
)
_w = np.array(
    [0.0, 1.3, 2.25, 3.2, 4.2, 4.98, 5.62, 6.12, 6.48, 6.72, 6.88, 7.0, 7.1, 7.35, 7.5, 7.35, 6.6, 4.8, 2.45, 0]
)
_ff = np.array(
    [5.9, 7.05, 7.62, 7.86, 7.86, 7.94, 8.08, 8.14, 8.1, 8.02, 7.96, 8.0, 8.14, 8.5, 8.48, 7.98, 6.8, 4.55, 1.9, -0.6]
)
_fc = np.array([5.0, 4.8, 4.3, 3.6, 2.8, 2.1, 1.4, 0.8, 0.3, 0, 0, 0, 0, -0.2, -0.4, -0.5, -0.6, -0.6, -0.6, -0.6])
_fb = np.array(
    [
        4.0,
        2.9,
        1.6,
        0.2,
        -1.4,
        -2.9,
        -4.6,
        -6.2,
        -7.4,
        -8.2,
        -8.8,
        -9.3,
        -9.6,
        -10.0,
        -10.0,
        -9.6,
        -8.3,
        -5.9,
        -3.2,
        -0.6,
    ]
)
_t = np.array([5.0, 6.0, 7.0, 8.0, 9.0, 10.0, 10.8, 11.4, 11.75, 11.95])
_q = np.sqrt(np.maximum(1 - ((_t - 3.6) / 8.35) ** 2, 0))
_k = _z <= 4.0
_w = np.r_[_w[_k], 7.52 * _q]
_ff = np.r_[_ff[_k], -0.6 + 9.05 * _q**0.96]
_fb = np.r_[_fb[_k], -0.6 - 9.45 * _q**0.97]
_fc = np.r_[_fc[_k], np.interp(_t, [4, 6], [-0.4, -0.6])]
_z = np.r_[_z[_k], _t]
HS = 1.06
_pw = PchipInterpolator(_z, _w**2)
_pf = PchipInterpolator(_z, (_ff - _fc) ** 2)
_pb = PchipInterpolator(_z, (_fc - _fb) ** 2)
_pc = PchipInterpolator(_z, _fc)
_ze = np.array([-11.3, -9, -7, -4, 0, 4, 8, 12])
_ne = PchipInterpolator(_ze, [2.0, 2.05, 2.15, 2.3, 2.32, 2.2, 2.05, 2.0])
EYE = np.array([3.42, -1.55])


def head_cm(x, f, z):
    """approx signed distance (cm) of the bare head. x lateral, f forward, z up."""
    ax = np.abs(x)
    zc = np.clip(z, -10.94, 11.94)
    w = np.sqrt(np.maximum(_pw(zc), 0.001))
    c = _pc(zc)
    d = f - c
    dp = np.sqrt(np.maximum(_pf(zc), 0.001))
    dn = np.sqrt(np.maximum(_pb(zc), 0.001))
    D = np.where(d > 0, dp, dn)
    n = _ne(zc)
    r = np.maximum(((ax / w) ** n + (np.abs(d) / D) ** n) ** (1 / n), 0.0001)
    rho = np.sqrt(ax * ax + d * d) + 1e-06
    e = rho * (1 - 1 / r) * 0.94
    o = np.maximum(np.abs(z - zc), 0)
    e = np.where(o > 0, np.sqrt(np.maximum(e, 0) ** 2 + o**2), e)
    return e


def _ell(x, f, z, c, r):
    u = ((x - c[0]) / r[0], (f - c[1]) / r[1], (z - c[2]) / r[2])
    k0 = np.sqrt(sum((t * t for t in u)))
    k1 = np.sqrt((u[0] / r[0]) ** 2 + (u[1] / r[1]) ** 2 + (u[2] / r[2]) ** 2)
    return k0 * (k0 - 1) / np.maximum(k1, 1e-06)


def nsmin(a, b, k):
    h = np.maximum(k - np.abs(a - b), 0) / k
    return np.minimum(a, b) - h * h * k * 0.25


def nsmax(a, b, k):
    return -nsmin(-a, -b, k)


def _cone(x, f, z, a, b, r1, r2):
    p = np.stack([x, f, z], -1)
    a = np.array(a, float)
    b = np.array(b, float)
    ba = b - a
    t = np.clip((p - a) @ ba / ba.dot(ba), 0, 1)
    return np.linalg.norm(p - a - t[..., None] * ba, axis=-1) - (r1 + (r2 - r1) * t)


def headfn(P, ears="human", eyes=True):
    """head SDF in metres for world points."""
    P = np.asarray(P, float).reshape(-1, 3)
    x = (P[:, 0] - HC[0]) * 100 / HS
    f = -(P[:, 1] - HC[1]) * 100 / HS
    z = (P[:, 2] - HC[2]) * 100 / HS
    ax = np.abs(x)
    d = head_cm(x, f, z)
    d = nsmin(d, _ell(ax, f, z, (3.95, 4.55, -4.55), (2.35, 2.75, 2.5)), 2.2)
    d = nsmin(d, _cone(ax * 1.0, f, z, (0, 7.45, -1.4), (0, 8.42, -4.75), 0.3, 0.36), 1.5)
    d = nsmin(d, _ell(ax, f, z, (0, 8.72, -4.85), (0.34, 0.46, 0.3)), 0.62)
    if eyes:
        d = nsmax(d, -_ell(ax, f, z, (3.55, 9.15, -1.62), (2.35, 1.72, 1.95)), 1.15)
    d = nsmin(d, _ell(ax, f, z, (0, 7.42, -6.7), (1.05, 0.7, 0.34)), 0.55)
    d = nsmin(d, _ell(ax, f, z, (0, 7.36, -7.42), (0.9, 0.66, 0.34)), 0.55)
    d = nsmax(d, -_ell(ax, f, z, (0, 8.55, -8.25), (1.4, 0.55, 0.42)), 0.8)
    if ears:
        er = _ell(*(lambda q: (q[0], q[1], q[2]))(_rot_ear(ax, f, z)), (0, 0, 0), (0.62, 1.55, 2.65))
        er = nsmax(er, -_ell(*_rot_ear(ax, f, z), (0.75, 0.15, 0.15), (0.55, 0.95, 1.85)), 0.35)
        if ears == "elf":
            er = nsmin(er, _cone(ax, f, z, (7.6, -0.9, -0.6), (11.6, -4.2, 2.6), 1.15, 0.12) if True else er, 0.9)
        d = nsmin(d, er, 0.45)
    return d / 100 * HS


def hw(x, f, z):
    """head cm space -> world"""
    return np.stack(
        [HC[0] + np.asarray(x) * HS / 100, HC[1] - np.asarray(f) * HS / 100, HC[2] + np.asarray(z) * HS / 100], -1
    )


def _rot_ear(ax, f, z):
    X = ax - 7.35
    Fv = f + 0.55
    Z = z + 2.1
    a = 0.34
    c, s = (np.cos(a), np.sin(a))
    X, Fv = (X * c + Fv * s, -X * s + Fv * c)
    b = -0.16
    c, s = (np.cos(b), np.sin(b))
    Fv, Z = (Fv * c - Z * s, Fv * s + Z * c)
    return (X, Fv, Z)


class Body:

    def __init__(s, bust=1.0, hip=1.0, ears="human"):
        s.ears = ears
        s.pt = Prims()
        torso(s.pt, bust, hip)
        s.pa = arms(Prims())
        s.pl = legs(Prims())
        s.pf = feet(Prims())
        s.ph = hands(Prims())

    def torso_d(s, P):
        return s.pt.ev(P)

    def full(s, P, head=True, hand=True, foot=True):
        """whole skin SDF"""
        P = np.asarray(P, float).reshape(-1, 3)
        d = s.pt.ev(P)
        d = nsmin(d, s.pa.ev(P), 0.04)
        l = s.pl.ev(P)
        if foot:
            l = nsmin(l, s.pf.ev(P), 0.02)
        d = nsmin(d, l, 0.045)
        if hand:
            d = nsmin(d, s.ph.ev(P), 0.01)
        if head:
            m = P[:, 2] > 1.4
            if m.any():
                d[m] = nsmin(d[m], headfn(P[m], s.ears), 0.03)
        return d

    def suit(s, P):
        """cloth friendly body (no fingers/head)"""
        P = np.asarray(P, float).reshape(-1, 3)
        d = s.pt.ev(P)
        d = nsmin(d, s.pa.ev(P), 0.04)
        d = nsmin(d, nsmin(s.pl.ev(P), s.pf.ev(P), 0.02), 0.045)
        return d
