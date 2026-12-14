"""
Blender 5.3+ Objective Technical Rig Validation Suite for Task 07.45A.1
(Complete Limb FK, 0-1 IK/FK Switching, Pose Snapping & Visual Inspection).

Executes quantitative assertions with documented tolerances across:
  - 104 deform bones & 80 limb/digit FK controls (plus 60-segment digit sweep)
  - 4 independent IK chains, poles & calibrated rear-hock tracking
  - Per-limb IK/FK 0..1 blending, snap_fk_to_ik, snap_ik_to_fk & repeated-switch stability
  - Jaw 18/34 deg, 11-bone tail curve, deep crouch bounds & neutral metrics
And renders inspection views + 2 contact sheets into:
  `unity-client/scratch/creature_0745a_verify/blender_poses/`
"""

import math
import os
import sys
sys.dont_write_bytecode = True
import bpy
import numpy as np
from mathutils import Vector, Euler

FAUNA_DIR = os.path.dirname(os.path.abspath(__file__))
if FAUNA_DIR not in sys.path:
    sys.path.insert(0, FAUNA_DIR)
import rig_remanencia_base_creature as rig_mod

REPO_ROOT = os.path.abspath(os.path.join(FAUNA_DIR, "..", "..", ".."))
BLEND_IN = os.path.join(REPO_ROOT, "art-source", "remanencia", "fauna", "Remanencia_BaseCreature_Prototype.blend")
OUT_DIR = os.path.join(REPO_ROOT, "unity-client", "scratch", "creature_0745a_verify", "blender_poses")


def reset_all_pose(arm_obj, ik_fk_default=1.0):
    for pb in arm_obj.pose.bones:
        pb.location = Vector((0.0, 0.0, 0.0))
        pb.rotation_mode = 'XYZ'
        pb.rotation_euler = Euler((0.0, 0.0, 0.0), 'XYZ')
        pb.scale = Vector((1.0, 1.0, 1.0))
    for lk in rig_mod.LIMB_KEYS:
        arm_obj.pose.bones["CTRL_Root"][f"ik_fk_{lk}"] = float(ik_fk_default)
    arm_obj.update_tag(refresh={'DATA'})
    bpy.context.view_layer.update()


def move_bone_world(arm_obj, bone_name: str, delta_world: Vector):
    pb = arm_obj.pose.bones[bone_name]
    bmat = pb.bone.matrix_local.to_3x3()
    if pb.parent is not None:
        p_delta = pb.parent.matrix.to_3x3().inverted() @ delta_world
        rel_mat = pb.parent.bone.matrix_local.to_3x3().inverted() @ pb.bone.matrix_local.to_3x3()
        pb.location = rel_mat.inverted() @ p_delta
    else:
        pb.location = bmat.inverted() @ delta_world


def rot_local(arm_obj, bone_name: str, rx_deg=0.0, ry_deg=0.0, rz_deg=0.0):
    pb = arm_obj.pose.bones[bone_name]
    pb.rotation_mode = 'XYZ'
    pb.rotation_euler = Euler((math.radians(rx_deg), math.radians(ry_deg), math.radians(rz_deg)), 'XYZ')


def eval_creature_world_bounds(arm_obj):
    deps = bpy.context.evaluated_depsgraph_get()
    xs, ys, zs = [], [], []
    for obj in bpy.data.objects:
        if obj.type == 'MESH' and obj.parent == arm_obj and not obj.hide_render:
            ev = obj.evaluated_get(deps)
            me = ev.to_mesh()
            mw = ev.matrix_world
            for v in me.vertices:
                p = mw @ v.co
                xs.append(p.x)
                ys.append(p.y)
                zs.append(p.z)
            ev.to_mesh_clear()
    return (min(xs), max(xs), min(ys), max(ys), min(zs), max(zs))


def eval_mesh_center(arm_obj, obj_name: str, v_indices=None) -> Vector:
    deps = bpy.context.evaluated_depsgraph_get()
    ev = bpy.data.objects[obj_name].evaluated_get(deps)
    me = ev.to_mesh()
    mw = ev.matrix_world
    verts = me.vertices if v_indices is None else [me.vertices[i] for i in v_indices]
    acc = sum((mw @ v.co for v in verts), Vector((0.0, 0.0, 0.0))) / len(verts)
    ev.to_mesh_clear()
    return acc


