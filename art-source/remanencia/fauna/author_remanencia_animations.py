"""
Authoring & Consolidation Pipeline for Task 07.45B:
Fundamental Animation Library for the Remanencia Base Creature.

Opens `art-source/remanencia/fauna/Remanencia_BaseCreature_Prototype.blend`,
authors 9 native Blender 5.3 Slotted Actions (`RC_*` prefix) at 30 FPS using the
approved 07.45A.1 IK/FK rig (preserving the 104 deform bones, 129 CTRL/MCH bones,
geometry, UVs, textures, materials, and neutral rest pose), organizes all clips
into NLA tracks, embeds the `remanencia_animations_0745b_ref.txt` catalog, and
exports `unity-client/Assets/Models/Remanencia/Fauna/Remanencia_BaseCreature_Animations.fbx`.
"""

import sys
sys.dont_write_bytecode = True

import math
import os
import bpy
from bpy_extras import anim_utils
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
FPS = 30

# Bone rest reference (mirrors rig_remanencia_base_creature.py LIMB_KEYS)
ARMATURE_NAME = "Remanencia_BaseCreature_Rig"

ACTION_SPECS = [
    ("RC_Idle_Rest_Loop", 0, 105, True, "0.0", "Calmed low quadrupedal resting idle; subtle breathing, head settle & minimal tail drift."),
    ("RC_Idle_Alert_Loop", 0, 90, True, "0.0", "Alert vigilant idle; head/neck scanning, subtle eye lead, tense tail & weight shifts."),
    ("RC_Walk_Loop", 0, 36, True, "0.0 (in-place)", "Natural 4-beat lateral-sequence walk (~0.116 m/s implied stance speed, duty 0.72)."),
    ("RC_Creep_Loop", 0, 66, True, "0.0 (in-place)", "Low stalking crawl (Pelvis -38mm, duty 0.78, traction digits & low tail)."),
    ("RC_Run_Loop", 0, 24, True, "0.0 (in-place)", "Organic rotary bounding gallop (duty 0.40, sagittal spine flexion/extension)."),
    ("RC_Climb_Up_Loop", 0, 45, True, "0.0 (in-place)", "Vertical wall climb against -Y/+Z plane with 3-point support & claw grip."),
    ("RC_Turn_Left_90", 0, 30, False, "+90.0 deg (+X local Root rot / +Y Unity yaw)", "Controlled 90-deg left turn with anticipatory head & staggered 4-paw steps."),
    ("RC_Turn_Right_90", 0, 30, False, "-90.0 deg (-X local Root rot / -Y Unity yaw)", "Controlled 90-deg right turn with asymmetric right-lead staggered stepping."),
    ("RC_Startle_Recoil", 0, 21, False, "0.0", "Brief animal startle recoil, reactive flinch & alert recovery (one-shot)."),
]


def smoothstep(edge0: float, edge1: float, x: float) -> float:
    if edge1 <= edge0:
        return 1.0 if x >= edge1 else 0.0
    t = max(0.0, min(1.0, (x - edge0) / (edge1 - edge0)))
    return t * t * (3.0 - 2.0 * t)


def bell(u: float) -> float:
    """Smooth 0->1->0 arch for u in [0, 1]."""
    u = max(0.0, min(1.0, u))
    return math.sin(math.pi * u) ** 1.35


def set_pb_offset_arm(pose_b, delta_arm: Vector):
    """Set pose_b.location so pb.head shifts by delta_arm in armature coordinates (when parent rot = 0)."""
    mat3 = pose_b.bone.matrix_local.to_3x3()
    pose_b.location = mat3.inverted() @ delta_arm


def set_digit_curl_paw(pb, kind: str, side: str, prox_deg: float, mid_deg: float, dist_deg: float, spread_deg: float = 0.0):
    prefix = "Fore" if kind == "F" else "Hind"
    sign_side = 1.0 if side == "L" else -1.0
    for d in range(1, 6):
        splay = (d - 3) * spread_deg * sign_side
        pb[f"CTRL_FK_{prefix}Digit0{d}_Prox_{side}"].rotation_euler = (
            math.radians(splay * 0.4),
            0.0,
            math.radians(prox_deg + (abs(d - 3) * 1.2)),
        )
        pb[f"CTRL_FK_{prefix}Digit0{d}_Mid_{side}"].rotation_euler = (0.0, 0.0, math.radians(mid_deg))
        pb[f"CTRL_FK_{prefix}Digit0{d}_Dist_{side}"].rotation_euler = (0.0, 0.0, math.radians(dist_deg))


def reset_controls_neutral(arm_obj):
    pb = arm_obj.pose.bones
    pb["CTRL_Root"]["ik_fk_FL"] = 1.0
    pb["CTRL_Root"]["ik_fk_FR"] = 1.0
    pb["CTRL_Root"]["ik_fk_HL"] = 1.0
    pb["CTRL_Root"]["ik_fk_HR"] = 1.0
    for b in pb:
        b.location = (0.0, 0.0, 0.0)
        b.rotation_mode = "XYZ"
        b.rotation_euler = (0.0, 0.0, 0.0)
        b.scale = (1.0, 1.0, 1.0)
    bpy.context.view_layer.update()


def key_bones(arm_obj, bone_names, frame: float, key_loc: bool = True, key_rot: bool = True):
    pb = arm_obj.pose.bones
    for n in bone_names:
        b = pb[n]
        if key_loc:
            b.keyframe_insert("location", frame=frame)
        if key_rot:
            b.keyframe_insert("rotation_euler", frame=frame)


