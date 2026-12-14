"""
Authoring & Export Pipeline for Task 07.46D:
Dedicated Skeletal-Remnant Acquisition, Carrying & Release Animations.

Opens `art-source/remanencia/fauna/Remanencia_BaseCreature_Prototype.blend` READ-ONLY
(never overwrites the .blend or the 9 original clips in Remanencia_BaseCreature_Animations.fbx),
authors 3 Blender 5.3 Slotted Actions at 30 FPS:
  - RC_Pickup_Remnant (0..48 = 1.60 s, non-looping, contact bite at f=23 / t~0.48)
  - RC_Carry_Loop     (0..42 = 1.40 s, looping, steady jaw grip & stabilized carrying gait)
  - RC_Drop_Remnant   (0..36 = 1.20 s, non-looping, release jaw-open at f=18 / t=0.50)
and exports them onto the exact 104-bone deform skeleton (0 meshes, 0 CTRL/MCH bones) into:
  `unity-client/Assets/Models/Remanencia/Fauna/Remanencia_BaseCreature_CarryAnimations.fbx`
"""

import sys
sys.dont_write_bytecode = True

import math
import os
import bpy
from bpy_extras import anim_utils
from mathutils import Vector, Matrix

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

import author_remanencia_animations as base_anim  # reuse exact rig constants & helpers

CARRY_FBX_PATH = os.path.join(
    base_anim.REPO_ROOT,
    "unity-client",
    "Assets",
    "Models",
    "Remanencia",
    "Fauna",
    "Remanencia_BaseCreature_CarryAnimations.fbx",
)

FPS = 30

CARRY_ACTION_SPECS = [
    ("RC_Pickup_Remnant", 0, 48, False, "Lower head/neck, open jaw, clamp proximal shaft at t=0.48, lift to carry pose."),
    ("RC_Carry_Loop", 0, 42, True, "Deliberate quadrupedal transport gait with elevated, stabilized head & steady jaw grip."),
    ("RC_Drop_Remnant", 0, 36, False, "Lower head while holding remnant, open jaw at t=0.50 to release, recover alert pose."),
    ("RC_Carry_Climb_Loop", 0, 45, True, "Vertical wall climb while stabilizing carried skeletal remnant between jaws."),
]


def author_pickup_remnant(arm_obj):
    # 0..48 (1.60 s, non-looping). Contact bite completes around f=23 (t ~ 0.48).
    act, slot, cb = base_anim.create_slotted_action(arm_obj, "RC_Pickup_Remnant")
    pb = arm_obj.pose.bones
    N = 48

    for f in range(0, N + 1, 2):
        base_anim.reset_controls_neutral(arm_obj)

        # Phase 1: f=0..18 reach down + open jaw wide
        reach_down = base_anim.smoothstep(0.0, 18.0, f) * (1.0 - base_anim.smoothstep(24.0, 44.0, f))
        # Phase 2: lift to carry hold f=24..48
        lift_hold = base_anim.smoothstep(24.0, 46.0, f)

        # Jaw: starts 2 deg -> opens 36 deg (f=12..19) -> clamps to 12 deg at f=23..24 -> holds 12 deg
        jaw_open = 34.0 * base_anim.smoothstep(4.0, 15.0, f) * (1.0 - base_anim.smoothstep(18.0, 23.0, f))
        jaw_grip = 12.0 * base_anim.smoothstep(18.0, 24.0, f)
        jaw_deg = 2.0 * (1.0 - base_anim.smoothstep(2.0, 10.0, f)) + jaw_open + jaw_grip

        pelvis_z = -0.008 * reach_down + 0.008 * lift_hold
        pelvis_y = -0.012 * reach_down
        base_anim.set_pb_offset_arm(pb["CTRL_Pelvis"], Vector((0.0, pelvis_y, pelvis_z)))
        pb["CTRL_Pelvis"].rotation_euler = (
            math.radians(-1.0 * reach_down),
            0.0,
            math.radians(2.8 * reach_down - 1.8 * lift_hold),
        )

        # Spine/Neck/Head: keep muzzle ~4-6cm clear above ground while dipping clearly toward bone
        spine_pitch = 7.5 * reach_down - 4.8 * lift_hold - 1.2 * (1.0 - reach_down - lift_hold)
        neck_pitch = 15.0 * reach_down - 10.5 * lift_hold
        head_pitch = 8.5 * reach_down + 3.0 * lift_hold - 1.5 * (1.0 - reach_down - lift_hold)
        head_yaw = 2.0 * math.sin(math.pi * base_anim.smoothstep(6.0, 26.0, f))

        base_anim.apply_spine_head(
            pb,
            spine_yaw_deg=-1.5 * reach_down,
            spine_pitch_deg=spine_pitch,
            neck_yaw_deg=1.5 * reach_down,
            neck_pitch_deg=neck_pitch,
            head_yaw_deg=head_yaw,
            head_roll_deg=2.2 * reach_down,
            head_pitch_deg=head_pitch,
            eye_pitch_deg=-3.0 * reach_down,
        )
        pb["CTRL_FK_Jaw"].rotation_euler = (0.0, 0.0, math.radians(jaw_deg))

        base_anim.apply_tail_wave(
            pb,
            master_yaw_deg=3.0 * math.sin(f * 0.14),
            master_pitch_deg=-4.0 * reach_down + 5.0 * lift_hold,
            amp_yaw_deg=3.2,
            amp_pitch_deg=1.5,
            phase_rad=f * 0.14,
        )

        # Brace forepaws slightly forward while crouching to pick up
        fore_brace = reach_down * 0.016
        for side in ("L", "R"):
            s = 1.0 if side == "L" else -1.0
            base_anim.set_pb_offset_arm(pb[f"CTRL_IK_Paw_F{side}"], Vector((0.008 * s * reach_down, -fore_brace, 0.0)))
            base_anim.set_digit_curl_paw(pb, "F", side, 9.0 + 7.0 * reach_down, 11.0 + 8.0 * reach_down, 6.0, spread_deg=0.9)
            base_anim.set_digit_curl_paw(pb, "H", side, 6.0 + 4.0 * reach_down, 8.0 + 5.0 * reach_down, 4.0, spread_deg=0.6)

        base_anim.key_bones(arm_obj, base_anim.ALL_KEYED_BONES, frame=f)

    base_anim.finalize_action_handles(cb, N)
    return act, slot, N


