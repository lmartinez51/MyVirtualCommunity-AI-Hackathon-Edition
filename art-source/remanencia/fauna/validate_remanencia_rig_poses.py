"""
Blender 5.3+ Technical Rig Validation Suite for Implementation 07.45A.

Opens the saved neutral `Remanencia_BaseCreature_Prototype.blend` cleanly, drives the
`CTRL_` IK/FK rig (plus digit flexion) through all 14 required validation poses + clay shading
checks, logs metric deformation bounds (e.g., deep crouch height vs 0.36m female passage),
and renders inspection views + 2 contact sheets into:
  `unity-client/scratch/creature_0745a_verify/blender_poses/`
"""

import math
import os
import bpy
import numpy as np
from mathutils import Vector, Euler, Matrix


REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
BLEND_IN = os.path.join(REPO_ROOT, "art-source", "remanencia", "fauna", "Remanencia_BaseCreature_Prototype.blend")
OUT_DIR = os.path.join(REPO_ROOT, "unity-client", "scratch", "creature_0745a_verify", "blender_poses")


def reset_all_pose(arm_obj):
    for pb in arm_obj.pose.bones:
        pb.location = Vector((0.0, 0.0, 0.0))
        pb.rotation_mode = 'XYZ'
        pb.rotation_euler = Euler((0.0, 0.0, 0.0), 'XYZ')
        pb.scale = Vector((1.0, 1.0, 1.0))
    bpy.context.view_layer.update()


def move_bone_world(arm_obj, bone_name: str, delta_world: Vector):
    """Translates `bone_name` by `delta_world` in armature world space cleanly."""
    pb = arm_obj.pose.bones[bone_name]
    bmat = pb.bone.matrix_local.to_3x3()
    if pb.parent is not None:
        # pb.location is relative to bone's rest orientation in parent pose space
        p_delta = pb.parent.matrix.to_3x3().inverted() @ delta_world
        # Since rest offset is baked into bone_local vs parent_local:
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
    nt = scene.world.node_tree
    bg = nt.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.055, 0.060, 0.068, 1.0)
        bg.inputs["Strength"].default_value = 0.75

    # Clean matte studio ground plane
    bpy.ops.mesh.primitive_plane_add(size=6.0, location=(0.0, 0.40, -0.001))
    floor = bpy.context.active_object
    floor.name = "Verify_Floor"
    fmat = bpy.data.materials.new("Verify_FloorMat")
    fmat.use_nodes = True
    bsdf = fmat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (0.12, 0.125, 0.135, 1.0)
        bsdf.inputs["Roughness"].default_value = 0.88
    floor.data.materials.append(fmat)

    # 3-Point studio directional lights (Key, Fill, Rim)
    def add_sun(name, rot_deg, color, energy):
        ldata = bpy.data.lights.new(name=name, type='SUN')
        ldata.color = color
        ldata.energy = energy
        lobj = bpy.data.objects.new(name, ldata)
        scene.collection.objects.link(lobj)
        lobj.rotation_euler = Euler(tuple(math.radians(a) for a in rot_deg), 'XYZ')
        return lobj

    add_sun("KeySun", (52, 0, -38), (1.0, 0.96, 0.91), 2.6)
    add_sun("FillSun", (68, 0, 130), (0.82, 0.88, 1.0), 1.1)
    add_sun("RimSun", (64, 0, 205), (0.95, 0.97, 1.0), 1.35)

    cdata = bpy.data.cameras.new("VerifyCam")
    cdata.lens = 45.0
    cdata.clip_start = 0.02
    cdata.clip_end = 50.0
    cam_obj = bpy.data.objects.new("VerifyCam", cdata)
    scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj
    return cam_obj


def look_at(cam_obj, pos: Vector, target: Vector, lens=46.0):
    cam_obj.data.lens = lens
    cam_obj.location = pos
    direction = (target - pos).normalized()
    cam_obj.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()


def render_shot(cam_obj, filename: str, pos: Vector, target: Vector, lens=46.0):
    look_at(cam_obj, pos, target, lens)
    bpy.context.view_layer.update()
    path = os.path.join(OUT_DIR, filename)
    bpy.context.scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    return path