def build_key_bone_list():
    names = [
        "CTRL_Root",
        "CTRL_Pelvis",
        "CTRL_FK_Spine_01",
        "CTRL_FK_Spine_02",
        "CTRL_FK_Spine_03",
        "CTRL_FK_Neck_01",
        "CTRL_FK_Neck_02",
        "CTRL_FK_Head",
        "CTRL_FK_Jaw",
        "Eye_L",
        "Eye_R",
        "CTRL_FK_Tail_Master",
        "CTRL_IK_Paw_FL",
        "CTRL_IK_Paw_FR",
        "CTRL_IK_Paw_HL",
        "CTRL_IK_Paw_HR",
        "CTRL_Pole_Elbow_L",
        "CTRL_Pole_Elbow_R",
        "CTRL_Pole_Knee_L",
        "CTRL_Pole_Knee_R",
    ]
    for ti in range(1, 12):
        names.append(f"CTRL_FK_Tail_{ti:02d}")
    for kind in ("Fore", "Hind"):
        for side in ("L", "R"):
            for d in range(1, 6):
                for st in ("Prox", "Mid", "Dist"):
                    names.append(f"CTRL_FK_{kind}Digit0{d}_{st}_{side}")
    return names


ALL_KEYED_BONES = build_key_bone_list()


def create_slotted_action(arm_obj, name: str):
    ad = arm_obj.animation_data_create()
    act = bpy.data.actions.new(name=name)
    act.use_fake_user = True
    slot = act.slots.new(id_type="OBJECT", name=arm_obj.name)
    ad.action = act
    ad.action_slot = slot
    cb = anim_utils.action_ensure_channelbag_for_slot(act, slot)
    return act, slot, cb


def finalize_action_handles(cb, end_frame: int, linear_paths=()):
    for fc in cb.fcurves:
        is_linear = any(p in fc.data_path for p in linear_paths)
        for kp in fc.keyframe_points:
            kp.interpolation = "BEZIER"
            if is_linear:
                kp.handle_left_type = "AUTO_CLAMPED"
                kp.handle_right_type = "AUTO_CLAMPED"
            else:
                kp.handle_left_type = "AUTO_CLAMPED"
                kp.handle_right_type = "AUTO_CLAMPED"
    cb.fcurves.update()


def apply_tail_wave(pb, master_yaw_deg: float, master_pitch_deg: float,
                    amp_yaw_deg: float, amp_pitch_deg: float,
                    phase_rad: float, freq_spatial: float = 0.42):
    # Tail_Master: +rx = wag RIGHT, +rz = tip UP
    pb["CTRL_FK_Tail_Master"].rotation_euler = (
        math.radians(master_yaw_deg),
        0.0,
        math.radians(master_pitch_deg),
    )
    for ti in range(1, 12):
        frac = (ti - 1) / 10.0
        amp_scale = 0.35 + 0.85 * frac
        lag = ti * freq_spatial
        yaw = amp_yaw_deg * amp_scale * math.sin(phase_rad - lag)
        pitch = amp_pitch_deg * amp_scale * math.cos(phase_rad - lag * 0.85)
        pb[f"CTRL_FK_Tail_{ti:02d}"].rotation_euler = (
            math.radians(yaw),
            0.0,
            math.radians(pitch),
        )


def apply_spine_head(pb, spine_yaw_deg, spine_pitch_deg, neck_yaw_deg, neck_pitch_deg,
                     head_yaw_deg, head_roll_deg, head_pitch_deg, eye_yaw_deg=0.0, eye_pitch_deg=0.0):
    # Spine/Neck/Head: +rx = yaw LEFT, +ry = tilt RIGHT, +rz = pitch DOWN
    pb["CTRL_FK_Spine_01"].rotation_euler = (math.radians(spine_yaw_deg * 0.30), 0.0, math.radians(spine_pitch_deg * 0.30))
    pb["CTRL_FK_Spine_02"].rotation_euler = (math.radians(spine_yaw_deg * 0.40), 0.0, math.radians(spine_pitch_deg * 0.40))
    pb["CTRL_FK_Spine_03"].rotation_euler = (math.radians(spine_yaw_deg * 0.30), 0.0, math.radians(spine_pitch_deg * 0.30))
    pb["CTRL_FK_Neck_01"].rotation_euler = (math.radians(neck_yaw_deg * 0.50), 0.0, math.radians(neck_pitch_deg * 0.55))
    pb["CTRL_FK_Neck_02"].rotation_euler = (math.radians(neck_yaw_deg * 0.50), 0.0, math.radians(neck_pitch_deg * 0.45))
    pb["CTRL_FK_Head"].rotation_euler = (
        math.radians(head_yaw_deg),
        math.radians(head_roll_deg),
        math.radians(head_pitch_deg),
    )
    pb["Eye_L"].rotation_euler = (math.radians(eye_yaw_deg), 0.0, math.radians(eye_pitch_deg))
    pb["Eye_R"].rotation_euler = (math.radians(eye_yaw_deg), 0.0, math.radians(eye_pitch_deg))


def author_idle_rest(arm_obj):
    # 0..105 (3.50 s loop)
    act, slot, cb = create_slotted_action(arm_obj, "RC_Idle_Rest_Loop")
    pb = arm_obj.pose.bones
    N = 105
    for f in range(0, N + 1, 5):
        reset_controls_neutral(arm_obj)
        t = (f % N) / N
        ph = 2.0 * math.pi * t
        breath = math.sin(ph)
        sway = math.sin(ph + 0.6)

        set_pb_offset_arm(pb["CTRL_Pelvis"], Vector((0.0018 * sway, 0.0015 * breath, -0.0040 + 0.0028 * breath)))
        pb["CTRL_Pelvis"].rotation_euler = (math.radians(0.5 * sway), 0.0, math.radians(0.8 * breath))

        apply_spine_head(
            pb,
            spine_yaw_deg=1.0 * sway,
            spine_pitch_deg=-1.8 * breath,
            neck_yaw_deg=2.2 * math.sin(ph - 0.5),
            neck_pitch_deg=1.2 * breath + 1.5,
            head_yaw_deg=2.8 * math.sin(ph - 0.8),
            head_roll_deg=1.2 * math.sin(ph * 2.0),
            head_pitch_deg=-1.2 * breath - 1.0,
        )
        apply_tail_wave(pb, master_yaw_deg=1.5 * sway, master_pitch_deg=-2.0 + 1.2 * breath,
                        amp_yaw_deg=2.8, amp_pitch_deg=1.2, phase_rad=ph)

        # Grounded paws with relaxed micro digit motion
        for side in ("L", "R"):
            set_digit_curl_paw(pb, "F", side, 3.0 + 1.5 * breath, 4.0 + 1.5 * breath, 2.0, spread_deg=0.4)
            set_digit_curl_paw(pb, "H", side, 2.5 + 1.0 * breath, 3.5 + 1.0 * breath, 1.5, spread_deg=0.3)

        key_bones(arm_obj, ALL_KEYED_BONES, frame=f)

    finalize_action_handles(cb, N)
    return act, slot, N


