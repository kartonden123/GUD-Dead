"""Zone Zero BR - jeep (buggy) generator, interior + exterior.

Usage:
    blender --background --python lib_zz.py --python zz_vehicle.py
"""
import bpy
import math

import lib_zz as zz


def _cube(name, size, loc, col, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.scale = (size[0] / 2, size[1] / 2, size[2] / 2)
    zz.apply_all_transforms(o)
    zz.move_to(o, col)
    zz.bevel(o, width=0.012, segments=2)
    return o


def _wheel(name, loc, col):
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=0.37, depth=0.24,
                                        location=loc, rotation=(0, math.radians(90), 0))
    w = bpy.context.active_object
    w.name = name
    zz.move_to(w, col)
    # tread: torus around the tire
    bpy.ops.mesh.primitive_torus_add(major_segments=24, minor_segments=8,
                                     major_radius=0.37, minor_radius=0.05,
                                     location=loc, rotation=(0, math.radians(90), 0))
    t = bpy.context.active_object
    t.name = name + "_tread"
    zz.move_to(t, col)
    return w, t


def main():
    zz.clean_scene()
    col = zz.collection("Vehicle")

    # chassis + body
    chassis = _cube("chassis", (1.70, 3.40, 0.35), (0, 0, 0.55), col)
    hood = _cube("hood", (1.60, 1.00, 0.30), (0, 1.15, 0.85), col, rot=(math.radians(-4), 0, 0))
    cabin = _cube("cabin", (1.65, 1.70, 0.75), (0, -0.25, 1.25), col)
    tub = _cube("tub", (1.60, 1.60, 0.30), (0, -0.25, 0.85), col)

    # interior: seats, dash, steering column, roll cage
    seat_l = _cube("seat_l", (0.50, 0.50, 0.12), (-0.42, -0.70, 0.95), col)
    seat_r = _cube("seat_r", (0.50, 0.50, 0.12), (0.42, -0.70, 0.95), col)
    back_l = _cube("seatback_l", (0.50, 0.12, 0.55), (-0.42, -0.98, 1.20), col)
    back_r = _cube("seatback_r", (0.50, 0.12, 0.55), (0.42, -0.98, 1.20), col)
    dash = _cube("dash", (1.50, 0.25, 0.20), (0, 0.45, 1.10), col)
    column = _cube("column", (0.06, 0.30, 0.06), (0.42, 0.35, 1.18), col, rot=(math.radians(35), 0, 0))
    roll1 = _cube("roll_h", (1.60, 0.07, 0.07), (0, 0.40, 1.75), col)
    roll2 = _cube("roll_p1", (0.07, 0.07, 0.70), (-0.80, 0.40, 1.42), col)
    roll3 = _cube("roll_p2", (0.07, 0.07, 0.70), (0.80, 0.40, 1.42), col)

    # exterior details: bumpers, spare wheel, lights, mirrors
    fb = _cube("bumper_f", (1.75, 0.15, 0.25), (0, 1.85, 0.55), col)
    rb = _cube("bumper_r", (1.75, 0.15, 0.25), (0, -1.85, 0.55), col)
    spare = _cube("spare", (0.70, 0.16, 0.70), (0, -1.80, 1.05), col, rot=(math.radians(90), 0, 0))
    lamp_l = _cube("lamp_l", (0.18, 0.06, 0.12), (-0.55, 1.66, 0.95), col)
    lamp_r = _cube("lamp_r", (0.18, 0.06, 0.12), (0.55, 1.66, 0.95), col)

    body_parts = [chassis, hood, cabin, tub, seat_l, seat_r, back_l, back_r, dash, column,
                  roll1, roll2, roll3, fb, rb, spare, lamp_l, lamp_r]
    for o in body_parts:
        o.select_set(True)
    bpy.context.view_layer.objects.active = body_parts[0]
    bpy.ops.object.join()
    body = bpy.context.active_object
    body.name = "jeep_body_HIP"
    zz.apply_all_transforms(body)
    zz.shade_smooth_30(body)

    # wheels as separate objects (Unity needs them separate for animation)
    wheels = []
    for (x, y, tag) in ((-0.85, 1.25, "fl"), (0.85, 1.25, "fr"), (-0.85, -1.25, "rl"), (0.85, -1.25, "rr")):
        w, t = _wheel(f"wheel_{tag}", (x, 0.37, y), col)
        w.select_set(True)
        t.select_set(True)
        bpy.context.view_layer.objects.active = w
        bpy.ops.object.join()
        wheel = bpy.context.active_object
        wheel.name = f"jeep_wheel_{tag}"
        zz.apply_all_transforms(wheel)
        zz.shade_smooth_30(wheel)
        wheels.append(wheel)

    body_mat = zz.pbr_material("M_jeep_body", "metal_rust", metallic=0.7, smoothness=0.5)
    wheel_mat = zz.pbr_material("M_jeep_wheel", "gunmetal", metallic=0.2, smoothness=0.3)
    body.data.materials.append(body_mat)
    for w in wheels:
        w.data.materials.append(wheel_mat)

    all_objs = [body] + wheels
    zz.export_fbx(all_objs, "../UnityProject/Assets/_ZoneZero/Art/Models/HiPoly/jeep.fbx")
    print("[zz_vehicle] done")


if __name__ == "__main__":
    main()
