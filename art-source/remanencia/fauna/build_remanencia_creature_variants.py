"""
Deterministic & Reproducible Variant Generation Script for Task 07.46A:
Builds `Remanencia_MaleCreature` and `Remanencia_FemaleCreature` from the canonical
`art-source/remanencia/fauna/Remanencia_BaseCreature_Prototype.blend` without modifying
the base creature source, topology, 104 deform bones, rest transforms, skin weights,
materials, textures, or animation library.

Outputs:
  - art-source/remanencia/fauna/Remanencia_MaleCreature.blend
  - art-source/remanencia/fauna/Remanencia_FemaleCreature.blend
  - unity-client/Assets/Models/Remanencia/Fauna/Remanencia_MaleCreature.fbx
  - unity-client/Assets/Models/Remanencia/Fauna/Remanencia_FemaleCreature.fbx
"""

import sys
sys.dont_write_bytecode = True

import math
import os
import bpy
import bmesh
from mathutils import Vector, Matrix


SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
REPO_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", "..", ".."))
BASE_BLEND_PATH = os.path.join(SCRIPT_DIR, "Remanencia_BaseCreature_Prototype.blend")
ANIM_DIR = os.path.join(REPO_ROOT, "unity-client", "Assets", "Models", "Remanencia", "Fauna")

ARMATURE_NAME = "Remanencia_BaseCreature_Rig"
BODY_MESH_NAME = "Remanencia_BaseCreature_Body"
CLAWS_MESH_NAME = "Remanencia_BaseCreature_Claws"

EYE_L_POS = Vector((0.035, -0.296, 0.237))
EYE_R_POS = Vector((-0.035, -0.296, 0.237))


def smoothstep(edge0: float, edge1: float, x: float) -> float:
    if edge1 <= edge0:
        return 1.0 if x >= edge1 else 0.0
    t = max(0.0, min(1.0, (x - edge0) / (edge1 - edge0)))
    return t * t * (3.0 - 2.0 * t)


def closest_point_on_segment(p: Vector, a: Vector, b: Vector) -> Vector:
    ab = b - a
    len_sq = ab.length_squared
    if len_sq < 1e-12:
        return a.copy()
    t = max(0.0, min(1.0, (p - a).dot(ab) / len_sq))
    return a + ab * t


def region_profile_for_bone(bone_name: str, is_male: bool):
    """
    Returns anisotropic radial scale delta (dx_lat, dy_long, dz_vert) and subtle dorsal/pectoral bias
    for each anatomical region, calibrated cleanly for sexual dimorphism without humanoid tropes.
    Note: positive values expand outward from the bone axis; negative values make the region leaner.
    """
    s = 1.0 if is_male else -1.0
    # Axial torso: thorax broader/deeper on male, leaner waist/ribcage on female
    if bone_name == "Spine_03":
        return (0.088 if is_male else -0.070), 0.0, (0.068 if is_male else -0.052), (0.0022 if is_male else -0.0012)
    if bone_name == "Spine_02":
        return (0.082 if is_male else -0.082), 0.0, (0.060 if is_male else -0.060), (0.0015 if is_male else -0.0010)
    if bone_name == "Spine_01":
        return (0.052 if is_male else -0.074), 0.0, (0.038 if is_male else -0.052), 0.0
    if bone_name == "Pelvis":
        return (0.068 if is_male else -0.062), 0.0, (0.052 if is_male else -0.048), 0.0

    # Neck & posterior cranium (masked carefully around eyes & muzzle mouth line)
    if bone_name == "Neck_01":
        return (0.082 if is_male else -0.064), 0.0, (0.068 if is_male else -0.052), (0.0018 if is_male else 0.0)
    if bone_name == "Neck_02":
        return (0.072 if is_male else -0.058), 0.0, (0.058 if is_male else -0.046), (0.0012 if is_male else 0.0)
    if bone_name == "Head":
        return (0.054 if is_male else -0.044), (0.012 if is_male else -0.010), (0.040 if is_male else -0.034), 0.0

    # Shoulders & forelimbs: muscular male forequarters vs sleek agile female forelimbs
    if bone_name.startswith("Scapula_"):
        return (0.095 if is_male else -0.072), (0.065 if is_male else -0.050), (0.082 if is_male else -0.060), (0.0018 if is_male else 0.0)
    if bone_name.startswith("UpperArm_"):
        return (0.105 if is_male else -0.080), (0.105 if is_male else -0.080), (0.095 if is_male else -0.075), 0.0
    if bone_name.startswith("Forearm_"):
        return (0.090 if is_male else -0.072), (0.090 if is_male else -0.072), (0.080 if is_male else -0.065), 0.0
    if bone_name.startswith(("Wrist_", "ForePalm_")):
        return (0.042 if is_male else -0.032), (0.025 if is_male else -0.020), (0.030 if is_male else -0.025), 0.0

    # Hindquarters: muscular haunches on male, compact agile thighs on female
    if bone_name.startswith("Hip_"):
        return (0.088 if is_male else -0.068), (0.070 if is_male else -0.055), (0.080 if is_male else -0.062), 0.0
    if bone_name.startswith("Thigh_"):
        return (0.098 if is_male else -0.076), (0.098 if is_male else -0.076), (0.088 if is_male else -0.068), 0.0
    if bone_name.startswith("Shin_"):
        return (0.078 if is_male else -0.064), (0.078 if is_male else -0.064), (0.070 if is_male else -0.058), 0.0
    if bone_name.startswith(("Hock_", "HindFoot_")):
        return (0.038 if is_male else -0.030), (0.028 if is_male else -0.022), (0.028 if is_male else -0.022), 0.0

    # Digits: retain gripping clarity, lock Dist claw sockets near zero
    if "Digit" in bone_name:
        if "_Dist_" in bone_name:
            return 0.0, 0.0, 0.0, 0.0
        f = 0.022 * s
        return f, f * 0.5, f, 0.0

    # Tail base subtle musculature tapering cleanly to unchanged flexible tip
    if bone_name == "Tail_01":
        return (0.032 * s), 0.0, (0.026 * s), 0.0
    if bone_name == "Tail_02":
        return (0.018 * s), 0.0, (0.014 * s), 0.0

    return 0.0, 0.0, 0.0, 0.0


