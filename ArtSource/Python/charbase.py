"""Character assembly: skin meshes, face, materials, preview, save."""

from paths import ART
from cloth import *
from paint import Cv
import pickle, os

OUT = ART + "/out"


def region(fn, b0, b1, h, sm=0):
    ax, G = grid(b0, b1, h)
    v = fn(G.reshape(-1, 3)).reshape(G.shape[:3])
    if sm:
        q = ndimage.gaussian_filter(v, sm)
        w = np.clip((HC[2] - 0.1 - ax[2]) / 0.006, 0, 1)[None, None]
        v = v * (1 - w) + q * w
    return march(v, [a[0] for a in ax], h)


class Char:

    def __init__(
        s,
        name,
        ears="human",
        bust=0.95,
        hip=1.0,
        skin="#ffe6da",
        eye=None,
        eyetex=None,
        hair="#8a8fae",
        brow=None,
        blush="#ff8f8f",
        lip="#ff8c90",
    ):
        s.name = name
        s.B = Body(bust, hip, ears)
        s.F = Fit(s.B)
        s.ms = []
        s.chains = []
        s.eye = eye or EyeStyle()
        s.hide = []
        s.mats = dict(
            skin=mat(
                "skin", skin, s1=(0.95, 0.74, 0.72), s2=(0.84, 0.6, 0.62), spec=0, rim=0.4, tex=skin_texture(blush, lip)
            ),
            eye=mat("flat", "#ffffff", tex=eyetex if eyetex is not None else eye_texture(st=s.eye)),
            lash=mat("flat", "#2a1a22"),
            crease=mat("flat", "#c98078"),
            brow=mat("flat", brow or hair),
            mouth=mat("flat", "#ffffff", tex=mouth_texture()),
            mline=mat("flat", "#8a3f42"),
            lipsh=mat("flat", "#eaa79c"),
            gold=mat("metal", "#f3c566", rim=0.8),
            silver=mat("metal", "#d8e2f2", rim=0.8),
        )

    def add(s, *ms):
        for m in ms:
            if isinstance(m, (list, tuple)):
                s.add(*m)
            elif m is not None:
                s.ms.append(m)
        return ms[0] if len(ms) == 1 else ms

    def mat(s, name, *a, **k):
        s.mats[name] = mat(*a, **k)

    def face(s, brow_pts=None, mouth=None):
        E = build_eyes(s.eye, s.B.ears)
        E += [m.mirror() for m in E]
        b = build_brow(s.B.ears, *([brow_pts] if brow_pts else []))
        E += [b, b.mirror()] + build_mouth(s.B.ears, **mouth or {}) + [nose_mark(s.B.ears)]
        s.add([rigid(m, "Head") for m in E])

    def body(s, hide=None, hands=True, head_tris=11000, body_tris=15000):
        """hide(V) > 0 keeps skin"""
        B = s.B
        fn = lambda P: B.full(P)
        hx = 0.195 if B.ears == "elf" else 0.11
        V, F = region(fn, (-hx, -0.14, 1.4), (hx, 0.14, 1.752), 0.0019, 2.0)
        V, F = simplify(V, F, head_tris)
        V, F, _, _ = clip(V, F, V[:, 2] - 1.4362)
        jw = V[:, 2] < HC[2] - 0.098
        V[~jw] = project(fn, V[~jw], 1, 0.0003)
        gn = grad(fn, V, 0.0005)
        vn = vnormals(V, F)
        jb = np.clip((HC[2] - 0.094 - V[:, 2]) / 0.008, 0, 1)[:, None]
        H = Mesh(V, F, "skin", skin_uv(V), norm(gn * (1 - jb) + vn * jb), tag="head")
        H.W = body_weights(V)
        s.add(H)

        def keep(V):
            d = np.full(len(V), 0.1)
            if hide is not None:
                d = np.minimum(d, hide(V))
            return d

        lim = 0.475 if hands else 0.7
        V, F = region(fn, (-0.6, -0.19, -0.01), (0.6, 0.19, 1.47), 0.0048)
        V, F = simplify(V, F, 60000)
        V, F, _, _ = clip(V, F, 1.44 - V[:, 2])
        V, F, _, _ = clip(V, F, lim - np.abs(V[:, 0]))
        k = keep(V)
        if (k <= 0).any():
            V, F, _, _ = clip(V, F, k)
        V, F = simplify(V, F, body_tris)
        V = project(fn, V, 1, 0.002)
        m = np.abs(V[:, 2] - 1.44) < 0.0015
        V[m, 2] = 1.44
        m = np.abs(np.abs(V[:, 0]) - lim) < 0.0012
        V[m, 0] = np.sign(V[m, 0]) * lim
        A = Mesh(V, F, "skin", skin_uv(V), grad(fn, V, 0.0035), tag="body")
        A.W = body_weights(V)
        s.add(A)
        if hands:
            V, F = region(fn, (lim - 0.012, -0.12, 0.82), (0.7, 0.08, 1.12), 0.0017)
            V, F, _, _ = clip(V, F, V[:, 0] - lim)
            if hide is not None and (keep(V) <= 0).any():
                V, F, _, _ = clip(V, F, keep(V))
            V, F = simplify(V, F, 5200)
            V = project(fn, V, 1, 0.0003)
            m = np.abs(V[:, 0] - lim) < 0.0012
            V[m, 0] = lim
            L = Mesh(V, F, "skin", skin_uv(V), grad(fn, V, 0.0006), tag="hand")
            L.W = body_weights(V)
            s.add(L)
            Rm = L.mirror()
            Rm.W = {k.replace(".L", ".R"): v for k, v in L.W.items()}
            s.add(Rm)

    def hair(s, tex, cap_line=HAIRLINE, s1=(0.7, 0.72, 0.86), s2=(0.52, 0.54, 0.74), spec=0.9, name="hair"):
        s.mats[name] = mat("hair", "#ffffff", s1=s1, s2=s2, spec=spec, rim=0.5, tex=tex)
        s.add(rigid(cap(s.B, cap_line, mat=name), "Head"))

    def bake(s):
        ao_bake(s.ms)
        return s

    def key(s, *ks):
        r = []
        for m in s.ms:
            c = m
            for k in ks:
                if k in m.keys:
                    c = m.copy() if c is m else c
                    c.V = c.V + m.keys[k]
            r.append(c)
        return r

    def shot(s, path, yaws=(0, 35, 180), W=620, H=1300, target=(0, 0, 0.885), fov=17.6, dist=6.0, **k):
        save(
            path,
            sheet(
                [
                    render(k.pop("ms", None) or s.ms, s.mats, W=W, H=H, yaw=y, target=target, fov=fov, dist=dist, **k)
                    for y in yaws
                ]
            ),
        )

    def tris(s):
        return sum((len(m.F) for m in s.ms))

    def dump(s):
        os.makedirs(OUT + "/pkl", exist_ok=True)
        pickle.dump(
            dict(name=s.name, ms=s.ms, mats=s.mats, chains=s.chains, bones=bones(), ears=s.B.ears),
            open(f"{OUT}/pkl/{s.name}.pkl", "wb"),
        )


