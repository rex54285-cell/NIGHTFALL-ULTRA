#!/usr/bin/env python3
"""
NIGHTFALL ULTRA v0.3.0 - Procedural Original 3D OBJ Mesh Generator
Creates clean, UV-mapped, normal-computed original .obj assets for architecture,
village props, pickups, weapons, survivor, and horror enemies/boss.
100% original procedural geometry (MIT license). No third-party or copyrighted meshes.
"""
import math
import os


class MeshBuilder:
    def __init__(self, name):
        self.name = name
        self.verts = []
        self.uvs = []
        self.norms = []
        self.faces = []  # list of (v1, vt1, vn1), (v2, vt2, vn2), (v3, vt3, vn3) (1-indexed)

    def _norm(self, a, b, c):
        ux, uy, uz = b[0] - a[0], b[1] - a[1], b[2] - a[2]
        vx, vy, vz = c[0] - a[0], c[1] - a[1], c[2] - a[2]
        nx = uy * vz - uz * vy
        ny = uz * vx - ux * vz
        nz = ux * vy - uy * vx
        ln = math.sqrt(nx * nx + ny * ny + nz * nz)
        return (nx / ln, ny / ln, nz / ln) if ln > 1e-8 else (0.0, 1.0, 0.0)

    def add_quad(self, p0, p1, p2, p3, uv_scale=(1.0, 1.0)):
        n = self._norm(p0, p1, p2)
        base_v = len(self.verts) + 1
        base_t = len(self.uvs) + 1
        base_n = len(self.norms) + 1
        self.verts.extend([p0, p1, p2, p3])
        su, sv = uv_scale
        self.uvs.extend([(0, 0), (su, 0), (su, sv), (0, sv)])
        self.norms.append(n)
        self.faces.append(((base_v, base_t, base_n), (base_v + 1, base_t + 1, base_n), (base_v + 2, base_t + 2, base_n)))
        self.faces.append(((base_v, base_t, base_n), (base_v + 2, base_t + 2, base_n), (base_v + 3, base_t + 3, base_n)))

    def add_tri(self, p0, p1, p2, uv0=(0, 0), uv1=(1, 0), uv2=(0.5, 1)):
        n = self._norm(p0, p1, p2)
        base_v = len(self.verts) + 1
        base_t = len(self.uvs) + 1
        base_n = len(self.norms) + 1
        self.verts.extend([p0, p1, p2])
        self.uvs.extend([uv0, uv1, uv2])
        self.norms.append(n)
        self.faces.append(((base_v, base_t, base_n), (base_v + 1, base_t + 1, base_n), (base_v + 2, base_t + 2, base_n)))

    def add_box(self, cx, cy, cz, sx, sy, sz, uv_density=0.5, rot_x=0.0, rot_y=0.0, rot_z=0.0):
        hx, hy, hz = sx * 0.5, sy * 0.5, sz * 0.5
        corners = [
            (-hx, -hy, -hz), (hx, -hy, -hz), (hx, hy, -hz), (-hx, hy, -hz),
            (-hx, -hy, hz), (hx, -hy, hz), (hx, hy, hz), (-hx, hy, hz),
        ]
        cxr, sxr = math.cos(rot_x), math.sin(rot_x)
        cyr, syr = math.cos(rot_y), math.sin(rot_y)
        czr, szr = math.cos(rot_z), math.sin(rot_z)

        def xform(p):
            x, y, z = p
            # Z, X, Y order
            x, y = x * czr - y * szr, x * szr + y * czr
            y, z = y * cxr - z * sxr, y * sxr + z * cxr
            x, z = x * cyr + z * syr, -x * syr + z * cyr
            return (x + cx, y + cy, z + cz)

        v = [xform(c) for c in corners]
        self.add_quad(v[0], v[3], v[2], v[1], (sx * uv_density, sy * uv_density))  # -Z
        self.add_quad(v[4], v[5], v[6], v[7], (sx * uv_density, sy * uv_density))  # +Z
        self.add_quad(v[0], v[4], v[7], v[3], (sz * uv_density, sy * uv_density))  # -X
        self.add_quad(v[1], v[2], v[6], v[5], (sz * uv_density, sy * uv_density))  # +X
        self.add_quad(v[3], v[7], v[6], v[2], (sx * uv_density, sz * uv_density))  # +Y
        self.add_quad(v[0], v[1], v[5], v[4], (sx * uv_density, sz * uv_density))  # -Y

    def add_cylinder(self, cx, y0, cz, r0, r1, height, segs=12, tilt_z=0.0, tilt_x=0.0):
        stz, ctz = math.sin(tilt_z), math.cos(tilt_z)
        stx, ctx = math.sin(tilt_x), math.cos(tilt_x)

        def pt(rad, y, ang):
            lx = math.cos(ang) * rad
            lz = math.sin(ang) * rad
            ly = y
            lx, ly = lx * ctz - ly * stz, lx * stz + ly * ctz
            ly, lz = ly * ctx - lz * stx, ly * stx + lz * ctx
            return (cx + lx, y0 + ly, cz + lz)

        for i in range(segs):
            a0 = (i / segs) * math.tau
            a1 = ((i + 1) / segs) * math.tau
            p0 = pt(r0, 0, a0)
            p1 = pt(r0, 0, a1)
            p2 = pt(r1, height, a1)
            p3 = pt(r1, height, a0)
            self.add_quad(p0, p3, p2, p1, (1.0 / segs * 3.0, height * 0.5))
        # top & bottom caps
        c_top = pt(0, height, 0)
        c_bot = pt(0, 0, 0)
        for i in range(segs):
            a0 = (i / segs) * math.tau
            a1 = ((i + 1) / segs) * math.tau
            self.add_tri(c_top, pt(r1, height, a1), pt(r1, height, a0))
            self.add_tri(c_bot, pt(r0, 0, a0), pt(r0, 0, a1))

    def write(self, path):
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with open(path, "w", encoding="utf-8") as f:
            f.write(f"# NIGHTFALL ULTRA v0.3.0 - Procedural Original Asset: {self.name}\n")
            f.write(f"# License: MIT (Project Original)\n")
            f.write(f"o {self.name}\n")
            for x, y, z in self.verts:
                f.write(f"v {x:.4f} {y:.4f} {z:.4f}\n")
            for u, v in self.uvs:
                f.write(f"vt {u:.4f} {v:.4f}\n")
            for nx, ny, nz in self.norms:
                f.write(f"vn {nx:.4f} {ny:.4f} {nz:.4f}\n")
            for tri in self.faces:
                s = " ".join(f"{vi}/{ti}/{ni}" for vi, ti, ni in tri)
                f.write(f"f {s}\n")


