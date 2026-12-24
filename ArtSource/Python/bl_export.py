"""Turns a pickled character into a Blender scene (.blend) and an FBX for Unity. Usage: python bl_export.py Name outdir"""

from paths import ART
import bpy, sys, os, pickle, numpy as np
from mathutils import Vector, Matrix

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from rig import BONES, sock_roll

SOCK_ROLL = sock_roll()
FACE = {"eye", "lash", "crease", "brow", "mouth", "mline", "lipsh"}
KEYS = [
    "Blink",
    "EyeSmile",
    "EyeWide",
    "BrowAngry",
    "BrowSad",
    "BrowUp",
    "MouthSmile",
    "MouthA",
    "MouthO",
    "MouthGrin",
    "MouthFrown",
]


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    s.unit_settings.system = "METRIC"
    s.unit_settings.scale_length = 1.0
    s.render.fps = 60
    return s


def make_armature(bones, chains, name="Armature"):
    arm = bpy.data.armatures.new(name)
    ob = bpy.data.objects.new(name, arm)
    bpy.context.scene.collection.objects.link(ob)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode="EDIT")
    eb = arm.edit_bones
    for n, par, h, t in bones:
        b = eb.new(n)
        b.head = h
        b.tail = t
        b.roll = 0
        if n in SOCK_ROLL:
            b.align_roll(Vector(SOCK_ROLL[n]))
        if par:
            b.parent = eb[par]
    for nm, par, pts in chains:
        p = par
        for i in range(len(pts) - 1):
            b = eb.new("%s_%d" % (nm, i + 1))
            b.head = pts[i]
            b.tail = pts[i + 1]
            b.parent = eb[p]
            p = b.name
    bpy.ops.object.mode_set(mode="OBJECT")
    arm.display_type = "STICK"
    ob.show_in_front = True
    return ob


def make_mesh(name, V, F, UV, N, COL, mids, matnames, W, keys, arm, mats):
    me = bpy.data.meshes.new(name)
    me.from_pydata(V.tolist(), [], F.tolist())
    me.update()
    fl = F.ravel()
    uv = me.uv_layers.new(name="UVMap")
    ua = np.ascontiguousarray(UV[fl], np.float32).ravel()
    uv.data.foreach_set("uv", ua)
    me.color_attributes.new(name="Col", type="FLOAT_COLOR", domain="CORNER")
    cc = np.ascontiguousarray(COL[fl], np.float32).ravel()
    me.color_attributes["Col"].data.foreach_set("color", cc)
    for m in matnames:
        me.materials.append(mats[m])
    me.polygons.foreach_set("material_index", mids.astype(np.int32))
    me.shade_smooth()
    na = me.attributes.new("custom_normal", "FLOAT_VECTOR", "POINT")
    na.data.foreach_set("vector", np.ascontiguousarray(N, np.float32).ravel())
    me.update()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    if W:
        names = list(W)
        A = np.array([W[k] for k in names])
        o = np.argsort(-A, 0)[:4]
        w = np.take_along_axis(A, o, 0)
        w[w < 0.004] = 0
        w /= np.maximum(w.sum(0), 1e-09)
        used = np.unique(o[w > 0])
        vg = {i: ob.vertex_groups.new(name=names[i]) for i in used}
        for i in used:
            r, c = np.where((o == i) & (w > 0))
            ww = w[r, c]
            q = np.round(ww, 3)
            for val in np.unique(q):
                vg[i].add(c[q == val].tolist(), float(val), "REPLACE")
    if keys:
        ob.shape_key_add(name="Basis")
        for k in KEYS:
            if k in keys:
                sk = ob.shape_key_add(name=k)
                sk.data.foreach_set("co", (V + keys[k]).astype(np.float32).ravel())
                sk.value = 0
    if arm is not None:
        ob.parent = arm
        md = ob.modifiers.new("Armature", "ARMATURE")
        md.object = arm
    return ob