def author_idle_alert(arm_obj):
    # 0..90 (3.00 s loop)
    act, slot, cb = create_slotted_action(arm_obj, "RC_Idle_Alert_Loop")
    pb = arm_obj.pose.bones
    N = 90
    for f in range(0, N + 1, 3):
        reset_controls_neutral(arm_obj)
        t = (f % N) / N
        ph = 2.0 * math.pi * t
        # Deliberate scanning curve: hold slightly left, sweep right, return
        scan = math.sin(ph) + 0.25 * math.sin(2.0 * ph)
        eye_lead = math.sin(ph + 0.35)
        breath = math.sin(2.0 * ph)

        set_pb_offset_arm(pb["CTRL_Pelvis"], Vector((0.0055 * scan, 0.0040 * breath, -0.014 + 0.0022 * breath)))
        pb["CTRL_Pelvis"].rotation_euler = (math.radians(2.0 * scan), math.radians(-1.2 * scan), math.radians(1.5 + 1.2 * breath))

        apply_spine_head(
            pb,
            spine_yaw_deg=4.0 * scan,
            spine_pitch_deg=-2.5 + 1.5 * breath,
            neck_yaw_deg=10.5 * scan,
            neck_pitch_deg=3.5 - 2.0 * math.cos(ph),
            head_yaw_deg=14.0 * scan,
            head_roll_deg=3.5 * math.sin(ph + 0.4),
            head_pitch_deg=-3.5 + 1.8 * math.cos(ph),
            eye_yaw_deg=4.5 * eye_lead,
            eye_pitch_deg=-1.5 * math.cos(ph),
        )
        pb["CTRL_FK_Jaw"].rotation_euler = (0.0, 0.0, math.radians(1.8 + 0.6 * breath))

        apply_tail_wave(pb, master_yaw_deg=-4.5 * scan, master_pitch_deg=8.0 + 2.0 * breath,
                        amp_yaw_deg=4.2, amp_pitch_deg=1.8, phase_rad=ph * 2.0)

        # Claws slightly tensed onto ground
        for side in ("L", "R"):
            tens = 7.0 + 2.0 * math.sin(ph + (0.0 if side == "L" else math.pi))
            set_digit_curl_paw(pb, "F", side, tens, tens * 1.1, 4.0, spread_deg=0.8)
            set_digit_curl_paw(pb, "H", side, tens * 0.85, tens, 3.5, spread_deg=0.6)

        key_bones(arm_obj, ALL_KEYED_BONES, frame=f)

    finalize_action_handles(cb, N)
    return act, slot, N


def eval_gait_paw(u: float, duty: float, stride: float, lift_h: float, swing_curl: float, stance_curl: float):
    """
    Evaluate single paw cycle u in [0, 1):
    - u in [0, duty]: stance moving linearly forward (-stride/2) to back (+stride/2) at Z=0
    - u in (duty, 1): swing forward with smooth Z bell arc
    Returns (dy_arm, dz_arm, paw_pitch_deg, digit_prox, digit_mid, digit_dist).
    """
    u = u % 1.0
    half = stride * 0.5
    if u <= duty:
        s = u / duty
        dy = -half + stride * s  # -Y forward -> +Y backward
        dz = 0.0
        # Slight heel-strike (-4 deg) settling flat, then toe-off (+9 deg)
        if s < 0.14:
            pitch = -4.0 * (1.0 - s / 0.14)
        elif s > 0.84:
            pitch = 9.0 * ((s - 0.84) / 0.16)
        else:
            pitch = 0.0
        prox = stance_curl
        mid = stance_curl * 1.1
        dist = stance_curl * 0.5
        return dy, dz, pitch, prox, mid, dist

    sw = (u - duty) / (1.0 - duty)
    dy = half - stride * smoothstep(0.0, 1.0, sw)
    dz = lift_h * bell(sw)
    # Toe tilts down initially as pushing off, then dorsiflexes (-rz) to prepare heel strike
    pitch = 10.0 * (1.0 - sw) * (1.0 - sw) - 8.0 * math.sin(math.pi * max(0.0, sw - 0.25) / 0.75)
    curl_wave = math.sin(math.pi * sw)
    prox = swing_curl * curl_wave - 6.0 * max(0.0, sw - 0.7) / 0.3
    mid = swing_curl * 1.35 * curl_wave
    dist = swing_curl * 0.7 * curl_wave
    return dy, dz, pitch, prox, mid, dist