def build_village_house(out):
    m = MeshBuilder("VillageHouse")
    # Main rectangular cottage shell (solid facade prop, 8 x 4.2 x 6m)
    m.add_box(0, 2.1, 0, 8.0, 4.2, 6.0, 0.35)
    # Stone plinth foundation
    m.add_box(0, 0.25, 0, 8.3, 0.5, 6.3, 0.4)
    # Pitched gable roof slopes
    m.add_box(0, 5.15, -1.85, 8.8, 0.22, 4.1, 0.4, rot_x=-0.52)
    m.add_box(0, 5.15, 1.85, 8.8, 0.22, 4.1, 0.4, rot_x=0.52)
    # Roof ridge cap
    m.add_box(0, 6.18, 0, 8.9, 0.25, 0.35, 0.5)
    # Gable triangles
    for sx in (-4.0, 4.0):
        p0 = (sx, 4.2, -3.0); p1 = (sx, 4.2, 3.0); p2 = (sx, 6.15, 0)
        if sx > 0:
            m.add_tri(p0, p2, p1)
        else:
            m.add_tri(p0, p1, p2)
    # Chimney
    m.add_box(2.6, 6.0, 1.1, 0.85, 2.6, 0.85, 0.6)
    m.add_box(2.6, 7.35, 1.1, 1.05, 0.22, 1.05, 0.6)
    # Framed doorway & shuttered windows
    m.add_box(0, 1.15, 3.04, 1.35, 2.3, 0.16, 0.7)
    for wx in (-2.5, 2.5):
        m.add_box(wx, 2.1, 3.04, 1.1, 1.25, 0.14, 0.7)
        m.add_box(wx, 1.42, 3.10, 1.25, 0.12, 0.22, 0.7)
    m.write(os.path.join(out, "VillageHouse.obj"))


def build_streetlamp(out):
    m = MeshBuilder("StreetLamp")
    m.add_cylinder(0, 0, 0, 0.24, 0.18, 0.45, 10)
    m.add_cylinder(0, 0.45, 0, 0.11, 0.065, 3.6, 10)
    m.add_box(0, 4.05, 0.35, 0.08, 0.08, 0.8, 1.0)
    m.add_box(0, 3.85, 0.68, 0.32, 0.42, 0.32, 1.0)
    m.add_box(0, 4.10, 0.68, 0.44, 0.10, 0.44, 1.0)
    m.add_box(0, 3.62, 0.68, 0.26, 0.08, 0.26, 1.0)
    m.write(os.path.join(out, "StreetLamp.obj"))


