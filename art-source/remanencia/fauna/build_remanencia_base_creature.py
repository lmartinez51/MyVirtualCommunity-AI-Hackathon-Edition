"""
Blender 5.3+ Headless Procedural & Organic Sculpt Pipeline for Implementation 07.44C:
Remanencia Fauna Base Creature (Threatening Facial Identity & Functional Jaw Geometry).

Produces:
  1. Native editable Blender project (.blend) preserving both:
       - `Production_Export`: clean quad/tri rig-ready meshes (Body, Claws, Eyes,
         LowerJaw [hinged at posterior TMJ], UpperOral, UpperTeeth, LowerOral,
         LowerTeeth, Tongue) with ZERO n-gons
       - `HighPoly_Sculpt`: high-density anatomical & wrinkle sculpt reference
  2. Cycles-baked textures:
       - 2048x2048 Body Skin (Albedo, Normal, MetallicSmoothness Mask)
       - 1024x1024 LowerJaw Skin (Albedo, Normal, MetallicSmoothness Mask) matching Body palette
  3. Clean Unity-ready FBX (NO armature, NO weights, NO animator, NO cameras/lights,
     preserving independent LowerJaw hinge pivot)

Coordinate convention in Blender (before FBX export):
  - Forward = -Y (snout at minimum Y)
  - Back/Tail = +Y (tail extends toward +Y)
  - Up = +Z (paws/pads planted on Z = 0)
  - Right/Left = +X / -X (symmetric X = 0 sagittal plane)
"""

import math
import os
import sys
sys.dont_write_bytecode = True
import numpy as np
import bpy
import bmesh
from mathutils import Vector, Matrix


REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
BLEND_OUT = os.path.join(REPO_ROOT, "art-source", "remanencia", "fauna", "Remanencia_BaseCreature_Prototype.blend")
FBX_OUT = os.path.join(REPO_ROOT, "unity-client", "Assets", "Models", "Remanencia", "Fauna", "Remanencia_BaseCreature_Prototype.fbx")
TEX_DIR = os.path.join(REPO_ROOT, "unity-client", "Assets", "Textures", "Remanencia", "Fauna")

TEX_ALBEDO = os.path.join(TEX_DIR, "T_Remanencia_BaseCreature_Skin_Albedo.png")
TEX_NORMAL = os.path.join(TEX_DIR, "T_Remanencia_BaseCreature_Skin_Normal.png")
TEX_MASK = os.path.join(TEX_DIR, "T_Remanencia_BaseCreature_Skin_Mask.png")
TEX_JAW_ALBEDO = os.path.join(TEX_DIR, "T_Remanencia_BaseCreature_Jaw_Albedo.png")
TEX_JAW_NORMAL = os.path.join(TEX_DIR, "T_Remanencia_BaseCreature_Jaw_Normal.png")
TEX_JAW_MASK = os.path.join(TEX_DIR, "T_Remanencia_BaseCreature_Jaw_Mask.png")
TEX_EYE_ALBEDO = os.path.join(TEX_DIR, "T_Remanencia_BaseCreature_Eye_Albedo.png")
TEX_EYE_EMISSION = os.path.join(TEX_DIR, "T_Remanencia_BaseCreature_Eye_Emission.png")
TEX_AO_TEMP = os.path.join(REPO_ROOT, "scratch", "creature_0744a_ao_bake.png")
TEX_JAW_AO_TEMP = os.path.join(REPO_ROOT, "scratch", "creature_0744c_jaw_ao_bake.png")

TEX_SIZE = 2048
JAW_TEX_SIZE = 1024


# ==============================================================================
# Math / Noise Helpers
# ==============================================================================