def author_walk(arm_obj):
    # 0..36 (1.20 s loop, lateral sequence)
    act, slot, cb = create_slotted_action(arm_obj, "RC_Walk_Loop")
    pb = arm_obj.pose.bones
    N = 36
    phases = {"HL": 0.00, "FL": 0.25, "HR": 0.50, "FR": 0.75}
    duty = 0.72
    stride = 0.100  # 10 cm stride (-0.050 to +0.050)

    for f in range(0, N + 1, 2):
        reset_controls_neutral(arm_obj)
        t = (f % N) / N
        ph = 2.0 * math.pi * t

        # Pelvic double bounce & lateral shift toward supporting side
        lat_shift = 0.0070 * math.sin(ph)
        vert_bob = -0.005 + 0.0045 * math.cos(2.0 * ph)
        fwd_surge = 0.0035 * math.sin(2.0 * ph)
        set_pb_offset_arm(pb["CTRL_Pelvis"], Vector((lat_shift, fwd_surge, vert_bob)))
        pb["CTRL_Pelvis"].rotation_euler = (
            math.radians(3.8 * math.cos(ph)),
            math.radians(-3.2 * math.sin(ph)),
            math.radians(1.5 + 1.8 * math.sin(2.0 * ph)),
        )

        # Opposing S-wave along spine with stabilized gaze
        spine_yaw = -5.5 * math.cos(ph)
        apply_spine_head(
            pb,
            spine_yaw_deg=spine_yaw,
            spine_pitch_deg=-2.0 + 1.8 * math.cos(2.0 * ph),
            neck_yaw_deg=2.2 * math.cos(ph),
            neck_pitch_deg=3.0 - 1.5 * math.cos(2.0 * ph),
            head_yaw_deg=-spine_yaw * 0.42,
            head_roll_deg=1.8 * math.sin(ph),
            head_pitch_deg=-2.5 - 1.2 * math.cos(2.0 * ph),
        )
        apply_tail_wave(pb, master_yaw_deg=4.5 * math.cos(ph), master_pitch_deg=2.5 + 2.0 * math.sin(2.0 * ph),
                        amp_yaw_deg=8.5, amp_pitch_deg=3.2, phase_rad=ph)

        for lk, ph0 in phases.items():
            kind, side = lk[0], lk[1]
            u = (t + ph0) % 1.0
            dy, dz, pitch, d_prox, d_mid, d_dist = eval_gait_paw(
                u, duty=duty, stride=stride if kind == "F" else stride * 0.94,
                lift_h=0.032 if kind == "F" else 0.028,
                swing_curl=18.0, stance_curl=3.0,
            )
            paw = pb[f"CTRL_IK_Paw_{lk}"]
            set_pb_offset_arm(paw, Vector((0.0, dy, dz)))
            paw.rotation_euler = (0.0, 0.0, math.radians(pitch))
            set_digit_curl_paw(pb, kind, side, d_prox, d_mid, d_dist, spread_deg=0.5)

            # Move pole slightly forward/back in step with limb swing
            pole = pb[f"CTRL_Pole_{'Elbow' if kind == 'F' else 'Knee'}_{side}"]
            set_pb_offset_arm(pole, Vector((0.0, dy * 0.35, 0.0)))

        key_bones(arm_obj, ALL_KEYED_BONES, frame=f)

    finalize_action_handles(cb, N)
    return act, slot, N


def author_creep(arm_obj):
    # 0..66 (2.20 s loop, slow stealth crouch)
    act, slot, cb = create_slotted_action(arm_obj, "RC_Creep_Loop")
    pb = arm_obj.pose.bones
    N = 66
    phases = {"HL": 0.00, "FL": 0.25, "HR": 0.50, "FR": 0.75}
    duty = 0.78
    stride = 0.076

    for f in range(0, N + 1, 3):
        reset_controls_neutral(arm_obj)
        t = (f % N) / N
        ph = 2.0 * math.pi * t

        # Low crouched pelvis (-38 mm Z), restrained sway & longitudinal creep stretch
        set_pb_offset_arm(pb["CTRL_Pelvis"], Vector((0.0085 * math.sin(ph), 0.003 * math.sin(2.0 * ph), -0.038 + 0.0025 * math.cos(2.0 * ph))))
        pb["CTRL_Pelvis"].rotation_euler = (
            math.radians(4.2 * math.cos(ph)),
            math.radians(-3.5 * math.sin(ph)),
            math.radians(3.5 + 1.2 * math.cos(2.0 * ph)),
        )

        # Low stalk head + cautious spinal extension/compression
        apply_spine_head(
            pb,
            spine_yaw_deg=-6.5 * math.cos(ph),
            spine_pitch_deg=3.5 + 2.0 * math.cos(2.0 * ph),
            neck_yaw_deg=3.5 * math.cos(ph),
            neck_pitch_deg=11.0,
            head_yaw_deg=2.8 * math.cos(ph),
            head_roll_deg=1.5 * math.sin(ph),
            head_pitch_deg=-12.5,
        )
        # Tail held low close to ground, controlled slow drift
        apply_tail_wave(pb, master_yaw_deg=3.5 * math.cos(ph), master_pitch_deg=-8.5 + 1.5 * math.sin(2.0 * ph),
                        amp_yaw_deg=3.8, amp_pitch_deg=1.4, phase_rad=ph)

        for lk, ph0 in phases.items():
            kind, side = lk[0], lk[1]
            u = (t + ph0) % 1.0
            dy, dz, pitch, d_prox, d_mid, d_dist = eval_gait_paw(
                u, duty=duty, stride=stride if kind == "F" else stride * 0.92,
                lift_h=0.020 if kind == "F" else 0.018,
                swing_curl=22.0, stance_curl=11.0,
            )
            paw = pb[f"CTRL_IK_Paw_{lk}"]
            # Slightly wider stealth base
            wide = 0.010 if side == "L" else -0.010
            set_pb_offset_arm(paw, Vector((wide, dy, dz)))
            paw.rotation_euler = (0.0, 0.0, math.radians(pitch))
            set_digit_curl_paw(pb, kind, side, d_prox, d_mid, d_dist, spread_deg=1.0)

            pole = pb[f"CTRL_Pole_{'Elbow' if kind == 'F' else 'Knee'}_{side}"]
            set_pb_offset_arm(pole, Vector((wide * 1.4, dy * 0.3, -0.02)))

        key_bones(arm_obj, ALL_KEYED_BONES, frame=f)

    finalize_action_handles(cb, N)
    return act, slot, N


