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
    print("[jeju_reed_plume_alpha] 1024x1024 RGBA calm knee-high Jeju meadow grass & subtle reed clump")
    rng = np.random.default_rng(2026)
    SS = 3
    S = 1024 * SS
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    dr = ImageDraw.Draw(img)

    def bez(p0, p1, p2, p3, t):
        mt = 1.0 - t
        return (
            mt ** 3 * p0[0] + 3 * mt * mt * t * p1[0] + 3 * mt * t * t * p2[0] + t ** 3 * p3[0],
            mt ** 3 * p0[1] + 3 * mt * mt * t * p1[1] + 3 * mt * t * t * p2[1] + t ** 3 * p3[1],
        )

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

    # Calm, natural Jeju coastal meadow palette (olive-green -> muted coastal grass -> soft golden-olive tips)
    meadow_stops = [
        (0.00, (54, 80, 40)),
        (0.18, (64, 92, 46)),
        (0.48, (92, 118, 58)),
        (0.78, (132, 142, 76)),
        (1.00, (158, 152, 94)),
    ]
    # Subtle warm dry-sedge blades mixed lightly through the meadow (calm golden-olive -> muted beige-tan)
    sedge_stops = [
        (0.00, (66, 86, 46)),
        (0.32, (104, 118, 64)),
        (0.70, (144, 144, 86)),
        (1.00, (172, 160, 110)),
    ]

    def canopy_height(x):
        """Soft organic undulating knee-high meadow canopy (top y ~ 260..460 across x = 40..984)."""
        u = (x - 512.0) / 472.0  # -1 at x=40, +1 at x=984
        # Gentle organic taper at outer shoulders so neighboring meadow cards interlock seamlessly
        shoulder = 1.0 - 0.30 * (u ** 4)
        wave = 48.0 * math.sin(u * 2.4 + 0.5) + 30.0 * math.cos(u * 4.6 - 0.8) + 16.0 * math.sin(u * 7.2 + 1.1)
        return max(380.0, (695.0 + wave) * shoulder)

    def draw_blade(x0, height, dx_tip, arch_droop, w0, depth, dry_sedge):
        y0 = 1024 + 24
        # Smooth, natural graceful grass curve (NO candy-cane hook at tip!)
        p0 = (x0, y0)
        p1 = (x0 + dx_tip * 0.16, y0 - height * 0.42)
        p2 = (x0 + dx_tip * 0.56, y0 - height * 0.82)
        p3 = (x0 + dx_tip, y0 - height * (1.0 - arch_droop * 0.22))
        N = 26
        pts, tans = path(p0, p1, p2, p3, N)
        stops = sedge_stops if dry_sedge else meadow_stops
        # Calm, low-noise depth shading (no harsh high-frequency contrast)
        shade = 0.78 + 0.24 * depth
        tint = rng.uniform(0.95, 1.05, 3)
        cols = []
        for i in range(N + 1):
            t = i / N
            c = lerp_col(stops, t)
            cols.append([min(255, c[k] * shade * tint[k]) for k in range(3)])
        L, R = [], []
        for i, ((x, y), (tx, ty)) in enumerate(zip(pts, tans)):
            t = i / N
            # Natural smooth taper to a soft pointed meadow blade tip (uncluttered, zero blunt ribbon ends)
            w = w0 * ((1.0 - t) ** 0.92) * (1.0 - 0.10 * math.exp(-t * 10.0)) + 0.35
            nx, ny = -ty, tx
            L.append(((x + nx * w) * SS, (y + ny * w) * SS))
            R.append(((x - nx * w) * SS, (y - ny * w) * SS))
        mid = [(p[0] * SS, p[1] * SS) for p in pts]
        for i in range(N):
            c = cols[i]
            cl = tuple(int(min(255, v * 1.04)) for v in c) + (255,)
            cr = tuple(int(v * 0.91) for v in c) + (255,)
            dr.polygon([L[i], L[i + 1], mid[i + 1], mid[i]], fill=cl)
            dr.polygon([R[i], R[i + 1], mid[i + 1], mid[i]], fill=cr)

    def draw_soft_reed_head(pts, tans, t0, depth, scale):
        """Understated, soft gracefully-swept coastal reed head (muted golden-olive to beige-tan, NOT bright white)."""
        N = len(pts) - 1
        # Soft tapered panicle core along top of arching stem
        for i in range(int(t0 * N), N + 1):
            t = i / N
            prog = (t - t0) / (1.0 - t0 + 1e-6)
            env = math.sin(math.pi * min(1.0, prog * 0.95 + 0.05)) ** 0.72 * (1.0 - 0.35 * prog)
            rad = (1.6 + 6.5 * env) * scale
            c = lerp_col([(0.0, (144, 138, 86)), (0.55, (166, 154, 104)), (1.0, (176, 162, 114))], prog)
            sh = 0.84 + 0.16 * depth
            col = tuple(int(min(255, v * sh)) for v in c) + (255,)
            x, y = pts[i]
            dr.ellipse([(x - rad) * SS, (y - rad * 1.15) * SS, (x + rad) * SS, (y + rad * 1.15) * SS], fill=col)

        # ~64 soft slender swept seed-tufts hugging the breeze direction (calm & airy, zero stiff brush spikes)
        tufts = int(64 * scale)
        for _ in range(tufts):
            t = rng.uniform(t0, 0.97)
            i = min(int(t * N), N)
            x, y = pts[i]
            tx, ty = tans[i]
            prog = (t - t0) / (1.0 - t0)
            # Slender graceful taper toward tip
            env = (math.sin(math.pi * min(1.0, prog * 0.94 + 0.06)) ** 0.8) * (1.15 - 0.55 * prog)
            Lh = (16.0 + 38.0 * env) * scale * rng.uniform(0.72, 1.15)
            side = rng.choice([-1, 1])
            ang = math.radians(rng.uniform(5, 22)) * side
            ca, sa = math.cos(ang), math.sin(ang)
            hx, hy = tx * ca - ty * sa, tx * sa + ty * ca
            seg = []
            px, py = x, y
            for k in range(5):
                seg.append((px * SS, py * SS))
                px += hx * (Lh / 4.2) + 0.9 * scale * (1.0 if tx >= 0 else -1.0)
                py += hy * (Lh / 4.2) + (k * 1.45) * scale
                hx, hy = hx * 0.96, hy * 0.95 + 0.05
            c_base = lerp_col([(0.0, (146, 140, 88)), (0.5, (166, 154, 104)), (1.0, (176, 162, 112))], prog)
            sh = (0.82 + 0.18 * depth) * rng.uniform(0.95, 1.05)
            col = tuple(int(min(255, v * sh)) for v in c_base) + (255,)
            wid = max(2, int(rng.uniform(1.3, 2.2) * SS * scale))
            dr.line(seg, fill=col, width=wid, joint="curve")

    # --- Wide interlocking meadow composition (x = 40..984, lush grounded base, calm undulating canopy)
    items = []

    # 1. Back lush meadow carpet blades (even dense coverage across x=44..980, prevents bare gaps!)
    for idx in range(165):
        base_x = 44.0 + (idx + rng.uniform(0.10, 0.90)) * (936.0 / 165.0)
        ch = canopy_height(base_x)
        h = ch * rng.uniform(0.80, 1.04)
        # Outer edges gently fan slightly outward for soft organic silhouette (no straight vertical cut!)
        edge_bias = -35.0 if base_x < 100 else (35.0 if base_x > 924 else 0.0)
        sway = edge_bias + rng.uniform(-75.0, 130.0) * (h / 700.0)
        items.append(("b", rng.uniform(0.0, 0.38), base_x, h, sway, rng.uniform(0.05, 0.20), rng.uniform(9.5, 13.8), rng.random() < 0.16))

    # 2. Mid-layer gently arching meadow blades (organic undulating top around y = 260..460)
    for idx in range(110):
        base_x = 52.0 + (idx + rng.uniform(0.10, 0.90)) * (920.0 / 110.0)
        ch = canopy_height(base_x)
        h = ch * rng.uniform(0.86, 1.08)
        sway = rng.uniform(-95.0, 165.0) * (h / 720.0)
        items.append(("b", rng.uniform(0.38, 0.72), base_x, h, sway, rng.uniform(0.08, 0.24), rng.uniform(8.2, 12.2), rng.random() < 0.24))

    # 3. ONLY 5 understated soft slender reed stems reaching gently to y = 145..250 (h = 774..879)
    reed_xs = [205.0, 375.0, 540.0, 715.0, 835.0]
    reed_hs = [800.0, 855.0, 875.0, 825.0, 785.0]
    for rx, rh in zip(reed_xs, reed_hs):
        x0 = rx + rng.uniform(-18.0, 18.0)
        h = rh + rng.uniform(-14.0, 14.0)
        # Graceful breeze arch on stems
        sway = rng.uniform(65.0, 135.0) * (1.0 if x0 < 760.0 else -0.75)
        items.append(("p", rng.uniform(0.45, 0.80), x0, h, sway, rng.uniform(0.06, 0.14), 3.0, False))

    # 4. Foreground shorter soft knee-high grass blades (anchors the lower meadow smoothly into terrain)
    for idx in range(88):
        base_x = 42.0 + (idx + rng.uniform(0.10, 0.90)) * (940.0 / 88.0)
        h = rng.uniform(250.0, 500.0)
        edge_bias = -25.0 if base_x < 95 else (25.0 if base_x > 929 else 0.0)
        sway = edge_bias + rng.uniform(-65.0, 110.0) * (h / 480.0)
        items.append(("b", rng.uniform(0.72, 1.0), base_x, h, sway, rng.uniform(0.06, 0.20), rng.uniform(8.8, 12.8), rng.random() < 0.14))

    items.sort(key=lambda it: it[1])
    for kind, depth, x0, h, dx, droop, w0, dry_sedge in items:
        x_tip = x0 + dx
        if x_tip < 28.0 or x_tip > 996.0:
            dx = float(np.clip(x_tip, 28.0, 996.0)) - x0
        if kind == "b":
            draw_blade(x0, h, dx, droop, w0, depth, dry_sedge)
        else:
            y0 = 1044.0
            p0 = (x0, y0)
            p1 = (x0 + dx * 0.14, y0 - h * 0.44)
            p2 = (x0 + dx * 0.54, y0 - h * 0.84)
            p3 = (x0 + dx, y0 - h * (1.0 - droop * 0.28))
            pts, tans = path(p0, p1, p2, p3, 56)
            for i in range(56):
                t = i / 56.0
                c = lerp_col([(0.0, (66, 90, 44)), (0.55, (114, 124, 66)), (1.0, (148, 142, 92))], t)
                c = tuple(int(v * (0.82 + 0.18 * depth)) for v in c) + (255,)
                dr.line(
                    [(pts[i][0] * SS, pts[i][1] * SS), (pts[i + 1][0] * SS, pts[i + 1][1] * SS)],
                    fill=c,
                    width=max(2, int((3.6 - 1.9 * t) * SS)),
                )
            draw_soft_reed_head(pts, tans, 0.72, depth, rng.uniform(0.88, 1.05))

    # --- downsample (PIL premultiplies RGBA internally -> clean AA edges)
    out = img.resize((1024, 1024), Image.LANCZOS)
    a = np.asarray(out).astype(np.float32)
    alpha = a[..., 3]
    alpha = np.clip((alpha - 8.0) * 1.05, 0.0, 255.0)
    # edge-safe margin on top & sides (bottom stays lushly grounded!)
    alpha[:4, :] = 0
    alpha[:, :4] = 0
    alpha[:, -4:] = 0

    # RGB color bleed into transparent texels so mipmaps never create dark fringes
    solid = alpha > 24
    idx = ndi.distance_transform_edt(~solid, return_distances=False, return_indices=True)
    rgb = a[..., :3][idx[0], idx[1]]

    # Subtle grounded root AO near very bottom (y = 880..1024) for seamless terrain blending
    yy_r = np.linspace(0.0, 1.0, 1024, dtype=np.float32)[:, None, None]
    root_ao = 1.0 - 0.14 * sstep(0.84, 1.0, yy_r)
    rgb = np.clip(rgb * root_ao, 0.0, 255.0)

    final = np.dstack([rgb, alpha]).astype(np.uint8)
    Image.fromarray(final, "RGBA").save(os.path.join(TEX, "jeju_reed_plume_alpha.png"), optimize=True)
    cov = (alpha > 127).mean() * 100
    print("  wrote jeju_reed_plume_alpha.png 1024x1024 RGBA  opaque coverage %.1f%%" % cov)