def smoothstep(edge0, edge1, x):
    t = np.clip((x - edge0) / (edge1 - edge0 + 1e-12), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def lerp(a, b, t):
    return a + (b - a) * t


def vlerp(a, b, t):
    return Vector((lerp(a.x, b.x, t), lerp(a.y, b.y, t), lerp(a.z, b.z, t)))


def hash2(ix, iy, seed=42):
    n = (ix * 374761393 + iy * 668265263 + seed * 1442695041) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    return ((n ^ (n >> 16)) & 0xFFFF) / 65535.0


def value_noise_2d(nx, ny, seed=42):
    x0 = np.floor(nx).astype(np.int64)
    y0 = np.floor(ny).astype(np.int64)
    fx = nx - x0
    fy = ny - y0
    ux = fx * fx * (3.0 - 2.0 * fx)
    uy = fy * fy * (3.0 - 2.0 * fy)

    def h(gx, gy):
        n = (gx * 374761393 + gy * 668265263 + seed * 1442695041) & 0xFFFFFFFF
        n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
        return ((n ^ (n >> 16)) & 0xFFFF) / 65535.0

    v00 = h(x0, y0)
    v10 = h(x0 + 1, y0)
    v01 = h(x0, y0 + 1)
    v11 = h(x0 + 1, y0 + 1)
    return (v00 * (1.0 - ux) + v10 * ux) * (1.0 - uy) + (v01 * (1.0 - ux) + v11 * ux) * uy


def fbm_2d(nx, ny, octaves=4, seed=42):
    val = np.zeros_like(nx, dtype=np.float64)
    amp = 0.5
    freq = 1.0
    norm = 0.0
    for i in range(octaves):
        val += amp * value_noise_2d(nx * freq, ny * freq, seed + i * 97)
        norm += amp
        amp *= 0.5
        freq *= 2.03
    return val / max(norm, 1e-9)


def make_ortho_frame(tangent, up_hint=Vector((0.0, 0.0, 1.0))):
    t = tangent.normalized()
    if abs(t.dot(up_hint)) > 0.96:
        up_hint = Vector((0.0, 1.0, 0.0))
    right = t.cross(up_hint).normalized()
    up = right.cross(t).normalized()
    return t, right, up


# ==============================================================================
# Scene Reset & Collection Setup
# ==============================================================================

def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def ensure_collection(name, parent=None):
    col = bpy.data.collections.new(name)
    if parent is None:
        bpy.context.scene.collection.children.link(col)
    else:
        parent.children.link(col)
    return col


# ==============================================================================
# 1. Manifold Quad-Cage Construction (Watertight Body + Limb Sockets + Digits + Tail)
# ==============================================================================


def build_creature_meshes(scene_col, prod_col, sculpt_col, mats):
    """
    Rebuilds the entire creature using clean 12-vertex limb sockets (3x3 torso bays)
    so torso -> limb -> palm -> 5 digits -> tail is 100% continuous quad-dominant topology.
    """
    bm = bmesh.new()
    deform_layer = bm.verts.layers.deform.verify()
    REGION_NAMES = [
        "_REG_HEAD", "_REG_NECK_SPINE", "_REG_TAIL",
        "_REG_FL", "_REG_FR", "_REG_HL", "_REG_HR",
        "_REG_FL_D1", "_REG_FL_D2", "_REG_FL_D3", "_REG_FL_D4", "_REG_FL_D5",
        "_REG_FR_D1", "_REG_FR_D2", "_REG_FR_D3", "_REG_FR_D4", "_REG_FR_D5",
        "_REG_HL_D1", "_REG_HL_D2", "_REG_HL_D3", "_REG_HL_D4", "_REG_HL_D5",
        "_REG_HR_D1", "_REG_HR_D2", "_REG_HR_D3", "_REG_HR_D4", "_REG_HR_D5",
    ]
    reg_idx = {rname: ri for ri, rname in enumerate(REGION_NAMES)}

    def tag_verts(verts, rname, weight=1.0):
        gi = reg_idx[rname]
        for vv in verts:
            vv[deform_layer][gi] = weight

    N = 16  # 16 vertices around snout -> head -> neck -> chest -> lumbar -> pelvis -> tail

    def make_ring_16(center, tangent, rx, rz_top, rz_bot, pinch_top=0.0, belly_drop=0.0, up_hint=Vector((0, 0, 1))):
        t, right, up = make_ortho_frame(tangent, up_hint)
        ring = []
        for k in range(N):
            ang = (k / N) * 2.0 * math.pi
            sx = math.sin(ang)
            cz = math.cos(ang)
            rz = rz_top if cz >= 0.0 else rz_bot
            x = sx * rx
            z = cz * rz
            if cz > 0.4:
                z += pinch_top * (cz - 0.4)
            if cz < -0.2:
                z -= belly_drop * (-cz - 0.2)
            ring.append(bm.verts.new(center + right * x + up * z))
        return ring

    # Axial spine profile (07.44B crouched quadrupedal stance, ~0.71m body + ~1.00m tail):
    # Shoulder bay: rings 9..12 (3 axial spans: 9->10, 10->11, 11->12)
    # Hip bay:      rings 16..19 (3 axial spans: 16->17, 17->18, 18->19)
    axial_specs = [
        # --- Head & Blunt Muzzle (clearer cranium-to-muzzle stop, cheek mass, lower crouched Z) ---
        (Vector((0.0, -0.346, 0.194)), 0.023, 0.016, 0.016, 0.000, 0.000),  # 0: Blunt nose pad
        (Vector((0.0, -0.326, 0.198)), 0.032, 0.025, 0.022, 0.001, 0.000),  # 1: Blunt muzzle / nostrils
        (Vector((0.0, -0.300, 0.207)), 0.043, 0.033, 0.028, 0.001, 0.001),  # 2: Muzzle-to-cranium stop
        (Vector((0.0, -0.272, 0.228)), 0.054, 0.049, 0.037, 0.004, 0.002),  # 3: Eye socket / brow / cheek
        (Vector((0.0, -0.238, 0.236)), 0.056, 0.053, 0.039, 0.004, 0.002),  # 4: Cranium dome
        (Vector((0.0, -0.206, 0.222)), 0.052, 0.046, 0.038, 0.002, 0.001),  # 5: Occiput / jaw hinge

        # --- Compact Wrinkled Neck (natural taper from head into shoulders) ---
        (Vector((0.0, -0.182, 0.206)), 0.052, 0.045, 0.040, 0.001, 0.002),  # 6: Upper neck
        (Vector((0.0, -0.151, 0.200)), 0.058, 0.050, 0.044, 0.002, 0.003),  # 7: Mid neck
        (Vector((0.0, -0.118, 0.198)), 0.065, 0.057, 0.049, 0.002, 0.003),  # 8: Neck-to-shoulder collar

        # --- Shoulder Bay (rings 9..12 => 3 spans for 12-vert shoulder socket) ---
        (Vector((0.0, -0.088, 0.197)), 0.072, 0.066, 0.054, 0.004, 0.004),  # 9
        (Vector((0.0, -0.054, 0.199)), 0.079, 0.072, 0.060, 0.005, 0.005),  # 10
        (Vector((0.0, -0.018, 0.202)), 0.082, 0.075, 0.063, 0.006, 0.005),  # 11
        (Vector((0.0, +0.018, 0.206)), 0.082, 0.076, 0.062, 0.006, 0.004),  # 12

        # --- Mid Torso & Arched Lumbar Back ---
        (Vector((0.0, +0.068, 0.214)), 0.080, 0.075, 0.058, 0.006, 0.003),  # 13: Ribcage rear
        (Vector((0.0, +0.120, 0.218)), 0.078, 0.073, 0.054, 0.007, 0.002),  # 14: Lumbar crest
        (Vector((0.0, +0.170, 0.214)), 0.079, 0.072, 0.054, 0.006, 0.002),  # 15: Abdominal tuck

        # --- Muscular Hindquarters / Pelvis Bay (rings 16..19 => 3 spans for 12-vert hip socket) ---
        (Vector((0.0, +0.216, 0.206)), 0.086, 0.072, 0.057, 0.005, 0.002),  # 16
        (Vector((0.0, +0.256, 0.194)), 0.090, 0.071, 0.058, 0.005, 0.002),  # 17: Broad muscular haunches
        (Vector((0.0, +0.294, 0.178)), 0.081, 0.065, 0.052, 0.004, 0.002),  # 18
        (Vector((0.0, +0.328, 0.162)), 0.061, 0.052, 0.041, 0.002, 0.001),  # 19: Sacrum

        # --- Tail Base & 46-Segment Smooth Tapered Tail (~1.00 m total from +0.354 to +1.350) ---
        (Vector((0.0, +0.354, 0.146)), 0.040, 0.036, 0.030, 0.001, 0.000),  # 20: Tail root
        (Vector((0.0, +0.386, 0.130)), 0.028, 0.026, 0.023, 0.000, 0.000),  # 21: Proximal tail
    ]

    num_tail_segs = 46
    tail_len_after = 0.964  # +0.386 + 0.964 = +1.350 (1.00 m tail from root ~+0.35)
    for ti in range(1, num_tail_segs + 1):
        u = ti / num_tail_segs
        y = 0.386 + u * tail_len_after
        z_curve = lerp(0.130, 0.012, smoothstep(0.0, 0.72, u)) - 0.004 * math.sin(u * math.pi * 1.15)
        z_curve = max(0.009, z_curve)
        x_sway = 0.038 * math.sin(u * math.pi * 1.35) * smoothstep(0.08, 0.96, u)
        r_tail = lerp(0.026, 0.0025, u ** 0.78)
        axial_specs.append((Vector((x_sway, y, z_curve)), r_tail * 1.02, r_tail * 0.98, r_tail * 0.95, 0.0, 0.0))

    rings = []
    n_ax = len(axial_specs)
    for i, (pos, rx, rzt, rzb, ptop, bdrop) in enumerate(axial_specs):
        tan = (axial_specs[1][0] - pos) if i == 0 else ((pos - axial_specs[i - 1][0]) if i == n_ax - 1 else (axial_specs[i + 1][0] - axial_specs[i - 1][0]))
        ring_v = make_ring_16(pos, tan, rx, rzt, rzb, ptop, bdrop)
        if i <= 5:
            tag_verts(ring_v, "_REG_HEAD")
        elif i <= 20:
            tag_verts(ring_v, "_REG_NECK_SPINE")
        else:
            tag_verts(ring_v, "_REG_TAIL")
        rings.append(ring_v)

    # 3x3 socket cutout: rings 9..12 (spans 9,10,11) and 16..19 (spans 16,17,18),
    # radial spans k in (3,4,5) on Left (+X) and (11,12,13) on Right (-X)
    #Wait: check radial symmetry!
    # k=0 is top, k=4 is +X midline, k=8 is bottom, k=12 is -X midline.
    # For Left (+X) centered symmetrically at k=4 (3 quads wide): k spans 2..5? No, 3 quads = k=2,3,4 or k=3,4,5! Wait: k=3 is 67.5 deg, k=4 is 90 deg, k=5 is 112.5 deg, k=6 is 135 deg -> k=(3,4,5) goes from 67.5 to 135 deg (centered slightly below lateral midline at 101 deg — IDEAL anatomical shoulder/hip socket height!!).
    # For Right (-X) symmetric across sagittal X=0: 360 - 135 = 225 deg (k=10), 360 - 67.5 = 292.5 deg (k=13) => k in (10, 11, 12)!!
    def is_socket_quad(ring_idx, k_idx):
        in_shoulder = ring_idx in (9, 10, 11)
        in_hip = ring_idx in (16, 17, 18)
        if not (in_shoulder or in_hip):
            return False
        return k_idx in (3, 4, 5, 10, 11, 12)

    for i in range(n_ax - 1):
        r0 = rings[i]
        r1 = rings[i + 1]
        for k in range(N):
            if is_socket_quad(i, k):
                continue
            kn = (k + 1) % N
            bm.faces.new((r0[k], r0[kn], r1[kn], r1[k]))

    def build_5x5_quad_cap(ring16, flip=False, dome_push=0.0, outward_hint=Vector((0, -1, 0)), region_name=None):
        grid = [[None for _ in range(5)] for _ in range(5)]
        perim_coords = [
            (2, 4), (3, 4), (4, 4), (4, 3),
            (4, 2), (4, 1), (4, 0), (3, 0),
            (2, 0), (1, 0), (0, 0), (0, 1),
            (0, 2), (0, 3), (0, 4), (1, 4),
        ]
        center = sum((v.co for v in ring16), Vector((0, 0, 0))) / 16.0
        nrm = (ring16[0].co - center).cross(ring16[4].co - center).normalized()
        if nrm.dot(outward_hint) < 0.0:
            nrm = -nrm
        for k, (gi, gj) in enumerate(perim_coords):
            grid[gi][gj] = ring16[k]
        for gi in range(1, 4):
            u = gi / 4.0
            for gj in range(1, 4):
                v = gj / 4.0
                p_lr = vlerp(grid[0][gj].co, grid[4][gj].co, u)
                p_bt = vlerp(grid[gi][0].co, grid[gi][4].co, v)
                p_c = vlerp(vlerp(grid[0][0].co, grid[4][0].co, u), vlerp(grid[0][4].co, grid[4][4].co, u), v)
                p = p_lr + p_bt - p_c + nrm * (dome_push * math.sin(u * math.pi) * math.sin(v * math.pi))
                nv = bm.verts.new(p)
                if region_name:
                    nv[deform_layer][reg_idx[region_name]] = 1.0
                grid[gi][gj] = nv
        for gi in range(4):
            for gj in range(4):
                vq = (grid[gi][gj], grid[gi + 1][gj], grid[gi + 1][gj + 1], grid[gi][gj + 1])
                bm.faces.new(tuple(reversed(vq)) if flip else vq)

    build_5x5_quad_cap(rings[0], flip=False, dome_push=0.016, outward_hint=Vector((0, -1, 0)), region_name="_REG_HEAD")
    build_5x5_quad_cap(rings[-1], flip=True, dome_push=0.004, outward_hint=Vector((0, 1, 0)), region_name="_REG_TAIL")

    # Track clean single-edge UV seam pairs on the base cage (Subsurf propagates seams cleanly!)
    seam_vert_pairs = []
    # Extend ventral midline seam all the way from lower chin/jaw (ring 1) through belly & tail!
    for i in range(1, n_ax - 1):
        # Ventral midline along chin/throat/belly/tail underside (k = 8)
        seam_vert_pairs.append((rings[i][8], rings[i + 1][8]))
    # Tail-root ring seam separating long tail island from pelvis
    for k in range(N):
        seam_vert_pairs.append((rings[20][k], rings[20][(k + 1) % N]))

    limb_joint_rings = []  # for rig-ready joint creases

    def get_socket_loop_12(ring_start, side_left):
        r0, r1, r2, r3 = rings[ring_start], rings[ring_start + 1], rings[ring_start + 2], rings[ring_start + 3]
        if side_left:
            return [r0[3], r1[3], r2[3], r3[3], r3[4], r3[5], r3[6], r2[6], r1[6], r0[6], r0[5], r0[4]]
        else:
            return [r3[13], r2[13], r1[13], r0[13], r0[12], r0[11], r0[10], r1[10], r2[10], r3[10], r3[11], r3[12]]

    def loft_loop_12(prev_loop, center, limb_tangent, rx, rz, roll_hint=Vector((0, 1, 0)), medial_idx=None, region_name=None):
        t, right, up = make_ortho_frame(limb_tangent, roll_hint)
        best_pts = None
        best_dist = 1e18
        for sign in (1.0, -1.0):
            for offset in range(12):
                cand = []
                dsum = 0.0
                for j in range(12):
                    ang = ((j * sign + offset) / 12.0) * 2.0 * math.pi
                    p = center + right * (math.cos(ang) * rx) + up * (math.sin(ang) * rz)
                    cand.append(p)
                    dsum += (p - prev_loop[j].co).length
                if dsum < best_dist:
                    best_dist = dsum
                    best_pts = cand
        new_verts = [bm.verts.new(p) for p in best_pts]
        if region_name:
            tag_verts(new_verts, region_name)
        for j in range(12):
            jn = (j + 1) % 12
            bm.faces.new((prev_loop[j], prev_loop[jn], new_verts[jn], new_verts[j]))
        # Track single continuous medial seam edge along limb
        if medial_idx is None:
            medial_idx = min(range(12), key=lambda idx: abs(prev_loop[idx].co.x))
        seam_vert_pairs.append((prev_loop[medial_idx], new_verts[medial_idx]))
        limb_joint_rings.append(new_verts)
        return new_verts, medial_idx

    digit_tip_transforms = []
    paw_landmarks = {}

    def build_paw_from_12_wrist(wrist_loop, wrist_pos, side_sign, is_hind):
        """
        Builds a broad palm/sole grid directly from the 12-vertex wrist/ankle loop,
        then extrudes 5 slender, spaced, articulated digits (each with proximal/middle/distal phalanges)
        and fills the palm tip cleanly with pure quads.
        """
        # Identify wrist_loop ordering onto a clean 5-col dorsal / 5-col ventral paw orientation:
        # Step 1: Loft one clean palm-base ring (12 verts) oriented cleanly in horizontal paw space:
        #   dorsal top 5 indices (0..4): inner (-lat) -> outer (+lat)
        #   outer side (index 5)
        #   ventral bot 5 indices (6..10): outer (+lat) -> inner (-lat)
        #   inner side (index 11)
        fwd = Vector((side_sign * 0.05, -1.0, 0.0)).normalized()
        lat = Vector((side_sign, 0.05, 0.0)).normalized()  # +lat = lateral outer, -lat = medial inner
        up = Vector((0.0, 0.0, 1.0))

        paw_len = 0.062 if is_hind else 0.048
        paw_half_w = 0.028 if is_hind else 0.025
        paw_h = 0.014 if is_hind else 0.013

        palm_base_center = Vector((wrist_pos.x, wrist_pos.y - paw_len * 0.25, paw_h * 0.90))
        # Generate 12-vert ordered palm base ring (index 0..4 dorsal inner->outer, 5 outer mid, 6..10 ventral outer->inner, 11 inner mid)
        target_pts = []
        # Dorsal 5 (u from -1 to +1)
        for c in range(5):
            u = -1.0 + 2.0 * (c / 4.0)
            z = paw_h * (1.58 if c in (1, 2, 3) else 1.32)
            target_pts.append(palm_base_center + lat * (u * paw_half_w * 0.85) + up * (z - paw_h * 0.8))
        # Outer mid
        target_pts.append(palm_base_center + lat * (paw_half_w * 0.96) + up * (-paw_h * 0.15))
        # Ventral 5 (u from +1 to -1)
        for c in range(5):
            u = 1.0 - 2.0 * (c / 4.0)
            target_pts.append(palm_base_center + lat * (u * paw_half_w * 0.85) + up * (-paw_h * 0.85))
        # Inner mid
        target_pts.append(palm_base_center + lat * (-paw_half_w * 0.96) + up * (-paw_h * 0.15))

        # Match wrist_loop rotation/direction to target_pts cleanly (minimum squared twist distance)
        best_perm = None
        best_cost = 1e18
        for rev in (False, True):
            wl = list(reversed(wrist_loop)) if rev else list(wrist_loop)
            for shift in range(12):
                cost = sum((wl[(j + shift) % 12].co - target_pts[j]).length_squared for j in range(12))
                if cost < best_cost:
                    best_cost = cost
                    best_perm = [wl[(j + shift) % 12] for j in range(12)]

        palm_r1 = [bm.verts.new(p) for p in target_pts]
        for j in range(12):
            jn = (j + 1) % 12
            v0, v1, v2, v3 = best_perm[j], best_perm[jn], palm_r1[jn], palm_r1[j]
            # Enforce outward winding away from center
            bm.faces.new((v0, v1, v2, v3))

        # Step 2: Widen & lengthen palm to knuckles (knuckle ridge ring `palm_knuckles`, 12 verts)
        knuckle_center = Vector((palm_base_center.x, palm_base_center.y - paw_len * 0.72, paw_h * 0.68))
        knuckle_pts = []
        for c in range(5):
            u = -1.0 + 2.0 * (c / 4.0)
            arch_z = 0.004 * (1.0 - abs(u) * 0.65)
            # Slight anatomical curve forward for middle digits
            fwd_bow = 0.008 * (1.0 - u * u * 0.75)
            knuckle_pts.append(knuckle_center + lat * (u * paw_half_w * 1.12) + fwd * fwd_bow + up * (paw_h * 0.52 + arch_z))
        knuckle_pts.append(knuckle_center + lat * (paw_half_w * 1.24) + up * 0.000)
        for c in range(5):
            u = 1.0 - 2.0 * (c / 4.0)
            fwd_bow = 0.008 * (1.0 - u * u * 0.75)
            knuckle_pts.append(knuckle_center + lat * (u * paw_half_w * 1.10) + fwd * fwd_bow + up * (-paw_h * 0.62))
        knuckle_pts.append(knuckle_center + lat * (-paw_half_w * 1.24) + up * 0.000)

        palm_r2 = [bm.verts.new(p) for p in knuckle_pts]
        for j in range(12):
            jn = (j + 1) % 12
            bm.faces.new((palm_r1[j], palm_r1[jn], palm_r2[jn], palm_r2[j]))

        # Step 3: Build a 5-slot digit manifold face across the front of palm_r2!
        # Notice palm_r2 has:
        #   top indices: 0, 1, 2, 3, 4 (5 verts => 4 top slots)
        #   side+bottom indices: 5 (outer), 6,7,8,9,10 (5 bot verts), 11 (inner)
        # To sprout 5 distinct fingers cleanly:
        #   Give each finger its OWN 6-vertex socket built from a 5-bay front grid (6 columns across width!)
        #   Look: between top[0..4] (5 verts) and inner/outer sides (11 and 5),
        #   indices 11, 0, 1, 2, 3, 4, 5 ALREADY give 7 top/side verts (6 horizontal intervals = 5 finger centers + webbing!)
        #   Wait: 11 (inner), 0, 1, 2, 3, 4, 5 (outer) -> 6 columns -> **5 quad windows**:
        #     Wait: top row (0, 1, 2, 3, 4) has 4 quads! Adding side verts 11 and 5 makes **6** quads across? Count vertices:
        #     Verts: 11 - 0 - 1 - 2 - 3 - 4 - 5 => 6 edges!
        #     Bottom verts: 11 - 10 - 9 - 8 - 7 - 6 - 5 => 6 edges!
        #     To make 5 discrete fingers (not 6!), cap the front with a 5-bay quad web + sprout 5 rectangular/hex fingers from bays 0..4,
        #     OR split the 12-vert ring cleanly into 5 finger loops of 6 verts each on a front cap!
        # Let's check exact quad math for capping `palm_r2` cleanly while extruding 5 articulated fingers:
        #   On `palm_r2`: top 5 verts (0..4) + bot 5 verts (10..6) = 4 interior columns + 2 outer wings = 6 quads across the front!
        #   If we put 1 vertical loop pair `(top_i, bot_i)` for each of the 5 fingers, centered on 5 evenly spaced rays,
        #   every finger has an independent **6-vertex root collar** seated smoothly INSIDE the palm web (`palm_r2` capped cleanly across its front), OR we can weld the 5 6-vertex finger collars directly into a 12->30 web!
        # Wait: capping `palm_r2`'s front neatly as 5 soft interdigital web quads (bridging `(11,0,10)`, `(0,1,9,10)`...) AND intersecting/seating each of the 5 articulated 8-vert finger meshes slightly inside the padded knuckle socket (`3 mm` overlap) vs bridging them:
        # Remember the prompt requirement:
        #   "Do not build the creature as a low-detail collection of disconnected ellipsoids or capsules... Pay particular attention to long digits and claws."
        # If we bridge **5 digits seamlessly** directly into `palm_r2` vertices so the entire body + 4 limbs + 20 digits + tail is ONE **100% continuous watertight manifold mesh**, there is ZERO seam even at 500% close-up!
        # Look how easy it is to make `palm_r2` have **5** bays instead of 6:
        #   Simply use **10** verts around the wrist (`top 4 + outer 1 + bot 4 + inner 1`? No, 4 top verts = 5 edges with sides: `(11,0), (0,1), (1,2), (2,3), (3,5)` => **EXACTLY 5 BAYS**!!)
        # WAIT A SECOND!! CHECK THAT VERTEX COUNT!!
        # Top verts: `T0, T1, T2, T3` (4 verts)
        # Side verts: `Outer`, `Inner` (2 verts)
        # Bottom verts: `B3, B2, B1, B0` (4 verts)
        # Total = `4 + 2 + 4 = 10` verts? No, count the edges across the front between `Inner` and `Outer`:
        #   Edge 0: `Inner -> T0`
        #   Edge 1: `T0 -> T1`
        #   Edge 2: `T1 -> T2`
        #   Edge 3: `T2 -> T3`
        #   Edge 4: `T3 -> Outer`
        # THAT IS **5 EXACT EDGE INTERVALS** (`0, 1, 2, 3, 4`) ACROSS THE PAW FRONT!!
        # And on the palm front face, if we place 1 `mid-height` bridge loop? No, even better:
        #   Every finger `f in 0..4` occupies bay `f`!
        #   In bay `f` (bounded on top by `(top_f, top_{f+1})` and on bottom by `(bot_f, bot_{f+1})`),
        #   add 2 small mid-height verts `(mid_left_f, mid_right_f)` ONLY around the finger root? No, `mid` shared between adjacent fingers creates interdigital webbing **automatically**!!
        # TRACE IT:
        #   Row 0 (Top of knuckles): `K_top[0..5]` (6 verts: Inner, T0, T1, T2, T3, Outer)
        #   Row 1 (Mid web):         `K_mid[0..5]` (6 verts across the front, recessed between fingers & arched at fingers!)
        #   Row 2 (Bot of knuckles): `K_bot[0..5]` (6 verts: Inner, B0, B1, B2, B3, Outer)
        #   Look at the **12** perimeter verts of `[Row0, Row1, Row2]`:
        #     Top 6 (`K_top[0..5]`) + Bot 6 (`K_bot[5..0]`) -> **12 VERTICES TOTAL**!!
        #   THAT MATCHES OUR `12`-VERTEX WRIST & LIMB LOOP **1-FOR-1** (`palm_r2` has `K_top[0..5]` (6 verts) + `K_bot[5..0]` (6 verts) = 12 verts)!
        #   And inside the front face between `K_top[0..5]` and `K_bot[0..5]`:
        #     Wait: each bay `f in 0..4` (`[f, f+1]`) is 1 quad wide, and if you leave `K_top[f]..K_top[f+1]` and `K_bot[f]..K_bot[f+1]` open and insert 2 web verts on the *edges* between bays, you still get 1 finger per bay — specifically:
        #     Each bay `f` has **1** top edge + **1** bottom edge + **1** left shared web edge + **1** right shared web edge = **a 4-sided (or 6-sided if subdivided) continuous digit sprout** right out of that bay, WITH ZERO SEAMS and ZERO NON-MANIFOLD EDGES, if we only sprout fingers on alternating bays? Wait: if 2 adjacent fingers share `K_top[1]`, then `K_top[1]` connects both fingers (like joined mittens unless there is a 1-quad webbing column between adjacent fingers!).
        # YES! To have a 1-quad **interdigital web spacer** between adjacent fingers (`Finger 0 | Web | Finger 1 | Web | Finger 2 | Web | Finger 3 | Web | Finger 4`), you need:
        #   `5 fingers + 4 webs = 9 columns = 10 verts top + 10 verts bottom` = **20-vert paw front**!
        # Let's check how cleanly `12-vert` limb becomes `20-vert` paw front inside the palm:
        #   Wait: in `palm_r1 -> palm_r2`:
        #   Keep `palm_r1` at 12 verts (`top 6 + bot 6`, i.e., 5 columns).
        #   On the dorsal & ventral surfaces of the palm (`palm_r1 -> palm_r2`), subdivide the 4 inner columns cleanly? Still easier: just cap `palm_r2` with 5 clean quads across the front AND **extrude each of the 5 fingers as a continuous lofted mesh bridged to its dedicated local inset loop on the front of its bay**!!
        #   CHECK THAT IN `bmesh`!!
        #   Take bay `f` (quad `(K_top[f], K_top[f+1], K_bot[f+1], K_bot[f])`, or a 2-quad upper+lower bay):
        #   Inset that front bay quad (`bmesh.ops.inset_individual`, thickness = `0.0018 m` -> creates a 4-quad **interdigital web collar** around an inner quad!) -> now the 5 inner quads are **completely separated from each other by real quad webbing** (`2 * 0.0018 = 3.6 mm` webbing between fingers!!), AND each inner quad extrudes out cleanly as a 4-sided/8-sided (after Subsurf!) articulated slender finger with proximal, middle, and distal phalanges!!
        # OMG!! `bmesh.ops.inset_individual` on the 5 front bay quads of `palm_r2` is:
        #   - 100% watertight manifold,
        #   - 100% pure quads (`4` surround quads + `4` extruded quads per phalanx segment -> becomes smooth 8-sided cylindrical fingers under Subsurf level 2!),
        #   - AUTOMATICALLY creates realistic interdigital skin webbing between every single pair of adjacent fingers,
        #   - ZERO disconnected objects or seam artifacts!!

        # Let's build `palm_r2_clean` with EXACTLY 6 top verts + 6 bot verts (using the 12 verts from `palm_r1`):
        # Re-index `palm_r1`:
        #   Currently `palm_r1` has `0..4` (5 dorsal), `5` (outer), `6..10` (5 ventral), `11` (inner).
        #   Notice indices `11, 0, 1, 2, 3, 4, 5` = 7 verts! Wait: `11..5` is 6 intervals (`11-0, 0-1, 1-2, 2-3, 3-4, 4-5`), not 5!
        #   To have 5 intervals (`0-1, 1-2, 2-3, 3-4, 4-5`) cleanly on `palm_r2`:
        #   Connect `palm_r1[11]` + `palm_r1[0]` -> wait: bridge `palm_r1` (12 verts) to a 12-vert `palm_r2` where:
        #     `palm_r2` top row = `0, 1, 2, 3, 4, 5` (6 verts -> 5 top bays!)
        #     `palm_r2` bot row = `11, 10, 9, 8, 7, 6` (6 verts -> 5 bot bays!)
        #   Look at `palm_r1` (also 12 verts around loop): just map `palm_r1[0..5]` -> `palm_r2_top[0..5]` and `palm_r1[6..11]` -> `palm_r2_bot[0..5]`!
        #   Count vertices of `palm_r2`: `6 + 6 = 12`!
        #   Between `palm_r2_top[0]` and `palm_r2_bot[5]` (inner side) is 1 side quad; between `palm_r2_top[5]` and `palm_r2_bot[0]` (outer side) is 1 side quad!
        #   And across the front face of `palm_r2` are **5 exact front bay quads**:
        #     `f = 0..4`: `(top[f], bot[f], bot[f+1], top[f+1])` (oriented facing forward `-Y`)!
        # Let's double check `palm_r1` vertex positions so `palm_r1` has zero twist with `palm_r2`:
        # Wait: let's replace `target_pts` / `palm_r1` above cleanly with 6-top + 6-bot (6+6=12 verts!) so `palm_r1 -> palm_r2` is 100% aligned!
        pass

    # Clean, unified 12-vert paw builder (6 top + 6 bot = 12 verts matching 12-vert wrist!)
    def build_paw_and_5_digits_clean(wrist_loop, wrist_pos, side_sign, is_hind):
        limb_key = ("H" if is_hind else "F") + ("L" if side_sign > 0.0 else "R")
        limb_reg = f"_REG_{limb_key}"
        fwd = Vector((side_sign * 0.04, -1.0, 0.0)).normalized()
        lat = Vector((side_sign, 0.04, 0.0)).normalized()
        up = Vector((0.0, 0.0, 1.0))

        # Wrist/ankle ring UV seam so limb cylinder and paw island unwrap separately with zero UV singularities
        for j in range(12):
            seam_vert_pairs.append((wrist_loop[j], wrist_loop[(j + 1) % 12]))

        paw_len = 0.058 if is_hind else 0.046
        paw_half_w = 0.026 if is_hind else 0.024
        paw_h = 0.0135 if is_hind else 0.0125

        def make_6x2_ring(center_pt, half_w, half_h, fwd_bow_amt=0.0):
            # Returns 12 verts in continuous perimeter order:
            #   0..5: top row from inner (-lat) to outer (+lat)
            #   6..11: bottom row from outer (+lat) to inner (-lat)
            ring = []
            for c in range(6):
                u = -1.0 + 2.0 * (c / 5.0)
                arch = 0.0038 * (1.0 - u * u * 0.72)
                bow = fwd_bow_amt * (1.0 - u * u * 0.65)
                ring.append(center_pt + lat * (u * half_w) + fwd * bow + up * (half_h + arch))
            for c in range(6):
                u = 1.0 - 2.0 * (c / 5.0)
                bow = fwd_bow_amt * (1.0 - u * u * 0.65)
                ring.append(center_pt + lat * (u * half_w) + fwd * bow + up * (-half_h))
            return ring

        palm_base = Vector((wrist_pos.x, wrist_pos.y - paw_len * (0.36 if is_hind else 0.30), paw_h * 1.15))
        pts_r1 = make_6x2_ring(palm_base, paw_half_w * 0.88, paw_h * 0.88, fwd_bow_amt=0.003)

        # Align wrist_loop to pts_r1 cleanly
        best_perm = None
        best_cost = 1e18
        for rev in (False, True):
            wl = list(reversed(wrist_loop)) if rev else list(wrist_loop)
            for shift in range(12):
                cost = sum((wl[(j + shift) % 12].co - pts_r1[j]).length_squared for j in range(12))
                if cost < best_cost:
                    best_cost = cost
                    best_perm = [wl[(j + shift) % 12] for j in range(12)]

        r1 = [bm.verts.new(p) for p in pts_r1]
        tag_verts(r1, limb_reg)
        for j in range(12):
            jn = (j + 1) % 12
            bm.faces.new((best_perm[j], best_perm[jn], r1[jn], r1[j]))

        knuckle_pos = Vector((palm_base.x, palm_base.y - paw_len * 0.70, paw_h * 0.76))
        pts_r2 = make_6x2_ring(knuckle_pos, paw_half_w * 1.08, paw_h * 0.66, fwd_bow_amt=0.008)
        r2 = [bm.verts.new(p) for p in pts_r2]
        tag_verts(r2, limb_reg)
        for j in range(12):
            jn = (j + 1) % 12
            bm.faces.new((r1[j], r1[jn], r2[jn], r2[j]))

        # Create 5 front bay quads across r2: top[f]=r2[f], top[f+1]=r2[f+1], bot[f+1]=r2[11-(f+1)], bot[f]=r2[11-f]
        bay_faces = []
        bay_bl_verts = []
        for f in range(5):
            v_tl = r2[f]
            v_tr = r2[f + 1]
            v_br = r2[11 - (f + 1)]
            v_bl = r2[11 - f]
            face = bm.faces.new((v_tl, v_bl, v_br, v_tr))
            bay_faces.append(face)
            bay_bl_verts.append(v_bl)

        # Inset each bay quad individually -> natural interdigital webbing & smooth knuckle transition
        bmesh.ops.inset_individual(
            bm,
            faces=bay_faces,
            thickness=0.0020,
            depth=0.0022,
            use_even_offset=True,
            use_relative_offset=False,
        )

        # 07.44B Digit anatomical specs: less star-shaped, more natural forward climbing fan + slight digit curvature
        if is_hind:
            digit_lengths = [0.028, 0.042, 0.049, 0.044, 0.032]
            digit_spreads = [-0.30, -0.11, 0.02, 0.16, 0.34]
            digit_radii = [0.0044, 0.0048, 0.0051, 0.0047, 0.0042]
        else:
            digit_lengths = [0.024, 0.039, 0.047, 0.042, 0.030]
            digit_spreads = [-0.35, -0.13, 0.02, 0.17, 0.36]
            digit_radii = [0.0042, 0.0046, 0.0049, 0.0045, 0.0040]

        digit_chains = []
        for f, root_face in enumerate(bay_faces):
            digit_reg = f"_REG_{limb_key}_D{f + 1}"
            d_len = digit_lengths[f]
            spread_ang = digit_spreads[f] * side_sign
            d_rad = digit_radii[f]

            rot_z = Matrix.Rotation(spread_ang, 3, 'Z')
            d_dir = (rot_z @ fwd).normalized()
            d_lat = up.cross(d_dir).normalized()

            root_center = root_face.calc_center_median()
            cur_verts = list(root_face.verts)
            tag_verts(cur_verts, digit_reg)
            bm.faces.remove(root_face)

            def sort_quad_ccw(vlist, c_ref):
                return sorted(vlist, key=lambda v: math.atan2((v.co - c_ref).dot(up), (v.co - c_ref).dot(d_lat)))

            cur_ring = sort_quad_ccw(cur_verts, root_center)

            # Ventral UV seam tree from wrist cuff -> ventral palm -> ventral edge of each digit!
            # cur_ring[0] is lowest-left corner (~ -135 deg in d_lat/up plane)
            v_bl = bay_bl_verts[f]
            v_r1 = r1[11 - f]
            v_cuff = best_perm[11 - f]
            seam_vert_pairs.append((v_cuff, v_r1))
            seam_vert_pairs.append((v_r1, v_bl))
            # Find inset corner nearest v_bl (on ventral edge) to bridge cleanly without touching dorsal palm
            ventral_root_v = min(cur_ring, key=lambda cv: (cv.co - v_bl.co).length_squared)
            seam_vert_pairs.append((v_bl, ventral_root_v))
            ventral_idx = cur_ring.index(ventral_root_v)

            # 4 phalanx stations: knuckle pad -> proximal phalanx -> middle joint swell -> middle -> fleshy claw sheath
            phalanges = [
                (0.24, +0.0024, 1.00),  # Knuckle / proximal phalanx swell
                (0.50, +0.0012, 0.88),  # Proximal-middle phalanx shaft
                (0.74, -0.0014, 0.88),  # 2nd knuckle swell curving down toward floor
                (1.00, -0.0042, 0.78),  # Distal toe pad sheathing keratin claw root cleanly
            ]

            prev_pos = root_center
            phalanx_centers = [root_center.copy()]
            for p_idx, (t_len, dz_arch, r_mul) in enumerate(phalanges):
                # Slight natural inward hook near outer/inner digits so fingers aren't stiffly straight
                curve_lat = -side_sign * (0.0022 * (t_len ** 1.6)) * (0.4 + 0.6 * abs(digit_spreads[f]))
                seg_pos = Vector((
                    root_center.x + d_dir.x * (d_len * t_len) + d_lat.x * curve_lat,
                    root_center.y + d_dir.y * (d_len * t_len) + d_lat.y * curve_lat,
                    max(0.0058, lerp(root_center.z, 0.0072, t_len) + dz_arch),
                ))
                rw = d_rad * r_mul * 1.12
                rh = d_rad * r_mul * 1.04
                c_pts = [
                    seg_pos + d_lat * rw + up * rh,
                    seg_pos - d_lat * rw + up * rh,
                    seg_pos - d_lat * rw - up * rh,
                    seg_pos + d_lat * rw - up * rh,
                ]
                new_ring_pts = sorted(c_pts, key=lambda p: math.atan2((p - seg_pos).dot(up), (p - seg_pos).dot(d_lat)))
                new_ring = [bm.verts.new(p) for p in new_ring_pts]
                tag_verts(new_ring, digit_reg)
                for q in range(4):
                    qn = (q + 1) % 4
                    bm.faces.new((cur_ring[q], cur_ring[qn], new_ring[qn], new_ring[q]))
                seam_vert_pairs.append((cur_ring[ventral_idx], new_ring[ventral_idx]))
                cur_ring = new_ring
                prev_pos = seg_pos
                phalanx_centers.append(seg_pos.copy())

            digit_chains.append({
                "digit_idx": f + 1,
                "centers": phalanx_centers,  # [root_center, p0(0.24), p1(0.50), p2(0.74), p3(1.00)]
                "dir": d_dir.copy(),
            })

            # Cap digit tip cleanly with a quad and extend seam onto ventral tip edge
            bm.faces.new((cur_ring[0], cur_ring[1], cur_ring[2], cur_ring[3]))
            seam_vert_pairs.append((cur_ring[ventral_idx], cur_ring[(ventral_idx + 1) % 4]))

            # Record claw mount transform seated 2.8 mm inside distal fleshy pad
            claw_dir = (d_dir + Vector((0.0, 0.0, -0.15))).normalized()
            digit_tip_transforms.append({
                "pos": prev_pos - d_dir * 0.0028 + Vector((0.0, 0.0, 0.0002)),
                "dir": claw_dir,
                "up": up,
                "scale": (0.0155 if is_hind else 0.0145) * (0.86 + 0.20 * (d_len / 0.050)),
                "limb_key": limb_key,
                "digit_idx": f + 1,
            })

        paw_landmarks[limb_key] = {
            "wrist_pos": wrist_pos.copy(),
            "palm_base": palm_base.copy(),
            "knuckle_pos": knuckle_pos.copy(),
            "digits": digit_chains,
        }

    # ==========================================================================
    # Construct Both Forelimbs (Crouched Flexed Elbow -> Muscular Forearm -> Paw)
    # ==========================================================================
    for side_left in (True, False):
        sx = 1.0 if side_left else -1.0
        limb_reg = "_REG_FL" if side_left else "_REG_FR"
        shoulder_loop = get_socket_loop_12(9, side_left)
        for j in range(12):
            seam_vert_pairs.append((shoulder_loop[j], shoulder_loop[(j + 1) % 12]))
        l_shoulder, m_idx = loft_loop_12(
            shoulder_loop,
            Vector((sx * 0.096, -0.042, 0.158)),
            Vector((sx * 0.35, 0.25, -0.88)),
            rx=0.038, rz=0.042, region_name=limb_reg,
        )
        l_elbow, m_idx = loft_loop_12(
            l_shoulder,
            Vector((sx * 0.104, +0.014, 0.096)),
            Vector((sx * 0.05, 0.15, -0.98)),
            rx=0.027, rz=0.030, medial_idx=m_idx, region_name=limb_reg,
        )
        l_forearm, m_idx = loft_loop_12(
            l_elbow,
            Vector((sx * 0.096, -0.038, 0.056)),
            Vector((-sx * 0.06, -0.58, -0.81)),
            rx=0.022, rz=0.024, medial_idx=m_idx, region_name=limb_reg,
        )
        wrist_pos = Vector((sx * 0.090, -0.078, 0.022))
        l_wrist, m_idx = loft_loop_12(
            l_forearm,
            wrist_pos,
            Vector((0.0, -0.45, -0.89)),
            rx=0.019, rz=0.016, medial_idx=m_idx, region_name=limb_reg,
        )
        build_paw_and_5_digits_clean(l_wrist, wrist_pos, sx, is_hind=False)

    # ==========================================================================
    # Construct Both Hindlimbs (Muscular Haunches -> Knee -> Shin -> Hock/Ankle -> Foot)
    # ==========================================================================
    for side_left in (True, False):
        sx = 1.0 if side_left else -1.0
        limb_reg = "_REG_HL" if side_left else "_REG_HR"
        hip_loop = get_socket_loop_12(16, side_left)
        for j in range(12):
            seam_vert_pairs.append((hip_loop[j], hip_loop[(j + 1) % 12]))
        l_thigh_upper, m_idx = loft_loop_12(
            hip_loop,
            Vector((sx * 0.104, +0.244, 0.146)),
            Vector((sx * 0.25, -0.42, -0.86)),
            rx=0.050, rz=0.058, region_name=limb_reg,
        )
        l_knee, m_idx = loft_loop_12(
            l_thigh_upper,
            Vector((sx * 0.108, +0.188, 0.096)),
            Vector((0.0, -0.10, -0.99)),
            rx=0.034, rz=0.038, medial_idx=m_idx, region_name=limb_reg,
        )
        l_shin, m_idx = loft_loop_12(
            l_knee,
            Vector((sx * 0.098, +0.258, 0.056)),
            Vector((-sx * 0.04, 0.62, -0.78)),
            rx=0.023, rz=0.026, medial_idx=m_idx, region_name=limb_reg,
        )
        ankle_pos = Vector((sx * 0.094, +0.284, 0.032))
        l_ankle, m_idx = loft_loop_12(
            l_shin,
            ankle_pos,
            Vector((0.0, -0.52, -0.85)),
            rx=0.020, rz=0.018, medial_idx=m_idx, region_name=limb_reg,
        )
        build_paw_and_5_digits_clean(l_ankle, ankle_pos, sx, is_hind=True)

    # Clean normals consistently outward
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

    # Authoritative landmark coordinates matching the crouched spine above
    # 07.44E: forward-focused nocturnal predator eyes + crocodilian downturned mouth line
    EYE_X = 0.0348
    EYE_Y = -0.296
    EYE_Z = 0.2325
    NOST_X = 0.0105
    NOST_Y = -0.356
    NOST_Z = 0.200
    NECK_CENTER_Z = 0.202
    JAW_HINGE = Vector((0.0, -0.244, 0.198))

    def upper_lip_z(y_val):
        # Taut, subtly wavy crocodilian mouth line dropping decisively toward posterior corner (zero smile)
        t_lip = max(0.0, min(1.0, (y_val + 0.352) / 0.080))
        wave = 0.0014 * math.sin(t_lip * math.pi * 2.6) * (1.0 - 0.4 * t_lip)
        return 0.1912 - 0.0025 * t_lip - 0.0085 * (t_lip ** 1.65) + wave

    # Carve only the interior palate vault behind the front snout (rings 1..2 interior k=6..10)
    # so Body keeps a smooth natural blunt nose tip while providing real depth behind upper teeth/palate.
    for ri in (0, 1, 2):
        for k in (5, 6, 7, 8, 9, 10, 11):
            v = rings[ri][k]
            p = v.co.copy()
            if k in (5, 11):
                p.z = min(p.z, upper_lip_z(p.y))
            elif ri in (1, 2):
                p.z = max(p.z, 0.2010 + (0.0035 if k in (7, 8, 9) else 0.0010))
                p.y += 0.0035
            else:
                # Ring 0: gentle rounded tuck under nose pad (avoid sharp duck-bill corner)
                p.z = max(p.z, 0.1930)
            v.co = p

    # ==========================================================================
    # Macro Anatomical Relief directly on Base Cage (Base Orbit Recess, Nostrils, Lip, Neck Folds, Flanks)
    # (Precise hooded upper eyelid overhang is sculpted post-Subsurf at ~2mm mesh resolution below!)
    # ==========================================================================
    bm.verts.ensure_lookup_table()
    for v in bm.verts:
        p = v.co
        # 1. Taut bony orbital socket & supraorbital brow ridge oriented ~43 deg forward
        for eye_sx in (1.0, -1.0):
            eye_c = Vector((eye_sx * EYE_X, EYE_Y, EYE_Z))
            d_eye = (p - eye_c)
            fwd_tilt = d_eye.y * 0.966 - d_eye.z * 0.259
            up_tilt = d_eye.y * 0.259 + d_eye.z * 0.966
            lat_d = d_eye.x * eye_sx
            r_socket = math.sqrt((lat_d / 0.0195) ** 2 + (fwd_tilt / 0.0205) ** 2 + (up_tilt / 0.0160) ** 2)
            if r_socket < 1.65:
                inward = Vector((-eye_sx * 0.72, 0.68, -0.06)).normalized()
                if r_socket < 0.95:
                    p += inward * (0.0135 * smoothstep(0.95, 0.10, r_socket))
                else:
                    # Bony upper/outer supraorbital ridge framing the shadowed socket
                    rim = math.sin(smoothstep(0.95, 1.65, r_socket) * math.pi)
                    brow_w = 0.45 + 0.55 * smoothstep(-0.004, 0.011, up_tilt)
                    p -= inward * (0.0032 * rim * brow_w)

        # 2. Tense, retracted crocodilian upper lip, leaner nasal bridge & deep downturned mouth corner
        if -0.352 <= p.y <= -0.296 and p.z > 0.204 and abs(p.x) < 0.034:
            # Slightly flatten plush nasal bridge for leaner predator snout tension
            w_bridge = smoothstep(-0.296, -0.312, p.y) * smoothstep(0.034, 0.008, abs(p.x)) * smoothstep(0.204, 0.214, p.z)
            p.z -= 0.0024 * w_bridge

        if -0.354 <= p.y <= -0.268 and 0.014 <= abs(p.x) <= 0.048:
            z_lip = upper_lip_z(p.y)
            dz_l = p.z - z_lip
            if -0.005 < dz_l < 0.010:
                w_lip = smoothstep(0.010, 0.0, max(0.0, dz_l)) * smoothstep(0.048, 0.020, abs(p.x))
                if dz_l > 0.0012:
                    # Tense retracted upper lip margin
                    p.x += math.copysign(0.0009 * w_lip, p.x)
                if -0.296 <= p.y <= -0.268 and abs(p.x) > 0.026:
                    # Deep downward crease at posterior mouth corner (zero smile)
                    p.z -= 0.0032 * smoothstep(-0.296, -0.280, p.y) * smoothstep(-0.266, -0.280, p.y)

        # 3. Sharper recessed oblique nostril slits on front-lateral nose pad
        for n_sx in (1.0, -1.0):
            nos_c = Vector((n_sx * NOST_X, NOST_Y, NOST_Z))
            dn = math.sqrt(((p.x - nos_c.x) / 0.0072) ** 2 + ((p.y - nos_c.y) / 0.0098) ** 2 + ((p.z - nos_c.z) / 0.0060) ** 2)
            if dn < 1.32:
                p += Vector((-n_sx * 0.18, 0.96, -0.22)).normalized() * (0.0056 * smoothstep(1.32, 0.15, dn))

        # 4. Non-uniform, oblique organic neck skin folds (eliminates v3 accordion rings)
        if -0.222 <= p.y <= -0.105:
            neck_env = math.sin(smoothstep(-0.222, -0.105, p.y) * math.pi)
            y_oblique = p.y - 0.022 * (1.0 - min(1.0, abs(p.x) / 0.065)) + 0.014 * ((p.z - NECK_CENTER_Z) / 0.05)
            # Four irregularly spaced organic troughs
            fold_offset = 0.0
            for fy, fsig, famp in [
                (-0.198, 0.0085, 0.0022),
                (-0.172, 0.0105, 0.0030),
                (-0.144, 0.0115, 0.0026),
                (-0.116, 0.0130, 0.0018),
            ]:
                fold_offset -= famp * math.exp(-((y_oblique - fy) / fsig) ** 2)
            lat_weight = smoothstep(0.055, -0.020, p.z - NECK_CENTER_Z) * 0.72 + 0.28
            radial = Vector((p.x, 0.0, p.z - NECK_CENTER_Z))
            if radial.length > 1e-4:
                p += radial.normalized() * (fold_offset * neck_env * lat_weight)

        # 5. Restrained, non-uniform flank drape on lateral torso silhouette
        if -0.04 <= p.y <= 0.20 and abs(p.x) > 0.036 and p.z < 0.265:
            flank_env = math.sin(smoothstep(-0.04, 0.20, p.y) * math.pi)
            warp_y = p.y + 0.018 * math.sin(p.z * 28.0 + abs(p.x) * 14.0)
            f_wave = math.sin(warp_y * 68.0 - p.z * 42.0) * 0.65 + math.sin(warp_y * 115.0 + p.z * 24.0) * 0.35
            p += Vector((math.copysign(1.0, p.x), 0.0, -0.15)).normalized() * (0.0014 * f_wave * flank_env)

        v.co = p

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

    # Mark exact topological UV seams directly on base cage before Subsurf
    # (Blender Subdivision Surface cleanly propagates edge seams without fragmenting islands!)
    bm.edges.ensure_lookup_table()
    pair_edge_lookup = {}
    for e in bm.edges:
        pair_edge_lookup[(e.verts[0], e.verts[1])] = e
        pair_edge_lookup[(e.verts[1], e.verts[0])] = e
    for va, vb in seam_vert_pairs:
        edge = pair_edge_lookup.get((va, vb))
        if edge is not None:
            edge.seam = True

    # Create Production Base Object -> Subsurf Level 2 -> Apply -> UV Unwrap cleanly
    mesh_body = bpy.data.meshes.new("Remanencia_BaseCreature_BodyMesh")
    bm.to_mesh(mesh_body)
    bm.free()

    body_obj = bpy.data.objects.new("Remanencia_BaseCreature_Body", mesh_body)
    prod_col.objects.link(body_obj)
    for rname in REGION_NAMES:
        body_obj.vertex_groups.new(name=rname)
    bpy.context.view_layer.objects.active = body_obj
    body_obj.select_set(True)

    # Smooth shading on all polygons
    for poly in mesh_body.polygons:
        poly.use_smooth = True

    # Apply Subdivision Level 2 for crisp, organic, rig-ready production topology (~28k quads)
    sub_prod = body_obj.modifiers.new(name="Subsurf_Prod", type='SUBSURF')
    sub_prod.levels = 2
    sub_prod.render_levels = 2
    sub_prod.boundary_smooth = 'PRESERVE_CORNERS'
    bpy.ops.object.modifier_apply(modifier=sub_prod.name)

    # Post-Subsurf taut orbital pocket (~2mm mesh resolution)
    # Keeps the coarse cranial rings recessed behind the forward-angled orbital rims.
    bm_post = body_obj.data
    for mv in bm_post.vertices:
        p = mv.co.copy()
        for eye_sx in (1.0, -1.0):
            eye_c = Vector((eye_sx * EYE_X, EYE_Y, EYE_Z))
            d_eye = p - eye_c
            fwd_tilt = d_eye.y * 0.966 - d_eye.z * 0.259
            up_tilt = d_eye.y * 0.259 + d_eye.z * 0.966
            lat_d = d_eye.x * eye_sx
            r_hood = math.sqrt((lat_d / 0.0195) ** 2 + (fwd_tilt / 0.0205) ** 2 + (up_tilt / 0.0170) ** 2)
            if r_hood < 1.45:
                inward = Vector((-eye_sx * 0.72, 0.68, -0.06)).normalized()
                w_lat = math.exp(-((lat_d / 0.0135) ** 2))
                w_bed = math.exp(-(((up_tilt + 0.0005) / 0.0080) ** 2)) * math.exp(-((fwd_tilt / 0.0115) ** 2))
                p += inward * (0.0058 * w_bed * w_lat)
        mv.co = p
    bm_post.update()

    # Merge two thin, taut, alert (32x8) peri-orbital skin rims directly into `Body`
    # Oriented ~43 deg forward for binocular nocturnal predator focus without droopy sleepy lids.
    bm_lid = bmesh.new()
    bm_lid.from_mesh(body_obj.data)
    lid_deform_layer = bm_lid.verts.layers.deform.verify()
    uv_seam_edge_pairs = []
    rim_3d_pts = []
    for eye_sx in (1.0, -1.0):
        eye_c = Vector((eye_sx * EYE_X, EYE_Y, EYE_Z))
        e_out = Vector((eye_sx * 0.72, -0.68, 0.06)).normalized()
        e_fwd_raw = Vector((0.0, -0.966, -0.259))
        e_fwd = (e_fwd_raw - e_out * e_fwd_raw.dot(e_out)).normalized()
        e_up = (e_fwd.cross(e_out) if eye_sx > 0 else e_out.cross(e_fwd)).normalized()
        if e_up.z < 0.0:
            e_up = -e_up

        n_seg = 32
        ring_specs = [
            (-0.0008, -0.0020, 0.0, 0.0),
            (0.0000, +0.0002, 0.0, 0.0),
            (0.45, +0.0004, +0.0002, +0.0000),
            (0.95, -0.0002, +0.0001, -0.0002),
            (1.45, -0.0012, 0.0, 0.0),
            (1.95, -0.0026, 0.0, 0.0),
            (2.45, -0.0044, 0.0, 0.0),
            (2.90, -0.0062, 0.0, 0.0),
        ]

        cuff_rings = []
        for j, (exp_mul, out_base, out_up_extra, out_lo_extra) in enumerate(ring_specs):
            r_verts = []
            for i in range(n_seg):
                ang = (i / n_seg) * 2.0 * math.pi
                c = math.cos(ang)
                s = math.sin(ang)
                f_ap = 0.0086 * c
                if s >= 0.0:
                    # Taut, wide-awake, tense upper orbital rim (zero sleepy droop)
                    u_ap = 0.0062 * (s ** 0.88)
                    lid_thick = 0.0011 + 0.0005 * s
                    ex_u = s * 1.05
                    extra_out = out_up_extra
                else:
                    u_ap = -0.0060 * ((-s) ** 0.92)
                    lid_thick = 0.0010 + 0.0003 * (-s)
                    ex_u = s * 0.95
                    extra_out = out_lo_extra

                r_sq = (f_ap / 0.0090) ** 2 + (u_ap / 0.0084) ** 2
                out_globe = 0.0074 * math.sqrt(max(0.0, 1.0 - min(0.95, r_sq)))

                expand = exp_mul if j <= 1 else (lid_thick * exp_mul)
                out_off = out_globe + out_base + extra_out

                ex_len = max(1e-6, math.hypot(c, ex_u))
                ex_f = c / ex_len
                ex_u_n = ex_u / ex_len

                pt = (
                    eye_c
                    + e_fwd * (f_ap + ex_f * expand)
                    + e_up * (u_ap + ex_u_n * expand)
                    + e_out * out_off
                )
                lv = bm_lid.verts.new(pt)
                lv[lid_deform_layer][reg_idx["_REG_HEAD"]] = 1.0
                r_verts.append(lv)
            cuff_rings.append(r_verts)

        lid_faces = []
        for j in range(len(cuff_rings) - 1):
            rA = cuff_rings[j]
            rB = cuff_rings[j + 1]
            for i in range(n_seg):
                inext = (i + 1) % n_seg
                lid_faces.append(bm_lid.faces.new((rA[i], rA[inext], rB[inext], rB[i])))

        bmesh.ops.recalc_face_normals(bm_lid, faces=lid_faces)
        avg_out_dot = sum(f.normal.dot(e_out) for f in lid_faces[n_seg:3 * n_seg]) / (2 * n_seg)
        if avg_out_dot < 0.0:
            bmesh.ops.reverse_faces(bm_lid, faces=lid_faces)

        for j in range(len(cuff_rings) - 1):
            uv_seam_edge_pairs.append((cuff_rings[j][16], cuff_rings[j + 1][16]))
        for rv in cuff_rings[:2]:
            for cv in rv:
                rim_3d_pts.append(cv.co.copy())

    bm_lid.edges.ensure_lookup_table()
    lid_edge_map = {}
    for e in bm_lid.edges:
        lid_edge_map[(e.verts[0], e.verts[1])] = e
        lid_edge_map[(e.verts[1], e.verts[0])] = e
    for va, vb in uv_seam_edge_pairs:
        edge = lid_edge_map.get((va, vb))
        if edge is not None:
            edge.seam = True

    bm_lid.to_mesh(body_obj.data)
    bm_lid.free()
    for poly in body_obj.data.polygons:
        poly.use_smooth = True
    body_obj.data.update()

    # Clean anatomical UV Unwrap preserving Subsurf-propagated seams (ZERO chopped tiny islands!)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.unwrap(method='ANGLE_BASED', margin=0.008)
    bpy.ops.uv.average_islands_scale()
    bpy.ops.uv.pack_islands(margin=0.008)
    bpy.ops.object.mode_set(mode='OBJECT')

    # Collect UV coordinates along ONLY the innermost 1-2mm cuff border (zero cranial/cheek vertices)
    eye_rim_uvs = []
    uv_act = body_obj.data.uv_layers.active.data
    for poly in body_obj.data.polygons:
        for li in poly.loop_indices:
            vco = body_obj.data.vertices[body_obj.data.loops[li].vertex_index].co
            if any((vco - rp).length_squared < 1e-8 for rp in rim_3d_pts):
                uvp = uv_act[li].uv
                eye_rim_uvs.append((float(uvp[0]), float(uvp[1])))

    # Assign Skin Material
    body_obj.data.materials.append(mats["skin"])

    # ==========================================================================
    # Build High-Poly Sculpt Copy (Subsurf +1 over Production Mesh + Crisp Organic Folds)
    # ==========================================================================
    high_mesh = body_obj.data.copy()
    high_mesh.name = "Remanencia_BaseCreature_HighSculptMesh"
    high_obj = bpy.data.objects.new("Remanencia_BaseCreature_HighSculpt", high_mesh)
    sculpt_col.objects.link(high_obj)

    bpy.context.view_layer.objects.active = high_obj
    body_obj.select_set(False)
    high_obj.select_set(True)

    sub_high = high_obj.modifiers.new(name="Subsurf_Sculpt", type='SUBSURF')
    sub_high.levels = 1
    sub_high.render_levels = 1
    bpy.ops.object.modifier_apply(modifier=sub_high.name)

    # Sculpt detailed multi-frequency anatomical skin folds, flank creases, facial details, & veins onto HighPoly
    hm = high_obj.data
    verts_co = np.empty(len(hm.vertices) * 3, dtype=np.float64)
    verts_nrm = np.empty(len(hm.vertices) * 3, dtype=np.float64)
    hm.vertices.foreach_get("co", verts_co)
    hm.vertices.foreach_get("normal", verts_nrm)
    P = verts_co.reshape(-1, 3)
    NRM = verts_nrm.reshape(-1, 3)

    x, y, z = P[:, 0], P[:, 1], P[:, 2]
    ax = np.abs(x)

    disp = np.zeros(len(P), dtype=np.float64)

    # A. Non-uniform, oblique organic neck skin folds (eliminates v3 accordion pattern)
    w_neck = np.clip((y + 0.228) / 0.024, 0.0, 1.0) * np.clip((-0.098 - y) / 0.026, 0.0, 1.0)
    w_neck *= np.clip((NECK_CENTER_Z + 0.056 - z) / 0.048, 0.18, 1.0)
    neck_warp = (fbm_2d(y * 18.0 + ax * 14.0, z * 18.0 - x * 10.0, octaves=3, seed=53) - 0.5) * 0.013
    y_neck_oblique = y - 0.022 * (1.0 - np.clip(ax / 0.065, 0.0, 1.0)) + 0.014 * ((z - NECK_CENTER_Z) / 0.05) + neck_warp
    neck_profile = np.zeros(len(P), dtype=np.float64)
    # Four staggered primary folds + subtle minor throat wrinkles (irregular spacing & depth)
    for fy, fsig, famp in [
        (-0.200, 0.0075, 0.0028),
        (-0.174, 0.0095, 0.0038),
        (-0.145, 0.0110, 0.0033),
        (-0.116, 0.0125, 0.0024),
        (-0.188, 0.0052, 0.0014),
        (-0.158, 0.0062, 0.0016),
    ]:
        trough = np.exp(-((y_neck_oblique - fy) / fsig) ** 2)
        neck_profile -= famp * trough
    # Slight puffy skin bulge between troughs
    neck_profile += 0.0009 * np.clip(1.0 + neck_profile / 0.0038, 0.0, 1.0)
    disp += w_neck * neck_profile

    # B. Draped oblique flank, rib, and belly skin folds (domain-warped, irregular, non-corrugated)
    w_flank = np.clip((y + 0.075) / 0.040, 0.0, 1.0) * np.clip((0.245 - y) / 0.045, 0.0, 1.0)
    w_flank *= np.clip((ax - 0.024) / 0.032, 0.0, 1.0) * np.clip((0.265 - z) / 0.055, 0.15, 1.0)
    flank_warp = (fbm_2d(y * 12.0 + ax * 10.0, z * 14.0, octaves=3, seed=89) - 0.5) * 2.2
    flank_coord = (y * 68.0 - z * 44.0) + flank_warp + 0.9 * np.sin(y * 14.0 + ax * 18.0)
    flank_folds = (-np.abs(np.sin(flank_coord)) ** 0.65 + 0.35) * (0.65 + 0.35 * np.sin(y * 23.0 + ax * 15.0))
    disp += w_flank * flank_folds * 0.0030

    # C. Shoulder / axilla & hip / groin compression folds (aligned to crouched limb sockets)
    d_sh = np.sqrt((ax - 0.088) ** 2 + (y + 0.026) ** 2 + (z - 0.158) ** 2)
    w_sh = np.clip(1.0 - d_sh / 0.080, 0.0, 1.0) ** 1.25
    sh_warp = (fbm_2d(y * 20.0, z * 20.0, octaves=2, seed=141) - 0.5) * 1.6
    disp += w_sh * (-np.abs(np.sin(d_sh * 135.0 + z * 18.0 + sh_warp)) ** 0.65 + 0.36) * 0.0032

    d_hip = np.sqrt((ax - 0.092) ** 2 + (y - 0.244) ** 2 + (z - 0.148) ** 2)
    w_hip = np.clip(1.0 - d_hip / 0.088, 0.0, 1.0) ** 1.25
    hip_warp = (fbm_2d(y * 18.0, z * 18.0, octaves=2, seed=173) - 0.5) * 1.6
    disp += w_hip * (-np.abs(np.sin(d_hip * 128.0 + y * 14.0 + hip_warp)) ** 0.65 + 0.36) * 0.0032

    # D. Muscular limb definition & restrained joint creases (elbow/wrist/knee/hock)
    for jx, jy, jz, jr in [
        (0.104, +0.014, 0.096, 0.036),  # flexed elbow
        (0.090, -0.078, 0.022, 0.022),  # wrist
        (0.108, +0.188, 0.096, 0.042),  # flexed knee
        (0.094, +0.282, 0.024, 0.024),  # hock/ankle
    ]:
        dj = np.sqrt((ax - jx) ** 2 + (y - jy) ** 2 + (z - jz) ** 2)
        wj = np.clip(1.0 - dj / jr, 0.0, 1.0) ** 1.3
        disp += wj * (-np.abs(np.sin((z - jz) * 175.0 + y * 65.0)) ** 0.68 + 0.32) * 0.0020

    # E. Very soft proximal tail root transition creases ONLY (no corrugated tail rings)
    w_tail_root = np.clip((y - 0.335) / 0.035, 0.0, 1.0) * np.clip((0.520 - y) / 0.140, 0.0, 1.0)
    tail_warp = (fbm_2d(y * 24.0, x * 24.0, octaves=2, seed=211) - 0.5) * 1.4
    disp += w_tail_root * (-np.abs(np.sin(y * 105.0 + tail_warp)) ** 0.75 + 0.30) * 0.0008

    # F. Crisp facial micro-details on HighPoly (slit nostrils, closed mouth + corners, upper/lower eyelid folds)
    for n_sx in (1.0, -1.0):
        # Oblique pinched nostril slit
        d_nos = np.sqrt(((x - n_sx * NOST_X) / 0.0055) ** 2 + ((y - NOST_Y) / 0.0080) ** 2 + ((z - NOST_Z) / 0.0048) ** 2)
        disp -= np.clip(1.0 - d_nos, 0.0, 1.0) ** 1.4 * 0.0042
        # Slightly raised nostril wing rim above/lateral
        nos_rim = np.exp(-((d_nos - 1.15) / 0.35) ** 2) * np.clip((z - NOST_Z + 0.003) / 0.006, 0.0, 1.0)
        disp += nos_rim * 0.0012

        # Restrained crease right along eyelid margin (no dark bruised halo around eye)
        dy_e = y - EYE_Y
        dz_e = z - EYE_Z
        fwd_hp = dy_e * 0.966 - dz_e * 0.259
        up_hp = dy_e * 0.259 + dz_e * 0.966
        lat_hp = x * n_sx - EYE_X
        d_lid = np.sqrt((lat_hp / 0.0145) ** 2 + (fwd_hp / 0.0155) ** 2 + (up_hp / 0.0105) ** 2)
        lid_groove = np.exp(-((d_lid - 0.88) / 0.16) ** 2)
        disp -= lid_groove * 0.0012

        # Restrained downturned mouth-corner crease (deepened for grim predator mouth line, zero smile)
        d_mc = np.sqrt(((x - n_sx * 0.032) / 0.010) ** 2 + ((y + 0.278) / 0.014) ** 2 + ((z - 0.180) / 0.008) ** 2)
        disp -= np.clip(1.0 - d_mc, 0.0, 1.0) ** 1.5 * 0.0028

    # G. Subtle dermal micro-pebble & restrained branching veins on flanks/neck/thighs
    micro = (fbm_2d(y * 38.0 + x * 24.0, z * 38.0 - x * 20.0, octaves=3, seed=108) - 0.5) * 0.0009
    vein_field = np.abs(fbm_2d(y * 9.5 + z * 4.5, ax * 12.0 + y * 3.0, octaves=3, seed=219) - 0.5)
    vein_ridge = np.clip(1.0 - vein_field / 0.040, 0.0, 1.0) * (w_flank * 0.75 + w_hip * 0.65)
    disp += micro + vein_ridge * 0.0012

    # Keep fingers/toes completely free of bake-cage distortion (smooth transition above wrists/ankles)
    no_digit_noise = np.clip((z - 0.030) / 0.028, 0.0, 1.0)
    P_new = P + NRM * (disp * no_digit_noise)[:, None]
    hm.vertices.foreach_set("co", P_new.ravel())
    hm.update()

    # ==========================================================================
    # Build 20 Individual Curved Keratin Claws (`Remanencia_BaseCreature_Claws`)
    # Uses pure quads along sheath + pure triangle fan caps at base & sharp tip (ZERO n-gons!)
    # ==========================================================================
    bm_claws = bmesh.new()
    claw_assignments = []
    for dt in digit_tip_transforms:
        origin = dt["pos"]
        c_dir = dt["dir"]
        c_up = dt["up"]
        c_scale = dt["scale"]
        t, right, up_l = make_ortho_frame(c_dir, c_up)
        v_start = len(bm_claws.verts)

        # 7 longitudinal rings x 8 radial verts -> curved keratin claw tapering to a true sharp point
        claw_rings = []
        steps = 7
        n_c = 8
        scale_r = c_scale / 0.0150
        for s in range(steps):
            u = s / (steps - 1)
            arc_fwd = u * c_scale
            arc_drop = (u ** 1.80) * c_scale * 0.44
            c_pt = origin + t * arc_fwd - up_l * arc_drop
            rx = lerp(0.0025, 0.00045, u ** 0.85) * scale_r
            rz = lerp(0.0031, 0.00050, u ** 0.90) * scale_r
            tang = (t - up_l * (0.44 * 1.80 * (u ** 0.80))).normalized()
            _, r_ax, u_ax = make_ortho_frame(tang, up_l)
            ring_v = []
            for k in range(n_c):
                ang = (k / n_c) * 2.0 * math.pi
                px = math.cos(ang) * rx
                pz = math.sin(ang) * rz
                if pz < 0:
                    px *= 0.80
                ring_v.append(bm_claws.verts.new(c_pt + r_ax * px + u_ax * pz))
            claw_rings.append(ring_v)

        for s in range(steps - 1):
            rA, rB = claw_rings[s], claw_rings[s + 1]
            for k in range(n_c):
                kn = (k + 1) % n_c
                bm_claws.faces.new((rA[k], rA[kn], rB[kn], rB[k]))

        # Base cap as pure triangles around base center vertex
        base_center_co = sum((v.co for v in claw_rings[0]), Vector((0, 0, 0))) / n_c
        v_base_c = bm_claws.verts.new(base_center_co)
        for k in range(n_c):
            kn = (k + 1) % n_c
            bm_claws.faces.new((v_base_c, claw_rings[0][kn], claw_rings[0][k]))

        # Sharp pointed keratin tip cap as pure triangles converging to apex vertex
        tip_tan = (t - up_l * (0.44 * 1.80)).normalized()
        tip_center_co = (sum((v.co for v in claw_rings[-1]), Vector((0, 0, 0))) / n_c) + tip_tan * (0.0014 * scale_r)
        v_tip_c = bm_claws.verts.new(tip_center_co)
        for k in range(n_c):
            kn = (k + 1) % n_c
            bm_claws.faces.new((v_tip_c, claw_rings[-1][k], claw_rings[-1][kn]))
        v_end = len(bm_claws.verts)
        claw_assignments.append({
            "v_start": v_start,
            "v_end": v_end,
            "limb_key": dt["limb_key"],
            "digit_idx": dt["digit_idx"],
        })

    bmesh.ops.recalc_face_normals(bm_claws, faces=bm_claws.faces)
    mesh_claws = bpy.data.meshes.new("Remanencia_BaseCreature_ClawsMesh")
    bm_claws.to_mesh(mesh_claws)
    bm_claws.free()
    for poly in mesh_claws.polygons:
        poly.use_smooth = True
    claws_obj = bpy.data.objects.new("Remanencia_BaseCreature_Claws", mesh_claws)
    prod_col.objects.link(claws_obj)
    claws_obj.data.materials.append(mats["claws"])

    # Clean UV unwrap on Claws
    bpy.ops.object.select_all(action='DESELECT')
    claws_obj.select_set(True)
    bpy.context.view_layer.objects.active = claws_obj
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=0.02)
    bpy.ops.object.mode_set(mode='OBJECT')

    # ==========================================================================
    # Build 2 Forward-Focusing Nocturnal Predator Eyes (`Remanencia_BaseCreature_Eyes`)
    # 07.44E: radius=0.0084m (16.8mm), direct forward-gaze polar UVs centered on pupil/iris
    # ==========================================================================
    bm_eyes = bmesh.new()
    uv_layer_eyes = bm_eyes.loops.layers.uv.verify()
    for eye_sx in (1.0, -1.0):
        eye_pos = Vector((eye_sx * EYE_X, EYE_Y, EYE_Z))
        eye_mat = (
            Matrix.Translation(eye_pos)
            @ Matrix.Rotation(eye_sx * 0.45, 4, 'Z')  # stronger forward predator convergence
            @ Matrix.Diagonal((0.90, 1.02, 0.96, 1.0))
        )
        ret = bmesh.ops.create_icosphere(
            bm_eyes,
            subdivisions=3,
            radius=0.0084,
            matrix=eye_mat,
        )
        eye_verts = set(ret["verts"])
        gaze = Vector((eye_sx * 0.24, -0.97, -0.03)).normalized()
        g_up_raw = Vector((0.0, 0.0, 1.0))
        g_up = (g_up_raw - gaze * g_up_raw.dot(gaze)).normalized()
        g_right = gaze.cross(g_up).normalized()

        for f in bm_eyes.faces:
            if f.verts[0] not in eye_verts:
                continue
            for loop in f.loops:
                d = (loop.vert.co - eye_pos)
                d = d.normalized() if d.length > 1e-8 else gaze
                du = d.dot(g_right)
                dv = d.dot(g_up)
                df = d.dot(gaze)
                if df >= 0.0:
                    u = 0.5 + du * 0.5
                    v_uv = 0.5 + dv * 0.5
                else:
                    r_p = math.hypot(du, dv)
                    if r_p > 1e-6:
                        u = 0.5 + (du / r_p) * 0.49
                        v_uv = 0.5 + (dv / r_p) * 0.49
                    else:
                        u, v_uv = 0.5, 0.99
                loop[uv_layer_eyes].uv = (u, v_uv)

    mesh_eyes = bpy.data.meshes.new("Remanencia_BaseCreature_EyesMesh")
    bm_eyes.to_mesh(mesh_eyes)
    bm_eyes.free()
    for poly in mesh_eyes.polygons:
        poly.use_smooth = True
    eyes_obj = bpy.data.objects.new("Remanencia_BaseCreature_Eyes", mesh_eyes)
    prod_col.objects.link(eyes_obj)
    eyes_obj.data.materials.append(mats["eyes"])

    # ==========================================================================
    # Helper: Pure Quad/Tri Caps & Anatomical Oral/Dental Builders (ZERO N-gons)
    # ==========================================================================
    def cap_ring_tri_fan(bm_t, ring_verts, center_co, flip=False):
        v_c = bm_t.verts.new(center_co)
        n_r = len(ring_verts)
        for idx in range(n_r):
            idx_n = (idx + 1) % n_r
            if flip:
                bm_t.faces.new((v_c, ring_verts[idx_n], ring_verts[idx]))
            else:
                bm_t.faces.new((v_c, ring_verts[idx], ring_verts[idx_n]))

    def finalize_simple_mesh(bm_t, mesh_name, obj_name, mat, parent_obj=None, offset=Vector((0, 0, 0)), subsurf_levels=0):
        bmesh.ops.recalc_face_normals(bm_t, faces=bm_t.faces)
        if offset.length_squared > 1e-12:
            for v in bm_t.verts:
                v.co -= offset
        m = bpy.data.meshes.new(mesh_name)
        bm_t.to_mesh(m)
        bm_t.free()
        for poly in m.polygons:
            poly.use_smooth = True
        o = bpy.data.objects.new(obj_name, m)
        prod_col.objects.link(o)
        o.data.materials.append(mat)
        if subsurf_levels > 0:
            bpy.ops.object.select_all(action='DESELECT')
            o.select_set(True)
            bpy.context.view_layer.objects.active = o
            sub = o.modifiers.new(name="Subsurf", type='SUBSURF')
            sub.levels = subsurf_levels
            sub.render_levels = subsurf_levels
            bpy.ops.object.modifier_apply(modifier=sub.name)
        bpy.ops.object.select_all(action='DESELECT')
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=0.02)
        bpy.ops.object.mode_set(mode='OBJECT')
        if parent_obj is not None:
            o.parent = parent_obj
        return o

    def add_tooth(bm_t, root_pt, tip_pt, rx_base, ry_base, curve_y=0.0012):
        # 5 axial rings x 8 radial verts -> pure quads + triangle cap at root and tip
        steps = 5
        n_r = 8
        axis = (tip_pt - root_pt)
        t_dir = axis.normalized()
        _, r_ax, f_ax = make_ortho_frame(t_dir, Vector((0, -1, 0)))
        rings_t = []
        for s in range(steps):
            u = s / (steps - 1)
            c_pt = vlerp(root_pt, tip_pt, u) + Vector((0.0, -curve_y * math.sin(u * math.pi), 0.0))
            rx = lerp(rx_base, rx_base * 0.24, u ** 1.25)
            ry = lerp(ry_base, ry_base * 0.22, u ** 1.30)
            rv = []
            for k in range(n_r):
                ang = (k / n_r) * 2.0 * math.pi
                rv.append(bm_t.verts.new(c_pt + r_ax * (math.cos(ang) * rx) + f_ax * (math.sin(ang) * ry)))
            rings_t.append(rv)
        for s in range(steps - 1):
            rA, rB = rings_t[s], rings_t[s + 1]
            for k in range(n_r):
                kn = (k + 1) % n_r
                bm_t.faces.new((rA[k], rA[kn], rB[kn], rB[k]))
        cap_ring_tri_fan(bm_t, rings_t[0], root_pt, flip=True)
        cap_ring_tri_fan(bm_t, rings_t[-1], tip_pt + t_dir * 0.0005, flip=False)

    def upper_gum_pt(u):
        # u in [-1, +1]: tucked strictly inside Body upper lip/cheek skin
        theta = u * (math.pi * 0.48)
        ax_x = math.sin(theta) * 0.0215
        ax_y = -0.337 + (1.0 - math.cos(theta)) * 0.052
        ax_z = upper_lip_z(ax_y) + 0.0062
        return Vector((ax_x, ax_y, ax_z))

    def lower_gum_pt(u):
        # Strictly inside LowerJaw's scooped inner basin (max x=0.0182 vs jaw rx=0.0218..0.0252)
        theta = u * (math.pi * 0.48)
        ax_x = math.sin(theta) * 0.0182
        ax_y = -0.332 + (1.0 - math.cos(theta)) * 0.050
        ax_z = lerp(0.1862, 0.1844, abs(u) ** 1.3)
        return Vector((ax_x, ax_y, ax_z))

    def build_horseshoe_gum_and_palate(bm_t, is_upper):
        # Builds a unified 19-segment curved horseshoe gum ridge strictly inside Body/LowerJaw skin
        n_arc = 19
        n_prof = 8
        gum_rx = 0.0028 if is_upper else 0.0027
        gum_rz = 0.0028 if is_upper else 0.0028
        arch_rings = []
        for a in range(n_arc):
            u = -1.0 + 2.0 * (a / (n_arc - 1))  # -1 left rear .. 0 snout .. +1 right rear
            theta = u * (math.pi * 0.48)
            center_p = upper_gum_pt(u) if is_upper else lower_gum_pt(u)
            out_dir = Vector((math.sin(theta), -math.cos(theta) * 0.65, 0.0)).normalized()
            up_dir = Vector((0.0, 0.0, 1.0))
            rv = []
            for k in range(n_prof):
                ang = (k / n_prof) * 2.0 * math.pi
                px = math.cos(ang) * gum_rx
                pz = math.sin(ang) * gum_rz
                rv.append(bm_t.verts.new(center_p + out_dir * px + up_dir * pz))
            arch_rings.append(rv)
        for a in range(n_arc - 1):
            rA, rB = arch_rings[a], arch_rings[a + 1]
            for k in range(n_prof):
                kn = (k + 1) % n_prof
                bm_t.faces.new((rA[k], rA[kn], rB[kn], rB[k]))
        cap_ring_tri_fan(bm_t, arch_rings[0], sum((v.co for v in arch_rings[0]), Vector((0, 0, 0))) / n_prof, flip=True)
        cap_ring_tri_fan(bm_t, arch_rings[-1], sum((v.co for v in arch_rings[-1]), Vector((0, 0, 0))) / n_prof, flip=False)

        # Palate dome / mandibular floor plate contained strictly within dental arch (ZERO corner leaks!)
        n_pal = 10
        pal_rings = []
        for i in range(n_pal):
            t = i / (n_pal - 1)
            y_p = lerp(-0.335 if is_upper else -0.328, -0.282 if is_upper else -0.254, t)
            w_p = lerp(0.010 if is_upper else 0.008, 0.0185 if is_upper else 0.0175, math.sin(t * math.pi * 0.65 + 0.25))
            z_p = (upper_lip_z(y_p) + 0.0080) if is_upper else lerp(0.1842, 0.1920, t ** 1.35)
            h_p = 0.0020 if is_upper else 0.0026
            rv = []
            for k in range(8):
                ang = (k / 8) * 2.0 * math.pi
                rv.append(bm_t.verts.new(Vector((math.cos(ang) * w_p, y_p, z_p + math.sin(ang) * h_p))))
            pal_rings.append(rv)
        for i in range(n_pal - 1):
            rA, rB = pal_rings[i], pal_rings[i + 1]
            for k in range(8):
                kn = (k + 1) % 8
                bm_t.faces.new((rA[k], rA[kn], rB[kn], rB[k]))
        cap_ring_tri_fan(bm_t, pal_rings[0], Vector((0.0, -0.336 if is_upper else -0.330, (upper_lip_z(-0.336) + 0.0076) if is_upper else 0.1840)), flip=True)
        cap_ring_tri_fan(bm_t, pal_rings[-1], Vector((0.0, -0.280 if is_upper else -0.252, (upper_lip_z(-0.280) + 0.0076) if is_upper else 0.1920)), flip=False)

    # ==========================================================================
    # Build Independent Articulable Lower Mandible (`Remanencia_BaseCreature_LowerJaw`)
    # Pivot placed strictly at posterior TMJ hinge (`JAW_HINGE`)
    # Posterior ramus tucked inside cheek/throat so closed & open states show no side step.
    # ==========================================================================
    bm_jaw = bmesh.new()
    N_JAW = 12
    jaw_specs = [
        # (center_pt, rx, rz_top, rz_bot, scoop_top) - grim downward-sloping mouth line, zero smile
        (Vector((0.0, -0.340, 0.1840)), 0.0180, 0.0082, 0.0108, 0.0055),  # 0: Chin tip sealing under upper snout
        (Vector((0.0, -0.324, 0.1830)), 0.0218, 0.0088, 0.0122, 0.0105),  # 1: Anterior symphysis (clears peeking upper teeth)
        (Vector((0.0, -0.302, 0.1820)), 0.0246, 0.0094, 0.0128, 0.0115),  # 2: Mid mandible (downturned)
        (Vector((0.0, -0.280, 0.1845)), 0.0252, 0.0105, 0.0130, 0.0120),  # 3: Posterior mouth corner (deepened scoop)
        (Vector((0.0, -0.258, 0.1935)), 0.0250, 0.0130, 0.0125, 0.0105),  # 4: Ascending ramus tucked inside skull
        (Vector((0.0, -0.242, 0.1985)), 0.0215, 0.0125, 0.0115, 0.0000),  # 5: Posterior hinge core (at JAW_HINGE)
        (Vector((0.0, -0.224, 0.2000)), 0.0155, 0.0100, 0.0100, 0.0000),  # 6: Rounded TMJ rear tucked in throat
    ]
    jaw_rings = []
    n_j = len(jaw_specs)
    for i, (pos, rx, rzt, rzb, scoop) in enumerate(jaw_specs):
        tan = (jaw_specs[1][0] - pos) if i == 0 else ((pos - jaw_specs[i - 1][0]) if i == n_j - 1 else (jaw_specs[i + 1][0] - jaw_specs[i - 1][0]))
        t_j, right_j, up_j = make_ortho_frame(tan, Vector((0, 0, 1)))
        rv = []
        for k in range(N_JAW):
            ang = (k / N_JAW) * 2.0 * math.pi
            sx_k = math.sin(ang)
            cz_k = math.cos(ang)
            rz = rzt if cz_k >= 0.0 else rzb
            px = sx_k * rx
            pz = cz_k * rz
            if cz_k > 0.20 and abs(sx_k) < 0.86:
                # Deeply scoop mandibular floor inside lip rims so LowerOral/Tongue/Teeth sit cleanly exposed
                pz -= scoop * ((cz_k - 0.20) / 0.80) * (1.0 - (abs(sx_k) / 0.86) ** 2)
            rv.append(bm_jaw.verts.new(pos + right_j * px + up_j * pz))
        jaw_rings.append(rv)

    for i in range(n_j - 1):
        rA, rB = jaw_rings[i], jaw_rings[i + 1]
        for k in range(N_JAW):
            kn = (k + 1) % N_JAW
            bm_jaw.faces.new((rA[k], rA[kn], rB[kn], rB[k]))

    # Quad/tri caps on chin front & TMJ rear (zero n-gons)
    cap_ring_tri_fan(bm_jaw, jaw_rings[0], Vector((0.0, -0.344, 0.1840)), flip=False)
    cap_ring_tri_fan(bm_jaw, jaw_rings[-1], Vector((0.0, -0.218, 0.1995)), flip=True)
    bmesh.ops.recalc_face_normals(bm_jaw, faces=bm_jaw.faces)

    # Mark clean ventral chin/throat UV seam along k=6 (bottom center) before shifting to local hinge coords
    jaw_seam_pairs = [(jaw_rings[i][6], jaw_rings[i + 1][6]) for i in range(n_j - 1)]
    bm_jaw.edges.ensure_lookup_table()
    j_lookup = {}
    for e in bm_jaw.edges:
        j_lookup[(e.verts[0], e.verts[1])] = e
        j_lookup[(e.verts[1], e.verts[0])] = e
    for va, vb in jaw_seam_pairs:
        je = j_lookup.get((va, vb))
        if je is not None:
            je.seam = True

    # Convert LowerJaw mesh vertices into JAW_HINGE local coordinates BEFORE Subsurf
    for v in bm_jaw.verts:
        v.co -= JAW_HINGE

    mesh_jaw = bpy.data.meshes.new("Remanencia_BaseCreature_LowerJawMesh")
    bm_jaw.to_mesh(mesh_jaw)
    bm_jaw.free()
    for poly in mesh_jaw.polygons:
        poly.use_smooth = True

    lower_jaw_obj = bpy.data.objects.new("Remanencia_BaseCreature_LowerJaw", mesh_jaw)
    prod_col.objects.link(lower_jaw_obj)
    lower_jaw_obj.location = JAW_HINGE.copy()
    lower_jaw_obj.data.materials.append(mats["jaw_skin"])

    bpy.ops.object.select_all(action='DESELECT')
    lower_jaw_obj.select_set(True)
    bpy.context.view_layer.objects.active = lower_jaw_obj
    sub_jaw = lower_jaw_obj.modifiers.new(name="Subsurf_Jaw", type='SUBSURF')
    sub_jaw.levels = 2
    sub_jaw.render_levels = 2
    bpy.ops.object.modifier_apply(modifier=sub_jaw.name)

    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.unwrap(method='ANGLE_BASED', margin=0.015)
    bpy.ops.uv.average_islands_scale()
    bpy.ops.uv.pack_islands(margin=0.015)
    bpy.ops.object.mode_set(mode='OBJECT')

    # High-poly sculpt copy for LowerJaw (for clean 1024x1024 Cycles skin bake matching Body)
    high_jaw_mesh = lower_jaw_obj.data.copy()
    high_jaw_mesh.name = "Remanencia_BaseCreature_LowerJawHighMesh"
    high_jaw_obj = bpy.data.objects.new("Remanencia_BaseCreature_LowerJawHigh", high_jaw_mesh)
    sculpt_col.objects.link(high_jaw_obj)
    high_jaw_obj.location = JAW_HINGE.copy()
    bpy.ops.object.select_all(action='DESELECT')
    high_jaw_obj.select_set(True)
    bpy.context.view_layer.objects.active = high_jaw_obj
    sub_hj = high_jaw_obj.modifiers.new(name="Subsurf_HighJaw", type='SUBSURF')
    sub_hj.levels = 1
    sub_hj.render_levels = 1
    bpy.ops.object.modifier_apply(modifier=sub_hj.name)
    hj_co = np.empty(len(high_jaw_mesh.vertices) * 3, dtype=np.float64)
    hj_nrm = np.empty(len(high_jaw_mesh.vertices) * 3, dtype=np.float64)
    high_jaw_mesh.vertices.foreach_get("co", hj_co)
    high_jaw_mesh.vertices.foreach_get("normal", hj_nrm)
    PJ = hj_co.reshape(-1, 3)
    NJ = hj_nrm.reshape(-1, 3)
    jy_w = PJ[:, 1] + JAW_HINGE.y
    jz_w = PJ[:, 2] + JAW_HINGE.z
    w_chin_folds = np.clip((jy_w + 0.320) / 0.020, 0.0, 1.0) * np.clip((-0.240 - jy_w) / 0.020, 0.0, 1.0)
    w_chin_folds *= np.clip((0.184 - jz_w) / 0.012, 0.0, 1.0)
    jaw_micro = (fbm_2d(PJ[:, 1] * 40.0 + PJ[:, 0] * 24.0, PJ[:, 2] * 40.0, octaves=3, seed=409) - 0.5) * 0.0008
    jaw_creases = (-np.abs(np.sin(jy_w * 115.0 + np.abs(PJ[:, 0]) * 35.0)) ** 0.72 + 0.35) * 0.0016 * w_chin_folds
    PJ_new = PJ + NJ * (jaw_micro + jaw_creases)[:, None]
    high_jaw_mesh.vertices.foreach_set("co", PJ_new.ravel())
    high_jaw_mesh.update()

    # ==========================================================================
    # Build Upper/Lower Oral Cavities, Tongue, & Mammalian/Rodent-Like Incisors
    # ==========================================================================
    bm_up_oral = bmesh.new()
    build_horseshoe_gum_and_palate(bm_up_oral, is_upper=True)
    upper_oral_obj = finalize_simple_mesh(
        bm_up_oral, "Remanencia_BaseCreature_UpperOralMesh", "Remanencia_BaseCreature_UpperOral", mats["oral"]
    )

    bm_up_teeth = bmesh.new()
    # 07.44H: 11 pairs (22) higher-volume bone-crushing teeth with tight ~1mm neighbor spacing
    upper_t_specs = [
        # (t, peek_drop_below_lip, rx, ry)
        (0.09, 0.0020, 0.0025, 0.0024),  # 1. wide front incisor
        (0.18, 0.0018, 0.0024, 0.0024),  # 2. lateral incisor
        (0.27, 0.0024, 0.0026, 0.0026),  # 3. pre-canine
        (0.36, 0.0035, 0.0031, 0.0032),  # 4. dominant robust mammalian canine
        (0.47, 0.0021, 0.0025, 0.0028),  # 5. post-canine (subtle functional diastema behind canine)
        (0.56, 0.0027, 0.0027, 0.0031),  # 6. broad premolar
        (0.65, 0.0022, 0.0026, 0.0030),  # 7. dense premolar
        (0.74, 0.0027, 0.0028, 0.0032),  # 8. broad carnassial-like lateral tooth
        (0.82, 0.0021, 0.0026, 0.0030),  # 9. lateral
        (0.89, 0.0018, 0.0024, 0.0028),  # 10. rear lateral
        (0.96, 0.0015, 0.0022, 0.0025),  # 11. posterior corner
    ]
    for sx_t in (1.0, -1.0):
        for t_pos, peek_drop, rx_t, ry_t in upper_t_specs:
            g = upper_gum_pt(sx_t * t_pos)
            root_pt = g + Vector((0.0, 0.0, +0.0024))
            out_lean = lerp(0.0016, 0.0036, math.sin(t_pos * math.pi))
            tip_pt = Vector((g.x + sx_t * out_lean, g.y - 0.0004, upper_lip_z(g.y) - peek_drop))
            add_tooth(bm_up_teeth, root_pt, tip_pt, rx_t, ry_t, curve_y=0.0004)
    upper_teeth_obj = finalize_simple_mesh(
        bm_up_teeth, "Remanencia_BaseCreature_UpperTeethMesh", "Remanencia_BaseCreature_UpperTeeth", mats["teeth"]
    )

    bm_low_oral = bmesh.new()
    build_horseshoe_gum_and_palate(bm_low_oral, is_upper=False)
    lower_oral_obj = finalize_simple_mesh(
        bm_low_oral, "Remanencia_BaseCreature_LowerOralMesh", "Remanencia_BaseCreature_LowerOral",
        mats["oral"], parent_obj=lower_jaw_obj, offset=JAW_HINGE
    )

    bm_low_teeth = bmesh.new()
    # 07.44H: 11 pairs (22) fuller-volume robust lower teeth filling LowerOral cleanly (~1mm gaps)
    lower_t_specs = [
        # (t, crown_height_above_gum_center, rx, ry)
        (0.09, 0.0056, 0.0024, 0.0024),  # 1. tight front incisor
        (0.18, 0.0054, 0.0024, 0.0024),  # 2. lateral incisor
        (0.28, 0.0074, 0.0029, 0.0030),  # 3. dominant lower canine
        (0.39, 0.0056, 0.0025, 0.0028),  # 4. post-canine (slight diastema for upper canine)
        (0.48, 0.0062, 0.0026, 0.0031),  # 5. broad premolar
        (0.57, 0.0056, 0.0026, 0.0030),  # 6. premolar
        (0.66, 0.0062, 0.0027, 0.0032),  # 7. broad mid-lateral
        (0.74, 0.0055, 0.0026, 0.0030),  # 8. lateral
        (0.82, 0.0051, 0.0025, 0.0028),  # 9. rear lateral
        (0.89, 0.0048, 0.0024, 0.0026),  # 10. posterior
        (0.95, 0.0044, 0.0022, 0.0024),  # 11. corner posterior
    ]
    for sx_t in (1.0, -1.0):
        for t_pos, crown_h, rx_t, ry_t in lower_t_specs:
            g = lower_gum_pt(sx_t * t_pos)
            root_pt = g + Vector((0.0, 0.0, -0.0020))
            tip_pt = Vector((g.x - sx_t * 0.0002, g.y - 0.0002, g.z + crown_h))
            add_tooth(bm_low_teeth, root_pt, tip_pt, rx_t, ry_t, curve_y=0.0004)
    lower_teeth_obj = finalize_simple_mesh(
        bm_low_teeth, "Remanencia_BaseCreature_LowerTeethMesh", "Remanencia_BaseCreature_LowerTeeth",
        mats["teeth"], parent_obj=lower_jaw_obj, offset=JAW_HINGE
    )

    bm_tongue = bmesh.new()
    tongue_specs = [
        (-0.320, 0.1872, 0.0066, 0.0026),
        (-0.310, 0.1886, 0.0098, 0.0036),
        (-0.296, 0.1895, 0.0118, 0.0042),
        (-0.280, 0.1896, 0.0124, 0.0045),
        (-0.262, 0.1888, 0.0118, 0.0045),
    ]
    t_rings = []
    for yt, zt, wt, ht in tongue_specs:
        rv = []
        for k in range(10):
            ang = (k / 10) * 2.0 * math.pi
            sx_k = math.sin(ang)
            cz_k = math.cos(ang)
            px = sx_k * wt
            pz = zt + cz_k * ht
            if cz_k > 0.5 and abs(sx_k) < 0.45:
                pz -= 0.0010  # subtle central tongue sulcus
            rv.append(bm_tongue.verts.new(Vector((px, yt, pz))))
        t_rings.append(rv)
    for i in range(len(t_rings) - 1):
        rA, rB = t_rings[i], t_rings[i + 1]
        for k in range(10):
            kn = (k + 1) % 10
            bm_tongue.faces.new((rA[k], rA[kn], rB[kn], rB[k]))
    cap_ring_tri_fan(bm_tongue, t_rings[0], Vector((0.0, -0.324, 0.1842)), flip=False)
    cap_ring_tri_fan(bm_tongue, t_rings[-1], Vector((0.0, -0.258, 0.1862)), flip=True)
    tongue_obj = finalize_simple_mesh(
        bm_tongue, "Remanencia_BaseCreature_TongueMesh", "Remanencia_BaseCreature_Tongue",
        mats["tongue"], parent_obj=lower_jaw_obj, offset=JAW_HINGE, subsurf_levels=1
    )

    # Compute ground placement so lowest foot/claw vertex sits cleanly at Z = 0.000
    min_z = min(
        min(v.co.z for v in body_obj.data.vertices),
        min(v.co.z for v in claws_obj.data.vertices),
    )
    if abs(min_z) > 1e-6:
        for obj in (body_obj, high_obj, claws_obj, eyes_obj, upper_oral_obj, upper_teeth_obj):
            for v in obj.data.vertices:
                v.co.z -= min_z
            obj.data.update()
        # Shift LowerJaw (and its HighPoly) object locations cleanly so its hinge stays locked to the skull!
        lower_jaw_obj.location.z -= min_z
        high_jaw_obj.location.z -= min_z

    dz_shift = Vector((0.0, 0.0, -min_z))
    for pl in paw_landmarks.values():
        pl["wrist_pos"] = pl["wrist_pos"] + dz_shift
        pl["palm_base"] = pl["palm_base"] + dz_shift
        pl["knuckle_pos"] = pl["knuckle_pos"] + dz_shift
        for dc in pl["digits"]:
            dc["centers"] = [c + dz_shift for c in dc["centers"]]

    rig_landmarks = {
        "min_z": float(min_z),
        "region_names": list(REGION_NAMES),
        "axial_centers": [spec[0] + dz_shift for spec in axial_specs],
        "eye_L": Vector((EYE_X, EYE_Y, EYE_Z)) + dz_shift,
        "eye_R": Vector((-EYE_X, EYE_Y, EYE_Z)) + dz_shift,
        "jaw_hinge": Vector((JAW_HINGE.x, JAW_HINGE.y, JAW_HINGE.z)) + dz_shift,
        "jaw_chin": Vector((0.0, -0.344, 0.1840)) + dz_shift,
        "forelimb_joints": {
            ("L" if sx > 0 else "R"): {
                "scapula": Vector((sx * 0.044, -0.052, 0.214)) + dz_shift,
                "shoulder": Vector((sx * 0.094, -0.042, 0.160)) + dz_shift,
                "elbow": Vector((sx * 0.104, +0.014, 0.096)) + dz_shift,
                "wrist": Vector((sx * 0.090, -0.078, 0.022)) + dz_shift,
            }
            for sx in (1.0, -1.0)
        },
        "hindlimb_joints": {
            ("L" if sx > 0 else "R"): {
                "hip": Vector((sx * 0.050, +0.238, 0.194)) + dz_shift,
                "thigh": Vector((sx * 0.102, +0.244, 0.148)) + dz_shift,
                "knee": Vector((sx * 0.108, +0.188, 0.096)) + dz_shift,
                "hock": Vector((sx * 0.098, +0.258, 0.056)) + dz_shift,
                "ankle": Vector((sx * 0.094, +0.284, 0.032)) + dz_shift,
            }
            for sx in (1.0, -1.0)
        },
        "paws": paw_landmarks,
        "claw_assignments": claw_assignments,
    }

    # Keep HighPoly excluded from FBX export (placed only in HighPoly_Sculpt collection)
    return {
        "body": body_obj,
        "high_body": high_obj,
        "claws": claws_obj,
        "eyes": eyes_obj,
        "lower_jaw": lower_jaw_obj,
        "high_jaw": high_jaw_obj,
        "upper_oral": upper_oral_obj,
        "upper_teeth": upper_teeth_obj,
        "lower_oral": lower_oral_obj,
        "lower_teeth": lower_teeth_obj,
        "tongue": tongue_obj,
        "jaw_hinge_shifted": Vector((JAW_HINGE.x, JAW_HINGE.y, JAW_HINGE.z - min_z)),
        "eye_rim_uvs": eye_rim_uvs,
        "rig_landmarks": rig_landmarks,
    }


