"""Core geometry helpers for the Lumenfall character pipeline (SDF modelling, lofts, clipping, preview render)."""

import ctypes, os, numpy as np
from scipy.interpolate import PchipInterpolator, CubicSpline
from scipy import ndimage

_L = ctypes.CDLL(os.path.join(os.path.dirname(os.path.abspath(__file__)), "libsdfc.so"))
_fp = ctypes.POINTER(ctypes.c_float)
_ip = ctypes.POINTER(ctypes.c_int)


def _f(a):
    return a.ctypes.data_as(_fp)


def _i(a):
    return a.ctypes.data_as(_ip)


F32 = np.float32


def rot_from_axes(x, y, z):
    return np.array([x, y, z], float)


def rotx(a):
    c, s = (np.cos(a), np.sin(a))
    return np.array([[1, 0, 0], [0, c, -s], [0, s, c]])


def roty(a):
    c, s = (np.cos(a), np.sin(a))
    return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])


def rotz(a):
    c, s = (np.cos(a), np.sin(a))
    return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])


def norm(v, ax=-1):
    v = np.asarray(v, float)
    return v / (np.linalg.norm(v, axis=ax, keepdims=True) + 1e-12)


class Prims:
    """List of SDF primitives folded in order with smooth union / subtraction."""

    def __init__(s):
        s.p = []

    def _add(s, t, op, k, mir, par):
        q = np.zeros(24, F32)
        q[0], q[1], q[2], q[3] = (t, op, k, mir)
        q[4 : 4 + len(par)] = par
        s.p.append(q)
        return s

    def cone(s, a, b, r1, r2, k=0.02, mir=1, op=0):
        return s._add(0, op, k, mir, [*a, *b, r1, r2])

    def ell(s, c, r, R=None, k=0.02, mir=0, op=0):
        R = np.eye(3) if R is None else R
        return s._add(1, op, k, mir, [*c, *r, *np.asarray(R).T.ravel()])

    def box(s, c, h, R=None, rd=0.005, k=0.01, mir=0, op=0):
        R = np.eye(3) if R is None else R
        return s._add(2, op, k, mir, [*c, *h, *np.asarray(R).T.ravel(), rd])

    def ev(s, P):
        P = np.ascontiguousarray(P.reshape(-1, 3), F32)
        A = np.ascontiguousarray(np.array(s.p, F32))
        o = np.zeros(len(P), F32)
        _L.sdf_eval(_f(P), len(P), _f(A), len(s.p), _f(o))
        return o


def grid(b0, b1, h):
    ax = [np.arange(b0[i], b1[i] + h, h, dtype=F32) for i in range(3)]
    G = np.stack(np.meshgrid(*ax, indexing="ij"), -1)
    return (ax, G)


def march(vol, b0, h, lvl=0.0):
    from skimage.measure import marching_cubes

    v, f, _, _ = marching_cubes(vol, lvl, spacing=(h, h, h), allow_degenerate=False)
    return (v + np.asarray(b0), f.astype(np.int32))


def grad(fn, V, e=0.0006):
    V = np.asarray(V, float)
    g = np.zeros_like(V)
    for i in range(3):
        d = np.zeros(3)
        d[i] = e
        g[:, i] = fn(V + d) - fn(V - d)
    return norm(g)


def project(fn, V, it=2, e=0.0006):
    for _ in range(it):
        d = fn(V)
        V = V - grad(fn, V, e) * d[:, None]
    return V


def simplify(V, F, target):
    import fast_simplification as fs

    if len(F) <= target:
        return (V, F)
    v, f = fs.simplify(V.astype(F32), F.astype(np.int32), target_count=int(target), agg=4)
    return (v.astype(float), f.astype(np.int32))


def vnormals(V, F):
    n = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])
    N = np.zeros_like(V, float)
    for i in range(3):
        np.add.at(N, F[:, i], n)
    return norm(N)


def compact(F, *arrs):
    u, inv = np.unique(F.ravel(), return_inverse=True)
    return (inv.reshape(F.shape).astype(np.int32),) + tuple((None if a is None else a[u] for a in arrs))


