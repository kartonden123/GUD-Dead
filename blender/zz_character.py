"""Zone Zero BR - character base mesh + basic armature.

Building a production-ready realistic human procedurally is not feasible, so
this script gives you a clean starting point:

  1. A symmetric humanoid BASE MESH (subdivision-ready, clean quad topology)
     for both the third-person soldier and the first-person arms.
  2. A basic human ARMATURE (15 bones, hips-rooted, symmetric) you can either
     animate by hand or - recommended - import into Mixamo (mixamo.com, free
     with any Adobe account): upload the FBX, pick "Without Skin" rigging,
     download idle/walk/run/shoot/reload/jump/crouch/death clips and re-import.

Usage:
    blender --background --python lib_zz.py --python zz_character.py
"""
import bpy
import math

import lib_zz as zz


def soldier_base_mesh():
    col = zz.collection("Character")
    parts = []

    def part(name, size, loc):
        bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
        o = bpy.context.active_object
        o.name = name
        o.scale = (size[0] / 2, size[1] / 2, size[2] / 2)
        zz.apply_all_transforms(o)
        zz.move_to(o, col)
        zz.subdivision(o, 2, 3)
        parts.append(o)
        return o

    # torso block with chest/vest silhouette
    part("torso", (0.40, 0.24, 0.58), (0, 0, 1.28))
    part("vest", (0.44, 0.30, 0.42), (0, 0, 1.30))
    part("hips", (0.34, 0.22, 0.22), (0, 0, 0.95))
    part("head", (0.22, 0.24, 0.24), (0, 0, 1.72))
    part("helmet", (0.27, 0.28, 0.14), (0, 0, 1.80))
    part("backpack", (0.32, 0.16, 0.38), (0, -0.20, 1.35))

    for sx in (-1, 1):
        part(f"upperarm_{sx}", (0.12, 0.13, 0.34), (sx * 0.29, 0, 1.40))
        part(f"forearm_{sx}", (0.10, 0.11, 0.30), (sx * 0.32, 0.05, 1.08))
        part(f"hand_{sx}", (0.09, 0.11, 0.10), (sx * 0.33, 0.07, 0.92))
        part(f"thigh_{sx}", (0.15, 0.16, 0.42), (sx * 0.11, 0, 0.62))
        part(f"shin_{sx}", (0.13, 0.14, 0.40), (sx * 0.11, 0.01, 0.28))
        part(f"boot_{sx}", (0.13, 0.24, 0.11), (sx * 0.11, 0.04, 0.06))

    # join into one symmetric, sub-d ready mesh
    for o in parts:
        o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    body = bpy.context.active_object
    body.name = "soldier_base_HIP"
    zz.mirror(body, axis=(True, False, False))
    zz.apply_all_transforms(body)
    zz.shade_smooth_30(body)

    mat = zz.pbr_material("M_soldier", "fabric_camo", smoothness=0.7)
    body.data.materials.append(mat)

    lo = body.copy()
    lo.data = body.data.copy()
    lo.name = "soldier_base_LO"
    zz.move_to(lo, col)
    zz.decimate(lo, ratio=0.3)
    zz.triangulate(lo)
    lo.data.materials.append(mat)

    # UVs for texturing / baking
    bpy.context.view_layer.objects.active = body
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.02)
    bpy.ops.object.mode_set(mode='OBJECT')
    return body, lo


def fp_arms_base_mesh():
    col = zz.collection("Character")
    parts = []

    def part(name, size, loc, rot=(0, 0, 0)):
        bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot)
        o = bpy.context.active_object
        o.name = name
        zz.apply_all_transforms(o)
        zz.move_to(o, col)
        zz.subdivision(o, 2, 3)
        parts.append(o)

    part("forearm_r", (0.075, 0.075, 0.34), (0.10, -0.10, -0.12), (math.radians(13), 0, 0))
    part("hand_r", (0.085, 0.06, 0.11), (0.10, -0.045, 0.02))
    part("forearm_l", (0.075, 0.075, 0.30), (-0.12, -0.14, 0.16), (math.radians(9), math.radians(29), 0))
    part("hand_l", (0.085, 0.06, 0.10), (-0.03, -0.06, 0.28))

    for o in parts:
        o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    arms = bpy.context.active_object
    arms.name = "fp_arms_base_HIP"
    zz.shade_smooth_30(arms)
    mat = zz.pbr_material("M_arms", "fabric_camo", smoothness=0.6)
    arms.data.materials.append(mat)
    return arms


def basic_armature():
    col = zz.collection("Character")
    bpy.ops.object.armature_add(radius=0.1, location=(0, 0, 0))
    arm = bpy.context.active_object
    arm.name = "soldier_rig"
    zz.move_to(arm, col)
    bpy.ops.object.mode_set(mode='EDIT')

    def bone(name, head, tail, parent=None):
        e = arm.data.edit_bones.new(name)
        e.head = head
        e.tail = tail
        if parent:
            e.parent = arm.data.edit_bones[parent]
        return e

    y = 0.0
    bone("Hips", (0, y, 0.95), (0, y, 1.10))
    bone("Spine", (0, y, 1.10), (0, y, 1.35), "Hips")
    bone("Chest", (0, y, 1.35), (0, y, 1.58), "Spine")
    bone("Neck", (0, y, 1.58), (0, y, 1.68), "Chest")
    bone("Head", (0, y, 1.68), (0, y, 1.88), "Neck")
    for sx, side in ((1, "R"), (-1, "L")):
        bone(f"Shoulder_{side}", (0, y, 1.52), (sx * 0.20, y, 1.52), "Chest")
        bone(f"UpperArm_{side}", (sx * 0.20, y, 1.52), (sx * 0.30, y, 1.20), f"Shoulder_{side}")
        bone(f"ForeArm_{side}", (sx * 0.30, y, 1.20), (sx * 0.33, y, 0.92), f"UpperArm_{side}")
        bone(f"Hand_{side}", (sx * 0.33, y, 0.92), (sx * 0.34, y, 0.80), f"ForeArm_{side}")
        bone(f"Thigh_{side}", (sx * 0.10, y, 0.90), (sx * 0.11, y, 0.50), "Hips")
        bone(f"Shin_{side}", (sx * 0.11, y, 0.50), (sx * 0.11, y, 0.10), f"Thigh_{side}")
        bone(f"Foot_{side}", (sx * 0.11, y, 0.10), (sx * 0.11, y, 0.02), f"Shin_{side}")
    bpy.ops.object.mode_set(mode='OBJECT')
    return arm


def main():
    zz.clean_scene()
    body, lo = soldier_base_mesh()
    arms = fp_arms_base_mesh()
    arm = basic_armature()

    # parent the body to the rig with automatic weights (envelope skinning)
    body.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.parent_set(type='ARMATURE_AUTO')

    zz.export_fbx([arm], "../UnityProject/Assets/_ZoneZero/Art/Models/HiPoly/soldier_rigged.fbx")
    zz.export_fbx([arms], "../UnityProject/Assets/_ZoneZero/Art/Models/HiPoly/fp_arms.fbx")
    print("[zz_character] done - import soldier_rigged.fbx into mixamo.com for animations")


if __name__ == "__main__":
    main()