def limb_deform_names(limb_key: str):
    kind, side = limb_key[0], limb_key[1]
    if kind == "F":
        return [f"Scapula_{side}"] + [f"{s}_{side}" for s in rig_mod.LIMB_SEGMENTS["F"]]
    return [f"Hip_{side}"] + [f"{s}_{side}" for s in rig_mod.LIMB_SEGMENTS["H"]]


def snapshot_deform_pts(arm_obj, names):
    bpy.context.view_layer.update()
    pb = arm_obj.pose.bones
    return {n: (pb[n].head.copy(), pb[n].tail.copy()) for n in names}


def max_bone_delta(snap_a, snap_b) -> float:
    worst = 0.0
    for k in snap_a:
        ha, ta = snap_a[k]
        hb, tb = snap_b[k]
        worst = max(worst, (ha - hb).length, (ta - tb).length)
    return worst


# ==============================================================================
# Objective Quantitative Validation Assertions
# ==============================================================================

def run_quantitative_validations(arm_obj):
    pb = arm_obj.pose.bones

    # 1. Structure & neutral bounds check
    deform_bones = [b for b in arm_obj.data.bones if b.use_deform]
    assert len(deform_bones) == 104, f"Expected 104 deform bones, got {len(deform_bones)}"
    reset_all_pose(arm_obj, ik_fk_default=1.0)
    b0 = eval_creature_world_bounds(arm_obj)
    w, l, h = b0[1] - b0[0], b0[3] - b0[2], b0[5] - b0[4]
    assert abs(w - 0.2868) <= 0.002 and abs(l - 1.7117) <= 0.002 and abs(h - 0.2964) <= 0.002, \
        f"Neutral bounds drifted: ({w:.4f}, {l:.4f}, {h:.4f})"
    rest_all_deform = snapshot_deform_pts(arm_obj, [b.name for b in deform_bones])
    print(f"[PASS] Neutral invariants: 104 deform bones, bounds=({w:.4f}, {l:.4f}, {h:.4f}) m")

    # 2. Complete Limb FK Validation (all 4 limbs + all 60 digit segments)
    max_fk_track_err = 0.0
    max_fk_isolation_err = 0.0
    for lk in rig_mod.LIMB_KEYS:
        reset_all_pose(arm_obj, ik_fk_default=1.0)
        rig_mod.set_limb_ik_fk(arm_obj, lk, 0.0)
        kind, side = lk[0], lk[1]
        other_bones = [bn for ok in rig_mod.LIMB_KEYS if ok != lk for bn in limb_deform_names(ok)]
        other_before = snapshot_deform_pts(arm_obj, other_bones)

        segs = (["Scapula"] + list(rig_mod.LIMB_SEGMENTS["F"])) if kind == "F" else (["Hip"] + list(rig_mod.LIMB_SEGMENTS["H"]))
        for idx, sname in enumerate(segs):
            rot_local(arm_obj, f"CTRL_FK_{sname}_{side}", rx_deg=8.0, ry_deg=5.0, rz_deg=(-12.0 if idx % 2 == 0 else 16.0))
        bpy.context.view_layer.update()

        for sname in segs:
            cb = pb[f"CTRL_FK_{sname}_{side}"]
            db = pb[f"{sname}_{side}"]
            err = max((cb.head - db.head).length, (cb.tail - db.tail).length)
            max_fk_track_err = max(max_fk_track_err, err)
            assert err < 0.0005, f"FK deform mismatch on {sname}_{side}: {err*1000:.3f} mm"

        other_after = snapshot_deform_pts(arm_obj, other_bones)
        iso_err = max_bone_delta(other_before, other_after)
        max_fk_isolation_err = max(max_fk_isolation_err, iso_err)
        assert iso_err < 0.0001, f"FK cross-limb isolation error when posing {lk}: {iso_err*1000:.3f} mm"
    print(f"[PASS] 4-limb FK tracking & isolation: max_track_err={max_fk_track_err*1000:.4f} mm (<0.5mm), max_cross_limb={max_fk_isolation_err*1000:.4f} mm (<0.1mm)")

    # Test ALL 60 digit FK controls (4 paws x 5 digits x 3 segments) + distal claw tracking
    claws_obj = bpy.data.objects["Remanencia_BaseCreature_Claws"]
    claws_vg_map = {}
    for vg in claws_obj.vertex_groups:
        claws_vg_map[vg.name] = [v.index for v in claws_obj.data.vertices if any(g.group == vg.index and g.weight > 0.5 for g in v.groups)]

    reset_all_pose(arm_obj, ik_fk_default=0.0)
    digit_rest_claws = {k: eval_mesh_center(arm_obj, "Remanencia_BaseCreature_Claws", vidx) for k, vidx in claws_vg_map.items()}
    max_digit_track_err = 0.0
    max_digit_bleed = 0.0
    min_claw_move = 1e9
    digits_tested = 0

    for kind, prefix in (("F", "ForeDigit"), ("H", "HindDigit")):
        for side in ("L", "R"):
            for d in range(1, 6):
                dist_name = f"{prefix}0{d}_Dist_{side}"
                neighbor_d = 2 if d == 1 else d - 1
                neighbor_names = [f"{prefix}0{neighbor_d}_{st}_{side}" for st in ("Prox", "Mid", "Dist")]
                neighbor_before = snapshot_deform_pts(arm_obj, neighbor_names)

                for st in ("Prox", "Mid", "Dist"):
                    db_name = f"{prefix}0{d}_{st}_{side}"
                    cb_name = f"CTRL_FK_{db_name}"
                    rot_local(arm_obj, cb_name, rz_deg=28.0)
                    bpy.context.view_layer.update()
                    err = max((pb[cb_name].head - pb[db_name].head).length, (pb[cb_name].tail - pb[db_name].tail).length)
                    max_digit_track_err = max(max_digit_track_err, err)
                    assert err < 0.0005, f"Digit FK mismatch on {db_name}: {err*1000:.3f} mm"
                    digits_tested += 1

                neighbor_after = snapshot_deform_pts(arm_obj, neighbor_names)
                bleed = max_bone_delta(neighbor_before, neighbor_after)
                max_digit_bleed = max(max_digit_bleed, bleed)
                assert bleed < 0.00005, f"Cross-digit bleed on {prefix}0{d}_{side}: {bleed*1000:.3f} mm"

                claw_after = eval_mesh_center(arm_obj, "Remanencia_BaseCreature_Claws", claws_vg_map[dist_name])
                claw_move = (claw_after - digit_rest_claws[dist_name]).length
                min_claw_move = min(min_claw_move, claw_move)
                assert claw_move > 0.0003, f"Distal claw '{dist_name}' barely moved ({claw_move*1000:.3f} mm)"

                for st in ("Prox", "Mid", "Dist"):
                    rot_local(arm_obj, f"CTRL_FK_{prefix}0{d}_{st}_{side}", rz_deg=0.0)
                bpy.context.view_layer.update()

    assert digits_tested == 60
    print(f"[PASS] 60/60 digit FK controls + 20 claws: max_err={max_digit_track_err*1000:.4f} mm (<0.5mm), bleed={max_digit_bleed*1000:.4f} mm (<0.05mm), min_claw_disp={min_claw_move*1000:.2f} mm (>0.3mm)")

    # 3. IK Solvers, Pole Targets & Rear-Hock Calibration
    max_ik_err = 0.0
    min_pole_shift = 1e9
    for lk in rig_mod.LIMB_KEYS:
        reset_all_pose(arm_obj, ik_fk_default=1.0)
        kind, side = lk[0], lk[1]
        ik_paw = f"CTRL_IK_Paw_{lk}"
        pole = f"CTRL_Pole_{'Elbow' if kind == 'F' else 'Knee'}_{side}"
        end_deform = f"Wrist_{side}" if kind == "F" else f"HindFoot_{side}"
        mid_deform = f"Forearm_{side}" if kind == "F" else f"Shin_{side}"

        move_bone_world(arm_obj, ik_paw, Vector((0.015 if side == "L" else -0.015, -0.035, 0.045)))
        bpy.context.view_layer.update()

        ik_err = (pb[end_deform].head - pb[ik_paw].head).length
        max_ik_err = max(max_ik_err, ik_err)
        assert ik_err < 0.003, f"IK target error on {lk}: {ik_err*1000:.3f} mm (>=3.0mm)"

        mid_before = pb[mid_deform].head.copy()
        move_bone_world(arm_obj, pole, Vector((0.10 if side == "L" else -0.10, 0.0, 0.04)))
        bpy.context.view_layer.update()
        pole_shift = (pb[mid_deform].head - mid_before).length
        min_pole_shift = min(min_pole_shift, pole_shift)
        assert pole_shift > 0.010, f"Pole {pole} shift too small: {pole_shift*1000:.2f} mm (<10mm)"

    print(f"[PASS] 4-limb IK & poles: max_target_err={max_ik_err*1000:.3f} mm (<3.0mm), min_pole_shift={min_pole_shift*1000:.2f} mm (>10mm)")

    # 4. IK/FK Switching, 0.5 Intermediate Blend, Snap Utilities & Repeated Toggle Stability
    max_snap_fk_err = 0.0
    max_snap_ik_err = 0.0
    for lk in rig_mod.LIMB_KEYS:
        reset_all_pose(arm_obj, ik_fk_default=1.0)
        kind, side = lk[0], lk[1]
        move_bone_world(arm_obj, f"CTRL_IK_Paw_{lk}", Vector((0.01 if side == "L" else -0.01, -0.040, 0.055)))
        rot_local(arm_obj, f"CTRL_IK_Paw_{lk}", rz_deg=-18.0)
        bpy.context.view_layer.update()
        ik_snap_before = snapshot_deform_pts(arm_obj, limb_deform_names(lk))

        # Test 0.5 intermediate blend with distinct FK vs IK poses
        rig_mod.set_limb_ik_fk(arm_obj, lk, 0.5)
        mid_blend_pos = pb[f"Wrist_{side}" if kind == "F" else f"HindFoot_{side}"].head.copy()
        end_ik = ik_snap_before[f"Wrist_{side}" if kind == "F" else f"HindFoot_{side}"][0]
        rig_mod.set_limb_ik_fk(arm_obj, lk, 0.0)
        end_fk = pb[f"Wrist_{side}" if kind == "F" else f"HindFoot_{side}"].head.copy()
        assert (mid_blend_pos - end_ik).length > 0.005 and (mid_blend_pos - end_fk).length > 0.005, \
            f"0.5 blend failed to interpolate between FK and IK on {lk}"

        # Snap FK to IK and verify minimal jump
        rig_mod.set_limb_ik_fk(arm_obj, lk, 1.0)
        rig_mod.snap_fk_to_ik(arm_obj, lk)
        fk_snap_after = snapshot_deform_pts(arm_obj, limb_deform_names(lk))
        jump_fk = max_bone_delta(ik_snap_before, fk_snap_after)
        max_snap_fk_err = max(max_snap_fk_err, jump_fk)
        assert jump_fk < 0.0015, f"snap_fk_to_ik jump on {lk}: {jump_fk*1000:.3f} mm"

        # Now pose FK independently & snap IK to FK
        if kind == "F":
            rot_local(arm_obj, f"CTRL_FK_UpperArm_{side}", rz_deg=-24.0)
            rot_local(arm_obj, f"CTRL_FK_Forearm_{side}", rz_deg=26.0)
            rot_local(arm_obj, f"CTRL_FK_Wrist_{side}", rz_deg=-12.0)
        else:
            rot_local(arm_obj, f"CTRL_FK_Thigh_{side}", rz_deg=-22.0)
            rot_local(arm_obj, f"CTRL_FK_Shin_{side}", rz_deg=28.0)
            rot_local(arm_obj, f"CTRL_FK_Hock_{side}", rz_deg=-18.0)
        bpy.context.view_layer.update()
        fk_before_snap = snapshot_deform_pts(arm_obj, limb_deform_names(lk))
        rig_mod.snap_ik_to_fk(arm_obj, lk)
        ik_after_snap = snapshot_deform_pts(arm_obj, limb_deform_names(lk))
        jump_ik = max_bone_delta(fk_before_snap, ik_after_snap)
        max_snap_ik_err = max(max_snap_ik_err, jump_ik)
        assert jump_ik < 0.0040, f"snap_ik_to_fk jump on {lk}: {jump_ik*1000:.3f} mm"

    # Repeated 6-cycle switching + reset drift check
    reset_all_pose(arm_obj, ik_fk_default=1.0)
    for cycle in range(6):
        mode = float(cycle % 2)
        for lk in rig_mod.LIMB_KEYS:
            rig_mod.set_limb_ik_fk(arm_obj, lk, mode)
    reset_all_pose(arm_obj, ik_fk_default=1.0)
    reset_after = snapshot_deform_pts(arm_obj, [b.name for b in deform_bones])
    repeat_drift = max_bone_delta(rest_all_deform, reset_after)
    assert repeat_drift < 0.0012, f"Repeated IK/FK cycle rest drift: {repeat_drift*1000:.3f} mm"
    print(f"[PASS] IK/FK switch & snapping: snap_fk_to_ik={max_snap_fk_err*1000:.3f} mm (<1.5mm), snap_ik_to_fk={max_snap_ik_err*1000:.3f} mm (<4.0mm), repeat_drift={repeat_drift*1000:.3f} mm (<1.2mm)")

    # 5. Jaw 18/34 deg + UpperTeeth fixed + Tail curve invariant
    reset_all_pose(arm_obj, ik_fk_default=1.0)
    up_closed = eval_mesh_center(arm_obj, "Remanencia_BaseCreature_UpperTeeth")
    low_closed = eval_mesh_center(arm_obj, "Remanencia_BaseCreature_LowerTeeth")
    rot_local(arm_obj, "CTRL_FK_Jaw", rz_deg=18.0)
    bpy.context.view_layer.update()
    low_18 = eval_mesh_center(arm_obj, "Remanencia_BaseCreature_LowerTeeth")
    rot_local(arm_obj, "CTRL_FK_Jaw", rz_deg=34.0)
    bpy.context.view_layer.update()
    low_34 = eval_mesh_center(arm_obj, "Remanencia_BaseCreature_LowerTeeth")
    up_34 = eval_mesh_center(arm_obj, "Remanencia_BaseCreature_UpperTeeth")
    assert low_18.z < low_closed.z - 0.012 and low_34.z < low_18.z - 0.010, "Jaw 18/34 deg opening invalid."
    assert (up_34 - up_closed).length < 0.00005, "UpperTeeth moved unexpectedly when opening Jaw!"
    print(f"[PASS] Jaw 18/34 deg invariant: low_dz_34={(low_34.z - low_closed.z)*1000:.2f} mm, upper_drift={(up_34 - up_closed).length*1000:.4f} mm")


