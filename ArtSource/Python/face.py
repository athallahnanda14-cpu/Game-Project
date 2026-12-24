"""Anime face features: eyes, lashes, brows, mouth as projected geometry with blend shapes, plus painted textures."""

from body import *
import cairocffi as cairo


def surf_f(x, z, ears="human", lo=2.0, hi=11.0):
    """front surface depth f (cm head space) for lateral x and height z (arrays)"""
    x = np.asarray(x, float)
    z = np.asarray(z, float)
    a = np.full(x.shape, lo)
    b = np.full(x.shape, hi)
    for _ in range(22):
        m = (a + b) / 2
        d = headfn(hw(x.ravel(), m.ravel(), z.ravel()), ears).reshape(x.shape)
        a = np.where(d < 0, m, a)
        b = np.where(d < 0, b, m)
    return (a + b) / 2


def bez(K, n):
    return spline(np.asarray([(k[0], k[1], 0) for k in K]), n)[:, :2]


class EyeStyle:
    """upper / lower lid control points in cm (character left eye)"""

    def __init__(s, up=None, lo=None, blink=None, lash=0.3, wing=0.55, iris=(3.42, -1.62, 1.3, 1.62)):
        s.up = up or [(1.78, -2.02), (2.2, -0.95), (3.05, -0.18), (4.05, -0.16), (4.88, -0.82), (5.36, -1.62)]
        s.lo = lo or [(1.78, -2.02), (2.15, -2.72), (2.95, -3.16), (3.85, -3.16), (4.72, -2.62), (5.36, -1.62)]
        s.blink = blink or [(1.78, -2.1), (2.25, -2.58), (3.05, -2.94), (3.95, -2.95), (4.78, -2.6), (5.42, -1.98)]
        s.smile = [(1.72, -2.35), (2.25, -1.78), (3.05, -1.42), (3.95, -1.42), (4.78, -1.8), (5.45, -2.42)]
        s.lash = lash
        s.wing = wing
        s.iris = iris


def patch(cu, cl, nv, off, mat, ears, uvf, tag, flip=False, ol=0):
    n = len(cu)
    v = np.linspace(0, 1, nv)[:, None, None]
    P = cu[None] * (1 - v) + cl[None] * v
    x, z = (P[..., 0], P[..., 1])
    f = surf_f(x, z, ears) + off
    V = hw(x, f, z).reshape(-1, 3)
    F = gridfaces(n, nv, flip=flip)
    UV = uvf(x, z).reshape(-1, 2)
    return Mesh(V, F, mat, UV, tag=tag, ol=ol)


def refront(M):
    """make faces point to -Y, set clean front normals"""
    n = vnormals(M.V, M.F)
    if n[:, 1].mean() > 0:
        M.F = M.F[:, ::-1].copy()
    M.N = vnormals(M.V, M.F)
    return M


def lidstrip(c, th, off, mat, ears, tag, up=1, extra=None, lift=0.0, nv=4):
    """strip that follows curve c, thickness th(array) grows along the outward curve normal."""
    t = np.gradient(c, axis=0)
    t /= np.linalg.norm(t, axis=1, keepdims=True) + 1e-09
    nrm = np.stack([-t[:, 1], t[:, 0]], 1) * up
    v = np.linspace(-0.12, 1, nv)[:, None, None]
    P = c[None] + nrm[None] * (th[None, :, None] * v)
    x, z = (P[..., 0], P[..., 1])
    base = surf_f(c[:, 0], c[:, 1], ears)
    f = surf_f(x, z, ears)
    q = np.linspace(0, 1, len(c))
    f = (
        np.maximum(f, base[None] - 0.25)
        + off
        + lift * np.clip(np.linspace(-0.12, 1, nv), 0, 1)[:, None] * (0.15 + 0.85 * np.clip(q * 1.7 - 0.25, 0, 1))[None]
    )
    V = hw(x, f, z).reshape(-1, 3)
    return refront(
        Mesh(
            V,
            gridfaces(len(c), nv),
            mat,
            np.stack([np.tile(np.linspace(0, 1, len(c)), nv), np.repeat(np.linspace(0, 1, nv), len(c))], 1),
            tag=tag,
            ol=0,
        )
    )


