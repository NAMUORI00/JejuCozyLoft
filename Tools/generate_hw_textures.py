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
    import numpy as np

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

    # 2. Razor-Thin Continuous Liquid-Glass Raindrop Filament (64x256 RGBA, 4x supersampled)
    # Balanced evenly across y = 20%..92% so falling rain reads as sleek continuous streaks (no bright dot/comma bulb!)
    rw, rh, ss = 64, 256, 4
    yy, xx = np.mgrid[0 : rh * ss, 0 : rw * ss].astype(np.float32)
    xf = (xx + 0.5) / ss
    yf = (yy + 0.5) / ss
    dx = xf - 31.5
    adx = np.abs(dx)
    yn = yf / float(rh - 1)

    # Very narrow uniform silver-glass filament core (~3.4-4.2px wide around x=31.5) with zero muddy wide halo
    hw = 1.25 + 0.35 * _smooth(yn, 0.15, 0.85) - 0.35 * _smooth(yn, 0.90, 0.98)
    edge_clip = 1.0 - _smooth(adx, 2.8, 4.4)
    h_core = np.exp(-np.power(adx / np.maximum(hw, 0.45), 2.5)) * edge_clip
    h_spine = np.exp(-np.power(adx / np.maximum(hw * 0.48, 0.32), 2.2)) * edge_clip

    # Even continuous vertical envelope: smooth fade-in 2%..22%, steady streak 20%..92%, smooth taper 90%..98%
    v_top = _smooth(yn, 0.02, 0.22)
    v_bot = 1.0 - _smooth(yn, 0.90, 0.985)
    # Subtle 1.15x sheen near y ~ 82% (gentle downward luminance gradient, NOT a bright dot)
    v_sheen = 0.88 + 0.12 * _smooth(yn, 0.20, 0.80) + 0.13 * np.exp(-((yn - 0.82) / 0.11) ** 2)
    v_env = v_top * v_bot * np.minimum(v_sheen, 1.15)

    rain_a = np.clip(v_env * (0.64 * h_core + 0.24 * h_spine), 0.0, 0.92)
    rain_a *= _smooth(yf, 2.0, 6.0) * (1.0 - _smooth(yf, 248.0, 253.5))

    # Crisp cool-white silver-glass highlight (235, 245, 255) -> bright specular center spine
    spec = np.clip(0.65 * h_spine * v_top * v_bot + 0.20 * np.exp(-((yn - 0.82) / 0.12) ** 2) * h_spine, 0.0, 1.0)
    rain_rgb = np.empty((rh * ss, rw * ss, 3), dtype=np.float32)
    rain_rgb[..., 0] = 228.0 + 24.0 * spec
    rain_rgb[..., 1] = 240.0 + 14.0 * spec
    rain_rgb[..., 2] = 255.0
    rain_rgba = np.dstack([rain_rgb, rain_a * 255.0])
    rain_img = Image.fromarray(np.clip(rain_rgba, 0, 255).astype(np.uint8), "RGBA")
    rain_img = rain_img.resize((rw, rh), Image.Resampling.LANCZOS)
    rain_img.save(os.path.join(TEX_DIR, "fx_rain_streak.png"))

    # 3. Crisp Rain Impact Splash Crown (128x128 RGBA, 4x supersampled)
    spw, sps = 128, 4
    syy, sxx = np.mgrid[0 : spw * sps, 0 : spw * sps].astype(np.float32)
    sx = (sxx + 0.5) / sps
    sy = (syy + 0.5) / sps
    scx, scy = 64.0, 96.0

    # Faint concentric perspective water ripples near bottom
    d_out = np.sqrt(((sx - scx) / 42.5) ** 2 + ((sy - 98.5) / 9.5) ** 2)
    persp_out = 0.62 + 0.38 * _smooth(sy, 92.0, 105.0)
    ang_out = np.arctan2((sy - 98.5) * 4.4, sx - scx)
    shimmer_out = 0.86 + 0.14 * np.cos(ang_out * 3.0 + 0.7)
    ripple_out = np.exp(-((d_out - 1.0) / 0.052) ** 2) * persp_out * shimmer_out * 0.44

    d_in = np.sqrt(((sx - scx) / 22.5) ** 2 + ((sy - 96.8) / 5.2) ** 2)
    persp_in = 0.68 + 0.32 * _smooth(sy, 93.0, 101.0)
    ripple_in = np.exp(-((d_in - 1.0) / 0.088) ** 2) * persp_in * 0.54

    # Delicate tiny central impact meniscus ring (NOT a heavy opaque blob)
    d_mid = np.sqrt(((sx - scx) / 9.2) ** 2 + ((sy - 95.6) / 2.4) ** 2)
    meniscus = np.exp(-((d_mid - 1.0) / 0.24) ** 2) * 0.36

    # Gossamer translucent crown cup rim at base of rising spray arcs
    d_cup_x = np.abs(sx - scx) / (11.5 + 0.38 * np.maximum(0.0, 96.0 - sy))
    cup_v = _smooth(sy, 84.0, 91.0) * (1.0 - _smooth(sy, 94.5, 97.5))
    cup_rim = np.exp(-((d_cup_x - 0.92) / 0.22) ** 2) * cup_v * 0.32
    cup_fill = (1.0 - _smooth(d_cup_x, 0.72, 1.08)) * cup_v * 0.14

    splash_a = np.maximum.reduce([ripple_out, ripple_in, meniscus, cup_rim + cup_fill])
    splash_hi = np.clip(ripple_in * 0.7 + meniscus * 0.8 + cup_rim * 0.9, 0.0, 1.0)

    # 6 fine translucent ballistic spray arcs + 7 crisp micro-droplet beads
    # (x0_off, vx, vy, grav, t_drop, arc_w, arc_a, bead_r)
    arcs = [
        (-10.5, -34.0, -48.0, 50.0, 0.88, 0.95, 0.46, 2.05),
        (-6.2, -23.0, -68.0, 58.0, 0.90, 1.08, 0.54, 2.45),
        (-2.0, -10.0, -80.0, 58.0, 0.86, 1.02, 0.50, 2.25),
        (2.4, 11.5, -76.0, 56.0, 0.86, 1.02, 0.50, 2.30),
        (6.8, 24.5, -63.0, 54.0, 0.89, 1.08, 0.52, 2.40),
        (11.0, 35.0, -43.0, 48.0, 0.86, 0.92, 0.44, 1.95),
    ]
    ts_arc = np.linspace(0.02, 0.74, 28, dtype=np.float32)
    for x0_off, vx, vy, grav, t_drop, arc_w, arc_a, bead_r in arcs:
        # Fine translucent spray filament up to breakup point
        best_a = np.zeros_like(splash_a)
        for ti in range(len(ts_arc) - 1):
            t0, t1 = ts_arc[ti] * t_drop, ts_arc[ti + 1] * t_drop
            p0x = scx + x0_off + vx * t0
            p0y = 95.5 + vy * t0 + 0.5 * grav * t0 * t0
            p1x = scx + x0_off + vx * t1
            p1y = 95.5 + vy * t1 + 0.5 * grav * t1 * t1
            segx, segy = p1x - p0x, p1y - p0y
            seg_len2 = segx * segx + segy * segy + 1e-6
            proj = np.clip(((sx - p0x) * segx + (sy - p0y) * segy) / seg_len2, 0.0, 1.0)
            dist = np.hypot(sx - (p0x + proj * segx), sy - (p0y + proj * segy))
            frac = (ti + 0.5) / float(len(ts_arc) - 1)
            w_loc = arc_w * (1.15 - 0.50 * frac)
            fade_t = _smooth(frac, 0.0, 0.14) * (1.0 - _smooth(frac, 0.52, 1.0))
            seg_a = np.exp(-np.power(dist / np.maximum(w_loc, 0.35), 2.4)) * arc_a * fade_t
            best_a = np.maximum(best_a, seg_a)
        splash_a = np.maximum(splash_a, best_a)
        splash_hi = np.maximum(splash_hi, best_a * 1.15)

        # Crisp glistening micro-droplet bead detached past the arc tip
        bx = scx + x0_off + vx * t_drop
        by = 95.5 + vy * t_drop + 0.5 * grav * t_drop * t_drop
        tvx = vx
        tvy = vy + grav * t_drop
        tlen = math.hypot(tvx, tvy) + 1e-6
        tx_u, ty_u = tvx / tlen, tvy / tlen
        nx_u, ny_u = -ty_u, tx_u
        dbx, dby = sx - bx, sy - by
        u_par = dbx * tx_u + dby * ty_u
        u_perp = dbx * nx_u + dby * ny_u
        r_bead = np.sqrt((u_par / (bead_r * 1.38)) ** 2 + (u_perp / (bead_r * 0.88)) ** 2)
        b_a = (1.0 - _smooth(r_bead, 0.38, 1.0)) * 0.84
        b_glint = np.exp(-((u_par + bead_r * 0.2) / (bead_r * 0.55)) ** 2 - ((u_perp - bead_r * 0.18) / (bead_r * 0.42)) ** 2)
        splash_a = np.maximum(splash_a, b_a)
        splash_hi = np.maximum(splash_hi, b_a * (0.65 + 0.55 * b_glint))

    # 7th tiny floating secondary micro-bead near upper crown center
    bx7, by7, br7 = 62.5, 44.0, 1.65
    r7 = np.hypot(sx - bx7, (sy - by7) * 0.82) / br7
    b7 = (1.0 - _smooth(r7, 0.35, 1.0)) * 0.78
    splash_a = np.maximum(splash_a, b7)
    splash_hi = np.maximum(splash_hi, b7 * 0.95)

    # Clean edge margin so zero clipping
    edge_sp = (
        _smooth(sx, 6.0, 14.0)
        * (1.0 - _smooth(sx, 114.0, 122.0))
        * _smooth(sy, 8.0, 16.0)
        * (1.0 - _smooth(sy, 112.0, 120.0))
    )
    splash_a = np.clip(splash_a * edge_sp, 0.0, 0.92)
    splash_hi = np.clip(splash_hi, 0.0, 1.0)
    sp_rgb = np.empty((spw * sps, spw * sps, 3), dtype=np.float32)
    sp_rgb[..., 0] = 228.0 + 25.0 * splash_hi
    sp_rgb[..., 1] = 241.0 + 13.0 * splash_hi
    sp_rgb[..., 2] = 255.0
    sp_img = Image.fromarray(np.clip(np.dstack([sp_rgb, splash_a * 255.0]), 0, 255).astype(np.uint8), "RGBA")
    sp_img = sp_img.resize((spw, spw), Image.Resampling.LANCZOS)
    sp_img.save(os.path.join(TEX_DIR, "fx_rain_splash.png"))

    # 4. Organic Feathered Petal / Coastal Leaf Silhouette (64x64)
    lw = 64
    limg = Image.new("RGBA", (lw, lw), (255, 250, 242, 0))
    lpx = limg.load()
    lc = (lw - 1) * 0.5
    for y in range(lw):
        yn_l = (y - lc) / (lc * 0.78)
        for x in range(lw):
            xn_l = (x - lc) / (lc * 0.56)
            pinch = 1.0 - 0.34 * (yn_l * yn_l)
            d = math.hypot(xn_l / max(0.25, pinch), yn_l)
            if d < 1.0:
                edge = max(0.0, min(1.0, (1.0 - d) * 3.8))
                rib = 242 - int(18 * math.exp(-((xn_l * 4.5) ** 2)))
                lpx[x, y] = (252, rib, rib - 6, int(round(240.0 * edge)))
    limg.save(os.path.join(TEX_DIR, "fx_petal_leaf.png"))

    # 5. High-Detail 2x2 Snowflake Crystal Sprite Sheet (512x512 RGBA) + Upgraded fx_snowflake.png (128x128 RGBA)
    def _taper_poly(p0: tuple[float, float], p1: tuple[float, float], w0: float, w1: float, tip_ext: float = 0.0):
        vx, vy = p1[0] - p0[0], p1[1] - p0[1]
        ln = math.hypot(vx, vy) + 1e-9
        ux, uy = vx / ln, vy / ln
        nx, ny = -uy, ux
        pts = [
            (p0[0] + nx * w0, p0[1] + ny * w0),
            (p1[0] + nx * w1, p1[1] + ny * w1),
        ]
        if tip_ext > 0.0:
            pts.append((p1[0] + ux * tip_ext, p1[1] + uy * tip_ext))
        pts.extend([
            (p1[0] - nx * w1, p1[1] - ny * w1),
            (p0[0] - nx * w0, p0[1] - ny * w0),
        ])
        return pts

    def _hex_pts(cx: float, cy: float, rad: float, rot: float = -math.pi / 2.0):
        return [(cx + math.cos(rot + k * math.pi / 3.0) * rad, cy + math.sin(rot + k * math.pi / 3.0) * rad) for k in range(6)]

    def _add_frost_glow(tile_hr: Image.Image, blur_r: float, glow_strength: float, pad_r: float) -> Image.Image:
        """Composite a subtle cool-icy glow behind crisp crystal geometry with strict radial tile padding."""
        sz = tile_hr.size[0]
        arr = np.asarray(tile_hr, dtype=np.float32)
        glow_im = tile_hr.filter(ImageFilter.GaussianBlur(radius=blur_r))
        g_arr = np.asarray(glow_im, dtype=np.float32)
        # Strict circular padding inside tile so adjacent 2x2 tiles NEVER bleed
        gy, gx = np.mgrid[0:sz, 0:sz].astype(np.float32)
        c_mid = (sz - 1) * 0.5
        rad_n = np.hypot(gx - c_mid, gy - c_mid) / pad_r
        pad_mask = 1.0 - _smooth(rad_n, 0.88, 1.0)
        ga = np.clip(g_arr[..., 3] * glow_strength * pad_mask, 0.0, 255.0)
        # Cool icy frost tint on glow layer
        g_layer = np.zeros_like(arr)
        g_layer[..., 0] = 224.0
        g_layer[..., 1] = 240.0
        g_layer[..., 2] = 255.0
        g_layer[..., 3] = ga
        bg = Image.fromarray(g_layer.astype(np.uint8), "RGBA")
        # Also apply pad_mask to foreground crystal to guarantee zero border alpha
        arr[..., 3] *= pad_mask
        fg = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")
        return Image.alpha_composite(bg, fg)

    def _render_dendrite_hr() -> Image.Image:
        """Tile (0,0): Intricate 6-pointed dendritic stellar snow crystal (1024x1024 HR -> 256 & 128)."""
        S = 1024
        sc = S / 256.0
        cx, cy = S * 0.5, S * 0.5
        im = Image.new("RGBA", (S, S), (235, 246, 255, 0))
        d = ImageDraw.Draw(im, "RGBA")

        # Translucent glowing icy hexagonal center
        d.polygon(_hex_pts(cx, cy, 22.0 * sc), fill=(226, 241, 255, 118))
        d.polygon(_hex_pts(cx, cy, 15.0 * sc), fill=(238, 248, 255, 178), outline=(250, 253, 255, 235))
        d.polygon(_hex_pts(cx, cy, 7.5 * sc), fill=(252, 254, 255, 238))

        for k in range(6):
            ang = -math.pi / 2.0 + k * (math.pi / 3.0)
            ux, uy = math.cos(ang), math.sin(ang)

            # Main dendritic spine (r = 8..96 in 256px units)
            p0 = (cx + ux * 6.0 * sc, cy + uy * 6.0 * sc)
            p1 = (cx + ux * 92.0 * sc, cy + uy * 92.0 * sc)
            d.polygon(_taper_poly(p0, p1, 3.0 * sc, 1.35 * sc, tip_ext=6.5 * sc), fill=(236, 246, 255, 230))
            # Bright narrow specular central ridge along main branch
            d.polygon(_taper_poly(p0, p1, 1.3 * sc, 0.55 * sc, tip_ext=3.5 * sc), fill=(254, 255, 255, 248))

            # Delicate diamond facet node near mid-arm
            mid_n = (cx + ux * 36.0 * sc, cy + uy * 36.0 * sc)
            nx, ny = -uy, ux
            d.polygon(
                [
                    (mid_n[0] + ux * 7.5 * sc, mid_n[1] + uy * 7.5 * sc),
                    (mid_n[0] + nx * 5.2 * sc, mid_n[1] + ny * 5.2 * sc),
                    (mid_n[0] - ux * 6.5 * sc, mid_n[1] - uy * 6.5 * sc),
                    (mid_n[0] - nx * 5.2 * sc, mid_n[1] - ny * 5.2 * sc),
                ],
                fill=(232, 244, 255, 195),
            )

            # 4 tiers of exact 60-degree angled secondary branches + tertiary micro-twigs
            tiers = [
                (26.0, 22.0, 1.95, 0.85, [(0.52, 6.5)]),
                (45.0, 33.0, 2.15, 0.90, [(0.38, 10.5), (0.68, 7.5)]),
                (65.0, 25.0, 1.85, 0.80, [(0.48, 7.5)]),
                (81.0, 13.5, 1.50, 0.65, []),
            ]
            for r_pos, b_len, bw0, bw1, tert in tiers:
                bx = cx + ux * r_pos * sc
                by = cy + uy * r_pos * sc
                for side in (-1.0, 1.0):
                    bang = ang + side * (math.pi / 3.0)
                    bux, buy = math.cos(bang), math.sin(bang)
                    bp0 = (bx, by)
                    bp1 = (bx + bux * b_len * sc, by + buy * b_len * sc)
                    d.polygon(_taper_poly(bp0, bp1, bw0 * sc, bw1 * sc, tip_ext=3.2 * sc), fill=(235, 246, 255, 222))
                    d.polygon(_taper_poly(bp0, bp1, bw0 * 0.45 * sc, bw1 * 0.40 * sc, tip_ext=1.8 * sc), fill=(252, 254, 255, 244))
                    # Tertiary 60-degree side sprigs on outer & inner faces
                    for tf, tlen in tert:
                        tx0 = bx + bux * (b_len * tf) * sc
                        ty0 = by + buy * (b_len * tf) * sc
                        for tside in (-1.0, 1.0):
                            tang = bang + tside * (math.pi / 3.0)
                            tux, tuy = math.cos(tang), math.sin(tang)
                            tp1 = (tx0 + tux * tlen * sc, ty0 + tuy * tlen * sc)
                            d.polygon(_taper_poly((tx0, ty0), tp1, 1.15 * sc, 0.55 * sc, tip_ext=1.6 * sc), fill=(238, 247, 255, 205))

        return _add_frost_glow(im, blur_r=11.0, glow_strength=0.40, pad_r=108.0 * sc)

    def _render_hex_plate_hr() -> Image.Image:
        """Tile (1,0): Hexagonal stellar plate snowflake with 6-fold geometric rim facets & frost halo."""
        S = 1024
        sc = S / 256.0
        cx, cy = S * 0.5, S * 0.5
        im = Image.new("RGBA", (S, S), (232, 244, 255, 0))
        d = ImageDraw.Draw(im, "RGBA")

        # Soft concentric translucent hexagonal crystal plates
        d.polygon(_hex_pts(cx, cy, 48.0 * sc), fill=(224, 239, 255, 138))
        d.polygon(_hex_pts(cx, cy, 34.0 * sc), fill=(234, 245, 255, 168))
        d.polygon(_hex_pts(cx, cy, 20.0 * sc), fill=(244, 250, 255, 205))
        d.polygon(_hex_pts(cx, cy, 9.5 * sc), fill=(254, 255, 255, 242))

        # Crisp concentric hexagonal rim facet rings
        for rad, wid, col in [
            (48.0, 2.8, (246, 252, 255, 232)),
            (34.0, 2.0, (240, 248, 255, 215)),
            (20.0, 1.8, (250, 253, 255, 235)),
        ]:
            hpts = _hex_pts(cx, cy, rad * sc)
            for i in range(6):
                p0, p1 = hpts[i], hpts[(i + 1) % 6]
                d.polygon(_taper_poly(p0, p1, wid * 0.65 * sc, wid * 0.65 * sc), fill=col)

        # 6 geometric broad sector plates + notched facet tips
        for k in range(6):
            ang = -math.pi / 2.0 + k * (math.pi / 3.0)
            ux, uy = math.cos(ang), math.sin(ang)
            nx, ny = -uy, ux

            # Broad hexagonal sector arm extending from r=40 to r=92
            sector = [
                (cx + ux * 38.0 * sc + nx * 12.0 * sc, cy + uy * 38.0 * sc + ny * 12.0 * sc),
                (cx + ux * 60.0 * sc + nx * 21.0 * sc, cy + uy * 60.0 * sc + ny * 21.0 * sc),
                (cx + ux * 79.0 * sc + nx * 14.5 * sc, cy + uy * 79.0 * sc + ny * 14.5 * sc),
                (cx + ux * 92.5 * sc, cy + uy * 92.5 * sc),
                (cx + ux * 79.0 * sc - nx * 14.5 * sc, cy + uy * 79.0 * sc - ny * 14.5 * sc),
                (cx + ux * 60.0 * sc - nx * 21.0 * sc, cy + uy * 60.0 * sc - ny * 21.0 * sc),
                (cx + ux * 38.0 * sc - nx * 12.0 * sc, cy + uy * 38.0 * sc - ny * 12.0 * sc),
            ]
            d.polygon(sector, fill=(228, 242, 255, 162))
            # Crisp glowing facet rim along each sector perimeter
            for i in range(len(sector) - 1):
                d.polygon(_taper_poly(sector[i], sector[i + 1], 1.55 * sc, 1.55 * sc), fill=(248, 253, 255, 236))

            # Internal bright radial vein & chevron facet lines
            p0 = (cx + ux * 8.0 * sc, cy + uy * 8.0 * sc)
            p1 = (cx + ux * 88.0 * sc, cy + uy * 88.0 * sc)
            d.polygon(_taper_poly(p0, p1, 1.75 * sc, 0.95 * sc, tip_ext=3.0 * sc), fill=(252, 254, 255, 242))
            for r_c, c_len in ((52.0, 15.0), (68.0, 12.0)):
                bx, by = cx + ux * r_c * sc, cy + uy * r_c * sc
                for side in (-1.0, 1.0):
                    bang = ang + side * (math.pi / 3.0)
                    bp1 = (bx + math.cos(bang) * c_len * sc, by + math.sin(bang) * c_len * sc)
                    d.polygon(_taper_poly((bx, by), bp1, 1.25 * sc, 0.65 * sc), fill=(246, 252, 255, 218))

        return _add_frost_glow(im, blur_r=16.0, glow_strength=0.48, pad_r=108.0 * sc)

    def _render_snow_puff_hr() -> Image.Image:
        """Tile (0,1): Natural soft aggregated multi-crystal snow puff (함박눈 cluster, irregular organic silhouette)."""
        S = 512
        sc = S / 256.0
        yy_p, xx_p = np.mgrid[0:S, 0:S].astype(np.float32)
        px_u = (xx_p + 0.5) / sc
        py_u = (yy_p + 0.5) / sc

        # 5 main overlapping organic puffs + 2 small outer rimed snow-nibs (clearly non-circular cluster!)
        lobes = [
            (108.0, 108.0, 39.0, 0.88, 0.4),
            (150.0, 112.0, 35.0, 0.84, 1.9),
            (103.0, 148.0, 35.0, 0.82, 3.2),
            (145.0, 149.0, 41.0, 0.90, 4.7),
            (126.0, 127.0, 33.0, 0.92, 0.9),
            (84.0, 128.0, 22.0, 0.68, 2.4),
            (168.0, 132.0, 23.0, 0.70, 5.1),
        ]
        puff_a = np.zeros((S, S), dtype=np.float32)
        core_l = np.zeros((S, S), dtype=np.float32)
        for lx, ly, lrad, lstr, ph in lobes:
            ddx, ddy = px_u - lx, py_u - ly
            ang = np.arctan2(ddy, ddx)
            # Irregular scalloped organic frost contour
            r_mod = lrad * (1.0 + 0.13 * np.sin(3.0 * ang + ph) + 0.08 * np.cos(5.0 * ang - ph * 1.4))
            rn = np.hypot(ddx, ddy) / np.maximum(r_mod, 1.0)
            contrib = np.power(np.clip(1.0 - rn, 0.0, 1.0), 1.45) * lstr
            puff_a = 1.0 - (1.0 - puff_a) * (1.0 - contrib)
            core_l = np.maximum(core_l, np.power(np.clip(1.0 - rn * 1.15, 0.0, 1.0), 1.6) * lstr)

        # Soft organic powdery snow depth (isotropic multi-scale puffiness, zero stripe artifacts)
        rng_p = np.random.default_rng(7711)
        soft_n = _tile_noise(S, rng_p, 10, 10, 1.8)
        fine_n = _tile_noise(S, rng_p, 28, 28, 1.4)
        fluff = 0.84 + 0.14 * soft_n + 0.08 * fine_n
        rad_pad = np.hypot(px_u - 128.0, py_u - 128.0) / 106.0
        pad_mask = 1.0 - _smooth(rad_pad, 0.85, 1.0)
        puff_a = np.clip(puff_a * fluff * pad_mask, 0.0, 0.94)

        rgb = np.empty((S, S, 3), dtype=np.float32)
        rgb[..., 0] = 236.0 + 18.0 * core_l
        rgb[..., 1] = 244.0 + 10.0 * core_l
        rgb[..., 2] = 255.0
        im = Image.fromarray(np.clip(np.dstack([rgb, puff_a * 255.0]), 0, 255).astype(np.uint8), "RGBA")

        # Embed 4 delicate tiny internal crystal stars so aggregate reads as real clumped snowflakes
        d = ImageDraw.Draw(im, "RGBA")
        mini_stars = [
            (108.0, 110.0, 18.0, 0.20, 165),
            (147.0, 146.0, 20.0, 0.65, 178),
            (146.0, 112.0, 14.0, 1.05, 152),
            (106.0, 146.0, 15.0, 0.45, 158),
        ]
        for mx, my, mrad, mrot, ma in mini_stars:
            mcx, mcy = mx * sc, my * sc
            for k in range(6):
                a_k = mrot + k * (math.pi / 3.0)
                ux, uy = math.cos(a_k), math.sin(a_k)
                p1 = (mcx + ux * mrad * sc, mcy + uy * mrad * sc)
                d.polygon(_taper_poly((mcx, mcy), p1, 1.45 * sc, 0.45 * sc, tip_ext=1.8 * sc), fill=(252, 254, 255, ma))
                bx, by = mcx + ux * (mrad * 0.56) * sc, mcy + uy * (mrad * 0.56) * sc
                for side in (-1.0, 1.0):
                    ba = a_k + side * (math.pi / 3.0)
                    bp1 = (bx + math.cos(ba) * (mrad * 0.35) * sc, by + math.sin(ba) * (mrad * 0.35) * sc)
                    d.polygon(_taper_poly((bx, by), bp1, 0.85 * sc, 0.35 * sc), fill=(248, 253, 255, int(ma * 0.82)))

        return im

    def _render_wind_powder_hr() -> Image.Image:
        """Tile (1,1): Delicate fine winter wind-powder ice crystal (irregular crystalline glint + soft micro-halo)."""
        S = 1024
        sc = S / 256.0
        cx, cy = S * 0.5, S * 0.5
        im = Image.new("RGBA", (S, S), (235, 246, 255, 0))
        d = ImageDraw.Draw(im, "RGBA")

        # Soft atmospheric icy micro-halo behind the wind-powder crystal
        yy_w, xx_w = np.mgrid[0:S, 0:S].astype(np.float32)
        rw_n = np.hypot(xx_w - cx, yy_w - cy) / (82.0 * sc)
        halo_a = np.power(np.clip(1.0 - rw_n, 0.0, 1.0), 2.5) * 92.0
        halo_arr = np.zeros((S, S, 4), dtype=np.uint8)
        halo_arr[..., 0] = 228
        halo_arr[..., 1] = 242
        halo_arr[..., 2] = 255
        halo_arr[..., 3] = np.clip(halo_a, 0, 255).astype(np.uint8)
        halo_im = Image.fromarray(halo_arr, "RGBA")

        # Irregular delicate ice-prism shard (translucent soft crystalline facets)
        shard_angles = [
            (-0.38, 34.0), (0.66, 21.0), (1.70, 29.0),
            (2.76, 36.0), (3.84, 20.0), (4.90, 27.0),
        ]
        outer_pts = [(cx + math.cos(a) * r * sc, cy + math.sin(a) * r * sc) for a, r in shard_angles]
        inner_pts = [(cx + math.cos(a + 0.10) * (r * 0.56) * sc, cy + math.sin(a + 0.10) * (r * 0.56) * sc) for a, r in shard_angles]
        d.polygon(outer_pts, fill=(230, 243, 255, 138))
        d.polygon(inner_pts, fill=(246, 252, 255, 212))

        # Delicate crisp asymmetrical crystalline glint rays (6 uneven needles)
        glint_rays = [
            (-0.38, 56.0, 2.0), (2.76, 54.0, 2.0),
            (1.18, 42.0, 1.6), (4.32, 44.0, 1.6),
            (0.42, 30.0, 1.1), (3.56, 28.0, 1.1),
        ]
        for ga, glen, gw in glint_rays:
            ux, uy = math.cos(ga), math.sin(ga)
            p1 = (cx + ux * glen * sc, cy + uy * glen * sc)
            d.polygon(_taper_poly((cx, cy), p1, gw * sc, 0.30 * sc, tip_ext=4.0 * sc), fill=(248, 253, 255, 224))

        # Bright ice glint pinpoint center
        d.ellipse([cx - 9.0 * sc, cy - 9.0 * sc, cx + 9.0 * sc, cy + 9.0 * sc], fill=(255, 255, 255, 246))

        # 2 tiny accompanying drifting wind-powder micro-crystals for atmospheric flurry richness
        for ox, oy, mrad in ((-40.0, 26.0, 7.5), (38.0, -28.0, 6.5)):
            mx, my = cx + ox * sc, cy + oy * sc
            d.polygon(_hex_pts(mx, my, mrad * sc, rot=0.4), fill=(238, 248, 255, 155))
            d.ellipse([mx - mrad * 0.45 * sc, my - mrad * 0.45 * sc, mx + mrad * 0.45 * sc, my + mrad * 0.45 * sc], fill=(254, 255, 255, 224))

        crisp = _add_frost_glow(im, blur_r=18.0, glow_strength=0.45, pad_r=102.0 * sc)
        return Image.alpha_composite(halo_im, crisp)

    t00_hr = _render_dendrite_hr()
    t10_hr = _render_hex_plate_hr()
    t01_hr = _render_snow_puff_hr()
    t11_hr = _render_wind_powder_hr()

    # Assemble 512x512 2x2 snowflake sprite sheet (each tile 256x256, zero inter-tile bleed)
    sheet = Image.new("RGBA", (512, 512), (240, 248, 255, 0))
    sheet.paste(t00_hr.resize((256, 256), Image.Resampling.LANCZOS), (0, 0))
    sheet.paste(t10_hr.resize((256, 256), Image.Resampling.LANCZOS), (256, 0))
    sheet.paste(t01_hr.resize((256, 256), Image.Resampling.LANCZOS), (0, 256))
    sheet.paste(t11_hr.resize((256, 256), Image.Resampling.LANCZOS), (256, 256))
    sheet.save(os.path.join(TEX_DIR, "fx_snowflake_sheet.png"))

    # Upgrade single-texture fallback fx_snowflake.png (128x128 RGBA) to match the detailed dendritic crystal
    t00_hr.resize((128, 128), Image.Resampling.LANCZOS).save(os.path.join(TEX_DIR, "fx_snowflake.png"))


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


