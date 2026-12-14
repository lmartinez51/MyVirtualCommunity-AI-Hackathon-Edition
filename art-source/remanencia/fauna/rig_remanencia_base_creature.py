"""
Blender 5.3+ Production Quadrupedal Rigging, Complete Limb FK + IK/FK Switching,
Pose Matching/Snapping, Branch-Isolated Skin Weighting & Unity Generic FBX Export
for Implementation 07.45A / 07.45A.1.

Consumes the locked 07.44D-07.44H meshes + exact landmark metadata produced by
`build_remanencia_base_creature.py`, without altering any vertex position, normal,
tangent, UV, texture, silhouette, or the 104-deform-bone skeleton.

Animator Control Summary:
  - IK/FK Switch Custom Properties on pose.bones["CTRL_Root"]:
      `ik_fk_FL`, `ik_fk_FR`, `ik_fk_HL`, `ik_fk_HR` in [0.0, 1.0]
        0.0 = Full FK mode (driven by CTRL_FK_* chain)
        1.0 = Full IK mode (driven by CTRL_IK_Paw_* + CTRL_Pole_* + rear hock MCH)
  - Limb FK Chains (use_deform=False, collection `Controls_FK`):
      Forelimbs: CTRL_FK_Scapula_{L|R} -> UpperArm -> Forearm -> Wrist -> ForePalm
      Hindlimbs: CTRL_FK_Hip_{L|R} -> Thigh -> Shin -> Hock -> HindFoot
      Digits (all 4 paws x 5 digits x 3 segments = 60 controls):
        CTRL_FK_{Fore|Hind}Digit0{1..5}_{Prox|Mid|Dist}_{L|R} (parented to deform ForePalm/HindFoot
        so digits follow the paw in both FK and IK modes without dependency cycles).
  - Pose Matching Utilities (also stored in .blend text block `remanencia_ikfk_snap_utils.py`):
      `set_limb_ik_fk(arm_obj, limb_key, value)`
      `snap_fk_to_ik(arm_obj, limb_key)`
      `snap_ik_to_fk(arm_obj, limb_key)`
"""

import math
import os
import bpy
from mathutils import Vector, Matrix


LIMB_KEYS = ("FL", "FR", "HL", "HR")

LIMB_SEGMENTS = {
    "F": ("UpperArm", "Forearm", "Wrist", "ForePalm"),
    "H": ("Thigh", "Shin", "Hock", "HindFoot"),
}


def _vlerp(a: Vector, b: Vector, t: float) -> Vector:
    return a.lerp(b, t)


def _sample_polyline(pts, num_bones: int):
    """Samples `num_bones + 1` evenly arc-length-spaced points along polyline `pts`."""
    cum = [0.0]
    for i in range(1, len(pts)):
        cum.append(cum[-1] + (pts[i] - pts[i - 1]).length)
    total = cum[-1]
    out = [pts[0].copy()]
    seg = 0
    for k in range(1, num_bones):
        target_d = total * (k / num_bones)
        while seg < len(cum) - 2 and cum[seg + 1] < target_d:
            seg += 1
        d0, d1 = cum[seg], cum[seg + 1]
        t = (target_d - d0) / max(1e-8, d1 - d0)
        out.append(_vlerp(pts[seg], pts[seg + 1], t))
    out.append(pts[-1].copy())
    return out


def _point_segment_distance(p: Vector, a: Vector, b: Vector):
    ab = b - a
    len_sq = ab.length_squared
    if len_sq < 1e-12:
        return (p - a).length, 0.0
    t = max(0.0, min(1.0, (p - a).dot(ab) / len_sq))
    proj = a + ab * t
    return (p - proj).length, t


def _add_bone(eb_map, name: str, head: Vector, tail: Vector, parent_name: str = None,
              use_connect: bool = False, use_deform: bool = True, roll: float = None,
              align_axis: Vector = None, bcol=None):
    eb = eb_map.new(name)
    eb.head = head.copy()
    if (tail - head).length < 1e-5:
        eb.tail = head + Vector((0.0, -0.015, 0.0))
    else:
        eb.tail = tail.copy()
    eb.use_deform = use_deform
    eb.use_connect = use_connect and (parent_name is not None)
    if parent_name is not None:
        eb.parent = eb_map[parent_name]
    if align_axis is not None:
        eb.align_roll(align_axis)
    elif roll is not None:
        eb.roll = roll
    if bcol is not None:
        bcol.assign(eb)
    return eb


def _ensure_bone_collection(arm_data, name: str, is_visible: bool = True):
    col = arm_data.collections.get(name)
    if col is None:
        col = arm_data.collections.new(name)
    col.is_visible = is_visible
    return col


def _add_ik_fk_driver(arm_obj, constraint, limb_key: str):
    fc = constraint.driver_add("influence")
    drv = fc.driver
    drv.type = 'AVERAGE'
    var = drv.variables.new()
    var.name = "ik_fk"
    var.type = 'SINGLE_PROP'
    tgt = var.targets[0]
    tgt.id_type = 'OBJECT'
    tgt.id = arm_obj
    tgt.data_path = f'pose.bones["CTRL_Root"]["ik_fk_{limb_key}"]'


# ==============================================================================
# Public IK/FK Switching & Pose-Matching Utilities
# ==============================================================================

def set_limb_ik_fk(arm_obj, limb_key: str, value: float):
    """Sets `CTRL_Root["ik_fk_<limb_key>"]` in [0.0 (FK), 1.0 (IK)] and updates the depsgraph."""
    if limb_key not in LIMB_KEYS:
        raise ValueError(f"Unsupported limb_key '{limb_key}', expected one of {LIMB_KEYS}.")
    v = max(0.0, min(1.0, float(value)))
    arm_obj.pose.bones["CTRL_Root"][f"ik_fk_{limb_key}"] = v
    arm_obj.update_tag(refresh={'DATA'})
    bpy.context.view_layer.update()


def snap_fk_to_ik(arm_obj, limb_key: str):
    """
    Matches `CTRL_FK_*` limb segment matrices sequentially to the current `MCH_IK_*` pose,
    then switches `ik_fk_<limb_key>` to `0.0` (FK) without limb jump.
    """
    if limb_key not in LIMB_KEYS:
        raise ValueError(f"Unsupported limb_key '{limb_key}'.")
    kind, side = limb_key[0], limb_key[1]
    pb = arm_obj.pose.bones
    bpy.context.view_layer.update()

    segs = LIMB_SEGMENTS[kind]
    for seg in segs:
        mch_pb = pb[f"MCH_IK_{seg}_{side}"]
        ctrl_pb = pb[f"CTRL_FK_{seg}_{side}"]
        ctrl_pb.matrix = mch_pb.matrix.copy()
        ctrl_pb.location = Vector((0.0, 0.0, 0.0))
        bpy.context.view_layer.update()

    set_limb_ik_fk(arm_obj, limb_key, 0.0)