def author_carry_loop(arm_obj):
    # 0..42 (1.40 s, looping). Conservative, weight-bearing 4-beat transport gait with elevated stabilized head.
    act, slot, cb = base_anim.create_slotted_action(arm_obj, "RC_Carry_Loop")
    pb = arm_obj.pose.bones
    N = 42
    phases = {"HL": 0.00, "FL": 0.25, "HR": 0.50, "FR": 0.75}
    duty = 0.76
    stride = 0.084

    for f in range(0, N + 1, 2):
        base_anim.reset_controls_neutral(arm_obj)
        t = (f % N) / N
        ph = 2.0 * math.pi * t

        lat_shift = 0.0065 * math.sin(ph)
        vert_bob = 0.002 + 0.0032 * math.cos(2.0 * ph)
        fwd_surge = 0.0025 * math.sin(2.0 * ph)
        base_anim.set_pb_offset_arm(pb["CTRL_Pelvis"], Vector((lat_shift, fwd_surge, vert_bob)))
        pb["CTRL_Pelvis"].rotation_euler = (
            math.radians(3.0 * math.cos(ph)),
            math.radians(-2.6 * math.sin(ph)),
            math.radians(-1.2 + 1.2 * math.sin(2.0 * ph)),
        )

        # Keep neck elevated (-rz) & muzzle stabilized so carried tibia + ankle clear the ground cleanly
        spine_yaw = -4.2 * math.cos(ph)
        base_anim.apply_spine_head(
            pb,
            spine_yaw_deg=spine_yaw,
            spine_pitch_deg=-4.8 + 1.2 * math.cos(2.0 * ph),
            neck_yaw_deg=-spine_yaw * 0.40,
            neck_pitch_deg=-10.5 - 1.0 * math.cos(2.0 * ph),
            head_yaw_deg=-spine_yaw * 0.45,
            head_roll_deg=1.0 * math.sin(ph),
            head_pitch_deg=3.0 + 0.6 * math.cos(2.0 * ph),
            eye_pitch_deg=1.5,
        )
        # Constant clamped jaw grip around proximal tibia/fibula shaft
        pb["CTRL_FK_Jaw"].rotation_euler = (0.0, 0.0, math.radians(12.0))

        base_anim.apply_tail_wave(
            pb,
            master_yaw_deg=3.8 * math.cos(ph),
            master_pitch_deg=5.0 + 1.5 * math.sin(2.0 * ph),
            amp_yaw_deg=5.5,
            amp_pitch_deg=2.2,
            phase_rad=ph,
        )

        for lk, ph0 in phases.items():
            kind, side = lk[0], lk[1]
            u = (t + ph0) % 1.0
            dy, dz, pitch, d_prox, d_mid, d_dist = base_anim.eval_gait_paw(
                u,
                duty=duty,
                stride=stride if kind == "F" else stride * 0.94,
                lift_h=0.025 if kind == "F" else 0.022,
                swing_curl=17.0,
                stance_curl=5.0,
            )
            wide = 0.008 if (kind == "F" and side == "L") else (-0.008 if kind == "F" else 0.0)
            paw = pb[f"CTRL_IK_Paw_{lk}"]
            base_anim.set_pb_offset_arm(paw, Vector((wide, dy, dz)))
            paw.rotation_euler = (0.0, 0.0, math.radians(pitch))
            base_anim.set_digit_curl_paw(pb, kind, side, d_prox, d_mid, d_dist, spread_deg=0.7)

            pole = pb[f"CTRL_Pole_{'Elbow' if kind == 'F' else 'Knee'}_{side}"]
            base_anim.set_pb_offset_arm(pole, Vector((wide * 1.2, dy * 0.30, 0.0)))

        base_anim.key_bones(arm_obj, base_anim.ALL_KEYED_BONES, frame=f)

    base_anim.finalize_action_handles(cb, N)
    return act, slot, N