def gen_lg_gram_textures() -> None:
    """Generate crisp 16:10 LG Gram maker laptop screen (SlimeVR firmware + 3D Slicer UI) and minimalist pearl-white 'gram' lid."""
    # 1. LG Gram 16:10 Maker Workstation Display (1024x640)
    w, h = 1024, 640
    scr = Image.new("RGBA", (w, h), (18, 22, 30, 255))
    d = ImageDraw.Draw(scr)
    # Subtle soft coastal-twilight desktop backdrop gradient behind dark app windows
    for y in range(h):
        t = y / float(h)
        d.line([(0, y), (w, y)], fill=(int(18 + 14 * t), int(22 + 16 * t), int(34 + 22 * t), 255))

    # Left App Window: 3D Print Slicer Preview (Bambu Studio style dark UI)
    d.rounded_rectangle([24, 22, 560, 580], radius=12, fill=(24, 27, 34, 248), outline=(58, 66, 82, 255), width=2)
    d.rectangle([26, 24, 558, 56], fill=(32, 36, 46, 255))
    d.text((42, 31), "Slicer Studio  ·  babble_mount_q3.3mf", fill=(216, 226, 240, 255), font=load_font(16, True))
    # Build plate isometric grid + glowing sliced model preview
    cx, cy = 292, 340
    plate = [(cx, cy - 115), (cx + 185, cy - 10), (cx, cy + 95), (cx - 185, cy - 10)]
    d.polygon(plate, fill=(32, 38, 48, 255), outline=(74, 152, 214, 230))
    for k in range(1, 6):
        f = k / 6.0
        p1 = (int(cx - 185 * (1 - f)), int(cy - 10 - 105 * f))
        p2 = (int(cx + 185 * f), int(cy + 95 - 105 * f))
        d.line([p1, p2], fill=(54, 66, 84, 180), width=1)
        q1 = (int(cx + 185 * (1 - f)), int(cy - 10 - 105 * f))
        q2 = (int(cx - 185 * f), int(cy + 95 - 105 * f))
        d.line([q1, q2], fill=(54, 66, 84, 180), width=1)
    # Sliced orange/teal toolpath arc model on plate
    d.rounded_rectangle([cx - 56, cy - 68, cx + 56, cy + 6], radius=18, fill=(58, 178, 132, 235), outline=(232, 248, 240, 255), width=3)
    for ly in range(cy - 56, cy, 8):
        d.line([(cx - 48, ly), (cx + 48, ly)], fill=(238, 168, 72, 210), width=2)
    d.rounded_rectangle([42, 488, 542, 562], radius=8, fill=(30, 35, 44, 255), outline=(54, 64, 78, 255), width=1)
    d.text((58, 500), "Layer 142 / 210  ·  PLA Matte  ·  215°C / 60°C", fill=(182, 224, 200, 255), font=load_font(15, True))
    d.rounded_rectangle([58, 532, 522, 548], radius=6, fill=(44, 52, 64, 255))
    d.rounded_rectangle([58, 532, 376, 548], radius=6, fill=(68, 198, 146, 255))

    # Right App Window: Firmware & IMU Serial Console (VS Code / SlimeVR)
    d.rounded_rectangle([578, 22, 1000, 580], radius=12, fill=(20, 23, 30, 250), outline=(58, 66, 82, 255), width=2)
    d.rectangle([580, 24, 998, 56], fill=(30, 34, 44, 255))
    d.text((596, 31), "Tracker Firmware  ·  COM4 115200", fill=(188, 206, 236, 255), font=load_font(16, True))
    lines = [
        ("[OK] BNO085 IMU initialized @ 400kHz", (102, 218, 154)),
        ("[OK] WiFi mesh connected (-46 dBm)", (102, 218, 154)),
        ("     Battery: 4.14V (94%)  Temp: 31.2C", (184, 200, 222)),
        ("[OK] Tracker #1 Chest   Calibrated", (142, 206, 248)),
        ("[OK] Tracker #2 Waist   Calibrated", (142, 206, 248)),
        ("[OK] Tracker #3 Left    Calibrated", (142, 206, 248)),
        ("[OK] Tracker #4 Right   Calibrated", (142, 206, 248)),
        ("[INFO] Babble IR Cam 120fps streaming", (242, 198, 118)),
        ("     Quat: [0.998, 0.012, -0.041, 0.02]", (166, 178, 198)),
        ("     Latency: 3.4 ms   Packet loss: 0%", (166, 178, 198)),
        ("> ready for calibration_", (226, 234, 248)),
    ]
    for idx, (txt, col) in enumerate(lines):
        d.text((598, 76 + idx * 34), txt, fill=(*col, 255), font=load_font(15, idx < 2))

    # Bottom Modern Centered Taskbar
    d.rectangle([0, 596, w, h], fill=(16, 19, 26, 246))
    for i, ic in enumerate([(82, 168, 246), (110, 212, 158), (240, 174, 86), (168, 134, 232), (224, 108, 118)]):
        bx = 420 + i * 38
        d.rounded_rectangle([bx, 606, bx + 24, 630], radius=5, fill=(*ic, 235))
    d.text((926, 610), "17:48", fill=(214, 222, 236, 255), font=load_font(15, True))
    scr.save(os.path.join(TEX_DIR, "lg_gram_screen.png"))

    # 2. LG Gram Pearl-White Lid with Signature Minimalist Metallic 'gram' Typography (512x320)
    lid = Image.new("RGBA", (512, 320), (236, 237, 240, 255))
    ld = ImageDraw.Draw(lid)
    # Subtle matte magnesium micro-gradient
    for y in range(320):
        v = int(238 - 8 * (y / 320.0))
        ld.line([(0, y), (512, y)], fill=(v, v + 1, v + 3, 255))
    f_gram = load_font(44, False)
    ld.text((204, 134), "gram", fill=(166, 170, 178, 255), font=f_gram)
    lid.save(os.path.join(TEX_DIR, "lg_gram_lid.png"))


