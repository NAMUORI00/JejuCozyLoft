"""Generate and process eye-comfort hardware decals, dark-mode displays, gallery prints, seamless architectural textures, and Concept-2 skybox."""

import math
import os
import random
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter, ImageFont, ImageOps

PROJ_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
TEX_DIR = os.path.join(PROJ_ROOT, "Assets", "JejuCozyLoft", "Textures")
GEN_DIR = r"C:\Users\yskim\.gemini\antigravity\brain\adad649f-dfca-4039-b7c5-b2b9fe672d6b"


def load_font(size: int, bold: bool = True) -> ImageFont.FreeTypeFont:
    candidates = [
        os.path.join(PROJ_ROOT, "Assets", "JejuCozyLoft", "Fonts", "NanumGothic-Bold.ttf" if bold else "NanumGothic-Regular.ttf"),
        r"C:\Windows\Fonts\segoeuib.ttf" if bold else r"C:\Windows\Fonts\segoeui.ttf",
        r"C:\Windows\Fonts\arialbd.ttf" if bold else r"C:\Windows\Fonts\arial.ttf",
    ]
    for path in candidates:
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default()


def _src(filename: str) -> Image.Image:
    path = os.path.join(GEN_DIR, filename)
    if not os.path.exists(path):
        raise FileNotFoundError(f"Missing generated source image: {path}")
    return Image.open(path).convert("RGBA")