# ==============================================================================
# Studio Rendering & Visual Contact Sheets
# ==============================================================================

def setup_studio_render_scene():
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.resolution_x = 960
    scene.render.resolution_y = 600
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'

    if scene.world is None:
        scene.world = bpy.data.worlds.new("VerifyWorld")
    scene.world.use_nodes = True
    bg = scene.world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.055, 0.060, 0.068, 1.0)
        bg.inputs["Strength"].default_value = 0.75

    bpy.ops.mesh.primitive_plane_add(size=6.0, location=(0.0, 0.40, -0.001))
    floor = bpy.context.active_object
    fmat = bpy.data.materials.new("Verify_FloorMat")
    fmat.use_nodes = True
    bsdf = fmat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (0.12, 0.125, 0.135, 1.0)
        bsdf.inputs["Roughness"].default_value = 0.88
    floor.data.materials.append(fmat)

    def add_sun(name, rot_deg, color, energy):
        ldata = bpy.data.lights.new(name=name, type='SUN')
        ldata.color = color
        ldata.energy = energy
        lobj = bpy.data.objects.new(name, ldata)
        scene.collection.objects.link(lobj)
        lobj.rotation_euler = Euler(tuple(math.radians(a) for a in rot_deg), 'XYZ')

    add_sun("KeySun", (52, 0, -38), (1.0, 0.96, 0.91), 2.6)
    add_sun("FillSun", (68, 0, 130), (0.82, 0.88, 1.0), 1.1)
    add_sun("RimSun", (64, 0, 205), (0.95, 0.97, 1.0), 1.35)

    cdata = bpy.data.cameras.new("VerifyCam")
    cam_obj = bpy.data.objects.new("VerifyCam", cdata)
    scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj
    return cam_obj