def build_grave_cross(out):
    m = MeshBuilder("GraveCross")
    m.add_box(0, 0.12, 0, 0.72, 0.24, 0.44, 0.8)
    m.add_box(0, 0.88, 0, 0.22, 1.32, 0.18, 0.8)
    m.add_box(0, 1.12, 0, 0.78, 0.20, 0.18, 0.8)
    m.write(os.path.join(out, "GraveCross.obj"))


def build_wooden_crate(out):
    m = MeshBuilder("WoodenCrate")
    m.add_box(0, 0.5, 0, 0.96, 0.96, 0.96, 0.8)
    for sx in (-0.47, 0.47):
        for sy in (0.07, 0.93):
            m.add_box(0, sy, sx, 1.02, 0.12, 0.08, 1.0)
            m.add_box(sx, sy, 0, 0.08, 0.12, 1.02, 1.0)
    m.add_box(0, 0.5, 0.49, 1.25, 0.10, 0.06, 1.0, rot_z=0.785)
    m.add_box(0, 0.5, -0.49, 1.25, 0.10, 0.06, 1.0, rot_z=-0.785)
    m.write(os.path.join(out, "WoodenCrate.obj"))


def build_steel_barrel(out):
    m = MeshBuilder("SteelBarrel")
    m.add_cylinder(0, 0, 0, 0.30, 0.30, 0.95, 16)
    for y in (0.06, 0.34, 0.62, 0.90):
        m.add_cylinder(0, y, 0, 0.32, 0.32, 0.04, 16)
    m.write(os.path.join(out, "SteelBarrel.obj"))


def build_generator(out):
    m = MeshBuilder("GeneratorConsole")
    m.add_box(0, 0.12, 0, 2.2, 0.24, 1.4, 0.6)
    m.add_box(0, 0.95, -0.1, 1.9, 1.5, 1.0, 0.6)
    m.add_box(-0.45, 1.35, 0.45, 0.75, 0.6, 0.3, 0.8, rot_x=-0.35)
    m.add_cylinder(0.65, 1.65, -0.25, 0.09, 0.08, 0.9, 10)
    m.add_box(0.65, 2.55, -0.25, 0.26, 0.08, 0.26, 1.0)
    m.write(os.path.join(out, "GeneratorConsole.obj"))


def build_iron_gate_arch(out):
    m = MeshBuilder("IronGateArch")
    for sx in (-2.4, 2.4):
        m.add_box(sx, 2.2, 0, 0.95, 4.4, 0.95, 0.5)
        m.add_box(sx, 4.55, 0, 1.25, 0.32, 1.25, 0.5)
    m.add_box(0, 4.35, 0, 5.2, 0.55, 0.72, 0.5)
    m.add_box(0, 4.90, 0, 3.2, 0.55, 0.55, 0.6)
    for bx in (-1.6, -1.2, -0.8, -0.4, 0.0, 0.4, 0.8, 1.2, 1.6):
        m.add_cylinder(bx, 3.9, 0, 0.04, 0.02, 0.45, 8)
    m.write(os.path.join(out, "IronGateArch.obj"))


def build_old_well(out):
    m = MeshBuilder("OldWell")
    for i in range(12):
        a = (i / 12.0) * math.tau
        m.add_box(math.cos(a) * 0.85, 0.45, math.sin(a) * 0.85, 0.48, 0.9, 0.28, 0.8, rot_y=-a + math.pi * 0.5)
    for sx in (-0.85, 0.85):
        m.add_box(sx, 1.65, 0, 0.14, 1.6, 0.14, 0.8)
    m.add_box(0, 2.55, -0.42, 2.3, 0.12, 1.15, 0.6, rot_x=-0.55)
    m.add_box(0, 2.55, 0.42, 2.3, 0.12, 1.15, 0.6, rot_x=0.55)
    m.add_cylinder(-0.8, 1.75, 0, 0.06, 0.06, 1.6, 8, tilt_z=-math.pi * 0.5)
    m.write(os.path.join(out, "OldWell.obj"))