def make_seamless_horizontal(img: Image.Image, blend_frac: float = 0.08) -> Image.Image:
    """Wrap-blend left and right edges seamlessly by rolling 50% horizontally."""
    w, h = img.size
    band = max(4, min(w // 3, int(w * blend_frac)))
    half = w // 2
    rolled = Image.new("RGBA", (w, h))
    rolled.paste(img.crop((half, 0, w, h)), (0, 0))
    rolled.paste(img.crop((0, 0, half, h)), (w - half, 0))

    # Build smooth cosine transition over [half - band, half + band] bridging rolled center seam
    left_seam = img.crop((w - band, 0, w, h))
    right_seam = img.crop((0, 0, band, h))
    patch_w = band * 2
    seam_strip = Image.new("RGBA", (patch_w, h))
    seam_strip.paste(left_seam, (0, 0))
    seam_strip.paste(right_seam, (band, 0))

    # Mirror-mirror crossfade across the center of rolled canvas (`x = half`)
    out = rolled.copy()
    mask = Image.new("L", (patch_w, h), 0)
    md = ImageDraw.Draw(mask)
    for x in range(patch_w):
        t = x / float(max(1, patch_w - 1))
        # Peaks to 255 in middle (`x = band`, original seam) and fades cleanly to 0 at edges
        alpha = int(round(255.0 * (0.5 * (1.0 - math.cos(2.0 * math.pi * t)))))
        md.line([(x, 0), (x, h)], fill=alpha)

    # Blend opposing halves across the center seam so left & right match smoothly
    opp = Image.new("RGBA", (patch_w, h))
    opp.paste(rolled.crop((half, 0, min(w, half + band), h)), (0, 0))
    opp.paste(rolled.crop((max(0, half - band), 0, half, h)), (band, 0))
    blended_center = Image.composite(opp, rolled.crop((half - band, 0, half + band, h)), mask)
    out.paste(blended_center, (half - band, 0))

    final = Image.new("RGBA", (w, h))
    final.paste(out.crop((w - half, 0, w, h)), (0, 0))
    final.paste(out.crop((0, 0, w - half, h)), (half, 0))
    return final


def make_seamless_2d(img: Image.Image, blend_frac: float = 0.10) -> Image.Image:
    """Apply seamless wrap blending along both horizontal and vertical axes."""
    h_pass = make_seamless_horizontal(img, blend_frac=blend_frac)
    v_rot = h_pass.transpose(Image.Transpose.ROTATE_90)
    v_pass = make_seamless_horizontal(v_rot, blend_frac=blend_frac)
    return v_pass.transpose(Image.Transpose.ROTATE_270)


def gen_rtx4090_badge() -> None:
    w, h = 512, 128
    img = Image.new("RGBA", (w, h), (26, 27, 30, 255))
    d = ImageDraw.Draw(img)
    d.rectangle([4, 4, w - 5, h - 5], outline=(98, 102, 108, 255), width=3)
    d.rectangle([12, 14, w - 13, 22], fill=(140, 144, 152, 255))
    d.rectangle([12, h - 22, w - 13, h - 14], fill=(140, 144, 152, 255))

    f_small = load_font(22, bold=True)
    f_big = load_font(38, bold=True)
    d.text((28, 34), "GEFORCE RTX", fill=(215, 220, 226, 255), font=f_small)
    d.text((295, 28), "4090", fill=(242, 245, 248, 255), font=f_big)
    d.rectangle([28, 84, 484, 88], fill=(118, 185, 0, 255))
    img.save(os.path.join(TEX_DIR, "rtx4090_badge.png"))


def gen_lg_ultragear_chin() -> None:
    w, h = 512, 64
    img = Image.new("RGBA", (w, h), (22, 23, 26, 255))
    d = ImageDraw.Draw(img)
    f_lg = load_font(24, bold=True)
    f_ug = load_font(22, bold=False)
    d.ellipse([118, 16, 150, 48], fill=(165, 58, 86, 255))
    d.arc([123, 21, 145, 43], start=20, end=270, fill=(235, 238, 242, 255), width=2)
    d.text((162, 17), "LG", fill=(212, 216, 222, 255), font=f_lg)
    d.text((214, 19), "UltraGear", fill=(182, 188, 196, 255), font=f_ug)
    img.save(os.path.join(TEX_DIR, "lg_ultragear_chin.png"))


def gen_aio_lcd_temp() -> None:
    w, h = 256, 256
    img = Image.new("RGBA", (w, h), (14, 15, 18, 255))
    d = ImageDraw.Draw(img)
    d.ellipse([12, 12, w - 13, h - 13], outline=(196, 138, 72, 255), width=8)
    d.ellipse([26, 26, w - 27, h - 27], outline=(58, 62, 70, 255), width=2)
    f_lbl = load_font(22, bold=True)
    f_val = load_font(40, bold=True)
    d.text((62, 58), "CPU 41°C", fill=(216, 222, 230, 255), font=load_font(28, True))
    d.text((54, 108), "GPU", fill=(162, 168, 178, 255), font=f_lbl)
    d.text((112, 102), "46°C", fill=(224, 168, 92, 255), font=f_val)
    d.text((76, 168), "PUMP 2450", fill=(120, 172, 156, 255), font=load_font(18, False))
    img.save(os.path.join(TEX_DIR, "aio_lcd_temp.png"))


def gen_generated_displays_and_art() -> None:
    # 1. Framed Gallery Print 1 (North wall ink wash landscape)
    poster = ImageOps.fit(_src("misty_coastal_hills_ink_wash_1795413151673.jpg"), (512, 680), method=Image.Resampling.LANCZOS)
    poster.save(os.path.join(TEX_DIR, "jeju_poster_art.png"))

    # 2. Framed Gallery Print 2 (South wall botanical celadon print)
    botanical = ImageOps.fit(_src("korean_botanical_celadon_pine_fullbleed_1795413690205.jpg"), (512, 680), method=Image.Resampling.LANCZOS)
    botanical.save(os.path.join(TEX_DIR, "wall_art_botanical.png"))

    # 3. 75" Smart TV Dark Ambient Screensaver (low OLED glare)
    tv_art = ImageOps.fit(_src("ambient_twilight_coast_screensaver_1795413671689.jpg"), (1024, 576), method=Image.Resampling.LANCZOS)
    tv_art = ImageEnhance.Brightness(tv_art).enhance(0.85)
    tv_art.save(os.path.join(TEX_DIR, "tv_idle_screen.png"))

    # 4. 34" LG UltraGear 21:9 Curved Desktop Screen (wallpaper + dark mixer widget + taskbar)
    w, h = 1024, 440
    wall_raw = _src("dark_rainy_coastal_twilight_wallpaper_1795413157666.jpg")
    main_bg = ImageOps.fit(wall_raw, (w, h), method=Image.Resampling.LANCZOS, centering=(0.5, 0.45))
    main_bg = ImageEnhance.Brightness(main_bg).enhance(0.86)

    ui = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(ui)
    d.rounded_rectangle([38, 36, 360, 358], radius=12, fill=(18, 21, 27, 196), outline=(72, 78, 92, 220), width=2)
    d.rounded_rectangle([38, 36, 360, 72], radius=12, fill=(28, 32, 42, 220))
    d.rectangle([38, 56, 360, 74], fill=(28, 32, 42, 220))
    d.text((54, 45), "Audio Mixer / Output", fill=(192, 198, 210, 255), font=load_font(15, True))
    for i, bar_w in enumerate([190, 145, 220, 115, 175]):
        by = 96 + i * 44
        d.rounded_rectangle([58, by, 338, by + 20], radius=6, fill=(40, 44, 54, 210))
        d.rounded_rectangle([58, by, 58 + bar_w, by + 20], radius=6, fill=(92, 142, 136, 235))
    d.rectangle([0, h - 32, w, h], fill=(14, 16, 21, 230))
    d.text((22, h - 24), "LOCAL  14:40", fill=(176, 182, 192, 255), font=load_font(14, False))
    Image.alpha_composite(main_bg, ui).save(os.path.join(TEX_DIR, "monitor_main_screen.png"))

    # 5. 24" Vertical Side Monitor — Dark-Mode Coding IDE Window (NO RTX text on monitors)
    sw, sh = 512, 896
    simg = Image.new("RGBA", (sw, sh), (20, 22, 27, 255))
    sd = ImageDraw.Draw(simg)

    # Top titlebar & tabs + left compact file tree
    sd.rectangle([0, 0, sw, 42], fill=(26, 29, 36, 255))
    sd.rectangle([108, 4, 264, 42], fill=(20, 22, 27, 255))
    sd.rectangle([108, 4, 264, 7], fill=(96, 152, 146, 255))
    sd.text((120, 14), "SlimeTracker.cs", fill=(204, 210, 220, 255), font=load_font(13, True))
    sd.text((280, 14), "imu_fusion.cpp", fill=(122, 130, 144, 255), font=load_font(13, False))

    sd.rectangle([0, 42, 108, 748], fill=(23, 26, 33, 255))
    sd.line([(108, 42), (108, 748)], fill=(40, 44, 54, 255), width=1)
    tree_items = [
        ("EXPLORER", (134, 142, 156, 255)),
        ("v src/", (176, 184, 198, 255)),
        ("  firmware/", (150, 158, 172, 255)),
        ("  imu_fusion", (126, 174, 168, 255)),
        ("  bno085.h", (150, 158, 172, 255)),
        ("  wifi_udp.c", (150, 158, 172, 255)),
        ("v sensors/", (176, 184, 198, 255)),
        ("  SlimeTrack", (196, 206, 218, 255)),
        ("  quatern.cs", (150, 158, 172, 255)),
        ("  babble.py", (150, 158, 172, 255)),
        ("  config.h", (150, 158, 172, 255)),
    ]
    f_tree = load_font(12, False)
    for ti, (label, col) in enumerate(tree_items):
        sd.text((10, 54 + ti * 24), label, fill=col, font=f_tree)

    # Syntax-highlighted IMU & OSC tracking code (restful muted colors)
    kw = (112, 178, 170, 255)
    sym = (198, 204, 214, 255)
    lit = (204, 164, 108, 255)
    cmt = (96, 108, 126, 255)
    fn = (146, 186, 132, 255)
    code_lines = [
        ("// IMU Quaternion & Sensor Fusion", cmt),
        ("using UnityEngine;", kw),
        ("using VRC.OSC;", kw),
        ("", sym),
        ("public struct ImuSample {", kw),
        ("  public float gx, gy, gz;", sym),
        ("  public float ax, ay, az;", sym),
        ("  public double ts;", sym),
        ("}", sym),
        ("", sym),
        ("void FuseBNO085(ImuSample s) {", fn),
        ("  var q = MadgwickStep(s, 0.032f);", sym),
        ("  if (q.NormSq() < 0.0001f) return;", kw),
        ("  q = Normalize(q * _mountOffset);", sym),
        ("  _kalman.Predict(s.ts);", fn),
        ("  _kalman.Update(q);", fn),
        ("", sym),
        ("  // Lower face + hip OSC bridge", cmt),
        ("  BroadcastOsc(\"/tracking/hip\", q);", lit),
        ("  BroadcastOsc(\"/imu/temp\", 36.4f);", lit),
        ("}", sym),
        ("", sym),
        ("float CheckContinuity(int pin) {", fn),
        ("  int adc = ReadMilliohm(pin);", sym),
        ("  return (adc * 3.3f) / 4095.0f;", lit),
        ("}", sym),
        ("", sym),
        ("// Watchdog heartbeat 200Hz", cmt),
        ("void OnHeartbeat() {", fn),
        ("  LedPulse(PORT_STATUS, 12);", sym),
        ("  FlushUdpFrame(_ringBuf);", sym),
        ("}", sym),
    ]
    f_code = load_font(13, False)
    f_num = load_font(12, False)
    for ln, (txt, col) in enumerate(code_lines):
        ry = 52 + ln * 21
        sd.text((116, ry), f"{ln + 1:02d}", fill=(72, 80, 96, 255), font=f_num)
        if txt:
            sd.text((146, ry), txt, fill=col, font=f_code)

    # Bottom Integrated Terminal
    sd.rectangle([0, 748, sw, sh], fill=(16, 18, 23, 255))
    sd.line([(0, 748), (sw, 748)], fill=(48, 54, 66, 255), width=2)
    sd.text((16, 758), "TERMINAL  ·  SERIAL 115200", fill=(164, 174, 188, 255), font=load_font(13, True))
    sd.text((16, 788), "[build] firmware ok (0 errors, 214 KB)", fill=(134, 184, 128, 255), font=f_code)
    sd.text((16, 814), "imu: BNO085 calibrated · drift 0.02°/m", fill=(176, 186, 198, 255), font=f_code)
    sd.text((16, 840), "wifi: connected (-41 dBm) · OSC :9000", fill=(120, 172, 168, 255), font=f_code)
    sd.text((16, 866), ">", fill=(198, 164, 108, 255), font=f_code)
    simg.save(os.path.join(TEX_DIR, "monitor_side_screen.png"))


def gen_maker_decals() -> None:
    # 1. Bambu Lab X1C Touchscreen UI
    bw, bh = 256, 160
    bimg = Image.new("RGBA", (bw, bh), (20, 22, 26, 255))
    bd = ImageDraw.Draw(bimg)
    bd.rectangle([2, 2, bw - 3, bh - 3], outline=(68, 74, 84, 255), width=2)
    bd.rectangle([2, 2, bw - 3, 30], fill=(28, 32, 38, 255))
    bd.text((12, 8), "Bambu Lab", fill=(192, 198, 206, 255), font=load_font(13, True))
    bd.text((182, 8), "X1C", fill=(108, 176, 146, 255), font=load_font(13, True))
    bd.ellipse([22, 46, 102, 126], outline=(48, 54, 64, 255), width=8)
    bd.arc([22, 46, 102, 126], start=-90, end=155, fill=(76, 176, 134, 255), width=8)
    bd.text((44, 76), "68%", fill=(214, 220, 228, 255), font=load_font(19, True))
    bd.text((120, 52), "220°C  |  60°C", fill=(212, 176, 114, 255), font=load_font(15, True))
    bd.text((120, 82), "Layer 114 / 168", fill=(182, 190, 202, 255), font=load_font(13, False))
    bd.text((120, 108), "SlimeCase_v4", fill=(124, 172, 166, 255), font=load_font(13, False))
    bimg.save(os.path.join(TEX_DIR, "bambu_ui.png"))

    # 2. Digital Multimeter Olive-Gray LCD
    mw, mh = 256, 160
    mimg = Image.new("RGBA", (mw, mh), (132, 144, 120, 255))
    md = ImageDraw.Draw(mimg)
    md.rectangle([4, 4, mw - 5, mh - 5], outline=(62, 68, 56, 255), width=4)
    md.text((18, 16), "AUTO   CONT", fill=(32, 38, 28, 255), font=load_font(15, True))
    md.text((208, 16), ")))", fill=(32, 38, 28, 255), font=load_font(18, True))
    md.text((28, 54), "0.02 Ω", fill=(24, 30, 22, 255), font=load_font(54, True))
    md.text((18, 128), "0    2    4    6    8   10", fill=(36, 42, 32, 255), font=load_font(12, False))
    mimg.save(os.path.join(TEX_DIR, "multimeter_lcd.png"))

    # 3. Digital Soldering Station LED Bezel
    sw2, sh2 = 256, 128
    simg2 = Image.new("RGBA", (sw2, sh2), (18, 20, 24, 255))
    sd2 = ImageDraw.Draw(simg2)
    sd2.rectangle([4, 4, sw2 - 5, sh2 - 5], outline=(60, 64, 72, 255), width=3)
    sd2.text((34, 22), "350°C", fill=(224, 152, 74, 255), font=load_font(52, True))
    sd2.text((78, 92), "TEMP  READY", fill=(116, 176, 148, 255), font=load_font(16, True))
    simg2.save(os.path.join(TEX_DIR, "solder_lcd.png"))

    # 4. SlimeVR Official Tracker Case Top Graphic
    tw, th = 256, 256
    timg = Image.new("RGBA", (tw, th), (228, 226, 222, 255))
    td = ImageDraw.Draw(timg)
    td.rounded_rectangle([14, 14, tw - 15, th - 15], radius=34, fill=(226, 224, 220, 255), outline=(124, 102, 164, 255), width=10)
    td.polygon([(128, 32), (144, 52), (112, 52)], fill=(124, 102, 164, 255))
    # Minimalist stylized cute slime silhouette in center
    td.pieslice([68, 76, 188, 196], start=180, end=360, fill=(116, 94, 156, 255))
    td.rounded_rectangle([68, 134, 188, 192], radius=24, fill=(116, 94, 156, 255))
    td.ellipse([96, 136, 114, 154], fill=(238, 236, 232, 255))
    td.ellipse([142, 136, 160, 154], fill=(238, 236, 232, 255))
    timg.save(os.path.join(TEX_DIR, "slimevr_top.png"))

    # 5. Paper Tracker / Project Babble Miniature 0.91" OLED
    pw, ph = 128, 64
    pimg = Image.new("RGBA", (pw, ph), (10, 12, 16, 255))
    pd = ImageDraw.Draw(pimg)
    pd.rectangle([2, 2, pw - 3, ph - 3], outline=(48, 56, 68, 255), width=2)
    pd.text((10, 10), "BABBLE FT", fill=(120, 198, 212, 255), font=load_font(15, True))
    pd.text((10, 34), "60Hz  WiFi", fill=(182, 206, 210, 255), font=load_font(14, False))
    for i in range(3):
        pd.rectangle([104 + i * 6, 48 - i * 4, 108 + i * 6, 52], fill=(120, 198, 212, 255))
    pimg.save(os.path.join(TEX_DIR, "paper_oled.png"))


def prepare_equirect_skybox(img: Image.Image, horizon_src_frac: float, horizon_dst_frac: float = 0.52) -> Image.Image:
    """Align skybox horizon to 2:1 equirectangular equator and apply seamless 360 horizontal wrap."""
    w, h = img.size
    hy_src = max(8, min(h - 8, int(round(h * horizon_src_frac))))
    hy_dst = int(round(1024 * horizon_dst_frac))
    upper = img.crop((0, 0, w, hy_src)).resize((2048, hy_dst), Image.Resampling.LANCZOS)
    lower = img.crop((0, hy_src, w, h)).resize((2048, 1024 - hy_dst), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (2048, 1024))
    canvas.paste(upper, (0, 0))
    canvas.paste(lower, (0, hy_dst))
    return make_seamless_horizontal(canvas, blend_frac=0.08)


def gen_skybox_and_surfaces() -> None:
    # Modern Jeju Roadview Coastal Horizon 2:1 Equirectangular Skyboxes (Rainy Blue-Hour + Golden Sunset + Starry Milky Way)
    sky = prepare_equirect_skybox(_src("jeju_rainy_bluehour_skybox_1795433336728.jpg"), 0.505, 0.50)
    sky.save(os.path.join(TEX_DIR, "skybox_rainy_concept2.png"))

    sky_sunset = prepare_equirect_skybox(_src("jeju_sunset_skybox_equirectangular_1795433331185.jpg"), 0.498, 0.50)
    sky_sunset.save(os.path.join(TEX_DIR, "skybox_sunset_anime.png"))

    sky_starry = prepare_equirect_skybox(_src("starry_coastal_night_skybox_v3_1795417553134.jpg"), 0.630, 0.50)
    sky_starry.save(os.path.join(TEX_DIR, "skybox_starry_night.png"))

    # Plaster Wall Diffuse (matte oatmeal lime/diatomite seamless)
    plaster = _src("korean_plaster_wall_diffuse_v2_1795413687092.jpg").resize((1024, 1024), Image.Resampling.LANCZOS)
    plaster = make_seamless_2d(plaster, blend_frac=0.10)
    plaster.save(os.path.join(TEX_DIR, "plaster_wall_diff.png"))

    # Woven Carpet Rug Diffuse (tactile oatmeal-gray wool/linen seamless)
    rug = _src("korean_minimalist_rug_pbr_diffuse_1795413708536.jpg").resize((1024, 1024), Image.Resampling.LANCZOS)
    rug = make_seamless_2d(rug, blend_frac=0.06)
    rug = ImageEnhance.Brightness(rug).enhance(0.92)
    rug.save(os.path.join(TEX_DIR, "woven_rug_diff.png"))

    # Modern Korean Matte Greige Porcelain Bathroom Tiles (tight 2% edge blend preserves crisp grout lines)
    tile = _src("korean_greige_porcelain_tile_pbr_diffuse_1795413677991.jpg").resize((1024, 1024), Image.Resampling.LANCZOS)
    tile = make_seamless_2d(tile, blend_frac=0.02)
    tile.save(os.path.join(TEX_DIR, "bath_tile_diff.png"))

    # Finer-pitched warmer ivory Kitchen Backsplash Tiles (2x2 pitch + gentle warm brighten)
    sub = tile.resize((512, 512), Image.Resampling.LANCZOS)
    tiled = Image.new("RGBA", (1024, 1024))
    for ox in (0, 512):
        for oy in (0, 512):
            tiled.paste(sub, (ox, oy))
    r, g, b, a = tiled.split()
    r = r.point(lambda v: min(255, int(v * 1.12)))
    g = g.point(lambda v: min(255, int(v * 1.09)))
    b = b.point(lambda v: min(255, int(v * 1.04)))
    Image.merge("RGBA", (r, g, b, a)).save(os.path.join(TEX_DIR, "tile_subway_diff.png"))


def gen_chair_and_psu_textures() -> None:
    # 1. Herman Miller Matte Black 1024x1024 Anti-Moire Breathable Micro-Weave Mesh
    pw, ph = 512, 512
    pimg = Image.new("RGBA", (pw, ph), (27, 29, 34, 255))
    px = pimg.load()
    for y in range(ph):
        for x in range(pw):
            # Clean staggered micro-diamond weave cell (8x8 periodic, soft transitions -> zero banding)
            ux = (x + (4 if (y // 4) % 2 else 0)) % 8
            uy = y % 8
            dx = (ux - 3.5) / 3.5
            dy = (uy - 3.5) / 3.5
            r2 = dx * dx + dy * dy
            # Raised silky polymer-yarn rim & dark breathable pocket center
            rim = max(0.0, min(1.0, (r2 - 0.15) * 0.85))
            v = int(round(22.0 + rim * 16.0))
            px[x, y] = (v, v + 1, v + 4, 255)
    pimg.save(os.path.join(TEX_DIR, "pellicle_mesh_diff.png"))

    # 2. Modular ATX 3.0 Platinum PSU Side Badge (512x160)
    uw, uh = 512, 160
    uimg = Image.new("RGBA", (uw, uh), (24, 26, 30, 255))
    ud = ImageDraw.Draw(uimg)
    ud.rectangle([3, 3, uw - 4, uh - 4], outline=(138, 144, 152, 255), width=2)
    ud.rectangle([16, 22, 24, uh - 22], fill=(212, 162, 62, 255))
    ud.text((34, 52), "RM1000x", fill=(238, 240, 244, 255), font=load_font(38, True))
    ud.rectangle([248, 32, 252, uh - 32], fill=(212, 162, 62, 255))
    ud.text((268, 48), "80 PLUS PLATINUM", fill=(212, 216, 222, 255), font=load_font(20, True))
    ud.text((268, 86), "ATX 3.0  ·  PCIE 5.0", fill=(168, 174, 184, 255), font=load_font(17, False))
    uimg.save(os.path.join(TEX_DIR, "psu_label.png"))


def gen_particle_sprites() -> None:
    # 1. Soft Radial Bokeh Glow Orb (Dust Motes / Fireflies / Rain Mist)
    w = 128
    gimg = Image.new("RGBA", (w, w), (255, 255, 255, 0))
    gpx = gimg.load()
    c = (w - 1) * 0.5
    for y in range(w):
        dy = (y - c) / c
        for x in range(w):
            dx = (x - c) / c
            r2 = dx * dx + dy * dy
            if r2 < 1.0:
                a = int(round(255.0 * ((1.0 - r2) ** 2.4)))
                gpx[x, y] = (255, 255, 255, a)
    gimg.save(os.path.join(TEX_DIR, "fx_soft_glow.png"))

    # 2. Delicate Feathered Vertical Raindrop Streak (fixes opaque rectangular bars)
    rw, rh = 32, 128
    rimg = Image.new("RGBA", (rw, rh), (240, 248, 255, 0))
    rpx = rimg.load()
    rc = (rw - 1) * 0.5
    for y in range(rh):
        v_env = math.sin(math.pi * (y / float(rh - 1))) ** 1.35
        # Slightly thicker bottom teardrop tip
        taper = 0.72 + 0.28 * (y / float(rh - 1))
        for x in range(rw):
            xn = abs(x - rc) / (rc * taper)
            if xn < 1.0:
                h_env = (1.0 - xn * xn) ** 3.2
                a = int(round(220.0 * v_env * h_env))
                rpx[x, y] = (242, 248, 255, a)
    rimg.save(os.path.join(TEX_DIR, "fx_rain_streak.png"))

    # 3. Organic Feathered Petal / Coastal Leaf Silhouette (64x64)
    lw = 64
    limg = Image.new("RGBA", (lw, lw), (255, 250, 242, 0))
    lpx = limg.load()
    lc = (lw - 1) * 0.5
    for y in range(lw):
        yn = (y - lc) / (lc * 0.78)
        for x in range(lw):
            xn = (x - lc) / (lc * 0.56)
            # Almond / cherry-blossom petal curve pinched at stem & tip
            pinch = 1.0 - 0.34 * (yn * yn)
            d = math.hypot(xn / max(0.25, pinch), yn)
            if d < 1.0:
                edge = max(0.0, min(1.0, (1.0 - d) * 3.8))
                rib = 242 - int(18 * math.exp(-((xn * 4.5) ** 2)))
                lpx[x, y] = (252, rib, rib - 6, int(round(240.0 * edge)))
    limg.save(os.path.join(TEX_DIR, "fx_petal_leaf.png"))

    # 4. Soft Radial Snowflake Puff + Delicate 6-Point Crystal Hint (64x64 RGBA)
    sw = 64
    simg = Image.new("RGBA", (sw, sw), (246, 250, 255, 0))
    spx = simg.load()
    sc = (sw - 1) * 0.5
    for y in range(sw):
        dy = (y - sc) / sc
        for x in range(sw):
            dx = (x - sc) / sc
            r = math.hypot(dx, dy)
            if r < 1.0:
                ang = math.atan2(dy, dx)
                spoke = (0.5 + 0.5 * math.cos(6.0 * ang)) ** 3.0
                core = max(0.0, 1.0 - r * r) ** 2.2
                crystal = spoke * max(0.0, 1.0 - r) ** 1.3 * 0.45
                a = int(round(255.0 * min(1.0, core * 0.85 + crystal)))
                spx[x, y] = (246, 250, 255, a)
    simg.save(os.path.join(TEX_DIR, "fx_snowflake.png"))


def _make_hanji_card_texture(w: int, h: int, header_rule_y: int) -> Image.Image:
    """Create a smoked-walnut & textured hanji menu backdrop with antique brass lattice corners."""
    img = Image.new("RGBA", (w, h), (32, 27, 23, 244))
    px = img.load()
    # Subtle multi-axis woven hanji fiber + faint top warm gradient (zero harsh noise)
    for y in range(h):
        top_warm = int(round(7.0 * math.exp(-y / 140.0)))
        wy = math.sin(y * 0.37) + 0.6 * math.cos(y * 0.91)
        for x in range(w):
            wx = math.sin(x * 0.31) + 0.5 * math.cos((x + y) * 0.53)
            grain = int(round((wx + wy) * 1.4))
            r = max(18, min(58, 32 + top_warm + grain))
            g = max(15, min(50, 27 + int(top_warm * 0.8) + grain))
            b = max(13, min(44, 23 + int(top_warm * 0.5) + grain))
            px[x, y] = (r, g, b, 244)

    d = ImageDraw.Draw(img)
    brass = (188, 154, 102, 168)
    brass_soft = (168, 136, 90, 96)
    walnut_rim = (76, 54, 38, 220)
    pad = 14
    d.rectangle([2, 2, w - 3, h - 3], outline=walnut_rim, width=4)
    d.rectangle([pad, pad, w - 1 - pad, h - 1 - pad], outline=brass_soft, width=2)

    # Minimal Korean lattice (changsal) L-brackets at 4 corners
    tick = 26
    inset = 22
    for cx, sx in ((pad + 4, 1), (w - 1 - pad - 4, -1)):
        for cy, sy in ((pad + 4, 1), (h - 1 - pad - 4, -1)):
            d.line([(cx, cy), (cx + sx * tick, cy)], fill=brass, width=2)
            d.line([(cx, cy), (cx, cy + sy * tick)], fill=brass, width=2)
            d.rectangle(
                [min(cx, cx + sx * 7), min(cy, cy + sy * 7), max(cx, cx + sx * 7), max(cy, cy + sy * 7)],
                outline=brass, width=1,
            )

    # Delicate brass header separator rule
    d.line([(pad + 20, header_rule_y), (w - pad - 20, header_rule_y)], fill=brass_soft, width=2)
    return img


def gen_cozy_ui_assets() -> None:
    _make_hanji_card_texture(1100, 540, 106).save(os.path.join(TEX_DIR, "ui_panel_hanji_bg.png"))
    _make_hanji_card_texture(360, 460, 100).save(os.path.join(TEX_DIR, "ui_mirror_panel_bg.png"))

    # Neutral rounded pill/card button sprite tinted per button in Unity
    bw, bh = 256, 80
    bimg = Image.new("RGBA", (bw, bh), (255, 255, 255, 0))
    bd = ImageDraw.Draw(bimg)
    bd.rounded_rectangle([2, 2, bw - 3, bh - 3], radius=16, fill=(244, 240, 232, 246), outline=(210, 198, 178, 225), width=2)
    bd.rounded_rectangle([6, 5, bw - 7, 14], radius=6, fill=(255, 253, 248, 42))
    bimg.save(os.path.join(TEX_DIR, "ui_pill_btn.png"))

    # Cozy Smoked-Walnut/Hanji Roster Background for Entryway Guest & Avatar Profile Board
    _make_hanji_card_texture(1100, 680, 102).save(os.path.join(TEX_DIR, "ui_roster_bg.png"))

    # Stylized Warm Avatar Portrait Placeholder (shown before live cam snapshot / editor fallback)
    aw = 256
    aimg = Image.new("RGBA", (aw, aw), (38, 33, 28, 255))
    ad = ImageDraw.Draw(aimg)
    for y in range(aw):
        shade = int(34 + 12 * (1.0 - y / float(aw)))
        ad.line([(0, y), (aw, y)], fill=(shade + 4, shade, shade - 4, 255))
    ad.ellipse([86, 46, 170, 130], fill=(168, 144, 112, 210))
    ad.pieslice([48, 140, 208, 286], start=180, end=360, fill=(142, 120, 92, 200))
    ad.rectangle([6, 6, aw - 7, aw - 7], outline=(188, 154, 102, 180), width=3)
    aimg.save(os.path.join(TEX_DIR, "avatar_silhouette.png"))


def gen_appliance_ui_textures() -> None:
    # 1. LG Objet WashTower Center One-Body Touch Console (512x220)
    ww, wh = 512, 220
    wimg = Image.new("RGBA", (ww, wh), (24, 25, 29, 255))
    wd = ImageDraw.Draw(wimg)
    wd.rectangle([4, 4, ww - 5, wh - 5], outline=(98, 102, 108, 255), width=2)
    # Upper Dryer Zone + Lower Washer Zone with glowing amber/cyan OLED cycle readouts
    wd.line([(20, wh // 2), (ww - 20, wh // 2)], fill=(70, 72, 78, 255), width=2)
    wd.text((28, 22), "DRYER  ·  표준 건조", fill=(185, 205, 225, 255), font=load_font(22, True))
    wd.text((345, 20), "0:55", fill=(125, 220, 240, 255), font=load_font(40, True))
    wd.text((28, 62), "살균 · 스팀 리프레시 · 살균 60°C", fill=(140, 148, 158, 255), font=load_font(16, False))

    wd.text((28, 126), "WASHER  ·  AI 표준 세탁", fill=(238, 215, 172, 255), font=load_font(22, True))
    wd.text((345, 124), "0:42", fill=(246, 198, 118, 255), font=load_font(40, True))
    wd.text((28, 168), "온수 40°C · 헹굼 3회 · 탈수 강", fill=(168, 162, 150, 255), font=load_font(16, False))
    wimg.save(os.path.join(TEX_DIR, "washtower_ui.png"))

    # 2. Split Air Conditioner Hidden LED Front Indicator (256x128)
    ac = Image.new("RGBA", (256, 128), (226, 222, 214, 255))
    acd = ImageDraw.Draw(ac)
    acd.rounded_rectangle([38, 24, 218, 104], radius=16, fill=(28, 30, 34, 255))
    acd.text((58, 36), "23°C", fill=(232, 244, 250, 255), font=load_font(42, True))
    acd.text((168, 52), "AUTO", fill=(138, 212, 185, 255), font=load_font(16, True))
    ac.save(os.path.join(TEX_DIR, "ac_led_display.png"))


def gen_parcel_box_textures() -> None:
    """Generate realistic sealed cardboard parcel box textures (Coupang-style & Amazon-style unopened boxes)."""
    rng = random.Random(7731)

    def make_kraft_base(w: int, h: int, base_rgb: tuple[int, int, int]) -> Image.Image:
        img = Image.new("RGBA", (w, h), (*base_rgb, 255))
        px = img.load()
        for y in range(h):
            flute = int(3.0 * math.sin(y * 0.42))
            for x in range(w):
                n = rng.randint(-6, 6) + flute
                px[x, y] = (
                    max(0, min(255, base_rgb[0] + n)),
                    max(0, min(255, base_rgb[1] + n)),
                    max(0, min(255, base_rgb[2] + n)),
                    255,
                )
        return img

    def draw_waybill(draw: ImageDraw.ImageDraw, x0: int, y0: int, w: int, h: int, header_txt: str, accent_rgb: tuple[int, int, int]) -> None:
        draw.rectangle([x0, y0, x0 + w, y0 + h], fill=(246, 245, 241, 255), outline=(145, 140, 132, 255), width=2)
        draw.rectangle([x0, y0, x0 + w, y0 + 26], fill=(*accent_rgb, 255))
        draw.text((x0 + 8, y0 + 5), header_txt, fill=(250, 250, 250, 255), font=load_font(13, True))
        draw.text((x0 + 8, y0 + 34), "A-42  EXPRESS  ·  DELIVERY", fill=(36, 38, 42, 255), font=load_font(12, True))
        draw.text((x0 + 8, y0 + 52), "MAKER LAB  /  3D FILAMENT & PARTS", fill=(72, 74, 78, 255), font=load_font(11, False))
        # Crisp barcode bars
        bx = x0 + 10
        for bi in range(34):
            bw = 2 if (bi * 7 + 3) % 3 != 0 else 4
            if bx + bw < x0 + w - 10:
                draw.rectangle([bx, y0 + 74, bx + bw, y0 + h - 14], fill=(24, 24, 26, 255))
            bx += bw + (2 if bi % 2 == 0 else 3)

    # 1. Generic Kraft Corrugated Cardboard Side Texture
    side = make_kraft_base(512, 512, (176, 142, 102))
    sd = ImageDraw.Draw(side)
    sd.rectangle([6, 6, 505, 505], outline=(138, 108, 74, 180), width=4)
    # Minimalist shipping care icons at lower corner
    sd.rectangle([380, 412, 476, 476], outline=(76, 58, 40, 210), width=3)
    sd.text((394, 424), "↑ ↑", fill=(76, 58, 40, 220), font=load_font(22, True))
    sd.text((390, 452), "FRAGILE", fill=(76, 58, 40, 220), font=load_font(14, True))
    side.save(os.path.join(TEX_DIR, "parcel_kraft_side.png"))

    # 2. Coupang-Style Rocket Parcel Box Top (clean kraft + crisp blue/red rocket tape + Korean waybill)
    cp = make_kraft_base(512, 512, (186, 152, 112))
    cd = ImageDraw.Draw(cp)
    # Center flap seam + bright blue rocket sealing tape
    cd.line([(0, 256), (512, 256)], fill=(110, 86, 58, 255), width=4)
    cd.rectangle([0, 224, 512, 288], fill=(38, 128, 210, 232))
    cd.rectangle([0, 224, 512, 232], fill=(224, 68, 56, 238))
    cd.text((28, 242), "ROCKET DELIVERY  ▸  로켓배송", fill=(248, 250, 254, 255), font=load_font(24, True))
    # Box logo print corner
    cd.text((32, 34), "coupang", fill=(208, 56, 48, 235), font=load_font(38, True))
    cd.text((34, 80), "로켓배송  ·  SEALED PARCEL", fill=(42, 108, 182, 230), font=load_font(16, True))
    draw_waybill(cd, 272, 46, 212, 146, "ROCKET  ·  운송장", (36, 122, 204))
    cp.save(os.path.join(TEX_DIR, "parcel_coupang_top.png"))

    # 3. Amazon-Style Prime Parcel Box Top (classic warm kraft + signature smile arrow + dark prime tape + waybill)
    az = make_kraft_base(512, 512, (172, 136, 96))
    ad = ImageDraw.Draw(az)
    ad.line([(0, 256), (512, 256)], fill=(104, 80, 52, 255), width=4)
    ad.rectangle([0, 226, 512, 286], fill=(36, 44, 54, 238))
    ad.text((34, 244), "prime   ·   express shipping   ·   prime", fill=(104, 192, 232, 245), font=load_font(22, True))
    # Signature bold dark wordmark + curved smile arrow
    ad.text((36, 48), "amazon", fill=(32, 30, 28, 235), font=load_font(44, True))
    ad.arc([48, 72, 204, 134], start=15, end=155, fill=(218, 132, 28, 245), width=7)
    ad.polygon([(198, 118), (214, 114), (206, 130)], fill=(218, 132, 28, 245))
    draw_waybill(ad, 276, 322, 210, 146, "PRIME AIR  ·  LABEL", (42, 54, 68))
    az.save(os.path.join(TEX_DIR, "parcel_amazon_top.png"))


def gen_cinema_outdoor_textures() -> None:
    """Generate crisp 512x512 seamless cinema-grade outdoor terrain, forested Oreum mountain & basalt Olle-gil cobble textures."""
    rng = random.Random(2026)

    # 1. Jeju Meadow Grass & Wild Moss Seamless Texture (512x512)
    gw = 512
    grass = Image.new("RGBA", (gw, gw), (72, 98, 56, 255))
    gpx = grass.load()
    for y in range(gw):
        for x in range(gw):
            u, v = x / float(gw) * 6.283185, y / float(gw) * 6.283185
            patch = 12.0 * math.sin(u * 2.0 + math.cos(v * 2.0)) + 8.0 * math.cos(v * 3.0 - u * 2.0)
            blade = 7.0 * math.sin(x * 0.45 + y * 0.18) + rng.randint(-8, 8)
            r = max(20, min(220, int(68 + patch * 0.8 + blade * 0.7)))
            g = max(30, min(230, int(98 + patch * 1.1 + blade * 0.9)))
            b = max(18, min(200, int(52 + patch * 0.5 + blade * 0.5)))
            gpx[x, y] = (r, g, b, 255)
    gd = ImageDraw.Draw(grass)
    for _ in range(380):
        bx, by = rng.randrange(gw), rng.randrange(gw)
        col = (rng.randint(84, 126), rng.randint(114, 152), rng.randint(56, 82), 185)
        gd.line([(bx, by), (bx + rng.randint(-3, 3), by - rng.randint(4, 10))], fill=col, width=1)
    grass = make_seamless_2d(grass, blend_frac=0.08)
    grass.save(os.path.join(TEX_DIR, "jeju_hillside_grass_diff.png"))

    # 2. Volcanic Oreum Forested Mountain Slope Texture (deep pine canopy + volcanic basalt strata)
    ow = 512
    oreum = Image.new("RGBA", (ow, ow), (52, 68, 62, 255))
    opx = oreum.load()
    for y in range(ow):
        for x in range(ow):
            u, v = x / float(ow) * 6.283185, y / float(ow) * 6.283185
            canopy = 16.0 * math.sin(u * 6.0 + math.sin(v * 5.0)) * math.cos(v * 6.0)
            ridge = 10.0 * math.sin(v * 4.0 + u * 2.0)
            grain = rng.randint(-9, 9)
            r = max(18, min(180, int(48 + canopy * 0.65 + ridge * 0.5 + grain)))
            g = max(24, min(195, int(68 + canopy * 0.95 + ridge * 0.6 + grain)))
            b = max(24, min(195, int(64 + canopy * 0.70 + ridge * 0.8 + grain)))
            opx[x, y] = (r, g, b, 255)
    oreum = make_seamless_2d(oreum, blend_frac=0.08)
    oreum.save(os.path.join(TEX_DIR, "jeju_oreum_mountain_diff.png"))

    # 3. Jeju Volcanic Basalt Cobblestone Olle-gil Village Lane Texture
    cw = 512
    cob = Image.new("RGBA", (cw, cw), (52, 54, 58, 255))
    cd = ImageDraw.Draw(cob)
    rows, cols = 8, 6
    rh, cw_cell = cw // rows, cw // cols
    for ry in range(rows):
        xoff = (cw_cell // 2) if ry % 2 == 1 else 0
        for cx in range(-1, cols + 1):
            x0 = cx * cw_cell + xoff + 4
            y0 = ry * rh + 4
            x1 = x0 + cw_cell - 8
            y1 = y0 + rh - 8
            shade = rng.randint(68, 96)
            cd.rounded_rectangle([x0, y0, x1, y1], radius=10, fill=(shade, shade + 2, shade + 6, 255), outline=(34, 36, 40, 255), width=3)
            # Subtle porous volcanic stone speckles
            for _ in range(18):
                sx = rng.randint(x0 + 4, max(x0 + 5, x1 - 4))
                sy = rng.randint(y0 + 4, max(y0 + 5, y1 - 4))
                cd.point((sx, sy), fill=(shade - 22, shade - 20, shade - 18, 255))
    cob = make_seamless_2d(cob, blend_frac=0.04)
    cob.save(os.path.join(TEX_DIR, "jeju_cobble_lane_diff.png"))


def main() -> None:
    os.makedirs(TEX_DIR, exist_ok=True)
    gen_rtx4090_badge()
    gen_lg_ultragear_chin()
    gen_aio_lcd_temp()
    gen_generated_displays_and_art()
    gen_maker_decals()
    gen_skybox_and_surfaces()
    gen_chair_and_psu_textures()
    gen_particle_sprites()
    gen_cozy_ui_assets()
    gen_appliance_ui_textures()
    gen_parcel_box_textures()
    gen_cinema_outdoor_textures()
    print("[generate_hw_textures] Built all textures, skyboxes, particles, appliance UIs, parcels, cinema outdoor & cozy sprites in", TEX_DIR)


if __name__ == "__main__":
    main()
