#!/usr/bin/env python3
"""
NIGHTFALL ULTRA v0.3.0 - Procedural PBR Texture & UI Art Generator
Generates 100% original, legally clean MIT-licensed textures (Albedo, Normal, Mask)
and branding/UI art directly as PNG files using Pillow + pure Python math.
"""
import math
import os
import random
import struct
from PIL import Image, ImageDraw, ImageFilter

OUT_TEX = None
OUT_UI = None
OUT_ASSETS = None


def clamp01(v):
    return 0.0 if v < 0.0 else (1.0 if v > 1.0 else v)


def lerp(a, b, t):
    return a + (b - a) * t


def smooth(t):
    return t * t * (3.0 - 2.0 * t)


def make_grid(period_x, period_y, seed):
    rng = random.Random(seed)
    return [[rng.random() for _ in range(period_x)] for _ in range(period_y)]


def sample_periodic(grid, u, v, px, py):
    x = (u % 1.0) * px
    y = (v % 1.0) * py
    ix = int(x)
    iy = int(y)
    fx = smooth(x - ix)
    fy = smooth(y - iy)
    ix0 = ix % px
    iy0 = iy % py
    ix1 = (ix0 + 1) % px
    iy1 = (iy0 + 1) % py
    a = grid[iy0][ix0]
    b = grid[iy0][ix1]
    c = grid[iy1][ix0]
    d = grid[iy1][ix1]
    return lerp(lerp(a, b, fx), lerp(c, d, fx), fy)


