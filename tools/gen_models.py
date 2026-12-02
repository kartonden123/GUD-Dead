#!/usr/bin/env python3
"""Zone Zero BR - low-poly blockout model generator (OBJ + MTL).

Produces game-ready blockouts with correct scale (1 unit = 1 meter),
pivots and orientation (+Z forward for weapons/vehicles, pivot at the
ground for props, at the feet for characters). These import directly
into Unity and serve as base meshes for the Blender hi-poly pipeline
(see blender/ scripts).

Usage:  python3 tools/gen_models.py
"""
import os
import math
import numpy as np

OUT = os.path.join(os.path.dirname(__file__), "..", "UnityProject", "Assets", "_ZoneZero", "Art", "Models")
rng = np.random.default_rng(5)


class Mesh:
    """One sub-mesh (object) inside a model: verts, normals, triangles."""

    def __init__(self):
        self.verts = []     # (x, y, z), 0-based indices
        self.normals = []   # (x, y, z), parallel to usage
        self.tris = []      # (v0, v1, v2, n) - all 0-based absolute indices

    def add_quad(self, pts, normal):
        b = len(self.verts)
        n = len(self.normals)
        self.verts.extend(tuple(p) for p in pts)
        self.normals.extend([tuple(normal)] * 4)
        self.tris.append((b, b + 1, b + 2, n))
        self.tris.append((b, b + 2, b + 3, n))


class ObjWriter:
    def __init__(self, name):
        self.name = name
        self.parts = {}  # (obj_name, material) -> Mesh

    def _mesh(self, obj, mat):
        return self.parts.setdefault((obj, mat), Mesh())

    # ------------------------------------------------------------------ box
    def box(self, obj, mat, center, size, rot_x=0.0, rot_y=0.0, rot_z=0.0):
        cx, cy, cz = center
        sx, sy, sz = (s / 2 for s in size)
        pts = np.array([(x, y, z) for x in (-sx, sx) for y in (-sy, sy) for z in (-sz, sz)])
        Rz = np.array([[math.cos(rot_z), -math.sin(rot_z), 0], [math.sin(rot_z), math.cos(rot_z), 0], [0, 0, 1]])
        Rx = np.array([[1, 0, 0], [0, math.cos(rot_x), -math.sin(rot_x)], [0, math.sin(rot_x), math.cos(rot_x)]])
        Ry = np.array([[math.cos(rot_y), 0, math.sin(rot_y)], [0, 1, 0], [-math.sin(rot_y), 0, math.cos(rot_y)]])
        pts = (Ry @ Rx @ Rz @ pts.T).T + np.array([cx, cy, cz])
        quads = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
        m = self._mesh(obj, mat)
        for a, b, c, d in quads:
            q = pts[[a, b, c, d]]
            n = np.cross(q[1] - q[0], q[2] - q[0])
            n = n / (np.linalg.norm(n) + 1e-9)
            m.add_quad(q, n)

    # ------------------------------------------------------------- cylinder
    def cylinder(self, obj, mat, base, radius, height, segments=10, axis="Y", cone=False, cap=True):
        """base = pivot point. axis='Y' grows up, axis='Z' grows forward,
        axis='X' grows right (wheels). cone=True tapers to 45% radius."""
        bx, by, bz = base
        r_top = radius * 0.45 if cone else radius
        m = self._mesh(obj, mat)

        def ring(a, r, h):
            if axis == "Y":
                return np.array([bx + math.cos(a) * r, by + h, bz + math.sin(a) * r])
            if axis == "Z":
                return np.array([bx + math.cos(a) * r, by + math.sin(a) * r, bz + h])
            return np.array([bx + h, by + math.cos(a) * r, bz + math.sin(a) * r])

        for i in range(segments):
            a0 = 2 * math.pi * i / segments
            a1 = 2 * math.pi * (i + 1) / segments
            p0, p1 = ring(a0, radius, 0), ring(a1, radius, 0)
            p2, p3 = ring(a1, r_top, height), ring(a0, r_top, height)
            mid = (a0 + a1) / 2
            if axis == "Y":
                n = np.array([math.cos(mid), 0.18, math.sin(mid)])
            elif axis == "Z":
                n = np.array([math.cos(mid), math.sin(mid), 0.18])
            else:
                n = np.array([0.18, math.cos(mid), math.sin(mid)])
            n = n / np.linalg.norm(n)
            m.add_quad([p0, p1, p2, p3], n)
            if cap:
                bot_n = np.array([0, -1, 0]) if axis == "Y" else (np.array([0, 0, -1]) if axis == "Z" else np.array([-1, 0, 0]))
                top_n = -bot_n
                center_b = np.array(base)
                center_t = np.array(base) + (np.array([0, height, 0]) if axis == "Y" else (np.array([0, 0, height]) if axis == "Z" else np.array([height, 0, 0])))
                m.add_quad([p1, p0, center_b], bot_n)   # 3-pt "quad" = triangle
                m.add_quad([p2, p3, center_t], top_n)

    # ----------------------------------------------------------------- save
    def save(self, mtl_mats):
        path = os.path.join(OUT, self.name + ".obj")
        with open(path, "w") as f:
            f.write("# Zone Zero BR blockout - 1 unit = 1 meter, +Z forward\n")
            f.write(f"mtllib {self.name}.mtl\n")
            v_off, n_off = 0, 0
            for (obj, mat), mesh in sorted(self.parts.items()):
                f.write(f"o {self.name}_{obj}\n")
                f.write(f"usemtl {mat}\n")
                for v in mesh.verts:
                    f.write(f"v {v[0]:.4f} {v[1]:.4f} {v[2]:.4f}\n")
                for n in mesh.normals:
                    f.write(f"vn {n[0]:.4f} {n[1]:.4f} {n[2]:.4f}\n")
                for (a, b, c, ni) in mesh.tris:
                    f.write(f"f {a + v_off + 1}//{ni + n_off + 1} {b + v_off + 1}//{ni + n_off + 1} {c + v_off + 1}//{ni + n_off + 1}\n")
                v_off += len(mesh.verts)
                n_off += len(mesh.normals)
        with open(os.path.join(OUT, self.name + ".mtl"), "w") as f:
            f.write("# Zone Zero BR materials\n")
            for mname, tex in mtl_mats:
                f.write(f"newmtl {mname}\nKd 0.8 0.8 0.8\nKa 0 0 0\nKs 0.1 0.1 0.1\nmap_Kd ../Textures/{tex}_albedo.png\n\n")
        print("  +", self.name + ".obj", f"({sum(len(m.verts) for m in self.parts.values())} verts)")


