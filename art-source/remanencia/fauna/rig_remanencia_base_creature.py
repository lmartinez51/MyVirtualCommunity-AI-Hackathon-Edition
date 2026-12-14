"""
Blender 5.3+ Production Quadrupedal Rigging, Control Rig (IK/FK),
Branch-Isolated Skin Weighting & Unity Generic FBX Export for Implementation 07.45A.

Consumes the locked 07.44D-07.44H meshes + exact landmark metadata produced by
`build_remanencia_base_creature.py`, without altering any vertex position, normal,
tangent, UV, texture, or silhouette of the approved creature geometry.
"""

import math
import os
import bpy
from mathutils import Vector, Matrix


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


def _normalize_mesh_transforms_for_skinning(res):
    """
    Flattens `LowerJaw` object-level location offset into world-space vertices
    so all 9 meshes sit at identity transform under the Armature with zero bindpose offsets.
    Note: jaw rotation pivot in 07.45A is the dedicated `Jaw` deform bone at `jaw_hinge`.
    """
    bpy.context.view_layer.update()
    lower_jaw_obj = res["lower_jaw"]
    jaw_offset = lower_jaw_obj.location.copy()

    # LowerOral, LowerTeeth, Tongue are parented to LowerJaw with local mesh coords relative to JAW_HINGE
    jaw_children = (res["lower_oral"], res["lower_teeth"], res["tongue"])
    for child in jaw_children:
        world_mat = child.matrix_world.copy()
        child.parent = None
        child.matrix_world = Matrix.Identity(4)
        child.data.transform(world_mat)
        child.data.update()

    # Flatten LowerJaw itself into world space at identity transform
    lj_world = lower_jaw_obj.matrix_world.copy()
    lower_jaw_obj.parent = None
    lower_jaw_obj.matrix_world = Matrix.Identity(4)
    lower_jaw_obj.data.transform(lj_world)
    lower_jaw_obj.data.update()

    # Ensure all other production meshes also sit at identity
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
    Builds the 104-bone custom quadrupedal deform armature + animator IK/FK control rig.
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

    # 1. Main Body Hierarchy (8 bones)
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

    # 2. Jaw, Tongue & Eyes (5 deform bones, children of Head / Jaw)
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

    # 3. Flexible Tail Chain (11 deform bones sampled along curved tail mesh)
    # --------------------------------------------------------------------------
    NUM_TAIL = 11
    tail_pts = _sample_polyline(landmarks["axial_centers"][20:], NUM_TAIL)
    # Keep Tail_01 rooted right near Pelvis dorsal tail socket (+0.340) for natural continuity
    tail_pts[0] = _vlerp(pelvis_head, tail_pts[0], 0.45)
    for ti in range(NUM_TAIL):
        bname = f"Tail_{ti + 1:02d}"
        parent = "Pelvis" if ti == 0 else f"Tail_{ti:02d}"
        _add_bone(eb, bname, tail_pts[ti], tail_pts[ti + 1], parent, ti > 0, True,
                  align_axis=Vector((1, 0, 0)), bcol=deform_col)

    # 4. Forelimbs L/R (Scapula -> UpperArm -> Forearm -> Wrist -> ForePalm + 5x3 Digits = 20 each)
    # --------------------------------------------------------------------------
    fore_segs = {}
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

        fore_segs[side] = {
            "sh": sh, "el": el, "wr": wr, "palm": palm, "kn": kn,
        }

        for dc in paw["digits"]:
            d_i = dc["digit_idx"]
            cs = dc["centers"]  # [root_center, p0(0.24), p1(0.50), p2(0.74), p3(1.00)]
            p_name = f"ForeDigit0{d_i}_Prox_{side}"
            m_name = f"ForeDigit0{d_i}_Mid_{side}"
            d_name = f"ForeDigit0{d_i}_Dist_{side}"
            _add_bone(eb, p_name, cs[0], cs[2], f"ForePalm_{side}", False, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)
            _add_bone(eb, m_name, cs[2], cs[3], p_name, True, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)
            _add_bone(eb, d_name, cs[3], cs[4], m_name, True, True, align_axis=Vector((1, 0, 0)), bcol=deform_col)

    # 5. Hindlimbs L/R (Hip -> Thigh -> Shin -> Hock -> HindFoot + 5x3 Digits = 20 each)
    # --------------------------------------------------------------------------
    hind_segs = {}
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

        hind_segs[side] = {
            "th": th, "kn": kn_j, "ho": ho, "ank": ank, "f_tip": f_tip,
        }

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
    # Use consistent `align_axis = Vector((1, 0, 0))` so local Z = lateral pitch everywhere!
    # --------------------------------------------------------------------------
    _add_bone(eb, "CTRL_Root", Vector((0, 0, 0)), Vector((0, -0.14, 0)),
              parent_name=None, use_deform=False, align_axis=Vector((1, 0, 0)), bcol=ik_col)
    _add_bone(eb, "CTRL_Pelvis", pelvis_head, pelvis_tail,
              parent_name="CTRL_Root", use_deform=False, align_axis=Vector((1, 0, 0)), bcol=fk_col)

    # FK Spine, Neck, Head, Jaw, Tongue, Scapula, Hip, Tail
    _add_bone(eb, "CTRL_FK_Spine_01", pelvis_tail, sp1_tail, "CTRL_Pelvis", False, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
    _add_bone(eb, "CTRL_FK_Spine_02", sp1_tail, sp2_tail, "CTRL_FK_Spine_01", False, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
    _add_bone(eb, "CTRL_FK_Spine_03", sp2_tail, sp3_tail, "CTRL_FK_Spine_02", False, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
    _add_bone(eb, "CTRL_FK_Neck_01", sp3_tail, nk1_tail, "CTRL_FK_Spine_03", False, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
    _add_bone(eb, "CTRL_FK_Neck_02", nk1_tail, nk2_tail, "CTRL_FK_Neck_01", False, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
    _add_bone(eb, "CTRL_FK_Head", nk2_tail, head_tail, "CTRL_FK_Neck_02", False, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
    _add_bone(eb, "CTRL_FK_Jaw", jaw_hinge, jaw_chin, "CTRL_FK_Head", False, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
    _add_bone(eb, "CTRL_FK_Tongue_01", t0, t1, "CTRL_FK_Jaw", False, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
    _add_bone(eb, "CTRL_FK_Tongue_02", t1, t2, "CTRL_FK_Tongue_01", False, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)

    # Tail Master + Individual Tail FK segments
    _add_bone(eb, "CTRL_FK_Tail_Master", tail_pts[0], tail_pts[0] + Vector((0, 0.18, 0.04)),
              "CTRL_Pelvis", False, False, align_axis=Vector((1, 0, 0)), bcol=fk_col)
    for ti in range(NUM_TAIL):
        c_tail = f"CTRL_FK_Tail_{ti + 1:02d}"
        c_parent = "CTRL_Pelvis" if ti == 0 else f"CTRL_FK_Tail_{ti:02d}"
        _add_bone(eb, c_tail, tail_pts[ti], tail_pts[ti + 1], c_parent, False, False,
                  align_axis=Vector((1, 0, 0)), bcol=fk_col)

    for side in ("L", "R"):
        sx = 1.0 if side == "L" else -1.0
        fj = landmarks["forelimb_joints"][side]
        hj = landmarks["hindlimb_joints"][side]

        _add_bone(eb, f"CTRL_FK_Scapula_{side}", fj["scapula"], fj["shoulder"],
                  "CTRL_FK_Spine_03", False, False, align_axis=Vector((0, -1, 0)), bcol=fk_col)
        _add_bone(eb, f"CTRL_FK_Hip_{side}", hj["hip"], hj["thigh"],
                  "CTRL_Pelvis", False, False, align_axis=Vector((0, -1, 0)), bcol=fk_col)

        # Front Paw IK + Elbow Pole
        f_wr = fj["wrist"]
        _add_bone(eb, f"CTRL_IK_Paw_F{side}", f_wr, f_wr + Vector((0.0, -0.065, 0.0)),
                  "CTRL_Root", False, False, align_axis=Vector((1, 0, 0)), bcol=ik_col)
        el_pole = fj["elbow"] + Vector((sx * 0.030, 0.22, 0.020))
        _add_bone(eb, f"CTRL_Pole_Elbow_{side}", el_pole, el_pole + Vector((0.0, 0.04, 0.0)),
                  "CTRL_Root", False, False, roll=0.0, bcol=ik_col)

        # Hind Paw IK + Hock MCH Target + Knee Pole
        h_ank = hj["ankle"]
        _add_bone(eb, f"CTRL_IK_Paw_H{side}", h_ank, h_ank + Vector((0.0, -0.075, 0.0)),
                  "CTRL_Root", False, False, align_axis=Vector((1, 0, 0)), bcol=ik_col)
        _add_bone(eb, f"MCH_HockTarget_{side}", hj["hock"], hj["ankle"],
                  f"CTRL_IK_Paw_H{side}", False, False, align_axis=Vector((1, 0, 0)), bcol=mch_col)
        kn_pole = hj["knee"] + Vector((sx * 0.025, -0.22, 0.04))
        _add_bone(eb, f"CTRL_Pole_Knee_{side}", kn_pole, kn_pole + Vector((0.0, -0.04, 0.0)),
                  "CTRL_Root", False, False, roll=0.0, bcol=ik_col)

    # Record rest-pose deform bone head/tail positions before adding Pose constraints
    rest_deform_pts = {b.name: (b.head.copy(), b.tail.copy()) for b in eb if b.use_deform}
    bpy.ops.object.mode_set(mode='OBJECT')

    # ==========================================================================
    # Configure Pose Constraints + Auto-Calibrate Pole Angles for Zero Rest-Pose Pop
    # ==========================================================================
    pb = arm_obj.pose.bones

    # Root & Axial FK drivers
    def copy_world_xf(deform_name, ctrl_name):
        c = pb[deform_name].constraints.new('COPY_TRANSFORMS')
        c.target = arm_obj
        c.subtarget = ctrl_name
        c.target_space = 'WORLD'
        c.owner_space = 'WORLD'

    def copy_local_rot(deform_name, ctrl_name, mix='BEFORE', influence=1.0):
        c = pb[deform_name].constraints.new('COPY_ROTATION')
        c.target = arm_obj
        c.subtarget = ctrl_name
        c.target_space = 'LOCAL'
        c.owner_space = 'LOCAL'
        c.mix_mode = mix
        c.influence = influence

    copy_world_xf("Root", "CTRL_Root")
    copy_world_xf("Pelvis", "CTRL_Pelvis")
    for seg in ("Spine_01", "Spine_02", "Spine_03", "Neck_01", "Neck_02", "Head", "Jaw", "Tongue_01", "Tongue_02"):
        copy_world_xf(seg, f"CTRL_FK_{seg}")

    # Smooth Tail Master additive bend + individual segment FK override
    for ti in range(NUM_TAIL):
        c_name = f"CTRL_FK_Tail_{ti + 1:02d}"
        d_name = f"Tail_{ti + 1:02d}"
        # Distributed curvature on control bone from master control (local space)
        cm = pb[c_name].constraints.new('COPY_ROTATION')
        cm.target = arm_obj
        cm.subtarget = "CTRL_FK_Tail_Master"
        cm.target_space = 'LOCAL'
        cm.owner_space = 'LOCAL'
        cm.mix_mode = 'AFTER'
        cm.influence = 0.24
        copy_world_xf(d_name, c_name)

    def calibrate_ik_pole_angle(ik_bone_name, chain_bone_names, ik_con):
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
                for bn in chain_bone_names:
                    rh, rt = rest_deform_pts[bn]
                    pbone = pb[bn]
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

        # Forelimb 2-bone IK + Wrist rotation follow
        f_ik = pb[f"Forearm_{side}"].constraints.new('IK')
        f_ik.target = arm_obj
        f_ik.subtarget = f"CTRL_IK_Paw_F{side}"
        f_ik.pole_target = arm_obj
        f_ik.pole_subtarget = f"CTRL_Pole_Elbow_{side}"
        f_ik.chain_count = 2
        f_ik.use_stretch = False
        ang_f, err_f = calibrate_ik_pole_angle(f"Forearm_{side}", (f"UpperArm_{side}", f"Forearm_{side}"), f_ik)
        copy_local_rot(f"Wrist_{side}", f"CTRL_IK_Paw_F{side}", mix='AFTER', influence=1.0)
        print(f"IK Calibrated Forelimb_{side}: pole_angle={math.degrees(ang_f):.2f} deg, rest_err={err_f*1000:.3f} mm")

        # Hindlimb 2-bone IK to MCH_HockTarget + Hock 1-bone IK to Paw + HindFoot rotation follow
        h_ik = pb[f"Shin_{side}"].constraints.new('IK')
        h_ik.target = arm_obj
        h_ik.subtarget = f"MCH_HockTarget_{side}"
        h_ik.pole_target = arm_obj
        h_ik.pole_subtarget = f"CTRL_Pole_Knee_{side}"
        h_ik.chain_count = 2
        h_ik.use_stretch = False
        ang_h, err_h = calibrate_ik_pole_angle(f"Shin_{side}", (f"Thigh_{side}", f"Shin_{side}"), h_ik)

        hock_ik = pb[f"Hock_{side}"].constraints.new('IK')
        hock_ik.target = arm_obj
        hock_ik.subtarget = f"CTRL_IK_Paw_H{side}"
        hock_ik.chain_count = 1
        hock_ik.use_stretch = False
        copy_local_rot(f"HindFoot_{side}", f"CTRL_IK_Paw_H{side}", mix='AFTER', influence=1.0)
        print(f"IK Calibrated Hindlimb_{side}: pole_angle={math.degrees(ang_h):.2f} deg, rest_err={err_h*1000:.3f} mm")

    return arm_obj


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
        # Smoothly blends from Tongue_01 (posterior root) to Tongue_02 (anterior tip)
        t = max(0.0, min(1.0, (y_split + 0.015 - v.co.y) / 0.030))
        if 1.0 - t > 1e-4:
            vg1.add([v.index], 1.0 - t, 'REPLACE')
        if t > 1e-4:
            vg2.add([v.index], t, 'REPLACE')
    _bind_object_to_armature(tongue_obj, arm_obj)


def _assign_claws_weights(claws_obj, arm_obj, claw_assignments):
    claws_obj.vertex_groups.clear()
    for ca in claw_assignments:
        lk = ca["limb_key"]  # "FL", "FR", "HL", "HR"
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

    # Read deform bone head/tail in armature/world space
    deform_segments = {}
    for b in arm_obj.data.bones:
        if b.use_deform:
            deform_segments[b.name] = (b.head_local.copy(), b.tail_local.copy())

    # Extract propagated region memberships from `_REG_*` groups before clearing them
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
            # Safety fallback by spatial proximity if an isolated vertex missed a tag
            best_r = "_REG_HEAD" if v.co.y < -0.19 else ("_REG_TAIL" if v.co.y > 0.34 else "_REG_NECK_SPINE")
        vert_branch.append(best_r)

    # Clear temporary `_REG_*` groups now that we have per-vertex branch classification
    for r in region_names:
        vg = body_obj.vertex_groups.get(r)
        if vg is not None:
            body_obj.vertex_groups.remove(vg)

    # Allowed deform bones per anatomical branch (prevents ANY cross-limb or cross-digit leakage!)
    axial_chain = [
        "Pelvis", "Spine_01", "Spine_02", "Spine_03", "Neck_01", "Neck_02", "Head",
        "Tail_01", "Tail_02", "Tail_03", "Tail_04", "Tail_05", "Tail_06",
        "Tail_07", "Tail_08", "Tail_09", "Tail_10", "Tail_11",
    ]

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
        # Digit branch: `_REG_FL_D1` .. `_REG_HR_D5`
        parts = branch.split("_")  # ['', 'REG', 'FL', 'D1']
        lk = parts[2]
        di = int(parts[3][1:])
        s = lk[1]
        if lk[0] == "F":
            return [f"ForePalm_{s}", f"ForeDigit0{di}_Prox_{s}", f"ForeDigit0{di}_Mid_{s}", f"ForeDigit0{di}_Dist_{s}"]
        else:
            return [f"HindFoot_{s}", f"HindDigit0{di}_Prox_{s}", f"HindDigit0{di}_Mid_{s}", f"HindDigit0{di}_Dist_{s}"]

    branch_allowed_sets = {}
    for br in set(vert_branch):
        branch_allowed_sets[br] = set(allowed_bones_for_branch(br))

    # Build vertex adjacency graph for fast branch-aware weight smoothing
    neighbors = [[] for _ in range(n_verts)]
    for e in mesh.edges:
        a, b = e.vertices[0], e.vertices[1]
        neighbors[a].append(b)
        neighbors[b].append(a)

    # Effective falloff sigma per bone type (tighter on rigid limb shafts & digits so joints articulate cleanly without rubber-hose bending)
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

    # Compute initial sparse weight map per vertex
    weights = [{} for _ in range(n_verts)]
    for vi, v in enumerate(mesh.vertices):
        p = v.co
        br = vert_branch[vi]

        # Lock anterior head, muzzle & eyelid rims 100% to Head so cranium/eyes/upper teeth never distort
        if br == "_REG_HEAD" and p.y <= -0.222:
            weights[vi] = {"Head": 1.0}
            continue

        # Lock distal digit sheath 100% to its Dist bone so each claw stays permanently seated in the flesh tip!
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

            # Restrict torso bones on limb branch vertices strictly to shoulder/hip transition zones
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

            # Restrict limb/socket bones on torso vertices to immediate socket proximity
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

            # Tail isolation: Tail_02..11 should never grab torso pelvis behind Tail_01
            if br == "_REG_NECK_SPINE" and bname == "Tail_01" and p.y < 0.295:
                continue

            score = math.exp(-0.5 * ((dist / sig) ** 2))
            if "Digit" in br and bname in ("ForePalm_L", "ForePalm_R", "HindFoot_L", "HindFoot_R"):
                score *= max(0.0, 1.0 - max(0.0, t - 0.8) * 0.2) * 0.80
            scores[bname] = score

        # Fallback to nearest bone in allowed branch if scores vanished
        if not scores or max(scores.values()) < 1e-10:
            best_b = min(cand_names, key=lambda bn: _point_segment_distance(p, deform_segments[bn][0], deform_segments[bn][1])[0])
            weights[vi] = {best_b: 1.0}
        else:
            top = sorted(scores.items(), key=lambda kv: kv[1], reverse=True)[:4]
            s_tot = sum(val for _, val in top)
            weights[vi] = {bn: val / s_tot for bn, val in top}

    # 2 passes of branch-safe Laplacian smoothing (preserve Head anterior & distal claw sheaths 1.0!)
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

    # Write vertex groups cleanly onto Body
    bone_vg_map = {}
    for bn in sorted(deform_segments.keys()):
        bone_vg_map[bn] = body_obj.vertex_groups.new(name=bn)
    for vi, wmap in enumerate(weights):
        for bn, w in wmap.items():
            bone_vg_map[bn].add([vi], float(w), 'REPLACE')

    _bind_object_to_armature(body_obj, arm_obj)


def _validate_skinning_invariants(arm_obj, prod_meshes, expected_bounds_min_max):
    """Hard programmatic assertions preventing subtle rig/weight regressions before FBX export."""
    deform_bones = [b for b in arm_obj.data.bones if b.use_deform]
    ctrl_bones = [b for b in arm_obj.data.bones if not b.use_deform]
    assert len(deform_bones) == 104, f"Expected 104 deform bones, found {len(deform_bones)}"

    deform_names = {b.name for b in deform_bones}
    assert len(deform_names) == 104, "Duplicate deform bone names detected!"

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
                # Check strict no-cross-limb bleed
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
    print(f"RIG_VALIDATION_PASSED: deform_bones={len(deform_bones)}, ctrl_mch_bones={len(ctrl_bones)}, "
          f"claws_distal_mapped={len(claw_distal_seen)}, all_9_meshes_clean=True")


def apply_rig_and_export(res, prod_meshes, prod_col, high_objs, blend_out: str, fbx_out: str):
    landmarks = res["rig_landmarks"]

    # 1. Normalize all mesh object transforms to identity world space (preserving every vertex in world space)
    _normalize_mesh_transforms_for_skinning(res)

    # 2. Build custom quadrupedal deform armature + CTRL_ IK/FK rig
    arm_obj = _create_armature_and_controls(landmarks, prod_col)

    # 3. Assign branch-isolated skin weights across all 9 meshes
    _assign_branch_isolated_body_weights(res["body"], arm_obj, landmarks["region_names"])
    _assign_claws_weights(res["claws"], arm_obj, landmarks["claw_assignments"])
    _assign_eyes_weights(res["eyes"], arm_obj)
    _assign_rigid_weight(res["upper_oral"], arm_obj, "Head")
    _assign_rigid_weight(res["upper_teeth"], arm_obj, "Head")
    _assign_rigid_weight(res["lower_jaw"], arm_obj, "Jaw")
    _assign_rigid_weight(res["lower_oral"], arm_obj, "Jaw")
    _assign_rigid_weight(res["lower_teeth"], arm_obj, "Jaw")
    _assign_tongue_weights(res["tongue"], arm_obj)

    # Reset all pose bones cleanly to rest pose
    for pb in arm_obj.pose.bones:
        pb.location = Vector((0.0, 0.0, 0.0))
        pb.rotation_mode = 'XYZ'
        pb.rotation_euler = (0.0, 0.0, 0.0)
        pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        pb.scale = Vector((1.0, 1.0, 1.0))
    bpy.context.view_layer.update()

    # Record world bounds in rest pose
    all_pts = []
    for obj in prod_meshes:
        mw = obj.matrix_world
        for v in obj.data.vertices:
            all_pts.append(mw @ v.co)
    xs = [p.x for p in all_pts]
    ys = [p.y for p in all_pts]
    zs = [p.z for p in all_pts]

    _validate_skinning_invariants(arm_obj, prod_meshes, (xs, ys, zs))

    # Hide HighPoly_Sculpt from viewport/render in saved .blend
    for ho in high_objs:
        ho.hide_viewport = True
        ho.hide_render = True

    # Save native editable .blend in Blender Z-up / -Y-forward with full Deform + CTRL rig
    bpy.ops.wm.save_as_mainfile(filepath=blend_out)

    # Clear temporary Blender rig constraints before rigid -90X FBX transform so evaluated mesh matches rest pose 100%
    for pb in arm_obj.pose.bones:
        for con in list(pb.constraints):
            pb.constraints.remove(con)
        pb.location = Vector((0.0, 0.0, 0.0))
        pb.rotation_euler = (0.0, 0.0, 0.0)
        pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        pb.scale = Vector((1.0, 1.0, 1.0))

    # Pre-convert Armature + Meshes cleanly (-90 deg X) for 1:1 Unity Y-up / +Z-forward import
    # (Matches the proven 07.44D/H Unity coordinate mapping while keeping neutral .blend untouched!)
    m_to_fbx = Matrix.Rotation(math.radians(-90.0), 4, 'X')
    arm_obj.data.transform(m_to_fbx)
    for obj in prod_meshes:
        obj.data.transform(m_to_fbx)
        obj.data.update()
    bpy.context.view_layer.update()

    # Export ONLY Deform Bones + Production Meshes (exclude CTRL_ / MCH_ via use_armature_deform_only=True!)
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
    print("=== REMANENCIA BASE CREATURE 07.45A RIG BUILD REPORT ===")
    print(f"BLEND_OUT={blend_out}")
    print(f"FBX_OUT={fbx_out}")
    print(f"JAW_HINGE_BLENDER=({jh.x:.4f}, {jh.y:.4f}, {jh.z:.4f})")
    print(f"BLENDER_BOUNDS_X=[{min(xs):.4f}, {max(xs):.4f}] width={max(xs)-min(xs):.4f} m")
    print(f"BLENDER_BOUNDS_Y=[{min(ys):.4f}, {max(ys):.4f}] total_len={max(ys)-min(ys):.4f} m")
    print(f"BLENDER_BOUNDS_Z=[{min(zs):.4f}, {max(zs):.4f}] height={max(zs)-min(zs):.4f} m")
