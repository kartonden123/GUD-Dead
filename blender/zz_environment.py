"""Zone Zero BR - modular environment kit generator.

Produces the modular building kit (walls, roofs, stairs, tower), organic
props (trees via displacement, rocks via icospheres + noise) and scatter
cover props. Everything is pivot-at-ground, 1 unit = 1 meter.

Usage:
    blender --background --python lib_zz.py --python zz_environment.py
"""
import bpy
import math
import random

import lib_zz as zz

random.seed(2024)


def _cube(name, size, loc, col):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    o = bpy.context.active_object
    o.name = name
    o.scale = (size[0] / 2, size[1] / 2, size[2] / 2)
    zz.apply_all_transforms(o)
    zz.move_to(o, col)
    return o


def modular_kit():
    col = zz.collection("Environment")

    # wall modules: solid, door, window (4m x 3m, 25 cm thick)
    for variant in ("solid", "door", "window"):
        wall = _cube(f"wall_{variant}", (4.0, 0.25, 3.0), (0, 0, 1.5), col)
        zz.bevel(wall, width=0.01, segments=1)
        if variant == "door":
            frame = _cube(f"wall_door_frame", (1.3, 0.3, 2.2), (0, 0, 1.1), col)
            # boolean cut for the door opening
            cut = _cube("cut", (1.2, 0.4, 2.2), (0, 0, 1.1), col)
            mod = wall.modifiers.new("Cut", 'BOOLEAN')
            mod.object = cut
            mod.operation = 'DIFFERENCE'
            bpy.context.view_layer.objects.active = wall
            bpy.ops.object.modifier_apply(modifier=mod.name)
            bpy.data.objects.remove(cut)
            zz.move_to(frame, col)
        elif variant == "window":
            cut = _cube("cut", (1.2, 0.4, 1.0), (0, 0, 1.7), col)
            mod = wall.modifiers.new("Cut", 'BOOLEAN')
            mod.object = cut
            mod.operation = 'DIFFERENCE'
            bpy.context.view_layer.objects.active = wall
            bpy.ops.object.modifier_apply(modifier=mod.name)
            bpy.data.objects.remove(cut)

    # floors / roofs 4x4
    for kind, y in (("floor", 0.05), ("roof", 0.10)):
        slab = _cube(f"{kind}_4x4", (4.2, 4.2, 0.2), (0, 0, y), col)
        zz.bevel(slab, width=0.015, segments=1)

    # stairs module (5 steps to +1.4m)
    for i in range(5):
        _cube(f"step_{i}", (1.4, 0.30, 0.15 + i * 0.28), (0, i * 0.28 - 0.5, (0.15 + i * 0.28) / 2), col)

    # watchtower: 3 storeys assembled from kit pieces
    tower = []
    for lvl in range(3):
        y = lvl * 3.0
        tower.append(_cube(f"tw_w1_{lvl}", (4.0, 0.25, 3.0), (0, 2.0, y + 1.5), col))
        tower.append(_cube(f"tw_w2_{lvl}", (4.0, 0.25, 3.0), (0, -2.0, y + 1.5), col))
        tower.append(_cube(f"tw_w3_{lvl}", (0.25, 4.0, 3.0), (2.0, 0, y + 1.5), col))
        tower.append(_cube(f"tw_w4_{lvl}", (0.25, 4.0, 3.0), (-2.0, 0, y + 1.5), col))
        tower.append(_cube(f"tw_slab_{lvl}", (4.2, 4.2, 0.15), (0, 0, y + 3.05), col))
    join_named("bld_tower_HIP", tower, col)

    # crates & barrels with grime displacement
    crate = _cube("prop_crate", (0.6, 0.6, 0.6), (0, 0, 0.3), col)
    zz.bevel(crate, width=0.02, segments=2)
    trim = _cube("crate_trim", (0.62, 0.62, 0.05), (0, 0, 0.3), col)
    join_named("prop_crate_HIP", [crate, trim], col)

    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=0.29, depth=0.88, location=(0, 0, 0.44))
    barrel = bpy.context.active_object
    barrel.name = "prop_barrel_base"
    zz.move_to(barrel, col)
    rib1 = _cube("rib", (0.60, 0.60, 0.05), (0, 0, 0.28), col)
    rib2 = _cube("rib", (0.60, 0.60, 0.05), (0, 0, 0.58), col)
    join_named("prop_barrel_HIP", [barrel, rib1, rib2], col)

    # fence module 3.2m
    fence = []
    for x in (-1.5, -0.5, 0.5, 1.5):
        fence.append(_cube(f"fpost_{x}", (0.08, 0.08, 1.1), (x, 0, 0.55), col))
    fence.append(_cube("frail1", (3.2, 0.04, 0.09), (0, 0, 0.9), col))
    fence.append(_cube("frail2", (3.2, 0.04, 0.09), (0, 0, 0.45), col))
    join_named("fence_HIP", fence, col)