def author_drop_remnant(arm_obj):
    # 0..36 (1.20 s, non-looping). Jaw opens to release at f=18 (t = 0.50).
    act, slot, cb = base_anim.create_slotted_action(arm_obj, "RC_Drop_Remnant")
    pb = arm_obj.pose.bones
    N = 36

    for f in range(0, N + 1, 2):
        base_anim.reset_controls_neutral(arm_obj)

        # Smooth transition from carry hold (f=0) -> lower head (f=14..20) -> recover alert pose (f=36)
        carry_start = 1.0 - base_anim.smoothstep(0.0, 12.0, f)
        lower = base_anim.smoothstep(2.0, 15.0, f) * (1.0 - base_anim.smoothstep(21.0, 34.0, f))
        recover = base_anim.smoothstep(22.0, 36.0, f)

        # Jaw: 12 deg held (f=0..14) -> opens wide 34 deg at f=18 (t=0.50) -> closes to 2 deg alert
        open_ramp = base_anim.smoothstep(13.0, 18.0, f) * (1.0 - base_anim.smoothstep(22.0, 32.0, f))
        close_after = base_anim.smoothstep(22.0, 34.0, f)
        hold_before = 1.0 - base_anim.smoothstep(13.0, 18.0, f)
        jaw_deg = 12.0 * hold_before + 34.0 * open_ramp + 2.0 * close_after

        pelvis_z = 0.008 * carry_start - 0.008 * lower - 0.006 * recover
        base_anim.set_pb_offset_arm(pb["CTRL_Pelvis"], Vector((0.0, -0.009 * lower, pelvis_z)))
        pb["CTRL_Pelvis"].rotation_euler = (0.0, 0.0, math.radians(-1.8 * carry_start + 2.6 * lower + 1.2 * recover))

        spine_pitch = -4.8 * carry_start + 7.2 * lower - 2.2 * recover
        neck_pitch = -10.5 * carry_start + 14.5 * lower + 3.0 * recover
        head_pitch = 3.0 * carry_start + 8.0 * lower - 3.2 * recover

        base_anim.apply_spine_head(
            pb,
            spine_yaw_deg=0.0,
            spine_pitch_deg=spine_pitch,
            neck_yaw_deg=0.0,
            neck_pitch_deg=neck_pitch,
            head_yaw_deg=-2.0 * open_ramp,
            head_roll_deg=0.0,
            head_pitch_deg=head_pitch,
            eye_pitch_deg=-2.0 * lower,
        )
        pb["CTRL_FK_Jaw"].rotation_euler = (0.0, 0.0, math.radians(jaw_deg))

        base_anim.apply_tail_wave(
            pb,
            master_yaw_deg=2.0 * math.sin(f * 0.16),
            master_pitch_deg=5.0 * carry_start - 3.0 * lower + 7.0 * recover,
            amp_yaw_deg=3.0,
            amp_pitch_deg=1.4,
            phase_rad=f * 0.16,
        )

        for side in ("L", "R"):
            s = 1.0 if side == "L" else -1.0
            base_anim.set_pb_offset_arm(pb[f"CTRL_IK_Paw_F{side}"], Vector((0.006 * s * lower, -0.010 * lower, 0.0)))
            base_anim.set_digit_curl_paw(pb, "F", side, 7.0 + 5.0 * lower, 8.0 + 6.0 * lower, 4.5, spread_deg=0.7)
            base_anim.set_digit_curl_paw(pb, "H", side, 5.0 + 3.0 * lower, 7.0 + 4.0 * lower, 3.5, spread_deg=0.5)

        base_anim.key_bones(arm_obj, base_anim.ALL_KEYED_BONES, frame=f)

    base_anim.finalize_action_handles(cb, N)
    return act, slot, N