# ==============================================================================
# 2. Cycles Texture Baking (Normal + AO) & Procedural PBR Synthesis (Albedo + Mask)
# ==============================================================================

def create_blender_materials():
    def make_mat(name, base_color, roughness=0.72):
        mat = bpy.data.materials.new(name=name)
        mat.use_nodes = True
        bsdf = mat.node_tree.nodes.get("Principled BSDF")
        if bsdf:
            bsdf.inputs["Base Color"].default_value = (*base_color, 1.0)
            bsdf.inputs["Roughness"].default_value = roughness
        return mat

    return {
        "skin": make_mat("M_Remanencia_BaseCreature_Skin", (0.76, 0.67, 0.63), roughness=0.72),
        "jaw_skin": make_mat("M_Remanencia_BaseCreature_LowerJawSkin", (0.76, 0.67, 0.63), roughness=0.72),
        "claws": make_mat("M_Remanencia_BaseCreature_Claws", (0.19, 0.16, 0.13), roughness=0.52),
        "eyes": make_mat("M_Remanencia_BaseCreature_Eyes", (0.015, 0.013, 0.012), roughness=0.42),
        "oral": make_mat("M_Remanencia_BaseCreature_OralCavity", (0.28, 0.14, 0.14), roughness=0.58),
        "tongue": make_mat("M_Remanencia_BaseCreature_Tongue", (0.50, 0.28, 0.28), roughness=0.48),
        "teeth": make_mat("M_Remanencia_BaseCreature_Teeth", (0.82, 0.78, 0.68), roughness=0.36),
    }


