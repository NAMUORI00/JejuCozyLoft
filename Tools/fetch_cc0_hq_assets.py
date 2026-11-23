"""Fetch 2K Poly Haven CC0 textures and high-detail CC0 3D hero models."""

import json
import os
import urllib.request

PROJ_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
RAW_TEX_DIR = os.path.join(PROJ_ROOT, "BlenderSource", "RawTextures")
RAW_MODEL_DIR = os.path.join(PROJ_ROOT, "BlenderSource", "RawModels")
OUT_TEX_DIR = os.path.join(PROJ_ROOT, "Assets", "JejuCozyLoft", "Textures")

HEADERS = {"User-Agent": "JejuCozyLoft-HQBuilder/1.0"}

POLYHAVEN_TEXTURES_2K = {
    "laminate_floor_02": "floor_wood",
    "brown_planks_09": "deck_wood",
    "clay_plaster": "wall_plaster",
    "coral_stone_wall": "jeju_basalt",
    "poly_wool_herringbone": "woven_fabric",
    "clay_roof_tiles": "roof_tiles",
}

POLYHAVEN_MODELS = [
    ("tea_set_01", "gltf"),
    ("wooden_bowl_01", "gltf"),
    ("vintage_electric_kettle", "gltf"),
    ("potted_plant_01", "gltf"),
    ("potted_plant_02", "gltf"),
    ("fern_02", "gltf"),
    ("alarm_clock_01", "gltf"),
    ("cassette_player", "gltf"),
    ("boulder_01", "gltf"),
    ("book_encyclopedia_set_01", "gltf"),
    ("chinese_tea_table", "gltf"),
    ("chinese_console_table", "gltf"),
    ("throw_pillows_01", "gltf"),
    ("wooden_bookshelf_worn", "gltf"),
    ("wooden_lantern_01", "gltf"),
    ("desk_lamp_arm_01", "gltf"),
    ("wall_clock", "gltf"),
    ("ceramic_vase_01", "gltf"),
    ("tree_small_02", "gltf"),
    ("shrub_01", "gltf"),
    ("shrub_03", "gltf"),
    ("exterior_aircon_unit", "gltf"),
    ("mid_century_lounge_chair", "gltf"),
]


def download_bytes(url: str) -> bytes:
    req = urllib.request.Request(url, headers=HEADERS)
    with urllib.request.urlopen(req, timeout=45) as resp:
        return resp.read()


def fetch_2k_textures() -> None:
    os.makedirs(RAW_TEX_DIR, exist_ok=True)
    os.makedirs(OUT_TEX_DIR, exist_ok=True)
    for asset_id, prefix in POLYHAVEN_TEXTURES_2K.items():
        print(f"[PolyHaven 2K] Fetching {asset_id} -> {prefix}_*")
        meta = json.loads(download_bytes(f"https://api.polyhaven.com/files/{asset_id}").decode("utf-8"))
        raw_sub = os.path.join(RAW_TEX_DIR, asset_id)
        os.makedirs(raw_sub, exist_ok=True)
        for api_key, suffix in [("Diffuse", "diff"), ("nor_gl", "norm"), ("Rough", "rough")]:
            res_map = meta.get(api_key, {})
            block = res_map.get("2k") or res_map.get("1k") or {}
            chosen = block.get("jpg") or block.get("png")
            if not chosen:
                continue
            url = chosen["url"]
            ext = os.path.splitext(url)[1].lower() or ".jpg"
            raw_path = os.path.join(raw_sub, f"{prefix}_{suffix}_2k{ext}")
            out_path = os.path.join(OUT_TEX_DIR, f"{prefix}_{suffix}{ext}")
            if not os.path.exists(raw_path) or os.path.getsize(raw_path) < 10000:
                data = download_bytes(url)
                with open(raw_path, "wb") as f:
                    f.write(data)
            with open(raw_path, "rb") as src, open(out_path, "wb") as dst:
                dst.write(src.read())
            print(f"  {os.path.basename(out_path)}: {os.path.getsize(out_path) // 1024} KB")


def fetch_cc0_models() -> None:
    os.makedirs(RAW_MODEL_DIR, exist_ok=True)
    for asset_id, pref_fmt in POLYHAVEN_MODELS:
        print(f"[PolyHaven Model] Fetching {asset_id} ({pref_fmt})")
        meta = json.loads(download_bytes(f"https://api.polyhaven.com/files/{asset_id}").decode("utf-8"))
        fmt_used = pref_fmt
        fmt_block = meta.get(fmt_used, {})
        if not fmt_block:
            fmt_used = "fbx" if pref_fmt == "gltf" else "gltf"
            fmt_block = meta.get(fmt_used, {})
        res_block = fmt_block.get("1k") or fmt_block.get("2k") or {}
        entry = res_block.get(fmt_used)
        if not entry:
            print(f"  WARN: Missing {pref_fmt}/fbx 1k/2k entry for {asset_id}, skipping")
            continue

        model_dir = os.path.join(RAW_MODEL_DIR, asset_id)
        os.makedirs(model_dir, exist_ok=True)

        main_url = entry["url"]
        main_name = os.path.basename(main_url.split("?")[0])
        main_path = os.path.join(model_dir, main_name)
        if not os.path.exists(main_path) or os.path.getsize(main_path) < 1000:
            with open(main_path, "wb") as f:
                f.write(download_bytes(main_url))

        includes = entry.get("include", {})
        for rel_path, inc_info in includes.items():
            inc_url = inc_info["url"]
            target_path = os.path.join(model_dir, rel_path.replace("/", os.sep))
            os.makedirs(os.path.dirname(target_path), exist_ok=True)
            if not os.path.exists(target_path) or os.path.getsize(target_path) < 100:
                with open(target_path, "wb") as f:
                    f.write(download_bytes(inc_url))

        print(f"  downloaded {main_name} + {len(includes)} included files")


if __name__ == "__main__":
    fetch_2k_textures()
    fetch_cc0_models()
    print("[fetch_cc0_hq_assets] COMPLETE")