def measure_body_volume_cm3(body_obj) -> float:
    bm = bmesh.new()
    bm.from_mesh(body_obj.data)
    vol = abs(bm.calc_volume()) * 1e6
    bm.free()
    return vol


def apply_variant_body_sculpt(arm_obj, body_obj, is_male: bool, gain: float = 1.0):
    """
    Deforms `body_obj` deterministically in armature local space using bone vertex groups
    and bone-segment radial vectors while protecting eyes, oral/jaw seams, claw sockets,
    and ground contact (Z >= 0). Preserves exact vertex count, ordering, and weights.
    """
    mesh = body_obj.data
    vg_names = {vg.index: vg.name for vg in body_obj.vertex_groups}
    bones = arm_obj.data.bones
    seg_cache = {
        b.name: (b.head_local.copy(), b.tail_local.copy())
        for b in bones if b.use_deform
    }

    for v in mesh.vertices:
        p0 = v.co.copy()

        # 1. Protection mask around orbital recesses/eyes
        d_eye = min((p0 - EYE_L_POS).length, (p0 - EYE_R_POS).length)
        m_eye = smoothstep(0.015, 0.034, d_eye)

        # 2. Protection mask around oral cavity, teeth, lower jaw rim & muzzle tip
        if p0.y < -0.235 and p0.z < 0.228:
            # Smooth attenuation toward oral rim/muzzle tip while allowing subtle posterior cheek width
            m_mouth_y = smoothstep(-0.275, -0.225, p0.y)
            m_mouth_z = smoothstep(0.206, 0.242, p0.z)
            m_mouth = max(m_mouth_y, m_mouth_z)
        else:
            m_mouth = 1.0

        # 3. Ground floor contact protection (keep resting paw pads flush at Z >= 0)
        m_floor = smoothstep(0.002, 0.016, p0.z)

        protect = m_eye * m_mouth * m_floor
        if protect <= 1e-5:
            continue

        total_disp = Vector((0.0, 0.0, 0.0))
        w_sum = 0.0
        for g in v.groups:
            w = g.weight
            if w <= 1e-5:
                continue
            bname = vg_names.get(g.group)
            if not bname or bname not in seg_cache:
                continue
            dx, dy, dz, z_bias = region_profile_for_bone(bname, is_male)
            if dx == 0.0 and dy == 0.0 and dz == 0.0 and z_bias == 0.0:
                continue

            h, t = seg_cache[bname]
            closest = closest_point_on_segment(p0, h, t)
            rad = p0 - closest
            # Damp lateral squeeze inside tight armpit/groin creases (< 18 mm from centerline)
            axial_damp = smoothstep(0.010, 0.028, rad.length)
            disp = Vector((
                rad.x * dx * gain * axial_damp,
                rad.y * dy * gain * axial_damp,
                rad.z * dz * gain * axial_damp + z_bias * gain,
            ))
            total_disp += disp * w
            w_sum += w

        if w_sum > 1e-5:
            new_p = p0 + total_disp * protect
            # Hard safety floor clamp
            if p0.z >= 0.0 and new_p.z < 0.0:
                new_p.z = 0.0
            v.co = new_p

    mesh.update()