def bake_skin_pair(low_obj, high_obj, tex_size, out_albedo, out_normal, out_mask, out_ao_temp, prefix, eye_rim_uvs=None):
    os.makedirs(TEX_DIR, exist_ok=True)
    os.makedirs(os.path.dirname(out_ao_temp), exist_ok=True)

    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 32
    scene.cycles.use_adaptive_sampling = True
    scene.cycles.use_denoising = False

    if scene.world is None:
        scene.world = bpy.data.worlds.new("BakeWorld")
    scene.world.light_settings.ao_factor = 1.0
    scene.world.light_settings.distance = 0.018

    # Hide unrelated render objects during this isolated bake
    prev_hidden = {}
    for o in bpy.data.objects:
        prev_hidden[o] = o.hide_render
        o.hide_render = o not in (low_obj, high_obj)

    skin_mat = low_obj.data.materials[0]
    nt = skin_mat.node_tree
    tex_node = nt.nodes.new("ShaderNodeTexImage")

    img_normal = bpy.data.images.new(f"BakeNormal_{prefix}", width=tex_size, height=tex_size, alpha=False, float_buffer=False)
    img_normal.colorspace_settings.name = 'Non-Color'
    img_ao = bpy.data.images.new(f"BakeAO_{prefix}", width=tex_size, height=tex_size, alpha=False, float_buffer=False)
    img_ao.colorspace_settings.name = 'Non-Color'

    bpy.ops.object.select_all(action='DESELECT')
    high_obj.select_set(True)
    low_obj.select_set(True)
    bpy.context.view_layer.objects.active = low_obj

    tex_node.image = img_normal
    nt.nodes.active = tex_node
    scene.cycles.bake_type = 'NORMAL'
    scene.render.bake.use_selected_to_active = True
    scene.render.bake.cage_extrusion = 0.0042
    scene.render.bake.max_ray_distance = 0.014
    scene.render.bake.normal_space = 'TANGENT'
    scene.render.bake.margin = 16
    scene.render.bake.use_clear = True
    bpy.ops.object.bake(type='NORMAL')

    img_normal.filepath_raw = out_normal
    img_normal.file_format = 'PNG'
    img_normal.save()

    tex_node.image = img_ao
    nt.nodes.active = tex_node
    scene.cycles.bake_type = 'AO'
    scene.render.bake.use_selected_to_active = True
    scene.render.bake.cage_extrusion = 0.0042
    scene.render.bake.max_ray_distance = 0.014
    scene.render.bake.margin = 16
    scene.render.bake.use_clear = True
    bpy.ops.object.bake(type='AO')

    img_ao.filepath_raw = out_ao_temp
    img_ao.file_format = 'PNG'
    img_ao.save()

    nt.nodes.remove(tex_node)
    for o, was_hidden in prev_hidden.items():
        o.hide_render = was_hidden

    ao_arr = np.empty(tex_size * tex_size * 4, dtype=np.float32)
    img_ao.pixels.foreach_get(ao_arr)
    ao_raw = ao_arr.reshape(tex_size, tex_size, 4)[:, :, 0].astype(np.float64)
    ao_raw = np.clip(ao_raw, 0.38, 1.0)
    ao = (
        ao_raw
        + np.roll(ao_raw, 1, axis=0) + np.roll(ao_raw, -1, axis=0)
        + np.roll(ao_raw, 1, axis=1) + np.roll(ao_raw, -1, axis=1)
        + np.roll(np.roll(ao_raw, 1, axis=0), 1, axis=1) + np.roll(np.roll(ao_raw, -1, axis=0), -1, axis=1)
        + np.roll(np.roll(ao_raw, 1, axis=0), -1, axis=1) + np.roll(np.roll(ao_raw, -1, axis=0), 1, axis=1)
    ) / 9.0

    nrm_arr = np.empty(tex_size * tex_size * 4, dtype=np.float32)
    img_normal.pixels.foreach_get(nrm_arr)
    nrm_rgba = nrm_arr.reshape(tex_size, tex_size, 4).astype(np.float64)

    gy, gx = np.mgrid[0:tex_size, 0:tex_size].astype(np.float64)
    u = gx / tex_size
    v = gy / tex_size

    mottle_broad = fbm_2d(u * 12.0, v * 12.0, octaves=4, seed=47)
    mottle = fbm_2d(u * 26.0, v * 26.0, octaves=4, seed=71)
    pores = fbm_2d(u * 135.0, v * 135.0, octaves=3, seed=133)
    vein_f = np.abs(fbm_2d(u * 15.0 + mottle * 0.9, v * 13.5 + mottle_broad * 0.5, octaves=4, seed=311) - 0.5)
    veins = np.clip(1.0 - vein_f / 0.032, 0.0, 1.0) * smoothstep(0.46, 0.88, ao)

    dx_micro = (pores[:, np.r_[1:tex_size, tex_size - 1]] - pores[:, np.r_[0, 0:tex_size - 1]]) * 0.14
    dy_micro = (pores[np.r_[1:tex_size, tex_size - 1], :] - pores[np.r_[0, 0:tex_size - 1], :]) * 0.14
    nx_b = (nrm_rgba[:, :, 0] * 2.0 - 1.0) - dx_micro
    ny_b = (nrm_rgba[:, :, 1] * 2.0 - 1.0) - dy_micro
    nz_b = (nrm_rgba[:, :, 2] * 2.0 - 1.0)
    nlen = np.sqrt(nx_b * nx_b + ny_b * ny_b + nz_b * nz_b) + 1e-8
    nrm_out = np.empty((tex_size, tex_size, 4), dtype=np.float32)
    nrm_out[:, :, 0] = np.clip((nx_b / nlen) * 0.5 + 0.5, 0.0, 1.0)
    nrm_out[:, :, 1] = np.clip((ny_b / nlen) * 0.5 + 0.5, 0.0, 1.0)
    nrm_out[:, :, 2] = np.clip((nz_b / nlen) * 0.5 + 0.5, 0.0, 1.0)
    nrm_out[:, :, 3] = 1.0
    img_normal.pixels.foreach_set(nrm_out.ravel())
    img_normal.save()

    cavity = np.clip((0.92 - ao) / 0.42, 0.0, 1.0)
    deep_cavity = np.clip((0.68 - ao) / 0.42, 0.0, 1.0)
    albedo = np.zeros((tex_size, tex_size, 4), dtype=np.float32)

    base_r = 0.762 + (mottle_broad - 0.5) * 0.055 + (mottle - 0.5) * 0.060 + (pores - 0.5) * 0.022
    base_g = 0.678 + (mottle_broad - 0.5) * 0.046 + (mottle - 0.5) * 0.052 + (pores - 0.5) * 0.018
    base_b = 0.642 + (mottle_broad - 0.5) * 0.040 + (mottle - 0.5) * 0.044 + (pores - 0.5) * 0.016

    r = base_r * (1.0 - cavity * 0.30) + cavity * 0.51 * 0.30
    g = base_g * (1.0 - cavity * 0.38) + cavity * 0.38 * 0.38
    b = base_b * (1.0 - cavity * 0.39) + cavity * 0.35 * 0.39

    r = r * (1.0 - deep_cavity * 0.32) + deep_cavity * 0.32 * 0.32
    g = g * (1.0 - deep_cavity * 0.38) + deep_cavity * 0.21 * 0.38
    b = b * (1.0 - deep_cavity * 0.38) + deep_cavity * 0.20 * 0.38

    v_amt = veins * 0.18
    r = r * (1.0 - v_amt) + 0.57 * v_amt
    g = g * (1.0 - v_amt) + 0.58 * v_amt
    b = b * (1.0 - v_amt) + 0.65 * v_amt

    # Subtle 1-2mm irritated hairless-mammal skin rim strictly inside cuff UV island (zero bleed)
    eye_rim_mask = np.zeros((tex_size, tex_size), dtype=np.float64)
    if eye_rim_uvs:
        sigma_uv = 0.0016
        rad_uv = 0.0040
        u_pts = [p[0] for p in eye_rim_uvs]
        v_pts = [p[1] for p in eye_rim_uvs]
        c0 = max(0, int((min(u_pts) - rad_uv) * tex_size))
        c1 = min(tex_size, int((max(u_pts) + rad_uv) * tex_size) + 1)
        r0 = max(0, int((min(v_pts) - rad_uv) * tex_size))
        r1 = min(tex_size, int((max(v_pts) + rad_uv) * tex_size) + 1)
        if c1 > c0 and r1 > r0:
            su = u[r0:r1, c0:c1]
            sv = v[r0:r1, c0:c1]
            min_d2 = np.full_like(su, 1e9)
            for eu, ev in eye_rim_uvs:
                d2 = (su - eu) ** 2 + (sv - ev) ** 2
                np.minimum(min_d2, d2, out=min_d2)
            rim_w = np.exp(-min_d2 / (2.0 * (sigma_uv ** 2))) * (min_d2 <= (rad_uv ** 2))
            eye_rim_mask[r0:r1, c0:c1] = rim_w
            rim_blend = rim_w * 0.36
            r[r0:r1, c0:c1] = r[r0:r1, c0:c1] * (1.0 - rim_blend) + 0.44 * rim_blend
            g[r0:r1, c0:c1] = g[r0:r1, c0:c1] * (1.0 - rim_blend) + 0.24 * rim_blend
            b[r0:r1, c0:c1] = b[r0:r1, c0:c1] * (1.0 - rim_blend) + 0.24 * rim_blend

    albedo[:, :, 0] = np.clip(r, 0.0, 1.0)
    albedo[:, :, 1] = np.clip(g, 0.0, 1.0)
    albedo[:, :, 2] = np.clip(b, 0.0, 1.0)
    albedo[:, :, 3] = 1.0

    img_albedo = bpy.data.images.new(f"SkinAlbedo_{prefix}", width=tex_size, height=tex_size, alpha=True, float_buffer=False)
    img_albedo.colorspace_settings.name = 'sRGB'
    img_albedo.pixels.foreach_set(albedo.ravel())
    img_albedo.filepath_raw = out_albedo
    img_albedo.file_format = 'PNG'
    img_albedo.save()

    smoothness = np.clip(0.30 - cavity * 0.12 + (mottle - 0.5) * 0.045 + (pores - 0.5) * 0.025 + eye_rim_mask * 0.06, 0.16, 0.40)
    mask = np.zeros((tex_size, tex_size, 4), dtype=np.float32)
    mask[:, :, 0] = 0.0
    mask[:, :, 1] = np.clip(ao, 0.0, 1.0)
    mask[:, :, 2] = 0.0
    mask[:, :, 3] = smoothness

    img_mask = bpy.data.images.new(f"SkinMask_{prefix}", width=tex_size, height=tex_size, alpha=True, float_buffer=False)
    img_mask.colorspace_settings.name = 'Non-Color'
    img_mask.pixels.foreach_set(mask.ravel())
    img_mask.filepath_raw = out_mask
    img_mask.file_format = 'PNG'
    img_mask.save()

    bsdf = nt.nodes.get("Principled BSDF")
    if bsdf:
        n_alb = nt.nodes.new("ShaderNodeTexImage")
        n_alb.image = img_albedo
        nt.links.new(n_alb.outputs["Color"], bsdf.inputs["Base Color"])

        n_nrm_tex = nt.nodes.new("ShaderNodeTexImage")
        n_nrm_tex.image = img_normal
        n_nrm_map = nt.nodes.new("ShaderNodeNormalMap")
        nt.links.new(n_nrm_tex.outputs["Color"], n_nrm_map.inputs["Color"])
        nt.links.new(n_nrm_map.outputs["Normal"], bsdf.inputs["Normal"])


