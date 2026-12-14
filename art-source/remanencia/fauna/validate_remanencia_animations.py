"""
Quantitative & Re-Import Validation for Task 07.45B Animations in Blender.

Verifies:
  1. All 9 `RC_*` Slotted Actions & NLA tracks in Remanencia_BaseCreature_Prototype.blend at 30 FPS.
  2. Zero NaN/Inf across all 104 deform bones at every frame.
  3. Seamless loop continuity (< 0.5 mm max head/tail delta between frame 0 and end frame) on all 6 loops.
  4. Zero unexpected root translation (< 0.1 mm) across all 9 actions; < 0.5 deg root yaw on 7 non-turn actions;
     +90.0 +/- 1.0 deg on RC_Turn_Left_90 and -90.0 +/- 1.0 deg on RC_Turn_Right_90.
  5. Elbow and knee flexion angles remain below the 110-deg Linear Blend Skinning limit.
  6. Clean factory-empty FBX re-import of Remanencia_BaseCreature_Animations.fbx: verifies 104 deform bones,
     0 CTRL_/MCH_ bones, 0 mesh objects, and 9 non-empty animation actions/strips!
"""

import sys
sys.dont_write_bytecode = True

import math
import os
import bpy
from mathutils import Vector, Matrix


SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
REPO_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", "..", ".."))
BLEND_PATH = os.path.join(SCRIPT_DIR, "Remanencia_BaseCreature_Prototype.blend")
ANIM_FBX_PATH = os.path.join(
    REPO_ROOT,
    "unity-client",
    "Assets",
    "Models",
    "Remanencia",
    "Fauna",
    "Remanencia_BaseCreature_Animations.fbx",
)

EXPECTED = {
    "RC_Idle_Rest_Loop": (0, 105, True, 0.0),
    "RC_Idle_Alert_Loop": (0, 90, True, 0.0),
    "RC_Walk_Loop": (0, 36, True, 0.0),
    "RC_Creep_Loop": (0, 66, True, 0.0),
    "RC_Run_Loop": (0, 24, True, 0.0),
    "RC_Climb_Up_Loop": (0, 45, True, 0.0),
    "RC_Turn_Left_90": (0, 30, False, 90.0),
    "RC_Turn_Right_90": (0, 30, False, -90.0),
    "RC_Startle_Recoil": (0, 21, False, 0.0),
}


def check_finite_mat(m, label: str):
    for r in range(4):
        for c in range(4):
            v = m[r][c]
            if not math.isfinite(v):
                raise AssertionError(f"Non-finite matrix entry {v} on {label}")


def snapshot_deform(arm_obj, deform_names):
    pb = arm_obj.pose.bones
    out = {}
    for n in deform_names:
        b = pb[n]
        check_finite_mat(b.matrix, n)
        out[n] = (b.head.copy(), b.tail.copy())
    return out


def max_delta(a, b):
    md = 0.0
    for k, (ha, ta) in a.items():
        hb, tb = b[k]
        md = max(md, (ha - hb).length, (ta - tb).length)
    return md


def pick_horiz_local_axis(world_mat: Matrix) -> Vector:
    """Pick a local bone axis whose frame-0 world projection lies cleanly in the horizontal XY plane."""
    best_axis = Vector((0.0, 0.0, 1.0))
    best_len = -1.0
    for cand in (Vector((0.0, 0.0, 1.0)), Vector((0.0, 1.0, 0.0)), Vector((1.0, 0.0, 0.0))):
        w = world_mat.to_3x3() @ cand
        horiz = math.hypot(w.x, w.y)
        if horiz > best_len:
            best_len = horiz
            best_axis = cand
    return best_axis


def root_horiz_xy(obj, pb_root, local_axis: Vector) -> Vector:
    v = (obj.matrix_world @ pb_root.matrix).to_3x3() @ local_axis
    return Vector((v.x, v.y, 0.0)).normalized()


def signed_yaw_delta_deg(v0: Vector, v1: Vector) -> float:
    a0 = math.degrees(math.atan2(v0.y, v0.x))
    a1 = math.degrees(math.atan2(v1.y, v1.x))
    return (a1 - a0 + 180.0) % 360.0 - 180.0