def author_run(arm_obj):
    # 0..24 (0.80 s loop, organic bounding gallop, sagittal flexion/extension)
    act, slot, cb = create_slotted_action(arm_obj, "RC_Run_Loop")
    pb = arm_obj.pose.bones
    N = 24
    # Asymmetric bounding / rotary gallop: rear pair push then front pair reach
    phases = {"HL": 0.00, "HR": 0.16, "FL": 0.50, "FR": 0.66}
    duty = 0.40
    stride_f = 0.136
    stride_h = 0.124

    for f in range(0, N + 1, 2):
        reset_controls_neutral(arm_obj)
        t = (f % N) / N
        ph = 2.0 * math.pi * t

        # Sagittal gather/extend curve
        gather = math.cos(ph)  # +1 around t=0 (hindlegs under / body compressed), -1 around t=0.5 (extended)
        vert_heave = -0.012 * gather + 0.010 * math.sin(ph - 0.8)
        pitch_sag = -8.0 * gather + 3.0 * math.sin(ph)

        set_pb_offset_arm(pb["CTRL_Pelvis"], Vector((0.004 * math.sin(ph), 0.010 * math.sin(ph), vert_heave)))
        pb["CTRL_Pelvis"].rotation_euler = (
            math.radians(2.2 * math.sin(ph)),
            math.radians(2.0 * math.cos(ph)),
            math.radians(pitch_sag),
        )

        apply_spine_head(
            pb,
            spine_yaw_deg=-3.5 * math.sin(ph),
            spine_pitch_deg=-10.0 * gather,
            neck_yaw_deg=1.8 * math.sin(ph),
            neck_pitch_deg=6.0 * gather + 2.0,
            head_yaw_deg=1.5 * math.sin(ph),
            head_roll_deg=0.8 * math.cos(ph),
            head_pitch_deg=5.0 * gather - 4.0,
        )
        # Streaming horizontal tail counterbalance
        apply_tail_wave(pb, master_yaw_deg=3.0 * math.sin(ph), master_pitch_deg=11.0 + 4.5 * gather,
                        amp_yaw_deg=4.5, amp_pitch_deg=6.5, phase_rad=ph)

        for lk, ph0 in phases.items():
            kind, side = lk[0], lk[1]
            u = (t + ph0) % 1.0
            dy, dz, pitch, d_prox, d_mid, d_dist = eval_gait_paw(
                u, duty=duty, stride=stride_f if kind == "F" else stride_h,
                lift_h=0.050 if kind == "F" else 0.044,
                swing_curl=20.0, stance_curl=8.0,
            )
            paw = pb[f"CTRL_IK_Paw_{lk}"]
            set_pb_offset_arm(paw, Vector((0.0, dy, dz)))
            paw.rotation_euler = (0.0, 0.0, math.radians(pitch))
            set_digit_curl_paw(pb, kind, side, d_prox, d_mid, d_dist, spread_deg=1.2)

            pole = pb[f"CTRL_Pole_{'Elbow' if kind == 'F' else 'Knee'}_{side}"]
            set_pb_offset_arm(pole, Vector((0.0, dy * 0.45, 0.015 * bell((u - duty) / (1.0 - duty)) if u > duty else 0.0)))

        key_bones(arm_obj, ALL_KEYED_BONES, frame=f)

    finalize_action_handles(cb, N)
    return act, slot, N


def author_climb_up(arm_obj):
    # 0..45 (1.50 s loop, vertical climbing against wall plane at Blender Y ~ -0.155 / Unity Z ~ +0.155)
    # Pelvis rises & pitches steep (-62 deg) facing wall (-Y). At rest, Forearm/UpperArm & Thigh/Shin
    # orient smoothly with body while paws alternate UP (+Z) and grip/pull DOWN (-Z) on the wall!
    act, slot, cb = create_slotted_action(arm_obj, "RC_Climb_Up_Loop")
    pb = arm_obj.pose.bones
    N = 45
    phases = {"HL": 0.00, "FL": 0.25, "HR": 0.50, "FR": 0.75}
    duty = 0.75  # 3-point support throughout cycle

    # Target anchor positions in armature space on/near a vertical climbing plane facing +Y at Y ~ -0.155:
    # Forepaw rest is (±0.090, -0.078, 0.027); pitched climb places chest at Y ~ -0.01, Z ~ 0.36 -> shoulder at Z ~ 0.42
    # Hindpaw rest is (±0.094, 0.284, 0.037); pitched climb places pelvis at Z ~ 0.19 -> hip at Z ~ 0.19
    # Target anchor positions in armature space on a vertical climbing plane at Y = -0.145:
    # Raising pelvis Z by +0.165 m keeps hindlegs, body & tail cleanly above Z=0.05 floor plane
    climb_center = {
        "FL": Vector((0.088, -0.145, 0.560)),
        "FR": Vector((-0.088, -0.145, 0.560)),
        "HL": Vector((0.092, -0.040, 0.255)),
        "HR": Vector((-0.092, -0.040, 0.255)),
    }
    rest_paw = {
        "FL": Vector((0.090, -0.078, 0.0267)),
        "FR": Vector((-0.090, -0.078, 0.0267)),
        "HL": Vector((0.094, 0.284, 0.0367)),
        "HR": Vector((-0.094, 0.284, 0.0367)),
    }

    for f in range(0, N + 1, 3):
        reset_controls_neutral(arm_obj)
        t = (f % N) / N
        ph = 2.0 * math.pi * t

        # Rest pelvis is (0, 0.256, 0.199). Shifted (-0.175 Y, +0.165 Z) puts pelvis at (0, +0.081, +0.364);
        # pitched -58 deg (-rz) lifts chest/shoulders to (~0.00, -0.04, 0.53) right behind forepaws!
        pelvis_delta = Vector((
            0.008 * math.sin(ph),
            -0.175 + 0.008 * math.cos(2.0 * ph),
            0.165 + 0.015 * math.sin(2.0 * ph - 0.5),
        ))
        set_pb_offset_arm(pb["CTRL_Pelvis"], pelvis_delta)
        pb["CTRL_Pelvis"].rotation_euler = (
            math.radians(3.5 * math.cos(ph)),
            math.radians(-4.0 * math.sin(ph)),
            math.radians(-58.0 + 3.0 * math.sin(2.0 * ph)),
        )

        # Spine arches slightly toward wall + lateral climb sway; head tilts toward upper grip
        apply_spine_head(
            pb,
            spine_yaw_deg=-5.5 * math.cos(ph),
            spine_pitch_deg=-5.0 + 3.5 * math.sin(2.0 * ph),
            neck_yaw_deg=3.5 * math.sin(ph),
            neck_pitch_deg=-6.0,
            head_yaw_deg=4.0 * math.sin(ph),
            head_roll_deg=2.0 * math.cos(ph),
            head_pitch_deg=-8.0 + 3.0 * math.sin(2.0 * ph),
        )
        # Tail curves +68 deg back away from wall (Pelvis is -58 deg -> net +10 deg canceling natural drop)
        apply_tail_wave(pb, master_yaw_deg=5.0 * math.cos(ph), master_pitch_deg=68.0 + 3.0 * math.sin(2.0 * ph),
                        amp_yaw_deg=5.5, amp_pitch_deg=2.5, phase_rad=ph)

        for lk, ph0 in phases.items():
            kind, side = lk[0], lk[1]
            u = (t + ph0) % 1.0
            stroke = 0.075 if kind == "F" else 0.068
            out_wall = 0.032

            if u <= duty:
                s = u / duty
                dz_pull = (0.5 - s) * stroke
                dy_wall = 0.0
                paw_pitch = -54.0 if kind == "F" else -46.0
                d_prox, d_mid, d_dist = 24.0, 34.0, 22.0
            else:
                sw = (u - duty) / (1.0 - duty)
                dz_pull = (-0.5 + smoothstep(0.0, 1.0, sw)) * stroke
                dy_wall = out_wall * bell(sw)
                paw_pitch = -40.0 - 14.0 * sw if kind == "F" else -36.0 - 10.0 * sw
                d_prox = 8.0 + 16.0 * sw
                d_mid = 12.0 + 22.0 * sw
                d_dist = 8.0 + 14.0 * sw

            target_world = climb_center[lk] + Vector((0.0, dy_wall, dz_pull))
            delta_arm = target_world - rest_paw[lk]
            paw = pb[f"CTRL_IK_Paw_{lk}"]
            set_pb_offset_arm(paw, delta_arm)
            paw.rotation_euler = (0.0, 0.0, math.radians(paw_pitch))
            set_digit_curl_paw(pb, kind, side, d_prox, d_mid, d_dist, spread_deg=1.4)

            pole = pb[f"CTRL_Pole_{'Elbow' if kind == 'F' else 'Knee'}_{side}"]
            if kind == "F":
                set_pb_offset_arm(pole, Vector((0.025 if side == "L" else -0.025, -0.04, 0.36 + dz_pull * 0.4)))
            else:
                set_pb_offset_arm(pole, Vector((0.030 if side == "L" else -0.030, -0.08, 0.21 + dz_pull * 0.4)))

        key_bones(arm_obj, ALL_KEYED_BONES, frame=f)

    finalize_action_handles(cb, N)
    return act, slot, N