def build_dead_tree(out):
    m = MeshBuilder("DeadTree")
    m.add_cylinder(0, 0, 0, 0.28, 0.16, 2.2, 9)
    m.add_cylinder(0.05, 2.1, 0, 0.16, 0.08, 2.1, 8, tilt_z=0.14)
    branches = [
        (0, 2.1, 0, 0.08, 0.025, 1.6, 0.72, 0.25),
        (0, 2.5, 0, 0.075, 0.02, 1.5, -0.68, -0.45),
        (0.08, 3.0, 0, 0.065, 0.02, 1.35, 0.55, -0.62),
        (0.12, 3.4, 0, 0.055, 0.015, 1.2, -0.48, 0.52),
        (0.18, 3.9, 0, 0.045, 0.015, 1.0, 0.35, 0.35),
    ]
    for bx, by, bz, r0, r1, ln, tz, tx in branches:
        m.add_cylinder(bx, by, bz, r0, r1, ln, 6, tilt_z=tz, tilt_x=tx)
    m.write(os.path.join(out, "DeadTree.obj"))


def build_pickups(out):
    # Fuse
    m = MeshBuilder("PickupFuse")
    m.add_cylinder(0, 0, 0, 0.09, 0.09, 0.42, 12)
    m.add_cylinder(0, 0, 0, 0.11, 0.11, 0.08, 12)
    m.add_cylinder(0, 0.34, 0, 0.11, 0.11, 0.08, 12)
    m.write(os.path.join(out, "PickupFuse.obj"))

    # Key
    m = MeshBuilder("PickupKey")
    m.add_box(0, 0.04, 0, 0.18, 0.04, 0.18, 1.0)
    m.add_box(0.28, 0.04, 0, 0.42, 0.04, 0.05, 1.0)
    m.add_box(0.42, 0.04, -0.06, 0.06, 0.04, 0.10, 1.0)
    m.add_box(0.32, 0.04, -0.05, 0.05, 0.04, 0.08, 1.0)
    m.write(os.path.join(out, "PickupKey.obj"))

    # Medkit
    m = MeshBuilder("PickupMedkit")
    m.add_box(0, 0.14, 0, 0.46, 0.24, 0.34, 1.0)
    m.add_box(0, 0.28, 0, 0.18, 0.05, 0.06, 1.0)
    m.add_box(0, 0.27, 0, 0.06, 0.04, 0.18, 1.0)
    m.write(os.path.join(out, "PickupMedkit.obj"))

    # Ammo box
    m = MeshBuilder("PickupAmmo")
    m.add_box(0, 0.12, 0, 0.42, 0.24, 0.26, 1.0)
    m.add_box(0, 0.25, 0, 0.44, 0.05, 0.28, 1.0)
    m.write(os.path.join(out, "PickupAmmo.obj"))


def build_weapons(out):
    # Pistol
    m = MeshBuilder("WeaponPistol")
    m.add_box(0, 0.06, 0.08, 0.036, 0.055, 0.24, 2.0)  # slide
    m.add_box(0, 0.025, 0.05, 0.032, 0.03, 0.18, 2.0)  # frame
    m.add_box(0, -0.05, -0.03, 0.030, 0.12, 0.048, 2.0, rot_x=0.25)  # grip
    m.write(os.path.join(out, "WeaponPistol.obj"))

    # Shotgun
    m = MeshBuilder("WeaponShotgun")
    m.add_box(0, 0.02, -0.22, 0.045, 0.11, 0.30, 1.5, rot_x=0.1)  # stock
    m.add_box(0, 0.04, 0.06, 0.05, 0.075, 0.28, 1.5)  # receiver
    m.add_cylinder(0, 0.06, 0.18, 0.018, 0.018, 0.56, 10, tilt_x=math.pi * 0.5)  # barrel
    m.add_cylinder(0, 0.015, 0.22, 0.024, 0.024, 0.24, 10, tilt_x=math.pi * 0.5)  # pump
    m.write(os.path.join(out, "WeaponShotgun.obj"))

    # Rifle
    m = MeshBuilder("WeaponRifle")
    m.add_box(0, 0.02, -0.26, 0.042, 0.095, 0.24, 1.5)  # stock
    m.add_box(0, 0.035, 0.02, 0.046, 0.078, 0.34, 1.5)  # receiver
    m.add_box(0, -0.075, 0.04, 0.032, 0.15, 0.065, 1.5, rot_x=0.18)  # mag
    m.add_box(0, 0.038, 0.32, 0.042, 0.058, 0.26, 1.5)  # handguard
    m.add_cylinder(0, 0.042, 0.42, 0.013, 0.013, 0.28, 10, tilt_x=math.pi * 0.5)  # barrel
    m.add_box(0, 0.09, 0.02, 0.028, 0.032, 0.14, 2.0)  # optic
    m.write(os.path.join(out, "WeaponRifle.obj"))


