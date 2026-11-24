"""Generate AAA PBR maps for JejuCozyLoft (Unity Standard workflow).

Outputs to Assets/JejuCozyLoft/Textures/:
  jeju_reed_plume_alpha.png      1024x1024 RGBA  alpha-cutout reed/silver-grass tuft card (v=0 root, v=1 tip)
  conv_store_interior.png        1024x512  RGB   night 24h convenience-store interior backdrop
  *_metsmooth.png   RGBA  R=Metallic, G=B=0, A=Smoothness   (_MetallicGlossMap, import sRGB OFF)
  *_norm.png        RGB   tangent-space OpenGL normal       (_BumpMap, import as Normal map)
  *_ao.png          RGB   greyscale ambient occlusion       (_OcclusionMap, import sRGB OFF)
All material maps are derived from the existing diffuse textures and keep them seamless (wrap-mode filters).
Run:  python Tools/generate_aaa_pbr_maps.py [reed|store|mats|verify]
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage as ndi

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
TEX = os.path.join(ROOT, "Assets", "JejuCozyLoft", "Textures")


# ----------------------------------------------------------------------------- helpers
def load(name, size=None):
    im = Image.open(os.path.join(TEX, name)).convert("RGB")
    if size and im.size[0] != size:
        # wrap-aware bicubic upscale so tiling stays seamless
        w = im.size[0]
        big = Image.new("RGB", (w * 3, w * 3))
        for i in range(3):
            for j in range(3):
                big.paste(im, (i * w, j * w))
        big = big.resize((w * 3 * size // w, w * 3 * size // w), Image.BICUBIC)
        im = big.crop((size, size, 2 * size, 2 * size))
    return np.asarray(im, dtype=np.float32) / 255.0


def lum(rgb):
    return rgb[..., 0] * 0.2126 + rgb[..., 1] * 0.7152 + rgb[..., 2] * 0.0722


def blur(a, s):
    return ndi.gaussian_filter(a, s, mode="wrap")


def sstep(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0 + 1e-8), 0, 1)
    return t * t * (3 - 2 * t)


def lerp(a, b, t):
    return a + (b - a) * t


def norm01(a):
    lo, hi = np.percentile(a, 1), np.percentile(a, 99)
    return np.clip((a - lo) / (hi - lo + 1e-8), 0, 1)


def fft_noise(n, seed, sigma_x, sigma_y=None, angle=0.0):
    """Seamless band-limited noise (periodic by construction). Anisotropic via sigma_x/sigma_y in px."""
    rng = np.random.default_rng(seed)
    sigma_y = sigma_y or sigma_x
    f = np.fft.fft2(rng.standard_normal((n, n)).astype(np.float32))
    ky, kx = np.meshgrid(np.fft.fftfreq(n), np.fft.fftfreq(n), indexing="ij")
    c, s = math.cos(angle), math.sin(angle)
    u = kx * c + ky * s
    v = -kx * s + ky * c
    filt = np.exp(-0.5 * ((u * sigma_x * 2 * math.pi) ** 2 + (v * sigma_y * 2 * math.pi) ** 2))
    out = np.real(np.fft.ifft2(f * filt)).astype(np.float32)
    out -= out.mean()
    return out / (out.std() + 1e-8)


def height_to_normal(h, strength):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 0.5 * strength
    dr = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 0.5 * strength  # d/d(row)
    nx, ny, nz = -dx, dr, np.ones_like(h)  # OpenGL (Y+ up): ny = dh/drow
    ln = np.sqrt(nx * nx + ny * ny + nz * nz)
    n = np.stack([nx / ln, ny / ln, nz / ln], -1)
    return n * 0.5 + 0.5


def save_rgb(arr, name):
    Image.fromarray((np.clip(arr, 0, 1) * 255 + 0.5).astype(np.uint8), "RGB").save(os.path.join(TEX, name), optimize=True)
    print("  wrote", name, arr.shape[1], "x", arr.shape[0], "RGB")


def save_metsmooth(metal, smooth, name):
    h, w = smooth.shape
    m = np.broadcast_to(metal, (h, w)).astype(np.float32)
    arr = np.stack([m, np.zeros_like(m), np.zeros_like(m), np.clip(smooth, 0, 1)], -1)
    Image.fromarray((arr * 255 + 0.5).astype(np.uint8), "RGBA").save(os.path.join(TEX, name), optimize=True)
    print("  wrote", name, w, "x", h, "RGBA  smooth mean=%.3f" % smooth.mean())


def save_ao(ao, name):
    ao = np.clip(ao, 0, 1)
    save_rgb(np.stack([ao, ao, ao], -1), name)


# ----------------------------------------------------------------------------- material maps
def wood_maps(diff_name, prefix, face_s, groove_s, groove_thr, ao_strength, grain_amp, deck=False):
    d = load(diff_name)
    n = d.shape[0]
    L = lum(d)
    cav_fine = np.clip(blur(L, 2.5 * n / 2048) - L, 0, None)
    cav_wide = np.clip(blur(L, 9 * n / 2048) - L, 0, None)
    # grooves are long continuous dark lines; grain is short/broken -> directional averaging separates them
    if deck:   # soft weathered plank gaps: wide cavities, long horizontal runs, ignore nail columns
        cf = cav_fine * 0.25 + cav_wide
        cf = np.minimum(cf, np.percentile(cf, 93))   # cap so short strong blobs (nails/knots) can't masquerade as plank gaps
        line = ndi.uniform_filter1d(cf, int(401 * n / 2048), axis=1, mode='wrap')
        line = blur(line, 2.0)
        thr = np.percentile(line, groove_thr)
    else:
        cf = cav_fine + cav_wide * 0.6
        ph = ndi.uniform_filter1d(cf, int(129 * n / 2048), axis=1, mode='wrap')
        pv = ndi.uniform_filter1d(cf, int(61 * n / 2048), axis=0, mode='wrap')
        line = np.maximum(ph, pv)
        thr = groove_thr
    groove = sstep(thr[0], thr[1], line)
    groove = np.clip(blur(groove, (2.2 if not deck else 1.2) * n / 2048), 0, 1)
    grain = (L - blur(L, 6 * n / 2048))
    grain = grain / (np.abs(grain).max() + 1e-8)
    smooth = face_s + grain * grain_amp + (blur(L, 20) - 0.45) * 0.10
    smooth = lerp(smooth, groove_s, groove)
    save_metsmooth(0.0, smooth, prefix + "_metsmooth.png")
    ao = 1.0 - groove * ao_strength - np.clip(blur(cav_wide, 1.5) * 1.2, 0, 0.18) - np.clip(cav_fine * 1.6, 0, 0.10)
    ao = ao - blur(groove, 6 * n / 2048) * 0.30 * ao_strength   # soft contact shadow bleeding onto plank edges
    print('   groove coverage %.2f%%  line p50/p95/p99 = %.4f %.4f %.4f' % (groove.mean() * 100, *np.percentile(line, [50, 95, 99])))
    save_ao(0.12 + 0.88 * ao, prefix + "_ao.png")


def make_floor():
    print("[floor_wood] satin aged hardwood")
    wood_maps("floor_wood_diff.jpg", "floor_wood", 0.46, 0.18, (0.055, 0.085), 0.80, 0.07)


def make_deck():
    print("[deck_wood] weathered cedar-teak")
    wood_maps("deck_wood_diff.jpg", "deck_wood", 0.28, 0.10, (90.0, 97.0), 0.90, 0.09, deck=True)


def make_walnut():
    print("[furn_smoked_walnut] fine satin espresso veneer")
    d = load("furn_smoked_walnut.png", 1024)
    n = d.shape[0]
    L = lum(d)
    fine = L - blur(L, 3)
    fine = fine / (np.abs(fine).max() + 1e-8)
    pores = fft_noise(n, 11, 0.8, 0.8)
    smooth = 0.52 + fine * 0.07 + pores * 0.012
    save_metsmooth(0.0, smooth, "furn_smoked_walnut_metsmooth.png")
    h = blur(L, 0.9) * 1.0 + pores * 0.012 + fft_noise(n, 12, 0.7, 5.0) * 0.006
    save_rgb(height_to_normal(h, 7.0), "furn_smoked_walnut_norm.png")


def make_terrazzo():
    print("[furn_terrazzo] polished cream quartz terrazzo")
    d = load("furn_terrazzo_top.png", 1024)
    n = d.shape[0]
    base = np.median(d.reshape(-1, 3), axis=0)
    dist = np.sqrt(((d - base) ** 2).sum(-1))
    chip = blur(sstep(0.05, 0.14, dist), 0.8)
    pits = fft_noise(n, 21, 1.1, 1.1)
    smooth = 0.74 + chip * 0.06 + pits * 0.015 - sstep(1.2, 2.6, pits) * 0.10
    save_metsmooth(0.0, smooth, "furn_terrazzo_metsmooth.png")
    h = chip * 0.30 + blur(chip, 2.5) * 0.15 + pits * 0.006 + (lum(d) - blur(lum(d), 4)) * 0.25
    save_rgb(height_to_normal(h, 5.5), "furn_terrazzo_norm.png")


def make_plaster():
    print("[plaster_wall] Venetian/Jeju lime plaster trowel relief")
    d = load("plaster_wall_diff.png")
    n = d.shape[0]
    L = lum(d)
    h = np.zeros((n, n), np.float32)
    for i, (sx, sy, ang, wgt) in enumerate([
            (38, 7, 0.3, 1.0), (30, 6, 1.9, 0.9), (46, 9, -0.9, 0.8), (24, 5, 2.7, 0.7)]):
        t = fft_noise(n, 100 + i, sx * n / 1024, sy * n / 1024, ang)
        # sharp-edged trowel ridges: fold the noise
        h += (1.0 - np.abs(np.tanh(t * 1.2))) * wgt * 0.55
    h += fft_noise(n, 140, 5, 5) * 0.20 + fft_noise(n, 141, 1.4, 1.4) * 0.10 + fft_noise(n, 142, 0.8, 0.8) * 0.05
    h += (L - blur(L, 10)) * 3.0
    h = (h - h.mean()) / h.std()
    smooth = 0.16 + h * 0.025 + (blur(h, 6)) * 0.015
    save_metsmooth(0.0, smooth, "plaster_wall_metsmooth.png")
    save_rgb(height_to_normal(h * 0.02, 6.0 * 7), "plaster_wall_norm.png")


def make_basalt():
    print("[jeju_basalt] porous volcanic basalt")
    d = load("jeju_basalt_diff.jpg")
    n = d.shape[0]
    L = lum(d)
    k = n / 2048.0
    gaps = np.clip(blur(L, 11 * k) - L, 0, None)
    gap_mask = blur(sstep(0.02, 0.10, gaps), 1.5)
    pores_c = np.clip(blur(L, 2.4 * k) - L, 0, None)
    pores = sstep(0.025, 0.11, pores_c)
    rough_n = fft_noise(n, 31, 3, 3)
    smooth = 0.32 + (L - blur(L, 30)) * 0.25 + rough_n * 0.025
    smooth = lerp(smooth, 0.12, gap_mask * 0.9)
    smooth = lerp(smooth, 0.08, pores * 0.8)
    save_metsmooth(0.0, smooth, "jeju_basalt_metsmooth.png")
    ao = 1.0 - gap_mask * 0.78 - pores * 0.65 - np.clip(blur(pores, 3) * 0.9, 0, 0.3)
    save_ao(0.08 + 0.92 * ao, "jeju_basalt_ao.png")


def make_materials():
    for f in (make_floor, make_deck, make_walnut, make_terrazzo, make_plaster, make_basalt):
        f()


# ----------------------------------------------------------------------------- reed plume card
def lerp_col(stops, t):
    for (t0, c0), (t1, c1) in zip(stops[:-1], stops[1:]):
        if t <= t1:
            u = (t - t0) / (t1 - t0 + 1e-9)
            return tuple(c0[i] + (c1[i] - c0[i]) * u for i in range(3))
    return stops[-1][1]


def make_reed():
    print("[jeju_reed_plume_alpha] 1024x1024 RGBA silver-grass tuft")
    rng = np.random.default_rng(7)
    SS = 3
    S = 1024 * SS
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    dr = ImageDraw.Draw(img)

    def bez(p0, p1, p2, p3, t):
        mt = 1 - t
        return (mt ** 3 * p0[0] + 3 * mt * mt * t * p1[0] + 3 * mt * t * t * p2[0] + t ** 3 * p3[0],
                mt ** 3 * p0[1] + 3 * mt * mt * t * p1[1] + 3 * mt * t * t * p2[1] + t ** 3 * p3[1])

    def path(p0, p1, p2, p3, n):
        pts = [bez(p0, p1, p2, p3, i / n) for i in range(n + 1)]
        tans = []
        for i in range(n + 1):
            a = pts[max(i - 1, 0)]
            b = pts[min(i + 1, n)]
            dx, dy = b[0] - a[0], b[1] - a[1]
            l = math.hypot(dx, dy) + 1e-9
            tans.append((dx / l, dy / l))
        return pts, tans

    base_stops = [(0.0, (88, 84, 44)), (0.18, (140, 128, 62)), (0.5, (205, 168, 84)), (0.8, (226, 196, 120)), (1.0, (238, 220, 170))]
    silver_stops = [(0.0, (110, 106, 70)), (0.25, (170, 160, 110)), (0.6, (205, 196, 160)), (1.0, (232, 228, 208))]

    def draw_blade(x0, height, dx_tip, droop, w0, depth, silver):
        y0 = 1024 + 24
        p0 = (x0, y0)
        p1 = (x0 + dx_tip * 0.10, y0 - height * 0.50)
        p2 = (x0 + dx_tip * 0.55, y0 - height * (1.0 + 0.04))
        p3 = (x0 + dx_tip, y0 - height * (1.0 - droop))
        N = 34
        pts, tans = path(p0, p1, p2, p3, N)
        stops = silver_stops if silver else base_stops
        shade = 0.70 + 0.30 * depth
        tint = rng.uniform(0.93, 1.07, 3)
        cols = []
        for i in range(N + 1):
            t = i / N
            c = lerp_col(stops, t)
            cols.append([min(255, c[k] * shade * tint[k]) for k in range(3)])
        L, R = [], []
        for i, ((x, y), (tx, ty)) in enumerate(zip(pts, tans)):
            t = i / N
            w = w0 * (1 - t) ** 0.72 * (1 - 0.35 * math.exp(-t * 14)) + 0.4
            nx, ny = -ty, tx
            L.append(((x + nx * w) * SS, (y + ny * w) * SS))
            R.append(((x - nx * w) * SS, (y - ny * w) * SS))
            L[-1], R[-1] = L[-1], R[-1]
        mid = [(p[0] * SS, p[1] * SS) for p in pts]
        for i in range(N):
            c = cols[i]
            cl = tuple(int(min(255, v * 1.10)) for v in c) + (255,)
            cr = tuple(int(v * 0.78) for v in c) + (255,)
            dr.polygon([L[i], L[i + 1], mid[i + 1], mid[i]], fill=cl)
            dr.polygon([R[i], R[i + 1], mid[i + 1], mid[i]], fill=cr)
            if i % 1 == 0 and i < N - 3:
                cm = tuple(int(min(255, v * 1.22)) for v in c) + (255,)
                dr.line([mid[i], mid[i + 1]], fill=cm, width=max(1, int(0.9 * SS)))

    def draw_plume(pts, tans, t0, depth, scale):
        N = len(pts) - 1
        hairs = int(520 * scale)
        for _ in range(hairs):
            t = rng.uniform(t0, 1.0)
            i = min(int(t * N), N)
            x, y = pts[i]
            tx, ty = tans[i]
            prog = (t - t0) / (1 - t0)
            Lh = (38 + 112 * math.sin(math.pi * min(1, prog * 0.92 + 0.08)) ** 0.8) * scale * rng.uniform(0.55, 1.15)
            side = rng.choice([-1, 1])
            ang = math.radians(rng.uniform(14, 52)) * side
            ca, sa = math.cos(ang), math.sin(ang)
            hx, hy = tx * ca - ty * sa, tx * sa + ty * ca
            # curved feathery hair: 3 segments drooping with gravity
            seg = []
            px, py = x, y
            for k in range(4):
                seg.append((px * SS, py * SS))
                px += hx * Lh / 4
                py += hy * Lh / 4 + (k * 2.4) * scale
                hx, hy = hx * 0.97, hy * 0.97 + 0.03
            if rng.random() < 0.55:
                col = (236, 230, 208)
            elif rng.random() < 0.5:
                col = (222, 196, 142)
            else:
                col = (198, 160, 100)
            sh = 0.78 + 0.22 * depth
            col = tuple(int(min(255, c * sh * rng.uniform(0.94, 1.06))) for c in col) + (255,)
            wid = max(1, int(rng.choice([0.7, 1.0, 1.4]) * SS * scale))
            dr.line(seg, fill=col, width=wid, joint="curve")

    # --- composition (1024 space; base centred, bottom clipped by canvas)
    items = []
    for _ in range(120):  # dense understorey blades
        x0 = 512 + rng.normal(0, 70)
        h = rng.uniform(260, 700)
        side = rng.choice([-1, 1])
        dx = side * rng.uniform(20, 190) * (h / 700)
        items.append(("b", rng.uniform(0, 0.55), x0, h, dx, rng.uniform(0.15, 0.4), rng.uniform(6, 11), rng.random() < 0.18))
    for _ in range(30):  # long arched mid blades
        x0 = 512 + rng.normal(0, 55)
        h = rng.uniform(560, 880)
        side = rng.choice([-1, 1])
        dx = side * rng.uniform(140, 380)
        items.append(("b", rng.uniform(0.3, 0.85), x0, h, dx, rng.uniform(0.25, 0.55), rng.uniform(7, 12), rng.random() < 0.25))
    plume_specs = []
    for k in range(9):  # plume stalks
        x0 = 512 + rng.normal(0, 45)
        h = rng.uniform(720, 985)
        dx = rng.uniform(-300, 300) * (1.0 if k > 1 else 0.35)
        items.append(("p", rng.uniform(0.35, 1.0), x0, h, dx, rng.uniform(0.10, 0.30), 3.4, False))
    for _ in range(46):  # foreground short blades
        x0 = 512 + rng.normal(0, 85)
        h = rng.uniform(150, 420)
        dx = rng.choice([-1, 1]) * rng.uniform(30, 190)
        items.append(("b", rng.uniform(0.7, 1.0), x0, h, dx, rng.uniform(0.2, 0.5), rng.uniform(7, 12), rng.random() < 0.15))
    items.sort(key=lambda it: it[1])
    for kind, depth, x0, h, dx, droop, w0, silver in items:
        # keep tips inside the card
        x_tip = x0 + dx
        if x_tip < 30 or x_tip > 994:
            dx = (np.clip(x_tip, 30, 994)) - x0
        if kind == "b":
            draw_blade(x0, h, dx, droop, w0, depth, silver)
        else:
            # stem + plume
            y0 = 1048
            p0 = (x0, y0)
            p1 = (x0 + dx * 0.08, y0 - h * 0.5)
            p2 = (x0 + dx * 0.6, y0 - h * 1.02)
            p3 = (x0 + dx, y0 - h * (1 - droop))
            pts, tans = path(p0, p1, p2, p3, 60)
            for i in range(60):
                t = i / 60
                c = lerp_col([(0, (96, 90, 48)), (0.5, (180, 150, 80)), (1, (214, 190, 130))], t)
                c = tuple(int(v * (0.75 + 0.25 * depth)) for v in c) + (255,)
                dr.line([(pts[i][0] * SS, pts[i][1] * SS), (pts[i + 1][0] * SS, pts[i + 1][1] * SS)], fill=c,
                        width=max(2, int((4.2 - 2.6 * t) * SS)))
            draw_plume(pts, tans, 0.60, depth, rng.uniform(0.85, 1.15))

    # --- downsample (PIL premultiplies RGBA internally -> clean AA edges)
    out = img.resize((1024, 1024), Image.LANCZOS)
    a = np.asarray(out).astype(np.float32)
    alpha = a[..., 3]
    # soften isolated fringe a touch & make alpha crisp for cutout
    alpha = np.clip((alpha - 8) * 1.05, 0, 255)
    # edge-safe margin: nothing on the side/top borders
    alpha[:3, :] = 0
    alpha[:, :3] = 0
    alpha[:, -3:] = 0
    # colour bleed into transparent texels (prevents dark mip halos)
    solid = alpha > 24
    idx = ndi.distance_transform_edt(~solid, return_distances=False, return_indices=True)
    rgb = a[..., :3][idx[0], idx[1]]
    # subtle global photographic grade: warm highlights, gentle contrast
    rgb = np.clip((rgb / 255.0 - 0.5) * 1.06 + 0.5, 0, 1)
    final = np.dstack([rgb * 255, alpha]).astype(np.uint8)
    Image.fromarray(final, "RGBA").save(os.path.join(TEX, "jeju_reed_plume_alpha.png"), optimize=True)
    cov = (alpha > 127).mean() * 100
    print("  wrote jeju_reed_plume_alpha.png 1024x1024 RGBA  opaque coverage %.1f%%" % cov)


# ----------------------------------------------------------------------------- convenience store interior
def make_store():
    print("[conv_store_interior] 1024x512 night convenience store")
    rng = np.random.default_rng(42)
    SS = 2
    W, H = 1024 * SS, 512 * SS
    img = Image.new("RGB", (W, H), (222, 226, 230))
    d = ImageDraw.Draw(img, "RGBA")

    def R(x0, y0, x1, y1, fill, r=0):
        box = [x0 * SS, y0 * SS, x1 * SS, y1 * SS]
        if r:
            d.rounded_rectangle(box, radius=r * SS, fill=fill)
        else:
            d.rectangle(box, fill=fill)

    def vgrad(x0, y0, x1, y1, c0, c1):
        for yy in range(int(y0 * SS), int(y1 * SS)):
            t = (yy - y0 * SS) / ((y1 - y0) * SS)
            col = tuple(int(c0[i] + (c1[i] - c0[i]) * t) for i in range(3))
            d.line([(x0 * SS, yy), (x1 * SS, yy)], fill=col)

    floor_y, ceil_y = 410, 74
    # back wall
    vgrad(0, ceil_y, 1024, floor_y, (150, 158, 168), (118, 124, 134))
    # ceiling
    vgrad(0, 0, 1024, ceil_y, (120, 128, 140), (168, 176, 188))
    for x in range(0, 1024, 64):
        R(x, 0, x + 1, ceil_y, (150, 156, 166, 120))
    for y in (22, 52):
        R(0, y, 1024, y + 1, (150, 156, 166, 110))

    pal_bottle = [(30, 150, 70), (235, 105, 20), (205, 30, 40), (40, 90, 200), (240, 190, 30), (225, 120, 150),
                  (110, 60, 36), (30, 120, 135), (130, 55, 170), (60, 170, 60), (220, 70, 30), (28, 70, 150)]
    pal_snack = [(220, 40, 46), (250, 190, 30), (30, 120, 200), (40, 160, 90), (240, 110, 30), (130, 60, 160),
                 (245, 245, 240), (230, 70, 120), (60, 60, 70), (250, 220, 80)]

    def bottle(x, yb, w, h, col):
        k = rng.random()
        c = tuple(int(v) for v in col)
        dark = tuple(int(v * 0.72) for v in c)
        light = tuple(min(255, int(v * 1.25 + 20)) for v in c)
        if k < 0.38:  # PET bottle
            neck_w = w * 0.38
            R(x + (w - neck_w) / 2, yb - h, x + (w + neck_w) / 2, yb - h * 0.82, (235, 240, 245, 255))
            R(x + (w - neck_w) / 2 - 0.5, yb - h - 3, x + (w + neck_w) / 2 + 0.5, yb - h, (c[0], c[1], c[2], 255))
            R(x, yb - h * 0.86, x + w, yb, (c[0], c[1], c[2], 255), r=3)
            R(x + 1, yb - h * 0.62, x + w - 1, yb - h * 0.30, (250, 250, 250, 235))
            R(x + 1, yb - h * 0.52, x + w - 1, yb - h * 0.44, dark + (255,))
            R(x + w * 0.16, yb - h * 0.82, x + w * 0.30, yb - 2, light + (150,))
        elif k < 0.75:  # can
            R(x + 1, yb - h * 0.78, x + w - 1, yb, (c[0], c[1], c[2], 255), r=2)
            R(x + 2, yb - h * 0.82, x + w - 2, yb - h * 0.78, (200, 205, 210, 255))
            R(x + 1, yb - h * 0.46, x + w - 1, yb - h * 0.22, (250, 250, 250, 220))
            R(x + w * 0.2, yb - h * 0.74, x + w * 0.34, yb - 2, light + (170,))
        else:  # carton / box
            R(x, yb - h * 0.7, x + w, yb, (c[0], c[1], c[2], 255))
            R(x, yb - h * 0.7, x + w, yb - h * 0.62, light + (255,))
            R(x + 2, yb - h * 0.45, x + w - 2, yb - h * 0.2, (250, 250, 248, 230))
            R(x + w - 3, yb - h * 0.7, x + w, yb, dark + (160,))

    # ---- refrigerator bank (right ~60%)
    fx0, fx1 = 392, 1010
    n_doors = 6
    dw = (fx1 - fx0) / n_doors
    fy0, fy1 = 112, floor_y - 6
    R(fx0 - 6, ceil_y, fx1 + 6, fy0 - 2, (28, 34, 40, 255))             # header housing
    R(fx0 - 6, ceil_y + 6, fx1 + 6, ceil_y + 10, (60, 200, 210, 255))   # teal accent
    R(fx0 - 6, ceil_y + 12, fx1 + 6, ceil_y + 14, (255, 160, 40, 255))  # orange accent
    for k in range(n_doors):
        x0, x1 = fx0 + k * dw, fx0 + (k + 1) * dw
        R(x0, fy0, x1, fy1, (36, 42, 50, 255))
        ix0, ix1, iy0, iy1 = x0 + 5, x1 - 5, fy0 + 5, fy1 - 5
        vgrad(ix0, iy0, ix1, iy1, (176, 214, 236), (96, 148, 186))
        rows = 5
        rh = (iy1 - iy0) / rows
        for r in range(rows):
            yb = iy0 + (r + 1) * rh - 4
            x = ix0 + 3
            # shelf glow
            R(ix0, yb, ix1, yb + 4, (70, 96, 116, 255))
            while x < ix1 - 14:
                w = rng.uniform(15, 23)
                h = rng.uniform(rh * 0.80, rh * 0.94)
                col = pal_bottle[rng.integers(len(pal_bottle))]
                # a row tends to stock the same product; repeat colour in clusters
                reps = rng.integers(3, 7)
                for _ in range(reps):
                    if x + w > ix1 - 3:
                        x = ix1
                        break
                    bottle(x, yb, w, h, col)
                    x += w + 1.5
        # glass sheen + handle
        sheen_x = ix0 + (ix1 - ix0) * rng.uniform(0.1, 0.4)
        d.polygon([(sheen_x * SS, iy0 * SS), ((sheen_x + 26) * SS, iy0 * SS),
                   ((sheen_x - 14) * SS, iy1 * SS), ((sheen_x - 40) * SS, iy1 * SS)], fill=(255, 255, 255, 38))
        R(x1 - 11, fy0 + 70, x1 - 7, fy1 - 70, (170, 176, 184, 255), r=2)
        R(x1 - 10, fy0 + 70, x1 - 9, fy1 - 70, (240, 244, 248, 255))
        # door-top LED
        R(x0 + 6, fy0 - 1, x1 - 6, fy0 + 2, (235, 250, 255, 255))

    # ---- snack gondola aisle (left)
    sx0, sx1 = 18, 372
    for gx0, gx1 in ((sx0, 190), (200, sx1)):
        # header sign
        R(gx0, 92, gx1, 112, (230, 60, 52, 255) if gx0 < 100 else (255, 190, 40, 255))
        R(gx0, 112, gx1, 115, (20, 20, 24, 200))
        # uprights
        R(gx0 - 3, 92, gx0 + 2, floor_y - 2, (50, 54, 60, 255))
        R(gx1 - 2, 92, gx1 + 3, floor_y - 2, (50, 54, 60, 255))
        rows = 6
        top, bot = 120, floor_y - 6
        rh = (bot - top) / rows
        R(gx0, top, gx1, bot, (206, 212, 220, 255))
        for r in range(rows):
            yb = top + (r + 1) * rh - 3
            x = gx0 + 3
            while x < gx1 - 10:
                w = rng.uniform(13, 30)
                h = rng.uniform(rh * 0.62, rh * 0.90)
                col = pal_snack[rng.integers(len(pal_snack))]
                reps = rng.integers(2, 5)
                for _ in range(reps):
                    if x + w > gx1 - 3:
                        x = gx1
                        break
                    c = tuple(int(v) for v in col)
                    R(x, yb - h, x + w, yb, c + (255,))
                    R(x, yb - h, x + w, yb - h + 3, tuple(min(255, v + 40) for v in c) + (255,))
                    R(x + 2, yb - h * 0.62, x + w - 2, yb - h * 0.32, (252, 252, 250, 230))
                    R(x + 2, yb - h * 0.22, x + w - 2, yb - h * 0.12, tuple(int(v * 0.6) for v in c) + (255,))
                    x += w + 1.2
            R(gx0, yb + 1, gx1, yb + 5, (205, 210, 216, 255))              # shelf board
            R(gx0, yb + 4, gx1, yb + 7, (255, 220, 60, 255) if r % 2 else (240, 90, 80, 255))  # price rail
    # aisle gap: warm back-wall glow + pillar
    R(sx1 + 3, 92, 388, floor_y - 2, (214, 176, 120, 255))
    R(sx1 + 6, 92, 385, 112, (255, 190, 40, 255))
    # hanging promo banners
    for bx, col in ((60, (230, 60, 52)), (240, (255, 190, 40)), (560, (60, 200, 210)), (860, (255, 120, 60))):
        R(bx, ceil_y + 16, bx + 70, ceil_y + 34, col + (255,), r=2)

    # ---- floor: cream tile + warm reflections
    vgrad(0, floor_y, 1024, 512, (158, 138, 112), (96, 84, 70))
    for k in range(0, 14):
        yy = floor_y + int(100 * (k / 13) ** 1.5)
        R(0, yy, 1024, yy + 1, (150, 138, 120, 110))
    for x in range(-512, 1536, 96):
        d.line([(x * SS, floor_y * SS), ((512 + (x - 512) * 2.2) * SS, 512 * SS)], fill=(150, 138, 120, 90), width=SS)

    # ---- ceiling fluorescent strips (drawn after so they sit above)
    for y in (24, 56):
        for x in range(30, 1000, 236):
            R(x, y - 4, x + 190, y + 4, (255, 255, 255, 255), r=4)
            R(x - 2, y - 6, x + 192, y + 6, (255, 255, 255, 70), r=6)
    for x in range(70, 1000, 118):
        R(x, 8, x + 6, 14, (255, 250, 230, 255), r=3)

    # --- floor reflection of the lit scene (flipped, blurred, warm tinted)
    img = img.resize((1024, 512), Image.LANCZOS)
    a = np.asarray(img).astype(np.float32) / 255.0
    rows = 512 - floor_y
    src = a[floor_y - rows:floor_y][::-1]
    src = np.stack([ndi.gaussian_filter(src[..., c], (3.0, 5.0)) for c in range(3)], -1)
    fade = np.linspace(0.55, 0.10, rows)[:, None, None]
    refl = src * np.array([1.08, 0.95, 0.78]) * fade
    a[floor_y:] = np.clip(a[floor_y:] * (1 - fade * 0.5) + refl * 0.75, 0, 1)

    # --- bloom + glass cool grade + grain + vignette
    bright = np.clip(a - 0.90, 0, None) * 6.0
    bloom = np.stack([ndi.gaussian_filter(bright[..., c], 10) for c in range(3)], -1) * 0.40
    bloom += np.stack([ndi.gaussian_filter(bright[..., c], 3) for c in range(3)], -1) * 0.22
    a = np.clip(a + bloom, 0, 1)
    a = np.clip((a - 0.5) * 1.07 + 0.5, 0, 1)
    a = a * np.array([0.97, 1.0, 1.03])
    yy, xx = np.mgrid[0:512, 0:1024].astype(np.float32)
    vig = 1 - 0.20 * (((xx - 512) / 560) ** 2 + ((yy - 256) / 330) ** 2)
    a = a * vig[..., None] + rng.normal(0, 0.008, a.shape)
    save_rgb(np.clip(a, 0, 1), "conv_store_interior.png")


# ----------------------------------------------------------------------------- verify
EXPECT = {
    "jeju_reed_plume_alpha.png": ((1024, 1024), "RGBA"),
    "conv_store_interior.png": ((1024, 512), "RGB"),
    "floor_wood_metsmooth.png": ((2048, 2048), "RGBA"), "floor_wood_ao.png": ((2048, 2048), "RGB"),
    "deck_wood_metsmooth.png": ((2048, 2048), "RGBA"), "deck_wood_ao.png": ((2048, 2048), "RGB"),
    "furn_smoked_walnut_metsmooth.png": ((1024, 1024), "RGBA"), "furn_smoked_walnut_norm.png": ((1024, 1024), "RGB"),
    "furn_terrazzo_metsmooth.png": ((1024, 1024), "RGBA"), "furn_terrazzo_norm.png": ((1024, 1024), "RGB"),
    "plaster_wall_norm.png": ((1024, 1024), "RGB"), "plaster_wall_metsmooth.png": ((1024, 1024), "RGBA"),
    "jeju_basalt_metsmooth.png": ((2048, 2048), "RGBA"), "jeju_basalt_ao.png": ((2048, 2048), "RGB"),
}


def verify():
    ok = True
    for name, (size, mode) in EXPECT.items():
        p = os.path.join(TEX, name)
        if not os.path.exists(p):
            print("MISSING", name)
            ok = False
            continue
        im = Image.open(p)
        im.load()
        good = im.size == size and im.mode == mode
        extra = ""
        if mode == "RGBA":
            arr = np.asarray(im)
            extra = " A mean=%.3f" % (arr[..., 3].mean() / 255)
        print(("OK  " if good else "BAD ") + name, im.size, im.mode, extra)
        ok &= good
    for m in ("island_tree_01", "island_tree_02", "grass_medium_02"):
        d = os.path.join(ROOT, "BlenderSource", "RawModels", m)
        g = [f for f in os.listdir(d) if f.endswith(".gltf")] if os.path.isdir(d) else []
        print(("OK  " if g else "BAD ") + "RawModels/" + m, g)
        ok &= bool(g)
    print("ALL OK" if ok else "PROBLEMS")
    return ok


if __name__ == "__main__":
    what = sys.argv[1:] or ["reed", "store", "mats", "verify"]
    if "reed" in what:
        make_reed()
    if "store" in what:
        make_store()
    if "mats" in what:
        make_materials()
    if "verify" in what:
        verify()