def gen_modern_furniture_textures() -> None:
    """Generate distinct modern Korean architectural furniture finishes to contrast with the honey-oak floor."""
    rng = random.Random(5512)

    # 1. Silky Matte Warm Cashmere-Cream Cabinet Lacquer (붙박이장·계단수납·복층 파시아)
    w = 512
    cash = Image.new("RGBA", (w, w), (235, 230, 221, 255))
    cpx = cash.load()
    for y in range(w):
        for x in range(w):
            n = rng.randint(-3, 3) + int(2.0 * math.sin(y * 0.05 + x * 0.03))
            cpx[x, y] = (min(255, 235 + n), min(255, 230 + n), min(255, 221 + n), 255)
    cash.save(os.path.join(TEX_DIR, "furn_cashmere_matte.png"))

    # 2. Rich Fine-Grained Deep Smoked Espresso Walnut Veneer (데스크·작업대·TV 거실장 — ZERO floor plank seams!)
    wal = Image.new("RGBA", (w, w), (68, 48, 36, 255))
    wpx = wal.load()
    for y in range(w):
        for x in range(w):
            u, v = x / float(w) * 6.283185, y / float(w) * 6.283185
            grain = (
                12.0 * math.sin(v * 26.0 + 1.8 * math.sin(u * 2.0 + v * 3.0))
                + 6.0 * math.sin(v * 64.0 + u * 4.0)
                + rng.randint(-4, 4)
            )
            r = max(24, min(140, int(74 + grain * 0.85)))
            g = max(18, min(115, int(52 + grain * 0.65)))
            b = max(14, min(95,  int(39 + grain * 0.50)))
            wpx[x, y] = (r, g, b, 255)
    wal = make_seamless_2d(wal, blend_frac=0.06)
    wal.save(os.path.join(TEX_DIR, "furn_smoked_walnut.png"))

    # 3. Calm Modern Korean Matte Sage-Greige Cabinetry (주방 아일랜드·하부장 — LG 워시타워와 조화!)
    sage = Image.new("RGBA", (w, w), (154, 163, 149, 255))
    spx = sage.load()
    for y in range(w):
        for x in range(w):
            n = rng.randint(-3, 3) + int(2.0 * math.cos(x * 0.04))
            spx[x, y] = (max(0, min(255, 154 + n)), max(0, min(255, 163 + n)), max(0, min(255, 149 + n)), 255)
    sage.save(os.path.join(TEX_DIR, "furn_sage_matte.png"))

    # 4. Warm Cream Korean Engineered Quartz / Micro-Terrazzo Stone Countertop (아일랜드 식탁·TV장 상판)
    ter = Image.new("RGBA", (w, w), (236, 233, 226, 255))
    td = ImageDraw.Draw(ter)
    chips = [(202, 196, 186), (176, 170, 162), (146, 142, 136), (218, 212, 200), (192, 176, 158)]
    for _ in range(420):
        cx_t, cy_t = rng.randint(0, w - 1), rng.randint(0, w - 1)
        rx_t, ry_t = rng.randint(2, 6), rng.randint(2, 5)
        col_t = chips[rng.randrange(len(chips))]
        td.ellipse([cx_t - rx_t, cy_t - ry_t, cx_t + rx_t, cy_t + ry_t], fill=(*col_t, 220))
    ter = make_seamless_2d(ter, blend_frac=0.05)
    ter.save(os.path.join(TEX_DIR, "furn_terrazzo_top.png"))