def build_eyes(st, ears="human", n=33):
    """returns meshes for left eye (x>0) with blend shapes, mirror for right"""
    up, lo, bl, sm = (bez(k, n) for k in (st.up, st.lo, st.blink, st.smile))
    ix, iz, rx, rz = st.iris
    uvf = lambda x, z: np.stack([0.5 + (x - ix) / 5.2, 0.5 + (z - iz) / 5.2], -1)
    out = []
    P = refront(patch(up, lo, 12, 0.035, "eye", ears, uvf, "eye"))

    def key(Mfn):
        return lambda M: Mfn - M.V

    B = refront(patch(bl - [0, -0.02], bl - [0, 0.02], 12, -0.02, "eye", ears, uvf, "eye"))
    S = refront(patch(sm - [0, -0.02], sm - [0, 0.02], 12, -0.02, "eye", ears, uvf, "eye"))
    W = refront(patch(up + [0, 0.22], lo - [0, 0.1], 12, 0.035, "eye", ears, uvf, "eye"))
    P.keys = {"Blink": B.V - P.V, "EyeSmile": S.V - P.V, "EyeWide": W.V - P.V}
    out.append(P)
    u = np.linspace(0, 1, n)
    th = st.lash * (0.22 + 0.95 * np.sin(np.clip(u * 1.02, 0, 1) * np.pi * 0.6) ** 1.2) * np.where(u > 0.97, 0.6, 1)

    def ext(c, w=1.0):
        e = c[-1]
        d = c[-1] - c[-3]
        d = d / np.linalg.norm(d)
        d2 = np.array([0.9, -0.1 + 0.3 * w])
        d2 /= np.linalg.norm(d2)
        k = np.linspace(0, 1, 9)[1:, None]
        tail = e + (d * 0.35 * (1 - k) + d2 * (0.65 + 0.35 * k)) * k * st.wing
        return np.vstack([c, tail])

    thx = np.r_[th, th[-1] * np.linspace(1, 0.04, 8)]
    L = lidstrip(ext(up), thx, 0.1, "lash", ears, "lash", lift=0.28)
    L.keys = {
        "Blink": lidstrip(ext(bl, -0.4), thx * 0.75, 0.1, "lash", ears, "lash", lift=0.28).V - L.V,
        "EyeSmile": lidstrip(ext(sm, -0.8), thx * 0.75, 0.1, "lash", ears, "lash", lift=0.28).V - L.V,
        "EyeWide": lidstrip(ext(up + [0, 0.22]), thx, 0.1, "lash", ears, "lash", lift=0.28).V - L.V,
    }
    out.append(L)

    def spikes(c, k=1.0):
        ms = []
        for q, ln, an in ((0.6, 0.46, 1.05), (0.74, 0.58, 0.78), (0.88, 0.66, 0.42)):
            i = int(q * (n - 1))
            p = c[i] + [0, st.lash * 0.55]
            d = np.array([np.cos(an * k), np.sin(an * k)])
            s = np.array([-d[1], d[0]])
            t = np.linspace(0, 1, 6)[:, None]
            mid = p + d * ln * t + np.array([0.18, 0.02]) * t**2 * ln
            w = 0.115 * (1 - t) ** 0.8 + 0.004
            x = np.stack([mid[:, 0] - s[0] * w[:, 0], mid[:, 0] + s[0] * w[:, 0]], 0)
            z = np.stack([mid[:, 1] - s[1] * w[:, 0], mid[:, 1] + s[1] * w[:, 0]], 0)
            f = surf_f(np.clip(x, 0, 6.2), z, ears) + 0.22 + 0.55 * t[:, 0][None] ** 1.3
            ms.append(refront(Mesh(hw(x, f, z).reshape(-1, 3), gridfaces(6, 2), "lash", tag="lash", ol=0)))
        return merge(ms)

    K = spikes(up)
    K.keys = {
        "Blink": spikes(bl, 0.1).V - K.V,
        "EyeSmile": spikes(sm, 0.0).V - K.V,
        "EyeWide": spikes(up + [0, 0.22]).V - K.V,
    }
    out.append(K)
    i0 = int(n * 0.3)
    lw = 0.085 * np.sin(np.linspace(0.05, 1, n - i0) * np.pi * 0.8) + 0.008
    o = lidstrip(lo[i0:], lw, 0.06, "lash", ears, "lash", up=-1, lift=0.03)
    o.keys = {
        "Blink": lidstrip(bl[i0:] - [0, 0.05], lw * 0.2, 0.02, "lash", ears, "lash", up=-1).V - o.V,
        "EyeSmile": lidstrip(sm[i0:] - [0, 0.05], lw * 0.2, 0.02, "lash", ears, "lash", up=-1).V - o.V,
    }
    out.append(o)
    cr = up[4:-3] + np.stack([np.linspace(0.0, 0.1, n - 7), 0.3 + 0.1 * np.sin(np.linspace(0, np.pi, n - 7))], 1)
    cw = 0.055 * np.sin(np.linspace(0.02, 0.98, n - 7) * np.pi) ** 0.7 + 0.004
    c = lidstrip(cr, cw, 0.05, "crease", ears, "crease")
    b2 = bl[4:-3] + [0, 1.35]
    c.keys = {
        "Blink": lidstrip(b2, cw, 0.05, "crease", ears, "crease").V - c.V,
        "EyeSmile": lidstrip(b2 + [0, 0.3], cw, 0.05, "crease", ears, "crease").V - c.V,
    }
    out.append(c)
    return out