MTL = [("gunmetal", "gunmetal"), ("wood", "wood_crate"), ("concrete", "wall_concrete"),
       ("metal", "metal_rust"), ("camo", "fabric_camo"), ("skin", "skin_hands"), ("grass", "ground_grass")]


def weapon_base(w, stock_len, double_mag, barrel_len, scope=False, pump=False):
    """Shared weapon layout. Pivot at trigger/grip, +Z = muzzle direction."""
    w.box("receiver", "gunmetal", (0, 0, 0.18), (0.055, 0.085, 0.42))
    w.box("grip", "gunmetal", (0, -0.055, 0.02), (0.042, 0.11, 0.055), rot_x=-0.25)
    w.box("stock", "gunmetal", (0, -0.01, -stock_len / 2 + 0.02), (0.045, 0.09, stock_len), rot_x=0.08)
    w.cylinder("barrel", "gunmetal", (0, 0.01, 0.38), 0.013, barrel_len, 8, axis="Z")
    w.box("mag", "gunmetal", (0, -0.075, 0.13), (0.038, 0.11, 0.07), rot_x=0.18)
    if double_mag:
        w.box("mag_ext", "gunmetal", (0, -0.135, 0.13), (0.034, 0.06, 0.062), rot_x=0.18)
    if scope:
        w.cylinder("scope", "gunmetal", (0, 0.075, 0.10), 0.021, 0.24, 8, axis="Z")
        w.box("scope_mount", "gunmetal", (0, 0.055, 0.20), (0.02, 0.03, 0.05))
    if pump:
        w.cylinder("pump", "wood", (0, -0.02, 0.46), 0.02, 0.12, 8, axis="Z")


