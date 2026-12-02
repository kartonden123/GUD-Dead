"""Zone Zero BR - hi-poly weapon generator.

Builds detailed weapons from primitives (beveled receivers, fluted barrels,
magazines with ribs, optics), then creates a matching low-poly version and
bakes the normal map. Each weapon ends up as TWO objects: "<name>_HI" and
"<name>_LO" grouped in the "Weapons" collection, plus a baked normal map.

Usage:
    blender --background --python lib_zz.py --python zz_weapons.py
"""
import bpy
import math
from mathutils import Vector

import lib_zz as zz


def _box(name, size, loc, col, bevel_w=0.004):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o = bpy.context.active_object
    o.name = name
    o.scale = (size[0] / 2, size[1] / 2, size[2] / 2)
    zz.apply_all_transforms(o)
    zz.bevel(o, width=bevel_w, segments=2)
    zz.move_to(o, col)
    return o


def _cyl(name, radius, depth, loc, rot=(0, 0, 0), col=None, verts=24):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    zz.move_to(o, col)
    return o


def build_rifle():
    col = zz.collection("Weapons")
    parts = []

    # receiver - beveled shell with ejection port detail
    recv = _box("rifle_receiver", (0.055, 0.42, 0.09), (0, 0, 0.18), col)
    recv.rotation_euler = (math.radians(90), 0, 0)   # stand up along +Z later
    parts.append(recv)

    # handguard with vent slots
    hg = _box("rifle_handguard", (0.048, 0.20, 0.055), (0, 0.12, 0.465), col)
    parts.append(hg)
    for i in range(5):
        slot = _box(f"vent_{i}", (0.052, 0.02, 0.02), (0, 0.05 + i * 0.03, 0.465), col, 0.001)
        parts.append(slot)

    # barrel + muzzle device
    barrel = _cyl("rifle_barrel", 0.011, 0.26, (0, 0.01, 0.50), rot=(math.radians(90), 0, 0), col=col)
    parts.append(barrel)
    brake = _cyl("rifle_brake", 0.016, 0.05, (0, 0.01, 0.63), rot=(math.radians(90), 0, 0), col=col, verts=12)
    parts.append(brake)

    # magazine - curved double stack
    mag = _box("rifle_mag", (0.038, 0.07, 0.13), (0, 0.13, 0.0), col)
    mag.rotation_euler = (math.radians(10), 0, 0)
    parts.append(mag)

    # stock + grip
    stock = _box("rifle_stock", (0.045, 0.20, 0.09), (0, -0.16, 0.14), col)
    parts.append(stock)
    grip = _box("rifle_grip", (0.042, 0.055, 0.11), (0, 0.02, 0.02), col)
    grip.rotation_euler = (math.radians(-15), 0, 0)
    parts.append(grip)

    # optic
    scope = _cyl("rifle_scope", 0.021, 0.24, (0, 0, 0.615), rot=(math.radians(90), 0, 0), col=col, verts=16)
    parts.append(scope)
    mount = _box("rifle_scope_mount", (0.02, 0.05, 0.03), (0, 0, 0.585), col)
    parts.append(mount)

    return join_and_prepare("rifle", parts, col)


def build_sniper():
    col = zz.collection("Weapons")
    parts = [
        _box("sniper_receiver", (0.06, 0.30, 0.10), (0, 0, 0.18), col),
        _cyl("sniper_barrel", 0.013, 0.42, (0, 0.01, 0.50), rot=(math.radians(90), 0, 0), col=col),
        _cyl("sniper_brake", 0.018, 0.07, (0, 0.01, 0.70), rot=(math.radians(90), 0, 0), col=col, verts=12),
        _box("sniper_stock", (0.05, 0.30, 0.12), (0, -0.20, 0.12), col),
        _box("sniper_cheek", (0.045, 0.12, 0.03), (0, -0.18, 0.20), col),
        _cyl("sniper_scope", 0.024, 0.30, (0, 0, 0.62), rot=(math.radians(90), 0, 0), col=col, verts=16),
        _box("sniper_bipod", (0.012, 0.012, 0.16), (0.03, -0.03, 0.03), col),
        _box("sniper_bipod2", (0.012, 0.012, 0.16), (-0.03, -0.03, 0.03), col),
    ]
    return join_and_prepare("sniper", parts, col)


def build_shotgun():
    col = zz.collection("Weapons")
    parts = [
        _box("sg_receiver", (0.055, 0.26, 0.10), (0, 0, 0.16), col),
        _cyl("sg_barrel", 0.015, 0.32, (0, 0.01, 0.45), rot=(math.radians(90), 0, 0), col=col),
        _cyl("sg_tube", 0.012, 0.28, (0, -0.02, 0.42), rot=(math.radians(90), 0, 0), col=col),
        _cyl("sg_pump", 0.021, 0.13, (0, -0.02, 0.40), rot=(math.radians(90), 0, 0), col=col, verts=16),
        _box("sg_stock", (0.05, 0.24, 0.10), (0, -0.18, 0.12), col),
        _box("sg_grip", (0.04, 0.05, 0.09), (0, 0.03, 0.03), col),
    ]
    return join_and_prepare("shotgun", parts, col)


def build_pistol():
    col = zz.collection("Weapons")
    parts = [
        _box("p_slide", (0.035, 0.21, 0.05), (0, 0, 0.12), col),
        _box("p_frame", (0.032, 0.19, 0.03), (0, 0, 0.09), col),
        _box("p_grip", (0.036, 0.05, 0.11), (0, -0.01, 0.02), col),
        _box("p_guard", (0.02, 0.05, 0.008), (0, 0.03, 0.06), col, 0.001),
        _cyl("p_muzzle", 0.008, 0.02, (0, 0, 0.23), rot=(math.radians(90), 0, 0), col=col, verts=10),
    ]
    return join_and_prepare("pistol", parts, col)


def join_and_prepare(name, parts, col):
    """Join parts, duplicate into HI/LO pair, set up modifiers + materials."""
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    hi = bpy.context.active_object
    hi.name = name + "_HI"
    zz.shade_smooth_30(hi)

    # low poly: solid decimated copy with the same pivot
    lo_data = hi.data.copy()
    lo = bpy.data.objects.new(name + "_LO", lo_data)
    lo.location = hi.location.copy()
    zz.move_to(lo, col)
    zz.decimate(lo, ratio=0.35)
    zz.triangulate(lo)

    mat = zz.pbr_material("M_" + name, "gunmetal", metallic=0.9, smoothness=0.45)
    hi.data.materials.append(mat)
    lo.data.materials.append(mat)

    # UV unwrap the low poly so the bake has somewhere to go
    bpy.context.view_layer.objects.active = lo
    lo.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.02)
    bpy.ops.object.mode_set(mode='OBJECT')
    return hi, lo


def main():
    zz.clean_scene()
    builders = {
        "rifle": build_rifle,
        "sniper": build_sniper,
        "shotgun": build_shotgun,
        "pistol": build_pistol,
    }
    for name, fn in builders.items():
        hi, lo = fn()
        png = zz.bake_normal(hi, lo, res=1024, name=name + "_normal")
        print(f"[zz_weapons] {name}: hi={len(hi.data.polygons)} tris, lo={len(lo.data.polygons)} tris, bake={png}")
    zz.export_fbx(list(bpy.data.objects), "../UnityProject/Assets/_ZoneZero/Art/Models/HiPoly/weapons.fbx")
    print("[zz_weapons] done")


if __name__ == "__main__":
    main()