def build_humanoid(name, out, scale=1.0, hunch=0.0, armor=False, gaunt=False, horns=False):
    m = MeshBuilder(name)
    s = scale
    tw = (0.34 if gaunt else (0.58 if armor else 0.44)) * s
    td = (0.20 if gaunt else (0.34 if armor else 0.26)) * s
    # Boots / legs
    for sx in (-0.12 * s, 0.12 * s):
        m.add_box(sx, 0.45 * s, 0, 0.14 * s * (1.2 if armor else 0.9 if gaunt else 1.0), 0.9 * s, 0.16 * s, 1.0)
        m.add_box(sx, 0.07 * s, 0.05 * s, 0.15 * s, 0.14 * s, 0.26 * s, 1.0)
    # Coat skirt / hips
    m.add_box(0, 0.88 * s, 0, tw * 0.96, 0.26 * s, td * 0.96, 1.0)
    # Torso
    m.add_box(0, 1.24 * s, hunch * 0.08 * s, tw, 0.56 * s, td, 1.0, rot_x=hunch * 0.28)
    # Armor shoulder plates / backpack
    if armor:
        for sx in (-tw * 0.62, tw * 0.62):
            m.add_box(sx, 1.48 * s, 0, 0.24 * s, 0.22 * s, 0.28 * s, 1.0)
        m.add_box(0, 1.32 * s, -td * 0.58, tw * 0.7, 0.42 * s, 0.16 * s, 1.0)
    elif name == "PlayerSurvivor":
        m.add_box(0, 1.26 * s, -0.20 * s, 0.30 * s, 0.42 * s, 0.16 * s, 1.0)  # survival pack
        m.add_box(0, 1.48 * s, 0, 0.48 * s, 0.10 * s, 0.28 * s, 1.0)  # jacket collar
    # Arms
    ax_off = tw * 0.58 + 0.06 * s
    arm_w = 0.13 * s * (1.35 if armor else 0.75 if gaunt else 1.0)
    for sx in (-ax_off, ax_off):
        m.add_box(sx, 1.18 * s, hunch * 0.14 * s, arm_w, 0.62 * s, arm_w * 1.1, 1.0, rot_x=-0.35 if gaunt else -0.1)
    # Head & neck
    m.add_cylinder(0, 1.50 * s, hunch * 0.15 * s, 0.08 * s, 0.075 * s, 0.12 * s, 8)
    m.add_box(0, 1.68 * s, hunch * 0.18 * s, 0.22 * s, 0.25 * s, 0.24 * s, 1.2)
    if horns:
        for sx in (-0.11 * s, 0.11 * s):
            m.add_cylinder(sx, 1.78 * s, hunch * 0.15 * s, 0.045 * s, 0.012 * s, 0.26 * s, 6, tilt_z=-0.55 if sx < 0 else 0.55)
    m.write(os.path.join(out, f"{name}.obj"))


def main(repo_root):
    models_dir = os.path.join(repo_root, "Assets", "Models")
    chars_dir = os.path.join(models_dir, "Characters")
    os.makedirs(models_dir, exist_ok=True)
    os.makedirs(chars_dir, exist_ok=True)

    print("Generating original 3D OBJ models...")
    build_village_house(models_dir)
    build_streetlamp(models_dir)
    build_grave_cross(models_dir)
    build_wooden_crate(models_dir)
    build_steel_barrel(models_dir)
    build_generator(models_dir)
    build_iron_gate_arch(models_dir)
    build_old_well(models_dir)
    build_dead_tree(models_dir)
    build_pickups(models_dir)
    build_weapons(models_dir)
    build_humanoid("PlayerSurvivor", chars_dir, scale=1.0, hunch=0.0, armor=False)
    build_humanoid("EnemyWalker", chars_dir, scale=1.0, hunch=0.65)
    build_humanoid("EnemyRunner", chars_dir, scale=0.96, hunch=1.0, gaunt=True)
    build_humanoid("EnemyBruteBoss", chars_dir, scale=1.42, hunch=0.45, armor=True, horns=True)
    print("3D OBJ generation complete.")


if __name__ == "__main__":
    import sys
    main(sys.argv[1] if len(sys.argv) > 1 else ".")