def clip(V, F, s, attrs=()):
    """Keep the part of the mesh where scalar s>0, cutting triangles exactly on the iso line. Returns V,F,attrs,border polylines edges."""
    s = np.where(np.abs(s) < 1e-07, 1e-07, s)
    pos = s > 0
    c = pos[F].sum(1)
    keep = F[c == 3]
    A = [V] + list(attrs)
    newA = [[] for _ in A]
    nV = len(V)
    cache = {}

    def cut(a, b):
        key = (a, b) if a < b else (b, a)
        if key in cache:
            return cache[key]
        t = s[a] / (s[a] - s[b])
        for k, arr in enumerate(A):
            newA[k].append(arr[a] * (1 - t) + arr[b] * t)
        cache[key] = nV + len(cache)
        return cache[key]

    out = []
    border = []
    for tri in F[(c == 1) | (c == 2)]:
        i = [int(x) for x in tri]
        p = [pos[x] for x in i]
        if sum(p) == 1:
            k = p.index(True)
            a, b, d = (i[k], i[(k + 1) % 3], i[(k + 2) % 3])
            x, y = (cut(a, b), cut(a, d))
            out.append((a, x, y))
            border.append((x, y))
        else:
            k = p.index(False)
            a, b, d = (i[k], i[(k + 1) % 3], i[(k + 2) % 3])
            x, y = (cut(a, b), cut(a, d))
            out += [(x, b, d), (x, d, y)]
            border.append((y, x))
    F2 = np.concatenate([keep, np.array(out, np.int32).reshape(-1, 3)]).astype(np.int32)
    A = [np.concatenate([arr, np.array(n).reshape((-1,) + arr.shape[1:])]) if n else arr for arr, n in zip(A, newA)]
    u, inv = np.unique(F2.ravel(), return_inverse=True)
    remap = -np.ones(len(A[0]), int)
    remap[u] = np.arange(len(u))
    return (
        A[0][u],
        inv.reshape(-1, 3).astype(np.int32),
        [a[u] for a in A[1:]],
        remap[np.array(border, int).reshape(-1, 2)] if border else np.zeros((0, 2), int),
    )


def chains(E):
    """Order border edges into polylines (list of index arrays, closed flag)."""
    nxt = {}
    for a, b in E:
        if a != b:
            nxt.setdefault(a, []).append(b)
    used = set()
    res = []
    starts = [a for a in nxt if a not in set((b for _, b in E))] + list(nxt)
    for st in starts:
        if st in used:
            continue
        line = [st]
        used.add(st)
        cur = st
        while cur in nxt:
            c = [x for x in nxt[cur] if x not in used]
            if not c:
                break
            cur = c[0]
            used.add(cur)
            line.append(cur)
        closed = cur in nxt and st in nxt[cur]
        if len(line) > 3:
            res.append((np.array(line), closed))
    return res


def resample(P, n, closed=False):
    P = np.asarray(P, float)
    Q = np.vstack([P, P[:1]]) if closed else P
    d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(Q, axis=0), axis=1))]
    keep = np.r_[True, np.diff(d) > 1e-09]
    d, Q = (d[keep], Q[keep])
    t = np.linspace(0, d[-1], n + 1)[:-1] if closed else np.linspace(0, d[-1], n)
    return np.stack([np.interp(t, d, Q[:, i]) for i in range(Q.shape[1])], -1)


def smooth_line(P, it=3, closed=False):
    P = P.copy()
    for _ in range(it):
        if closed:
            P = 0.5 * P + 0.25 * (np.roll(P, 1, 0) + np.roll(P, -1, 0))
        else:
            P[1:-1] = 0.5 * P[1:-1] + 0.25 * (P[:-2] + P[2:])
    return P


def spline(K, n):
    K = np.asarray(K, float)
    d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(K[:, :3], axis=0), axis=1))]
    d /= d[-1]
    return CubicSpline(d, K, axis=0)(np.linspace(0, 1, n))


class Mesh:
    """Triangle mesh with uv, normals, ao/outline vertex colour, material name and optional skin weights."""

    def __init__(s, V, F, mat, UV=None, N=None, W=None, ao=None, ol=1.0, cull=1, tag=""):
        s.V = np.asarray(V, float)
        s.F = np.asarray(F, np.int32)
        s.mat = mat
        s.UV = np.zeros((len(s.V), 2)) if UV is None else np.asarray(UV, float)
        s.N = vnormals(s.V, s.F) if N is None else np.asarray(N, float)
        s.W = W
        s.ao = np.ones(len(s.V)) if ao is None else ao
        s.ol = np.full(len(s.V), float(ol)) if np.isscalar(ol) else ol
        s.cull = cull
        s.tag = tag
        s.keys = {}

    def copy(s):
        import copy

        return copy.deepcopy(s)

    def xform(s, M, t=(0, 0, 0)):
        s.V = s.V @ np.asarray(M).T + np.asarray(t)
        s.N = norm(s.N @ np.linalg.inv(M))
        if np.linalg.det(M) < 0:
            s.F = s.F[:, ::-1]
        for k in s.keys:
            s.keys[k] = s.keys[k] @ np.asarray(M).T
        return s

    def mirror(s):
        m = s.copy()
        m.V[:, 0] *= -1
        m.N[:, 0] *= -1
        m.F = m.F[:, ::-1].copy()
        for k in m.keys:
            m.keys[k][:, 0] *= -1
        return m