def build_brow(ears="human", pts=((1.75, 1.18), (2.7, 1.62), (3.9, 1.78), (5.0, 1.52), (5.75, 0.92)), w=0.2):
    n = 21
    c = bez(pts, n)
    u = np.linspace(0, 1, n)
    th = w * np.sin(np.clip(u * 0.9 + 0.1, 0, 1) * np.pi) ** 0.55 * (1.1 - 0.55 * u) + 0.008

    def mk(c):
        return lidstrip(c, th, 0.14, "brow", ears, "brow")

    M = mk(c)
    k = 1 - u
    M.keys = {
        "BrowAngry": mk(c + np.stack([-0.15 * k, -0.62 * k + 0.3 * u], 1)).V - M.V,
        "BrowSad": mk(c + np.stack([0 * u, 0.55 * k - 0.38 * u], 1)).V - M.V,
        "BrowUp": mk(c + [0, 0.5]).V - M.V,
    }
    return M


def build_mouth(ears="human", w=1.02, z=-7.02, smile=0.12, n=25):
    u = np.linspace(-1, 1, n)
    x = u * w

    def curve(sm, op=0, wd=1.0, side=1):
        return np.stack(
            [
                x * wd,
                z
                + sm * np.abs(u) ** 1.8
                + -0.05 * np.cos(u * np.pi) * 0.6
                + side * op * np.sqrt(np.maximum(1 - u**2, 0)),
            ],
            1,
        )

    uvf = lambda X, Z: np.stack([0.5 + X / 3.0, 0.5 + (Z - z) / 3.0], -1)
    out = []
    S = {
        "": (smile, 0, 1.0, 0),
        "MouthSmile": (0.42, 0, 1.18, 0),
        "MouthA": (smile * 0.8, 0.46, 0.82, 0.3),
        "MouthO": (0.0, 0.34, 0.42, 0.26),
        "MouthGrin": (0.4, 0.4, 1.15, 0.02),
        "MouthFrown": (-0.24, 0, 0.9, 0),
    }

    def inner(k):
        sm, op, wd, sh = S[k]
        a = curve(sm, op, wd, 0.35)
        b = curve(sm, op, wd, -1.45)
        return refront(patch(a + [0, 0.012], b - [0, 0.012], 8, 0.03, "mouth", ears, uvf, "mouth"))

    I = inner("")
    I.keys = {k: inner(k).V - I.V for k in S if k}
    out.append(I)
    lw = 0.062 * (1 - 0.55 * u**2) + 0.012

    def line(k, side):
        sm, op, wd, sh = S[k]
        c = curve(sm, op, wd, 0.35 if side > 0 else -1.45)
        return lidstrip(c, lw * (1 if side > 0 else 0.55), 0.05, "mline", ears, "mline", up=side)

    for sd in (1, -1):
        L = line("", sd)
        L.keys = {k: line(k, sd).V - L.V for k in S if k}
        out.append(L)
    q = np.linspace(-1, 1, 13)
    c = np.stack([q * 0.42, -7.98 - 0.05 * (1 - q**2)], 1)
    out.append(lidstrip(c, 0.055 * (1 - q**2) + 0.004, 0.04, "lipsh", ears, "lipsh"))
    return out