def material(name, m, texdir=None, cname=""):
    mt = bpy.data.materials.new(name)
    mt.use_nodes = True
    nt = mt.node_tree
    b = [n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"][0]
    h = m["col"].lstrip("#")
    c = [((int(h[i : i + 2], 16) / 255 + 0.055) / 1.055) ** 2.4 for i in (0, 2, 4)]
    b.inputs["Base Color"].default_value = (*c, 1)
    b.inputs["Roughness"].default_value = 0.35 if m["type"] == "metal" else 0.7
    b.inputs["Metallic"].default_value = 1 if m["type"] == "metal" else 0
    if m["tex"] is not None and texdir:
        p = os.path.join(texdir, f"{cname}_{name}.png")
        if os.path.exists(p):
            im = bpy.data.images.load(p)
            t = nt.nodes.new("ShaderNodeTexImage")
            t.image = im
            nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
    return mt


def fbx(path, objs, anim=False):
    bpy.ops.object.select_all(action="DESELECT")
    [o.select_set(True) for o in objs]
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        use_space_transform=True,
        bake_space_transform=False,
        mesh_smooth_type="OFF",
        use_mesh_modifiers=False,
        colors_type="LINEAR",
        add_leaf_bones=False,
        use_armature_deform_only=False,
        primary_bone_axis="Y",
        secondary_bone_axis="X",
        armature_nodetype="NULL",
        bake_anim=anim,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False,
        bake_anim_force_startend_keying=True,
        bake_anim_step=1.0,
        bake_anim_simplify_factor=0.0,
        path_mode="STRIP",
        use_tspace=False,
    )


def group(ms, sel):
    ms = [m for m in ms if sel(m)]
    if not ms:
        return None
    V, F, U, N, C, I = ([], [], [], [], [], [])
    o = 0
    names = []
    for m in ms:
        if m.mat not in names:
            names.append(m.mat)
    ms.sort(key=lambda m: names.index(m.mat))
    wn = sorted(set((k for m in ms if m.W for k in m.W)))
    W = {k: [] for k in wn}
    ks = sorted(set((k for m in ms for k in m.keys)))
    K = {k: [] for k in ks}
    for m in ms:
        n = len(m.V)
        V.append(m.V)
        F.append(m.F + o)
        U.append(m.UV)
        N.append(m.N)
        C.append(np.stack([np.clip(m.ao, 0, 1), np.clip(m.ol, 0, 1), getattr(m, "sw", np.zeros(n)), np.ones(n)], 1))
        I.append(np.full(len(m.F), names.index(m.mat)))
        o += n
        for k in wn:
            W[k].append(m.W.get(k, np.zeros(n)) if m.W else np.zeros(n))
        for k in ks:
            K[k].append(m.keys.get(k, np.zeros((n, 3))))
    N = np.concatenate(N)
    bad = np.linalg.norm(N, axis=1) < 0.5
    N[bad] = (0, 0, 1)
    VV = np.concatenate(V)
    FF = np.concatenate(F)
    II = np.concatenate(I)
    ar = np.linalg.norm(np.cross(VV[FF[:, 1]] - VV[FF[:, 0]], VV[FF[:, 2]] - VV[FF[:, 0]]), axis=1)
    ok = ar > 1e-12
    F = [FF[ok]]
    I = [II[ok]]
    N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-09
    return dict(
        V=np.concatenate(V),
        F=np.concatenate(F),
        UV=np.concatenate(U),
        N=N,
        COL=np.concatenate(C),
        mids=np.concatenate(I),
        matnames=names,
        W={k: np.concatenate(v) for k, v in W.items()},
        keys={k: np.concatenate(v) for k, v in K.items()},
    )


def export_char(pkl, outdir, blend=None):
    from PIL import Image

    d = pickle.load(open(pkl, "rb"))
    nm = d["name"]
    os.makedirs(outdir, exist_ok=True)
    td = outdir + "/Textures"
    os.makedirs(td, exist_ok=True)
    reset()
    write_tex(d, td)
    mats = {k: material(k, m, td, nm) for k, m in d["mats"].items()}
    arm = make_armature(BONES, d["chains"])
    obs = [arm]
    H = lambda m: m.tag == "hair" or m.mat.startswith("hair")
    for on, sel in (
        ("Body", lambda m: m.mat not in FACE and (not H(m))),
        ("Face", lambda m: m.mat in FACE),
        ("Hair", H),
    ):
        g = group(d["ms"], sel)
        if g is not None:
            obs.append(make_mesh(on, arm=arm, mats=mats, **g))
    fbx(f"{outdir}/{nm}.fbx", obs)
    if blend:
        os.makedirs(os.path.dirname(blend), exist_ok=True)
        bpy.ops.file.pack_all()
        bpy.ops.wm.save_as_mainfile(filepath=blend, compress=True)
    print(nm, "exported", {o.name: len(o.data.vertices) for o in obs if o.type == "MESH"}, "bones", len(arm.data.bones))
    return (arm, obs)