def fix_seam(M):
    """split triangles that wrap around the u seam so the texture does not smear"""
    u = M.UV[:, 0][M.F]
    bad = u.max(1) - u.min(1) > 0.5
    if not bad.any():
        return M
    F = M.F.copy()
    low = np.unique(F[bad][u[bad] < 0.5])
    n = len(M.V)
    mp = {int(v): n + i for i, v in enumerate(low)}
    fb = F[bad]
    ub = u[bad]
    for i in range(3):
        m = ub[:, i] < 0.5
        fb[m, i] = [mp[int(v)] for v in fb[m, i]]
    F[bad] = fb
    M.F = F
    ext = lambda a: np.concatenate([a, a[low]])
    M.V, M.N, M.ao, M.ol = (ext(M.V), ext(M.N), ext(M.ao), ext(M.ol))
    uv = M.UV[low].copy()
    uv[:, 0] += 1
    M.UV = np.concatenate([M.UV, uv])
    if M.W is not None:
        M.W = {k: ext(w) for k, w in M.W.items()}
    M.keys = {k: ext(w) for k, w in M.keys.items()}
    return M


def merge(ms, mat=None):
    o = 0
    V, F, U, N, A, O = ([], [], [], [], [], [])
    for m in ms:
        V.append(m.V)
        F.append(m.F + o)
        U.append(m.UV)
        N.append(m.N)
        A.append(m.ao)
        O.append(m.ol)
        o += len(m.V)
    r = Mesh(
        np.concatenate(V),
        np.concatenate(F),
        mat or ms[0].mat,
        np.concatenate(U),
        np.concatenate(N),
        None,
        np.concatenate(A),
        np.concatenate(O),
        ms[0].cull,
        ms[0].tag,
    )
    ks = set((k for m in ms for k in m.keys))
    for k in ks:
        r.keys[k] = np.concatenate([m.keys.get(k, np.zeros_like(m.V)) for m in ms])
    if all((m.W is not None for m in ms)):
        r.W = merge_w([m.W for m in ms])
    return r


def merge_w(Ws):
    names = sorted(set((k for w in Ws for k in w)))
    n = [len(next(iter(w.values()))) for w in Ws]
    return {k: np.concatenate([w.get(k, np.zeros(c)) for w, c in zip(Ws, n)]) for k in names}


def gridfaces(nu, nv, closed_u=False, flip=False):
    """Faces for a (nv rows, nu cols) vertex grid stored row major."""
    U = nu if closed_u else nu - 1
    i, j = np.meshgrid(np.arange(U), np.arange(nv - 1))
    i = i.ravel()
    j = j.ravel()
    i2 = (i + 1) % nu
    a, b, c, d = (j * nu + i, j * nu + i2, (j + 1) * nu + i2, (j + 1) * nu + i)
    F = np.concatenate([np.stack([a, b, c], 1), np.stack([a, c, d], 1)])
    return (F[:, ::-1] if flip else F).astype(np.int32)


def frames(P, up=None, closed=False):
    """Rotation minimising frames along a polyline: tangent, normal, binormal."""
    P = np.asarray(P, float)
    T = np.gradient(P, axis=0) if not closed else np.roll(P, -1, 0) - np.roll(P, 1, 0)
    T = norm(T)
    n = np.asarray(up if up is not None else (0, 0, 1), float)
    if np.ndim(n) == 2:
        N = norm(n - (n * T).sum(1, keepdims=True) * T)
        return (T, N, np.cross(T, N))
    n = n - T[0] * n.dot(T[0])
    if np.linalg.norm(n) < 0.0001:
        n = np.cross(T[0], (1, 0, 0))
    N = [norm(n)]
    for i in range(1, len(P)):
        v = N[-1] - T[i] * N[-1].dot(T[i])
        N.append(norm(v))
    N = np.array(N)
    return (T, N, np.cross(T, N))


