"""Bakes every Clip to a Blender action on the shared skeleton and exports one FBX per clip."""

import sys, os, json

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, numpy as np
from bl_export import reset, make_armature, fbx
import clips2 as CL
from rig import BONES, PAR, REST
from mathutils import Matrix
from bpy_extras import anim_utils


def quat(M):
    return Matrix(M.tolist()).to_quaternion()


def bake(arm, clip):
    fps = clip.fps
    R = {b.name: np.array(b.matrix_local)[:3, :3] for b in arm.data.bones}
    fr = clip.bake()
    n = len(fr)
    T = np.arange(n) + 1.0
    act = bpy.data.actions.new(clip.name)
    ad = arm.animation_data_create()
    ad.action = act
    slot = act.slots.new(id_type="OBJECT", name="Armature")
    ad.action_slot = slot
    bag = anim_utils.action_ensure_channelbag_for_slot(act, slot)

    def curve(path, idx, v):
        fc = bag.fcurves.new(path, index=idx)
        fc.keyframe_points.add(n)
        co = np.zeros(n * 2)
        co[0::2] = T
        co[1::2] = v
        fc.keyframe_points.foreach_set("co", co)
        fc.keyframe_points.foreach_set("interpolation", [1] * n)
        fc.update()

    for b, p, h, t in BONES:
        Q = np.zeros((n, 4))
        prev = None
        for i, (D, off) in enumerate(fr):
            Dp = D[p] if p else np.eye(3)
            q = quat(R[b].T @ Dp.T @ D[b] @ R[b])
            if prev is not None and prev.dot(q) < 0:
                q.negate()
            prev = q
            Q[i] = q
        if np.abs(Q - Q[0]).max() < 1e-06 and np.abs(Q[0] - [1, 0, 0, 0]).max() < 1e-06:
            continue
        for k in range(4):
            curve(f'pose.bones["{b}"].rotation_quaternion', k, Q[:, k])
    L = np.array([R["Hips"].T @ o for _, o in fr])
    for k in range(3):
        curve('pose.bones["Hips"].location', k, L[:, k])
    return (act, n)


def main(outdir, only=None, blend=None):
    os.makedirs(outdir, exist_ok=True)
    s = reset()
    s.render.fps = 60
    arm = make_armature(BONES, [])
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"
    meta = {}
    for c in CL.C:
        if only and c.name not in only:
            continue
        c.fps = 60
        act, n = bake(arm, c)
        s.frame_start = 1
        s.frame_end = n
        act.use_fake_user = True
        bpy.ops.object.select_all(action="DESELECT")
        arm.select_set(True)
        bpy.context.view_layer.objects.active = arm
        bpy.ops.export_scene.fbx(
            filepath=f"{outdir}/{c.name}.fbx",
            use_selection=True,
            object_types={"ARMATURE"},
            apply_scale_options="FBX_SCALE_ALL",
            axis_forward="-Z",
            axis_up="Y",
            use_space_transform=True,
            bake_space_transform=False,
            add_leaf_bones=False,
            use_armature_deform_only=False,
            primary_bone_axis="Y",
            secondary_bone_axis="X",
            armature_nodetype="NULL",
            bake_anim=True,
            bake_anim_use_all_bones=True,
            bake_anim_use_nla_strips=False,
            bake_anim_use_all_actions=False,
            bake_anim_force_startend_keying=True,
            bake_anim_step=1.0,
            bake_anim_simplify_factor=0.12,
        )
        meta[c.name] = dict(length=round(float(c.dur), 4), loop=bool(c.loop), hits=CL.HITS.get(c.name, []))
    if blend:
        bpy.ops.wm.save_as_mainfile(filepath=blend, compress=True)
    return meta


if __name__ == "__main__":
    out = sys.argv[1]
    only = sys.argv[2].split(",") if len(sys.argv) > 2 and sys.argv[2] else None
    m = main(out, only, sys.argv[3] if len(sys.argv) > 3 else None)
    json.dump(m, open(out + "/../clips.json", "w"), indent=1)
    print(len(m), "clips exported")