MTYPE = dict(cloth=0, skin=1, metal=2, hair=3, gem=4, flat=5)


def mat_json(nm, d, used):
    out = []
    for k, m in d["mats"].items():
        if k not in used:
            continue
        e = dict(
            name=k,
            type=m["type"],
            color=m["col"],
            shade1=[round(float(x), 3) for x in m["s1"]],
            shade2=[round(float(x), 3) for x in m["s2"]],
            spec=float(m["spec"]),
            rim=float(m["rim"]),
            emission=float(m["emis"]),
            texture=f"{nm}_{k}" if m["tex"] is not None else "",
            emissionTexture=f"{nm}_{k}_E" if m.get("etex") is not None else "",
            glow=m.get("glow", ""),
            doubleSided=m.get("cull", 1) == 0,
            cutout=bool(m["tex"] is not None and m["tex"].shape[2] == 4 and (m["tex"][..., 3].min() < 250)),
        )
        out.append(e)
    return out


def write_tex(d, td):
    from PIL import Image

    nm = d["name"]
    used = set((x.mat for x in d["ms"]))
    for k, m in d["mats"].items():
        if k not in used:
            continue
        for t, suf in ((m["tex"], ""), (m.get("etex"), "_E")):
            if t is not None:
                Image.fromarray(t[..., :3] if t.shape[2] == 3 or t[..., 3].min() > 250 else t).save(
                    f"{td}/{nm}_{k}{suf}.png"
                )
    return used


def export_static(pkl, outdir, bake=True, blend=None):
    import json

    d = pickle.load(open(pkl, "rb"))
    nm = d["name"]
    os.makedirs(outdir + "/Textures", exist_ok=True)
    reset()
    used = write_tex(d, outdir + "/Textures")
    mats = {k: material(k, m, outdir + "/Textures", nm) for k, m in d["mats"].items() if k in used}
    for m in d["ms"]:
        m.W = None
    g = group(d["ms"], lambda m: True)
    g["W"] = None
    g["keys"] = None
    o = make_mesh(nm, arm=None, mats=mats, **g)
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(
        filepath=f"{outdir}/{nm}.fbx",
        use_selection=True,
        object_types={"MESH"},
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        use_space_transform=True,
        bake_space_transform=bake,
        mesh_smooth_type="OFF",
        use_mesh_modifiers=False,
        colors_type="LINEAR",
        bake_anim=False,
        path_mode="STRIP",
    )
    json.dump(dict(name=nm, materials=mat_json(nm, d, used)), open(f"{outdir}/{nm}.materials.json", "w"), indent=1)
    if blend:
        os.makedirs(os.path.dirname(blend), exist_ok=True)
        bpy.ops.wm.save_as_mainfile(filepath=blend, compress=True)
    print(nm, "static", len(o.data.vertices))


if __name__ == "__main__":
    import json

    a = sys.argv
    mode = a[1]
    if mode == "char":
        for nm in a[4:]:
            export_char(ART + f"/out/pkl/{nm}.pkl", f"{a[2]}/{nm}", f"{a[3]}/{nm}.blend")
            d = pickle.load(open(ART + f"/out/pkl/{nm}.pkl", "rb"))
            used = write_tex(d, f"{a[2]}/{nm}/Textures")
            ch = [
                dict(name=c[0], parent=c[1], bones=["%s_%d" % (c[0], i + 1) for i in range(len(c[2]) - 1)])
                for c in d["chains"]
            ]
            json.dump(
                dict(name=nm, materials=mat_json(nm, d, used), chains=ch),
                open(f"{a[2]}/{nm}/{nm}.materials.json", "w"),
                indent=1,
            )
    else:
        for nm in a[4:]:
            export_static(ART + f"/out/pkl/{nm}.pkl", a[2], mode == "static", None)