def verify_variant_invariants(arm_obj, prod_meshes, base_bone_mats, base_mesh_counts):
    deform_bones = [b for b in arm_obj.data.bones if b.use_deform]
    assert len(deform_bones) == 104, f"Expected 104 deform bones, found {len(deform_bones)}"

    for b in deform_bones:
        bm0 = base_bone_mats[b.name]
        bm1 = b.matrix_local
        pos_diff = (bm1.to_translation() - bm0.to_translation()).length
        rot_diff = bm1.to_quaternion().rotation_difference(bm0.to_quaternion()).angle
        assert pos_diff < 1e-5, f"Bone '{b.name}' rest pos drifted by {pos_diff:.6f} m"
        assert rot_diff < 1e-5, f"Bone '{b.name}' rest rot drifted by {rot_diff:.6f} rad"

    all_pts = []
    claw_distal_seen = set()
    deform_names = {b.name for b in deform_bones}
    for obj in prod_meshes:
        vc, pc = base_mesh_counts[obj.name]
        assert len(obj.data.vertices) == vc, f"Topology vert count mismatch on '{obj.name}': {len(obj.data.vertices)} != {vc}"
        assert len(obj.data.polygons) == pc, f"Topology poly count mismatch on '{obj.name}': {len(obj.data.polygons)} != {pc}"
        vg_names = {vg.index: vg.name for vg in obj.vertex_groups}
        mw = obj.matrix_world
        for v in obj.data.vertices:
            all_pts.append(mw @ v.co)
            infs = [(vg_names[g.group], g.weight) for g in v.groups if g.weight > 1e-6]
            assert 1 <= len(infs) <= 4, f"Invalid influence count on '{obj.name}' v{v.index}: {len(infs)}"
            wsum = sum(w for _, w in infs)
            assert abs(wsum - 1.0) <= 1e-3, f"Unnormalized weights on '{obj.name}' v{v.index}: {wsum}"
            for bn, _ in infs:
                assert bn in deform_names, f"Non-deform weight ref '{bn}' on '{obj.name}'"
            if obj.name == CLAWS_MESH_NAME:
                assert len(infs) == 1 and "Dist_" in infs[0][0], f"Claw binding invalid: {infs}"
                claw_distal_seen.add(infs[0][0])

    assert len(claw_distal_seen) == 20, f"Expected 20 distal digit bindings for claws, found {len(claw_distal_seen)}"

    xs = [p.x for p in all_pts]
    ys = [p.y for p in all_pts]
    zs = [p.z for p in all_pts]
    assert abs(min(zs)) <= 0.0010, f"Floor contact min_z out of tolerance: {min(zs):.4f} m"
    return (max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs))


def build_one_variant(is_male: bool, gain: float, base_bone_mats, base_mesh_counts):
    variant_name = "Remanencia_MaleCreature" if is_male else "Remanencia_FemaleCreature"
    blend_out = os.path.join(SCRIPT_DIR, f"{variant_name}.blend")
    fbx_out = os.path.join(ANIM_DIR, f"{variant_name}.fbx")

    bpy.ops.wm.open_mainfile(filepath=BASE_BLEND_PATH)
    arm_obj = bpy.data.objects[ARMATURE_NAME]
    # Remove any animation data/NLA from base .blend so variant .blend opens cleanly in neutral rest pose
    if arm_obj.animation_data is not None:
        arm_obj.animation_data_clear()
    for act in list(bpy.data.actions):
        bpy.data.actions.remove(act, do_unlink=True)
    for txt_name in ("remanencia_animations_0745b_ref.txt",):
        if txt_name in bpy.data.texts:
            bpy.data.texts.remove(bpy.data.texts[txt_name])

    for b in arm_obj.pose.bones:
        b.location = (0.0, 0.0, 0.0)
        b.rotation_mode = "XYZ"
        b.rotation_euler = (0.0, 0.0, 0.0)
        b.scale = (1.0, 1.0, 1.0)
    if "CTRL_Root" in arm_obj.pose.bones:
        for prop in ("ik_fk_FL", "ik_fk_FR", "ik_fk_HL", "ik_fk_HR"):
            arm_obj.pose.bones["CTRL_Root"][prop] = 1.0
    bpy.context.view_layer.update()

    prod_meshes = [
        o for o in bpy.data.objects
        if o.type == "MESH" and o.name.startswith("Remanencia_BaseCreature_") and "High" not in o.name
    ]
    prod_meshes.sort(key=lambda o: o.name)
    assert len(prod_meshes) == 9, f"Expected 9 production meshes, found {len(prod_meshes)}"

    body_obj = bpy.data.objects[BODY_MESH_NAME]
    apply_variant_body_sculpt(arm_obj, body_obj, is_male=is_male, gain=gain)
    vol_cm3 = measure_body_volume_cm3(body_obj)
    dims = verify_variant_invariants(arm_obj, prod_meshes, base_bone_mats, base_mesh_counts)

    # Save native editable variant .blend in Z-up with full 104 deform bones + 129 controls intact
    bpy.ops.wm.save_as_mainfile(filepath=blend_out)

    # Export clean Y-up FBX matching canonical Remanencia_BaseCreature_Prototype.fbx hierarchy & settings
    for pb in arm_obj.pose.bones:
        for con in list(pb.constraints):
            pb.constraints.remove(con)
        pb.location = (0.0, 0.0, 0.0)
        pb.rotation_euler = (0.0, 0.0, 0.0)
        pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        pb.scale = (1.0, 1.0, 1.0)

    m_to_fbx = Matrix.Rotation(math.radians(-90.0), 4, "X")
    arm_obj.data.transform(m_to_fbx)
    for obj in prod_meshes:
        obj.data.transform(m_to_fbx)
        obj.data.update()
    bpy.context.view_layer.update()

    bpy.context.view_layer.objects.active = arm_obj
    if arm_obj.mode != "OBJECT":
        bpy.ops.object.mode_set(mode="OBJECT")
    for o in bpy.data.objects:
        o.select_set(False)
    arm_obj.select_set(True)
    for obj in prod_meshes:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj

    os.makedirs(os.path.dirname(fbx_out), exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=fbx_out,
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="Z",
        axis_up="Y",
        use_space_transform=False,
        bake_space_transform=False,
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        use_tspace=True,
        use_armature_deform_only=True,
        add_leaf_bones=False,
        bake_anim=False,
        path_mode="AUTO",
    )

    return variant_name, dims, vol_cm3, blend_out, fbx_out