def _tile_noise(n: int, rng, sx: float, sy: float, power: float = 1.6):
    """Seamless (periodic) anisotropic power-law noise in [0,1] via FFT filtering. sx/sy = cutoff cycles per tile."""
    import numpy as np
    wn = rng.standard_normal((n, n))
    fy = np.fft.fftfreq(n)[:, None] * n
    fx = np.fft.fftfreq(n)[None, :] * n
    amp = 1.0 / np.power(1.0 + (fx / max(sx, 0.5)) ** 2 + (fy / max(sy, 0.5)) ** 2, power * 0.5)
    amp[0, 0] = 0.0
    out = np.real(np.fft.ifft2(np.fft.fft2(wn) * amp))
    lo, hi = np.percentile(out, 0.5), np.percentile(out, 99.5)
    return np.clip((out - lo) / max(hi - lo, 1e-9), 0.0, 1.0)


def _smooth(x, a: float, b: float):
    import numpy as np
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def gen_realistic_coastal_textures() -> None:
    """Generate crisp seamless 512px weathered marine concrete (tetrapods/slipway) and Jeju eulalia straw thatch."""
    import numpy as np
    n = 512
    rng = np.random.default_rng(20260611)

    # 1. Weathered marine concrete: beige-grey aggregate, salt staining, dark green-brown sea-moss specks
    mottle = _tile_noise(n, rng, 5, 5, 1.8)
    mid = _tile_noise(n, rng, 24, 24, 1.2)
    fine = _tile_noise(n, rng, 160, 160, 0.4)
    pits = _tile_noise(n, rng, 90, 90, 0.6)
    base = np.array([150.0, 146.0, 136.0])
    lum = 0.80 + 0.32 * mottle + 0.16 * (mid - 0.5) + 0.20 * (fine - 0.5)
    img = base[None, None, :] * lum[..., None]
    # aggregate pebbles: bright/dark rounded chips
    agg = _tile_noise(n, rng, 55, 55, 0.9)
    chip_hi = _smooth(agg, 0.74, 0.80)
    chip_lo = _smooth(1.0 - agg, 0.76, 0.82)
    img += chip_hi[..., None] * np.array([22.0, 20.0, 14.0]) - chip_lo[..., None] * np.array([34.0, 33.0, 30.0])
    # air-void pits
    pit = _smooth(pits, 0.86, 0.93)
    img *= (1.0 - 0.45 * pit)[..., None]
    # salt staining: pale vertical-biased streaks
    salt_n = _tile_noise(n, rng, 40, 5, 1.4)
    salt = _smooth(salt_n, 0.58, 0.82) * (0.5 + 0.5 * mid)
    img = img * (1.0 - 0.55 * salt[..., None]) + 0.55 * salt[..., None] * np.array([214.0, 210.0, 198.0])
    # rust-brown tide-line tint
    tide = _smooth(_tile_noise(n, rng, 3, 8, 1.6), 0.62, 0.9) * 0.22
    img = img * (1.0 - tide[..., None]) + tide[..., None] * np.array([128.0, 104.0, 82.0])
    # sea-moss / algae speckles
    moss_zone = _smooth(_tile_noise(n, rng, 6, 6, 1.8), 0.50, 0.85)
    moss_spk = _smooth(_tile_noise(n, rng, 120, 120, 0.5), 0.60, 0.78)
    moss_bld = _smooth(_tile_noise(n, rng, 28, 28, 1.0), 0.66, 0.84)
    moss = np.clip(moss_zone * np.maximum(moss_spk * 0.9, moss_bld * 0.7), 0, 1)
    moss_col = np.array([58.0, 72.0, 38.0]) + (mid[..., None] - 0.5) * np.array([30.0, 18.0, 16.0])
    img = img * (1.0 - 0.80 * moss[..., None]) + 0.80 * moss[..., None] * moss_col
    Image.fromarray(np.clip(img, 0, 255).astype(np.uint8), "RGB").convert("RGBA").save(
        os.path.join(TEX_DIR, "coastal_ttp_concrete.png"))

    # 2. Jeju dried eulalia (mooksae) thatch: layered bundles, fibrous vertical strands, weathered streaks
    strand = _tile_noise(n, rng, 200, 4, 0.7)       # thin vertical fibres
    strand2 = _tile_noise(n, rng, 90, 7, 0.8)       # coarser reed clusters
    streak = _tile_noise(n, rng, 10, 3, 1.5)        # large weathering streaks
    tone = _tile_noise(n, rng, 6, 6, 1.6)
    yy = np.arange(n)[:, None] * np.ones((1, n))
    xx = np.ones((n, 1)) * np.arange(n)[None, :]
    layer_h = 64.0
    # slightly wavy course boundaries (whole waves per tile -> seamless)
    wave = 3.5 * np.sin(2 * np.pi * xx / n * 3.0 + 1.3) + 2.0 * np.sin(2 * np.pi * xx / n * 7.0)
    ly = np.mod(yy + wave, layer_h) / layer_h       # 0 top .. 1 bottom of each course
    layer_id = np.floor((yy + wave) / layer_h)
    layer_shift = np.sin(layer_id * 12.9898) * 0.5  # per-course tone variation
    cast = np.exp(-ly * 9.0) * 0.55                 # shadow under overlapping course above
    butt = _smooth(ly, 0.90, 0.99) * 0.35           # lit trimmed butt ends
    fib = 0.55 * strand + 0.45 * strand2
    gold = np.array([204.0, 158.0, 84.0])
    dark = np.array([104.0, 72.0, 38.0])
    silver = np.array([172.0, 158.0, 128.0])
    t = np.clip(0.25 + 0.95 * (fib - 0.35) + 0.30 * (tone - 0.5) + 0.14 * layer_shift, 0, 1)
    col = dark[None, None, :] * (1 - t[..., None]) + gold[None, None, :] * t[..., None]
    wk = _smooth(streak, 0.60, 0.88) * 0.55         # weathered grey-silver streaks
    col = col * (1 - wk[..., None]) + silver[None, None, :] * wk[..., None] * (0.7 + 0.5 * strand[..., None])
    dk = _smooth(1.0 - streak, 0.68, 0.92) * 0.35   # damp dark streaks
    col *= (1.0 - dk)[..., None]
    col *= (1.0 - cast + butt)[..., None]
    gap = _smooth(1.0 - strand, 0.72, 0.95) * 0.35  # dark gaps between fibres
    col *= (1.0 - gap)[..., None]
    Image.fromarray(np.clip(col, 0, 255).astype(np.uint8), "RGB").convert("RGBA").save(
        os.path.join(TEX_DIR, "jeju_straw_thatch.png"))