def sweep(P, prof, mat, up=None, closed=False, scale=None, uvs=1.0, caps=True, ol=1.0, tag=""):
    """Sweep a closed 2D profile [(n,b)...] along a polyline. scale: per point (sn,sb)."""
    P = np.asarray(P, float)
    prof = np.asarray(prof, float)
    T, N, B = frames(P, up, closed)
    m = len(prof)
    n = len(P)
    sc = np.ones((n, 2)) if scale is None else np.asarray(scale, float).reshape(n, -1) * np.ones((1, 2))
    V = (
        P[:, None]
        + N[:, None] * (prof[None, :, :1] * sc[:, None, :1])
        + B[:, None] * (prof[None, :, 1:] * sc[:, None, 1:])
    )
    V = V.reshape(-1, 3)
    L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]
    UV = np.stack([np.tile(np.arange(m) / m, n), np.repeat(L * uvs, m)], 1)
    F = gridfaces(m, n, True, True)
    if closed:
        a = (n - 1) * m + np.arange(m)
        b = np.arange(m)
        a2 = np.roll(a, -1)
        b2 = np.roll(b, -1)
        F = np.concatenate([F, np.stack([a, b2, a2], 1), np.stack([a, b, b2], 1)])
    elif caps:
        c0, c1 = (len(V), len(V) + 1)
        V = np.vstack([V, P[:1], P[-1:]])
        UV = np.vstack([UV, UV[:1], UV[-1:]])
        k = np.arange(m)
        k2 = np.roll(k, -1)
        e = (n - 1) * m
        F = np.concatenate([F, np.stack([np.full(m, c0), k, k2], 1), np.stack([np.full(m, c1), e + k2, e + k], 1)])
    return orient(Mesh(V, F, mat, UV, ol=ol, tag=tag), P)


def orient(M, C):
    from scipy.spatial import cKDTree

    c = np.asarray(C, float).reshape(-1, 3)
    _, i = cKDTree(c).query(M.V)
    if ((M.V - c[i]) * M.N).sum() < 0:
        M.F = M.F[:, ::-1].copy()
        M.N = -M.N
    return M


def ellprof(a, b, n=8, p=2.0, ph=0):
    t = np.arange(n) / n * 2 * np.pi + ph
    c, s = (np.cos(t), np.sin(t))
    return np.stack([a * np.sign(c) * np.abs(c) ** (2 / p), b * np.sign(s) * np.abs(s) ** (2 / p)], 1)


def solidify(M, t, mat=None, inner_mat=None):
    """Give an open surface thickness t inwards and close its border."""
    V, F, N = (M.V, M.F, M.N)
    n = len(V)
    Vi = V - N * (t if np.isscalar(t) else t[:, None])
    e = np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]])
    key = np.sort(e, 1)
    _, idx, cnt = np.unique(key, axis=0, return_index=True, return_counts=True)
    be = e[idx[cnt == 1]]
    F2 = np.concatenate(
        [
            F,
            F[:, ::-1] + n,
            np.stack([be[:, 1], be[:, 0], be[:, 0] + n], 1),
            np.stack([be[:, 1], be[:, 0] + n, be[:, 1] + n], 1),
        ]
    ).astype(np.int32)
    r = Mesh(
        np.concatenate([V, Vi]),
        F2,
        mat or M.mat,
        np.concatenate([M.UV, M.UV]),
        np.concatenate([N, -N]),
        None,
        np.concatenate([M.ao, M.ao * 0.75]),
        np.concatenate([M.ol, M.ol * 0]),
        M.cull,
        M.tag,
    )
    if M.W is not None:
        r.W = {k: np.concatenate([w, w]) for k, w in M.W.items()}
    return r


class CMat(ctypes.Structure):
    _fields_ = [
        ("type", ctypes.c_int),
        ("col", ctypes.c_float * 3),
        ("s1", ctypes.c_float * 3),
        ("s2", ctypes.c_float * 3),
        ("spec", ctypes.c_float),
        ("rim", ctypes.c_float),
        ("emis", ctypes.c_float),
        ("tex", ctypes.c_int),
        ("cull", ctypes.c_int),
        ("alpha", ctypes.c_float),
        ("pad", ctypes.c_float * 8),
    ]


TYPES = dict(cloth=0, skin=1, metal=2, hair=3, gem=4, flat=5)


def hexl(h):
    h = h.lstrip("#")
    c = np.array([int(h[i : i + 2], 16) for i in (0, 2, 4)]) / 255.0
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def mat(
    type="cloth",
    col="#ffffff",
    s1=(0.62, 0.58, 0.72),
    s2=(0.42, 0.38, 0.56),
    spec=0.4,
    rim=0.6,
    emis=0,
    tex=None,
    cull=1,
    bias=0.0,
):
    return dict(type=type, col=col, s1=s1, s2=s2, spec=spec, rim=rim, emis=emis, tex=tex, cull=cull, bias=bias)