def fbm_field(size, octaves, seed, stretch_y=1):
    """Fast tileable FBM computed by bilinearly upscaling octave grids via Pillow."""
    # Sum float buffers via small grids upscaled with BICUBIC for speed & quality
    acc = [0.0] * (size * size)
    total_amp = 0.0
    amp = 0.5
    rng = random.Random(seed)
    for freq in octaves:
        px = freq
        py = max(2, freq // stretch_y)
        img = Image.new("F", (px, py))
        vals = [rng.random() for _ in range(px * py)]
        img.putdata(vals)
        # Pad 1 pixel wrap border for seamless tiling
        padded = Image.new("F", (px + 2, py + 2))
        padded.paste(img, (1, 1))
        # edges
        padded.paste(img.crop((0, py - 1, px, py)), (1, 0))
        padded.paste(img.crop((0, 0, px, 1)), (1, py + 1))
        padded.paste(img.crop((px - 1, 0, px, py)), (0, 1))
        padded.paste(img.crop((0, 0, 1, py)), (px + 1, 1))
        # corners
        padded.putpixel((0, 0), img.getpixel((px - 1, py - 1)))
        padded.putpixel((px + 1, 0), img.getpixel((0, py - 1)))
        padded.putpixel((0, py + 1), img.getpixel((px - 1, 0)))
        padded.putpixel((px + 1, py + 1), img.getpixel((0, 0)))
        up_w = int(round(size * (px + 2) / px))
        up_h = int(round(size * (py + 2) / py))
        up = padded.resize((up_w, up_h), Image.Resampling.BICUBIC)
        ox = int(round(size / px))
        oy = int(round(size / py))
        cropped = up.crop((ox, oy, ox + size, oy + size))
        data = list(cropped.getdata())
        for i in range(size * size):
            acc[i] += amp * data[i]
        total_amp += amp
        amp *= 0.5
    inv = 1.0 / max(total_amp, 1e-6)
    return [clamp01(v * inv) for v in acc]


def save_gray(vals, size, path):
    buf = bytes(int(clamp01(v) * 255) for v in vals)
    Image.frombytes("L", (size, size), buf).save(path, optimize=True)


def save_rgb(r_vals, g_vals, b_vals, size, path):
    buf = bytearray(size * size * 3)
    for i in range(size * size):
        j = i * 3
        buf[j] = int(clamp01(r_vals[i]) * 255)
        buf[j + 1] = int(clamp01(g_vals[i]) * 255)
        buf[j + 2] = int(clamp01(b_vals[i]) * 255)
    Image.frombytes("RGB", (size, size), bytes(buf)).save(path, optimize=True)


def save_normal(height, size, strength, path):
    buf = bytearray(size * size * 3)
    for y in range(size):
        ym = ((y - 1) % size) * size
        yp = ((y + 1) % size) * size
        yc = y * size
        for x in range(size):
            xm = (x - 1) % size
            xp = (x + 1) % size
            dx = (height[yc + xm] - height[yc + xp]) * strength
            dy = (height[ym + x] - height[yp + x]) * strength
            dz = 1.0
            inv = 1.0 / math.sqrt(dx * dx + dy * dy + dz * dz)
            j = (yc + x) * 3
            buf[j] = int(clamp01(dx * inv * 0.5 + 0.5) * 255)
            buf[j + 1] = int(clamp01(dy * inv * 0.5 + 0.5) * 255)
            buf[j + 2] = int(clamp01(dz * inv * 0.5 + 0.5) * 255)
    Image.frombytes("RGB", (size, size), bytes(buf)).save(path, optimize=True)


def save_mask(metallic, ao, smooth_vals, size, path):
    """URP Lit MaskMap: R=Metallic, G=AO, B=DetailMask(0), A=Smoothness."""
    buf = bytearray(size * size * 4)
    for i in range(size * size):
        j = i * 4
        buf[j] = int(clamp01(metallic[i]) * 255)
        buf[j + 1] = int(clamp01(ao[i]) * 255)
        buf[j + 2] = 0
        buf[j + 3] = int(clamp01(smooth_vals[i]) * 255)
    Image.frombytes("RGBA", (size, size), bytes(buf)).save(path, optimize=True)


def gen_concrete(size=512):
    n1 = fbm_field(size, [4, 8, 16, 32, 64, 128], 101)
    n2 = fbm_field(size, [8, 16, 32, 64], 102)
    h, r, g, b, met, ao, sm = [], [], [], [], [], [], []
    for y in range(size):
        v = y / size
        slab_y = abs((v * 2.0) % 1.0 - 0.5)
        seam_y = 1.0 if slab_y > 0.492 else 0.0
        for x in range(size):
            u = x / size
            idx = y * size + x
            slab_x = abs((u * 2.0) % 1.0 - 0.5)
            seam = max(seam_y, 1.0 if slab_x > 0.492 else 0.0)
            damp = clamp01((n2[idx] - 0.52) * 3.0)
            moss = clamp01((n2[idx] - 0.62) * 3.2) * (0.4 + 0.6 * seam)
            hv = n1[idx] * (1.0 - 0.55 * seam)
            h.append(hv)
            base = 0.25 + 0.24 * n1[idx]
            cr = base * (1.0 - 0.35 * damp) * (1.0 - 0.45 * moss) + 0.04 * moss
            cg = base * 0.98 * (1.0 - 0.30 * damp) * (1.0 - 0.20 * moss) + 0.09 * moss
            cb = base * 0.93 * (1.0 - 0.25 * damp) * (1.0 - 0.50 * moss) + 0.03 * moss
            if seam > 0.5:
                cr *= 0.45; cg *= 0.45; cb *= 0.45
            r.append(cr); g.append(cg); b.append(cb)
            met.append(0.02)
            ao.append(lerp(0.62 + 0.38 * n1[idx], 0.28, seam))
            sm.append(lerp(0.18 + 0.14 * n1[idx], 0.72, damp) * (1.0 - 0.5 * seam))
    save_rgb(r, g, b, size, os.path.join(OUT_TEX, "Concrete_albedo.png"))
    save_normal(h, size, 4.5, os.path.join(OUT_TEX, "Concrete_normal.png"))
    save_mask(met, ao, sm, size, os.path.join(OUT_TEX, "Concrete_mask.png"))


def gen_cobblestone(size=512):
    n = fbm_field(size, [8, 16, 32, 64, 128], 201)
    damp_n = fbm_field(size, [4, 8, 16, 32], 202)
    h, r, g, b, met, ao, sm = [], [], [], [], [], [], []
    rows, cols = 8, 6
    rng = random.Random(203)
    cell_shade = [[0.72 + 0.45 * rng.random() for _ in range(cols)] for _ in range(rows)]
    cell_tint = [[(rng.random() - 0.5) * 0.06 for _ in range(cols)] for _ in range(rows)]
    for y in range(size):
        v = y / size
        ry = v * rows
        row = int(ry) % rows
        fy = ry - int(ry)
        offset = 0.5 if row % 2 else 0.0
        for x in range(size):
            u = x / size
            idx = y * size + x
            cx = (u * cols + offset)
            col = int(cx) % cols
            fx = cx - int(cx)
            # wobble stone edge slightly
            wob = (n[idx] - 0.5) * 0.09
            dx = min(fx, 1.0 - fx) + wob
            dy = min(fy, 1.0 - fy) + wob
            edge = clamp01(min(dx, dy) / 0.14)
            dome = smooth(edge)
            stone_h = dome * (0.65 + 0.35 * n[idx])
            h.append(stone_h)
            damp = clamp01((damp_n[idx] - 0.46) * 2.8)
            shade = cell_shade[row][col]
            tint = cell_tint[row][col]
            stone_r = (0.24 + tint) * shade * (0.65 + 0.55 * n[idx])
            stone_g = (0.23 + tint * 0.5) * shade * (0.65 + 0.55 * n[idx])
            stone_b = (0.22 - tint * 0.3) * shade * (0.65 + 0.55 * n[idx])
            mud_r, mud_g, mud_b = 0.09, 0.08, 0.06
            cr = lerp(mud_r, stone_r, dome) * lerp(1.0, 0.68, damp)
            cg = lerp(mud_g, stone_g, dome) * lerp(1.0, 0.70, damp)
            cb = lerp(mud_b, stone_b, dome) * lerp(1.0, 0.74, damp)
            r.append(cr); g.append(cg); b.append(cb)
            met.append(0.03)
            ao.append(lerp(0.25, 0.78 + 0.22 * n[idx], dome))
            sm.append(lerp(0.55 * damp + 0.15, 0.28 + 0.48 * damp, dome))
    save_rgb(r, g, b, size, os.path.join(OUT_TEX, "Cobblestone_albedo.png"))
    save_normal(h, size, 8.0, os.path.join(OUT_TEX, "Cobblestone_normal.png"))
    save_mask(met, ao, sm, size, os.path.join(OUT_TEX, "Cobblestone_mask.png"))


def gen_brick(size=512):
    n = fbm_field(size, [8, 16, 32, 64, 128], 301)
    soot = fbm_field(size, [4, 8, 16], 302)
    h, r, g, b, met, ao, sm = [], [], [], [], [], [], []
    rows, cols = 10, 5
    rng = random.Random(303)
    bvar = [[0.78 + 0.38 * rng.random() for _ in range(cols)] for _ in range(rows)]
    for y in range(size):
        v = y / size
        ry = v * rows
        row = int(ry) % rows
        fy = ry - int(ry)
        off = 0.5 if row % 2 else 0.0
        for x in range(size):
            u = x / size
            idx = y * size + x
            cx = u * cols + off
            col = int(cx) % cols
            fx = cx - int(cx)
            mortar_y = 1.0 if (fy < 0.09 or fy > 0.91) else 0.0
            mortar_x = 1.0 if (fx < 0.045 or fx > 0.955) else 0.0
            mortar = max(mortar_x, mortar_y)
            hv = lerp(0.58 + 0.42 * n[idx], 0.18 * n[idx], mortar)
            h.append(hv)
            sv = bvar[row][col] * (0.72 + 0.45 * n[idx]) * (1.0 - 0.32 * soot[idx])
            br, bg, bb = 0.36 * sv, 0.15 * sv, 0.11 * sv
            mr, mg, mb = 0.22 * (0.7 + 0.4 * n[idx]), 0.21 * (0.7 + 0.4 * n[idx]), 0.19 * (0.7 + 0.4 * n[idx])
            r.append(lerp(br, mr, mortar))
            g.append(lerp(bg, mg, mortar))
            b.append(lerp(bb, mb, mortar))
            met.append(0.01)
            ao.append(lerp(0.85, 0.35, mortar))
            sm.append(lerp(0.18 + 0.12 * soot[idx], 0.08, mortar))
    save_rgb(r, g, b, size, os.path.join(OUT_TEX, "Brick_albedo.png"))
    save_normal(h, size, 7.5, os.path.join(OUT_TEX, "Brick_normal.png"))
    save_mask(met, ao, sm, size, os.path.join(OUT_TEX, "Brick_mask.png"))


def gen_wood(size=512):
    grain = fbm_field(size, [4, 8, 16, 32, 64], 401, stretch_y=4)
    wear = fbm_field(size, [4, 8, 16, 32], 402)
    h, r, g, b, met, ao, sm = [], [], [], [], [], [], []
    planks = 6
    rng = random.Random(403)
    pvar = [0.78 + 0.42 * rng.random() for _ in range(planks)]
    for y in range(size):
        v = y / size
        for x in range(size):
            u = x / size
            idx = y * size + x
            pu = u * planks
            pi = int(pu) % planks
            pf = pu - int(pu)
            seam = 1.0 if (pf < 0.032 or pf > 0.968) else 0.0
            rings = 0.5 + 0.5 * math.sin((pf * 16.0 + grain[idx] * 5.0) * math.pi)
            hv = (0.55 * grain[idx] + 0.35 * rings) * (1.0 - 0.85 * seam)
            h.append(hv)
            s = pvar[pi] * (0.62 + 0.35 * rings + 0.25 * grain[idx]) * (0.78 + 0.3 * wear[idx])
            r.append(0.28 * s * (1.0 - 0.65 * seam))
            g.append(0.18 * s * (1.0 - 0.65 * seam))
            b.append(0.10 * s * (1.0 - 0.65 * seam))
            met.append(0.01)
            ao.append(lerp(0.76 + 0.24 * rings, 0.2, seam))
            sm.append(lerp(0.22 + 0.22 * wear[idx], 0.05, seam))
    save_rgb(r, g, b, size, os.path.join(OUT_TEX, "Wood_albedo.png"))
    save_normal(h, size, 6.0, os.path.join(OUT_TEX, "Wood_normal.png"))
    save_mask(met, ao, sm, size, os.path.join(OUT_TEX, "Wood_mask.png"))


def gen_plaster(size=512):
    n = fbm_field(size, [4, 8, 16, 32, 64, 128], 501)
    stain = fbm_field(size, [4, 8, 16], 502)
    h, r, g, b, met, ao, sm = [], [], [], [], [], [], []
    for y in range(size):
        v = y / size
        damp_band = clamp01((v - 0.55) * 2.2)
        for x in range(size):
            idx = y * size + x
            peel = clamp01((n[idx] - 0.66) * 8.0)
            h.append(lerp(0.72 + 0.22 * n[idx], 0.32 * n[idx], peel))
            base = 0.42 + 0.18 * n[idx]
            cr = lerp(base, 0.22, peel) * (1.0 - 0.35 * damp_band * stain[idx])
            cg = lerp(base * 0.96, 0.20, peel) * (1.0 - 0.30 * damp_band * stain[idx])
            cb = lerp(base * 0.87, 0.17, peel) * (1.0 - 0.38 * damp_band * stain[idx])
            r.append(cr); g.append(cg); b.append(cb)
            met.append(0.0)
            ao.append(lerp(0.86, 0.45, peel))
            sm.append(lerp(0.14, 0.34, damp_band * stain[idx]))
    save_rgb(r, g, b, size, os.path.join(OUT_TEX, "Plaster_albedo.png"))
    save_normal(h, size, 5.0, os.path.join(OUT_TEX, "Plaster_normal.png"))
    save_mask(met, ao, sm, size, os.path.join(OUT_TEX, "Plaster_mask.png"))


def gen_roof_slate(size=512):
    n = fbm_field(size, [8, 16, 32, 64], 601)
    h, r, g, b, met, ao, sm = [], [], [], [], [], [], []
    rows, cols = 8, 8
    rng = random.Random(602)
    svar = [[0.78 + 0.42 * rng.random() for _ in range(cols)] for _ in range(rows)]
    for y in range(size):
        v = y / size
        ry = v * rows
        row = int(ry) % rows
        fy = ry - int(ry)
        off = 0.5 if row % 2 else 0.0
        for x in range(size):
            u = x / size
            idx = y * size + x
            cx = u * cols + off
            col = int(cx) % cols
            fx = cx - int(cx)
            gap = 1.0 if (fx < 0.03 or fx > 0.97 or fy < 0.05) else 0.0
            hv = (0.35 + 0.55 * (1.0 - fy) + 0.15 * n[idx]) * (1.0 - 0.8 * gap)
            h.append(hv)
            s = svar[row][col] * (0.72 + 0.42 * n[idx])
            r.append(0.13 * s * (1.0 - 0.6 * gap))
            g.append(0.15 * s * (1.0 - 0.6 * gap))
            b.append(0.19 * s * (1.0 - 0.6 * gap))
            met.append(0.08)
            ao.append(lerp(0.65 + 0.35 * (1.0 - fy), 0.2, gap))
            sm.append(lerp(0.45 + 0.25 * n[idx], 0.1, gap))
    save_rgb(r, g, b, size, os.path.join(OUT_TEX, "RoofSlate_albedo.png"))
    save_normal(h, size, 6.5, os.path.join(OUT_TEX, "RoofSlate_normal.png"))
    save_mask(met, ao, sm, size, os.path.join(OUT_TEX, "RoofSlate_mask.png"))


def gen_mud(size=512):
    n1 = fbm_field(size, [4, 8, 16, 32, 64, 128], 701)
    n2 = fbm_field(size, [4, 8, 16], 702)
    h, r, g, b, met, ao, sm = [], [], [], [], [], [], []
    for i in range(size * size):
        wet = clamp01((n2[i] - 0.48) * 3.2)
        h.append(n1[i] * lerp(1.0, 0.35, wet))
        r.append(lerp(0.17, 0.08, wet) * (0.7 + 0.6 * n1[i]))
        g.append(lerp(0.13, 0.065, wet) * (0.7 + 0.6 * n1[i]))
        b.append(lerp(0.09, 0.055, wet) * (0.7 + 0.6 * n1[i]))
        met.append(0.02)
        ao.append(0.55 + 0.45 * n1[i])
        sm.append(lerp(0.15, 0.85, wet))
    save_rgb(r, g, b, size, os.path.join(OUT_TEX, "MudGround_albedo.png"))
    save_normal(h, size, 6.0, os.path.join(OUT_TEX, "MudGround_normal.png"))
    save_mask(met, ao, sm, size, os.path.join(OUT_TEX, "MudGround_mask.png"))


def gen_rusted_metal(size=512):
    n1 = fbm_field(size, [4, 8, 16, 32, 64, 128], 801)
    n2 = fbm_field(size, [4, 8, 16, 32], 802)
    h, r, g, b, met, ao, sm = [], [], [], [], [], [], []
    for i in range(size * size):
        rust = clamp01((n2[i] - 0.44) * 3.5)
        h.append(lerp(0.6 + 0.2 * n1[i], 0.35 + 0.5 * n1[i], rust))
        mr, mg, mb = 0.22 * (0.8 + 0.4 * n1[i]), 0.24 * (0.8 + 0.4 * n1[i]), 0.26 * (0.8 + 0.4 * n1[i])
        rr, rg, rb = 0.32 * (0.7 + 0.5 * n1[i]), 0.13 * (0.7 + 0.5 * n1[i]), 0.06 * (0.7 + 0.5 * n1[i])
        r.append(lerp(mr, rr, rust))
        g.append(lerp(mg, rg, rust))
        b.append(lerp(mb, rb, rust))
        met.append(lerp(0.88, 0.12, rust))
        ao.append(lerp(0.9, 0.65, rust))
        sm.append(lerp(0.62, 0.18, rust))
    save_rgb(r, g, b, size, os.path.join(OUT_TEX, "RustedMetal_albedo.png"))
    save_normal(h, size, 5.5, os.path.join(OUT_TEX, "RustedMetal_normal.png"))
    save_mask(met, ao, sm, size, os.path.join(OUT_TEX, "RustedMetal_mask.png"))


def gen_moss_stone(size=512):
    n = fbm_field(size, [4, 8, 16, 32, 64, 128], 901)
    m = fbm_field(size, [4, 8, 16, 32], 902)
    h, r, g, b, met, ao, sm = [], [], [], [], [], [], []
    for i in range(size * size):
        moss = clamp01((m[i] - 0.50) * 3.0)
        h.append(n[i])
        sr, sg, sb = 0.26 * (0.65 + 0.6 * n[i]), 0.26 * (0.65 + 0.6 * n[i]), 0.27 * (0.65 + 0.6 * n[i])
        mr, mg, mb = 0.08 * (0.7 + 0.5 * n[i]), 0.18 * (0.7 + 0.5 * n[i]), 0.07 * (0.7 + 0.5 * n[i])
        r.append(lerp(sr, mr, moss)); g.append(lerp(sg, mg, moss)); b.append(lerp(sb, mb, moss))
        met.append(0.02)
        ao.append(0.6 + 0.4 * n[i])
        sm.append(lerp(0.32, 0.12, moss))
    save_rgb(r, g, b, size, os.path.join(OUT_TEX, "MossStone_albedo.png"))
    save_normal(h, size, 6.0, os.path.join(OUT_TEX, "MossStone_normal.png"))
    save_mask(met, ao, sm, size, os.path.join(OUT_TEX, "MossStone_mask.png"))


def gen_wet_puddle(size=256):
    n = fbm_field(size, [4, 8, 16, 32], 1001)
    h, r, g, b, met, ao, sm = [], [], [], [], [], [], []
    centers = [(0.3, 0.4), (0.72, 0.62), (0.52, 0.22)]
    for y in range(size):
        v = y / size
        for x in range(size):
            u = x / size
            idx = y * size + x
            rip = 0.0
            for cx, cy in centers:
                du = min(abs(u - cx), 1.0 - abs(u - cx))
                dv = min(abs(v - cy), 1.0 - abs(v - cy))
                d = math.sqrt(du * du + dv * dv)
                rip += math.sin(d * 95.0) * math.exp(-d * 10.0) * 0.12
            h.append(clamp01(0.5 + rip + (n[idx] - 0.5) * 0.08))
            r.append(0.05); g.append(0.06); b.append(0.08)
            met.append(0.18)
            ao.append(1.0)
            sm.append(0.94)
    save_rgb(r, g, b, size, os.path.join(OUT_TEX, "WetPuddle_albedo.png"))
    save_normal(h, size, 3.0, os.path.join(OUT_TEX, "WetPuddle_normal.png"))
    save_mask(met, ao, sm, size, os.path.join(OUT_TEX, "WetPuddle_mask.png"))


def gen_skin_and_fabric(size=256):
    n = fbm_field(size, [4, 8, 16, 32, 64], 1101)
    h, r, g, b = [], [], [], []
    for i in range(size * size):
        h.append(n[i])
        vein = clamp01((0.46 - abs(n[i] - 0.5)) * 10.0)
        r.append(0.32 + 0.15 * n[i] - 0.10 * vein)
        g.append(0.35 + 0.12 * n[i] - 0.16 * vein)
        b.append(0.28 + 0.10 * n[i] - 0.10 * vein)
    save_rgb(r, g, b, size, os.path.join(OUT_TEX, "SkinInfected_albedo.png"))
    save_normal(h, size, 4.0, os.path.join(OUT_TEX, "SkinInfected_normal.png"))

    n2 = fbm_field(size, [8, 16, 32, 64], 1102)
    hf, rf, gf, bf = [], [], [], []
    for y in range(size):
        for x in range(size):
            i = y * size + x
            weave = 0.5 + 0.5 * ((x + y) % 4 < 2)
            hv = 0.7 * n2[i] + 0.3 * weave
            hf.append(hv)
            s = 0.75 + 0.35 * hv
            rf.append(0.11 * s); gf.append(0.14 * s); bf.append(0.18 * s)
    save_rgb(rf, gf, bf, size, os.path.join(OUT_TEX, "FabricCoat_albedo.png"))
    save_normal(hf, size, 3.0, os.path.join(OUT_TEX, "FabricCoat_normal.png"))


def gen_sprites():
    # Rain drop
    img = Image.new("RGBA", (64, 256), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    for y in range(256):
        a = int(255 * math.sin(math.pi * y / 255.0) ** 1.6)
        d.line([(28, y), (36, y)], fill=(190, 215, 245, a))
    img = img.filter(ImageFilter.GaussianBlur(2.5))
    img.save(os.path.join(OUT_TEX, "RainDrop.png"))

    # Fog puff
    s = 256
    buf = bytearray(s * s * 4)
    n = fbm_field(s, [4, 8, 16, 32], 1201)
    for y in range(s):
        for x in range(s):
            dx = (x / (s - 1)) * 2 - 1
            dy = (y / (s - 1)) * 2 - 1
            dist = math.sqrt(dx * dx + dy * dy)
            fall = clamp01(1.0 - dist) ** 2.2
            a = fall * (0.45 + 0.55 * n[y * s + x])
            j = (y * s + x) * 4
            buf[j] = 175; buf[j + 1] = 190; buf[j + 2] = 210; buf[j + 3] = int(clamp01(a) * 180)
    Image.frombytes("RGBA", (s, s), bytes(buf)).save(os.path.join(OUT_TEX, "FogPuff.png"))

    # Muzzle flash
    img = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx, cy = 128, 128
    for ang_deg in range(0, 360, 30):
        ang = math.radians(ang_deg)
        length = 115 if ang_deg % 60 == 0 else 72
        x2 = cx + math.cos(ang) * length
        y2 = cy + math.sin(ang) * length
        px = -math.sin(ang) * 16
        py = math.cos(ang) * 16
        d.polygon([(cx + px, cy + py), (x2, y2), (cx - px, cy - py)], fill=(255, 185, 90, 220))
    d.ellipse([cx - 38, cy - 38, cx + 38, cy + 38], fill=(255, 245, 210, 255))
    img = img.filter(ImageFilter.GaussianBlur(3.0))
    img.save(os.path.join(OUT_TEX, "MuzzleFlash.png"))

    # Blood splatter
    img = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    rng = random.Random(1202)
    for _ in range(38):
        ang = rng.random() * math.tau
        rad = rng.random() ** 1.4 * 95
        r0 = rng.randint(5, 22)
        px = 128 + math.cos(ang) * rad
        py = 128 + math.sin(ang) * rad
        c = (rng.randint(105, 155), rng.randint(8, 22), rng.randint(8, 20), rng.randint(170, 245))
        d.ellipse([px - r0, py - r0, px + r0, py + r0], fill=c)
    img = img.filter(ImageFilter.GaussianBlur(1.5))
    img.save(os.path.join(OUT_TEX, "BloodSplatter.png"))

    # Crosshair
    img = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    col = (235, 240, 245, 230)
    d.line([(64, 18), (64, 44)], fill=col, width=4)
    d.line([(64, 84), (64, 110)], fill=col, width=4)
    d.line([(18, 64), (44, 64)], fill=col, width=4)
    d.line([(84, 64), (110, 64)], fill=col, width=4)
    d.ellipse([61, 61, 67, 67], fill=(220, 60, 50, 240))
    img.save(os.path.join(OUT_TEX, "Crosshair.png"))


def gen_icon_and_branding():
    # App Icon 1024x1024: dramatic crimson eclipse moon over Gothic village spire silhouette
    s = 1024
    img = Image.new("RGB", (s, s), (6, 9, 15))
    d = ImageDraw.Draw(img)
    # radial night sky glow
    for r in range(520, 0, -4):
        t = 1.0 - r / 520.0
        col = (int(6 + 68 * t * t), int(9 + 14 * t * t), int(15 + 18 * t * t))
        d.ellipse([512 - r, 410 - r, 512 + r, 410 + r], fill=col)
    # Crimson moon
    d.ellipse([512 - 235, 390 - 235, 512 + 235, 390 + 235], fill=(195, 24, 22))
    # Crescent shadow bite
    d.ellipse([585 - 205, 330 - 205, 585 + 205, 330 + 205], fill=(12, 11, 18))
    # Mist band
    mist = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    md = ImageDraw.Draw(mist)
    md.rectangle([0, 620, s, s], fill=(26, 32, 46, 150))
    mist = mist.filter(ImageFilter.GaussianBlur(50))
    img = Image.alpha_composite(img.convert("RGBA"), mist).convert("RGB")
    d = ImageDraw.Draw(img)
    # Village silhouette foreground
    d.polygon([(0, 1024), (0, 740), (140, 700), (220, 620), (310, 680),
               (390, 680), (420, 560), (450, 680), (490, 680),
               (512, 470), (534, 680), (585, 680), (630, 600),
               (720, 660), (830, 710), (1024, 730), (1024, 1024)], fill=(5, 7, 11))
    # Tiny glowing chapel window
    d.rectangle([504, 600, 520, 636], fill=(255, 165, 65))
    d.rectangle([255, 720, 272, 748], fill=(255, 145, 55))
    d.rectangle([758, 740, 775, 766], fill=(255, 145, 55))
    # Diagonal rain streaks
    rng = random.Random(2026)
    rain = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    rd = ImageDraw.Draw(rain)
    for _ in range(180):
        x = rng.randint(0, s)
        y = rng.randint(0, s)
        ln = rng.randint(35, 95)
        rd.line([(x, y), (x - ln // 6, y + ln)], fill=(190, 210, 240, rng.randint(30, 85)), width=2)
    img = Image.alpha_composite(img.convert("RGBA"), rain).convert("RGB")
    img.save(os.path.join(OUT_ASSETS, "Icon.png"), optimize=True)

    # Splash & Title Backdrop (1280x720)
    w, h = 1280, 720
    sp = Image.new("RGB", (w, h), (5, 8, 14))
    sd = ImageDraw.Draw(sp)
    for y in range(h):
        t = y / (h - 1)
        sd.line([(0, y), (w, y)], fill=(int(5 + 22 * (1 - abs(t - 0.45))), int(8 + 20 * (1 - t)), int(14 + 34 * (1 - t))))
    # Distant crimson moon glow
    glow = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    for rad in range(360, 20, -10):
        alpha = int(12 * (1.0 - rad / 360.0))
        gd.ellipse([900 - rad, 210 - rad, 900 + rad, 210 + rad], fill=(170, 35, 30, alpha))
    gd.ellipse([835, 145, 965, 275], fill=(190, 36, 32, 235))
    gd.ellipse([875, 130, 985, 250], fill=(10, 14, 24, 235))
    sp = Image.alpha_composite(sp.convert("RGBA"), glow.filter(ImageFilter.GaussianBlur(1.5))).convert("RGB")
    sd = ImageDraw.Draw(sp)
    # Distant village ridge & church spire
    pts = [(0, h), (0, 490), (110, 465), (170, 410), (240, 465), (340, 470),
           (390, 395), (470, 445), (560, 475), (650, 450), (705, 325), (725, 260),
           (745, 325), (795, 445), (910, 465), (990, 410), (1080, 440), (1160, 480),
           (1280, 465), (1280, h)]
    sd.polygon(pts, fill=(7, 9, 13))
    # Warm lantern spots
    for lx, ly in [(198, 460), (425, 445), (725, 395), (1020, 460)]:
        lg = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        ld = ImageDraw.Draw(lg)
        ld.ellipse([lx - 42, ly - 42, lx + 42, ly + 42], fill=(255, 145, 55, 95))
        ld.ellipse([lx - 5, ly - 8, lx + 5, ly + 8], fill=(255, 210, 120, 255))
        sp = Image.alpha_composite(sp.convert("RGBA"), lg.filter(ImageFilter.GaussianBlur(8))).convert("RGB")
    # Heavy rolling mist
    mist = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    md = ImageDraw.Draw(mist)
    md.rectangle([0, 445, w, h], fill=(22, 28, 40, 145))
    sp = Image.alpha_composite(sp.convert("RGBA"), mist.filter(ImageFilter.GaussianBlur(42))).convert("RGB")
    # Rain
    rain = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    rd = ImageDraw.Draw(rain)
    rng = random.Random(2027)
    for _ in range(360):
        x = rng.randint(0, w)
        y = rng.randint(0, h)
        ln = rng.randint(25, 80)
        rd.line([(x, y), (x - ln // 6, y + ln)], fill=(195, 215, 240, rng.randint(20, 70)), width=1)
    sp = Image.alpha_composite(sp.convert("RGBA"), rain).convert("RGB")
    sp.save(os.path.join(OUT_UI, "SplashScreen.png"), optimize=True)
    sp.save(os.path.join(OUT_UI, "TitleBackdrop.png"), optimize=True)

    # Subtle film grain tile
    gbuf = bytes(int(128 + (random.Random(999 + i).random() - 0.5) * 90) for i in range(256 * 256))
    Image.frombytes("L", (256, 256), gbuf).save(os.path.join(OUT_UI, "NoiseOverlay.png"), optimize=True)


def main(repo_root):
    global OUT_TEX, OUT_UI, OUT_ASSETS
    OUT_ASSETS = os.path.join(repo_root, "Assets")
    OUT_TEX = os.path.join(OUT_ASSETS, "Textures")
    OUT_UI = os.path.join(OUT_ASSETS, "UI")
    os.makedirs(OUT_TEX, exist_ok=True)
    os.makedirs(OUT_UI, exist_ok=True)

    print("Generating PBR textures...")
    gen_concrete(512)
    gen_cobblestone(512)
    gen_brick(512)
    gen_wood(512)
    gen_plaster(512)
    gen_roof_slate(512)
    gen_mud(512)
    gen_rusted_metal(512)
    gen_moss_stone(512)
    gen_wet_puddle(256)
    gen_skin_and_fabric(256)
    print("Generating sprites & UI art...")
    gen_sprites()
    gen_icon_and_branding()
    print("Textures & UI generation complete.")


if __name__ == "__main__":
    import sys
    main(sys.argv[1] if len(sys.argv) > 1 else ".")