def gen_starry_blackout_curtain() -> None:
    """Generate seamless 1024x1024 matte black blackout curtain fabric with delicate gold & silver stars + crescent moons."""
    import numpy as np
    n = 1024
    rng = random.Random(20261124)
    np_rng = np.random.default_rng(20261124)

    # Deep matte woven blackout fabric base (subtle vertical warp & horizontal weft linen grain)
    warp = _tile_noise(n, np_rng, 220, 12, 0.5)
    weft = _tile_noise(n, np_rng, 14, 220, 0.5)
    fold_subtle = _tile_noise(n, np_rng, 6, 3, 1.4)
    base = np.zeros((n, n, 3), dtype=np.float32)
    lum = 15.0 + 4.5 * warp + 3.5 * weft + 4.0 * (fold_subtle - 0.5)
    base[..., 0] = lum * 0.92
    base[..., 1] = lum * 0.95
    base[..., 2] = lum * 1.15
    img = Image.fromarray(np.clip(base, 6, 40).astype(np.uint8), "RGB").convert("RGBA")
    d = ImageDraw.Draw(img, "RGBA")

    def draw_star5(cx: float, cy: float, r_out: float, r_in: float, rot: float, fill):
        pts = []
        for k in range(10):
            ang = rot + k * math.pi / 5.0
            rad = r_out if (k % 2 == 0) else r_in
            pts.append((cx + math.cos(ang) * rad, cy + math.sin(ang) * rad))
        for ox in (-n, 0, n):
            for oy in (-n, 0, n):
                if -r_out <= cx + ox <= n + r_out and -r_out <= cy + oy <= n + r_out:
                    d.polygon([(px + ox, py + oy) for px, py in pts], fill=fill)

    def draw_sparkle4(cx: float, cy: float, r_out: float, r_in: float, fill):
        pts = []
        for k in range(8):
            ang = k * math.pi / 4.0
            rad = r_out if (k % 2 == 0) else r_in
            pts.append((cx + math.cos(ang) * rad, cy + math.sin(ang) * rad))
        for ox in (-n, 0, n):
            for oy in (-n, 0, n):
                if -r_out <= cx + ox <= n + r_out and -r_out <= cy + oy <= n + r_out:
                    d.polygon([(px + ox, py + oy) for px, py in pts], fill=fill)

    def draw_crescent(cx: float, cy: float, rad: float, rot: float, fill):
        # Soft vector crescent moon built from outer arc minus offset inner circle on a temp patch
        sz = int(rad * 4) + 6
        patch = Image.new("RGBA", (sz, sz), (0, 0, 0, 0))
        pd = ImageDraw.Draw(patch)
        mid = sz * 0.5
        pd.ellipse([mid - rad, mid - rad, mid + rad, mid + rad], fill=fill)
        dx_c = math.cos(rot) * rad * 0.44
        dy_c = math.sin(rot) * rad * 0.44
        pd.ellipse([mid + dx_c - rad * 0.88, mid + dy_c - rad * 0.88, mid + dx_c + rad * 0.88, mid + dy_c + rad * 0.88], fill=(0, 0, 0, 0))
        for ox in (-n, 0, n):
            for oy in (-n, 0, n):
                px, py = int(cx + ox - mid), int(cy + oy - mid)
                if -sz <= px <= n and -sz <= py <= n:
                    img.alpha_composite(patch, (px, py))

    palette = [
        (246, 224, 154, 245),  # warm champagne gold
        (235, 206, 128, 235),  # antique foil gold
        (236, 240, 248, 225),  # crisp starlight silver
        (252, 242, 204, 235),  # soft cream starlight
    ]

    # Subtle sparse stardust pinpricks (refined, uncluttered modern blackout curtain density!)
    for _ in range(110):
        sx, sy = rng.uniform(0, n), rng.uniform(0, n)
        sr = rng.uniform(0.9, 2.0)
        col = palette[rng.randrange(len(palette))]
        c_dim = (col[0], col[1], col[2], rng.randint(90, 175))
        d.ellipse([sx - sr, sy - sr, sx + sr, sy + sr], fill=c_dim)

    # Tasteful sparse 4-point sparkle stars
    for _ in range(28):
        sx, sy = rng.uniform(0, n), rng.uniform(0, n)
        ro = rng.uniform(5.5, 11.5)
        col = palette[rng.randrange(len(palette))]
        draw_sparkle4(sx, sy, ro, ro * 0.24, (col[0], col[1], col[2], 215))

    # Tasteful sparse 5-point foil-printed stars
    for _ in range(22):
        sx, sy = rng.uniform(0, n), rng.uniform(0, n)
        ro = rng.uniform(6.0, 12.5)
        rot = rng.uniform(0, 6.283)
        col = palette[rng.randrange(len(palette))]
        draw_star5(sx, sy, ro, ro * 0.42, rot, (col[0], col[1], col[2], 220))

    # Occasional slender crescent moons
    for _ in range(6):
        sx, sy = rng.uniform(0, n), rng.uniform(0, n)
        rm = rng.uniform(10.0, 15.5)
        rot = rng.uniform(-0.8, 0.8)
        draw_crescent(sx, sy, rm, rot, (240, 218, 148, 215))

    img.save(os.path.join(TEX_DIR, "curtain_black_stars.png"))