def set_clay_override(arm_obj, enable: bool, saved_mats):
    if enable:
        clay = bpy.data.materials.get("Verify_ClayMat")
        if clay is None:
            clay = bpy.data.materials.new("Verify_ClayMat")
            clay.use_nodes = True
            b = clay.node_tree.nodes.get("Principled BSDF")
            if b:
                b.inputs["Base Color"].default_value = (0.58, 0.56, 0.54, 1.0)
                b.inputs["Roughness"].default_value = 0.62
        for obj in bpy.data.objects:
            if obj.type == 'MESH' and obj.parent == arm_obj:
                saved_mats[obj.name] = list(obj.data.materials)
                obj.data.materials.clear()
                obj.data.materials.append(clay)
    else:
        for obj in bpy.data.objects:
            if obj.type == 'MESH' and obj.parent == arm_obj and obj.name in saved_mats:
                obj.data.materials.clear()
                for m in saved_mats[obj.name]:
                    obj.data.materials.append(m)


def build_contact_sheet(image_paths, out_path, cols=4, rows=2, tile_w=480, tile_h=300):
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
        # Note Blender image row 0 is bottom! Keep rows top-down by writing r from top:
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
    cam_obj = setup_studio_render_scene()

    # Keep meshes visible in render, hide HighPoly
    for o in bpy.data.objects:
        if "High" in o.name:
            o.hide_render = True

    rendered = []

    # 1. Neutral quadrupedal rest pose
    reset_all_pose(arm_obj)
    rendered.append(render_shot(cam_obj, "01_neutral_rest.png", Vector((1.25, -0.82, 0.56)), Vector((0.0, 0.16, 0.14)), lens=42))

    # 2. Deep but anatomically plausible crouch (IK paws planted, body lowered, tail held low/horizontal off floor)
    reset_all_pose(arm_obj)
    move_bone_world(arm_obj, "CTRL_Pelvis", Vector((0.0, 0.015, -0.056)))
    rot_local(arm_obj, "CTRL_FK_Spine_01", rz_deg=-4.0)
    rot_local(arm_obj, "CTRL_FK_Spine_02", rz_deg=-4.0)
    rot_local(arm_obj, "CTRL_FK_Spine_03", rz_deg=-2.0)
    rot_local(arm_obj, "CTRL_FK_Neck_01", rz_deg=10.0)
    rot_local(arm_obj, "CTRL_FK_Neck_02", rz_deg=8.0)
    rot_local(arm_obj, "CTRL_FK_Head", rz_deg=-10.0)
    rot_local(arm_obj, "CTRL_FK_Tail_Master", rz_deg=6.0)
    b_crouch = eval_creature_world_bounds(arm_obj)
    print(f"POSE_02_DEEP_CROUCH_BOUNDS: W={b_crouch[1]-b_crouch[0]:.4f}m L={b_crouch[3]-b_crouch[2]:.4f}m H={b_crouch[5]-b_crouch[4]:.4f}m (z=[{b_crouch[4]:.4f},{b_crouch[5]:.4f}])")
    rendered.append(render_shot(cam_obj, "02_deep_crouch.png", Vector((1.05, -0.58, 0.34)), Vector((0.0, 0.05, 0.10)), lens=46))

    # 3. Forelimb flexion (both front paws lifted/repositioned with natural scapula engagement + pole lift)
    reset_all_pose(arm_obj)
    rot_local(arm_obj, "CTRL_FK_Scapula_L", rz_deg=-18.0)
    move_bone_world(arm_obj, "CTRL_Pole_Elbow_L", Vector((0.02, 0.02, 0.065)))
    move_bone_world(arm_obj, "CTRL_IK_Paw_FL", Vector((0.010, -0.048, 0.072)))
    rot_local(arm_obj, "CTRL_IK_Paw_FL", rz_deg=26.0)
    rot_local(arm_obj, "CTRL_FK_Scapula_R", rz_deg=10.0)
    move_bone_world(arm_obj, "CTRL_Pole_Elbow_R", Vector((-0.01, 0.02, 0.030)))
    move_bone_world(arm_obj, "CTRL_IK_Paw_FR", Vector((-0.010, 0.015, 0.036)))
    rot_local(arm_obj, "CTRL_IK_Paw_FR", rz_deg=22.0)
    rendered.append(render_shot(cam_obj, "03_forelimb_flexion.png", Vector((0.76, -0.60, 0.36)), Vector((0.0, -0.08, 0.12)), lens=44))

    # 4. Hindlimb flexion (both rear paws flexed)
    reset_all_pose(arm_obj)
    move_bone_world(arm_obj, "CTRL_Pelvis", Vector((0.0, 0.0, -0.026)))
    move_bone_world(arm_obj, "CTRL_IK_Paw_HL", Vector((0.015, -0.042, 0.068)))
    rot_local(arm_obj, "CTRL_IK_Paw_HL", rz_deg=25.0)
    move_bone_world(arm_obj, "CTRL_IK_Paw_HR", Vector((-0.010, 0.018, 0.024)))
    rot_local(arm_obj, "CTRL_IK_Paw_HR", rz_deg=15.0)
    rendered.append(render_shot(cam_obj, "04_hindlimb_flexion.png", Vector((0.82, 0.68, 0.40)), Vector((0.0, 0.22, 0.13)), lens=44))

    # 5. Opposing diagonal quadrupedal gait (FL + HR lifted forward; FR + HL planted)
    reset_all_pose(arm_obj)
    move_bone_world(arm_obj, "CTRL_IK_Paw_FL", Vector((0.005, -0.048, 0.045)))
    rot_local(arm_obj, "CTRL_IK_Paw_FL", rz_deg=18.0)
    move_bone_world(arm_obj, "CTRL_IK_Paw_FR", Vector((0.0, 0.030, 0.0)))
    move_bone_world(arm_obj, "CTRL_IK_Paw_HR", Vector((0.0, -0.045, 0.038)))
    rot_local(arm_obj, "CTRL_IK_Paw_HR", rz_deg=14.0)
    move_bone_world(arm_obj, "CTRL_IK_Paw_HL", Vector((0.0, 0.025, 0.0)))
    rot_local(arm_obj, "CTRL_FK_Spine_02", rx_deg=-6.0)
    rot_local(arm_obj, "CTRL_FK_Head", rx_deg=8.0, rz_deg=4.0)
    rendered.append(render_shot(cam_obj, "05_diagonal_gait.png", Vector((1.10, -0.45, 0.44)), Vector((0.0, 0.08, 0.12)), lens=44))

    # 6. Raised forequarters (beginning of climbing posture)
    reset_all_pose(arm_obj)
    move_bone_world(arm_obj, "CTRL_Pelvis", Vector((0.0, 0.02, 0.010)))
    rot_local(arm_obj, "CTRL_Pelvis", rz_deg=-10.0)
    rot_local(arm_obj, "CTRL_FK_Spine_01", rz_deg=-8.0)
    rot_local(arm_obj, "CTRL_FK_Spine_02", rz_deg=-10.0)
    rot_local(arm_obj, "CTRL_FK_Spine_03", rz_deg=-8.0)
    rot_local(arm_obj, "CTRL_FK_Neck_01", rz_deg=-6.0)
    rot_local(arm_obj, "CTRL_FK_Head", rz_deg=18.0)
    rot_local(arm_obj, "CTRL_FK_Scapula_L", rz_deg=-20.0)
    rot_local(arm_obj, "CTRL_FK_Scapula_R", rz_deg=-16.0)
    move_bone_world(arm_obj, "CTRL_Pole_Elbow_L", Vector((0.02, -0.02, 0.095)))
    move_bone_world(arm_obj, "CTRL_Pole_Elbow_R", Vector((-0.02, -0.02, 0.085)))
    move_bone_world(arm_obj, "CTRL_IK_Paw_FL", Vector((0.01, -0.04, 0.150)))
    rot_local(arm_obj, "CTRL_IK_Paw_FL", rz_deg=-28.0)
    move_bone_world(arm_obj, "CTRL_IK_Paw_FR", Vector((-0.01, -0.03, 0.120)))
    rot_local(arm_obj, "CTRL_IK_Paw_FR", rz_deg=-22.0)
    rendered.append(render_shot(cam_obj, "06_raised_forequarters_climb_start.png", Vector((1.12, -0.72, 0.56)), Vector((0.0, -0.02, 0.19)), lens=40))

    # 7. Compact climbing posture (all 4 paws positioned asymmetrically high/crouched)
    reset_all_pose(arm_obj)
    move_bone_world(arm_obj, "CTRL_Pelvis", Vector((0.0, 0.0, -0.025)))
    rot_local(arm_obj, "CTRL_Pelvis", rz_deg=-8.0, ry_deg=6.0)
    rot_local(arm_obj, "CTRL_FK_Spine_02", rz_deg=-8.0, rx_deg=6.0)
    rot_local(arm_obj, "CTRL_FK_Spine_03", rz_deg=-8.0, rx_deg=5.0)
    rot_local(arm_obj, "CTRL_FK_Head", rz_deg=12.0, rx_deg=-10.0)
    rot_local(arm_obj, "CTRL_FK_Scapula_L", rz_deg=-16.0)
    move_bone_world(arm_obj, "CTRL_Pole_Elbow_L", Vector((0.02, 0.0, 0.080)))
    move_bone_world(arm_obj, "CTRL_IK_Paw_FL", Vector((0.022, -0.035, 0.105)))
    rot_local(arm_obj, "CTRL_IK_Paw_FL", rz_deg=-18.0)
    move_bone_world(arm_obj, "CTRL_IK_Paw_FR", Vector((-0.020, 0.02, 0.055)))
    rot_local(arm_obj, "CTRL_IK_Paw_FR", rz_deg=10.0)
    move_bone_world(arm_obj, "CTRL_IK_Paw_HL", Vector((0.020, -0.03, 0.052)))
    rot_local(arm_obj, "CTRL_IK_Paw_HL", rz_deg=20.0)
    move_bone_world(arm_obj, "CTRL_IK_Paw_HR", Vector((-0.022, 0.02, 0.020)))
    rot_local(arm_obj, "CTRL_IK_Paw_HR", rz_deg=10.0)
    rendered.append(render_shot(cam_obj, "07_compact_climbing_4paws.png", Vector((1.00, -0.48, 0.50)), Vector((0.0, 0.05, 0.16)), lens=42))

    # 8a. Head lowered
    reset_all_pose(arm_obj)
    rot_local(arm_obj, "CTRL_FK_Neck_01", rz_deg=16.0)
    rot_local(arm_obj, "CTRL_FK_Neck_02", rz_deg=14.0)
    rot_local(arm_obj, "CTRL_FK_Head", rz_deg=14.0)
    rendered.append(render_shot(cam_obj, "08a_head_lowered.png", Vector((0.55, -0.46, 0.25)), Vector((0.0, -0.22, 0.14)), lens=48))

    # 8b. Head elevated
    reset_all_pose(arm_obj)
    rot_local(arm_obj, "CTRL_FK_Neck_01", rz_deg=-14.0)
    rot_local(arm_obj, "CTRL_FK_Neck_02", rz_deg=-14.0)
    rot_local(arm_obj, "CTRL_FK_Head", rz_deg=-10.0)
    rendered.append(render_shot(cam_obj, "08b_head_elevated.png", Vector((0.55, -0.46, 0.30)), Vector((0.0, -0.22, 0.22)), lens=48))

    # 9. Neck rotation (strong lateral yaw + roll without torso collapse)
    reset_all_pose(arm_obj)
    rot_local(arm_obj, "CTRL_FK_Neck_01", rx_deg=18.0, ry_deg=6.0)
    rot_local(arm_obj, "CTRL_FK_Neck_02", rx_deg=18.0, ry_deg=8.0)
    rot_local(arm_obj, "CTRL_FK_Head", rx_deg=12.0, ry_deg=8.0)
    rendered.append(render_shot(cam_obj, "09_neck_rotation.png", Vector((0.46, -0.58, 0.42)), Vector((0.04, -0.18, 0.19)), lens=46))

    # 10. Tail curved laterally (+X) and upward (Tail Master + smooth curve)
    reset_all_pose(arm_obj)
    rot_local(arm_obj, "CTRL_FK_Tail_Master", rx_deg=28.0, rz_deg=36.0)
    for ti in range(1, 12):
        rot_local(arm_obj, f"CTRL_FK_Tail_{ti:02d}", rx_deg=2.2, rz_deg=3.0)
    rendered.append(render_shot(cam_obj, "10_tail_lateral_upward.png", Vector((1.30, 0.92, 0.66)), Vector((0.14, 0.52, 0.22)), lens=40))

    # 11. Tail curved in opposite direction (-X lateral S-curve)
    reset_all_pose(arm_obj)
    rot_local(arm_obj, "CTRL_FK_Tail_Master", rx_deg=-32.0, rz_deg=24.0)
    for ti in range(1, 12):
        phase = (ti - 1) / 10.0
        rot_local(arm_obj, f"CTRL_FK_Tail_{ti:02d}", rx_deg=-2.5 + 5.5 * math.sin(phase * math.pi), rz_deg=2.2)
    rendered.append(render_shot(cam_obj, "11_tail_opposite_curve.png", Vector((-1.30, 0.92, 0.66)), Vector((-0.14, 0.52, 0.18)), lens=40))

    # 12. Digits flexed (close-up on lifted front-left paw + curled digits & seated claws)
    reset_all_pose(arm_obj)
    move_bone_world(arm_obj, "CTRL_IK_Paw_FL", Vector((0.02, -0.03, 0.070)))
    rot_local(arm_obj, "CTRL_IK_Paw_FL", rz_deg=18.0)
    for d in range(1, 6):
        rot_local(arm_obj, f"ForeDigit0{d}_Prox_L", rz_deg=26.0 + d * 2.5)
        rot_local(arm_obj, f"ForeDigit0{d}_Mid_L", rz_deg=38.0)
        rot_local(arm_obj, f"ForeDigit0{d}_Dist_L", rz_deg=28.0)
    rendered.append(render_shot(cam_obj, "12_digits_flexion.png", Vector((0.28, -0.28, 0.16)), Vector((0.095, -0.14, 0.065)), lens=56))

    # 13a. Jaw open 18 deg
    reset_all_pose(arm_obj)
    rot_local(arm_obj, "CTRL_FK_Jaw", rz_deg=18.0)
    rendered.append(render_shot(cam_obj, "13a_jaw_open_18deg.png", Vector((0.20, -0.47, 0.24)), Vector((0.0, -0.30, 0.195)), lens=56))

    # 13b. Jaw open 34 deg
    reset_all_pose(arm_obj)
    rot_local(arm_obj, "CTRL_FK_Jaw", rz_deg=34.0)
    rendered.append(render_shot(cam_obj, "13b_jaw_open_34deg.png", Vector((0.20, -0.47, 0.24)), Vector((0.0, -0.30, 0.190)), lens=56))

    # 14. Jaw closed neutral
    reset_all_pose(arm_obj)
    rendered.append(render_shot(cam_obj, "14_jaw_closed_neutral.png", Vector((0.20, -0.47, 0.24)), Vector((0.0, -0.30, 0.200)), lens=56))

    # Solid Clay Inspection Passes (exposes subtle shoulder/hip/crouch shading seams cleanly)
    saved_mats = {}
    set_clay_override(arm_obj, True, saved_mats)
    reset_all_pose(arm_obj)
    move_bone_world(arm_obj, "CTRL_Pelvis", Vector((0.0, 0.015, -0.056)))
    rot_local(arm_obj, "CTRL_FK_Spine_01", rz_deg=-4.0)
    rot_local(arm_obj, "CTRL_FK_Spine_02", rz_deg=-4.0)
    crouch_clay = render_shot(cam_obj, "15_clay_deep_crouch.png", Vector((0.92, -0.52, 0.36)), Vector((0.0, 0.05, 0.11)), lens=46)
    set_clay_override(arm_obj, False, saved_mats)

    # Assemble 2 crisp contact sheets (8 tiles each)
    build_contact_sheet(rendered[:8], os.path.join(OUT_DIR, "contact_sheet_blender_poses_1.png"), cols=4, rows=2)
    build_contact_sheet(rendered[8:16], os.path.join(OUT_DIR, "contact_sheet_blender_poses_2.png"), cols=4, rows=2)
    print(f"BLENDER_RIG_POSES_DONE: rendered={len(rendered)+1}, out_dir={OUT_DIR}")


if __name__ == "__main__":
    main()