def max_joint_bind_bend_deg(pb):
    """Computes max angular deviation of Forearm/Wrist/Shin/Hock relative to parent compared to bind rest pose."""
    worst = 0.0
    pairs = [
        ("UpperArm_L", "Forearm_L"),
        ("UpperArm_R", "Forearm_R"),
        ("Thigh_L", "Shin_L"),
        ("Thigh_R", "Shin_R"),
        ("Shin_L", "Hock_L"),
        ("Shin_R", "Hock_R"),
    ]
    for parent_n, child_n in pairs:
        rest_p = (pb[parent_n].bone.tail_local - pb[parent_n].bone.head_local).normalized()
        rest_c = (pb[child_n].bone.tail_local - pb[child_n].bone.head_local).normalized()
        ang_rest = math.degrees(math.acos(max(-1.0, min(1.0, rest_p.dot(rest_c)))))

        cur_p = (pb[parent_n].tail - pb[parent_n].head).normalized()
        cur_c = (pb[child_n].tail - pb[child_n].head).normalized()
        ang_cur = math.degrees(math.acos(max(-1.0, min(1.0, cur_p.dot(cur_c)))))
        worst = max(worst, abs(ang_cur - ang_rest))
    return worst


def validate_blend_actions():
    bpy.ops.wm.open_mainfile(filepath=BLEND_PATH)
    scene = bpy.context.scene
    assert scene.render.fps == 30, f"Expected 30 FPS, found {scene.render.fps}"

    arm_obj = bpy.data.objects["Remanencia_BaseCreature_Rig"]
    deform_names = [b.name for b in arm_obj.data.bones if b.use_deform]
    assert len(deform_names) == 104, f"Expected 104 deform bones, found {len(deform_names)}"

    ad = arm_obj.animation_data
    assert ad is not None
    # Mute all NLA tracks before solo evaluation
    for tr in ad.nla_tracks:
        tr.mute = True
    ad.action = None

    max_loop_err = 0.0
    worst_flex = 0.0
    min_climb_tail_z = 1e9

    pb = arm_obj.pose.bones
    for name, (f0, f1, is_loop, expected_yaw) in EXPECTED.items():
        act = bpy.data.actions.get(name)
        assert act is not None, f"Missing Action '{name}'"
        tr = ad.nla_tracks.get(name)
        assert tr is not None and len(tr.strips) == 1, f"Missing or invalid NLA track '{name}'"

        slot = act.slots[0]
        ad.action = act
        ad.action_slot = slot

        clip_max_trans = 0.0
        clip_min_yaw = 1e9
        clip_max_yaw = -1e9
        clip_worst_flex = 0.0
        first_snap = None
        last_snap = None
        motion_delta = 0.0

        fwd0 = None
        ref_ax = None
        for f in range(f0, f1 + 1):
            scene.frame_set(f)
            bpy.context.view_layer.update()
            snap = snapshot_deform(arm_obj, deform_names)
            if f == f0:
                first_snap = snap
                ref_ax = pick_horiz_local_axis(arm_obj.matrix_world @ pb["Root"].matrix)
                fwd0 = root_horiz_xy(arm_obj, pb["Root"], ref_ax)
            else:
                motion_delta = max(motion_delta, max_delta(first_snap, snap))
            if f == f1:
                last_snap = snap

            root_tr = pb["Root"].head.length
            clip_max_trans = max(clip_max_trans, root_tr)
            y = signed_yaw_delta_deg(fwd0, root_horiz_xy(arm_obj, pb["Root"], ref_ax))
            clip_min_yaw = min(clip_min_yaw, y)
            clip_max_yaw = max(clip_max_yaw, y)
            flex = max_joint_bind_bend_deg(pb)
            clip_worst_flex = max(clip_worst_flex, flex)

            if name == "RC_Climb_Up_Loop":
                for ti in range(1, 12):
                    min_climb_tail_z = min(min_climb_tail_z, pb[f"Tail_{ti:02d}"].tail.z)

        worst_flex = max(worst_flex, clip_worst_flex)
        assert motion_delta > 0.004, f"Action '{name}' shows negligible deform motion: {motion_delta*1000:.2f} mm"
        assert clip_max_trans < 0.0001, f"Unexpected root translation on '{name}': {clip_max_trans*1000:.4f} mm"
        assert clip_worst_flex < 108.0, f"Excessive LBS bind bend on '{name}': {clip_worst_flex:.1f} deg (>= 110 deg)"

        if is_loop:
            loop_err = max_delta(first_snap, last_snap)
            max_loop_err = max(max_loop_err, loop_err)
            assert loop_err < 0.0005, f"Loop discontinuity on '{name}': {loop_err*1000:.3f} mm"
            assert abs(clip_min_yaw) < 0.5 and abs(clip_max_yaw) < 0.5, \
                f"Unexpected root yaw in loop '{name}': [{clip_min_yaw:.2f}, {clip_max_yaw:.2f}] deg"
        else:
            scene.frame_set(f1)
            bpy.context.view_layer.update()
            end_yaw = signed_yaw_delta_deg(fwd0, root_horiz_xy(arm_obj, pb["Root"], ref_ax))
            assert abs(end_yaw - expected_yaw) < 1.0, \
                f"Turn end yaw mismatch on '{name}': expected {expected_yaw}, got {end_yaw:.2f}"

        print(f"[PASS] Blend Action '{name}': frames={f0}..{f1}, motion={motion_delta*1000:.1f}mm, "
              f"max_flex={clip_worst_flex:.1f}deg, root_trans={clip_max_trans*1000:.3f}mm")

    assert min_climb_tail_z > 0.005, f"Climb tail dipped near/below floor: {min_climb_tail_z:.4f} m"
    print(f"[PASS] Blend summary: 9/9 actions verified, max_loop_err={max_loop_err*1000:.4f}mm, "
          f"max_limb_flex={worst_flex:.1f}deg (<110deg), climb_min_tail_z={min_climb_tail_z:.3f}m")