def author_carry_climb_loop(arm_obj):
    # 0..45 (1.50 s, looping). Matches RC_Climb_Up_Loop wall-climb limb cycle while
    # holding jaw clamped at 12 deg and stabilizing head/neck away from wall.
    act, slot, cb = base_anim.create_slotted_action(arm_obj, "RC_Carry_Climb_Loop")
    pb = arm_obj.pose.bones
    N = 45
    phases = {"HL": 0.00, "FL": 0.25, "HR": 0.50, "FR": 0.75}
    duty = 0.74
    climb_center = {
        "FL": Vector((0.088, -0.042, 0.56)),
        "FR": Vector((-0.088, -0.042, 0.56)),
        "HL": Vector((0.092, -0.045, 0.14)),
        "HR": Vector((-0.092, -0.045, 0.14)),
    }
    rest_paw = {
        "FL": Vector((0.090, -0.078, 0.0267)),
        "FR": Vector((-0.090, -0.078, 0.0267)),
        "HL": Vector((0.094, 0.284, 0.0367)),
        "HR": Vector((-0.094, 0.284, 0.0367)),
    }

    for f in range(0, N + 1, 3):
        base_anim.reset_controls_neutral(arm_obj)
        t = (f % N) / N
        ph = 2.0 * math.pi * t

        # Slightly pulled back (+0.015 Y) from wall vs unencumbered climb for bone clearance
        pelvis_delta = Vector((
            0.006 * math.sin(ph),
            -0.160 + 0.006 * math.cos(2.0 * ph),
            0.165 + 0.012 * math.sin(2.0 * ph - 0.5),
        ))
        base_anim.set_pb_offset_arm(pb["CTRL_Pelvis"], pelvis_delta)
        pb["CTRL_Pelvis"].rotation_euler = (
            math.radians(2.5 * math.cos(ph)),
            math.radians(-3.0 * math.sin(ph)),
            math.radians(-56.0 + 2.2 * math.sin(2.0 * ph)),
        )

        # Stabilized head & neck with slight counter-pitch so carried bone clears wall cleanly
        base_anim.apply_spine_head(
            pb,
            spine_yaw_deg=-4.0 * math.cos(ph),
            spine_pitch_deg=-4.5 + 2.2 * math.sin(2.0 * ph),
            neck_yaw_deg=2.0 * math.sin(ph),
            neck_pitch_deg=-4.0,
            head_yaw_deg=1.8 * math.sin(ph),
            head_roll_deg=1.0 * math.cos(ph),
            head_pitch_deg=4.0 + 1.2 * math.sin(2.0 * ph),
            eye_pitch_deg=1.5,
        )
        pb["CTRL_FK_Jaw"].rotation_euler = (0.0, 0.0, math.radians(12.0))

        base_anim.apply_tail_wave(
            pb,
            master_yaw_deg=4.0 * math.cos(ph),
            master_pitch_deg=66.0 + 2.5 * math.sin(2.0 * ph),
            amp_yaw_deg=4.8,
            amp_pitch_deg=2.2,
            phase_rad=ph,
        )

        for lk, ph0 in phases.items():
            kind, side = lk[0], lk[1]
            u = (t + ph0) % 1.0
            stroke = 0.072 if kind == "F" else 0.064
            out_wall = 0.030

            if u <= duty:
                s = u / duty
                dz_pull = (0.5 - s) * stroke
                dy_wall = 0.0
                paw_pitch = -54.0 if kind == "F" else -46.0
                d_prox, d_mid, d_dist = 24.0, 34.0, 22.0
            else:
                sw = (u - duty) / (1.0 - duty)
                dz_pull = (-0.5 + base_anim.smoothstep(0.0, 1.0, sw)) * stroke
                dy_wall = out_wall * base_anim.bell(sw)
                paw_pitch = -40.0 - 14.0 * sw if kind == "F" else -36.0 - 10.0 * sw
                d_prox = 8.0 + 16.0 * sw
                d_mid = 12.0 + 22.0 * sw
                d_dist = 8.0 + 14.0 * sw

            target_world = climb_center[lk] + Vector((0.0, dy_wall, dz_pull))
            delta_arm = target_world - rest_paw[lk]
            paw = pb[f"CTRL_IK_Paw_{lk}"]
            base_anim.set_pb_offset_arm(paw, delta_arm)
            paw.rotation_euler = (0.0, 0.0, math.radians(paw_pitch))
            base_anim.set_digit_curl_paw(pb, kind, side, d_prox, d_mid, d_dist, spread_deg=1.4)

            pole = pb[f"CTRL_Pole_{'Elbow' if kind == 'F' else 'Knee'}_{side}"]
            if kind == "F":
                base_anim.set_pb_offset_arm(pole, Vector((0.025 if side == "L" else -0.025, -0.04, 0.36 + dz_pull * 0.4)))
            else:
                base_anim.set_pb_offset_arm(pole, Vector((0.030 if side == "L" else -0.030, -0.08, 0.21 + dz_pull * 0.4)))

        base_anim.key_bones(arm_obj, base_anim.ALL_KEYED_BONES, frame=f)

    base_anim.finalize_action_handles(cb, N)
    return act, slot, N