def main():
    if not os.path.isfile(BASE_BLEND_PATH):
        raise FileNotFoundError(f"Canonical base .blend not found at '{BASE_BLEND_PATH}'.")

    # Gather canonical baseline stats read-only first
    bpy.ops.wm.open_mainfile(filepath=BASE_BLEND_PATH)
    arm0 = bpy.data.objects[ARMATURE_NAME]
    base_bone_mats = {b.name: b.matrix_local.copy() for b in arm0.data.bones if b.use_deform}
    prod0 = [
        o for o in bpy.data.objects
        if o.type == "MESH" and o.name.startswith("Remanencia_BaseCreature_") and "High" not in o.name
    ]
    base_mesh_counts = {o.name: (len(o.data.vertices), len(o.data.polygons)) for o in prod0}
    base_vol_cm3 = measure_body_volume_cm3(bpy.data.objects[BODY_MESH_NAME])
    base_dims = verify_variant_invariants(arm0, prod0, base_bone_mats, base_mesh_counts)

    # Calibrated gain (~0.56) places (Male - Female) / Female cleanly inside the 8-12% anatomical target (~10%)
    gain = 0.58
    m_name, m_dims, m_vol, m_blend, m_fbx = build_one_variant(True, gain, base_bone_mats, base_mesh_counts)
    f_name, f_dims, f_vol, f_blend, f_fbx = build_one_variant(False, gain, base_bone_mats, base_mesh_counts)

    vol_diff_pct = (m_vol - f_vol) / f_vol * 100.0
    assert m_vol > base_vol_cm3 > f_vol, f"Expected Male > Base > Female volume: {m_vol:.1f}, {base_vol_cm3:.1f}, {f_vol:.1f}"
    assert 8.0 <= vol_diff_pct <= 12.0, f"Male vs Female volume delta {vol_diff_pct:.2f}% outside target 8.0-12.0%!"

    print("=== REMANENCIA 07.46A CREATURE VARIANTS REPORT ===")
    print(f"BASE   dims=(w={base_dims[0]:.4f}, l={base_dims[1]:.4f}, h={base_dims[2]:.4f}) m | body_vol={base_vol_cm3:.2f} cm3")
    print(f"MALE   dims=(w={m_dims[0]:.4f}, l={m_dims[1]:.4f}, h={m_dims[2]:.4f}) m | body_vol={m_vol:.2f} cm3 | {m_blend} | {m_fbx}")
    print(f"FEMALE dims=(w={f_dims[0]:.4f}, l={f_dims[1]:.4f}, h={f_dims[2]:.4f}) m | body_vol={f_vol:.2f} cm3 | {f_blend} | {f_fbx}")
    print(f"MALE_VS_FEMALE_VOLUME_DELTA=+{vol_diff_pct:.2f}% (target 8-12%)")
    print("VARIANT_BUILD_AND_INVARIANT_CHECKS_PASSED")


if __name__ == "__main__":
    main()