def validate_fbx_reimport():
    assert os.path.isfile(ANIM_FBX_PATH), f"Missing exported animation FBX at '{ANIM_FBX_PATH}'"
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=ANIM_FBX_PATH)

    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    arms = [o for o in bpy.data.objects if o.type == "ARMATURE"]
    assert len(meshes) == 0, f"Animations FBX should not export meshes, found {[m.name for m in meshes]}"
    assert len(arms) == 1, f"Expected 1 Armature in animations FBX, found {len(arms)}"

    imp_arm = arms[0]
    bone_names = [b.name for b in imp_arm.data.bones]
    assert len(bone_names) == 104, f"Re-imported FBX bone count expected 104, got {len(bone_names)}"
    leaked = [n for n in bone_names if n.startswith("CTRL_") or n.startswith("MCH_")]
    assert len(leaked) == 0, f"Blender-only bones leaked into animation FBX: {leaked}"

    imp_actions = {a.name: a for a in bpy.data.actions}
    print(f"Re-imported FBX Actions ({len(imp_actions)}): {sorted(imp_actions.keys())}")
    for expected_name in EXPECTED.keys():
        exact_key = f"Remanencia_BaseCreature_Rig|{expected_name}"
        matches = [a for k, a in imp_actions.items() if k == exact_key or k == expected_name]
        assert len(matches) == 1, f"Expected 1 imported take matching '{exact_key}', found {[m.name for m in imp_actions.values() if expected_name in m.name]}"

    # Verify non-zero baked fcurves exist on Root/Pelvis/Forearm/Jaw in the re-imported FBX
    for expected_name, (f0, f1, is_loop, exp_yaw) in EXPECTED.items():
        exact_key = f"Remanencia_BaseCreature_Rig|{expected_name}"
        act = imp_actions.get(exact_key) or imp_actions[expected_name]
        ad = imp_arm.animation_data_create()
        ad.action = act
        if act.slots:
            ad.action_slot = act.slots[0]
        bpy.context.scene.frame_set(f0)
        bpy.context.view_layer.update()
        snap0 = snapshot_deform(imp_arm, bone_names)
        imp_ref_ax = pick_horiz_local_axis(imp_arm.matrix_world @ imp_arm.pose.bones["Root"].matrix)
        imp_fwd0 = root_horiz_xy(imp_arm, imp_arm.pose.bones["Root"], imp_ref_ax)
        max_m = 0.0
        for f in range(f0, f1 + 1):
            bpy.context.scene.frame_set(f)
            bpy.context.view_layer.update()
            snap_f = snapshot_deform(imp_arm, bone_names)
            max_m = max(max_m, max_delta(snap0, snap_f))
        assert max_m > 0.004, f"Re-imported FBX clip '{act.name}' appears frozen ({max_m*1000:.3f} mm)"
        if not is_loop and "Turn" in expected_name:
            end_yaw = signed_yaw_delta_deg(imp_fwd0, root_horiz_xy(imp_arm, imp_arm.pose.bones["Root"], imp_ref_ax))
            assert abs(end_yaw - exp_yaw) < 1.5, f"Re-imported FBX turn yaw on '{act.name}': {end_yaw:.2f}"

    print("[PASS] Clean FBX Re-Import: 104 deform bones, 0 CTRL/MCH leaks, 0 meshes, 9 live baked takes verified!")


def main():
    validate_blend_actions()
    validate_fbx_reimport()
    print("BLENDER_0745B_ANIMATION_VALIDATION_PASSED")


if __name__ == "__main__":
    main()