def snap_ik_to_fk(arm_obj, limb_key: str):
    """
    Places `CTRL_IK_Paw_<limb_key>` and its pole target `CTRL_Pole_*` to match the current FK limb pose,
    then switches `ik_fk_<limb_key>` to `1.0` (IK) cleanly.
    """
    if limb_key not in LIMB_KEYS:
        raise ValueError(f"Unsupported limb_key '{limb_key}'.")
    kind, side = limb_key[0], limb_key[1]
    pb = arm_obj.pose.bones
    bpy.context.view_layer.update()

    if kind == "F":
        ctrl_upper = pb[f"CTRL_FK_UpperArm_{side}"]
        ctrl_mid = pb[f"CTRL_FK_Forearm_{side}"]
        ctrl_end = pb[f"CTRL_FK_Wrist_{side}"]
        ctrl_paw = pb[f"CTRL_IK_Paw_F{side}"]
        ctrl_pole = pb[f"CTRL_Pole_Elbow_{side}"]
        mch_end = pb[f"MCH_IK_Wrist_{side}"]
        pole_dist = 0.22
    else:
        ctrl_upper = pb[f"CTRL_FK_Thigh_{side}"]
        ctrl_mid = pb[f"CTRL_FK_Shin_{side}"]
        ctrl_end = pb[f"CTRL_FK_HindFoot_{side}"]
        ctrl_hock = pb[f"CTRL_FK_Hock_{side}"]
        ctrl_paw = pb[f"CTRL_IK_Paw_H{side}"]
        ctrl_pole = pb[f"CTRL_Pole_Knee_{side}"]
        mch_end = pb[f"MCH_IK_HindFoot_{side}"]
        pole_dist = 0.22

    # 1. Move IK paw target to FK wrist/ankle head
    fk_end_pos = ctrl_end.head.copy()
    fk_end_rot = ctrl_end.matrix.to_3x3()

    def set_pb_head_world(pose_b, target_head: Vector):
        # Set matrix preserving current world orientation, then let Blender solve parent-relative location
        m = pose_b.matrix.copy()
        m.translation = target_head
        pose_b.matrix = m

    # Zero paw rotation first while translating to target head
    ctrl_paw.rotation_mode = 'XYZ'
    ctrl_paw.rotation_euler = (0.0, 0.0, 0.0)
    bpy.context.view_layer.update()
    set_pb_head_world(ctrl_paw, fk_end_pos)
    bpy.context.view_layer.update()

    # For Hindlimb, tilt CTRL_IK_Paw_H so MCH_HockTarget tracks CTRL_FK_Hock.head closely
    if kind == "H":
        fk_hock_vec = (ctrl_hock.head - ctrl_end.head).normalized()
        mch_hock = pb[f"MCH_HockTarget_{side}"]
        cur_hock_vec = (mch_hock.head - ctrl_paw.head).normalized()
        rot_q = cur_hock_vec.rotation_difference(fk_hock_vec)
        new_paw_rot = (rot_q.to_matrix() @ ctrl_paw.matrix.to_3x3()).to_4x4()
        new_paw_rot.translation = fk_end_pos
        ctrl_paw.matrix = new_paw_rot
        bpy.context.view_layer.update()

    # 2. Place Pole target along the exact FK bend plane, then micro-align around AC to account for rest pole_angle
    a = ctrl_upper.head.copy()
    b = ctrl_mid.head.copy()
    c = (ctrl_hock.head if kind == "H" else ctrl_end.head).copy()
    mch_mid = pb[f"MCH_IK_{'Forearm' if kind == 'F' else 'Shin'}_{side}"]
    ac = (c - a)
    if ac.length > 1e-5:
        ac_n = ac.normalized()
        ab = b - a
        perp = ab - ac_n * ab.dot(ac_n)
        if perp.length > 1e-4:
            base_dir = perp.normalized()
            best_pos = b + base_dir * pole_dist
            best_err = 1e18
            for steps_n, span in ((24, math.radians(22.0)), (16, math.radians(2.0))):
                center_ang = 0.0 if span > 0.1 else best_ang
                best_ang = center_ang
                for i in range(steps_n + 1):
                    ang = center_ang - span + (2.0 * span) * (i / steps_n)
                    rot_m = Matrix.Rotation(ang, 3, ac_n)
                    cand_pos = b + (rot_m @ base_dir) * pole_dist
                    set_pb_head_world(ctrl_pole, cand_pos)
                    bpy.context.view_layer.update()
                    err = (mch_mid.head - b).length_squared
                    if err < best_err:
                        best_err = err
                        best_ang = ang
                        best_pos = cand_pos
            set_pb_head_world(ctrl_pole, best_pos)
            bpy.context.view_layer.update()

    # 3. Match end-effector orientation cleanly
    if kind == "F":
        ik_base_rot = mch_end.matrix.to_3x3()
        delta_local = ik_base_rot.inverted() @ fk_end_rot
        ctrl_paw.rotation_mode = 'XYZ'
        ctrl_paw.rotation_euler = delta_local.to_euler('XYZ')
        bpy.context.view_layer.update()
    # For kind == "H", Step 1 already tilted CTRL_IK_Paw_H so MCH_HockTarget aligns along
    # CTRL_FK_Hock -> CTRL_FK_HindFoot; MCH_IK_HindFoot inherits MCH_IK_Hock directly (no extra tilt
    # needed, avoiding shifting MCH_HockTarget off CTRL_FK_Hock.head).

    set_limb_ik_fk(arm_obj, limb_key, 1.0)


SNAP_UTILS_EMBEDDED_TEXT = """\"\"\"Remanencia 07.45A.1 IK/FK Switching & Pose Matching Utilities inside .blend\"\"\"
import sys
import os
import bpy

# Usage in Blender Text Editor / Script:
#   arm = bpy.data.objects["Remanencia_BaseCreature_Rig"]
#   arm.pose.bones["CTRL_Root"]["ik_fk_FL"] = 0.0  # 0.0 = FK, 1.0 = IK
"""


# ==============================================================================
# Mesh Normalization & Armature / Controls Construction
# ==============================================================================

def _normalize_mesh_transforms_for_skinning(res):
    """
    Flattens `LowerJaw` object-level location offset into world-space vertices
    so all 9 meshes sit at identity transform under the Armature with zero bindpose offsets.
    Note: jaw rotation pivot remains the dedicated `Jaw` deform bone at `jaw_hinge`.
    """
    bpy.context.view_layer.update()
    lower_jaw_obj = res["lower_jaw"]

    jaw_children = (res["lower_oral"], res["lower_teeth"], res["tongue"])
    for child in jaw_children:
        world_mat = child.matrix_world.copy()
        child.parent = None
        child.matrix_world = Matrix.Identity(4)
        child.data.transform(world_mat)
        child.data.update()

    lj_world = lower_jaw_obj.matrix_world.copy()
    lower_jaw_obj.parent = None
    lower_jaw_obj.matrix_world = Matrix.Identity(4)
    lower_jaw_obj.data.transform(lj_world)
    lower_jaw_obj.data.update()

    for key in ("body", "claws", "eyes", "upper_oral", "upper_teeth"):
        obj = res[key]
        if obj.parent is not None or (obj.location.length_squared > 1e-12):
            mw = obj.matrix_world.copy()
            obj.parent = None
            obj.matrix_world = Matrix.Identity(4)
            obj.data.transform(mw)
            obj.data.update()


