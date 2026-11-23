"""Fetch CC0 Poly Haven textures, OFL Korean font, and generate stylized PNG textures."""

import json
import math
import os
import struct
import urllib.request
import zlib

PROJ_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
RAW_TEX_DIR = os.path.join(PROJ_ROOT, "BlenderSource", "RawTextures")
OUT_TEX_DIR = os.path.join(PROJ_ROOT, "Assets", "JejuCozyLoft", "Textures")
OUT_FONT_DIR = os.path.join(PROJ_ROOT, "Assets", "JejuCozyLoft", "Fonts")

HEADERS = {"User-Agent": "JejuCozyLoft-Builder/1.0"}

POLYHAVEN_TEXTURES = {
    "laminate_floor_02": "floor_wood",
    "brown_planks_09": "deck_wood",
    "clay_plaster": "wall_plaster",
    "coral_stone_wall": "jeju_basalt",
    "poly_wool_herringbone": "woven_fabric",
    "clay_roof_tiles": "roof_tiles",
}

FONT_CANDIDATES = [
    (
        "NanumGothic-Regular.ttf",
        [
            "https://github.com/google/fonts/raw/main/ofl/nanumgothic/NanumGothic-Regular.ttf",
            "https://cdn.jsdelivr.net/gh/google/fonts@main/ofl/nanumgothic/NanumGothic-Regular.ttf",
        ],
    ),
    (
        "NanumGothic-Bold.ttf",
        [
            "https://github.com/google/fonts/raw/main/ofl/nanumgothic/NanumGothic-Bold.ttf",
            "https://cdn.jsdelivr.net/gh/google/fonts@main/ofl/nanumgothic/NanumGothic-Bold.ttf",
        ],
    ),
]


def download_bytes(url: str) -> bytes:
    req = urllib.request.Request(url, headers=HEADERS)
    with urllib.request.urlopen(req, timeout=30) as resp:
        return resp.read()


def write_png(path: str, width: int, height: int, pixels_rgb: bytearray) -> None:
    """Write an uncompressed/zlib-compressed 24-bit RGB PNG using stdlib only."""
    raw_rows = bytearray()
    stride = width * 3
    for y in range(height):
        raw_rows.append(0)
        start = y * stride
        raw_rows.extend(pixels_rgb[start : start + stride])

    def chunk(tag: bytes, data: bytes) -> bytes:
        crc = zlib.crc32(tag + data) & 0xFFFFFFFF
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", crc)

    ihdr = struct.pack(">IIBBBBB", width, height, 8, 2, 0, 0, 0)
    idat = zlib.compress(bytes(raw_rows), level=6)
    png_bytes = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", ihdr) + chunk(b"IDAT", idat) + chunk(b"IEND", b"")
    with open(path, "wb") as f:
        f.write(png_bytes)


def clamp_byte(v: float) -> int:
    return max(0, min(255, int(v)))


def draw_rect(buf: bytearray, w: int, h: int, x0: int, y0: int, x1: int, y1: int, col: tuple[int, int, int]) -> None:
    x0, x1 = max(0, x0), min(w, x1)
    y0, y1 = max(0, y0), min(h, y1)
    r, g, b = col
    for y in range(y0, y1):
        row = y * w * 3
        for x in range(x0, x1):
            idx = row + x * 3
            buf[idx] = r
            buf[idx + 1] = g
            buf[idx + 2] = b


def draw_circle(buf: bytearray, w: int, h: int, cx: float, cy: float, radius: float, col: tuple[int, int, int]) -> None:
    r2 = radius * radius
    x0, x1 = max(0, int(cx - radius - 1)), min(w, int(cx + radius + 2))
    y0, y1 = max(0, int(cy - radius - 1)), min(h, int(cy + radius + 2))
    r, g, b = col
    for y in range(y0, y1):
        dy = y - cy
        row = y * w * 3
        for x in range(x0, x1):
            dx = x - cx
            if dx * dx + dy * dy <= r2:
                idx = row + x * 3
                buf[idx] = r
                buf[idx + 1] = g
                buf[idx + 2] = b