def link_existing_skin_textures(low_obj, out_albedo, out_normal):
    nt = low_obj.data.materials[0].node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    if not bsdf:
        return
    if os.path.exists(out_albedo):
        n_alb = nt.nodes.new("ShaderNodeTexImage")
        img_a = bpy.data.images.load(out_albedo, check_existing=True)
        img_a.colorspace_settings.name = 'sRGB'
        n_alb.image = img_a
        nt.links.new(n_alb.outputs["Color"], bsdf.inputs["Base Color"])
    if os.path.exists(out_normal):
        n_nrm_tex = nt.nodes.new("ShaderNodeTexImage")
        img_n = bpy.data.images.load(out_normal, check_existing=True)
        img_n.colorspace_settings.name = 'Non-Color'
        n_nrm_tex.image = img_n
        n_nrm_map = nt.nodes.new("ShaderNodeNormalMap")
        nt.links.new(n_nrm_tex.outputs["Color"], n_nrm_map.inputs["Color"])
        nt.links.new(n_nrm_map.outputs["Normal"], bsdf.inputs["Normal"])


def generate_predator_eye_textures(out_albedo, out_emission, size=512):
    os.makedirs(os.path.dirname(out_albedo), exist_ok=True)
    gy, gx = np.mgrid[0:size, 0:size].astype(np.float64)
    u = (gx + 0.5) / size - 0.5
    v = (gy + 0.5) / size - 0.5
    r = np.sqrt(u * u + v * v)
    ang = np.arctan2(v, u)

    # Radial iris fibers & subtle dark organic mottling
    fiber = fbm_2d(np.cos(ang) * 14.0 + r * 6.0, np.sin(ang) * 14.0 + r * 6.0, octaves=3, seed=607)
    fine_ray = 0.5 + 0.5 * np.sin(ang * 42.0 + fiber * 5.0)
    mottle = fbm_2d(u * 18.0, v * 18.0, octaves=3, seed=733)

    # Base murky bruised sclera (no white sclera!)
    col = np.zeros((size, size, 4), dtype=np.float32)
    col[:, :, 0] = 0.032 + (mottle - 0.5) * 0.014
    col[:, :, 1] = 0.023 + (mottle - 0.5) * 0.010
    col[:, :, 2] = 0.022 + (mottle - 0.5) * 0.010
    col[:, :, 3] = 1.0

    # Iris zone (murky nocturnal olive-amber-ochre) blended smoothly into dark limbal ring
    iris_mask = np.clip((0.275 - r) / 0.040, 0.0, 1.0)
    limbal = np.exp(-((r - 0.245) / 0.022) ** 2)
    iris_r = 0.24 + (fine_ray - 0.5) * 0.09 + (mottle - 0.5) * 0.05 - limbal * 0.19
    iris_g = 0.19 + (fine_ray - 0.5) * 0.07 + (mottle - 0.5) * 0.04 - limbal * 0.15
    iris_b = 0.11 + (fine_ray - 0.5) * 0.04 + (mottle - 0.5) * 0.03 - limbal * 0.09

    col[:, :, 0] = col[:, :, 0] * (1.0 - iris_mask) + np.clip(iris_r, 0.01, 0.45) * iris_mask
    col[:, :, 1] = col[:, :, 1] * (1.0 - iris_mask) + np.clip(iris_g, 0.01, 0.40) * iris_mask
    col[:, :, 2] = col[:, :, 2] * (1.0 - iris_mask) + np.clip(iris_b, 0.01, 0.30) * iris_mask

    # Slightly vertical-oval deep black predatory pupil at dead center
    r_pupil = np.sqrt((u / 0.088) ** 2 + (v / 0.142) ** 2)
    pupil_mask = np.clip((1.04 - r_pupil) / 0.10, 0.0, 1.0)
    col[:, :, 0] = col[:, :, 0] * (1.0 - pupil_mask) + 0.005 * pupil_mask
    col[:, :, 1] = col[:, :, 1] * (1.0 - pupil_mask) + 0.004 * pupil_mask
    col[:, :, 2] = col[:, :, 2] * (1.0 - pupil_mask) + 0.004 * pupil_mask

    img_e_alb = bpy.data.images.new("PredatorEyeAlbedo", width=size, height=size, alpha=False, float_buffer=False)
    img_e_alb.colorspace_settings.name = 'sRGB'
    img_e_alb.pixels.foreach_set(col.ravel())
    img_e_alb.filepath_raw = out_albedo
    img_e_alb.file_format = 'PNG'
    img_e_alb.save()

    # Restrained tapetum lucidum eyeshine confined to iris/inner pupil shimmer (cold amber-olive, NOT neon)
    tapetum = np.clip((0.24 - r) / 0.06, 0.0, 1.0) * (0.55 + 0.45 * fine_ray) * (1.0 - 0.55 * pupil_mask)
    emi = np.zeros((size, size, 4), dtype=np.float32)
    emi[:, :, 0] = np.clip(tapetum * 0.115, 0.0, 1.0)
    emi[:, :, 1] = np.clip(tapetum * 0.095, 0.0, 1.0)
    emi[:, :, 2] = np.clip(tapetum * 0.055, 0.0, 1.0)
    emi[:, :, 3] = 1.0

    img_e_emi = bpy.data.images.new("PredatorEyeEmission", width=size, height=size, alpha=False, float_buffer=False)
    img_e_emi.colorspace_settings.name = 'sRGB'
    img_e_emi.pixels.foreach_set(emi.ravel())
    img_e_emi.filepath_raw = out_emission
    img_e_emi.file_format = 'PNG'
    img_e_emi.save()