def print_muzzle_calibration(arm_obj):
    # Print Head and Jaw rest locations in Unity coordinates (X_u = X_b, Y_u = Z_b, Z_u = -Y_b)
    # after armature RotX(-90) so socket local coordinates are exact!
    head_bone = arm_obj.data.bones.get("Head")
    jaw_bone = arm_obj.data.bones.get("Jaw")
    if head_bone and jaw_bone:
        print(f"BLENDER_HEAD_REST_HEAD={tuple(round(v, 5) for v in head_bone.head_local)}")
        print(f"BLENDER_HEAD_REST_TAIL={tuple(round(v, 5) for v in head_bone.tail_local)}")
        print(f"BLENDER_JAW_REST_HEAD={tuple(round(v, 5) for v in jaw_bone.head_local)}")
        print(f"BLENDER_JAW_REST_TAIL={tuple(round(v, 5) for v in jaw_bone.tail_local)}")


def main():
    if not os.path.isfile(base_anim.BLEND_PATH):
        raise FileNotFoundError(f"Missing creature .blend at '{base_anim.BLEND_PATH}'.")

    bpy.ops.wm.open_mainfile(filepath=base_anim.BLEND_PATH)
    scene = bpy.context.scene
    scene.render.fps = FPS
    scene.render.fps_base = 1.0

    arm_obj = bpy.data.objects.get(base_anim.ARMATURE_NAME)
    if arm_obj is None:
        raise RuntimeError(f"Armature '{base_anim.ARMATURE_NAME}' not found.")

    deform_count = sum(1 for b in arm_obj.data.bones if b.use_deform)
    assert deform_count == 104, f"Expected 104 deform bones, found {deform_count}"

    print_muzzle_calibration(arm_obj)

    ad = arm_obj.animation_data_create()
    ad.action = None
    for tr in list(ad.nla_tracks):
        ad.nla_tracks.remove(tr)
    for act in list(bpy.data.actions):
        if act.name.startswith("RC_") or act.name.startswith("PROBE_"):
            bpy.data.actions.remove(act, do_unlink=True)

    bpy.context.view_layer.objects.active = arm_obj
    if arm_obj.mode != "POSE":
        bpy.ops.object.mode_set(mode="POSE")

    authored = [
        author_pickup_remnant(arm_obj),
        author_carry_loop(arm_obj),
        author_drop_remnant(arm_obj),
        author_carry_climb_loop(arm_obj),
    ]

    pb = arm_obj.pose.bones
    deform_bones_topo = [b.name for b in arm_obj.data.bones if b.use_deform]
    rest_mats = {bn: arm_obj.data.bones[bn].matrix_local.copy() for bn in deform_bones_topo}
    parent_map = {
        bn: (arm_obj.data.bones[bn].parent.name if arm_obj.data.bones[bn].parent and arm_obj.data.bones[bn].parent.use_deform else None)
        for bn in deform_bones_topo
    }
    ctrl_root_rest_inv = pb["CTRL_Root"].bone.matrix_local.inverted()

    baked_clips = {}
    for act, slot, end_frame in authored:
        ad.action = act
        ad.action_slot = slot
        clip_frames = {}
        prev_quats = {}
        for f in range(0, end_frame + 1):
            scene.frame_set(f)
            bpy.context.view_layer.update()

            m_world = {}
            for bn in deform_bones_topo:
                if bn == "Root":
                    m_world[bn] = pb["CTRL_Root"].matrix @ ctrl_root_rest_inv @ rest_mats["Root"]
                else:
                    m_world[bn] = pb[bn].matrix.copy()

            frame_basis = {}
            for bn in deform_bones_topo:
                p_name = parent_map[bn]
                if p_name is None:
                    m_basis = rest_mats[bn].inverted() @ m_world[bn]
                else:
                    rel_rest = rest_mats[p_name].inverted() @ rest_mats[bn]
                    m_basis = (m_world[p_name] @ rel_rest).inverted() @ m_world[bn]
                loc, quat, scl = m_basis.decompose()
                if bn in prev_quats and prev_quats[bn].dot(quat) < 0.0:
                    quat = -quat
                prev_quats[bn] = quat.copy()
                frame_basis[bn] = (loc, quat, scl)
            clip_frames[f] = frame_basis
        baked_clips[act.name] = (end_frame, clip_frames)

    arm_obj.animation_data_clear()
    for b in pb:
        for con in list(b.constraints):
            b.constraints.remove(con)
        b.location = Vector((0.0, 0.0, 0.0))
        b.rotation_mode = "QUATERNION"
        b.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        b.scale = Vector((1.0, 1.0, 1.0))

    m_to_fbx = Matrix.Rotation(math.radians(-90.0), 4, "X")
    arm_obj.data.transform(m_to_fbx)
    bpy.context.view_layer.update()

    ad = arm_obj.animation_data_create()
    export_tracks = []
    for clip_name, (end_frame, clip_frames) in baked_clips.items():
        bake_act = bpy.data.actions.new(name=clip_name + "_FBXBake")
        bake_slot = bake_act.slots.new(id_type="OBJECT", name=arm_obj.name)
        ad.action = bake_act
        ad.action_slot = bake_slot
        cb = anim_utils.action_ensure_channelbag_for_slot(bake_act, bake_slot)

        for f, frame_basis in clip_frames.items():
            for bn, (loc, quat, scl) in frame_basis.items():
                b = pb[bn]
                b.location = loc
                b.rotation_quaternion = quat
                b.scale = scl
                b.keyframe_insert("location", frame=f)
                b.keyframe_insert("rotation_quaternion", frame=f)

        for fc in cb.fcurves:
            for kp in fc.keyframe_points:
                kp.interpolation = "LINEAR"
        cb.fcurves.update()
        export_tracks.append((clip_name, bake_act, bake_slot, end_frame))

    ad.action = None
    for b in pb:
        b.location = (0.0, 0.0, 0.0)
        b.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        b.scale = (1.0, 1.0, 1.0)

    for clip_name, bake_act, bake_slot, end_frame in export_tracks:
        tr = ad.nla_tracks.new()
        tr.name = clip_name
        st = tr.strips.new(clip_name, 0, bake_act)
        st.action_frame_start = 0
        st.action_frame_end = end_frame
        st.frame_start = 0
        st.frame_end = end_frame
        st.action_slot = bake_slot
        tr.mute = False

    bpy.ops.object.mode_set(mode="OBJECT")
    for o in bpy.data.objects:
        o.select_set(False)
    anchor = bpy.data.objects.new("Remanencia_AnimRoot_Anchor", None)
    bpy.context.scene.collection.objects.link(anchor)
    arm_obj.select_set(True)
    anchor.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj

    os.makedirs(os.path.dirname(CARRY_FBX_PATH), exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=CARRY_FBX_PATH,
        use_selection=True,
        object_types={"ARMATURE", "EMPTY"},
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="Z",
        axis_up="Y",
        use_space_transform=False,
        bake_space_transform=False,
        use_armature_deform_only=True,
        add_leaf_bones=False,
        bake_anim=True,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=True,
        bake_anim_use_all_actions=False,
        bake_anim_force_startend_keying=True,
        bake_anim_step=1.0,
        bake_anim_simplify_factor=0.0,
        path_mode="AUTO",
    )

    print("=== REMANENCIA 07.46D CARRY ANIMATION EXPORT COMPLETE ===")
    print(f"ACTIONS={len(authored)}, NLA_TRACKS={len(ad.nla_tracks)}, DEFORM_BONES={deform_count}")
    print(f"CARRY_FBX_EXPORTED={CARRY_FBX_PATH}")


if __name__ == "__main__":
    main()