# ----------------------------------------------------------------------------- Jeju broadleaf tree canopy cluster
def make_tree_leaves():
    """Generate 1024x1024 RGBA (2x supersampled) photorealistic Jeju coastal broadleaf leafy branch cluster."""
    print("[jeju_tree_leaves_alpha] 1024x1024 RGBA lush Jeju coastal broadleaf branch cluster")
    rng = np.random.default_rng(202611)
    SS = 2
    S = 1024 * SS
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    dr = ImageDraw.Draw(img, "RGBA")

    def bez(p0, p1, p2, p3, t):
        mt = 1.0 - t
        return (
            mt ** 3 * p0[0] + 3 * mt * mt * t * p1[0] + 3 * mt * t * t * p2[0] + t ** 3 * p3[0],
            mt ** 3 * p0[1] + 3 * mt * mt * t * p1[1] + 3 * mt * t * t * p2[1] + t ** 3 * p3[1],
        )

    def sample_branch(p0, p1, p2, p3, n=36):
        pts = [bez(p0, p1, p2, p3, i / n) for i in range(n + 1)]
        tans = []
        for i in range(n + 1):
            a = pts[max(i - 1, 0)]
            b = pts[min(i + 1, n)]
            dx, dy = b[0] - a[0], b[1] - a[1]
            ln = math.hypot(dx, dy) + 1e-9
            tans.append((dx / ln, dy / ln))
        return pts, tans

    def draw_twig(pts, w0, w1, shade=1.0):
        n = len(pts) - 1
        for i in range(n):
            t = i / n
            w = (w0 + (w1 - w0) * t) * SS
            r = int(min(255, (64 + 14 * t) * shade))
            g = int(min(255, (50 + 12 * t) * shade))
            b = int(min(255, (38 + 8 * t) * shade))
            dr.line(
                [(pts[i][0] * SS, pts[i][1] * SS), (pts[i + 1][0] * SS, pts[i + 1][1] * SS)],
                fill=(r, g, b, 255),
                width=max(2, int(round(w))),
            )

    def draw_leaf(bx, by, ang, length, width, bend, base_rgb, tip_rgb, depth):
        """Draw a single gracefully curved ovate/lanceolate Jeju coastal leaf (camellia/zelkova style) with subtle midrib."""
        ux, uy = math.cos(ang), math.sin(ang)
        nx, ny = -uy, ux
        steps = 16
        left_pts = []
        right_pts = []
        spine_pts = []

        # Short slender petiole stem connecting leaf cleanly to twig
        pet = max(6.0, length * 0.11)
        px0, py0 = bx - ux * pet * 0.35, by - uy * pet * 0.35
        dr.line(
            [(px0 * SS, py0 * SS), ((bx + ux * pet * 0.7) * SS, (by + uy * pet * 0.7) * SS)],
            fill=(int(base_rgb[0] * 0.72), int(base_rgb[1] * 0.75), int(base_rgb[2] * 0.62), 255),
            width=max(2, int(2.4 * SS)),
        )

        for i in range(steps + 1):
            t = i / float(steps)
            # Natural gentle arc along leaf spine
            s_curv = bend * (t * t) * length * 0.22
            sx = bx + ux * (t * length) + nx * s_curv
            sy = by + uy * (t * length) + ny * s_curv
            # Ovate-lanceolate profile: full rounded lower-mid belly (peak ~t=0.38) -> graceful pointed tip
            w_env = math.sin(math.pi * (t ** 0.78)) * (1.0 - 0.18 * (t ** 2.2))
            hw = width * 0.5 * max(0.0, w_env)
            spine_pts.append((sx * SS, sy * SS))
            left_pts.append(((sx + nx * hw) * SS, (sy + ny * hw) * SS))
            right_pts.append(((sx - nx * hw) * SS, (sy - ny * hw) * SS))

        # Render two halves along spine (sunlit upper-side vs subtly shaded lower-side + base->tip gradient)
        # Note: zero semi-transparent outer drop-shadow so alpha cutout silhouette stays 100% razor-clean!
        for i in range(steps):
            t = (i + 0.5) / float(steps)
            c = [base_rgb[k] + (tip_rgb[k] - base_rgb[k]) * (t ** 0.85) for k in range(3)]
            # Gentle waxy sheen near middle-upper surface of glossy coastal camellia/zelkova leaf
            sheen = 1.0 + 0.08 * depth * math.exp(-((t - 0.42) / 0.26) ** 2)
            cl = tuple(int(min(255, max(0, v * 1.06 * sheen))) for v in c) + (255,)
            cr = tuple(int(min(255, max(0, v * 0.88 * sheen))) for v in c) + (255,)
            dr.polygon([left_pts[i], left_pts[i + 1], spine_pts[i + 1], spine_pts[i]], fill=cl)
            dr.polygon([right_pts[i], right_pts[i + 1], spine_pts[i + 1], spine_pts[i]], fill=cr)

        # Subtle natural central midrib & faint lateral veins (low-contrast botanical realism)
        mid_col = tuple(int(min(255, v * 1.10 + 4)) for v in (base_rgb[0] * 0.45 + tip_rgb[0] * 0.55,
                                                               base_rgb[1] * 0.45 + tip_rgb[1] * 0.55,
                                                               base_rgb[2] * 0.45 + tip_rgb[2] * 0.55)) + (115,)
        for i in range(steps - 2):
            t = i / float(steps)
            w_rib = max(1, int((1.8 * (1.0 - 0.72 * t)) * SS))
            dr.line([spine_pts[i], spine_pts[i + 1]], fill=mid_col, width=w_rib)
            if i in (3, 6, 9, 11):
                vein_col = (mid_col[0], mid_col[1], mid_col[2], 55)
                lp = left_pts[min(steps, i + 2)]
                rp = right_pts[min(steps, i + 2)]
                sp = spine_pts[i]
                dr.line([sp, ((sp[0] * 0.40 + lp[0] * 0.60), (sp[1] * 0.40 + lp[1] * 0.60))], fill=vein_col, width=max(1, int(0.8 * SS)))
                dr.line([sp, ((sp[0] * 0.40 + rp[0] * 0.60), (sp[1] * 0.40 + rp[1] * 0.60))], fill=vein_col, width=max(1, int(0.8 * SS)))

    # 1. Define graceful radiating slender dark-bark twigs from bottom-center (512, 935)
    # Endpoints span wide & full while keeping all leaves strictly inside >=28px zero-alpha edge margin!
    branch_defs = [
        # Main central rising stem
        ((512, 935), (506, 710), (526, 440), (504, 155), 11.5, 3.2),
        # Left sweeping main bough
        ((508, 865), (390, 720), (260, 540), (145, 345), 8.6, 2.6),
        # Right sweeping main bough
        ((516, 855), (636, 710), (766, 530), (880, 340), 8.6, 2.6),
        # Upper-left fork twig
        ((510, 610), (410, 470), (325, 325), (255, 165), 6.5, 2.2),
        # Upper-right fork twig
        ((518, 595), (618, 455), (705, 315), (772, 165), 6.5, 2.2),
        # Lower-left filling twig
        ((472, 815), (355, 760), (245, 695), (155, 585), 6.0, 2.0),
        # Lower-right filling twig
        ((552, 805), (670, 750), (780, 685), (870, 575), 6.0, 2.0),
    ]
    branches = [sample_branch(p0, p1, p2, p3, 36) + (w0, w1) for p0, p1, p2, p3, w0, w1 in branch_defs]

    # 2. Generate ~122 rich overlapping broadleaf leaves across 3 depth layers (~58-65% lush coverage!)
    leaf_items = []

    def clamp_leaf_inside(bx, by, ang, length, width):
        """Ensure leaf tip & sides stay strictly inside >=30px margin of 1024x1024 canvas."""
        margin = 34.0
        tip_x = bx + math.cos(ang) * length
        tip_y = by + math.sin(ang) * length
        for _ in range(5):
            if margin <= tip_x <= 1024.0 - margin and margin <= tip_y <= 1024.0 - margin:
                break
            length *= 0.87
            width *= 0.91
            tip_x = bx + math.cos(ang) * length
            tip_y = by + math.sin(ang) * length
        return length, width

    # Layer A (Back shaded interior canopy mass — deep forest greens (34, 62, 32) -> (52, 84, 40))
    # Generous overlapping interior leaves create lush volumetric fullness without gaps!
    for k in range(44):
        pts, tans, _, _ = branches[k % len(branches)]
        t = rng.uniform(0.14, 0.94)
        idx = min(int(t * (len(pts) - 1)), len(pts) - 1)
        px, py = pts[idx]
        tx, ty = tans[idx]
        b_ang = math.atan2(ty, tx)
        side = rng.choice([-1.0, 1.0])
        ang = b_ang + side * rng.uniform(0.28, 1.35) + rng.uniform(-0.20, 0.20)
        ox = px + rng.uniform(-48.0, 48.0)
        oy = py + rng.uniform(-48.0, 48.0)
        ln, wd = clamp_leaf_inside(ox, oy, ang, rng.uniform(168.0, 238.0), rng.uniform(92.0, 130.0))
        tint = rng.uniform(0.92, 1.08, 3)
        c0 = tuple(v * tint[j] for j, v in enumerate((34, 62, 32)))
        c1 = tuple(v * tint[j] for j, v in enumerate((52, 86, 40)))
        leaf_items.append((rng.uniform(0.0, 0.34), ox, oy, ang, ln, wd, rng.uniform(-0.42, 0.42), c0, c1))

    # Layer B (Mid lush coastal broadleaf layer — rich greens (56, 94, 44) & (74, 114, 52))
    for b_idx, (pts, tans, _, _) in enumerate(branches):
        count = 9 if b_idx < 3 else 6
        for k in range(count):
            t = 0.14 + (k + rng.uniform(0.05, 0.85)) * (0.84 / count)
            idx = min(int(t * (len(pts) - 1)), len(pts) - 1)
            px, py = pts[idx]
            tx, ty = tans[idx]
            b_ang = math.atan2(ty, tx)
            side = 1.0 if (k % 2 == 0) else -1.0
            ang = b_ang + side * rng.uniform(0.32, 1.08) + rng.uniform(-0.18, 0.18)
            ox = px + rng.uniform(-22.0, 22.0)
            oy = py + rng.uniform(-22.0, 22.0)
            sz_sc = 1.08 - 0.22 * t
            ln, wd = clamp_leaf_inside(ox, oy, ang, rng.uniform(155.0, 212.0) * sz_sc, rng.uniform(82.0, 114.0) * sz_sc)
            tint = rng.uniform(0.93, 1.07, 3)
            c0 = tuple(v * tint[j] for j, v in enumerate((56, 94, 44)))
            c1 = tuple(v * tint[j] for j, v in enumerate((76, 116, 52)))
            leaf_items.append((rng.uniform(0.35, 0.72), ox, oy, ang, ln, wd, rng.uniform(-0.48, 0.48), c0, c1))

    # Layer C (Front & outer-tip sunlit young leaves — vibrant translucent greens (76, 116, 52) -> (108, 138, 66))
    for b_idx, (pts, tans, _, _) in enumerate(branches):
        for k in range(4):
            t = rng.uniform(0.38, 0.98) if k < 3 else 0.98
            idx = min(int(t * (len(pts) - 1)), len(pts) - 1)
            px, py = pts[idx]
            tx, ty = tans[idx]
            b_ang = math.atan2(ty, tx)
            if k == 3:
                ang = b_ang + rng.uniform(-0.24, 0.24)
            else:
                side = 1.0 if (k % 2 == 0) else -1.0
                ang = b_ang + side * rng.uniform(0.24, 0.88)
            ox = px + rng.uniform(-16.0, 16.0)
            oy = py + rng.uniform(-16.0, 16.0)
            ln, wd = clamp_leaf_inside(ox, oy, ang, rng.uniform(134.0, 184.0), rng.uniform(70.0, 98.0))
            tint = rng.uniform(0.94, 1.06, 3)
            c0 = tuple(v * tint[j] for j, v in enumerate((74, 114, 52)))
            c1 = tuple(v * tint[j] for j, v in enumerate((108, 138, 66)))
            leaf_items.append((rng.uniform(0.73, 1.0), ox, oy, ang, ln, wd, rng.uniform(-0.40, 0.40), c0, c1))

    leaf_items.sort(key=lambda it: it[0])

    # Draw back layer leaves -> dark-bark twigs peeking naturally through -> mid & front sunlit leaves!
    for it in leaf_items:
        if it[0] < 0.35:
            draw_leaf(it[1], it[2], it[3], it[4], it[5], it[6], it[7], it[8], it[0])

    for pts, _, w0, w1 in branches:
        draw_twig(pts, w0, w1, shade=0.92)

    for it in leaf_items:
        if it[0] >= 0.35:
            draw_leaf(it[1], it[2], it[3], it[4], it[5], it[6], it[7], it[8], it[0])

    # Re-draw lower base trunk/stem anchor cleanly on top so branch base feels organically attached
    base_pts, _, bw0, bw1 = branches[0]
    draw_twig(base_pts[:11], bw0 * 0.95, bw0 * 0.65, shade=0.96)

    # Downsample 2048 -> 1024 with LANCZOS for crisp anti-aliased botanical silhouettes
    out = img.resize((1024, 1024), Image.LANCZOS)
    a = np.asarray(out).astype(np.float32)
    alpha = np.clip((a[..., 3] - 6.0) * 1.04, 0.0, 255.0)
    # Generous 24px zero-alpha edge margin all around so no card borders EVER clip
    alpha[:24, :] = 0
    alpha[-24:, :] = 0
    alpha[:, :24] = 0
    alpha[:, -24:] = 0

    # RGB color bleed into transparent texels so Unity mipmaps never create dark fringes
    solid = alpha > 24
    idx = ndi.distance_transform_edt(~solid, return_distances=False, return_indices=True)
    rgb = a[..., :3][idx[0], idx[1]]

    final = np.dstack([np.clip(rgb, 0.0, 255.0), alpha]).astype(np.uint8)
    Image.fromarray(final, "RGBA").save(os.path.join(TEX, "jeju_tree_leaves_alpha.png"), optimize=True)
    cov = (alpha > 127).mean() * 100
    print("  wrote jeju_tree_leaves_alpha.png 1024x1024 RGBA  opaque coverage %.1f%%  leaves=%d" % (cov, len(leaf_items)))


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
    "jeju_tree_leaves_alpha.png": ((1024, 1024), "RGBA"),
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
    what = sys.argv[1:] or ["reed", "leaves", "store", "mats", "verify"]
    if "reed" in what:
        make_reed()
    if "leaves" in what:
        make_tree_leaves()
    if "store" in what:
        make_store()
    if "mats" in what:
        make_materials()
    if "verify" in what:
        verify()