def gen_homelab_and_jeju_shop_textures() -> None:
    """Generate 3xGPU + Synology NAS portable monitor dashboard and authentic Jeju convenience store / local mart signs."""
    # 1. Portable Monitor on 3xGPU Workstation Server: Dark-Mode nvtop + Synology DSM Telemetry (768x480)
    w, h = 768, 480
    mon = Image.new("RGBA", (w, h), (13, 16, 22, 255))
    d = ImageDraw.Draw(mon, "RGBA")
    f_hd = load_font(18, True)
    f_sm = load_font(14, False)
    f_xs = load_font(12, False)
    d.rectangle([0, 0, w, 36], fill=(22, 27, 38, 255))
    d.text((16, 8), "JEJU-AI-NODE-01  |  3x RTX 4090 WORKSTATION  +  SYNOLOGY DS923+", fill=(166, 224, 245, 255), font=f_hd)
    # 3 GPU Telemetry Cards
    gpu_stats = [
        ("GPU 0  RTX 4090 24GB", 86, 68, "21.4 / 24.0 GB", "342W", (82, 218, 148)),
        ("GPU 1  RTX 4090 24GB", 92, 71, "22.1 / 24.0 GB", "368W", (94, 186, 248)),
        ("GPU 2  RTX 4090 24GB", 78, 65, "19.8 / 24.0 GB", "318W", (242, 182, 86)),
    ]
    for gi, (gname, util, temp, vram, pwr, col) in enumerate(gpu_stats):
        y0 = 52 + gi * 94
        d.rounded_rectangle([18, y0, 486, y0 + 82], radius=8, fill=(21, 26, 36, 255), outline=(44, 54, 72, 255), width=2)
        d.text((32, y0 + 10), gname, fill=(232, 238, 248, 255), font=f_sm)
        d.text((312, y0 + 10), f"{temp}°C  |  {pwr}", fill=(246, 198, 122, 255), font=f_sm)
        # Util bar
        d.text((32, y0 + 36), f"UTIL {util}%", fill=(170, 182, 200, 255), font=f_xs)
        d.rounded_rectangle([110, y0 + 38, 466, y0 + 50], radius=4, fill=(34, 42, 56, 255))
        d.rounded_rectangle([110, y0 + 38, 110 + int(3.56 * util), y0 + 50], radius=4, fill=(*col, 245))
        # VRAM bar
        d.text((32, y0 + 56), f"VRAM {vram}", fill=(170, 182, 200, 255), font=f_xs)
        d.rounded_rectangle([205, y0 + 58, 466, y0 + 68], radius=4, fill=(34, 42, 56, 255))
        d.rounded_rectangle([205, y0 + 58, 205 + int(2.61 * (util - 4)), y0 + 68], radius=4, fill=(172, 134, 242, 235))

    # Right Pane: Synology NAS 4-Bay RAID Status + Live Throughput Sparkline
    d.rounded_rectangle([504, 52, 750, 322], radius=8, fill=(21, 26, 36, 255), outline=(44, 54, 72, 255), width=2)
    d.text((520, 64), "SYNOLOGY DSM 7.2", fill=(122, 224, 168, 255), font=f_sm)
    d.text((520, 88), "SHR-1  48.2 / 64.0 TB  OK", fill=(216, 224, 236, 255), font=f_xs)
    for bi in range(4):
        by = 114 + bi * 32
        d.rounded_rectangle([520, by, 734, by + 24], radius=4, fill=(30, 38, 50, 255))
        d.ellipse([528, by + 7, 538, by + 17], fill=(78, 234, 138, 255))
        d.text((546, by + 4), f"Bay {bi+1}  16TB  34°C  HEALTHY", fill=(208, 218, 232, 255), font=f_xs)
    d.text((520, 254), "10GbE LAN  412 MB/s", fill=(116, 198, 248, 255), font=f_xs)
    # Mini waveform
    pts_w = [(520 + i * 15, 298 - int(18 * (0.5 + 0.45 * math.sin(i * 0.9)))) for i in range(15)]
    d.line(pts_w, fill=(96, 214, 164, 255), width=2)

    # Bottom Console Log
    d.rounded_rectangle([18, 342, 750, 462], radius=8, fill=(14, 18, 26, 255), outline=(40, 50, 66, 255), width=1)
    logs = [
        "[11:18:02] vLLM / ComfyUI 3-GPU worker cluster online (NCCL NVLink/PCIe P2P OK)",
        "[11:18:05] Synology /volume1/datasets mounted via NFSv4.1 10GbE (0.4ms latency)",
        "[11:18:09] Thermal curve: Quiet Mode | Ambient 22.4C | All fans 1150 RPM",
        "[11:18:14] Backup snapshot synced -> JejuCozyLoft_World_Main (100% verified)",
    ]
    for li, ltxt in enumerate(logs):
        d.text((30, 354 + li * 25), ltxt, fill=(156, 196, 174, 245), font=f_xs)
    mon.save(os.path.join(TEX_DIR, "homelab_server_monitor.png"))

    # 2. Jeju Seaside 24h Convenience Store Illuminated Fascia Sign (768x192)
    cs = Image.new("RGBA", (768, 192), (242, 245, 248, 255))
    cd = ImageDraw.Draw(cs, "RGBA")
    cd.rectangle([0, 0, 768, 42], fill=(42, 168, 92, 255))       # fresh green top band
    cd.rectangle([0, 150, 768, 192], fill=(104, 62, 168, 255))   # iconic Korean violet-purple bottom band
    cd.rounded_rectangle([32, 54, 146, 138], radius=18, fill=(104, 62, 168, 255))
    cd.text((52, 72), "24", fill=(255, 255, 255, 255), font=load_font(46, True))
    cd.text((174, 66), "JEJU MART 24", fill=(36, 46, 62, 255), font=load_font(44, True))
    cd.text((536, 76), "COFFEE · ICE", fill=(42, 152, 86, 255), font=load_font(26, True))
    cs.save(os.path.join(TEX_DIR, "conv_store_sign.png"))

    # 3. Cozy Jeju Neighborhood Local Mart Sign (512x160)
    lm = Image.new("RGBA", (512, 160), (246, 238, 220, 255))
    ld = ImageDraw.Draw(lm, "RGBA")
    ld.rectangle([0, 0, 512, 24], fill=(224, 114, 34, 255))      # Jeju tangerine orange stripe
    ld.rectangle([0, 136, 512, 160], fill=(38, 118, 164, 255))   # Jeju ocean blue stripe
    ld.text((42, 46), "JEJU LOCAL MART", fill=(42, 34, 28, 255), font=load_font(38, True))
    ld.text((118, 96), "FRESH CITRUS · GROCERY", fill=(186, 92, 26, 255), font=load_font(20, True))
    lm.save(os.path.join(TEX_DIR, "local_mart_sign.png"))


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
    gen_lg_gram_textures()
    gen_modern_furniture_textures()
    gen_realistic_coastal_textures()
    gen_starry_blackout_curtain()
    gen_homelab_and_jeju_shop_textures()
    print("[generate_hw_textures] Built all textures, skyboxes, particles, appliance UIs, parcels, cinema outdoor, LG Gram, modern furniture, starry blackout curtain, homelab & Jeju shop signs in", TEX_DIR)


if __name__ == "__main__":
    main()