def nose_mark(ears="human"):
    q = np.linspace(-1, 1, 9)
    c = np.stack([0.1 + q * 0.16, -5.22 + 0.03 * q**2], 1)
    return lidstrip(c, 0.05 * (1 - q**2) + 0.004, 0.05, "lipsh", ears, "lipsh")


def surface(w, h):
    s = cairo.ImageSurface(cairo.FORMAT_ARGB32, w, h)
    return (s, cairo.Context(s))


def to_np(s):
    a = np.frombuffer(s.get_data(), np.uint8).reshape(s.get_height(), s.get_width(), 4).astype(np.float32)
    al = a[..., 3:4] / 255
    rgb = np.where(al > 0, a[..., :3] / np.maximum(al, 0.0001), 0)
    return np.dstack([np.clip(rgb[..., ::-1], 0, 255), a[..., 3]]).astype(np.uint8)


def rgb(h, a=1.0):
    h = h.lstrip("#")
    return tuple((int(h[i : i + 2], 16) / 255 for i in (0, 2, 4))) + (a,)


def eye_texture(
    top="#1d2f7a",
    mid="#3f7be0",
    bot="#9fe8ff",
    ring="#141c48",
    pupil="#0c1130",
    glow="#e8fbff",
    N=1024,
    star=None,
    st=EyeStyle(),
):
    s, c = surface(N, N)
    c.set_source_rgba(0.985, 0.985, 1, 1)
    c.paint()
    K = N / 5.2
    cx, cy = (N / 2, N / 2)
    ix, iz, rx, rz = st.iris
    rx *= K
    rz *= K
    g = cairo.LinearGradient(0, cy - 1.9 * K, 0, cy + 0.35 * K)
    g.add_color_stop_rgba(0, 0.55, 0.6, 0.8, 1)
    g.add_color_stop_rgba(0.55, 0.74, 0.78, 0.92, 0.9)
    g.add_color_stop_rgba(1, 1, 1, 1, 0)
    c.set_source(g)
    c.paint()

    def oval(x, y, a, b):
        c.save()
        c.translate(x, y)
        c.scale(a, b)
        c.arc(0, 0, 1, 0, 2 * np.pi)
        c.restore()

    oval(cx, cy, rx * 1.03, rz * 1.02)
    c.set_source_rgba(*rgb(ring))
    c.fill()
    oval(cx, cy, rx * 0.94, rz * 0.945)
    c.save()
    c.clip()
    g = cairo.LinearGradient(0, cy - rz, 0, cy + rz)
    g.add_color_stop_rgba(0, *rgb(top))
    g.add_color_stop_rgba(0.42, *rgb(mid))
    g.add_color_stop_rgba(1, *rgb(bot))
    c.set_source(g)
    c.paint()
    rng = np.random.RandomState(3)
    for i in range(120):
        a = rng.rand() * 2 * np.pi
        r0 = 0.42 + 0.1 * rng.rand()
        r1 = 0.72 + 0.26 * rng.rand()
        c.set_line_width((0.6 + 2.2 * rng.rand()) * N / 1024)
        c.set_source_rgba(*(rgb(glow, 0.1 + 0.22 * rng.rand()) if i % 2 else rgb(top, 0.16)))
        c.move_to(cx + np.cos(a) * rx * r0, cy + np.sin(a) * rz * r0)
        c.line_to(cx + np.cos(a) * rx * r1, cy + np.sin(a) * rz * r1)
        c.stroke()
    g = cairo.RadialGradient(cx, cy + rz * 0.62, 0, cx, cy + rz * 0.55, rz * 0.78)
    g.add_color_stop_rgba(0, *rgb(glow, 0.85))
    g.add_color_stop_rgba(0.45, *rgb(bot, 0.55))
    g.add_color_stop_rgba(1, *rgb(bot, 0))
    c.set_source(g)
    c.paint()
    c.restore()
    oval(cx, cy - rz * 0.02, rx * 0.46, rz * 0.47)
    c.set_source_rgba(*rgb(ring, 0.35))
    c.fill()
    oval(cx, cy - rz * 0.03, rx * 0.38, rz * 0.41)
    c.set_source_rgba(*rgb(pupil))
    c.fill()
    if star:
        c.save()
        c.translate(cx, cy - rz * 0.03)
        c.scale(rx * 0.3, rz * 0.32)
        for i in range(8):
            a = i * np.pi / 4 - np.pi / 2
            r = 1 if i % 2 == 0 else 0.3
            (c.move_to if i == 0 else c.line_to)(np.cos(a) * r, np.sin(a) * r)
        c.close_path()
        c.restore()
        c.set_source_rgba(*rgb(star))
        c.fill()
    oval(cx, cy, rx * 0.94, rz * 0.945)
    c.save()
    c.clip()
    g = cairo.LinearGradient(0, cy - rz, 0, cy - rz * 0.05)
    g.add_color_stop_rgba(0, *rgb(pupil, 0.8))
    g.add_color_stop_rgba(0.55, *rgb(top, 0.38))
    g.add_color_stop_rgba(1, *rgb(top, 0))
    c.set_source(g)
    c.paint()
    c.restore()
    oval(cx - rx * 0.36, cy - rz * 0.42, rx * 0.25, rz * 0.21)
    c.set_source_rgba(1, 1, 1, 0.98)
    c.fill()
    oval(cx + rx * 0.4, cy + rz * 0.4, rx * 0.13, rz * 0.11)
    c.set_source_rgba(1, 1, 1, 0.92)
    c.fill()
    oval(cx - rx * 0.05, cy - rz * 0.66, rx * 0.09, rz * 0.06)
    c.set_source_rgba(1, 1, 1, 0.7)
    c.fill()
    return to_np(s)