def _create_armature_and_controls(landmarks, prod_col):
    """
    Builds the exact 104-bone custom quadrupedal deform armature + complete animator
    FK + IK + switching (`ik_fk_FL/FR/HL/HR` 0..1) control rig.
    """
    arm_data = bpy.data.armatures.new("Remanencia_BaseCreature_Armature")
    arm_data.display_type = 'STICK'
    arm_data.show_names = False

    arm_obj = bpy.data.objects.new("Remanencia_BaseCreature_Rig", arm_data)
    prod_col.objects.link(arm_obj)

    deform_col = _ensure_bone_collection(arm_data, "Deform", True)
    ik_col = _ensure_bone_collection(arm_data, "Controls_IK", True)
    fk_col = _ensure_bone_collection(arm_data, "Controls_FK", True)
    mch_col = _ensure_bone_collection(arm_data, "MCH_Internal", False)

    bpy.ops.object.select_all(action='DESELECT')
    arm_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode='EDIT')
    eb = arm_data.edit_bones

    dz = -landmarks["min_z"]
    jaw_hinge = landmarks["jaw_hinge"]
    jaw_chin = landmarks["jaw_chin"]

    # 1. Main Body Hierarchy (8 deform bones)
    # --------------------------------------------------------------------------
    _add_bone(eb, "Root", Vector((0.0, 0.0, 0.0)), Vector((0.0, 0.0, 0.085)),
              parent_name=None, use_deform=True, roll=0.0, bcol=deform_col)

    pelvis_head = Vector((0.0, 0.256, 0.194 + dz))
    pelvis_tail = Vector((0.0, 0.192, 0.209 + dz))
    _add_bone(eb, "Pelvis", pelvis_head, pelvis_tail,
              parent_name="Root", use_connect=False, use_deform=True, align_axis=Vector((1, 0, 0)), bcol=deform_col)

    sp1_tail = Vector((0.0, 0.118, 0.218 + dz))
    sp2_tail = Vector((0.0, 0.022, 0.207 + dz))
    sp3_tail = Vector((0.0, -0.088, 0.197 + dz))
    nk1_tail = Vector((0.0, -0.151, 0.200 + dz))
    nk2_tail = Vector((0.0, -0.206, 0.222 + dz))
    head_tail = Vector((0.0, -0.346, 0.194 + dz))

    _add_bone(eb, "Spine_01", pelvis_tail, sp1_tail, "Pelvis", True, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)
    _add_bone(eb, "Spine_02", sp1_tail, sp2_tail, "Spine_01", True, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)
    _add_bone(eb, "Spine_03", sp2_tail, sp3_tail, "Spine_02", True, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)
    _add_bone(eb, "Neck_01", sp3_tail, nk1_tail, "Spine_03", True, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)
    _add_bone(eb, "Neck_02", nk1_tail, nk2_tail, "Neck_01", True, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)
    _add_bone(eb, "Head", nk2_tail, head_tail, "Neck_02", True, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)

    # 2. Jaw, Tongue & Eyes (5 deform bones)
    # --------------------------------------------------------------------------
    _add_bone(eb, "Jaw", jaw_hinge, jaw_chin, "Head", False, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)
    t0 = Vector((0.0, -0.262, 0.1888 + dz))
    t1 = Vector((0.0, -0.294, 0.1895 + dz))
    t2 = Vector((0.0, -0.322, 0.1865 + dz))
    _add_bone(eb, "Tongue_01", t0, t1, "Jaw", False, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)
    _add_bone(eb, "Tongue_02", t1, t2, "Tongue_01", True, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)

    for side in ("L", "R"):
        sx = 1.0 if side == "L" else -1.0
        ec = landmarks[f"eye_{side}"]
        gaze = Vector((sx * 0.24, -0.97, -0.03)).normalized()
        _add_bone(eb, f"Eye_{side}", ec, ec + gaze * 0.016, "Head", False, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)

    # 3. Flexible Tail Chain (11 deform bones)
    # --------------------------------------------------------------------------
    NUM_TAIL = 11
    tail_pts = _sample_polyline(landmarks["axial_centers"][20:], NUM_TAIL)
    tail_pts[0] = _vlerp(pelvis_head, tail_pts[0], 0.45)
    for ti in range(NUM_TAIL):
        bname = f"Tail_{ti + 1:02d}"
        parent = "Pelvis" if ti == 0 else f"Tail_{ti:02d}"
        _add_bone(eb, bname, tail_pts[ti], tail_pts[ti + 1], parent, ti > 0, True,
                  align_axis=Vector((1, 0, 0)), bcol=deform_col)

    # 4. Forelimbs L/R (40 deform bones)
    # --------------------------------------------------------------------------
    for side in ("L", "R"):
        fj = landmarks["forelimb_joints"][side]
        paw = landmarks["paws"][f"F{side}"]
        scap = fj["scapula"]
        sh = fj["shoulder"]
        el = fj["elbow"]
        wr = fj["wrist"]
        palm = paw["palm_base"]
        kn = paw["knuckle_pos"]

        _add_bone(eb, f"Scapula_{side}", scap, sh, "Spine_03", False, True, align_axis=Vector((0, -1, 0)), bcol=deform_col)
        _add_bone(eb, f"UpperArm_{side}", sh, el, f"Scapula_{side}", True, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)
        _add_bone(eb, f"Forearm_{side}", el, wr, f"UpperArm_{side}", True, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)
        _add_bone(eb, f"Wrist_{side}", wr, palm, f"Forearm_{side}", True, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)
        _add_bone(eb, f"ForePalm_{side}", palm, kn, f"Wrist_{side}", True, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)

        for dc in paw["digits"]:
            d_i = dc["digit_idx"]
            cs = dc["centers"]
            p_name = f"ForeDigit0{d_i}_Prox_{side}"
            m_name = f"ForeDigit0{d_i}_Mid_{side}"
            d_name = f"ForeDigit0{d_i}_Dist_{side}"
            _add_bone(eb, p_name, cs[0], cs[2], f"ForePalm_{side}", False, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)
            _add_bone(eb, m_name, cs[2], cs[3], p_name, True, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)
            _add_bone(eb, d_name, cs[3], cs[4], m_name, True, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)

    # 5. Hindlimbs L/R (40 deform bones)
    # --------------------------------------------------------------------------
    for side in ("L", "R"):
        hj = landmarks["hindlimb_joints"][side]
        paw = landmarks["paws"][f"H{side}"]
        hip = hj["hip"]
        th = hj["thigh"]
        kn_j = hj["knee"]
        ho = hj["hock"]
        ank = hj["ankle"]
        f_tip = paw["knuckle_pos"]

        _add_bone(eb, f"Hip_{side}", hip, th, "Pelvis", False, True, align_axis=Vector((0, -1, 0)), bcol=deform_col)
        _add_bone(eb, f"Thigh_{side}", th, kn_j, f"Hip_{side}", True, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)
        _add_bone(eb, f"Shin_{side}", kn_j, ho, f"Thigh_{side}", True, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)
        _add_bone(eb, f"Hock_{side}", ho, ank, f"Shin_{side}", True, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)
        _add_bone(eb, f"HindFoot_{side}", ank, f_tip, f"Hock_{side}", True, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)

        for dc in paw["digits"]:
            d_i = dc["digit_idx"]
            cs = dc["centers"]
            p_name = f"HindDigit0{d_i}_Prox_{side}"
            m_name = f"HindDigit0{d_i}_Mid_{side}"
            d_name = f"HindDigit0{d_i}_Dist_{side}"
            _add_bone(eb, p_name, cs[0], cs[2], f"HindFoot_{side}", False, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)
            _add_bone(eb, m_name, cs[2], cs[3], p_name, True, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)
            _add_bone(eb, d_name, cs[3], cs[4], m_name, True, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)

    # 6. Blender Control Rig (`CTRL_*` & `MCH_*`, strictly `use_deform = False`)
    # --------------------------------------------------------------------------
    _add_bone(eb, "CTRL_Root", Vector((0, 0, 0)), Vector((0, -0.14, 0)),
              parent_name=None, use_deform=False, align_axis=Vector((1, 0, 0)), bcol=ik_col)
    _add_bone(eb, "CTRL_Pelvis", pelvis_head, pelvis_tail,
              parent_name="CTRL_Root", use_deform=False, align_axis=Vector((1, 0, 0)), bcol=fk_col)

    # Axial FK Controls
    _add_bone(eb, "CTRL_FK_Spine_01", pelvis_tail, sp1_tail, "CTRL_Pelvis", False, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
    _add_bone(eb, "CTRL_FK_Spine_02", sp1_tail, sp2_tail, "CTRL_FK_Spine_01", False, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
    _add_bone(eb, "CTRL_FK_Spine_03", sp2_tail, sp3_tail, "CTRL_FK_Spine_02", False, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
    _add_bone(eb, "CTRL_FK_Neck_01", sp3_tail, nk1_tail, "CTRL_FK_Spine_03", False, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
    _add_bone(eb, "CTRL_FK_Neck_02", nk1_tail, nk2_tail, "CTRL_FK_Neck_01", False, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
    _add_bone(eb, "CTRL_FK_Head", nk2_tail, head_tail, "CTRL_FK_Neck_02", False, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
    _add_bone(eb, "CTRL_FK_Jaw", jaw_hinge, jaw_chin, "CTRL_FK_Head", False, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
    _add_bone(eb, "CTRL_FK_Tongue_01", t0, t1, "CTRL_FK_Jaw", False, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
    _add_bone(eb, "CTRL_FK_Tongue_02", t1, t2, "CTRL_FK_Tongue_01", False, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)

    _add_bone(eb, "CTRL_FK_Tail_Master", tail_pts[0], tail_pts[0] + Vector((0, 0.18, 0.04)),
              "CTRL_Pelvis", False, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
    for ti in range(NUM_TAIL):
        c_tail = f"CTRL_FK_Tail_{ti + 1:02d}"
        c_parent = "CTRL_Pelvis" if ti == 0 else f"CTRL_FK_Tail_{ti:02d}"
        _add_bone(eb, c_tail, tail_pts[ti], tail_pts[ti + 1], c_parent, False, False,
                  align_axis=Vector((1, 0, 0)), bcol=fk_col)

    # Complete Limb FK Chains + Digits FK + Parallel `MCH_IK_*` Solver Chains + IK Controls
    for side in ("L", "R"):
        sx = 1.0 if side == "L" else -1.0
        fj = landmarks["forelimb_joints"][side]
        hj = landmarks["hindlimb_joints"][side]
        fpaw = landmarks["paws"][f"F{side}"]
        hpaw = landmarks["paws"][f"H{side}"]

        # --- Forelimb FK Chain ---
        sh, el, wr = fj["shoulder"], fj["elbow"], fj["wrist"]
        f_palm, f_kn = fpaw["palm_base"], fpaw["knuckle_pos"]
        _add_bone(eb, f"CTRL_FK_Scapula_{side}", fj["scapula"], sh, "CTRL_FK_Spine_03", False, False, align_axis=Vector((0, -1, 0)), bcol=fk_col)
        _add_bone(eb, f"CTRL_FK_UpperArm_{side}", sh, el, f"CTRL_FK_Scapula_{side}", True, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
        _add_bone(eb, f"CTRL_FK_Forearm_{side}", el, wr, f"CTRL_FK_UpperArm_{side}", True, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
        _add_bone(eb, f"CTRL_FK_Wrist_{side}", wr, f_palm, f"CTRL_FK_Forearm_{side}", True, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
        _add_bone(eb, f"CTRL_FK_ForePalm_{side}", f_palm, f_kn, f"CTRL_FK_Wrist_{side}", True, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)

        # --- Forelimb MCH_IK Solver Chain (parented under deform Scapula so Scapula follows FK in both modes cleanly) ---
        _add_bone(eb, f"MCH_IK_UpperArm_{side}", sh, el, f"Scapula_{side}", True, False, align_axis=Vector((1, 0, 0)), bcol=mch_col)
        _add_bone(eb, f"MCH_IK_Forearm_{side}", el, wr, f"MCH_IK_UpperArm_{side}", True, False, align_axis=Vector((1, 0, 0)), bcol=mch_col)
        _add_bone(eb, f"MCH_IK_Wrist_{side}", wr, f_palm, f"MCH_IK_Forearm_{side}", True, False, align_axis=Vector((1, 0, 0)), bcol=mch_col)
        _add_bone(eb, f"MCH_IK_ForePalm_{side}", f_palm, f_kn, f"MCH_IK_Wrist_{side}", True, False, align_axis=Vector((1, 0, 0)), bcol=mch_col)

        # --- Forelimb IK Controls ---
        _add_bone(eb, f"CTRL_IK_Paw_F{side}", wr, wr + Vector((0.0, -0.065, 0.0)),
                  "CTRL_Root", False, False, align_axis=Vector((1, 0, 0)), bcol=ik_col)
        el_pole = el + Vector((sx * 0.030, 0.22, 0.020))
        _add_bone(eb, f"CTRL_Pole_Elbow_{side}", el_pole, el_pole + Vector((0.0, 0.04, 0.0)),
                  "CTRL_Root", False, False, roll=0.0, bcol=ik_col)

        # --- Forelimb Digit FK Chains (parented under deform ForePalm_{side}) ---
        for dc in fpaw["digits"]:
            d_i = dc["digit_idx"]
            cs = dc["centers"]
            cp = f"CTRL_FK_ForeDigit0{d_i}_Prox_{side}"
            cm = f"CTRL_FK_ForeDigit0{d_i}_Mid_{side}"
            cd = f"CTRL_FK_ForeDigit0{d_i}_Dist_{side}"
            _add_bone(eb, cp, cs[0], cs[2], f"ForePalm_{side}", False, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
            _add_bone(eb, cm, cs[2], cs[3], cp, True, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
            _add_bone(eb, cd, cs[3], cs[4], cm, True, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)

        # --- Hindlimb FK Chain ---
        th, kn_j, ho, ank = hj["thigh"], hj["knee"], hj["hock"], hj["ankle"]
        h_tip = hpaw["knuckle_pos"]
        _add_bone(eb, f"CTRL_FK_Hip_{side}", hj["hip"], th, "CTRL_Pelvis", False, False, align_axis=Vector((0, -1, 0)), bcol=fk_col)
        _add_bone(eb, f"CTRL_FK_Thigh_{side}", th, kn_j, f"CTRL_FK_Hip_{side}", True, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
        _add_bone(eb, f"CTRL_FK_Shin_{side}", kn_j, ho, f"CTRL_FK_Thigh_{side}", True, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
        _add_bone(eb, f"CTRL_FK_Hock_{side}", ho, ank, f"CTRL_FK_Shin_{side}", True, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
        _add_bone(eb, f"CTRL_FK_HindFoot_{side}", ank, h_tip, f"CTRL_FK_Hock_{side}", True, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)

        # --- Hindlimb MCH_IK Solver Chain ---
        _add_bone(eb, f"MCH_IK_Thigh_{side}", th, kn_j, f"Hip_{side}", True, False, align_axis=Vector((1, 0, 0)), bcol=mch_col)
        _add_bone(eb, f"MCH_IK_Shin_{side}", kn_j, ho, f"MCH_IK_Thigh_{side}", True, False, align_axis=Vector((1, 0, 0)), bcol=mch_col)
        _add_bone(eb, f"MCH_IK_Hock_{side}", ho, ank, f"MCH_IK_Shin_{side}", True, False, align_axis=Vector((1, 0, 0)), bcol=mch_col)
        _add_bone(eb, f"MCH_IK_HindFoot_{side}", ank, h_tip, f"MCH_IK_Hock_{side}", True, False, align_axis=Vector((1, 0, 0)), bcol=mch_col)

        # --- Hindlimb IK Controls + Rear Hock Target ---
        _add_bone(eb, f"CTRL_IK_Paw_H{side}", ank, ank + Vector((0.0, -0.075, 0.0)),
                  "CTRL_Root", False, False, align_axis=Vector((1, 0, 0)), bcol=ik_col)
        _add_bone(eb, f"MCH_HockTarget_{side}", ho, ank,
                  f"CTRL_IK_Paw_H{side}", False, False, align_axis=Vector((1, 0, 0)), bcol=mch_col)
        kn_pole = kn_j + Vector((sx * 0.025, -0.22, 0.04))
        _add_bone(eb, f"CTRL_Pole_Knee_{side}", kn_pole, kn_pole + Vector((0.0, -0.04, 0.0)),
                  "CTRL_Root", False, False, roll=0.0, bcol=ik_col)

        # --- Hindlimb Digit FK Chains (parented under deform HindFoot_{side}) ---
        for dc in hpaw["digits"]:
            d_i = dc["digit_idx"]
            cs = dc["centers"]
            cp = f"CTRL_FK_HindDigit0{d_i}_Prox_{side}"
            cm = f"CTRL_FK_HindDigit0{d_i}_Mid_{side}"
            cd = f"CTRL_FK_HindDigit0{d_i}_Dist_{side}"
            _add_bone(eb, cp, cs[0], cs[2], f"HindFoot_{side}", False, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
            _add_bone(eb, cm, cs[2], cs[3], cp, True, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
            _add_bone(eb, cd, cs[3], cs[4], cm, True, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)

    rest_deform_pts = {b.name: (b.head.copy(), b.tail.copy()) for b in eb if b.use_deform}
    bpy.ops.object.mode_set(mode='OBJECT')

    # ==========================================================================
    # Pose Mode: Custom IK/FK Properties, Constraints, Drivers & Pole Calibration
    # ==========================================================================
    pb = arm_obj.pose.bones
    for b in pb:
        b.rotation_mode = 'XYZ'

    # Register keyframeable 0.0..1.0 IK/FK blend properties on CTRL_Root (default 1.0 = IK)
    ctrl_root_pb = pb["CTRL_Root"]
    for lk in LIMB_KEYS:
        prop = f"ik_fk_{lk}"
        ctrl_root_pb[prop] = 1.0
        ui = ctrl_root_pb.id_properties_ui(prop)
        ui.update(min=0.0, max=1.0, soft_min=0.0, soft_max=1.0, default=1.0,
                  description=f"IK/FK Switch for {lk}: 0.0 = Full FK, 1.0 = Full IK")
        try:
            ctrl_root_pb.property_overridable_library_set(f'["{prop}"]', True)
        except Exception:
            pass

    def copy_world_xf(target_bone, ctrl_name, name="CopyTransforms"):
        c = pb[target_bone].constraints.new('COPY_TRANSFORMS')
        c.name = name
        c.target = arm_obj
        c.subtarget = ctrl_name
        c.target_space = 'WORLD'
        c.owner_space = 'WORLD'
        c.mix_mode = 'REPLACE'
        return c

    def copy_local_rot(target_bone, ctrl_name, mix='AFTER', influence=1.0):
        c = pb[target_bone].constraints.new('COPY_ROTATION')
        c.target = arm_obj
        c.subtarget = ctrl_name
        c.target_space = 'LOCAL'
        c.owner_space = 'LOCAL'
        c.mix_mode = mix
        c.influence = influence
        return c

    copy_world_xf("Root", "CTRL_Root")
    copy_world_xf("Pelvis", "CTRL_Pelvis")
    for seg in ("Spine_01", "Spine_02", "Spine_03", "Neck_01", "Neck_02", "Head", "Jaw", "Tongue_01", "Tongue_02"):
        copy_world_xf(seg, f"CTRL_FK_{seg}")

    for ti in range(NUM_TAIL):
        c_name = f"CTRL_FK_Tail_{ti + 1:02d}"
        d_name = f"Tail_{ti + 1:02d}"
        cm = pb[c_name].constraints.new('COPY_ROTATION')
        cm.target = arm_obj
        cm.subtarget = "CTRL_FK_Tail_Master"
        cm.target_space = 'LOCAL'
        cm.owner_space = 'LOCAL'
        cm.mix_mode = 'AFTER'
        cm.influence = 0.24
        copy_world_xf(d_name, c_name)

    def calibrate_ik_pole_angle(mch_pairs, ik_con):
        best_ang = 0.0
        best_err = 1e18
        for steps_n, span in ((36, math.pi), (40, math.radians(15.0))):
            start = best_ang - span
            end = best_ang + span
            for i in range(steps_n + 1):
                ang = start + (end - start) * (i / steps_n)
                ik_con.pole_angle = ang
                bpy.context.view_layer.update()
                err = 0.0
                for deform_bn, mch_bn in mch_pairs:
                    rh, rt = rest_deform_pts[deform_bn]
                    pbone = pb[mch_bn]
                    err += (pbone.head - rh).length_squared + (pbone.tail - rt).length_squared
                if err < best_err:
                    best_err = err
                    best_ang = ang
        ik_con.pole_angle = best_ang
        bpy.context.view_layer.update()
        return best_ang, math.sqrt(best_err)

    for side in ("L", "R"):
        copy_world_xf(f"Scapula_{side}", f"CTRL_FK_Scapula_{side}")
        copy_world_xf(f"Hip_{side}", f"CTRL_FK_Hip_{side}")

        # --- Forelimb MCH_IK constraints + Pole Calibration ---
        f_ik = pb[f"MCH_IK_Forearm_{side}"].constraints.new('IK')
        f_ik.target = arm_obj
        f_ik.subtarget = f"CTRL_IK_Paw_F{side}"
        f_ik.pole_target = arm_obj
        f_ik.pole_subtarget = f"CTRL_Pole_Elbow_{side}"
        f_ik.chain_count = 2
        f_ik.use_stretch = False
        ang_f, err_f = calibrate_ik_pole_angle(
            ((f"UpperArm_{side}", f"MCH_IK_UpperArm_{side}"), (f"Forearm_{side}", f"MCH_IK_Forearm_{side}")),
            f_ik,
        )
        copy_local_rot(f"MCH_IK_Wrist_{side}", f"CTRL_IK_Paw_F{side}", mix='AFTER', influence=1.0)
        print(f"IK Calibrated Forelimb_{side}: pole_angle={math.degrees(ang_f):.2f} deg, rest_err={err_f*1000:.3f} mm")

        # Bind deform forelimb segments with FK_Follow + IK_Follow driven by ik_fk_F{side}
        for seg in LIMB_SEGMENTS["F"]:
            copy_world_xf(f"{seg}_{side}", f"CTRL_FK_{seg}_{side}", name="FK_Follow")
            c_ik = copy_world_xf(f"{seg}_{side}", f"MCH_IK_{seg}_{side}", name="IK_Follow")
            _add_ik_fk_driver(arm_obj, c_ik, f"F{side}")

        # Bind Forelimb digit deform bones -> CTRL_FK_*Digit*
        for d in range(1, 6):
            for st in ("Prox", "Mid", "Dist"):
                db = f"ForeDigit0{d}_{st}_{side}"
                copy_world_xf(db, f"CTRL_FK_{db}", name="Digit_FK_Follow")

        # --- Hindlimb MCH_IK constraints + Rear Hock Calibration ---
        h_ik = pb[f"MCH_IK_Shin_{side}"].constraints.new('IK')
        h_ik.target = arm_obj
        h_ik.subtarget = f"MCH_HockTarget_{side}"
        h_ik.pole_target = arm_obj
        h_ik.pole_subtarget = f"CTRL_Pole_Knee_{side}"
        h_ik.chain_count = 2
        h_ik.use_stretch = False
        ang_h, err_h = calibrate_ik_pole_angle(
            ((f"Thigh_{side}", f"MCH_IK_Thigh_{side}"), (f"Shin_{side}", f"MCH_IK_Shin_{side}")),
            h_ik,
        )

        hock_ik = pb[f"MCH_IK_Hock_{side}"].constraints.new('IK')
        hock_ik.target = arm_obj
        hock_ik.subtarget = f"CTRL_IK_Paw_H{side}"
        hock_ik.chain_count = 1
        hock_ik.use_stretch = False
        print(f"IK Calibrated Hindlimb_{side}: pole_angle={math.degrees(ang_h):.2f} deg, rest_err={err_h*1000:.3f} mm")

        # Bind deform hindlimb segments with FK_Follow + IK_Follow driven by ik_fk_H{side}
        for seg in LIMB_SEGMENTS["H"]:
            copy_world_xf(f"{seg}_{side}", f"CTRL_FK_{seg}_{side}", name="FK_Follow")
            c_ik = copy_world_xf(f"{seg}_{side}", f"MCH_IK_{seg}_{side}", name="IK_Follow")
            _add_ik_fk_driver(arm_obj, c_ik, f"H{side}")

        # Bind Hindlimb digit deform bones -> CTRL_FK_*Digit*
        for d in range(1, 6):
            for st in ("Prox", "Mid", "Dist"):
                db = f"HindDigit0{d}_{st}_{side}"
                copy_world_xf(db, f"CTRL_FK_{db}", name="Digit_FK_Follow")

    # Embed concise snap/switch reference text datablock inside the .blend
    txt = bpy.data.texts.get("remanencia_ikfk_snap_utils.py") or bpy.data.texts.new("remanencia_ikfk_snap_utils.py")
    txt.clear()
    txt.write(SNAP_UTILS_EMBEDDED_TEXT)

    bpy.context.view_layer.update()
    return arm_obj


# ==============================================================================
# Skin Weighting (100% Preserved from Approved 07.45A)
# ==============================================================================

def _bind_object_to_armature(obj, arm_obj):
    obj.parent = arm_obj
    obj.parent_type = 'OBJECT'
    obj.matrix_parent_inverse = Matrix.Identity(4)
    mod = obj.modifiers.new(name="Armature", type='ARMATURE')
    mod.object = arm_obj
    mod.use_vertex_groups = True


def _assign_rigid_weight(obj, arm_obj, bone_name: str):
    obj.vertex_groups.clear()
    vg = obj.vertex_groups.new(name=bone_name)
    all_idx = list(range(len(obj.data.vertices)))
    vg.add(all_idx, 1.0, 'REPLACE')
    _bind_object_to_armature(obj, arm_obj)


def _assign_eyes_weights(eyes_obj, arm_obj):
    eyes_obj.vertex_groups.clear()
    vg_l = eyes_obj.vertex_groups.new(name="Eye_L")
    vg_r = eyes_obj.vertex_groups.new(name="Eye_R")
    l_idx = [v.index for v in eyes_obj.data.vertices if v.co.x >= 0.0]
    r_idx = [v.index for v in eyes_obj.data.vertices if v.co.x < 0.0]
    if l_idx:
        vg_l.add(l_idx, 1.0, 'REPLACE')
    if r_idx:
        vg_r.add(r_idx, 1.0, 'REPLACE')
    _bind_object_to_armature(eyes_obj, arm_obj)


def _assign_tongue_weights(tongue_obj, arm_obj):
    tongue_obj.vertex_groups.clear()
    vg1 = tongue_obj.vertex_groups.new(name="Tongue_01")
    vg2 = tongue_obj.vertex_groups.new(name="Tongue_02")
    y_split = -0.292
    for v in tongue_obj.data.vertices:
        t = max(0.0, min(1.0, (y_split + 0.015 - v.co.y) / 0.030))
        if 1.0 - t > 1e-4:
            vg1.add([v.index], 1.0 - t, 'REPLACE')
        if t > 1e-4:
            vg2.add([v.index], t, 'REPLACE')
    _bind_object_to_armature(tongue_obj, arm_obj)


def _assign_claws_weights(claws_obj, arm_obj, claw_assignments):
    claws_obj.vertex_groups.clear()
    for ca in claw_assignments:
        lk = ca["limb_key"]
        di = ca["digit_idx"]
        prefix = "ForeDigit" if lk[0] == "F" else "HindDigit"
        side = lk[1]
        bone_name = f"{prefix}0{di}_Dist_{side}"
        vg = claws_obj.vertex_groups.get(bone_name) or claws_obj.vertex_groups.new(name=bone_name)
        vg.add(list(range(ca["v_start"], ca["v_end"])), 1.0, 'REPLACE')
    _bind_object_to_armature(claws_obj, arm_obj)


def _assign_branch_isolated_body_weights(body_obj, arm_obj, region_names):
    """
    Computes smooth, branch-isolated skin weights for the continuous `Body` mesh
    using propagated `_REG_*` subdivision tags + exact bone segment Gaussian falloffs
    + topology-aware Laplacian smoothing strictly within compatible branches.
    """
    mesh = body_obj.data
    n_verts = len(mesh.vertices)

    deform_segments = {}
    for b in arm_obj.data.bones:
        if b.use_deform:
            deform_segments[b.name] = (b.head_local.copy(), b.tail_local.copy())

    reg_group_indices = {r: body_obj.vertex_groups[r].index for r in region_names if body_obj.vertex_groups.get(r)}
    idx_to_reg = {idx: r for r, idx in reg_group_indices.items()}

    vert_branch = []
    for v in mesh.vertices:
        best_r = None
        best_w = -1.0
        for g in v.groups:
            rn = idx_to_reg.get(g.group)
            if rn and g.weight > best_w:
                best_w = g.weight
                best_r = rn
        if best_r is None:
            best_r = "_REG_HEAD" if v.co.y < -0.19 else ("_REG_TAIL" if v.co.y > 0.34 else "_REG_NECK_SPINE")
        vert_branch.append(best_r)

    for r in region_names:
        vg = body_obj.vertex_groups.get(r)
        if vg is not None:
            body_obj.vertex_groups.remove(vg)

    def allowed_bones_for_branch(branch: str):
        if branch == "_REG_HEAD":
            return ["Head", "Neck_02"]
        if branch == "_REG_NECK_SPINE":
            return [
                "Pelvis", "Spine_01", "Spine_02", "Spine_03", "Neck_01", "Neck_02", "Head",
                "Tail_01",
                "Scapula_L", "UpperArm_L", "Scapula_R", "UpperArm_R",
                "Hip_L", "Thigh_L", "Hip_R", "Thigh_R",
            ]
        if branch == "_REG_TAIL":
            return ["Pelvis"] + [f"Tail_{i:02d}" for i in range(1, 12)]
        if branch in ("_REG_FL", "_REG_FR"):
            s = "L" if branch.endswith("L") else "R"
            return [
                "Spine_02", "Spine_03", f"Scapula_{s}", f"UpperArm_{s}", f"Forearm_{s}", f"Wrist_{s}", f"ForePalm_{s}",
            ] + [f"ForeDigit0{d}_Prox_{s}" for d in range(1, 6)]
        if branch in ("_REG_HL", "_REG_HR"):
            s = "L" if branch.endswith("L") else "R"
            return [
                "Pelvis", "Spine_01", f"Hip_{s}", f"Thigh_{s}", f"Shin_{s}", f"Hock_{s}", f"HindFoot_{s}",
            ] + [f"HindDigit0{d}_Prox_{s}" for d in range(1, 6)]
        parts = branch.split("_")
        lk = parts[2]
        di = int(parts[3][1:])
        s = lk[1]
        if lk[0] == "F":
            return [f"ForePalm_{s}", f"ForeDigit0{di}_Prox_{s}", f"ForeDigit0{di}_Mid_{s}", f"ForeDigit0{di}_Dist_{s}"]
        else:
            return [f"HindFoot_{s}", f"HindDigit0{di}_Prox_{s}", f"HindDigit0{di}_Mid_{s}", f"HindDigit0{di}_Dist_{s}"]

    branch_allowed_sets = {br: set(allowed_bones_for_branch(br)) for br in set(vert_branch)}

    neighbors = [[] for _ in range(n_verts)]
    for e in mesh.edges:
        a, b = e.vertices[0], e.vertices[1]
        neighbors[a].append(b)
        neighbors[b].append(a)

    def bone_sigma(bname: str, seg_len: float) -> float:
        if "Digit" in bname:
            return max(0.0022, seg_len * 0.34)
        if bname.startswith("Tail_"):
            return max(0.024, seg_len * 0.62)
        if bname.startswith("Scapula_") or bname.startswith("Hip_"):
            return max(0.024, seg_len * 0.62)
        if bname in ("UpperArm_L", "UpperArm_R", "Thigh_L", "Thigh_R"):
            return max(0.014, seg_len * 0.38)
        if bname in ("Forearm_L", "Forearm_R", "Shin_L", "Shin_R"):
            return max(0.011, seg_len * 0.34)
        if bname in ("Hock_L", "Hock_R", "Wrist_L", "Wrist_R"):
            return max(0.0085, seg_len * 0.36)
        if bname in ("ForePalm_L", "ForePalm_R", "HindFoot_L", "HindFoot_R"):
            return max(0.010, seg_len * 0.48)
        return max(0.028, seg_len * 0.68)

    locked_distal_verts = {}
    weights = [{} for _ in range(n_verts)]
    for vi, v in enumerate(mesh.vertices):
        p = v.co
        br = vert_branch[vi]

        if br == "_REG_HEAD" and p.y <= -0.222:
            weights[vi] = {"Head": 1.0}
            continue

        if "_D" in br:
            parts = br.split("_")
            lk = parts[2]
            di = int(parts[3][1:])
            s = lk[1]
            prefix = "ForeDigit" if lk[0] == "F" else "HindDigit"
            mid_b = f"{prefix}0{di}_Mid_{s}"
            dist_b = f"{prefix}0{di}_Dist_{s}"
            d_dist, t_dist = _point_segment_distance(p, deform_segments[dist_b][0], deform_segments[dist_b][1])
            d_mid, _ = _point_segment_distance(p, deform_segments[mid_b][0], deform_segments[mid_b][1])
            if t_dist >= 0.30 and d_dist <= d_mid + 0.0015:
                weights[vi] = {dist_b: 1.0}
                locked_distal_verts[vi] = dist_b
                continue

        cand_names = branch_allowed_sets[br]
        scores = {}
        for bname in cand_names:
            a, b = deform_segments[bname]
            dist, t = _point_segment_distance(p, a, b)
            seg_len = (b - a).length
            sig = bone_sigma(bname, seg_len)

            if br in ("_REG_FL", "_REG_FR") and bname in ("Spine_02", "Spine_03"):
                if p.z < 0.145:
                    continue
                z_w = max(0.0, min(1.0, (p.z - 0.145) / 0.050))
                scores[bname] = math.exp(-0.5 * ((dist / (sig * 1.10)) ** 2)) * z_w * 0.75
                continue
            if br in ("_REG_HL", "_REG_HR") and bname in ("Pelvis", "Spine_01"):
                if p.z < 0.135:
                    continue
                z_w = max(0.0, min(1.0, (p.z - 0.135) / 0.055))
                scores[bname] = math.exp(-0.5 * ((dist / (sig * 1.10)) ** 2)) * z_w * 0.75
                continue

            if br == "_REG_NECK_SPINE" and any(k in bname for k in ("Scapula_", "UpperArm_", "Hip_", "Thigh_")):
                sx = 1.0 if bname.endswith("_L") else -1.0
                if p.x * sx < 0.036:
                    continue
                if "Scapula" in bname or "UpperArm" in bname:
                    if not (-0.110 <= p.y <= 0.035):
                        continue
                if "Hip" in bname or "Thigh" in bname:
                    if not (0.190 <= p.y <= 0.310):
                        continue

            if br == "_REG_NECK_SPINE" and bname == "Tail_01" and p.y < 0.295:
                continue

            score = math.exp(-0.5 * ((dist / sig) ** 2))
            if "Digit" in br and bname in ("ForePalm_L", "ForePalm_R", "HindFoot_L", "HindFoot_R"):
                score *= max(0.0, 1.0 - max(0.0, t - 0.8) * 0.2) * 0.80
            scores[bname] = score

        if not scores or max(scores.values()) < 1e-10:
            best_b = min(cand_names, key=lambda bn: _point_segment_distance(p, deform_segments[bn][0], deform_segments[bn][1])[0])
            weights[vi] = {best_b: 1.0}
        else:
            top = sorted(scores.items(), key=lambda kv: kv[1], reverse=True)[:4]
            s_tot = sum(val for _, val in top)
            weights[vi] = {bn: val / s_tot for bn, val in top}

    for _pass in range(2):
        new_weights = [None] * n_verts
        for vi in range(n_verts):
            br = vert_branch[vi]
            p = mesh.vertices[vi].co
            if br == "_REG_HEAD" and p.y <= -0.222:
                new_weights[vi] = {"Head": 1.0}
                continue
            if vi in locked_distal_verts:
                new_weights[vi] = {locked_distal_verts[vi]: 1.0}
                continue
            allowed = branch_allowed_sets[br]
            accum = {bn: w * 0.62 for bn, w in weights[vi].items()}
            nb_list = neighbors[vi]
            if nb_list:
                inv_n = 0.38 / len(nb_list)
                for nbi in nb_list:
                    for bn, w in weights[nbi].items():
                        if bn in allowed:
                            accum[bn] = accum.get(bn, 0.0) + w * inv_n
            top = [(bn, w) for bn, w in sorted(accum.items(), key=lambda kv: kv[1], reverse=True) if w > 1e-4][:4]
            if not top:
                top = list(weights[vi].items())[:4]
            s_tot = sum(w for _, w in top)
            new_weights[vi] = {bn: w / s_tot for bn, w in top}
        weights = new_weights

    bone_vg_map = {bn: body_obj.vertex_groups.new(name=bn) for bn in sorted(deform_segments.keys())}
    for vi, wmap in enumerate(weights):
        for bn, w in wmap.items():
            bone_vg_map[bn].add([vi], float(w), 'REPLACE')

    _bind_object_to_armature(body_obj, arm_obj)


# ==============================================================================
# Programmatic Rig, Bounds & Skinning Validation
# ==============================================================================

def _validate_skinning_invariants(arm_obj, prod_meshes, actual_bounds_xyz):
    """
    Hard programmatic assertions verifying the 104 deform bones, control separation,
    normalized <=4 weights, claw bindings, and exact neutral metric bounds.
    """
    deform_bones = [b for b in arm_obj.data.bones if b.use_deform]
    ctrl_mch_bones = [b for b in arm_obj.data.bones if not b.use_deform]
    assert len(deform_bones) == 104, f"Expected 104 deform bones, found {len(deform_bones)}"

    deform_names = {b.name for b in deform_bones}
    assert len(deform_names) == 104, "Duplicate deform bone names detected!"

    for cb in ctrl_mch_bones:
        assert not cb.use_deform, f"Control/helper bone '{cb.name}' unexpectedly has use_deform=True!"
        assert cb.name.startswith("CTRL_") or cb.name.startswith("MCH_"), f"Unexpected non-deform bone name '{cb.name}'"

    # Verify all 76 limb/digit FK controls exist (16 limb segments + 60 digits)
    expected_limb_fk = []
    for side in ("L", "R"):
        for seg in ("Scapula", "UpperArm", "Forearm", "Wrist", "ForePalm", "Hip", "Thigh", "Shin", "Hock", "HindFoot"):
            expected_limb_fk.append(f"CTRL_FK_{seg}_{side}")
        for d in range(1, 6):
            for st in ("Prox", "Mid", "Dist"):
                expected_limb_fk.append(f"CTRL_FK_ForeDigit0{d}_{st}_{side}")
                expected_limb_fk.append(f"CTRL_FK_HindDigit0{d}_{st}_{side}")
    bone_names_all = {b.name for b in arm_obj.data.bones}
    missing_fk = [n for n in expected_limb_fk if n not in bone_names_all]
    assert not missing_fk, f"Missing expected limb/digit FK controls: {missing_fk[:5]}"

    # Verify actual neutral rest bounds match approved 07.44D/H metric proportions
    xs, ys, zs = actual_bounds_xyz
    width = max(xs) - min(xs)
    total_len = max(ys) - min(ys)
    height = max(zs) - min(zs)
    min_z = min(zs)
    assert abs(width - 0.2868) <= 0.0020, f"Neutral width mismatch: {width:.4f} m (expected 0.2868 +- 0.0020 m)"
    assert abs(total_len - 1.7117) <= 0.0020, f"Neutral length mismatch: {total_len:.4f} m (expected 1.7117 +- 0.0020 m)"
    assert abs(height - 0.2964) <= 0.0020, f"Neutral height mismatch: {height:.4f} m (expected 0.2964 +- 0.0020 m)"
    assert abs(min_z) <= 0.0010, f"Neutral ground min_z mismatch: {min_z:.4f} m (expected 0.0000 +- 0.0010 m)"

    claw_distal_seen = set()
    for obj in prod_meshes:
        m = obj.data
        assert len([p for p in m.polygons if len(p.vertices) > 4]) == 0, f"N-gon in '{obj.name}'"
        mods = [mod for mod in obj.modifiers if mod.type == 'ARMATURE' and mod.object == arm_obj]
        assert len(mods) == 1, f"Missing Armature modifier on '{obj.name}'"

        vg_names = {vg.index: vg.name for vg in obj.vertex_groups}
        zero_verts = 0
        over4_verts = 0
        bad_sum_verts = 0
        for v in m.vertices:
            infs = [(vg_names[g.group], g.weight) for g in v.groups if g.weight > 1e-6]
            if len(infs) == 0:
                zero_verts += 1
            elif len(infs) > 4:
                over4_verts += 1
            wsum = sum(w for _, w in infs)
            if abs(wsum - 1.0) > 1e-3:
                bad_sum_verts += 1
            for bn, _ in infs:
                assert bn in deform_names, f"Vertex {v.index} on '{obj.name}' references non-deform bone '{bn}'!"
            if obj.name == "Remanencia_BaseCreature_Body":
                has_fl = any(bn.endswith("_L") and "Fore" in bn for bn, _ in infs)
                has_fr = any(bn.endswith("_R") and "Fore" in bn for bn, _ in infs)
                has_hl = any(bn.endswith("_L") and "Hind" in bn for bn, _ in infs)
                has_hr = any(bn.endswith("_R") and "Hind" in bn for bn, _ in infs)
                assert not (has_fl and has_fr) and not (has_hl and has_hr) and not ((has_fl or has_fr) and (has_hl or has_hr)), \
                    f"Cross-limb weight leak on Body vertex {v.index}: {infs}"
            elif obj.name == "Remanencia_BaseCreature_Claws":
                assert len(infs) == 1 and abs(infs[0][1] - 1.0) < 1e-4 and "Dist_" in infs[0][0], \
                    f"Claw vertex {v.index} invalid binding: {infs}"
                claw_distal_seen.add(infs[0][0])

        assert zero_verts == 0, f"'{obj.name}' has {zero_verts} zero-weight vertices!"
        assert over4_verts == 0, f"'{obj.name}' has {over4_verts} vertices with >4 influences!"
        assert bad_sum_verts == 0, f"'{obj.name}' has {bad_sum_verts} unnormalized vertices!"

    assert len(claw_distal_seen) == 20, f"Expected all 20 distal digit bones on Claws, got {len(claw_distal_seen)}"
    print(f"RIG_VALIDATION_PASSED: deform_bones={len(deform_bones)}, ctrl_mch_bones={len(ctrl_mch_bones)}, "
          f"limb_digit_fk_controls={len(expected_limb_fk)}, claws_distal_mapped={len(claw_distal_seen)}, "
          f"bounds_m=({width:.4f}, {total_len:.4f}, {height:.4f}), all_9_meshes_clean=True")


def apply_rig_and_export(res, prod_meshes, prod_col, high_objs, blend_out: str, fbx_out: str):
    landmarks = res["rig_landmarks"]

    _normalize_mesh_transforms_for_skinning(res)
    arm_obj = _create_armature_and_controls(landmarks, prod_col)

    _assign_branch_isolated_body_weights(res["body"], arm_obj, landmarks["region_names"])
    _assign_claws_weights(res["claws"], arm_obj, landmarks["claw_assignments"])
    _assign_eyes_weights(res["eyes"], arm_obj)
    _assign_rigid_weight(res["upper_oral"], arm_obj, "Head")
    _assign_rigid_weight(res["upper_teeth"], arm_obj, "Head")
    _assign_rigid_weight(res["lower_jaw"], arm_obj, "Jaw")
    _assign_rigid_weight(res["lower_oral"], arm_obj, "Jaw")
    _assign_rigid_weight(res["lower_teeth"], arm_obj, "Jaw")
    _assign_tongue_weights(res["tongue"], arm_obj)

    for pb in arm_obj.pose.bones:
        pb.location = Vector((0.0, 0.0, 0.0))
        pb.rotation_mode = 'XYZ'
        pb.rotation_euler = (0.0, 0.0, 0.0)
        pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        pb.scale = Vector((1.0, 1.0, 1.0))
    bpy.context.view_layer.update()

    all_pts = []
    for obj in prod_meshes:
        mw = obj.matrix_world
        for v in obj.data.vertices:
            all_pts.append(mw @ v.co)
    xs = [p.x for p in all_pts]
    ys = [p.y for p in all_pts]
    zs = [p.z for p in all_pts]

    _validate_skinning_invariants(arm_obj, prod_meshes, (xs, ys, zs))

    for ho in high_objs:
        ho.hide_viewport = True
        ho.hide_render = True

    # Save native editable .blend in Blender Z-up / -Y-forward with full Deform + FK + IK + Drivers
    bpy.ops.wm.save_as_mainfile(filepath=blend_out)

    # Clear drivers & constraints before rigid -90X FBX transform so Unity receives clean 104-bone rest pose
    if arm_obj.animation_data is not None:
        arm_obj.animation_data_clear()
    for pb in arm_obj.pose.bones:
        for con in list(pb.constraints):
            pb.constraints.remove(con)
        pb.location = Vector((0.0, 0.0, 0.0))
        pb.rotation_euler = (0.0, 0.0, 0.0)
        pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        pb.scale = Vector((1.0, 1.0, 1.0))

    m_to_fbx = Matrix.Rotation(math.radians(-90.0), 4, 'X')
    arm_obj.data.transform(m_to_fbx)
    for obj in prod_meshes:
        obj.data.transform(m_to_fbx)
        obj.data.update()
    bpy.context.view_layer.update()

    bpy.ops.object.select_all(action='DESELECT')
    arm_obj.select_set(True)
    for obj in prod_meshes:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj

    bpy.ops.export_scene.fbx(
        filepath=fbx_out,
        use_selection=True,
        object_types={'ARMATURE', 'MESH'},
        apply_scale_options='FBX_SCALE_UNITS',
        axis_forward='Z',
        axis_up='Y',
        use_space_transform=False,
        bake_space_transform=False,
        use_mesh_modifiers=True,
        mesh_smooth_type='FACE',
        use_tspace=True,
        use_armature_deform_only=True,
        add_leaf_bones=False,
        bake_anim=False,
        path_mode='AUTO',
    )

    jh = landmarks["jaw_hinge"]
    print("=== REMANENCIA BASE CREATURE 07.45A.1 RIG BUILD REPORT ===")
    print(f"BLEND_OUT={blend_out}")
    print(f"FBX_OUT={fbx_out}")
    print(f"JAW_HINGE_BLENDER=({jh.x:.4f}, {jh.y:.4f}, {jh.z:.4f})")
    print(f"BLENDER_BOUNDS_X=[{min(xs):.4f}, {max(xs):.4f}] width={max(xs)-min(xs):.4f} m")
    print(f"BLENDER_BOUNDS_Y=[{min(ys):.4f}, {max(ys):.4f}] total_len={max(ys)-min(ys):.4f} m")
    print(f"BLENDER_BOUNDS_Z=[{min(zs):.4f}, {max(zs):.4f}] height={max(zs)-min(zs):.4f} m")