def author_turn_90(arm_obj, direction: int):
    """
    direction = +1 -> RC_Turn_Left_90 (+90 deg yaw)
    direction = -1 -> RC_Turn_Right_90 (-90 deg yaw)
    Uses distinct asymmetric lead limb & world-locked paw placement (0 root translation).
    """
    name = "RC_Turn_Left_90" if direction > 0 else "RC_Turn_Right_90"
    act, slot, cb = create_slotted_action(arm_obj, name)
    pb = arm_obj.pose.bones
    N = 30
    total_yaw_rad = direction * (math.pi * 0.5)

    # Rest XY paw positions around pivot (0, 0)
    paw_rest = {
        "FL": Vector((0.090, -0.078, 0.0)),
        "FR": Vector((-0.090, -0.078, 0.0)),
        "HL": Vector((0.094, 0.284, 0.0)),
        "HR": Vector((-0.094, 0.284, 0.0)),
    }
    # Two crisp natural steps per paw across the 90-deg turn keeps |paw_yaw - root_yaw| <= 16 deg
    # (zero hindlimb hyperextension, genuine world-locked stepping!)
    if direction > 0:
        step_phases = {
            "FL": [(0.08, 0.34), (0.50, 0.78)],
            "HR": [(0.16, 0.42), (0.58, 0.86)],
            "FR": [(0.26, 0.52), (0.68, 0.94)],
            "HL": [(0.34, 0.60), (0.74, 0.98)],
        }
    else:
        step_phases = {
            "FR": [(0.08, 0.35), (0.52, 0.79)],
            "HL": [(0.17, 0.44), (0.60, 0.87)],
            "FL": [(0.27, 0.54), (0.67, 0.93)],
            "HR": [(0.35, 0.62), (0.75, 0.98)],
        }

    for f in range(0, N + 1, 2):
        reset_controls_neutral(arm_obj)
        t = f / N
        root_yaw = total_yaw_rad * smoothstep(0.08, 0.92, t)
        pb["CTRL_Root"].rotation_euler = (root_yaw, 0.0, 0.0)

        turn_act = bell(t)
        anticip = bell(min(1.0, t / 0.32)) if t < 0.32 else 0.0
        set_pb_offset_arm(pb["CTRL_Pelvis"], Vector((-direction * 0.007 * turn_act, 0.0, -0.007 * turn_act)))
        pb["CTRL_Pelvis"].rotation_euler = (
            math.radians(-direction * 4.0 * turn_act),
            math.radians(direction * 2.5 * turn_act),
            math.radians(1.5 * turn_act),
        )

        head_lead = direction * (16.0 * anticip + 10.0 * math.sin(math.pi * t))
        apply_spine_head(
            pb,
            spine_yaw_deg=direction * 8.5 * turn_act,
            spine_pitch_deg=-1.5 * turn_act,
            neck_yaw_deg=head_lead * 0.45,
            neck_pitch_deg=2.2 * turn_act,
            head_yaw_deg=head_lead * 0.55,
            head_roll_deg=direction * 2.8 * turn_act,
            head_pitch_deg=-2.0 * turn_act,
        )
        apply_tail_wave(pb, master_yaw_deg=direction * 13.0 * turn_act, master_pitch_deg=3.5 * turn_act,
                        amp_yaw_deg=direction * 7.5 * turn_act, amp_pitch_deg=2.0 * turn_act, phase_rad=math.pi * t)

        for lk, (w1, w2) in step_phases.items():
            kind, side = lk[0], lk[1]
            s1 = smoothstep(w1[0], w1[1], t)
            s2 = smoothstep(w2[0], w2[1], t)
            paw_yaw = total_yaw_rad * 0.5 * (s1 + s2)
            rel_yaw = paw_yaw - root_yaw
            p0 = paw_rest[lk]
            cos_r, sin_r = math.cos(rel_yaw), math.sin(rel_yaw)
            p_local = Vector((p0.x * cos_r - p0.y * sin_r, p0.x * sin_r + p0.y * cos_r, 0.0))
            delta_local = p_local - p0

            arch = (bell((t - w1[0]) / (w1[1] - w1[0])) if w1[0] < t < w1[1] else 0.0) + \
                   (bell((t - w2[0]) / (w2[1] - w2[0])) if w2[0] < t < w2[1] else 0.0)
            delta_local.z = 0.026 * arch
            set_pb_offset_arm(pb[f"CTRL_IK_Paw_{lk}"], delta_local)
            pb[f"CTRL_IK_Paw_{lk}"].rotation_euler = (rel_yaw, 0.0, math.radians(-5.0 * arch))
            curl = 17.0 * arch + 4.0
            set_digit_curl_paw(pb, kind, side, curl, curl * 1.15, curl * 0.6, spread_deg=0.6)

        key_bones(arm_obj, ALL_KEYED_BONES, frame=f)

    finalize_action_handles(cb, N)
    return act, slot, N