def mouth_texture(N=256):
    s, c = surface(N, N)
    K = N / 3.0
    c.set_source_rgba(*rgb("#7d2a35"))
    c.paint()
    c.rectangle(0, 0, N, N / 2 - 0.05 * K)
    c.set_source_rgba(*rgb("#5f1c28"))
    c.fill()
    c.save()
    c.translate(N / 2, N / 2 + 0.52 * K)
    c.scale(0.55 * K, 0.3 * K)
    c.arc(0, 0, 1, 0, 2 * np.pi)
    c.restore()
    c.set_source_rgba(*rgb("#e8808a"))
    c.fill()
    return to_np(s)


def skin_texture(blush="#ff8f8f", lip="#ff8c90", N=1024, lid="#ff9d95", cheek=0.24):
    """multiplier texture (white = plain skin), planar face projection: u=.5+x/18, v=.5+z/26"""
    s, c = surface(N, N)
    c.set_source_rgba(1, 1, 1, 1)
    c.paint()
    X = lambda x: (0.5 + x / 18) * N
    Y = lambda z: (0.5 - z / 26) * N

    def blob(x, z, rx, rz, col, a):
        c.save()
        c.translate(X(x), Y(z))
        c.scale(rx / 18 * N, rz / 26 * N)
        g = cairo.RadialGradient(0, 0, 0, 0, 0, 1)
        for t in np.linspace(0, 1, 9):
            g.add_color_stop_rgba(t, *rgb(col, a * (1 - t * t) ** 2))
        c.set_source(g)
        c.arc(0, 0, 1, 0, 2 * np.pi)
        c.fill()
        c.restore()

    for m in (1, -1):
        blob(4.5 * m, -4.05, 2.7, 1.25, blush, cheek)
        blob(3.6 * m, 0.35, 2.4, 0.95, lid, 0.22)
        blob(4.9 * m, -3.0, 1.3, 0.6, lid, 0.22)
    blob(0, -4.75, 0.7, 0.5, blush, 0.16)
    blob(0, -10.2, 1.5, 0.8, blush, 0.07)
    blob(0, -7.42, 1.0, 0.46, lip, 0.5)
    blob(0, -6.72, 0.9, 0.3, lip, 0.34)
    return to_np(s)


def skin_uv(V):
    x = (V[:, 0] - HC[0]) * 100 / HS
    z = (V[:, 2] - HC[2]) * 100 / HS
    f = -(V[:, 1] - HC[1]) * 100 / HS
    u = 0.5 + x / 18
    v = 0.5 + z / 26
    bad = (z < -11.6) | (f < 0)
    return np.stack([np.where(bad, 0.02, u), np.where(bad, 0.98, v)], 1)
