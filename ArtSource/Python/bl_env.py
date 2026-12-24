"""Exports the environment library: one FBX per asset with _LODn children, plus materials json."""

from paths import ART
import sys, os, json, pickle

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bl_export import *
import env, numpy as np

A = pickle.load(open(ART + "/out/env.pkl", "rb"))
out = sys.argv[1]
os.makedirs(out, exist_ok=True)
blend = sys.argv[2]
meta = {}
used = set()


def orient(m):
    """makes every face look outwards: mirrored boxes keep their normals but lose their winding, reversed shells lose both"""
    c = (m.V.min(0) + m.V.max(0)) / 2
    m.F = np.asarray(m.F).copy()
    m.N = m.N.copy()
    if not m.mat.startswith(("F_", "M_Petal", "M_GlowPetal")) and np.sign(((m.V - c) * m.N).sum(1)).mean() < -0.3:
        m.N = -m.N
    V, F = (m.V, m.F)
    g = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])
    bad = (g * m.N[F].mean(1)).sum(1) < 0
    F[bad] = F[bad][:, ::-1]


s = reset()
bm = {}
x0 = 0.0
keep = []
for name, a in A.items():
    obs = []
    root = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(root)
    rec = dict(name=name, kind=a["kind"], collider=a["col"], lods=len(a["lods"]))
    for i, l in enumerate(a["lods"]):
        for m in l:
            m.W = None
            m.keys = {}
            orient(m)
        g = group(l, lambda m: True)
        g["W"] = None
        g["keys"] = None
        g["COL"][:, 3] = {"grass": 0.0, "rock": 0.5}.get(a["kind"], 1.0)
        for k in g["matnames"]:
            used.add(k)
            if k not in bm:
                bm[k] = material(k, dict(col=env.EM[k][0] if k in env.EM else "#cccccc", type="cloth", tex=None))
        o = make_mesh(f"{name}_LOD{i}" if len(a["lods"]) > 1 else name + "_Mesh", arm=None, mats=bm, **g)
        o.parent = root
        obs.append(o)
        if i == 0:
            v = g["V"]
            rec["min"] = [round(float(t), 3) for t in v.min(0)]
            rec["max"] = [round(float(t), 3) for t in v.max(0)]
    bpy.ops.object.select_all(action="DESELECT")
    [o.select_set(True) for o in obs + [root]]
    bpy.context.view_layer.objects.active = root
    bpy.ops.export_scene.fbx(
        filepath=f"{out}/{name}.fbx",
        use_selection=True,
        object_types={"EMPTY", "MESH"},
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        use_space_transform=True,
        bake_space_transform=True,
        mesh_smooth_type="OFF",
        use_mesh_modifiers=False,
        colors_type="LINEAR",
        bake_anim=False,
        path_mode="STRIP",
    )
    meta[name] = rec
    w = max(rec["max"][0] - rec["min"][0], 1)
    root.location = (x0 + w / 2, 0, 0)
    x0 += w + 1
    [setattr(o, "hide_viewport", True) for o in obs[1:]]
mats = []
for k in sorted(used):
    e = dict(
        name=k, texture="", color="#ffffff", smoothness=0.2, metallic=0.0, emission="", emissionNits=0.0, kind="lit"
    )
    if k in env.EM:
        c = env.EM[k]
        e.update(color=c[0], smoothness=c[1], metallic=c[2], emission=c[3] or "", emissionNits=c[4])
    else:
        t, col = env.TX.get(k, (k, "#ffffff"))
        e.update(texture=t, color=col)
    if k.startswith("F_") or k.startswith("M_Petal") or k == "M_GlowPetal":
        e["kind"] = "foliage"
    if k == "G_Rock":
        e["kind"] = "triplanar"
    mats.append(e)
json.dump(dict(materials=mats, assets=list(meta.values())), open(out + "/EnvironmentLibrary.json", "w"), indent=1)
bpy.ops.wm.save_as_mainfile(filepath=blend, compress=True)
print(len(meta), "env assets", len(mats), "materials")