def fetch_polyhaven() -> None:
    os.makedirs(RAW_TEX_DIR, exist_ok=True)
    os.makedirs(OUT_TEX_DIR, exist_ok=True)
    for asset_id, prefix in POLYHAVEN_TEXTURES.items():
        print(f"[PolyHaven] Fetching {asset_id} -> {prefix}_*")
        meta = json.loads(download_bytes(f"https://api.polyhaven.com/files/{asset_id}").decode("utf-8"))
        raw_sub = os.path.join(RAW_TEX_DIR, asset_id)
        os.makedirs(raw_sub, exist_ok=True)

        map_specs = [
            ("Diffuse", "diff"),
            ("nor_gl", "norm"),
            ("Rough", "rough"),
        ]
        for api_key, suffix in map_specs:
            block = meta.get(api_key, {}).get("1k", {})
            chosen = block.get("jpg") or block.get("png")
            if not chosen:
                print(f"  WARN: missing {api_key} 1k for {asset_id}")
                continue
            url = chosen["url"]
            ext = os.path.splitext(url)[1].lower() or ".jpg"
            raw_path = os.path.join(raw_sub, f"{prefix}_{suffix}{ext}")
            out_path = os.path.join(OUT_TEX_DIR, f"{prefix}_{suffix}{ext}")
            if not os.path.exists(raw_path) or os.path.getsize(raw_path) < 10000:
                data = download_bytes(url)
                with open(raw_path, "wb") as f:
                    f.write(data)
            with open(raw_path, "rb") as src, open(out_path, "wb") as dst:
                dst.write(src.read())
            print(f"  saved {os.path.basename(out_path)} ({os.path.getsize(out_path) // 1024} KB)")