def render(
    meshes,
    mats,
    W=900,
    H=1400,
    yaw=0,
    pitch=0,
    target=(0, 0, 0.86),
    dist=6.0,
    fov=18,
    L=(-0.45, -0.75, 0.62),
    bg=(0.8, 0.84, 0.9),
    ss=2,
    outline=0.0011,
    lightcol=(1.0, 0.985, 0.96),
    amb=(0.93, 0.95, 1.02),
    ortho=False,
):
    names = list(mats)
    texs = []
    arr = (CMat * len(names))()
    for i, k in enumerate(names):
        m = mats[k]
        c = arr[i]
        c.type = TYPES[m["type"]]
        c.col[:] = hexl(m["col"]) if isinstance(m["col"], str) else m["col"]
        c.s1[:] = m["s1"]
        c.s2[:] = m["s2"]
        c.spec = m["spec"]
        c.rim = m["rim"]
        c.emis = m["emis"]
        c.cull = m["cull"]
        c.alpha = 1
        c.tex = -1
        c.pad[0] = m.get("bias", 0)
        if m["tex"] is not None:
            c.tex = len(texs)
            t = m["tex"]
            t = t if t.shape[2] == 4 else np.dstack([t, np.full(t.shape[:2], 255, np.uint8)])
            texs.append(np.ascontiguousarray(t))
    V = np.ascontiguousarray(np.concatenate([m.V for m in meshes]), F32)
    N = np.ascontiguousarray(np.concatenate([m.N for m in meshes]), F32)
    UV = np.ascontiguousarray(np.concatenate([m.UV for m in meshes]), F32)
    AO = np.ascontiguousarray(np.concatenate([np.stack([m.ao, m.ol, m.ao, m.ao], 1) for m in meshes]), F32)
    o = 0
    Fs = []
    Ms = []
    for m in meshes:
        Fs.append(m.F + o)
        Ms.append(np.full(len(m.F), names.index(m.mat), np.int32))
        o += len(m.V)
    F = np.ascontiguousarray(np.concatenate(Fs), np.int32)
    FM = np.ascontiguousarray(np.concatenate(Ms))
    y, p = (np.radians(yaw), np.radians(pitch))
    fwd = -np.array([np.sin(y) * np.cos(p), -np.cos(y) * np.cos(p), np.sin(p)])
    right = norm(np.cross(fwd, (0, 0, 1)))
    up = np.cross(right, fwd)
    eye = np.asarray(target) - fwd * dist
    view = np.zeros((3, 4), F32)
    view[0, :3] = right
    view[1, :3] = up
    view[2, :3] = -fwd
    view[:, 3] = -view[:, :3] @ eye
    view = np.ascontiguousarray(view, F32)
    w, h = (W * ss, H * ss)
    foc = h * 0.5 / np.tan(np.radians(fov) * 0.5) if not ortho else h / (2 * dist * np.tan(np.radians(fov) * 0.5))
    g = np.linspace(1.08, 0.9, h)[:, None, None]
    img = np.ascontiguousarray(
        np.array([hexl("#%02x%02x%02x" % tuple((int(c * 255) for c in bg)))]) * g * np.ones((h, w, 1)), F32
    )
    z = np.full((h, w), 1000000000.0, F32)
    TX = (ctypes.c_void_p * max(1, len(texs)))(*[t.ctypes.data for t in texs])
    TW = np.array([t.shape[1] for t in texs] + [0], np.int32)
    TH = np.array([t.shape[0] for t in texs] + [0], np.int32)
    Lv = np.ascontiguousarray(norm(L), F32)
    lc = np.array(lightcol, F32)
    am = np.array(amb, F32)
    for ps in (0, 1):
        _L.raster(
            w,
            h,
            _f(img),
            _f(z),
            _f(V),
            len(V),
            _f(N),
            _f(UV),
            _f(AO),
            _i(F),
            len(F),
            _i(FM),
            arr,
            len(names),
            TX,
            _i(TW),
            _i(TH),
            _f(view),
            ctypes.c_float(foc),
            _f(Lv),
            _f(lc),
            _f(am),
            ps,
            ctypes.c_float(outline),
            int(ortho),
        )
    if ss > 1:
        img = img.reshape(H, ss, W, ss, 3).mean((1, 3))
    img = np.ascontiguousarray(img, F32)
    out = np.zeros((H, W, 3), np.uint8)
    _L.tonemap(_f(img), H * W, out.ctypes.data_as(ctypes.c_void_p))
    return out


def sheet(imgs):
    return np.concatenate(imgs, 1)


def save(p, im):
    from PIL import Image

    Image.fromarray(im).save(p)