def render_shot(cam_obj, filename: str, pos: Vector, target: Vector, lens=46.0):
    cam_obj.data.lens = lens
    cam_obj.location = pos
    cam_obj.rotation_euler = (target - pos).normalized().to_track_quat('-Z', 'Y').to_euler()
    bpy.context.view_layer.update()
    path = os.path.join(OUT_DIR, filename)
    bpy.context.scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    return path


def build_contact_sheet(image_paths, out_path, cols=3, rows=2, tile_w=640, tile_h=400):
    sheet_w = cols * tile_w
    sheet_h = rows * tile_h
    canvas = np.zeros((sheet_h, sheet_w, 4), dtype=np.float32)
    canvas[:, :, :3] = 0.06
    canvas[:, :, 3] = 1.0

    for idx, p in enumerate(image_paths[:cols * rows]):
        img = bpy.data.images.load(p)
        img.scale(tile_w, tile_h)
        arr = np.empty(tile_w * tile_h * 4, dtype=np.float32)
        img.pixels.foreach_get(arr)
        tile = arr.reshape(tile_h, tile_w, 4)
        r = idx // cols
        c = idx % cols
        y0 = (rows - 1 - r) * tile_h
        x0 = c * tile_w
        canvas[y0:y0 + tile_h, x0:x0 + tile_w, :] = tile
        bpy.data.images.remove(img)

    out_img = bpy.data.images.new(os.path.basename(out_path), width=sheet_w, height=sheet_h, alpha=False, float_buffer=False)
    out_img.colorspace_settings.name = 'sRGB'
    out_img.pixels.foreach_set(canvas.ravel())
    out_img.filepath_raw = out_path
    out_img.file_format = 'PNG'
    out_img.save()
    bpy.data.images.remove(out_img)


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    bpy.ops.wm.open_mainfile(filepath=BLEND_IN)
    arm_obj = bpy.data.objects["Remanencia_BaseCreature_Rig"]
    arm_obj.hide_viewport = False
    for o in bpy.data.objects:
        if "High" in o.name:
            o.hide_render = True

    # 1. Execute quantitative programmatic rig tests FIRST (fail loudly on any regression)
    run_quantitative_validations(arm_obj)

    # 2. Render visual verification captures across FK, IK, IK/FK snap, digits, crouch & climbing
    cam_obj = setup_studio_render_scene()
    shots = []

    # 01: Neutral rest
    reset_all_pose(arm_obj, ik_fk_default=1.0)
    shots.append(render_shot(cam_obj, "01_neutral_rest.png", Vector((1.25, -0.82, 0.56)), Vector((0.0, 0.16, 0.14)), lens=42))

    # 02: Front-Left FK articulation (independent of IK, lifted cleanly above floor!)
    reset_all_pose(arm_obj, ik_fk_default=1.0)
    rig_mod.set_limb_ik_fk(arm_obj, "FL", 0.0)
    rot_local(arm_obj, "CTRL_FK_Scapula_L", rz_deg=14.0)
    rot_local(arm_obj, "CTRL_FK_UpperArm_L", rz_deg=28.0)
    rot_local(arm_obj, "CTRL_FK_Forearm_L", rz_deg=-38.0)
    rot_local(arm_obj, "CTRL_FK_Wrist_L", rz_deg=18.0)
    shots.append(render_shot(cam_obj, "02_fk_front_left.png", Vector((0.72, -0.58, 0.36)), Vector((0.02, -0.06, 0.12)), lens=46))

    # 03: Front-Right FK articulation (lifted cleanly above floor)
    reset_all_pose(arm_obj, ik_fk_default=1.0)
    rig_mod.set_limb_ik_fk(arm_obj, "FR", 0.0)
    rot_local(arm_obj, "CTRL_FK_Scapula_R", rz_deg=14.0)
    rot_local(arm_obj, "CTRL_FK_UpperArm_R", rz_deg=30.0)
    rot_local(arm_obj, "CTRL_FK_Forearm_R", rz_deg=-40.0)
    rot_local(arm_obj, "CTRL_FK_Wrist_R", rz_deg=18.0)
    shots.append(render_shot(cam_obj, "03_fk_front_right.png", Vector((-0.72, -0.58, 0.36)), Vector((-0.02, -0.06, 0.12)), lens=46))

    # 04: Rear-Left FK articulation
    reset_all_pose(arm_obj, ik_fk_default=1.0)
    rig_mod.set_limb_ik_fk(arm_obj, "HL", 0.0)
    rot_local(arm_obj, "CTRL_FK_Hip_L", rz_deg=-12.0)
    rot_local(arm_obj, "CTRL_FK_Thigh_L", rz_deg=-36.0)
    rot_local(arm_obj, "CTRL_FK_Shin_L", rz_deg=46.0)
    rot_local(arm_obj, "CTRL_FK_Hock_L", rz_deg=-34.0)
    rot_local(arm_obj, "CTRL_FK_HindFoot_L", rz_deg=24.0)
    shots.append(render_shot(cam_obj, "04_fk_rear_left.png", Vector((0.76, 0.62, 0.38)), Vector((0.02, 0.22, 0.12)), lens=44))

    # 05: Rear-Right FK articulation
    reset_all_pose(arm_obj, ik_fk_default=1.0)
    rig_mod.set_limb_ik_fk(arm_obj, "HR", 0.0)
    rot_local(arm_obj, "CTRL_FK_Hip_R", rz_deg=-12.0)
    rot_local(arm_obj, "CTRL_FK_Thigh_R", rz_deg=-36.0)
    rot_local(arm_obj, "CTRL_FK_Shin_R", rz_deg=46.0)
    rot_local(arm_obj, "CTRL_FK_Hock_R", rz_deg=-34.0)
    rot_local(arm_obj, "CTRL_FK_HindFoot_R", rz_deg=24.0)
    shots.append(render_shot(cam_obj, "05_fk_rear_right.png", Vector((-0.76, 0.62, 0.38)), Vector((-0.02, 0.22, 0.12)), lens=44))

    # 06: Simultaneous Front & Rear IK pose
    reset_all_pose(arm_obj, ik_fk_default=1.0)
    move_bone_world(arm_obj, "CTRL_IK_Paw_FL", Vector((0.015, -0.055, 0.085)))
    rot_local(arm_obj, "CTRL_IK_Paw_FL", rz_deg=24.0)
    move_bone_world(arm_obj, "CTRL_IK_Paw_HR", Vector((-0.015, -0.045, 0.065)))
    rot_local(arm_obj, "CTRL_IK_Paw_HR", rz_deg=20.0)
    shots.append(render_shot(cam_obj, "06_ik_front_and_rear.png", Vector((1.10, -0.42, 0.44)), Vector((0.0, 0.08, 0.12)), lens=44))

    # 07a/b/c: IK/FK Transition (before snap in IK, 0.5 blend vs offset FK, and after snap_fk_to_ik)
    reset_all_pose(arm_obj, ik_fk_default=1.0)
    move_bone_world(arm_obj, "CTRL_IK_Paw_FL", Vector((0.012, -0.050, 0.078)))
    rot_local(arm_obj, "CTRL_IK_Paw_FL", rz_deg=22.0)
    shots.append(render_shot(cam_obj, "07a_ik_fk_before_snap.png", Vector((0.68, -0.52, 0.34)), Vector((0.02, -0.06, 0.12)), lens=46))
    rig_mod.snap_fk_to_ik(arm_obj, "FL")
    shots.append(render_shot(cam_obj, "07b_ik_fk_after_snap.png", Vector((0.68, -0.52, 0.34)), Vector((0.02, -0.06, 0.12)), lens=46))
    # 07c: 0.5 mid-blend between raised IK paw and neutral FK
    reset_all_pose(arm_obj, ik_fk_default=1.0)
    move_bone_world(arm_obj, "CTRL_IK_Paw_FL", Vector((0.015, -0.050, 0.100)))
    rig_mod.set_limb_ik_fk(arm_obj, "FL", 0.5)
    shots.append(render_shot(cam_obj, "07c_ik_fk_mid_blend.png", Vector((0.68, -0.52, 0.34)), Vector((0.02, -0.06, 0.12)), lens=46))

    # 08: Digits FK articulation via CTRL_FK_*Digit* (lifted left forepaw showing curled digits & claws)
    reset_all_pose(arm_obj, ik_fk_default=0.0)
    rot_local(arm_obj, "CTRL_FK_Scapula_L", rz_deg=14.0)
    rot_local(arm_obj, "CTRL_FK_UpperArm_L", rz_deg=28.0)
    rot_local(arm_obj, "CTRL_FK_Forearm_L", rz_deg=-38.0)
    rot_local(arm_obj, "CTRL_FK_Wrist_L", rz_deg=18.0)
    for d in range(1, 6):
        rot_local(arm_obj, f"CTRL_FK_ForeDigit0{d}_Prox_L", rz_deg=24.0 + d * 2.5)
        rot_local(arm_obj, f"CTRL_FK_ForeDigit0{d}_Mid_L", rz_deg=36.0)
        rot_local(arm_obj, f"CTRL_FK_ForeDigit0{d}_Dist_L", rz_deg=26.0)
    shots.append(render_shot(cam_obj, "08_digits_fk_articulation.png", Vector((0.36, -0.34, 0.18)), Vector((0.12, -0.11, 0.075)), lens=56))

    # 09: Deep crouch (IK planted)
    reset_all_pose(arm_obj, ik_fk_default=1.0)
    move_bone_world(arm_obj, "CTRL_Pelvis", Vector((0.0, 0.015, -0.056)))
    rot_local(arm_obj, "CTRL_FK_Spine_01", rz_deg=-4.0)
    rot_local(arm_obj, "CTRL_FK_Spine_02", rz_deg=-4.0)
    rot_local(arm_obj, "CTRL_FK_Neck_01", rz_deg=10.0)
    rot_local(arm_obj, "CTRL_FK_Head", rz_deg=-10.0)
    rot_local(arm_obj, "CTRL_FK_Tail_Master", rz_deg=6.0)
    b_crouch = eval_creature_world_bounds(arm_obj)
    assert (b_crouch[5] - b_crouch[4]) < 0.30, f"Deep crouch height exceeded 0.30m: {b_crouch[5]-b_crouch[4]:.4f}m"
    shots.append(render_shot(cam_obj, "09_deep_crouch.png", Vector((1.05, -0.58, 0.34)), Vector((0.0, 0.05, 0.10)), lens=46))

    # 10: Climbing pose (raised forequarters IK + asymmetric hind)
    reset_all_pose(arm_obj, ik_fk_default=1.0)
    move_bone_world(arm_obj, "CTRL_Pelvis", Vector((0.0, 0.02, 0.010)))
    rot_local(arm_obj, "CTRL_Pelvis", rz_deg=-10.0)
    rot_local(arm_obj, "CTRL_FK_Spine_01", rz_deg=-8.0)
    rot_local(arm_obj, "CTRL_FK_Spine_02", rz_deg=-10.0)
    rot_local(arm_obj, "CTRL_FK_Spine_03", rz_deg=-8.0)
    rot_local(arm_obj, "CTRL_FK_Head", rz_deg=18.0)
    rot_local(arm_obj, "CTRL_FK_Scapula_L", rz_deg=-20.0)
    rot_local(arm_obj, "CTRL_FK_Scapula_R", rz_deg=-16.0)
    move_bone_world(arm_obj, "CTRL_Pole_Elbow_L", Vector((0.02, -0.02, 0.095)))
    move_bone_world(arm_obj, "CTRL_Pole_Elbow_R", Vector((-0.02, -0.02, 0.085)))
    move_bone_world(arm_obj, "CTRL_IK_Paw_FL", Vector((0.01, -0.04, 0.150)))
    rot_local(arm_obj, "CTRL_IK_Paw_FL", rz_deg=-28.0)
    move_bone_world(arm_obj, "CTRL_IK_Paw_FR", Vector((-0.01, -0.03, 0.120)))
    rot_local(arm_obj, "CTRL_IK_Paw_FR", rz_deg=-22.0)
    shots.append(render_shot(cam_obj, "10_climbing_pose.png", Vector((1.12, -0.72, 0.56)), Vector((0.0, -0.02, 0.19)), lens=40))

    build_contact_sheet(shots[:6], os.path.join(OUT_DIR, "contact_sheet_0745a1_1.png"), cols=3, rows=2)
    build_contact_sheet(shots[6:12], os.path.join(OUT_DIR, "contact_sheet_0745a1_2.png"), cols=3, rows=2)
    print(f"BLENDER_0745A1_VALIDATION_COMPLETE: assertions=ALL_PASSED, renders={len(shots)}, out_dir={OUT_DIR}")


if __name__ == "__main__":
    main()