def build_all():
    os.makedirs(OUT, exist_ok=True)
    print("Generating blockout models ->", os.path.abspath(OUT))

    # ------------------------------------------------------------ weapons
    w = ObjWriter("wpn_rifle")
    weapon_base(w, stock_len=0.22, double_mag=True, barrel_len=0.24)
    w.box("handguard", "gunmetal", (0, 0.005, 0.47), (0.045, 0.05, 0.20))
    w.box("sight", "gunmetal", (0, 0.062, 0.33), (0.018, 0.03, 0.018))
    w.save(MTL)

    w = ObjWriter("wpn_sniper")
    weapon_base(w, stock_len=0.30, double_mag=False, barrel_len=0.40, scope=True)
    w.box("bipod", "gunmetal", (0.03, -0.03, 0.62), (0.012, 0.07, 0.012), rot_z=0.5)
    w.box("bipod", "gunmetal", (-0.03, -0.03, 0.62), (0.012, 0.07, 0.012), rot_z=-0.5)
    w.save(MTL)

    w = ObjWriter("wpn_shotgun")
    weapon_base(w, stock_len=0.24, double_mag=False, barrel_len=0.30, pump=True)
    w.cylinder("tube", "gunmetal", (0, -0.015, 0.40), 0.011, 0.26, 8, axis="Z")
    w.save(MTL)

    w = ObjWriter("wpn_pistol")
    w.box("slide", "gunmetal", (0, 0.02, 0.10), (0.035, 0.05, 0.21))
    w.box("frame", "gunmetal", (0, -0.02, 0.09), (0.032, 0.03, 0.19))
    w.box("grip", "gunmetal", (0, -0.065, -0.01), (0.036, 0.10, 0.05), rot_x=-0.30)
    w.box("trigger_guard", "gunmetal", (0, -0.035, 0.03), (0.02, 0.008, 0.05))
    w.save(MTL)

    w = ObjWriter("wpn_grenade")
    w.cylinder("body", "metal", (0, 0, 0), 0.045, 0.11, 10, axis="Y")
    w.cylinder("neck", "gunmetal", (0, 0.11, 0), 0.02, 0.03, 8, axis="Y")
    w.box("lever", "gunmetal", (0.025, 0.10, 0.02), (0.008, 0.09, 0.02), rot_z=0.35)
    w.cylinder("ring", "gunmetal", (0, 0.145, 0), 0.018, 0.006, 8, axis="Y")
    w.save(MTL)

    # ------------------------------------------------------------ props
    w = ObjWriter("prop_crate")
    w.box("body", "wood", (0, 0.30, 0), (0.6, 0.6, 0.6))
    w.box("trim", "wood", (0, 0.30, 0.31), (0.62, 0.62, 0.03))
    w.box("trim", "wood", (0, 0.30, -0.31), (0.62, 0.62, 0.03))
    w.save(MTL)

    w = ObjWriter("prop_barrel")
    w.cylinder("body", "metal", (0, 0, 0), 0.29, 0.88, 12, axis="Y")
    w.cylinder("ring1", "gunmetal", (0, 0.28, 0), 0.30, 0.05, 12, axis="Y")
    w.cylinder("ring2", "gunmetal", (0, 0.58, 0), 0.30, 0.05, 12, axis="Y")
    w.save(MTL)

    w = ObjWriter("prop_ammo_box")
    w.box("body", "metal", (0, 0.10, 0), (0.35, 0.20, 0.22))
    w.box("lid", "metal", (0, 0.205, -0.02), (0.35, 0.03, 0.20), rot_x=0.1)
    w.save(MTL)

    w = ObjWriter("prop_medkit")
    w.box("body", "concrete", (0, 0.09, 0), (0.30, 0.18, 0.20))
    w.box("cross_v", "metal", (0, 0.185, 0.001), (0.05, 0.12, 0.202))
    w.box("cross_h", "metal", (0, 0.185, 0.002), (0.12, 0.05, 0.203))
    w.save(MTL)

    # ------------------------------------------------------------ nature
    w = ObjWriter("tree_pine")
    w.cylinder("trunk", "wood", (0, 0, 0), 0.16, 2.6, 8, axis="Y")
    for (r, h, y) in [(1.5, 1.4, 1.6), (1.15, 1.3, 2.6), (0.8, 1.2, 3.5), (0.45, 1.0, 4.3)]:
        w.cylinder("foliage", "grass", (0, y, 0), r, h, 8, axis="Y", cone=True)
    w.save(MTL)

    w = ObjWriter("tree_oak")
    w.cylinder("trunk", "wood", (0, 0, 0), 0.22, 2.2, 8, axis="Y")
    for i in range(4):
        a = i * math.pi / 2 + 0.4
        w.cylinder("branch", "wood", (math.cos(a) * 0.5, 2.0, math.sin(a) * 0.5), 0.06, 1.1, 6, axis="Y")
    w.cylinder("crown", "grass", (0, 2.4, 0), 1.9, 2.4, 10, axis="Y")
    w.cylinder("crown_top", "grass", (0.7, 3.0, 0.5), 1.1, 1.6, 8, axis="Y", cone=True)
    w.save(MTL)

    w = ObjWriter("rock")
    pts = rng.normal(0, 0.35, (7, 3))
    for p in pts:
        s = 0.5 + abs(p[0])
        w.box("chunk", "concrete", (p[0] * 0.6, abs(p[1]) * 0.4 + s * 0.25, p[2] * 0.6), (s, s * 0.7, s), rot_z=rng.uniform(0, 3.1))
    w.save(MTL)

    w = ObjWriter("fence")
    for x in np.linspace(-1.5, 1.5, 4):
        w.box("post", "wood", (float(x), 0.55, 0), (0.08, 1.1, 0.08))
    w.box("rail", "wood", (0, 0.9, 0), (3.2, 0.09, 0.04))
    w.box("rail", "wood", (0, 0.45, 0), (3.2, 0.09, 0.04))
    w.save(MTL)

    w = ObjWriter("grass_patch")
    for _ in range(7):
        x, z = rng.uniform(-0.4, 0.4), rng.uniform(-0.4, 0.4)
        rot = rng.uniform(0, math.pi)
        w.box("blade", "grass", (float(x), 0.25, float(z)), (0.5, 0.5, 0.01), rot_y=float(rot))
    w.save(MTL)

    # ------------------------------------------------------------ building kit
    w = ObjWriter("bld_wall_4x3")
    w.box("wall", "concrete", (0, 1.5, 0), (4.0, 3.0, 0.25))
    w.save(MTL)

    w = ObjWriter("bld_wall_door")
    w.box("wall", "concrete", (0, 1.5, 0), (4.0, 3.0, 0.25))
    w.box("frame", "wood", (-0.62, 1.1, 0), (0.08, 2.2, 0.32))
    w.box("frame", "wood", (0.62, 1.1, 0), (0.08, 2.2, 0.32))
    w.box("lintel", "wood", (0, 2.22, 0), (1.32, 0.08, 0.32))
    w.save(MTL)

    w = ObjWriter("bld_wall_window")
    w.box("wall", "concrete", (0, 1.5, 0), (4.0, 3.0, 0.25))
    w.box("cut", "concrete", (0, 1.7, 0), (1.2, 1.0, 0.30))
    w.save(MTL)

    w = ObjWriter("bld_roof_4x4")
    w.box("slab", "concrete", (0, 0.1, 0), (4.2, 0.2, 4.2))
    w.box("ridge", "wood", (0, 0.25, 0), (4.2, 0.1, 0.3))
    w.save(MTL)

    w = ObjWriter("bld_floor_4x4")
    w.box("slab", "concrete", (0, 0.05, 0), (4.2, 0.1, 4.2))
    w.save(MTL)

    w = ObjWriter("bld_stairs")
    for i in range(5):
        w.box("step", "concrete", (0, (0.15 + i * 0.28) / 2, i * 0.28 - 0.5), (1.4, 0.15 + i * 0.28, 0.30))
    w.save(MTL)

    w = ObjWriter("bld_tower")
    for lvl in range(3):
        y = lvl * 3.0
        w.box("wall", "concrete", (0, y + 1.5, 2.0), (4.0, 3.0, 0.25))
        w.box("wall", "concrete", (0, y + 1.5, -2.0), (4.0, 3.0, 0.25))
        w.box("wall", "concrete", (2.0, y + 1.5, 0), (0.25, 3.0, 4.0))
        w.box("wall", "concrete", (-2.0, y + 1.5, 0), (0.25, 3.0, 4.0))
        w.box("slab", "concrete", (0, y + 3.05, 0), (4.2, 0.15, 4.2))
        for wx, wz in ((1.0, 1.95), (-1.0, 1.95), (1.0, -1.95), (-1.0, -1.95)):
            w.box("window", "concrete", (wx, y + 1.8, wz), (0.7, 0.8, 0.3))
    w.save(MTL)

    # ------------------------------------------------------------ vehicle: jeep
    w = ObjWriter("veh_jeep")
    w.box("chassis", "metal", (0, 0.55, 0), (1.7, 0.35, 3.4))
    w.box("hood", "metal", (0, 0.85, 1.15), (1.6, 0.30, 1.0), rot_x=0.06)
    w.box("cabin", "metal", (0, 1.25, -0.25), (1.65, 0.75, 1.7))
    w.box("seat_l", "gunmetal", (-0.42, 0.95, -0.7), (0.5, 0.12, 0.5))
    w.box("seat_r", "gunmetal", (0.42, 0.95, -0.7), (0.5, 0.12, 0.5))
    w.box("seatback_l", "gunmetal", (-0.42, 1.2, -0.98), (0.5, 0.55, 0.12))
    w.box("seatback_r", "gunmetal", (0.42, 1.2, -0.98), (0.5, 0.55, 0.12))
    w.cylinder("wheel_fl", "gunmetal", (-0.85, 0.37, 1.25), 0.37, 0.24, 12, axis="X")
    w.cylinder("wheel_fr", "gunmetal", (0.85, 0.37, 1.25), 0.37, 0.24, 12, axis="X")
    w.cylinder("wheel_rl", "gunmetal", (-0.85, 0.37, -1.25), 0.37, 0.24, 12, axis="X")
    w.cylinder("wheel_rr", "gunmetal", (0.85, 0.37, -1.25), 0.37, 0.24, 12, axis="X")
    w.box("bumper", "gunmetal", (0, 0.55, 1.85), (1.75, 0.25, 0.15))
    w.box("bumper", "gunmetal", (0, 0.55, -1.85), (1.75, 0.25, 0.15))
    w.box("rollbar", "gunmetal", (0, 1.75, 0.4), (1.6, 0.07, 0.07))
    w.box("rollbar", "gunmetal", (-0.8, 1.45, 0.4), (0.07, 0.65, 0.07))
    w.box("rollbar", "gunmetal", (0.8, 1.45, 0.4), (0.07, 0.65, 0.07))
    w.box("spare", "gunmetal", (0, 1.05, -1.75), (0.7, 0.16, 0.7), rot_x=1.57)
    w.save(MTL)

    # ------------------------------------------------------------ characters
    w = ObjWriter("char_soldier")   # third-person blockout, pivot at feet
    w.box("hips", "camo", (0, 0.95, 0), (0.34, 0.22, 0.22))
    w.box("torso", "camo", (0, 1.30, 0), (0.42, 0.55, 0.26))
    w.box("vest", "gunmetal", (0, 1.32, 0.01), (0.44, 0.40, 0.30))
    w.box("head", "skin", (0, 1.72, 0), (0.22, 0.24, 0.24))
    w.box("helmet", "camo", (0, 1.80, 0), (0.26, 0.14, 0.28))
    for sx in (-1, 1):
        w.box("upper_arm", "camo", (sx * 0.30, 1.42, 0), (0.12, 0.34, 0.13), rot_z=sx * 0.08)
        w.box("lower_arm", "camo", (sx * 0.33, 1.10, 0.05), (0.10, 0.30, 0.11))
        w.box("hand", "skin", (sx * 0.34, 0.93, 0.07), (0.09, 0.10, 0.11))
        w.box("thigh", "camo", (sx * 0.11, 0.62, 0), (0.15, 0.42, 0.16))
        w.box("shin", "camo", (sx * 0.11, 0.28, 0.01), (0.13, 0.40, 0.14))
        w.box("boot", "gunmetal", (sx * 0.11, 0.06, 0.04), (0.13, 0.11, 0.24))
    w.box("backpack", "camo", (0, 1.35, -0.20), (0.32, 0.38, 0.16))
    w.save(MTL)

    w = ObjWriter("char_fp_arms")   # first-person viewmodel base, pivot = camera space
    w.box("forearm_r", "camo", (0.10, -0.10, -0.12), (0.075, 0.075, 0.34), rot_x=0.22)
    w.box("hand_r", "skin", (0.10, -0.045, 0.02), (0.085, 0.06, 0.11))
    w.box("forearm_l", "camo", (-0.12, -0.14, 0.16), (0.075, 0.075, 0.30), rot_y=0.5, rot_x=0.15)
    w.box("hand_l", "skin", (-0.03, -0.06, 0.28), (0.085, 0.06, 0.10))
    w.save(MTL)


if __name__ == "__main__":
    build_all()