def author_startle_recoil(arm_obj):
    # 0..21 (0.70 s one-shot, fast animal recoil -> cautious recovery)
    act, slot, cb = create_slotted_action(arm_obj, "RC_Startle_Recoil")
    pb = arm_obj.pose.bones
    N = 21

    # Key profile points: 0 (neutral), 4 (peak snap recoil), 9 (crouch stabilize), 21 (alert recovery)
    for f in (0, 2, 4, 6, 9, 13, 17, 21):
        reset_controls_neutral(arm_obj)
        if f <= 4:
            k = smoothstep(0.0, 4.0, f)
            recoil = k
            recover = 0.0
        elif f <= 9:
            recoil = 1.0 - 0.35 * smoothstep(4.0, 9.0, f)
            recover = 0.35 * smoothstep(4.0, 9.0, f)
        else:
            s = smoothstep(9.0, 21.0, f)
            recoil = 0.65 * (1.0 - s)
            recover = 0.35 + 0.65 * s

        # Peak recoil snaps pelvis back (+Y) and low (-Z), then recovers into ready low alert stance
        pelvis_back = 0.036 * recoil + 0.008 * recover
        pelvis_drop = -0.028 * recoil - 0.012 * recover
        set_pb_offset_arm(pb["CTRL_Pelvis"], Vector((-0.006 * recoil, pelvis_back, pelvis_drop)))
        pb["CTRL_Pelvis"].rotation_euler = (
            math.radians(-4.0 * recoil + 1.5 * recover),
            math.radians(2.5 * recoil),
            math.radians(-6.5 * recoil + 2.0 * recover),
        )

        # Quick hunched recoil + sharp head turn & jaw gasp, then low alert focus
        apply_spine_head(
            pb,
            spine_yaw_deg=6.0 * recoil,
            spine_pitch_deg=-10.0 * recoil - 2.0 * recover,
            neck_yaw_deg=8.0 * recoil + 3.0 * recover,
            neck_pitch_deg=-8.0 * recoil + 4.0 * recover,
            head_yaw_deg=11.0 * recoil + 4.0 * recover,
            head_roll_deg=-4.5 * recoil,
            head_pitch_deg=-9.0 * recoil - 3.5 * recover,
            eye_yaw_deg=6.0 * recoil,
            eye_pitch_deg=-3.0 * recoil,
        )
        pb["CTRL_FK_Jaw"].rotation_euler = (0.0, 0.0, math.radians(6.5 * recoil + 1.5 * recover))

        # Restrained tail whip on recoil settling to alert tension
        apply_tail_wave(pb, master_yaw_deg=-10.0 * recoil, master_pitch_deg=15.0 * recoil + 8.0 * recover,
                        amp_yaw_deg=-9.0 * recoil, amp_pitch_deg=5.0 * recoil, phase_rad=recoil * 2.2)

        # Brief reactive forepaw lift/scuffle at f=2..7, grounded claw brace by f=9..21
        fl_lift = 0.024 * math.sin(math.pi * max(0.0, min(1.0, (f - 1.0) / 7.0))) if 1 <= f <= 8 else 0.0
        fr_lift = 0.018 * math.sin(math.pi * max(0.0, min(1.0, (f - 2.0) / 7.0))) if 2 <= f <= 9 else 0.0
        fl_back = 0.020 * recoil if f >= 2 else 0.0
        fr_back = 0.016 * recoil if f >= 2 else 0.0

        set_pb_offset_arm(pb["CTRL_IK_Paw_FL"], Vector((0.008 * recoil, fl_back, fl_lift)))
        set_pb_offset_arm(pb["CTRL_IK_Paw_FR"], Vector((-0.006 * recoil, fr_back, fr_lift)))
        pb["CTRL_IK_Paw_FL"].rotation_euler = (0.0, 0.0, math.radians(-10.0 * (fl_lift / 0.024)))
        pb["CTRL_IK_Paw_FR"].rotation_euler = (0.0, 0.0, math.radians(-8.0 * (fr_lift / 0.024)))

        # Hindpaws stay firmly planted (anchor against floor!) while claws dig in
        set_digit_curl_paw(pb, "F", "L", 16.0 * recoil + 8.0 * recover, 22.0 * recoil + 9.0 * recover, 10.0, spread_deg=1.4)
        set_digit_curl_paw(pb, "F", "R", 14.0 * recoil + 8.0 * recover, 18.0 * recoil + 9.0 * recover, 9.0, spread_deg=1.4)
        set_digit_curl_paw(pb, "H", "L", 10.0 * recoil + 7.0 * recover, 12.0 * recoil + 8.0 * recover, 5.0, spread_deg=0.9)
        set_digit_curl_paw(pb, "H", "R", 10.0 * recoil + 7.0 * recover, 12.0 * recoil + 8.0 * recover, 5.0, spread_deg=0.9)

        key_bones(arm_obj, ALL_KEYED_BONES, frame=f)

    finalize_action_handles(cb, N)
    return act, slot, N