def vegetation():
    col = zz.collection("Environment")

    # pine: tapered trunk + displaced cone layers
    bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.16, depth=2.6, location=(0, 0, 1.3))
    trunk = bpy.context.active_object
    trunk.name = "pine_trunk"
    zz.move_to(trunk, col)
    zz.displace_noise(trunk, strength=0.03, scale=1.0)

    pine_layers = []
    for r, h, y in ((1.5, 1.4, 1.6), (1.15, 1.3, 2.6), (0.8, 1.2, 3.5), (0.45, 1.0, 4.3)):
        bpy.ops.mesh.primitive_cone_add(vertices=10, radius1=r, radius2=0.05, depth=h, location=(0, 0, y + h / 2))
        cone = bpy.context.active_object
        cone.name = f"pine_foliage_{r}"
        zz.move_to(cone, col)
        zz.displace_noise(cone, strength=0.12, scale=1.4)
        pine_layers.append(cone)
    join_named("tree_pine_HIP", [trunk] + pine_layers, col)

    # oak: trunk + branches + displaced sphere crown
    bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.22, depth=2.2, location=(0, 0, 1.1))
    otrunk = bpy.context.active_object
    otrunk.name = "oak_trunk"
    zz.move_to(otrunk, col)
    zz.displace_noise(otrunk, strength=0.04, scale=0.8)
    parts = [otrunk]
    for i in range(4):
        a = i * math.pi / 2 + 0.4
        bpy.ops.mesh.primitive_cylinder_add(vertices=6, radius=0.06, depth=1.2,
                                            location=(math.cos(a) * 0.55, math.sin(a) * 0.55, 2.2),
                                            rotation=(0, math.radians(35 * math.sin(a)), math.radians(35 * math.cos(a))))
        br = bpy.context.active_object
        zz.move_to(br, col)
        parts.append(br)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3, radius=1.9, location=(0, 0, 3.1))
    crown = bpy.context.active_object
    crown.name = "oak_crown"
    zz.move_to(crown, col)
    zz.displace_noise(crown, strength=0.55, scale=0.9)
    zz.subdivision(crown, 1, 2)
    parts.append(crown)
    join_named("tree_oak_HIP", parts, col)

    # rocks: icospheres with strong displacement, flattened
    for idx in range(4):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=0.5 + random.random() * 0.4,
                                              location=(idx * 1.2 - 1.8, 0, 0.2))
        rock = bpy.context.active_object
        rock.name = f"rock_{idx}"
        rock.scale = (1, 1, 0.6 + random.random() * 0.2)
        zz.apply_all_transforms(rock)
        zz.move_to(rock, col)
        zz.displace_noise(rock, strength=0.25, scale=0.7)
        zz.shade_smooth_30(rock)


def join_named(name, objs, col):
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    joined = bpy.context.active_object
    joined.name = name
    zz.apply_all_transforms(joined)
    zz.shade_smooth_30(joined)
    zz.move_to(joined, col)

    # matching decimated low-poly for the LOD / bake
    lo = joined.copy()
    lo.data = joined.data.copy()
    lo.name = name.replace("_HIP", "_LO")
    zz.move_to(lo, col)
    zz.decimate(lo, ratio=0.4)
    zz.triangulate(lo)

    mat = zz.pbr_material("M_" + lo.name, "wall_concrete" if "bld" in name else
                          ("ground_grass" if "tree" in name else "metal_rust"), smoothness=0.35)
    joined.data.materials.append(mat)
    lo.data.materials.append(mat)
    return joined, lo


def main():
    zz.clean_scene()
    modular_kit()
    vegetation()
    zz.export_fbx(list(bpy.data.objects), "../UnityProject/Assets/_ZoneZero/Art/Models/HiPoly/environment.fbx")
    print("[zz_environment] done")


if __name__ == "__main__":
    main()