def generate_stylized_textures() -> None:
    os.makedirs(OUT_TEX_DIR, exist_ok=True)

    # 1. Warm handmade hanji mulberry paper (512x512)
    w, h = 512, 512
    buf = bytearray(w * h * 3)
    for y in range(h):
        for x in range(w):
            v = math.sin(x * 0.13 + y * 0.05) * 3.5 + math.cos(y * 0.19 - x * 0.07) * 3.5
            fiber = ((x * 37 + y * 91) % 19) * 0.55
            r = clamp_byte(244 - fiber * 0.6 + v)
            g = clamp_byte(234 - fiber * 0.7 + v)
            b = clamp_byte(210 - fiber * 0.8 + v)
            idx = (y * w + x) * 3
            buf[idx], buf[idx + 1], buf[idx + 2] = r, g, b
    write_png(os.path.join(OUT_TEX_DIR, "hanji_paper_diff.png"), w, h, buf)

    # 2. Main 16:9 curved monitor UI (512x288): cozy Jeju sunset wallpaper + dark VRChat overlay
    mw, mh = 512, 288
    mbuf = bytearray(mw * mh * 3)
    for y in range(mh):
        t = y / float(mh - 1)
        # Warm twilight sky gradient
        r = clamp_byte(48 + 165 * (t ** 1.3))
        g = clamp_byte(46 + 98 * (t ** 1.2))
        b = clamp_byte(88 + 42 * (1.0 - t))
        for x in range(mw):
            idx = (y * mw + x) * 3
            mbuf[idx], mbuf[idx + 1], mbuf[idx + 2] = r, g, b
    # Distant Jeju Oreum silhouette & dark ocean
    draw_circle(mbuf, mw, mh, 320, 145, 28, (255, 210, 130))
    for x in range(mw):
        ridge = int(175 - 32 * math.exp(-((x - 310) / 85.0) ** 2) - 18 * math.exp(-((x - 160) / 60.0) ** 2))
        for y in range(ridge, mh):
            idx = (y * mw + x) * 3
            if y > 210:
                mbuf[idx], mbuf[idx + 1], mbuf[idx + 2] = 28, 34, 48
            else:
                mbuf[idx], mbuf[idx + 1], mbuf[idx + 2] = 44, 38, 56
    # Cozy dark translucent desktop cards (Discord/VRChat friend list + media bar)
    draw_rect(mbuf, mw, mh, 18, 20, 152, 248, (26, 28, 36))
    draw_rect(mbuf, mw, mh, 28, 34, 140, 50, (226, 138, 72))
    for i in range(6):
        yy = 66 + i * 28
        draw_circle(mbuf, mw, mh, 40, yy + 8, 8, (96, 185, 132) if i % 2 == 0 else (238, 168, 84))
        draw_rect(mbuf, mw, mh, 56, yy + 3, 134, yy + 13, (64, 68, 82))
    draw_rect(mbuf, mw, mh, 0, 260, mw, mh, (18, 20, 26))
    for i in range(5):
        draw_rect(mbuf, mw, mh, 180 + i * 32, 266, 202 + i * 32, 282, (82, 140, 205) if i == 1 else (58, 64, 78))
    write_png(os.path.join(OUT_TEX_DIR, "monitor_main_screen.png"), mw, mh, mbuf)

    # 3. Vertical side monitor UI (256x448): music waveform + FBT tracker battery cards
    sw, sh = 256, 448
    sbuf = bytearray(sw * sh * 3)
    draw_rect(sbuf, sw, sh, 0, 0, sw, sh, (22, 24, 32))
    draw_rect(sbuf, sw, sh, 16, 18, sw - 16, 150, (34, 38, 50))
    draw_circle(sbuf, sw, sh, 128, 76, 36, (238, 142, 62))
    draw_rect(sbuf, sw, sh, 32, 126, sw - 32, 136, (215, 160, 95))
    # Audio spectrum bars
    draw_rect(sbuf, sw, sh, 16, 166, sw - 16, 280, (30, 34, 46))
    for i in range(18):
        bh = int(18 + 62 * abs(math.sin(i * 0.65)))
        x0 = 26 + i * 11
        draw_rect(sbuf, sw, sh, x0, 262 - bh, x0 + 7, 262, (124, 194, 178))
    # VR Headset + 3 FBT tracker battery rows
    draw_rect(sbuf, sw, sh, 16, 296, sw - 16, sh - 18, (32, 36, 48))
    for i, pct in enumerate([0.92, 0.84, 0.78, 0.81]):
        yy = 314 + i * 28
        draw_rect(sbuf, sw, sh, 28, yy, 96, yy + 14, (64, 72, 92))
        fill_w = int(104 * pct)
        draw_rect(sbuf, sw, sh, 108, yy + 2, 108 + fill_w, yy + 12, (98, 206, 138))
    write_png(os.path.join(OUT_TEX_DIR, "monitor_side_screen.png"), sw, sh, sbuf)

    # 4. Minimalist Jeju wall poster art (384x512)
    pw, ph = 384, 512
    pbuf = bytearray(pw * ph * 3)
    draw_rect(pbuf, pw, ph, 0, 0, pw, ph, (242, 232, 214))
    draw_rect(pbuf, pw, ph, 26, 26, pw - 26, ph - 26, (250, 244, 234))
    # Sunset sky inside poster frame
    for y in range(44, 340):
        t = (y - 44) / 296.0
        r = clamp_byte(246 - 24 * t)
        g = clamp_byte(174 + 42 * (1 - t))
        b = clamp_byte(116 + 52 * (1 - t))
        draw_rect(pbuf, pw, ph, 44, y, pw - 44, y + 1, (r, g, b))
    draw_circle(pbuf, pw, ph, 248, 165, 42, (255, 226, 148))
    # Hallasan / Oreum silhouette & tangerine icon
    for x in range(44, pw - 44):
        ridge = int(285 - 75 * math.exp(-((x - 192) / 68.0) ** 2))
        draw_rect(pbuf, pw, ph, x, ridge, x + 1, 340, (48, 66, 78))
    # Sea band
    draw_rect(pbuf, pw, ph, 44, 340, pw - 44, 392, (64, 128, 152))
    # Cute Jeju tangerine graphic at bottom
    draw_circle(pbuf, pw, ph, 192, 434, 24, (238, 132, 34))
    draw_rect(pbuf, pw, ph, 190, 402, 195, 412, (68, 132, 62))
    write_png(os.path.join(OUT_TEX_DIR, "jeju_poster_art.png"), pw, ph, pbuf)
    print("[CustomTextures] Generated hanji, monitor screens, and Jeju poster PNGs.")


def fetch_korean_fonts() -> None:
    os.makedirs(OUT_FONT_DIR, exist_ok=True)
    for filename, urls in FONT_CANDIDATES:
        out_path = os.path.join(OUT_FONT_DIR, filename)
        if os.path.exists(out_path) and os.path.getsize(out_path) > 100000:
            print(f"[Font] Already present: {filename}")
            continue
        ok = False
        for url in urls:
            try:
                data = download_bytes(url)
                if len(data) > 100000 and data[:4] in (b"\x00\x01\x00\x00", b"OTTO", b"true"):
                    with open(out_path, "wb") as f:
                        f.write(data)
                    print(f"[Font] Downloaded {filename} ({len(data) // 1024} KB)")
                    ok = True
                    break
            except Exception as exc:
                print(f"  retry font {url}: {exc}")
        if not ok:
            raise RuntimeError(f"Failed to download OFL Korean font {filename}")


if __name__ == "__main__":
    fetch_polyhaven()
    generate_stylized_textures()
    fetch_korean_fonts()
    print("[fetch_cc0_assets] COMPLETE")