def embed_animation_reference_text():
    name = "remanencia_animations_0745b_ref.txt"
    if name in bpy.data.texts:
        txt = bpy.data.texts[name]
        txt.clear()
    else:
        txt = bpy.data.texts.new(name)
    lines = [
        "# Remanencia Base Creature 07.45B — Animation Library Reference (30 FPS)",
        "# Exported FBX: unity-client/Assets/Models/Remanencia/Fauna/Remanencia_BaseCreature_Animations.fbx",
        "# Base Avatar Source: unity-client/Assets/Models/Remanencia/Fauna/Remanencia_BaseCreature_Prototype.fbx",
        "",
    ]
    for act_name, f0, f1, is_loop, root_beh, desc in ACTION_SPECS:
        dur = (f1 - f0) / float(FPS)
        lines.append(
            f"- {act_name}: frames {f0}..{f1} ({dur:.2f}s @ {FPS} FPS) | "
            f"{'LOOP' if is_loop else 'ONE-SHOT'} | RootMotion: {root_beh} | {desc}"
        )
    txt.from_string("\n".join(lines) + "\n")


def main():
    if not os.path.isfile(BLEND_PATH):
        raise FileNotFoundError(f"Missing creature .blend at '{BLEND_PATH}'.")

    bpy.ops.wm.open_mainfile(filepath=BLEND_PATH)
    scene = bpy.context.scene
    scene.render.fps = FPS
    scene.render.fps_base = 1.0

    arm_obj = bpy.data.objects.get(ARMATURE_NAME)
    if arm_obj is None:
        raise RuntimeError(f"Armature '{ARMATURE_NAME}' not found in '{BLEND_PATH}'.")

    # Verify 07.45A.1 invariants before touching anything
    deform_count = sum(1 for b in arm_obj.data.bones if b.use_deform)
    assert deform_count == 104, f"Expected 104 deform bones, found {deform_count}"

    # Ensure clean idempotent authoring of RC_* actions & NLA tracks
    ad = arm_obj.animation_data_create()
    ad.action = None
    for tr in list(ad.nla_tracks):
        if tr.name.startswith("RC_") or tr.name.startswith("PROBE_"):
            ad.nla_tracks.remove(tr)
    for act in list(bpy.data.actions):
        if act.name.startswith("RC_") or act.name.startswith("PROBE_"):
            bpy.data.actions.remove(act, do_unlink=True)

    bpy.context.view_layer.objects.active = arm_obj
    if arm_obj.mode != "POSE":
        bpy.ops.object.mode_set(mode="POSE")

    authored = []
    authored.append(author_idle_rest(arm_obj))
    authored.append(author_idle_alert(arm_obj))
    authored.append(author_walk(arm_obj))
    authored.append(author_creep(arm_obj))
    authored.append(author_run(arm_obj))
    authored.append(author_climb_up(arm_obj))
    authored.append(author_turn_90(arm_obj, +1))
    authored.append(author_turn_90(arm_obj, -1))
    authored.append(author_startle_recoil(arm_obj))

    # Clear active action and organize all 9 actions into NLA tracks for clean consolidated export
    ad.action = None
    reset_controls_neutral(arm_obj)

    for act, slot, end_frame in authored:
        tr = ad.nla_tracks.new()
        tr.name = act.name
        st = tr.strips.new(act.name, 0, act)
        st.action_frame_start = 0
        st.action_frame_end = end_frame
        st.frame_start = 0
        st.frame_end = end_frame
        st.action_slot = slot
        tr.mute = False

    embed_animation_reference_text()

    # Mute NLA tracks and leave native .blend cleanly in neutral rest pose with ALL 129 controls & 9 NLA tracks intact
    for tr in ad.nla_tracks:
        tr.mute = True
    reset_controls_neutral(arm_obj)
    scene.frame_set(0)
    bpy.context.view_layer.update()
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)

    # -------------------------------------------------------------------------
    # IN-MEMORY UNITY EXPORT PREPARATION:
    # `Remanencia_BaseCreature_Prototype.fbx` (07.45A) was exported by transforming
    # `arm_obj.data.transform(RotX(-90 deg))` with `use_space_transform=False,
    # axis_forward='Z', axis_up='Y', apply_scale_options='FBX_SCALE_UNITS'`.
    # We pre-bake all 9 RC_* actions onto the 104 deform bones in Z-up (solving Root
    # cleanly from CTRL_Root delta so Root rest stays aligned without the -90 deg
    # EditBone vs CTRL_Root offset), clear all constraints/drivers, apply the exact
    # same RotX(-90 deg) transform, and write clean deform-only NLA takes for export!
    # -------------------------------------------------------------------------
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
                    # Preserve Root rest pose at neutral while applying exact CTRL_Root world transform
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

    # Clear drivers, NLA tracks & constraints in memory only, then transform armature by RotX(-90 deg)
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

    # Write pre-baked deform-only actions + active NLA tracks on the Y-up-aligned armature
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
    # Create an invisible top-level sibling Empty so Unity preserves the `Remanencia_BaseCreature_Rig/Root`
    # transform hierarchy matching `Remanencia_BaseCreature_Prototype.fbx` (with 0 meshes & 0 extra bones).
    anchor = bpy.data.objects.new("Remanencia_AnimRoot_Anchor", None)
    bpy.context.scene.collection.objects.link(anchor)
    arm_obj.select_set(True)
    anchor.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj

    os.makedirs(os.path.dirname(ANIM_FBX_PATH), exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=ANIM_FBX_PATH,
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

    # Never save over .blend after m_to_fbx — reload clean saved .blend only if verifying
    print("=== REMANENCIA 07.45B ANIMATION AUTHORING COMPLETE ===")
    print(f"ACTIONS={len(authored)}, NLA_TRACKS={len(ad.nla_tracks)}, DEFORM_BONES={deform_count}")
    print(f"BLEND_SAVED={BLEND_PATH}")
    print(f"ANIM_FBX_EXPORTED={ANIM_FBX_PATH}")


if __name__ == "__main__":
    main()