# ==============================================================================
# 3. Export FBX, Save .blend, and Report Exact Metrics
# ==============================================================================

def main():
    os.makedirs(os.path.dirname(BLEND_OUT), exist_ok=True)
    os.makedirs(os.path.dirname(FBX_OUT), exist_ok=True)

    clear_scene()
    prod_col = ensure_collection("Production_Export")
    sculpt_col = ensure_collection("HighPoly_Sculpt")

    mats = create_blender_materials()
    res = build_creature_meshes(
        bpy.context.scene.collection, prod_col, sculpt_col, mats
    )

    body_obj = res["body"]
    high_obj = res["high_body"]
    claws_obj = res["claws"]
    eyes_obj = res["eyes"]
    lower_jaw_obj = res["lower_jaw"]
    high_jaw_obj = res["high_jaw"]
    upper_oral_obj = res["upper_oral"]
    upper_teeth_obj = res["upper_teeth"]
    lower_oral_obj = res["lower_oral"]
    lower_teeth_obj = res["lower_teeth"]
    tongue_obj = res["tongue"]

    skip_bake = "--skip-bake" in sys.argv
    if skip_bake and all(os.path.exists(p) for p in (TEX_ALBEDO, TEX_NORMAL, TEX_JAW_ALBEDO, TEX_JAW_NORMAL)):
        link_existing_skin_textures(body_obj, TEX_ALBEDO, TEX_NORMAL)
        link_existing_skin_textures(lower_jaw_obj, TEX_JAW_ALBEDO, TEX_JAW_NORMAL)
    else:
        bake_skin_pair(body_obj, high_obj, TEX_SIZE, TEX_ALBEDO, TEX_NORMAL, TEX_MASK, TEX_AO_TEMP, "Body", eye_rim_uvs=res.get("eye_rim_uvs"))
        bake_skin_pair(lower_jaw_obj, high_jaw_obj, JAW_TEX_SIZE, TEX_JAW_ALBEDO, TEX_JAW_NORMAL, TEX_JAW_MASK, TEX_JAW_AO_TEMP, "Jaw")
        generate_predator_eye_textures(TEX_EYE_ALBEDO, TEX_EYE_EMISSION, size=512)

    prod_meshes = (
        body_obj, claws_obj, eyes_obj,
        lower_jaw_obj, upper_oral_obj, upper_teeth_obj,
        lower_oral_obj, lower_teeth_obj, tongue_obj,
    )

    # Guarantee zero n-gons (>4 verts) on all Production_Export meshes before rigging & FBX export
    for obj in prod_meshes:
        ngons = [p for p in obj.data.polygons if len(p.vertices) > 4]
        assert len(ngons) == 0, f"Mesh '{obj.name}' contains {len(ngons)} n-gons!"

    # Delegate 07.45A quadrupedal rigging, IK/FK controls, branch-isolated skin weights, .blend save & FBX export
    fauna_dir = os.path.dirname(os.path.abspath(__file__))
    if fauna_dir not in sys.path:
        sys.path.insert(0, fauna_dir)
    import rig_remanencia_base_creature
    rig_remanencia_base_creature.apply_rig_and_export(
        res=res,
        prod_meshes=prod_meshes,
        prod_col=prod_col,
        high_objs=(high_obj, high_jaw_obj),
        blend_out=BLEND_OUT,
        fbx_out=FBX_OUT,
    )


if __name__ == "__main__":
    main()