def boots(
    C,
    top=0.44,
    mat_up="boot",
    mat_sole="sole",
    loose=0.004,
    vfront=0.03,
    trim_mat="gold",
    heel=0.0,
    tris=9000,
    off=0.0045,
    cuff=None,
    foldmat=None,
):
    """heeled boots built from their own SDF"""
    p = Prims()
    tube(
        p,
        [
            (0.075, -0.006, 0.56),
            (0.0745, -0.005, 0.5),
            (0.0745, 0.0, 0.455),
            (0.0745, 0.01, 0.4),
            (0.074, 0.014, 0.35),
            (0.073, 0.016, 0.28),
            (0.072, 0.02, 0.21),
            (0.0712, 0.024, 0.16),
            (0.071, 0.026, 0.125),
        ],
        np.array([0.052, 0.045, 0.0425, 0.043, 0.042, 0.0348, 0.0275, 0.024, 0.0243]) + loose,
        30,
    )
    p.cone(AN + [0, 0.01, -0.012], AN + [0.0005, 0.02, -0.046], 0.029, 0.0255, k=0.018)
    p.cone(AN + [0, 0.002, -0.006], BALL + [0, 0.012, 0.01], 0.0292, 0.0275, k=0.03)
    p.ell(BALL + np.array([0, 0, -0.002]), (0.0375, 0.046, 0.0245), k=0.02, mir=1)
    p.cone(BALL + [0, -0.012, -0.006], TOE + [-0.0015, -0.026, -0.0015], 0.0245, 0.0115, k=0.02)
    p.cone((0.0712, 0.05, 0.07), (0.0716, 0.054, 0.006), 0.0225, 0.0135, k=0.01)
    p.box((0.075, -0.05, -0.05), (0.2, 0.3, 0.05), op=1, k=0.002, rd=0.0, mir=1) if False else None
    fn = lambda P: np.maximum(p.ev(P), -np.asarray(P).reshape(-1, 3)[:, 2] + 0.0005)
    V, F = region(fn, (0.0, -0.2, -0.006), (0.16, 0.12, top + 0.1), 0.0032)
    V, F = simplify(V, F, tris // 2)
    topf = (
        lambda V: top
        + vfront
        * np.cos(np.arctan2(V[:, 0] - 0.0745, -(V[:, 1] - 0.01))) ** 3
        * np.sign(np.cos(np.arctan2(V[:, 0] - 0.0745, -(V[:, 1] - 0.004))))
        - V[:, 2]
    )
    V, F, _, E = clip(V, F, topf(V))
    bd = [(V[c].copy(), cl) for c, cl in chains(E)]
    solef = lambda V: V[:, 2] - np.interp(
        V[:, 1], [-0.17, -0.12, -0.06, 0.0, 0.024, 0.034, 0.08], [0.007, 0.0075, 0.0085, 0.03, 0.05, 0.08, 0.08]
    )
    out = []
    N = None
    for sg, m in ((1, mat_up), (-1, mat_sole)):
        v, f, _, _ = clip(V, F, solef(V) * sg)
        n = grad(fn, v, 0.003)
        th = np.arctan2(v[:, 0] - 0.0745, -(v[:, 1] - 0.01))
        M = Mesh(v, f, m, np.stack([0.5 + th / (2 * np.pi), v[:, 2] / (top + vfront)], 1), n, tag="boot")
        M = fix_seam(M)
        M.W = body_weights(M.V, True)
        out.append(M)
    out[0] = solidify(out[0], 0.0022) if False else out[0]
    if trim_mat:
        for P, cl in bd:
            Q = smooth_line(resample(P, 44, cl), 4, cl)
            c = Q.mean(0)
            up = norm((Q - c) * [1, 1, 0])
            T = sweep(Q, ellprof(0.003, 0.005, 8, 2.6), trim_mat, up=up, closed=cl, tag="trim", ol=0.6)
            T.W = body_weights(T.V, True)
            out.append(T)
    R = []
    for m in out:
        r = m.mirror()
        r.W = {k.replace(".L", ".#").replace(".R", ".L").replace(".#", ".R"): v for k, v in m.W.items()}
        R.append(r)
    C.bootfn = fn
    return out + R


def mir(ms):
    R = []
    for m in ms if isinstance(ms, list) else [ms]:
        r = m.mirror()
        if m.W is not None:
            r.W = {k.replace(".L", ".#").replace(".R", ".L").replace(".#", ".R"): v for k, v in m.W.items()}
        R.append(r)
    return R


def swap_lr(W):
    return {k.replace(".L", ".#").replace(".R", ".L").replace(".#", ".R"): v for k, v in W.items()}
