"""Ultra-detailed PC-quality Blender 5.2.2 LTS builder for JejuCozyLoft.

Combines 19 Poly Haven CC0 3D models & 2K PBR textures with bespoke high-detail
Korean/Jeju architecture, sculpted soft furniture, hyper-detailed VRChat user setup,
stylized tangerine tree, volcanic basalt stone wall, and hillside village vista.
Exports 6 modular FBXs, cc0_material_manifest.json, and 4 EEVEE preview renders.
"""

import json
import math
import os
import random
import shutil
import bpy
import bmesh
from mathutils import Euler, Vector

PROJ_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
TEX_DIR = os.path.join(PROJ_ROOT, "Assets", "JejuCozyLoft", "Textures")
PROP_TEX_DIR = os.path.join(TEX_DIR, "Props")
RAW_MODEL_DIR = os.path.join(PROJ_ROOT, "BlenderSource", "RawModels")
MANIFEST_PATH = os.path.join(PROJ_ROOT, "BlenderSource", "cc0_material_manifest.json")
MODEL_DIR = os.path.join(PROJ_ROOT, "Assets", "JejuCozyLoft", "Models")
BLEND_PATH = os.path.join(PROJ_ROOT, "BlenderSource", "JejuCozyLoft.blend")
ARTIFACT_DIR = r"C:\Users\yskim\.gemini\antigravity\brain\adad649f-dfca-4039-b7c5-b2b9fe672d6b"

CC0_MANIFEST: dict[str, dict] = {}
_CC0_MESH_CACHE: dict[tuple[str, int], tuple[bpy.types.Mesh, float]] = {}


def clear_scene() -> None:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    CC0_MANIFEST.clear()
    _CC0_MESH_CACHE.clear()


def get_or_create_collection(name: str, parent=None):
    if name in bpy.data.collections:
        return bpy.data.collections[name]
    col = bpy.data.collections.new(name)
    if parent is None:
        bpy.context.scene.collection.children.link(col)
    else:
        parent.children.link(col)
    return col


def link_to_collection(obj, col) -> None:
    for c in list(obj.users_collection):
        c.objects.unlink(obj)
    col.objects.link(obj)


def find_texture(prefix: str, suffix: str) -> str | None:
    for ext in (".png", ".jpg", ".jpeg"):
        p = os.path.join(TEX_DIR, f"{prefix}_{suffix}{ext}")
        if os.path.exists(p):
            return p
    return None


def make_material(
    name: str,
    base_color=(0.7, 0.6, 0.5, 1.0),
    roughness=0.65,
    metallic=0.0,
    tex_prefix: str | None = None,
    direct_tex: str | None = None,
    tint_color=None,
    uv_scale: float = 1.0,
    emission_color=None,
    emission_strength: float = 0.0,
    alpha: float = 1.0,
):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    nodes = nt.nodes
    links = nt.links
    nodes.clear()

    out = nodes.new("ShaderNodeOutputMaterial")
    out.location = (500, 0)
    bsdf = nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.location = (200, 0)
    bsdf.inputs["Base Color"].default_value = base_color
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Alpha"].default_value = alpha
    if alpha < 0.99:
        mat.blend_method = "BLEND"
    if emission_color is not None:
        bsdf.inputs["Emission Color"].default_value = emission_color
        bsdf.inputs["Emission Strength"].default_value = emission_strength
    links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

    diff_path = None
    norm_path = None
    if direct_tex:
        p = os.path.join(TEX_DIR, direct_tex)
        if os.path.exists(p):
            diff_path = p
    if tex_prefix:
        if not diff_path:
            diff_path = find_texture(tex_prefix, "diff")
        norm_path = find_texture(tex_prefix, "norm")

    if diff_path:
        tc = nodes.new("ShaderNodeTexCoord")
        tc.location = (-750, 0)
        mp = nodes.new("ShaderNodeMapping")
        mp.location = (-550, 0)
        mp.inputs["Scale"].default_value = (uv_scale, uv_scale, uv_scale)
        links.new(tc.outputs["UV"], mp.inputs["Vector"])

        img_node = nodes.new("ShaderNodeTexImage")
        img_node.location = (-320, 120)
        img_node.image = bpy.data.images.load(diff_path, check_existing=True)
        links.new(mp.outputs["Vector"], img_node.inputs["Vector"])

        if tint_color is not None:
            mix = nodes.new("ShaderNodeMix")
            mix.data_type = "RGBA"
            mix.blend_type = "MULTIPLY"
            mix.location = (-40, 140)
            mix.inputs["Factor"].default_value = 1.0
            mix.inputs[7].default_value = tint_color
            links.new(img_node.outputs["Color"], mix.inputs[6])
            links.new(mix.outputs[2], bsdf.inputs["Base Color"])
        else:
            links.new(img_node.outputs["Color"], bsdf.inputs["Base Color"])

        if emission_color is not None and emission_strength > 0.0 and direct_tex:
            links.new(img_node.outputs["Color"], bsdf.inputs["Emission Color"])

        if norm_path:
            n_img = nodes.new("ShaderNodeTexImage")
            n_img.location = (-320, -180)
            n_img.image = bpy.data.images.load(norm_path, check_existing=True)
            n_img.image.colorspace_settings.name = "Non-Color"
            links.new(mp.outputs["Vector"], n_img.inputs["Vector"])
            nmap = nodes.new("ShaderNodeNormalMap")
            nmap.location = (-40, -180)
            nmap.inputs["Strength"].default_value = 0.48
            links.new(n_img.outputs["Color"], nmap.inputs["Color"])
            links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])

    return mat


def build_materials() -> dict:
    m = {}
    m["WoodFloor"] = make_material(
        "Mat_WoodFloor", base_color=(0.56, 0.38, 0.23, 1), roughness=0.44,
        tex_prefix="floor_wood", tint_color=(1.0, 0.90, 0.78, 1.0), uv_scale=0.35
    )
    m["WoodDark"] = make_material(
        "Mat_WoodDark", base_color=(0.30, 0.19, 0.11, 1), roughness=0.50,
        tex_prefix="deck_wood", tint_color=(0.76, 0.56, 0.42, 1.0), uv_scale=0.45
    )
    m["WoodDeck"] = make_material(
        "Mat_WoodDeck", base_color=(0.38, 0.25, 0.16, 1), roughness=0.56,
        tex_prefix="deck_wood", tint_color=(0.92, 0.78, 0.65, 1.0), uv_scale=0.35
    )
    m["PlasterWall"] = make_material(
        "Mat_PlasterWall", base_color=(0.90, 0.87, 0.82, 1), roughness=0.88,
        direct_tex="plaster_wall_diff.png", tint_color=(0.96, 0.94, 0.91, 1.0), uv_scale=0.45
    )
    m["HanjiPaper"] = make_material(
        "Mat_HanjiPaper", base_color=(0.97, 0.93, 0.84, 1), roughness=0.85,
        direct_tex="hanji_paper_diff.png", emission_color=(1.0, 0.88, 0.68, 1.0), emission_strength=0.28
    )
    m["HanjiGlow"] = make_material(
        "Mat_HanjiGlow", base_color=(1.0, 0.89, 0.68, 1), roughness=0.68,
        direct_tex="hanji_paper_diff.png", emission_color=(1.0, 0.78, 0.44, 1.0), emission_strength=2.6
    )
    m["SheerCurtain"] = make_material(
        "Mat_SheerCurtain", base_color=(0.96, 0.94, 0.89, 1), roughness=0.88, alpha=0.78
    )
    m["JejuBasalt"] = make_material(
        "Mat_JejuBasalt", base_color=(0.14, 0.15, 0.17, 1), roughness=0.90,
        tex_prefix="jeju_basalt", tint_color=(0.30, 0.32, 0.36, 1.0), uv_scale=0.8
    )
    m["WovenRug"] = make_material(
        "Mat_WovenRug", base_color=(0.82, 0.78, 0.72, 1), roughness=0.92,
        direct_tex="woven_rug_diff.png", tex_prefix="woven_fabric",
        tint_color=(0.95, 0.92, 0.88, 1.0), uv_scale=0.65
    )
    m["CushionA"] = make_material(
        "Mat_CushionA", base_color=(0.76, 0.47, 0.31, 1), roughness=0.88,
        tex_prefix="woven_fabric", tint_color=(0.88, 0.56, 0.38, 1.0), uv_scale=1.5
    )
    m["CushionB"] = make_material(
        "Mat_CushionB", base_color=(0.45, 0.52, 0.48, 1), roughness=0.88,
        tex_prefix="woven_fabric", tint_color=(0.56, 0.65, 0.60, 1.0), uv_scale=1.5
    )
    m["CushionCream"] = make_material(
        "Mat_CushionCream", base_color=(0.90, 0.86, 0.79, 1), roughness=0.86
    )
    m["RoofTile_Dark"] = make_material(
        "Mat_RoofTile_Dark", base_color=(0.18, 0.20, 0.24, 1), roughness=0.68,
        tex_prefix="roof_tiles", tint_color=(0.36, 0.39, 0.45, 1.0), uv_scale=0.55
    )
    m["RoofTile_Blue"] = make_material(
        "Mat_RoofTile_Blue", base_color=(0.24, 0.42, 0.64, 1), roughness=0.65,
        tex_prefix="roof_tiles", tint_color=(0.40, 0.62, 0.88, 1.0), uv_scale=0.6
    )
    m["RoofTile_Orange"] = make_material(
        "Mat_RoofTile_Orange", base_color=(0.72, 0.36, 0.22, 1), roughness=0.68,
        tex_prefix="roof_tiles", tint_color=(0.95, 0.55, 0.35, 1.0), uv_scale=0.6
    )
    m["RoofTile_Green"] = make_material(
        "Mat_RoofTile_Green", base_color=(0.22, 0.46, 0.36, 1), roughness=0.68,
        tex_prefix="roof_tiles", tint_color=(0.38, 0.68, 0.52, 1.0), uv_scale=0.6
    )
    m["GlassClear"] = make_material(
        "Mat_GlassClear", base_color=(0.75, 0.85, 0.90, 1), roughness=0.02, alpha=0.07
    )
    m["MirrorGlass"] = make_material(
        "Mat_MirrorGlass", base_color=(0.76, 0.81, 0.84, 1), roughness=0.12, metallic=0.92
    )
    m["MetalDark"] = make_material(
        "Mat_MetalDark", base_color=(0.15, 0.16, 0.18, 1), roughness=0.35, metallic=0.80
    )
    m["MetalBrass"] = make_material(
        "Mat_MetalBrass", base_color=(0.78, 0.62, 0.36, 1), roughness=0.28, metallic=0.88
    )
    m["CeramicWhite"] = make_material(
        "Mat_CeramicWhite", base_color=(0.93, 0.90, 0.85, 1), roughness=0.24
    )
    m["VRGear_Dark"] = make_material(
        "Mat_VRGear_Dark", base_color=(0.15, 0.16, 0.19, 1), roughness=0.38, metallic=0.28
    )
    m["VRGear_LED"] = make_material(
        "Mat_VRGear_LED", base_color=(0.28, 0.85, 0.48, 1), roughness=0.2,
        emission_color=(0.28, 0.85, 0.48, 1.0), emission_strength=1.4
    )
    m["QuestWhite"] = make_material(
        "Mat_QuestWhite", base_color=(0.89, 0.88, 0.85, 1), roughness=0.35
    )
    m["LensGloss"] = make_material(
        "Mat_LensGloss", base_color=(0.05, 0.06, 0.08, 1), roughness=0.06, metallic=0.20
    )
    m["IRLedRed"] = make_material(
        "Mat_IRLedRed", base_color=(0.85, 0.14, 0.12, 1), roughness=0.25,
        emission_color=(0.85, 0.14, 0.12, 1.0), emission_strength=0.7
    )
    m["RTXShroud"] = make_material(
        "Mat_RTXShroud", base_color=(0.32, 0.31, 0.30, 1), roughness=0.28, metallic=0.78
    )
    m["CopperPipe"] = make_material(
        "Mat_CopperPipe", base_color=(0.78, 0.44, 0.28, 1), roughness=0.25, metallic=0.90
    )
    m["RTXBadge"] = make_material(
        "Mat_RTXBadge", base_color=(1, 1, 1, 1), roughness=0.28, metallic=0.3,
        direct_tex="rtx4090_badge.png", emission_color=(0.85, 0.90, 0.92, 1.0), emission_strength=0.55
    )
    m["LGChin"] = make_material(
        "Mat_LGChin", base_color=(1, 1, 1, 1), roughness=0.35, direct_tex="lg_ultragear_chin.png"
    )
    m["AIOLcd"] = make_material(
        "Mat_AIOLcd", base_color=(1, 1, 1, 1), roughness=0.25,
        direct_tex="aio_lcd_temp.png", emission_color=(0.95, 0.85, 0.72, 1.0), emission_strength=0.65
    )
    m["TileBacksplash"] = make_material(
        "Mat_TileBacksplash", base_color=(0.90, 0.89, 0.86, 1), roughness=0.52,
        direct_tex="tile_subway_diff.png"
    )
    m["BathTile"] = make_material(
        "Mat_BathTile", base_color=(0.86, 0.85, 0.82, 1), roughness=0.48,
        direct_tex="bath_tile_diff.png"
    )
    m["StainlessSteel"] = make_material(
        "Mat_StainlessSteel", base_color=(0.74, 0.76, 0.78, 1), roughness=0.25, metallic=0.85
    )
    m["UltraGearRGB"] = make_material(
        "Mat_UltraGearRGB", base_color=(0.55, 0.35, 0.78, 1), roughness=0.3,
        emission_color=(0.55, 0.35, 0.78, 1.0), emission_strength=0.7
    )
    m["MonitorMain"] = make_material(
        "Mat_MonitorMain", base_color=(0.9, 0.9, 0.9, 1), roughness=0.25,
        direct_tex="monitor_main_screen.png", emission_color=(0.85, 0.85, 0.88, 1), emission_strength=0.62
    )
    m["MonitorSide"] = make_material(
        "Mat_MonitorSide", base_color=(0.9, 0.9, 0.9, 1), roughness=0.25,
        direct_tex="monitor_side_screen.png", emission_color=(0.82, 0.84, 0.88, 1), emission_strength=0.58
    )
    m["PCGlow"] = make_material(
        "Mat_PCGlow", base_color=(0.96, 0.72, 0.44, 1), roughness=0.25,
        emission_color=(0.96, 0.70, 0.42, 1.0), emission_strength=0.95
    )
    m["ProjectorScreen"] = make_material(
        "Mat_ProjectorScreen", base_color=(1, 1, 1, 1), roughness=0.38,
        direct_tex="tv_idle_screen.png", emission_color=(0.16, 0.16, 0.18, 1.0), emission_strength=0.32
    )
    m["PosterJeju"] = make_material(
        "Mat_PosterJeju", base_color=(1, 1, 1, 1), roughness=0.68,
        direct_tex="jeju_poster_art.png"
    )
    m["WallArtBotanical"] = make_material(
        "Mat_WallArtBotanical", base_color=(1, 1, 1, 1), roughness=0.68,
        direct_tex="wall_art_botanical.png"
    )
    m["FoliageGreen"] = make_material(
        "Mat_FoliageGreen", base_color=(0.18, 0.36, 0.17, 1), roughness=0.68
    )
    m["FoliageDark"] = make_material(
        "Mat_FoliageDark", base_color=(0.11, 0.24, 0.13, 1), roughness=0.72
    )
    m["FoliageLight"] = make_material(
        "Mat_FoliageLight", base_color=(0.27, 0.44, 0.21, 1), roughness=0.62
    )
    m["TangerineOrange"] = make_material(
        "Mat_TangerineOrange", base_color=(0.95, 0.44, 0.06, 1), roughness=0.34
    )
    m["Terracotta"] = make_material(
        "Mat_Terracotta", base_color=(0.66, 0.34, 0.22, 1), roughness=0.76
    )
    m["VillageWindows"] = make_material(
        "Mat_VillageWindows", base_color=(1.0, 0.82, 0.48, 1), roughness=0.3,
        emission_color=(1.0, 0.78, 0.38, 1.0), emission_strength=2.6
    )
    m["HillsideGrass"] = make_material(
        "Mat_HillsideGrass", base_color=(0.38, 0.48, 0.34, 1), roughness=0.92,
        direct_tex="jeju_hillside_grass_diff.png"
    )
    m["OreumFar"] = make_material(
        "Mat_OreumFar", base_color=(0.40, 0.46, 0.54, 1), roughness=0.95,
        direct_tex="jeju_oreum_mountain_diff.png"
    )
    m["CobbleLane"] = make_material(
        "Mat_CobbleLane", base_color=(0.48, 0.50, 0.54, 1), roughness=0.82,
        direct_tex="jeju_cobble_lane_diff.png"
    )
    m["CamelliaRed"] = make_material(
        "Mat_CamelliaRed", base_color=(0.78, 0.16, 0.20, 1), roughness=0.58
    )
    m["PampasGold"] = make_material(
        "Mat_PampasGold", base_color=(0.84, 0.76, 0.58, 1), roughness=0.86
    )
    m["BuckwheatWhite"] = make_material(
        "Mat_BuckwheatWhite", base_color=(0.96, 0.96, 0.92, 1), roughness=0.74
    )
    m["FilamentPLA"] = make_material(
        "Mat_FilamentPLA", base_color=(0.30, 0.32, 0.36, 1), roughness=0.58
    )
    m["ChargeAmberLED"] = make_material(
        "Mat_ChargeAmberLED", base_color=(1.0, 0.58, 0.12, 1), roughness=0.20,
        emission_color=(1.0, 0.52, 0.08, 1.0), emission_strength=3.8
    )
    m["StreetLampGlow"] = make_material(
        "Mat_StreetLampGlow", base_color=(1.0, 0.86, 0.54, 1), roughness=0.18,
        emission_color=(1.0, 0.78, 0.38, 1.0), emission_strength=5.4
    )
    m["SeaFar"] = make_material(
        "Mat_SeaFar", base_color=(0.22, 0.33, 0.44, 1), roughness=0.22
    )
    m["FairyGlow"] = make_material(
        "Mat_FairyGlow", base_color=(1.0, 0.86, 0.56, 1), roughness=0.2,
        emission_color=(1.0, 0.82, 0.44, 1.0), emission_strength=3.6
    )
    m["ESDMat"] = make_material(
        "Mat_ESDMat", base_color=(0.22, 0.34, 0.42, 1), roughness=0.78
    )
    m["PCBGreen"] = make_material(
        "Mat_PCBGreen", base_color=(0.09, 0.30, 0.17, 1), roughness=0.42
    )
    m["SlimePurple"] = make_material(
        "Mat_SlimePurple", base_color=(0.46, 0.36, 0.64, 1), roughness=0.42
    )
    m["MultimeterYellow"] = make_material(
        "Mat_MultimeterYellow", base_color=(0.80, 0.60, 0.14, 1), roughness=0.55
    )
    m["WireRed"] = make_material(
        "Mat_WireRed", base_color=(0.68, 0.15, 0.13, 1), roughness=0.52
    )
    m["BambuAluminum"] = make_material(
        "Mat_BambuAluminum", base_color=(0.66, 0.68, 0.70, 1), roughness=0.34, metallic=0.62
    )
    m["KeycapAlpha"] = make_material(
        "Mat_KeycapAlpha", base_color=(0.76, 0.75, 0.72, 1), roughness=0.62
    )
    m["BambuUI"] = make_material(
        "Mat_BambuUI", base_color=(1, 1, 1, 1), roughness=0.28,
        direct_tex="bambu_ui.png", emission_color=(0.9, 0.95, 0.96, 1.0), emission_strength=0.55
    )
    m["MultimeterLCD"] = make_material(
        "Mat_MultimeterLCD", base_color=(1, 1, 1, 1), roughness=0.35,
        direct_tex="multimeter_lcd.png", emission_color=(0.85, 0.92, 0.78, 1.0), emission_strength=0.35
    )
    m["SolderLCD"] = make_material(
        "Mat_SolderLCD", base_color=(1, 1, 1, 1), roughness=0.30,
        direct_tex="solder_lcd.png", emission_color=(0.98, 0.72, 0.42, 1.0), emission_strength=0.55
    )
    m["SlimeTop"] = make_material(
        "Mat_SlimeTop", base_color=(1, 1, 1, 1), roughness=0.42, direct_tex="slimevr_top.png"
    )
    m["PaperOLED"] = make_material(
        "Mat_PaperOLED", base_color=(1, 1, 1, 1), roughness=0.25,
        direct_tex="paper_oled.png", emission_color=(0.70, 0.92, 1.0, 1.0), emission_strength=0.60
    )
    m["AeronMesh"] = make_material(
        "Mat_AeronMesh", base_color=(0.94, 0.95, 0.96, 1), roughness=0.68,
        direct_tex="pellicle_mesh_diff.png"
    )
    m["ObsidianBlack"] = make_material(
        "Mat_ObsidianBlack", base_color=(0.10, 0.105, 0.115, 1), roughness=0.40, metallic=0.25
    )
    m["SteelAnthracite"] = make_material(
        "Mat_SteelAnthracite", base_color=(0.17, 0.18, 0.21, 1), roughness=0.38, metallic=0.52
    )
    m["WashTowerBeige"] = make_material(
        "Mat_WashTowerBeige", base_color=(0.82, 0.78, 0.72, 1), roughness=0.36
    )
    m["WashTowerSage"] = make_material(
        "Mat_WashTowerSage", base_color=(0.62, 0.67, 0.62, 1), roughness=0.36
    )
    m["WashTowerGlass"] = make_material(
        "Mat_WashTowerGlass", base_color=(0.08, 0.10, 0.12, 1), roughness=0.06, alpha=0.42
    )
    m["WashTowerUI"] = make_material(
        "Mat_WashTowerUI", base_color=(1, 1, 1, 1), roughness=0.22,
        direct_tex="washtower_ui.png", emission_color=(0.85, 0.92, 0.96, 1.0), emission_strength=0.62
    )
    m["ACLedDisplay"] = make_material(
        "Mat_ACLedDisplay", base_color=(1, 1, 1, 1), roughness=0.28,
        direct_tex="ac_led_display.png", emission_color=(0.82, 0.94, 0.98, 1.0), emission_strength=0.52
    )
    m["BathWater"] = make_material(
        "Mat_BathWater", base_color=(0.62, 0.85, 0.88, 1), roughness=0.04, alpha=0.36
    )
    m["PSULabel"] = make_material(
        "Mat_PSULabel", base_color=(1, 1, 1, 1), roughness=0.35,
        direct_tex="psu_label.png", emission_color=(0.85, 0.85, 0.85, 1.0), emission_strength=0.22
    )
    m["ParcelKraft"] = make_material(
        "Mat_ParcelKraft", base_color=(0.72, 0.58, 0.42, 1), roughness=0.88,
        direct_tex="parcel_kraft_side.png"
    )
    m["ParcelCoupangTop"] = make_material(
        "Mat_ParcelCoupangTop", base_color=(1, 1, 1, 1), roughness=0.80,
        direct_tex="parcel_coupang_top.png"
    )
    m["ParcelAmazonTop"] = make_material(
        "Mat_ParcelAmazonTop", base_color=(1, 1, 1, 1), roughness=0.82,
        direct_tex="parcel_amazon_top.png"
    )
    return m


# =====================================================================
# MESH / UV / SUBSURF / CC0 IMPORT HELPERS
# =====================================================================
def ensure_lightmap_uv(obj) -> None:
    if obj.type != "MESH" or len(obj.data.polygons) == 0:
        return
    mesh = obj.data
    if len(mesh.uv_layers) < 1:
        mesh.uv_layers.new(name="UVMap")
    mesh.uv_layers[0].name = "UVMap"
    if len(mesh.uv_layers) < 2:
        mesh.uv_layers.new(name="UVMap_Lightmap")
    mesh.uv_layers.active_index = 1
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66.0), island_margin=0.025)
    bpy.ops.object.mode_set(mode="OBJECT")
    obj.select_set(False)
    mesh.uv_layers.active_index = 0


def add_uvs(obj, box_scale: float = 0.5, do_lightmap_uv: bool = True) -> None:
    if obj.type != "MESH" or len(obj.data.polygons) == 0:
        return
    mesh = obj.data
    while len(mesh.uv_layers) < 1:
        mesh.uv_layers.new(name="UVMap")
    mesh.uv_layers[0].name = "UVMap"

    bm = bmesh.new()
    bm.from_mesh(mesh)
    uv_layer = bm.loops.layers.uv.verify()
    mat_world = obj.matrix_world
    for face in bm.faces:
        n = (mat_world.to_3x3() @ face.normal).normalized()
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for loop in face.loops:
            wp = mat_world @ loop.vert.co
            if az >= ax and az >= ay:
                u, v = wp.x * box_scale, wp.y * box_scale
            elif ax >= ay and ax >= az:
                u, v = wp.y * box_scale, wp.z * box_scale
            else:
                u, v = wp.x * box_scale, wp.z * box_scale
            loop[uv_layer].uv = (u, v)
    bm.to_mesh(mesh)
    bm.free()
    if do_lightmap_uv:
        ensure_lightmap_uv(obj)


def set_planar_uv(obj) -> None:
    mesh = obj.data
    if len(mesh.uv_layers) == 0:
        mesh.uv_layers.new(name="UVMap")
    mesh.uv_layers[0].name = "UVMap"
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.reset()
    bpy.ops.object.mode_set(mode="OBJECT")
    obj.select_set(False)
    ensure_lightmap_uv(obj)


def apply_subsurf(obj, levels: int = 2) -> None:
    mod = obj.modifiers.new("Subsurf", "SUBSURF")
    mod.levels = levels
    mod.render_levels = levels
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.modifier_apply(modifier=mod.name)
    obj.select_set(False)
    for p in obj.data.polygons:
        p.use_smooth = True


def _extract_img_path(node) -> str | None:
    if node and node.type == "TEX_IMAGE" and node.image is not None:
        raw = bpy.path.abspath(node.image.filepath)
        if raw and os.path.exists(raw):
            return raw
    return None


def _find_upstream_image(socket, visited=None) -> str | None:
    if visited is None:
        visited = set()
    if not socket or not socket.is_linked:
        return None
    src_node = socket.links[0].from_node
    if src_node in visited:
        return None
    visited.add(src_node)
    if src_node.type == "TEX_IMAGE":
        return _extract_img_path(src_node)
    for inp in src_node.inputs:
        found = _find_upstream_image(inp, visited)
        if found:
            return found
    return None


def import_cc0_prop(
    model_id: str,
    col,
    obj_name: str,
    base_pos: tuple[float, float, float],
    target_height: float | None = None,
    target_width: float | None = None,
    rot_deg: tuple[float, float, float] = (0.0, 0.0, 0.0),
    max_tris: int = 4000,
    is_foliage: bool = False,
    tint_override=None,
    do_outline: bool = True,
    keep_lightmap_uv: bool = True,
    reuse_mesh: bool = False,
):
    """Import a downloaded Poly Haven CC0 gltf/fbx prop, join meshes, normalize scale/origin,
    decimate cleanly if needed, copy textures to Assets/JejuCozyLoft/Textures/Props/,
    and record material specs into CC0_MANIFEST."""
    cache_key = (model_id, max_tris)
    if reuse_mesh and tint_override is None and cache_key in _CC0_MESH_CACHE:
        cached_mesh, _ = _CC0_MESH_CACHE[cache_key]
        sc = target_height if target_height is not None else (target_width if target_width is not None else 1.0)
        mesh_copy = cached_mesh.copy()
        mesh_copy.name = f"{obj_name}_Mesh"
        for v in mesh_copy.vertices:
            v.co = v.co * sc
        mesh_copy.update()
        obj = bpy.data.objects.new(obj_name, mesh_copy)
        obj.location = base_pos
        obj.rotation_euler = Euler([math.radians(a) for a in rot_deg], "XYZ")
        obj.scale = (1.0, 1.0, 1.0)
        link_to_collection(obj, col)
        return obj

    model_dir = os.path.join(RAW_MODEL_DIR, model_id)
    if not os.path.isdir(model_dir):
        print(f"  WARN: raw model missing: {model_id}")
        return None

    gltf_path = None
    fbx_path = None
    obj_path = None
    for fn in os.listdir(model_dir):
        low = fn.lower()
        if low.endswith(".gltf") or low.endswith(".glb"):
            gltf_path = os.path.join(model_dir, fn)
        elif low.endswith(".fbx"):
            fbx_path = os.path.join(model_dir, fn)
        elif low.endswith(".obj"):
            obj_path = os.path.join(model_dir, fn)

    before_objs = set(bpy.data.objects)
    if gltf_path:
        bpy.ops.import_scene.gltf(filepath=gltf_path)
    elif fbx_path:
        bpy.ops.import_scene.fbx(filepath=fbx_path)
    elif obj_path:
        bpy.ops.wm.obj_import(filepath=obj_path, up_axis="Y", forward_axis="NEGATIVE_Z")
    else:
        print(f"  WARN: no gltf/fbx/obj in {model_dir}")
        return None

    new_objs = [o for o in bpy.data.objects if o not in before_objs]
    meshes = [o for o in new_objs if o.type == "MESH" and len(o.data.polygons) > 0]
    if model_id == "exterior_aircon_unit":
        clean_meshes = [o for o in meshes if "rusted" not in o.name.lower()]
        if clean_meshes:
            meshes = clean_meshes
    if not meshes:
        for o in list(bpy.data.objects):
            if o not in before_objs:
                bpy.data.objects.remove(o, do_unlink=True)
        return None

    # Detach from imported empties while preserving world transforms & bake transforms
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes:
        link_to_collection(o, col)
        if o.data.users > 1:
            o.data = o.data.copy()
        mw = o.matrix_world.copy()
        o.parent = None
        o.matrix_world = mw
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if len(meshes) > 1:
        bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    obj.name = obj_name

    # Delete leftover empties/lights/cameras from import without touching removed join sources
    for o in list(bpy.data.objects):
        if o not in before_objs and o != obj:
            bpy.data.objects.remove(o, do_unlink=True)

    # Compute exact bounding box in object local space
    coords = [v.co for v in obj.data.vertices]
    min_x = min(v.x for v in coords)
    max_x = max(v.x for v in coords)
    min_y = min(v.y for v in coords)
    max_y = max(v.y for v in coords)
    min_z = min(v.z for v in coords)
    max_z = max(v.z for v in coords)
    cx = (min_x + max_x) * 0.5
    cy = (min_y + max_y) * 0.5
    sx = max(1e-5, max_x - min_x)
    sy = max(1e-5, max_y - min_y)
    sz = max(1e-5, max_z - min_z)

    scale = 1.0
    unit_dim = sz if target_height is not None else max(sx, sy)
    if target_height is not None:
        scale = target_height / sz
    elif target_width is not None:
        scale = target_width / max(sx, sy)

    bake_scale = (1.0 / unit_dim) if (reuse_mesh and tint_override is None) else scale
    for v in obj.data.vertices:
        v.co = Vector(((v.co.x - cx) * bake_scale, (v.co.y - cy) * bake_scale, (v.co.z - min_z) * bake_scale))
    obj.data.update()

    obj.location = base_pos
    obj.rotation_euler = Euler([math.radians(a) for a in rot_deg], "XYZ")
    obj.scale = (1.0, 1.0, 1.0)
    inst_scale = (target_height if target_height is not None else (target_width if target_width is not None else unit_dim))

    # Decimate gracefully if mesh is very dense (allow aggressive decimation on multi-million-tri foliage!)
    tris = sum(max(1, len(p.vertices) - 2) for p in obj.data.polygons)
    if tris > max_tris:
        dec = obj.modifiers.new("Decimate", "DECIMATE")
        dec.ratio = max(0.0015, min(1.0, max_tris / float(tris)))
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        bpy.ops.object.modifier_apply(modifier=dec.name)
        obj.select_set(False)

    # Deterministic connected-island leaf-card thinning when disconnected foliage cards resist Collapse decimate
    if is_foliage and len(obj.data.polygons) > max_tris and len(obj.material_slots) >= 1:
        counts: dict[int, int] = {}
        for p in obj.data.polygons:
            counts[p.material_index] = counts.get(p.material_index, 0) + 1
        leaf_idx = max(counts, key=counts.get)
        non_leaf_faces = len(obj.data.polygons) - counts[leaf_idx]
        budget = max(900, max_tris - non_leaf_faces)

        bm = bmesh.new()
        bm.from_mesh(obj.data)
        bm.faces.ensure_lookup_table()
        leaf_set = {f for f in bm.faces if f.material_index == leaf_idx}
        visited = set()
        islands = []
        for f in bm.faces:
            if f not in leaf_set or f in visited:
                continue
            comp = []
            stack = [f]
            visited.add(f)
            while stack:
                cur = stack.pop()
                comp.append(cur)
                for v in cur.verts:
                    for nf in v.link_faces:
                        if nf in leaf_set and nf not in visited:
                            visited.add(nf)
                            stack.append(nf)
            islands.append(comp)

        if len(islands) > 1:
            random.Random(42).shuffle(islands)
            kept_count = 0
            drop_faces = []
            for idx_isl, isl in enumerate(islands):
                if kept_count < budget or idx_isl == 0:
                    kept_count += len(isl)
                    isl_verts = {v for face in isl for v in face.verts}
                    if isl_verts:
                        centroid = sum((v.co for v in isl_verts), Vector((0.0, 0.0, 0.0))) / float(len(isl_verts))
                        for v in isl_verts:
                            v.co = centroid + (v.co - centroid) * 1.35
                else:
                    drop_faces.extend(isl)
            if drop_faces:
                bmesh.ops.delete(bm, geom=drop_faces, context="FACES")
                orphans = [v for v in bm.verts if not v.link_faces]
                if orphans:
                    bmesh.ops.delete(bm, geom=orphans, context="VERTS")
        bm.to_mesh(obj.data)
        bm.free()
        obj.data.update()

    for p in obj.data.polygons:
        p.use_smooth = True

    if keep_lightmap_uv:
        ensure_lightmap_uv(obj)

    # Extract & normalize CC0 material slots + copy textures to Assets/JejuCozyLoft/Textures/Props/
    os.makedirs(PROP_TEX_DIR, exist_ok=True)
    for slot_idx, slot in enumerate(obj.material_slots):
        mat = slot.material
        if mat is None:
            continue
        clean_name = f"Mat_CC0_{model_id}_{slot_idx}"
        if clean_name in bpy.data.materials:
            slot.material = bpy.data.materials[clean_name]
            continue

        mat.name = clean_name
        diff_out = None
        norm_out = None
        alpha_cutout = False
        alpha_transparent = False
        base_col = [1.0, 1.0, 1.0, 1.0]

        if mat.use_nodes and mat.node_tree:
            bsdf = next((n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
            if bsdf:
                diff_src = _find_upstream_image(bsdf.inputs["Base Color"])
                norm_src = _find_upstream_image(bsdf.inputs["Normal"])
                alpha_src = _find_upstream_image(bsdf.inputs["Alpha"])
                if diff_src is not None and tint_override is None:
                    base_col = [1.0, 1.0, 1.0, 1.0]
                else:
                    bc = bsdf.inputs["Base Color"].default_value
                    base_col = [float(bc[0]), float(bc[1]), float(bc[2]), float(bc[3])]

                if diff_src:
                    ext = os.path.splitext(diff_src)[1].lower() or ".jpg"
                    fname = f"cc0_{model_id}_{slot_idx}_diff{ext}"
                    shutil.copy2(diff_src, os.path.join(PROP_TEX_DIR, fname))
                    diff_out = fname
                if norm_src:
                    ext = os.path.splitext(norm_src)[1].lower() or ".jpg"
                    fname = f"cc0_{model_id}_{slot_idx}_norm{ext}"
                    shutil.copy2(norm_src, os.path.join(PROP_TEX_DIR, fname))
                    norm_out = fname

                alpha_transparent = (not is_foliage) and (mat.blend_method == "BLEND")
                alpha_cutout = (not alpha_transparent) and ((alpha_src is not None) or (mat.blend_method == "CLIP"))

                if tint_override is not None:
                    base_col = list(tint_override)
                    mix = mat.node_tree.nodes.new("ShaderNodeMix")
                    mix.data_type = "RGBA"
                    mix.blend_type = "MULTIPLY"
                    mix.inputs["Factor"].default_value = 1.0
                    mix.inputs[7].default_value = tint_override
                    if bsdf.inputs["Base Color"].is_linked:
                        orig = bsdf.inputs["Base Color"].links[0].from_socket
                        mat.node_tree.links.new(orig, mix.inputs[6])
                        mat.node_tree.links.new(mix.outputs[2], bsdf.inputs["Base Color"])
                    else:
                        bsdf.inputs["Base Color"].default_value = tint_override

        CC0_MANIFEST[clean_name] = {
            "diff": diff_out,
            "norm": norm_out,
            "alphaCutout": alpha_cutout,
            "alphaTransparent": alpha_transparent,
            "isFoliage": is_foliage,
            "outline": do_outline and not is_foliage,
            "color": base_col,
        }

    if reuse_mesh and tint_override is None:
        unit_copy = obj.data.copy()
        unit_copy.name = f"CC0_UnitCache_{model_id}"
        _CC0_MESH_CACHE[cache_key] = (unit_copy, 1.0)
        for v in obj.data.vertices:
            v.co = v.co * inst_scale
        obj.data.update()

    return obj


def create_box(
    name: str, col, center, size, mat, rot_deg=(0.0, 0.0, 0.0),
    bevel: float = 0.0, uv_scale: float = 0.5, planar_uv: bool = False,
):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    if bevel > 0.0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=2, affect="EDGES")
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = center
    obj.rotation_euler = Euler([math.radians(a) for a in rot_deg], "XYZ")
    obj.data.materials.append(mat)
    link_to_collection(obj, col)
    if planar_uv:
        set_planar_uv(obj)
    else:
        add_uvs(obj, box_scale=uv_scale)
    return obj


def create_cylinder(
    name: str, col, center, radius: float, depth: float, mat,
    segs: int = 16, rot_deg=(0.0, 0.0, 0.0), smooth: bool = True, radius2: float | None = None
):
    r2 = radius if radius2 is None else radius2
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segs, radius1=radius, radius2=r2, depth=depth)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = center
    obj.rotation_euler = Euler([math.radians(a) for a in rot_deg], "XYZ")
    obj.data.materials.append(mat)
    link_to_collection(obj, col)
    if smooth:
        for p in obj.data.polygons:
            p.use_smooth = True
    add_uvs(obj)
    return obj


def create_sphere(name: str, col, center, scale, mat, subdiv: int = 2, smooth: bool = True, rot_deg=(0.0, 0.0, 0.0)):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0)
    bmesh.ops.scale(bm, vec=scale, verts=bm.verts)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = center
    obj.rotation_euler = Euler([math.radians(a) for a in rot_deg], "XYZ")
    obj.data.materials.append(mat)
    link_to_collection(obj, col)
    if smooth:
        for p in obj.data.polygons:
            p.use_smooth = True
    add_uvs(obj)
    return obj


def create_sculpted_cushion(name: str, col, center, size, mat, rot_deg=(0.0, 0.0, 0.0), pinch: float = 0.22):
    """Organic beveled + subdivided plush cushion/pillow/futon with central tuft dimple."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.bevel(bm, geom=list(bm.edges), offset=0.14, segments=2, affect="EDGES")
    bmesh.ops.subdivide_edges(bm, edges=list(bm.edges), cuts=2, use_grid_fill=True)
    for v in bm.verts:
        r2 = v.co.x * v.co.x + v.co.y * v.co.y
        # Slight puff at middle rim and gentle central dimple
        puff = 1.0 + 0.22 * (1.0 - min(1.0, r2 * 2.5)) - pinch * math.exp(-r2 * 14.0)
        v.co.z *= puff
        v.co.x *= size[0]
        v.co.y *= size[1]
        v.co.z *= size[2]
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = center
    obj.rotation_euler = Euler([math.radians(a) for a in rot_deg], "XYZ")
    obj.data.materials.append(mat)
    link_to_collection(obj, col)
    for p in obj.data.polygons:
        p.use_smooth = True
    add_uvs(obj, box_scale=1.2)
    return obj


def create_pleated_curtain(name: str, col, center, width_x: float, height_z: float, mat, folds: int = 12):
    """Sinusoidal pleated sheer curtain panel hanging naturally."""
    bm = bmesh.new()
    nx, nz = folds * 4, 10
    grid = []
    for iz in range(nz):
        tz = iz / float(nz - 1)
        z = (tz - 0.5) * height_z
        row = []
        for ix in range(nx):
            tx = ix / float(nx - 1)
            x = (tx - 0.5) * width_x
            # Folds deepen gently toward bottom
            amp = 0.032 + 0.016 * (1.0 - tz)
            y = amp * math.sin(tx * folds * math.pi * 2.0)
            row.append(bm.verts.new((x, y, z)))
        grid.append(row)
    for iz in range(nz - 1):
        for ix in range(nx - 1):
            bm.faces.new((grid[iz][ix], grid[iz][ix + 1], grid[iz + 1][ix + 1], grid[iz + 1][ix]))
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = center
    obj.data.materials.append(mat)
    link_to_collection(obj, col)
    for p in obj.data.polygons:
        p.use_smooth = True
    add_uvs(obj, box_scale=0.8)
    return obj


def _catmull_rom_subdivide(pts: list[Vector], steps: int = 5) -> list[Vector]:
    """Subdivide an open 3D polyline via centripetal Catmull-Rom spline for natural smooth cables/pipes."""
    n = len(pts)
    if n < 3 or steps <= 1:
        return pts
    ext = [pts[0] + (pts[0] - pts[1])] + list(pts) + [pts[-1] + (pts[-1] - pts[-2])]
    out = [pts[0]]
    for i in range(n - 1):
        p0, p1, p2, p3 = ext[i], ext[i + 1], ext[i + 2], ext[i + 3]
        for s in range(1, steps + 1):
            t = s / float(steps)
            t2 = t * t
            t3 = t2 * t
            pt = 0.5 * (
                (2.0 * p1)
                + (-p0 + p2) * t
                + (2.0 * p0 - 5.0 * p1 + 4.0 * p2 - p3) * t2
                + (-p0 + 3.0 * p1 - 3.0 * p2 + p3) * t3
            )
            out.append(pt)
    return out


def create_tube_polyline(
    name: str, col, points: list[Vector], radius: float, mat,
    segs: int = 8, closed: bool = False, smooth_curve: bool = True
):
    """Create a smooth twist-free 3D tube along Vector points (auto Catmull-Rom curves on open paths)."""
    if smooth_curve and not closed and len(points) >= 3:
        points = _catmull_rom_subdivide(points, steps=5)
    bm = bmesh.new()
    rings = []
    n_pts = len(points)
    loop_center = sum(points, Vector((0.0, 0.0, 0.0))) / float(max(1, n_pts))
    prev_side = None
    for idx, p in enumerate(points):
        if closed:
            tan = (points[(idx + 1) % n_pts] - points[(idx - 1) % n_pts]).normalized()
            radial = (p - loop_center) - tan * (p - loop_center).dot(tan)
            side = radial.normalized() if radial.length > 1e-4 else (prev_side if prev_side is not None else Vector((0.0, 0.0, 1.0)))
            up2 = tan.cross(side).normalized()
        else:
            if idx == 0:
                tan = (points[1] - p).normalized()
            elif idx == n_pts - 1:
                tan = (p - points[-2]).normalized()
            else:
                tan = (points[idx + 1] - points[idx - 1]).normalized()
            if prev_side is None:
                up = Vector((0.0, 0.0, 1.0)) if abs(tan.z) < 0.92 else Vector((1.0, 0.0, 0.0))
                side = tan.cross(up).normalized()
            else:
                proj = prev_side - tan * prev_side.dot(tan)
                side = proj.normalized() if proj.length > 1e-4 else tan.cross(Vector((0.0, 0.0, 1.0)) if abs(tan.z) < 0.92 else Vector((1.0, 0.0, 0.0))).normalized()
            up2 = side.cross(tan).normalized()
        prev_side = side
        ring = []
        for k in range(segs):
            ang = 2.0 * math.pi * k / segs
            vpos = p + (side * math.cos(ang) + up2 * math.sin(ang)) * radius
            ring.append(bm.verts.new(vpos))
        rings.append(ring)
    seg_count = len(rings) if closed else (len(rings) - 1)
    for i in range(seg_count):
        ni = (i + 1) % len(rings)
        for k in range(segs):
            kn = (k + 1) % segs
            bm.faces.new((rings[i][k], rings[i][kn], rings[ni][kn], rings[ni][k]))
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.data.materials.append(mat)
    link_to_collection(obj, col)
    for p in obj.data.polygons:
        p.use_smooth = True
    add_uvs(obj)
    return obj


def create_wedge_prism(name: str, col, origin, width_x: float, depth_y: float, height_z: float, mat, rot_deg=(0, 0, 0), gable_mat=None):
    hx, hy = width_x * 0.5, depth_y * 0.5
    verts = [(-hx, -hy, 0), (hx, -hy, 0), (hx, hy, 0), (-hx, hy, 0), (0, -hy, height_z), (0, hy, height_z)]
    faces = [(0, 3, 2, 1), (0, 1, 4), (3, 5, 2), (0, 4, 5, 3), (1, 2, 5, 4)]
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = origin
    obj.rotation_euler = Euler([math.radians(a) for a in rot_deg], "XYZ")
    obj.data.materials.append(mat)
    if gable_mat is not None:
        obj.data.materials.append(gable_mat)
        for fi in (0, 1, 2):
            obj.data.polygons[fi].material_index = 1
    link_to_collection(obj, col)
    add_uvs(obj, box_scale=0.35)
    return obj


def create_decal_quad(name: str, col, center, width: float, height: float, facing_dir: Vector, mat, rot_z_deg: float = 0.0):
    """Exact upright UV-mapped quad facing `facing_dir` with zero mirrored text."""
    n = facing_dir.normalized()
    if abs(rot_z_deg) > 1e-3:
        n = Euler((0.0, 0.0, math.radians(rot_z_deg)), "XYZ").to_matrix() @ n
    up = Vector((0.0, 0.0, 1.0))
    right = up.cross(n).normalized()
    c = Vector(center)
    hw, hh = width * 0.5, height * 0.5
    bm = bmesh.new()
    v0 = bm.verts.new(c - right * hw - up * hh)
    v1 = bm.verts.new(c + right * hw - up * hh)
    v2 = bm.verts.new(c + right * hw + up * hh)
    v3 = bm.verts.new(c - right * hw + up * hh)
    f = bm.faces.new((v0, v1, v2, v3))
    uv_layer = bm.loops.layers.uv.verify()
    for loop, uv in zip(f.loops, [(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)]):
        loop[uv_layer].uv = uv
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.data.materials.append(mat)
    link_to_collection(obj, col)
    ensure_lightmap_uv(obj)
    return obj


def create_top_decal_quad(name: str, col, center, width: float, height: float, mat, rot_z_deg: float = 0.0):
    """Flat horizontal UV-mapped decal facing +Z without degenerate cross product."""
    rot = Euler((0.0, 0.0, math.radians(rot_z_deg)), "XYZ").to_matrix()
    right = rot @ Vector((1.0, 0.0, 0.0))
    up = rot @ Vector((0.0, 1.0, 0.0))
    c = Vector(center)
    hw, hh = width * 0.5, height * 0.5
    bm = bmesh.new()
    v0 = bm.verts.new(c - right * hw - up * hh)
    v1 = bm.verts.new(c + right * hw - up * hh)
    v2 = bm.verts.new(c + right * hw + up * hh)
    v3 = bm.verts.new(c - right * hw + up * hh)
    f = bm.faces.new((v0, v1, v2, v3))
    uv_layer = bm.loops.layers.uv.verify()
    for loop, uv in zip(f.loops, [(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)]):
        loop[uv_layer].uv = uv
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.data.materials.append(mat)
    link_to_collection(obj, col)
    ensure_lightmap_uv(obj)
    return obj


# =====================================================================
# 1. ARCHITECTURE (HIGH-DETAIL KOREAN-JEJU FUSION)
# =====================================================================
def build_architecture(col, mats):
    # Spacious Expanded 1F Floor (X: -4.76..3.46 = 8.22m wide!) + Recessed Entryway + Partition
    create_box("Floor_1F_Main", col, (0.22, 0.0, -0.05), (6.48, 5.6, 0.10), mats["WoodFloor"], uv_scale=0.35)
    create_box("Floor_1F_EntryBridge", col, (-3.88, 0.70, -0.05), (1.76, 4.2, 0.10), mats["WoodFloor"], uv_scale=0.35)
    create_box("Floor_Entryway_Tile", col, (-3.88, -2.10, -0.11), (1.76, 1.40, 0.10), mats["JejuBasalt"], uv_scale=0.7)
    create_box("Entry_Step_Trim", col, (-3.04, -2.10, -0.025), (0.07, 1.44, 0.06), mats["WoodDark"], bevel=0.008)
    create_box("Entry_Step_Trim_N", col, (-3.88, -1.39, -0.025), (1.74, 0.07, 0.06), mats["WoodDark"], bevel=0.008)
    create_box("Entry_Partition_Base", col, (-3.04, -2.12, 0.52), (0.09, 1.32, 1.04), mats["PlasterWall"], bevel=0.006)
    create_box("Entry_Partition_Cap", col, (-3.04, -2.12, 1.055), (0.11, 1.34, 0.03), mats["WoodDark"], bevel=0.005)
    create_box("Entry_Partition_Top", col, (-3.04, -2.12, 2.36), (0.10, 1.34, 0.045), mats["WoodDark"], bevel=0.005)
    create_box("Entry_Partition_Glass", col, (-3.04, -2.12, 1.70), (0.012, 1.28, 1.24), mats["GlassClear"])
    for idx, sy in enumerate((-2.62, -2.37, -2.12, -1.87, -1.62)):
        create_box(f"Entry_Partition_Slat_{idx}", col, (-3.04, sy, 1.70), (0.045, 0.055, 1.28), mats["WoodDark"], bevel=0.005)

    # Connected Users Profile / Platform / Nickname Board facing vestibule on Partition (-X)
    create_box("RosterPanel_Frame", col, (-3.095, -2.10, 1.48), (0.038, 1.14, 0.74), mats["WoodDark"], bevel=0.008)
    create_box("RosterPanel_Backplate", col, (-3.118, -2.10, 1.48), (0.014, 1.08, 0.68), mats["MetalDark"])

    # Exterior Korean Portico Stoop + Rain Awning outside Front Steel Fire Door
    create_box("Entry_Ext_Stoop", col, (-3.91, -3.38, -0.14), (1.72, 0.94, 0.16), mats["JejuBasalt"], bevel=0.01, uv_scale=0.6)
    create_box("Entry_Ext_Canopy", col, (-3.91, -3.22, 2.26), (1.46, 0.66, 0.06), mats["WoodDark"], bevel=0.006)
    create_box("Roof_Entry_Awning", col, (-3.91, -3.23, 2.34), (1.56, 0.74, 0.07), mats["RoofTile_Dark"], rot_deg=(11, 0, 0), uv_scale=0.5)
    create_box("Entry_Ext_Light", col, (-3.26, -2.955, 1.94), (0.09, 0.06, 0.17), mats["HanjiGlow"], bevel=0.004)

    # Interior & exterior walls (Expanded West Wall at X = -4.76 for spacious circulation!)
    create_box("Wall_Left", col, (-4.76, 0.0, 1.925), (0.14, 5.74, 3.85), mats["PlasterWall"])
    create_box("Wall_Right_South", col, (3.46, -2.69, 1.925), (0.14, 0.54, 3.85), mats["PlasterWall"])
    create_box("Wall_Right_North", col, (3.46, 0.645, 1.925), (0.14, 4.45, 3.85), mats["PlasterWall"])
    create_box("Wall_Right_OverBathDoor", col, (3.46, -2.00, 2.965), (0.14, 0.84, 1.77), mats["PlasterWall"])
    create_box("Wall_Front_W", col, (-4.57, -2.86, 1.925), (0.38, 0.14, 3.85), mats["PlasterWall"])
    create_box("Wall_Front_OverDoor", col, (-3.91, -2.86, 2.985), (0.94, 0.14, 1.73), mats["PlasterWall"])
    create_box("Wall_Front_E", col, (0.045, -2.86, 1.925), (6.97, 0.14, 3.85), mats["PlasterWall"])

    # Korean Layer-1 Exterior Steel Entrance Fire Door (방화문: 도어락 + 도어클로저 + 외시경 + 말굽)
    create_box("Entry_SteelFrame_L", col, (-4.365, -2.86, 1.03), (0.045, 0.16, 2.18), mats["SteelAnthracite"], bevel=0.005)
    create_box("Entry_SteelFrame_R", col, (-3.455, -2.86, 1.03), (0.045, 0.16, 2.18), mats["SteelAnthracite"], bevel=0.005)
    create_box("Entry_SteelFrame_Top", col, (-3.91, -2.86, 2.11), (0.95, 0.16, 0.055), mats["SteelAnthracite"], bevel=0.005)
    create_box("Entry_Door_Threshold", col, (-3.91, -2.86, -0.055), (0.94, 0.16, 0.025), mats["StainlessSteel"])
    create_box("Entry_Door_Panel", col, (-3.91, -2.835, 1.03), (0.87, 0.055, 2.10), mats["SteelAnthracite"], bevel=0.004)
    for groov_z in (0.45, 1.05, 1.65):
        create_box(f"Entry_Door_Groove_{groov_z:.2f}", col, (-3.91, -2.805, groov_z), (0.76, 0.008, 0.012), mats["MetalDark"])
    create_cylinder("Entry_Door_Peephole", col, (-3.91, -2.835, 1.54), 0.013, 0.068, mats["MetalBrass"], segs=12, rot_deg=(90, 0, 0))
    create_box("Entry_Door_CloserBody", col, (-3.66, -2.795, 1.98), (0.22, 0.045, 0.05), mats["MetalDark"], bevel=0.004)
    create_tube_polyline("Entry_Door_CloserArm", col, [Vector((-3.74, -2.785, 2.00)), Vector((-3.60, -2.74, 2.06)), Vector((-3.54, -2.795, 2.09))], 0.007, mats["StainlessSteel"], segs=8)
    create_box("Entry_Door_Handle", col, (-3.54, -2.775, 1.00), (0.04, 0.06, 0.14), mats["StainlessSteel"], bevel=0.005)
    create_box("Entry_Door_Lock", col, (-3.54, -2.792, 1.15), (0.075, 0.045, 0.19), mats["ObsidianBlack"], bevel=0.005)
    create_box("Entry_Door_LED", col, (-3.54, -2.768, 1.19), (0.032, 0.01, 0.032), mats["VRGear_LED"])
    create_cylinder("Entry_Door_Stopper", col, (-3.54, -2.79, 0.04), 0.011, 0.14, mats["StainlessSteel"], segs=10, rot_deg=(16, 0, 0))

    # Korean Layer-2 Slim 3-Panel Telescoping Sliding Middle Door (3연동 슬라이딩 중문 at Y = -1.40)
    create_box("Jungmun_Frame_L", col, (-4.675, -1.40, 1.07), (0.04, 0.11, 2.16), mats["ObsidianBlack"], bevel=0.004)
    create_box("Jungmun_Frame_R", col, (-3.075, -1.40, 1.07), (0.04, 0.11, 2.16), mats["ObsidianBlack"], bevel=0.004)
    create_box("Jungmun_Frame_Top", col, (-3.875, -1.40, 2.15), (1.64, 0.115, 0.065), mats["ObsidianBlack"], bevel=0.004)
    create_box("Jungmun_TrackFloor", col, (-3.875, -1.40, 0.007), (1.58, 0.085, 0.006), mats["MetalBrass"])

    def build_jungmun_leaf(leaf_name: str, cx: float, cy: float, has_pull: bool):
        lw, lh = 0.535, 2.08
        create_box(f"{leaf_name}_StileL", col, (cx - lw * 0.475, cy, 1.06), (0.026, 0.024, lh), mats["ObsidianBlack"], bevel=0.003)
        create_box(f"{leaf_name}_StileR", col, (cx + lw * 0.475, cy, 1.06), (0.026, 0.024, lh), mats["ObsidianBlack"], bevel=0.003)
        create_box(f"{leaf_name}_RailTop", col, (cx, cy, 2.085), (lw, 0.024, 0.03), mats["ObsidianBlack"])
        create_box(f"{leaf_name}_RailMid", col, (cx, cy, 0.44), (lw, 0.024, 0.024), mats["ObsidianBlack"])
        create_box(f"{leaf_name}_RailBot", col, (cx, cy, 0.03), (lw, 0.024, 0.045), mats["ObsidianBlack"])
        create_box(f"{leaf_name}_BaseGosi", col, (cx, cy, 0.235), (lw - 0.04, 0.012, 0.37), mats["CushionCream"])
        create_box(f"{leaf_name}_Glass", col, (cx, cy, 1.26), (lw - 0.04, 0.010, 1.62), mats["GlassClear"])
        if has_pull:
            create_box(f"{leaf_name}_Pull", col, (cx - 0.20, cy + 0.018, 1.02), (0.020, 0.016, 0.24), mats["MetalBrass"], bevel=0.003)

    build_jungmun_leaf("Jungmun_Leaf_Fixed", -3.36, -1.425, False)
    build_jungmun_leaf("Jungmun_Leaf_Mid", -3.54, -1.400, False)
    build_jungmun_leaf("Jungmun_Leaf_Lead", -3.72, -1.375, True)

    # Back wall around sliding terrace door & wide open-view 2F loft picture window (X: 0.20..1.40, Z: 2.84..3.54)
    create_box("Wall_Back_Left", col, (-2.79, 2.86, 1.925), (4.08, 0.14, 3.85), mats["PlasterWall"])
    create_box("Wall_Back_Right", col, (2.825, 2.86, 1.925), (1.35, 0.14, 3.85), mats["PlasterWall"])
    create_box("Wall_Back_AboveDoor_L", col, (-0.275, 2.86, 3.015), (0.95, 0.14, 1.67), mats["PlasterWall"])
    create_box("Wall_Back_AboveDoor_R", col, (1.775, 2.86, 3.015), (0.75, 0.14, 1.67), mats["PlasterWall"])
    create_box("Wall_Back_UnderLoftWin", col, (0.80, 2.86, 2.51), (1.20, 0.14, 0.66), mats["PlasterWall"])
    create_box("Wall_Back_OverLoftWin", col, (0.80, 2.86, 3.695), (1.20, 0.14, 0.31), mats["PlasterWall"])

    # High-Ceiling 2F Bunk-Bed Panoramic Clear-Glass Picture Window (pierced right out to sky, sunset, rain & stars!)
    create_box("Loft_BackWin_FrameT", col, (0.80, 2.86, 3.53), (1.26, 0.18, 0.055), mats["WoodDark"], bevel=0.005)
    create_box("Loft_BackWin_FrameB", col, (0.80, 2.86, 2.84), (1.28, 0.20, 0.055), mats["WoodDark"], bevel=0.005)
    create_box("Loft_BackWin_FrameL", col, (0.20, 2.86, 3.185), (0.055, 0.18, 0.70), mats["WoodDark"], bevel=0.005)
    create_box("Loft_BackWin_FrameR", col, (1.40, 2.86, 3.185), (0.055, 0.18, 0.70), mats["WoodDark"], bevel=0.005)
    create_box("Loft_BackWin_MullionC", col, (0.80, 2.86, 3.185), (0.026, 0.04, 0.64), mats["ObsidianBlack"], bevel=0.003)
    create_box("Loft_BackWin_Glass", col, (0.80, 2.86, 3.185), (1.16, 0.012, 0.64), mats["GlassClear"])

    # Baseboard moldings (expanded West wing at X = -4.68)
    create_box("Baseboard_Left_Entry", col, (-4.68, -2.09, -0.015), (0.03, 1.38, 0.09), mats["WoodDark"], bevel=0.005)
    create_box("Baseboard_Left_Main", col, (-4.68, 0.70, 0.045), (0.03, 4.16, 0.09), mats["WoodDark"], bevel=0.005)
    create_box("Baseboard_Right_North", col, (3.38, 0.62, 0.045), (0.03, 4.32, 0.09), mats["WoodDark"], bevel=0.005)
    create_box("Baseboard_Front", col, (0.17, -2.78, 0.045), (6.42, 0.03, 0.09), mats["WoodDark"], bevel=0.005)
    create_box("Baseboard_BackL", col, (-2.715, 2.78, 0.045), (3.93, 0.03, 0.09), mats["WoodDark"], bevel=0.005)
    create_box("Baseboard_BackR", col, (2.80, 2.78, 0.045), (1.20, 0.03, 0.09), mats["WoodDark"], bevel=0.005)

    # Symmetric Gable triangles (expanded span -4.83..+3.53, centered ridge at X = -0.65, Z = 5.02)
    for y_pos, tag in [(-2.86, "Front"), (2.86, "Back")]:
        verts = [(-4.83, y_pos - 0.07, 3.85), (3.53, y_pos - 0.07, 3.85), (-0.65, y_pos - 0.07, 5.02),
                 (-4.83, y_pos + 0.07, 3.85), (3.53, y_pos + 0.07, 3.85), (-0.65, y_pos + 0.07, 5.02)]
        faces = [(0, 1, 2), (3, 5, 4), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)]
        gm = bpy.data.meshes.new(f"Wall_Gable_{tag}")
        gm.from_pydata(verts, [], faces)
        gm.update()
        gobj = bpy.data.objects.new(f"Wall_Gable_{tag}", gm)
        gobj.data.materials.append(mats["PlasterWall"])
        link_to_collection(gobj, col)
        add_uvs(gobj, box_scale=0.45)

    # Chamfered interior wood columns & stone plinths
    for x in (-4.64, 3.34):
        for y in (-2.74, 0.0, 2.74):
            create_box(f"Col_Plinth_{x:.1f}_{y:.1f}", col, (x, y, 0.05), (0.17, 0.17, 0.10), mats["JejuBasalt"], bevel=0.01)
            create_box(f"Col_Wood_{x:.1f}_{y:.1f}", col, (x, y, 1.96), (0.14, 0.14, 3.74), mats["WoodDark"], bevel=0.01)
    create_box("Beam_Top_Left", col, (-4.64, 0.0, 3.82), (0.15, 5.72, 0.17), mats["WoodDark"], bevel=0.008)
    create_box("Beam_Top_Right", col, (3.34, 0.0, 3.82), (0.15, 5.72, 0.17), mats["WoodDark"], bevel=0.008)
    create_box("Beam_Ridge_Center", col, (-0.65, 0.0, 4.86), (0.18, 5.72, 0.22), mats["WoodDark"], bevel=0.01)

    # Expanded South-East Luxury Spa Korean Bathroom Annex (X: 3.46..5.98, Y: -3.14..-0.42, Z: 0..2.60)
    create_box("Bath_Floor_Tile", col, (4.72, -1.78, -0.06), (2.52, 2.72, 0.10), mats["BathTile"], uv_scale=0.55)
    create_box("Bath_Threshold", col, (3.46, -2.00, 0.005), (0.15, 0.84, 0.03), mats["WoodDark"], bevel=0.004)
    create_box("Bath_Wall_South", col, (4.72, -3.14, 1.30), (2.52, 0.12, 2.60), mats["BathTile"], uv_scale=0.55)
    create_box("Bath_Wall_North", col, (4.72, -0.42, 1.30), (2.52, 0.12, 2.60), mats["BathTile"], uv_scale=0.55)
    # East Bath Wall pierced cleanly around non-opening fixed clerestory window (Y: -2.62..-1.86, Z: 1.82..2.22)
    create_box("Bath_Wall_East_Bot", col, (5.98, -1.78, 0.91), (0.12, 2.84, 1.82), mats["BathTile"], uv_scale=0.55)
    create_box("Bath_Wall_East_Top", col, (5.98, -1.78, 2.41), (0.12, 2.84, 0.38), mats["BathTile"], uv_scale=0.55)
    create_box("Bath_Wall_East_S", col, (5.98, -2.91, 2.02), (0.12, 0.58, 0.40), mats["BathTile"], uv_scale=0.55)
    create_box("Bath_Wall_East_N", col, (5.98, -1.11, 2.02), (0.12, 1.50, 0.40), mats["BathTile"], uv_scale=0.55)
    create_box("Bath_Ceiling", col, (4.72, -1.78, 2.58), (2.56, 2.84, 0.08), mats["PlasterWall"])
    create_box("Roof_Bath_Annex", col, (4.76, -1.78, 2.76), (2.78, 3.04, 0.08), mats["RoofTile_Dark"], rot_deg=(0, 11, 0), uv_scale=0.5)

    # 3-Piece Jamb + Interactive Bathroom Door Built Closed (rot_deg=(0,0,0), hinge at Y=-2.38 swings -80 deg cleanly in Unity)
    create_box("Bath_Door_JambS", col, (3.46, -2.41, 1.04), (0.17, 0.055, 2.08), mats["WoodDark"], bevel=0.005)
    create_box("Bath_Door_JambN", col, (3.46, -1.59, 1.04), (0.17, 0.055, 2.08), mats["WoodDark"], bevel=0.005)
    create_box("Bath_Door_Header", col, (3.46, -2.00, 2.07), (0.17, 0.88, 0.06), mats["WoodDark"], bevel=0.005)
    create_box("Bath_Door_Panel", col, (3.46, -2.00, 1.01), (0.04, 0.76, 2.02), mats["WoodFloor"], bevel=0.004)
    create_box("Bath_Door_FrostStrip", col, (3.46, -1.78, 1.44), (0.044, 0.10, 0.92), mats["HanjiPaper"])
    create_box("Bath_Door_Handle", col, (3.46, -1.68, 1.00), (0.12, 0.045, 0.026), mats["MetalBrass"], bevel=0.004)
    create_box("Bath_Switch_Plate", col, (3.37, -1.42, 1.15), (0.018, 0.08, 0.12), mats["CeramicWhite"], bevel=0.003)

    # Ceramic Rimless Toilet + Towel Shelf (South-West Bath zone Y = -2.74)
    create_cylinder("Bath_Toilet_Base", col, (3.98, -2.70, 0.17), 0.16, 0.34, mats["CeramicWhite"], segs=16, radius2=0.19)
    create_sculpted_cushion("Bath_Toilet_Seat", col, (3.98, -2.68, 0.38), (0.36, 0.42, 0.06), mats["CeramicWhite"], pinch=0.15)
    create_box("Bath_Toilet_Tank", col, (3.98, -2.95, 0.56), (0.38, 0.18, 0.38), mats["CeramicWhite"], bevel=0.02)
    create_cylinder("Bath_Toilet_FlushBtn", col, (3.98, -2.95, 0.76), 0.018, 0.015, mats["StainlessSteel"], segs=12)
    create_cylinder("Bath_Toilet_Roll", col, (3.66, -2.84, 0.62), 0.052, 0.11, mats["CushionCream"], segs=12, rot_deg=(0, 90, 0))
    create_box("Bath_TowelShelf", col, (3.98, -2.96, 1.44), (0.54, 0.20, 0.025), mats["WoodFloor"], bevel=0.004)
    create_cylinder("Bath_Towel_A", col, (3.86, -2.96, 1.50), 0.048, 0.18, mats["CushionCream"], segs=12, rot_deg=(90, 0, 0))
    create_cylinder("Bath_Towel_B", col, (4.08, -2.96, 1.50), 0.048, 0.18, mats["CushionB"], segs=12, rot_deg=(90, 0, 0))

    # Floating Vanity + Ceramic Basin + Backlit Mirror (North-West wall facing -Y, clear of door swing)
    create_box("Bath_Vanity_Cabinet", col, (4.14, -0.72, 0.64), (0.76, 0.44, 0.28), mats["WoodDark"], bevel=0.006)
    create_box("Bath_Vanity_Top", col, (4.14, -0.72, 0.795), (0.78, 0.46, 0.03), mats["CeramicWhite"], bevel=0.005)
    create_cylinder("Bath_Vanity_Basin", col, (4.14, -0.74, 0.83), 0.17, 0.08, mats["CeramicWhite"], segs=18)
    create_tube_polyline("Bath_Vanity_Faucet", col, [Vector((4.14, -0.56, 0.82)), Vector((4.14, -0.56, 0.96)), Vector((4.14, -0.68, 0.99))], 0.012, mats["StainlessSteel"])
    create_box("Bath_Mirror_Frame", col, (4.14, -0.495, 1.42), (0.64, 0.04, 0.86), mats["WoodDark"], bevel=0.005)
    create_box("Bath_Mirror_Glass", col, (4.14, -0.518, 1.42), (0.56, 0.01, 0.78), mats["MirrorGlass"])

    # North-East Wet Zone: Piano-Key Thermostatic Sunflower Rain Shower + Glass Partition
    create_box("Bath_Shower_Screen", col, (5.42, -1.30, 1.02), (0.96, 0.016, 2.00), mats["GlassClear"])
    create_box("Bath_Shower_MixerBar", col, (5.84, -0.86, 1.02), (0.08, 0.34, 0.065), mats["ObsidianBlack"], bevel=0.008)
    for k_i, ky in enumerate((-0.96, -0.89, -0.82, -0.75)):
        create_box(f"Bath_Shower_Key_{k_i}", col, (5.80, ky, 1.02), (0.025, 0.052, 0.038), mats["StainlessSteel"], bevel=0.004)
    shw_imp = import_cc0_prop("sh3d_sunflower_shower", col, "CC0_Bath_SunflowerShower", (5.82, -0.86, 1.06), target_height=1.02, rot_deg=(0, 0, -90), max_tris=2800)
    create_tube_polyline("Bath_Shower_RiserArm", col, [Vector((5.82, -0.86, 1.12)), Vector((5.82, -0.86, 1.98)), Vector((5.72, -0.86, 2.10)), Vector((5.42, -0.86, 2.08))], 0.013, mats["StainlessSteel"], segs=12)
    create_cylinder("Bath_Shower_RainHead", col, (5.42, -0.86, 2.04), 0.155, 0.022, mats["StainlessSteel"], segs=24)
    create_box("Bath_Shower_Drain", col, (5.42, -0.86, -0.008), (0.20, 0.14, 0.012), mats["MetalDark"])

    # South-East Zone: Full-Size Adult 1.70m Freestanding Jeju Soaking Bathtub + Fitted Oval Hot Water + Bamboo Caddy
    tub_imp = import_cc0_prop("sh3d_island_bath", col, "CC0_Bath_SoakingTub", (5.36, -2.24, -0.01), target_width=1.70, rot_deg=(0, 0, 90), max_tris=6800)
    if tub_imp is None:
        create_box("Bath_Tub_Shell", col, (5.36, -2.24, 0.30), (0.86, 1.70, 0.60), mats["CeramicWhite"], bevel=0.08)
    water_disc = create_cylinder("Bath_Water_Surface", col, (5.36, -2.24, 0.42), 1.0, 0.022, mats["BathWater"], segs=32)
    for v in water_disc.data.vertices:
        v.co = Vector((v.co.x * 0.315, v.co.y * 0.670, v.co.z))
    water_disc.data.update()
    create_box("Bath_Tub_Caddy", col, (5.36, -2.02, 0.635), (0.78, 0.19, 0.022), mats["WoodFloor"], bevel=0.004)
    create_cylinder("Bath_Tub_Soap", col, (5.28, -2.02, 0.68), 0.032, 0.072, mats["Terracotta"], segs=12)

    create_cylinder("Bath_CeilingLight", col, (4.72, -1.78, 2.53), 0.16, 0.02, mats["HanjiGlow"], segs=18)
    create_box("Bath_VentFan", col, (5.42, -0.86, 2.535), (0.24, 0.24, 0.015), mats["CeramicWhite"])
    # Fixed Non-Opening Architectural Clerestory Window (고정식 픽스창 — lets outdoor light & treetop view into tub cleanly)
    create_box("Bath_Clerestory_FrameT", col, (5.98, -2.24, 2.21), (0.15, 0.80, 0.036), mats["ObsidianBlack"], bevel=0.004)
    create_box("Bath_Clerestory_FrameB", col, (5.98, -2.24, 1.83), (0.16, 0.80, 0.038), mats["WoodDark"], bevel=0.004)
    create_box("Bath_Clerestory_FrameS", col, (5.98, -2.62, 2.02), (0.15, 0.036, 0.40), mats["ObsidianBlack"], bevel=0.004)
    create_box("Bath_Clerestory_FrameN", col, (5.98, -1.86, 2.02), (0.15, 0.036, 0.40), mats["ObsidianBlack"], bevel=0.004)
    create_box("Bath_Clerestory_Glass", col, (5.98, -2.24, 2.02), (0.012, 0.72, 0.35), mats["GlassClear"])

    # Detailed Inverter Split AC (Imported SH3D base + sculpted matte louver fascia + LED display + Exterior CC0 Condenser)
    import_cc0_prop("sh3d_ac_split", col, "Wall_AC_Unit", (0.72, -2.67, 2.98), target_width=0.92, rot_deg=(0, 0, 180), max_tris=900)
    create_box("Wall_AC_TrimBar", col, (0.72, -2.575, 3.06), (0.88, 0.016, 0.018), mats["StainlessSteel"], bevel=0.003)
    create_box("Wall_AC_LouverVane", col, (0.72, -2.578, 3.005), (0.82, 0.028, 0.018), mats["ObsidianBlack"], rot_deg=(-28, 0, 0), bevel=0.003)
    create_decal_quad("Wall_AC_LED", col, (0.94, -2.565, 3.12), 0.13, 0.065, Vector((0.0, 1.0, 0.0)), mats["ACLedDisplay"])
    create_box("Ext_AC_Plinth", col, (-5.06, -0.35, -0.06), (0.48, 0.88, 0.10), mats["JejuBasalt"], bevel=0.01)
    import_cc0_prop("exterior_aircon_unit", col, "CC0_Exterior_AC_Unit", (-5.04, -0.35, -0.01), target_height=0.68, rot_deg=(0, 0, 180), max_tris=2800)

    # Matte plaster ceiling panels framed by exposed dark rafters (symmetric expanded roof span -4.83..+3.53)
    slope_deg = math.degrees(math.atan2(1.17, 4.18))
    half_len = math.hypot(1.17, 4.18) + 0.35
    create_box("Ceiling_Wood_Left", col, (-2.74, 0.0, 4.44), (half_len - 0.1, 5.72, 0.06), mats["PlasterWall"], rot_deg=(0.0, -slope_deg, 0.0), uv_scale=0.4)
    create_box("Ceiling_Wood_Right", col, (1.44, 0.0, 4.44), (half_len - 0.1, 5.72, 0.06), mats["PlasterWall"], rot_deg=(0.0, slope_deg, 0.0), uv_scale=0.4)
    create_box("Roof_Slope_Left", col, (-2.80, 0.0, 4.55), (half_len, 6.20, 0.10), mats["RoofTile_Dark"], rot_deg=(0.0, -slope_deg, 0.0), uv_scale=0.45)
    create_box("Roof_Slope_Right", col, (1.50, 0.0, 4.55), (half_len, 6.20, 0.10), mats["RoofTile_Dark"], rot_deg=(0.0, slope_deg, 0.0), uv_scale=0.45)
    create_box("Roof_Ridge_Cap", col, (-0.65, 0.0, 5.14), (0.34, 6.24, 0.14), mats["RoofTile_Dark"], bevel=0.01)

    for y in (-2.2, -1.1, 0.0, 1.1, 2.2):
        create_box(f"Rafter_L_{y:.1f}", col, (-2.65, y, 4.37), (4.24, 0.095, 0.13), mats["WoodDark"], rot_deg=(0.0, -slope_deg, 0.0), bevel=0.008)
        create_box(f"Rafter_R_{y:.1f}", col, (1.35, y, 4.37), (4.24, 0.095, 0.13), mats["WoodDark"], rot_deg=(0.0, slope_deg, 0.0), bevel=0.008)

    create_cylinder("Ceiling_Pendant_Cord", col, (0.48, -0.30, 3.88), 0.005, 1.62, mats["MetalDark"], segs=8)
    create_cylinder("Ceiling_Pendant_Shade", col, (0.48, -0.30, 3.04), 0.22, 0.17, mats["HanjiGlow"], segs=22)
    create_cylinder("Ceiling_Pendant_RingT", col, (0.48, -0.30, 3.125), 0.226, 0.018, mats["WoodDark"], segs=22)
    create_cylinder("Ceiling_Pendant_RingB", col, (0.48, -0.30, 2.955), 0.226, 0.018, mats["WoodDark"], segs=22)
    create_cylinder("UnderLoft_Downlight_A", col, (0.35, 1.72, 2.125), 0.06, 0.015, mats["HanjiGlow"], segs=16)
    create_cylinder("UnderLoft_Downlight_B", col, (1.65, 1.72, 2.125), 0.06, 0.015, mats["HanjiGlow"], segs=16)

    # Modern Fusion Cafe-Style Panoramic Full-Glass Sliding Doors (100% clear view even when closed!) + Interactive Sheer Curtains
    create_box("Terrace_DoorFrame_Top", col, (0.70, 2.82, 2.18), (3.04, 0.19, 0.12), mats["WoodDark"], bevel=0.008)
    create_box("Terrace_DoorFrame_L", col, (-0.75, 2.82, 1.09), (0.10, 0.19, 2.18), mats["WoodDark"], bevel=0.006)
    create_box("Terrace_DoorFrame_R", col, (2.15, 2.82, 1.09), (0.10, 0.19, 2.18), mats["WoodDark"], bevel=0.006)
    create_box("Terrace_DoorTrack_Top", col, (0.70, 2.82, 2.115), (2.90, 0.135, 0.028), mats["ObsidianBlack"])
    create_box("Terrace_DoorTrack_Bot", col, (0.70, 2.82, 0.018), (2.94, 0.155, 0.036), mats["ObsidianBlack"])

    def build_cafe_glass_door(prefix: str, cx: float, cy: float, has_pull: bool):
        w, h = 0.96, 2.08
        create_box(f"{prefix}_StileL", col, (cx - w * 0.48, cy, 1.06), (0.038, 0.032, h), mats["ObsidianBlack"], bevel=0.004)
        create_box(f"{prefix}_StileR", col, (cx + w * 0.48, cy, 1.06), (0.038, 0.032, h), mats["ObsidianBlack"], bevel=0.004)
        create_box(f"{prefix}_RailB", col, (cx, cy, 0.065), (w, 0.032, 0.09), mats["ObsidianBlack"], bevel=0.004)
        create_box(f"{prefix}_RailT", col, (cx, cy, 2.08), (w, 0.032, 0.055), mats["ObsidianBlack"], bevel=0.004)
        create_box(f"{prefix}_TransomBar", col, (cx, cy, 1.66), (w - 0.06, 0.022, 0.022), mats["ObsidianBlack"])
        create_box(f"{prefix}_Glass", col, (cx, cy, 1.07), (w - 0.07, 0.010, h - 0.12), mats["GlassClear"])
        if has_pull:
            create_box(f"{prefix}_PullIn", col, (cx + 0.39, cy - 0.028, 1.04), (0.022, 0.020, 0.32), mats["MetalBrass"], bevel=0.004)
            create_box(f"{prefix}_PullOut", col, (cx + 0.39, cy + 0.028, 1.04), (0.022, 0.020, 0.32), mats["MetalBrass"], bevel=0.004)

    # Built in welcoming wide-open cafe position (Fixed left, Mid & Lead stacked neatly beside it; slides right to seal completely with clear glass)
    build_cafe_glass_door("Terrace_CafeDoor_Fixed", -0.24, 2.78, False)
    build_cafe_glass_door("Terrace_CafeDoor_Mid", -0.04, 2.82, False)
    build_cafe_glass_door("Terrace_CafeDoor_Lead", 0.16, 2.86, True)

    create_cylinder("Curtain_Rod", col, (0.70, 2.62, 2.13), 0.012, 3.12, mats["MetalBrass"], segs=10, rot_deg=(0, 90, 0))
    create_pleated_curtain("Curtain_Left", col, (-0.56, 2.62, 1.10), 0.42, 2.02, mats["SheerCurtain"], folds=8)
    create_pleated_curtain("Curtain_Right", col, (1.96, 2.62, 1.10), 0.42, 2.02, mats["SheerCurtain"], folds=8)

    # 2F Attic Loft Mezzanine + Grounded Corner Structural Support Post & Timber Knee Braces (sloping post->beam)
    create_box("Loft_Floor_Slab", col, (1.315, 1.765, 2.19), (4.13, 2.03, 0.12), mats["WoodFloor"], uv_scale=0.35)
    create_box("Loft_Front_Fascia", col, (1.315, 0.75, 2.19), (4.16, 0.095, 0.19), mats["WoodDark"], bevel=0.008)
    create_box("Loft_Left_Beam", col, (-0.75, 1.765, 2.19), (0.095, 2.06, 0.19), mats["WoodDark"], bevel=0.008)
    create_box("Loft_Back_Post", col, (-0.84, 2.72, 1.12), (0.12, 0.12, 2.24), mats["WoodDark"], bevel=0.008)
    create_box("Loft_Front_Plinth", col, (-0.75, 0.76, 0.05), (0.17, 0.17, 0.10), mats["JejuBasalt"], bevel=0.01)
    create_box("Loft_Front_Post", col, (-0.75, 0.76, 1.10), (0.13, 0.13, 2.18), mats["WoodDark"], bevel=0.008)
    create_box("Loft_KneeBrace", col, (-0.75, 0.97, 1.93), (0.075, 0.54, 0.075), mats["WoodDark"], rot_deg=(45, 0, 0), bevel=0.006)
    create_box("Loft_KneeBrace_X", col, (-0.54, 0.76, 1.93), (0.54, 0.075, 0.075), mats["WoodDark"], rot_deg=(0, -45, 0), bevel=0.006)

    # Loft Railing with turned-cap newel posts
    rail_z_top = 3.05
    create_box("Loft_Rail_FrontTop", col, (0.85, 0.76, rail_z_top), (3.24, 0.075, 0.06), mats["WoodDark"], bevel=0.008)
    for rx in (-0.75, -0.35, 0.05, 0.45, 0.85, 1.25, 1.65, 2.05, 2.45):
        is_main = rx in (-0.75, 0.85, 2.45)
        wpost = 0.075 if is_main else 0.042
        create_box(f"Loft_Rail_PostF_{rx:.2f}", col, (rx, 0.76, 2.65), (wpost, wpost, 0.80), mats["WoodDark"], bevel=0.005)
        if is_main:
            create_box(f"Loft_Rail_CapF_{rx:.2f}", col, (rx, 0.76, 3.095), (0.095, 0.095, 0.03), mats["WoodDark"], bevel=0.006)
    create_box("Loft_Rail_SideTop", col, (-0.75, 1.76, rail_z_top), (0.075, 2.02, 0.06), mats["WoodDark"], bevel=0.008)
    for ry in (1.16, 1.56, 1.96, 2.36, 2.74):
        create_box(f"Loft_Rail_PostS_{ry:.2f}", col, (-0.75, ry, 2.65), (0.042, 0.042, 0.80), mats["WoodDark"], bevel=0.004)

    # Bullnose Staircase + Ramp Collider (shifted north to y0=-1.45 to keep South-East bathroom hallway clear)
    num_steps = 11
    y0, y1, z1 = -1.45, 0.75, 2.25
    step_dy = (y1 - y0) / num_steps
    step_dz = z1 / num_steps
    for i in range(num_steps):
        sy = y0 + (i + 0.5) * step_dy
        sz = (i + 0.5) * step_dz
        create_box(f"Stair_Tread_{i:02d}", col, (2.92, sy, sz), (0.88, step_dy + 0.03, step_dz), mats["WoodFloor"], bevel=0.009)
    stair_len = math.hypot(y1 - y0, z1)
    stair_ang = math.degrees(math.atan2(z1, y1 - y0))
    create_box("Stair_Stringer", col, (2.46, (y0 + y1) * 0.5, z1 * 0.5), (0.065, stair_len + 0.12, 0.17), mats["WoodDark"], rot_deg=(stair_ang, 0, 0), bevel=0.006)
    create_box("Stair_Handrail", col, (2.46, (y0 + y1) * 0.5, z1 * 0.5 + 0.80), (0.06, stair_len + 0.14, 0.055), mats["WoodDark"], rot_deg=(stair_ang, 0, 0), bevel=0.008)
    for k in range(6):
        t = k / 5.0
        create_box(f"Stair_Post_{k}", col, (2.46, y0 + t * (y1 - y0), t * z1 + 0.40), (0.045, 0.045, 0.82), mats["WoodDark"], bevel=0.004)

    ramp_verts = [
        (2.48, y0 - 0.05, 0.0), (3.36, y0 - 0.05, 0.0), (3.36, y1, z1), (2.48, y1, z1),
        (2.48, y0 - 0.05, -0.08), (3.36, y0 - 0.05, -0.08), (3.36, y1, z1 - 0.08), (2.48, y1, z1 - 0.08),
    ]
    rm = bpy.data.meshes.new("Stairs_Ramp_Collider")
    rm.from_pydata(ramp_verts, [], [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)])
    rm.update()
    robj = bpy.data.objects.new("Stairs_Ramp_Collider", rm)
    robj.data.materials.append(mats["WoodDark"])
    link_to_collection(robj, col)
    add_uvs(robj)

    # Korean Veranda Eaves + Sculpted Curved Roof Tiles (수키와/막새기와!)
    eave_ang = math.degrees(math.atan2(0.40, 2.30))
    create_box("Veranda_Eaves_Deck", col, (0.95, 4.00, 2.50), (5.34, 2.35, 0.08), mats["WoodDark"], rot_deg=(-eave_ang, 0, 0))
    create_box("Veranda_Eaves_Roof", col, (0.95, 4.00, 2.55), (5.38, 2.38, 0.05), mats["RoofTile_Dark"], rot_deg=(-eave_ang, 0, 0), uv_scale=0.5)
    # 22 sculpted ridge roof tile ribs (수키와) + circular eave-end medallions (막새기와)
    for ti in range(22):
        tx = -1.58 + ti * (5.06 / 21.0)
        create_cylinder(f"Veranda_TileRib_{ti:02d}", col, (tx, 4.01, 2.615), 0.048, 2.36, mats["RoofTile_Dark"], segs=8, rot_deg=(90 - eave_ang, 0, 0))
        create_cylinder(f"Veranda_TileCap_{ti:02d}", col, (tx, 5.18, 2.41), 0.052, 0.025, mats["RoofTile_Dark"], segs=10, rot_deg=(90 - eave_ang, 0, 0))

    for ex in (-1.50, -0.68, 0.14, 0.96, 1.78, 2.60, 3.40):
        create_box(f"Veranda_Rafter_{ex:.2f}", col, (ex, 4.00, 2.40), (0.08, 2.30, 0.10), mats["WoodDark"], rot_deg=(-eave_ang, 0, 0), bevel=0.005)
    create_box("Veranda_HeaderBeam", col, (0.95, 4.68, 2.22), (4.98, 0.11, 0.14), mats["WoodDark"], bevel=0.006)
    for px in (-1.42, 3.32):
        create_box(f"Veranda_Plinth_{px:.2f}", col, (px, 4.68, 0.08), (0.18, 0.18, 0.08), mats["JejuBasalt"], bevel=0.01)
        create_box(f"Veranda_Post_{px:.2f}", col, (px, 4.68, 1.16), (0.125, 0.125, 2.12), mats["WoodDark"], bevel=0.008)


# =====================================================================
# 2. FURNITURE 1F (CONCEPT-3 CONSISTENT KOREAN STUDIO + FEATURE WALL)
# =====================================================================
def build_furniture_1f(col, mats):
    # SW Entryway (expanded -1.10m West): Korean Floating Shoe Cabinet + Recessed MENU Niche + Shoes & Slippers
    wx_shift = -1.10
    create_box("Entry_ShoeCabinet_Tall", col, (-3.43 + wx_shift, -2.62, 1.12), (0.28, 0.24, 2.24), mats["WoodDark"], bevel=0.006)
    create_box("Entry_ShoeCabinet_Lower", col, (-3.43 + wx_shift, -1.96, 0.31), (0.28, 1.06, 0.40), mats["WoodFloor"], bevel=0.006)
    create_box("Entry_ShoeCabinet_UnderLED", col, (-3.46 + wx_shift, -1.96, 0.095), (0.04, 1.00, 0.014), mats["HanjiGlow"])
    create_box("Entry_ShoeCabinet_Upper", col, (-3.43 + wx_shift, -1.96, 2.02), (0.28, 1.06, 0.42), mats["WoodDark"], bevel=0.006)
    create_box("Entry_ShoeCabinet_NicheBack", col, (-3.575 + wx_shift, -1.96, 1.18), (0.016, 1.06, 1.32), mats["WoodDark"])
    create_box("Entry_ShoeCabinet_NicheLED", col, (-3.44 + wx_shift, -1.96, 1.805), (0.03, 0.96, 0.012), mats["HanjiGlow"])

    # Coir Welcome Mat + Outdoor Street Shoes in Sunken Vestibule (Z = -0.06) + Indoor Linen Slippers past 중문
    create_box("Entry_CoirMat", col, (-2.80 + wx_shift, -2.42, -0.056), (0.72, 0.44, 0.008), mats["WovenRug"], bevel=0.003)
    import_cc0_prop("sh3d_shoes", col, "CC0_Entry_Shoes", (-2.44 + wx_shift, -2.48, -0.06), target_width=0.24, rot_deg=(0, 0, 175), max_tris=1500)
    for idx, sy in enumerate((-1.18, -0.94)):
        create_sculpted_cushion(f"Entry_Slipper_L_{idx}", col, (-3.12 + wx_shift, sy - 0.055, 0.018), (0.24, 0.09, 0.035), mats["CushionB"])
        create_sculpted_cushion(f"Entry_Slipper_R_{idx}", col, (-3.12 + wx_shift, sy + 0.055, 0.018), (0.24, 0.09, 0.035), mats["CushionCream"])

    # Clean Minimal MENU Panel Bezel recessed cleanly into Shoe Cabinet alcove on -X Wall
    create_box("SpawnPanel_Frame", col, (-3.555 + wx_shift, -1.96, 1.34), (0.036, 1.04, 0.58), mats["WoodDark"], bevel=0.008)
    create_box("SpawnPanel_Backplate", col, (-3.532 + wx_shift, -1.96, 1.34), (0.014, 0.98, 0.52), mats["MetalDark"])

    # Compact Mid-West System Kitchenette (Y = -1.32..-0.02, hugging expanded -4.76 West wall)
    create_box("Kitchen_ToeKick", col, (-3.30 + wx_shift, -0.67, 0.045), (0.52, 1.28, 0.09), mats["WoodDark"])
    create_box("Kitchen_Counter_Base", col, (-3.26 + wx_shift, -0.67, 0.47), (0.62, 1.30, 0.78), mats["WoodFloor"], bevel=0.006)
    create_box("Kitchen_Counter_Top", col, (-3.26 + wx_shift, -0.67, 0.875), (0.64, 1.32, 0.035), mats["CeramicWhite"], bevel=0.005)
    create_box("Kitchen_Backsplash", col, (-3.575 + wx_shift, -0.67, 1.20), (0.02, 1.32, 0.64), mats["TileBacksplash"], bevel=0.003, uv_scale=0.8)

    # Undermount Sink + Gooseneck Faucet + 2-Burner Induction + Range Hood + Upper Cab
    create_box("Kitchen_Sink_Basin", col, (-3.26 + wx_shift, -1.00, 0.885), (0.42, 0.44, 0.025), mats["StainlessSteel"])
    create_tube_polyline(
        "Kitchen_Gooseneck_Faucet", col,
        [Vector((-3.44 + wx_shift, -1.00, 0.895)), Vector((-3.44 + wx_shift, -1.00, 1.07)), Vector((-3.39 + wx_shift, -1.00, 1.14)), Vector((-3.31 + wx_shift, -1.00, 1.13)), Vector((-3.28 + wx_shift, -1.00, 1.05))],
        0.012, mats["StainlessSteel"], segs=10
    )
    create_box("Kitchen_Induction_Glass", col, (-3.25 + wx_shift, -0.28, 0.895), (0.42, 0.46, 0.014), mats["LensGloss"], bevel=0.003)
    create_cylinder("Kitchen_Burner_A", col, (-3.25 + wx_shift, -0.39, 0.903), 0.072, 0.004, mats["MetalDark"], segs=18)
    create_cylinder("Kitchen_Burner_B", col, (-3.25 + wx_shift, -0.17, 0.903), 0.064, 0.004, mats["MetalDark"], segs=18)
    create_box("Kitchen_RangeHood", col, (-3.32 + wx_shift, -0.28, 1.70), (0.50, 0.60, 0.34), mats["StainlessSteel"], bevel=0.012)
    create_box("Kitchen_RangeHood_Flue", col, (-3.45 + wx_shift, -0.28, 2.66), (0.24, 0.28, 1.62), mats["StainlessSteel"])
    create_box("Kitchen_UpperCabinet", col, (-3.40 + wx_shift, -0.96, 1.84), (0.36, 0.72, 0.62), mats["WoodDark"], bevel=0.006)
    create_box("Kitchen_TaskLight", col, (-3.36 + wx_shift, -0.96, 1.525), (0.04, 0.66, 0.014), mats["HanjiGlow"])
    import_cc0_prop("vintage_electric_kettle", col, "CC0_Kitchen_Kettle", (-3.26 + wx_shift, -0.62, 0.892), target_height=0.25, rot_deg=(0, 0, 55), max_tris=2500)

    # Tall Modern Matte-Cream 2-Door Refrigerator (Y = +0.34)
    create_box("Kitchen_Fridge_Body", col, (-3.26 + wx_shift, 0.34, 0.92), (0.60, 0.58, 1.84), mats["CeramicWhite"], bevel=0.025)
    create_box("Kitchen_Fridge_Seam", col, (-2.958 + wx_shift, 0.34, 0.72), (0.012, 0.56, 0.015), mats["MetalDark"])
    create_box("Kitchen_Fridge_HandleTop", col, (-2.946 + wx_shift, 0.14, 1.24), (0.022, 0.025, 0.48), mats["MetalDark"], bevel=0.004)
    create_box("Kitchen_Fridge_HandleBot", col, (-2.946 + wx_shift, 0.14, 0.48), (0.022, 0.025, 0.32), mats["MetalDark"], bevel=0.004)

    # Interactive Stacked LG Objet WashTower Combo (Washer + Center LCD + Heat-Pump Dryer at Y = +1.00)
    wx, wy = -3.26 + wx_shift, 1.00
    create_box("WashTower_LowerBody", col, (wx, wy, 0.48), (0.62, 0.58, 0.96), mats["WashTowerBeige"], bevel=0.020)
    create_box("WashTower_UpperBody", col, (wx, wy, 1.44), (0.62, 0.58, 0.92), mats["WashTowerSage"], bevel=0.020)
    create_box("WashTower_CenterConsole", col, (wx + 0.305, wy, 0.97), (0.032, 0.54, 0.17), mats["ObsidianBlack"], rot_deg=(0, 18, 0), bevel=0.005)
    create_decal_quad("WashTower_UI_Quad", col, (wx + 0.325, wy, 0.97), 0.48, 0.14, Vector((0.95, 0.0, 0.31)), mats["WashTowerUI"])
    # Lower Washer Porthole + Inner Perforated Drum & Clothes (separately named for rotation in Unity)
    create_cylinder("WashTower_WashBezel", col, (wx + 0.312, wy, 0.48), 0.23, 0.028, mats["ObsidianBlack"], segs=26, rot_deg=(0, 90, 0))
    create_cylinder("WashTower_WashDrum", col, (wx + 0.26, wy, 0.48), 0.175, 0.08, mats["StainlessSteel"], segs=22, rot_deg=(0, 90, 0))
    create_box("WashTower_LaundryA", col, (wx + 0.295, wy - 0.04, 0.42), (0.04, 0.12, 0.09), mats["CushionA"], rot_deg=(18, 12, 0), bevel=0.012)
    create_box("WashTower_LaundryB", col, (wx + 0.295, wy + 0.05, 0.51), (0.04, 0.11, 0.08), mats["CushionCream"], rot_deg=(-24, -8, 0), bevel=0.012)
    create_cylinder("WashTower_WashDoor", col, (wx + 0.328, wy, 0.48), 0.195, 0.018, mats["WashTowerGlass"], segs=24, rot_deg=(0, 90, 0))
    # Upper Dryer Porthole
    create_cylinder("WashTower_DryBezel", col, (wx + 0.312, wy, 1.44), 0.22, 0.026, mats["ObsidianBlack"], segs=26, rot_deg=(0, 90, 0))
    create_cylinder("WashTower_DryDrum", col, (wx + 0.27, wy, 1.44), 0.165, 0.06, mats["MetalDark"], segs=20, rot_deg=(0, 90, 0))
    create_cylinder("WashTower_DryDoor", col, (wx + 0.326, wy, 1.44), 0.185, 0.016, mats["WashTowerGlass"], segs=24, rot_deg=(0, 90, 0))
    create_box("WashTower_DetergentDrawer", col, (wx + 0.308, wy - 0.18, 0.85), (0.018, 0.16, 0.06), mats["WashTowerBeige"], bevel=0.003)

    # Oak Slat Divider pushed cleanly north to Y = 1.38 separating Laundry & VR Desk
    for idx, sx in enumerate((-3.50, -3.39, -3.28, -3.17, -3.06, -2.95)):
        create_box(f"Kitchen_WoodSlatDivider_{idx}", col, (sx + wx_shift, 1.38, 1.25), (0.04, 0.07, 2.50), mats["WoodDark"], bevel=0.004)

    # Kitchen Island Dining Bar (아일랜드 식탁 — 1.05m wide cook aisle on West + 1.50m grand living walkway on East!)
    ix, iy = -2.62, -0.22
    create_box("Kitchen_Island_Base", col, (ix - 0.06, iy, 0.43), (0.58, 1.38, 0.86), mats["WoodDark"], bevel=0.008)
    for slat_i in range(9):
        sy_s = iy - 0.58 + slat_i * 0.145
        create_box(f"Kitchen_Island_Slat_{slat_i}", col, (ix + 0.235, sy_s, 0.43), (0.016, 0.045, 0.78), mats["WoodFloor"], bevel=0.003)
    create_box("Kitchen_Island_Top", col, (ix + 0.02, iy, 0.88), (0.78, 1.48, 0.042), mats["CeramicWhite"], bevel=0.008)
    create_cylinder("Kitchen_Island_Tray", col, (ix - 0.04, iy + 0.16, 0.912), 0.13, 0.022, mats["WoodFloor"], segs=22)
    create_cylinder("Kitchen_Island_Cup", col, (ix - 0.08, iy + 0.14, 0.955), 0.034, 0.075, mats["CeramicWhite"], segs=16)
    for p_i, py_p in enumerate((iy - 0.34, iy + 0.34)):
        create_cylinder(f"Kitchen_Island_Cord_{p_i}", col, (ix, py_p, 3.05), 0.004, 2.15, mats["MetalDark"], segs=8)
        create_cylinder(f"Kitchen_Island_Shade_{p_i}", col, (ix, py_p, 1.94), 0.075, 0.11, mats["MetalBrass"], segs=18, radius2=0.032)
        create_sphere(f"Kitchen_Island_Bulb_{p_i}", col, (ix, py_p, 1.90), (0.032, 0.032, 0.032), mats["HanjiGlow"], subdiv=1)
    for st_tag, sty in [("A", iy - 0.36), ("B", iy + 0.36)]:
        sx_s = ix + 0.48
        create_sculpted_cushion(f"Kitchen_Island_Stool_{st_tag}", col, (sx_s, sty, 0.63), (0.34, 0.34, 0.065), mats["CushionCream"], pinch=0.06)
        for lx_s in (-0.12, 0.12):
            for ly_s in (-0.12, 0.12):
                create_cylinder(f"Kitchen_StoolLeg_{st_tag}_{lx_s:+.2f}_{ly_s:+.2f}", col, (sx_s + lx_s, sty + ly_s, 0.305), 0.015, 0.61, mats["WoodDark"], segs=10)
        create_box(f"Kitchen_StoolFootrest_{st_tag}", col, (sx_s, sty, 0.21), (0.26, 0.26, 0.018), mats["MetalDark"], bevel=0.003)

    # Spacious Minimalist Living Room: Open Woven Carpet Only (clean open hangout & FBT floor space!)
    create_box("Lounge_WovenRug", col, (0.58, -0.32, 0.012), (2.78, 2.18, 0.024), mats["WovenRug"], bevel=0.008, uv_scale=0.8)

    # Slatted Korean Hanji Floor Lamp framing NE rug corner + Wall Clock on North wall
    lx, ly = 1.78, 0.56
    create_box("HanjiFloorLamp_Base", col, (lx, ly, 0.03), (0.31, 0.31, 0.05), mats["WoodDark"], bevel=0.005)
    create_box("HanjiFloorLamp_Top", col, (lx, ly, 0.65), (0.31, 0.31, 0.04), mats["WoodDark"], bevel=0.005)
    for cx in (-0.135, 0.135):
        for cy in (-0.135, 0.135):
            create_box(f"HanjiFloorLamp_Post_{cx:.2f}_{cy:.2f}", col, (lx + cx, ly + cy, 0.34), (0.025, 0.025, 0.62), mats["WoodDark"])
    for sz in (0.16, 0.30, 0.44, 0.56):
        create_box(f"HanjiFloorLamp_SlatX1_{sz:.2f}", col, (lx, ly - 0.135, sz), (0.28, 0.012, 0.015), mats["WoodDark"])
        create_box(f"HanjiFloorLamp_SlatX2_{sz:.2f}", col, (lx, ly + 0.135, sz), (0.28, 0.012, 0.015), mats["WoodDark"])
        create_box(f"HanjiFloorLamp_SlatY1_{sz:.2f}", col, (lx - 0.135, ly, sz), (0.012, 0.28, 0.015), mats["WoodDark"])
        create_box(f"HanjiFloorLamp_SlatY2_{sz:.2f}", col, (lx + 0.135, ly, sz), (0.012, 0.28, 0.015), mats["WoodDark"])
    create_cylinder("HanjiFloorLamp_Shade", col, (lx, ly, 0.34), 0.105, 0.54, mats["HanjiGlow"], segs=18)

    import_cc0_prop("wall_clock", col, "CC0_WallClock", (-1.55, 2.775, 2.15), target_height=0.38, rot_deg=(0, 0, 180), max_tris=1800)

    # South Feature Wall (-Y): 75" Smart TV + YamaPlayer + Console + Full-Height Mirror + Dedicated Mirror Menu + Botanical Print
    create_box("TV_Frame", col, (0.72, -2.745, 1.40), (2.02, 0.04, 1.16), mats["VRGear_Dark"], bevel=0.008)
    create_decal_quad("ProjectorScreen_Surface", col, (0.72, -2.722, 1.40), 1.96, 1.10, Vector((0.0, 1.0, 0.0)), mats["ProjectorScreen"])
    create_box("TV_Soundbar", col, (0.72, -2.68, 0.76), (1.15, 0.09, 0.07), mats["MetalDark"], bevel=0.01)

    create_box("MediaConsole_Body", col, (0.72, -2.48, 0.26), (2.16, 0.44, 0.36), mats["WoodDark"], bevel=0.008)
    create_box("MediaConsole_Top", col, (0.72, -2.48, 0.45), (2.20, 0.46, 0.03), mats["WoodFloor"], bevel=0.005)
    for lx in (-0.28, 0.72, 1.72):
        create_cylinder(f"MediaConsole_Foot_{lx:.2f}", col, (lx, -2.48, 0.04), 0.024, 0.08, mats["MetalDark"], segs=10)
    for sx in range(10):
        bx = -0.22 + sx * 0.21
        create_box(f"MediaConsole_Slat_{sx}", col, (bx, -2.255, 0.26), (0.035, 0.014, 0.30), mats["WoodFloor"])
    import_cc0_prop("cassette_player", col, "CC0_CassettePlayer", (0.05, -2.44, 0.465), target_height=0.12, rot_deg=(90, 0, 12), max_tris=2200)
    import_cc0_prop("potted_plant_02", col, "CC0_Console_Plant", (1.54, -2.44, 0.465), target_height=0.28, max_tris=2800, is_foliage=True)

    # Full-Height Wood-Framed Mirror (1.1m-1.8m avatars) + Dedicated Mirror Menu Plaque + Cushions + Potted Plants
    create_box("Mirror_Frame_Back", col, (-0.99, -2.74, 1.00), (0.96, 0.05, 1.96), mats["WoodDark"], bevel=0.008)
    create_box("Mirror_Surface_Placeholder", col, (-0.99, -2.712, 1.00), (0.86, 0.015, 1.84), mats["MirrorGlass"])
    create_box("MirrorPanel_Frame", col, (-1.69, -2.765, 1.18), (0.36, 0.035, 0.46), mats["WoodDark"], bevel=0.006)
    create_box("MirrorPanel_Backplate", col, (-1.69, -2.745, 1.18), (0.31, 0.014, 0.41), mats["MetalDark"])
    create_sculpted_cushion("Mirror_Cushion_01", col, (-1.24, -1.78, 0.06), (0.48, 0.48, 0.09), mats["CushionB"], rot_deg=(0, 0, 8))
    create_sculpted_cushion("Mirror_Cushion_02", col, (-0.70, -1.78, 0.06), (0.48, 0.48, 0.09), mats["CushionCream"], rot_deg=(0, 0, -10))
    import_cc0_prop("potted_plant_01", col, "CC0_Mirror_Plant", (2.10, -2.42, 0.0), target_height=0.74, max_tris=3800, is_foliage=True)
    import_cc0_prop("potted_plant_02", col, "CC0_TerraceCorner_Plant", (2.26, 2.52, 0.0), target_height=0.52, max_tris=2800, is_foliage=True)

    # 2nd Framed Botanical Gallery Print on South Wall right of TV / QvPen
    create_box("WallArt_Botanical_Frame", col, (2.76, -2.775, 1.54), (0.54, 0.028, 0.72), mats["WoodDark"], bevel=0.005)
    create_box("WallArt_Botanical_Mat", col, (2.76, -2.762, 1.54), (0.46, 0.012, 0.62), mats["CushionCream"])
    create_decal_quad("WallArt_Botanical_Art", col, (2.76, -2.754, 1.54), 0.40, 0.54, Vector((0.0, 1.0, 0.0)), mats["WallArtBotanical"])


# =====================================================================
# 3. FURNITURE 2F LOFT & BUILT-IN UNDER-STAIR / UNDER-LOFT STORAGE
# =====================================================================
def build_furniture_2f(col, mats):
    # Under-stair paneled drawer cabinet + low under-stair bookcase strictly below stair underside (zero clipping!)
    create_box("UnderStair_Cabinet", col, (2.92, 0.34, 0.57), (0.86, 0.76, 1.14), mats["WoodDark"], bevel=0.008)
    for dz in (0.22, 0.57, 0.92):
        create_box(f"UnderStair_DrawerFace_{dz:.2f}", col, (2.48, 0.34, dz), (0.025, 0.66, 0.25), mats["WoodFloor"], bevel=0.005)
        create_sphere(f"UnderStair_Knob_{dz:.2f}", col, (2.46, 0.34, dz), (0.018, 0.018, 0.018), mats["MetalBrass"], subdiv=1)

    create_box("UnderStair_Bookcase", col, (2.92, -0.34, 0.34), (0.84, 0.56, 0.68), mats["WoodDark"], bevel=0.006)
    for sz in (0.22, 0.46):
        create_box(f"UnderStair_BookShelf_{sz:.2f}", col, (2.88, -0.34, sz), (0.80, 0.50, 0.025), mats["WoodFloor"])

    # Slimmed Built-In Linen Wardrobe tucked flush against East wall for wide, airy hallway circulation!
    create_box("UnderLoft_Wardrobe", col, (3.04, 1.72, 1.04), (0.60, 1.44, 2.04), mats["WoodDark"], bevel=0.008)
    for wy in (1.36, 2.08):
        create_box(f"UnderLoft_Wardrobe_Door_{wy:.2f}", col, (2.73, wy, 1.04), (0.025, 0.70, 1.96), mats["WoodFloor"], bevel=0.005)
        create_box(f"UnderLoft_Wardrobe_Handle_{wy:.2f}", col, (2.71, wy + (0.26 if wy < 1.7 else -0.26), 1.05), (0.018, 0.022, 0.26), mats["MetalBrass"], bevel=0.004)

    # 2F Concept-3 Architectural Bunk-Bed Loft Mezzanine (Timber Canopy Posts + Headboard Cubby + Draped Privacy Curtains)
    create_box("Loft_Bed_Platform", col, (0.95, 2.02, 2.31), (1.96, 1.36, 0.12), mats["WoodDark"], bevel=0.01)
    create_sculpted_cushion("Loft_Futon_Mattress", col, (0.95, 2.02, 2.45), (1.86, 1.26, 0.16), mats["CushionCream"], pinch=0.05)
    create_sculpted_cushion("Loft_Blanket", col, (0.64, 2.02, 2.54), (1.28, 1.26, 0.085), mats["CushionA"], pinch=0.07)
    create_sculpted_cushion("Loft_Pillow_A", col, (1.60, 1.74, 2.58), (0.36, 0.48, 0.12), mats["CushionCream"], rot_deg=(0, -10, 6))
    create_sculpted_cushion("Loft_Pillow_B", col, (1.60, 2.28, 2.58), (0.36, 0.48, 0.12), mats["CushionB"], rot_deg=(0, -10, -5))
    # Bunk-Bed Canopy Corner Posts + Top Canopy Frame + Built-In Headboard Cubby Shelf & Warm Reading LED
    for bx_p in (-0.02, 1.92):
        for by_p in (1.34, 2.70):
            create_box(f"Loft_Bunk_Post_{bx_p:.2f}_{by_p:.2f}", col, (bx_p, by_p, 3.08), (0.075, 0.075, 1.68), mats["WoodDark"], bevel=0.006)
    create_box("Loft_Bunk_TopRail_F", col, (0.95, 1.34, 3.88), (2.02, 0.065, 0.075), mats["WoodDark"], bevel=0.006)
    create_box("Loft_Bunk_TopRail_B", col, (0.95, 2.70, 3.88), (2.02, 0.065, 0.075), mats["WoodDark"], bevel=0.006)
    create_box("Loft_Bunk_TopRail_L", col, (-0.02, 2.02, 3.88), (0.065, 1.42, 0.075), mats["WoodDark"], bevel=0.006)
    create_box("Loft_Bunk_TopRail_R", col, (1.92, 2.02, 3.88), (0.065, 1.42, 0.075), mats["WoodDark"], bevel=0.006)
    create_box("Loft_Bunk_Headboard", col, (1.91, 2.02, 2.72), (0.06, 1.32, 0.72), mats["WoodDark"], bevel=0.006)
    create_box("Loft_Bunk_HeadShelf", col, (1.82, 2.02, 2.86), (0.16, 1.24, 0.032), mats["WoodFloor"], bevel=0.004)
    create_box("Loft_Bunk_ReadLED", col, (1.84, 2.02, 2.838), (0.03, 1.08, 0.012), mats["HanjiGlow"])
    # Cozy Side Guard Slats + Draped Sheer Bunk Privacy Curtains (pulled gracefully to corners)
    for gz_b in (2.52, 2.68):
        create_box(f"Loft_Bunk_Guard_{gz_b:.2f}", col, (0.95, 1.34, gz_b), (1.88, 0.032, 0.055), mats["WoodFloor"], bevel=0.004)
    create_pleated_curtain("Loft_Bunk_Curtain_L", col, (0.20, 1.36, 3.06), 0.36, 1.54, mats["SheerCurtain"], folds=6)
    create_pleated_curtain("Loft_Bunk_Curtain_R", col, (1.70, 1.36, 3.06), 0.36, 1.54, mats["SheerCurtain"], folds=6)
    import_cc0_prop("throw_pillows_01", col, "CC0_Loft_ThrowPillow", (1.22, 2.38, 2.51), target_width=0.38, rot_deg=(0, 0, 28), max_tris=2200)

    # Bedside table + warm hanji night lamp + CC0 alarm clock + CC0 wooden bookshelf
    create_box("Loft_Bedside_Table", col, (1.76, 1.15, 2.43), (0.38, 0.38, 0.36), mats["WoodDark"], bevel=0.008)
    create_cylinder("Loft_Bedside_Lamp", col, (1.72, 1.12, 2.71), 0.082, 0.20, mats["HanjiGlow"], segs=16)
    import_cc0_prop("alarm_clock_01", col, "CC0_Loft_AlarmClock", (1.82, 1.24, 2.61), target_height=0.14, rot_deg=(0, 0, -145), max_tris=1800)

    bs = import_cc0_prop("wooden_bookshelf_worn", col, "Loft_Bookshelf", (-0.42, 2.48, 2.25), target_height=1.18, rot_deg=(0, 0, 90), max_tris=2800)
    if bs is None:
        create_box("Loft_Bookshelf", col, (-0.42, 2.48, 2.78), (0.58, 0.36, 1.06), mats["WoodDark"])

    # Draped dark wire + 13 warm Edison-style fairy light bulbs along loft
    wire_pts = []
    for i in range(13):
        t = i / 12.0
        fx = -0.58 + t * 2.86
        sag = 0.20 * math.sin(math.pi * t)
        fz = 3.74 - sag
        wire_pts.append(Vector((fx, 1.38, fz)))
        create_sphere(f"FairyBulb_{i:02d}", col, (fx, 1.38, fz - 0.025), (0.024, 0.024, 0.032), mats["FairyGlow"], subdiv=1)
    create_tube_polyline("FairyLight_Wire", col, wire_pts, 0.004, mats["MetalDark"], segs=6)


# =====================================================================
# 4. HYPER-DETAILED VRCHAT PLAYER DESK & EQUIPMENT
# =====================================================================
def build_vr_setup(col, mats):
    # =====================================================================
    # A. L-SHAPED PC + VR + MINI MAKER WORKBENCH (X: -3.52..-1.08, Y: 1.36..2.75)
    # =====================================================================
    create_box("Desk_Tabletop", col, (-3.15, 2.00, 0.74), (0.74, 1.28, 0.04), mats["WoodFloor"], bevel=0.009)
    for dy in (1.42, 2.58):
        create_box(f"Desk_LegFront_{dy:.2f}", col, (-2.84, dy, 0.36), (0.045, 0.045, 0.72), mats["MetalDark"], bevel=0.004)
        create_box(f"Desk_LegBack_{dy:.2f}", col, (-3.46, dy, 0.36), (0.045, 0.045, 0.72), mats["MetalDark"], bevel=0.004)
        create_box(f"Desk_LegFoot_{dy:.2f}", col, (-3.15, dy, 0.02), (0.68, 0.045, 0.04), mats["MetalDark"], bevel=0.004)
    create_box("Desk_Mat", col, (-3.02, 2.03, 0.764), (0.36, 0.64, 0.007), mats["VRGear_Dark"], bevel=0.003)

    # Extended Maker Return Wing along North Wall joining expanded West desk seamlessly at X = -3.88!
    create_box("Workbench_Return_Top", col, (-2.51, 2.46, 0.74), (2.74, 0.56, 0.04), mats["WoodFloor"], bevel=0.009)
    create_box("Workbench_LegFront", col, (-1.14, 2.24, 0.36), (0.045, 0.045, 0.72), mats["MetalDark"], bevel=0.004)
    create_box("Workbench_LegBack", col, (-1.14, 2.68, 0.36), (0.045, 0.045, 0.72), mats["MetalDark"], bevel=0.004)
    create_box("Workbench_LegFoot", col, (-1.14, 2.46, 0.02), (0.045, 0.50, 0.04), mats["MetalDark"], bevel=0.004)
    create_box("Workbench_Crossbar", col, (-2.51, 2.66, 0.67), (2.68, 0.035, 0.045), mats["MetalDark"], bevel=0.003)

    # Upper Shelf on West Wall + Calm Ink-Wash Gallery Print & Oak Tool Pegboard on North Wall
    create_box("Desk_WallShelf", col, (-3.46, 1.98, 1.88), (0.24, 1.04, 0.032), mats["WoodDark"], bevel=0.005)
    for sy in (1.62, 2.34):
        create_box(f"Desk_ShelfBracket_{sy:.2f}", col, (-3.52, sy, 1.81), (0.14, 0.022, 0.11), mats["MetalDark"])
    import_cc0_prop("book_encyclopedia_set_01", col, "CC0_Desk_Books", (-3.45, 2.24, 1.896), target_width=0.30, rot_deg=(0, 0, 90), max_tris=2200)
    import_cc0_prop("ceramic_vase_01", col, "CC0_Desk_Vase", (-3.45, 1.90, 1.896), target_height=0.22, max_tris=1800)
    import_cc0_prop("potted_plant_02", col, "CC0_Desk_ShelfPlant", (-3.45, 1.66, 1.896), target_height=0.26, max_tris=2400, is_foliage=True)

    create_box("JejuPoster_Frame", col, (-2.22, 2.775, 1.74), (0.54, 0.028, 0.72), mats["WoodDark"], bevel=0.005)
    create_box("JejuPoster_Mat", col, (-2.22, 2.762, 1.74), (0.46, 0.012, 0.62), mats["CushionCream"])
    create_decal_quad("JejuPoster_Art", col, (-2.22, 2.754, 1.74), 0.40, 0.54, Vector((0.0, -1.0, 0.0)), mats["PosterJeju"])

    create_box("Maker_Pegboard", col, (-2.22, 2.772, 1.04), (0.62, 0.022, 0.34), mats["WoodDark"], bevel=0.005)
    create_box("Maker_PegShelf", col, (-2.22, 2.71, 0.94), (0.34, 0.10, 0.018), mats["WoodFloor"], bevel=0.003)
    for px_t, col_t, h_t in [(-2.40, mats["ESDMat"], 0.14), (-2.33, mats["WireRed"], 0.15), (-2.04, mats["MultimeterYellow"], 0.13), (-1.97, mats["MetalDark"], 0.16)]:
        create_cylinder(f"Maker_Tool_{px_t:.2f}", col, (px_t, 2.748, 1.08), 0.009, h_t * 0.45, col_t, segs=12)
        create_cylinder(f"Maker_ToolShaft_{px_t:.2f}", col, (px_t, 2.748, 1.01), 0.003, h_t * 0.60, mats["StainlessSteel"], segs=8)

    # Flagship Matte Black Mesh Herman Miller Chair (~100만원대 Black Mesh — Smooth CAD Butterfly TriFlex + Y-Spine + Headrest)
    cx, cy, yaw = -2.42, 1.90, -24.0
    chair_rot = Euler((0.0, 0.0, math.radians(yaw)), "XYZ").to_matrix()
    def tw(lx: float, ly: float, lz: float) -> Vector:
        return Vector((cx, cy, 0.0)) + (chair_rot @ Vector((lx, ly, lz)))

    # 1. Matte Obsidian 5-Star Swivel Base + Quiet Roll Casters + Pneumatic Cylinder
    create_cylinder("Chair_Aeron_Hub", col, tw(0.0, 0.0, 0.115), 0.044, 0.075, mats["ObsidianBlack"], segs=22)
    create_cylinder("Chair_Aeron_GasSleeve", col, tw(0.0, 0.0, 0.215), 0.026, 0.22, mats["ObsidianBlack"], segs=18)
    create_cylinder("Chair_Aeron_GasPiston", col, tw(0.0, 0.0, 0.345), 0.015, 0.12, mats["MetalDark"], segs=16)
    for k in range(5):
        ang = k * (2.0 * math.pi / 5.0) + 0.28
        dx, dy = math.cos(ang), math.sin(ang)
        px, py = -dy, dx
        create_tube_polyline(
            f"Chair_Aeron_BaseLeg_{k}", col,
            [tw(dx * 0.032, dy * 0.032, 0.132), tw(dx * 0.15, dy * 0.15, 0.112), tw(dx * 0.275, dy * 0.275, 0.076), tw(dx * 0.335, dy * 0.335, 0.056)],
            0.016, mats["ObsidianBlack"], segs=14,
        )
        create_cylinder(f"Chair_Aeron_CasterStem_{k}", col, tw(dx * 0.335, dy * 0.335, 0.046), 0.011, 0.024, mats["MetalDark"], segs=14)
        create_box(f"Chair_Aeron_CasterHood_{k}", col, tw(dx * 0.335, dy * 0.335, 0.034), (0.052, 0.046, 0.030), mats["ObsidianBlack"], rot_deg=(0, 0, yaw + math.degrees(ang)), bevel=0.008)
        for wsgn in (-0.017, 0.017):
            create_cylinder(f"Chair_Aeron_Wheel_{k}_{wsgn:+.2f}", col, tw(dx * 0.335 + px * wsgn, dy * 0.335 + py * wsgn, 0.025), 0.025, 0.011, mats["ObsidianBlack"], segs=16, rot_deg=(90, 0, yaw + math.degrees(ang)))

    # 2. Sleek Harmonic Tilt Mechanism Box + Integrated Controls
    create_box("Chair_Aeron_TiltHousing", col, tw(0.01, 0.0, 0.392), (0.20, 0.15, 0.072), mats["ObsidianBlack"], rot_deg=(0, 0, yaw), bevel=0.014)
    create_cylinder("Chair_Aeron_TensionKnob", col, tw(0.02, 0.19, 0.388), 0.018, 0.036, mats["ObsidianBlack"], segs=16, rot_deg=(90, 0, yaw))
    create_cylinder("Chair_Aeron_HeightPaddle", col, tw(-0.02, 0.18, 0.395), 0.008, 0.045, mats["MetalDark"], segs=12, rot_deg=(0, 90, yaw - 16))

    # 3. Smooth Waterfall Seat Frame (64-seg closed smooth hoop) + High-Density Black Mesh (`Chair_Seat`)
    def seat_pt(u: float, v: float) -> Vector:
        lx = -0.01 + u * 0.215
        ly = v * 0.258
        waterfall = -0.030 * (max(0.0, (-u - 0.48) / 0.52) ** 1.55)
        bolster = 0.019 * (v * v)
        bowl = -0.020 * max(0.0, 1.0 - (u * u * 1.15 + v * v * 1.05))
        return tw(lx, ly, 0.456 + waterfall + bolster + bowl)

    seat_loop = []
    for k in range(64):
        th = 2.0 * math.pi * k / 64.0
        ct, st = math.cos(th), math.sin(th)
        su = math.copysign(abs(ct) ** 0.72, ct)
        sv = math.copysign(abs(st) ** 0.72, st)
        seat_loop.append(seat_pt(su, sv))
    create_tube_polyline("Chair_Aeron_SeatFrame", col, seat_loop, 0.017, mats["ObsidianBlack"], segs=14, closed=True)

    bm_sm = bmesh.new()
    uv_sm = bm_sm.loops.layers.uv.verify()
    nu_s, nv_s = 20, 20
    sm_grid = []
    for iu in range(nu_s + 1):
        uu = -1.0 + 2.0 * (iu / float(nu_s))
        v_limit = max(0.04, (max(0.0, 1.0 - (abs(uu) ** 2.77))) ** (1.0 / 2.77))
        row_v = []
        for iv in range(nv_s + 1):
            vv = (-1.0 + 2.0 * (iv / float(nv_s))) * v_limit
            row_v.append((bm_sm.verts.new(seat_pt(uu * 0.975, vv * 0.975)), uu, vv))
        sm_grid.append(row_v)
    for iu in range(nu_s):
        for iv in range(nv_s):
            v00, u00, w00 = sm_grid[iu][iv]
            v10, u10, w10 = sm_grid[iu + 1][iv]
            v11, u11, w11 = sm_grid[iu + 1][iv + 1]
            v01, u01, w01 = sm_grid[iu][iv + 1]
            f = bm_sm.faces.new((v00, v10, v11, v01))
            for lp, (ua, va) in zip(f.loops, ((u00, w00), (u10, w10), (u11, w11), (u01, w01))):
                lp[uv_sm].uv = (ua * 2.4 + 0.5, va * 2.6 + 0.5)
    bmesh.ops.recalc_face_normals(bm_sm, faces=bm_sm.faces)
    sm_mesh = bpy.data.meshes.new("Chair_Seat")
    bm_sm.to_mesh(sm_mesh)
    bm_sm.free()
    sm_obj = bpy.data.objects.new("Chair_Seat", sm_mesh)
    sm_obj.data.materials.append(mats["AeronMesh"])
    link_to_collection(sm_obj, col)
    for p in sm_obj.data.polygons:
        p.use_smooth = True
    ensure_lightmap_uv(sm_obj)

    # 4. Contoured Smooth Obsidian Backrest Frame (64-seg closed arch) + High-Density Breathable Black Mesh (`24x28`)
    def back_pt(u: float, v: float, extra_x: float = 0.0) -> Vector:
        lz = 0.765 + v * 0.268
        t_h = (v + 1.0) * 0.5
        half_w = 0.184 + 0.082 * math.sin(math.pi * (0.14 + 0.72 * t_h))
        ly = u * half_w
        lumbar_curve = -0.032 * math.exp(-(((v + 0.45) / 0.48) ** 2)) + 0.048 * max(0.0, v)
        wing_wrap = 0.028 * (u * u)
        lx = 0.215 + lumbar_curve + wing_wrap + extra_x
        return tw(lx, ly, lz)

    back_loop = []
    for k in range(64):
        th = 2.0 * math.pi * k / 64.0
        ct, st = math.cos(th), math.sin(th)
        su = math.copysign(abs(ct) ** 0.74, ct)
        sv = math.copysign(abs(st) ** 0.74, st)
        back_loop.append(back_pt(su, sv))
    create_tube_polyline("Chair_Aeron_BackFrame", col, back_loop, 0.017, mats["ObsidianBlack"], segs=14, closed=True)

    bm_bm = bmesh.new()
    uv_bm = bm_bm.loops.layers.uv.verify()
    nu_b, nv_b = 24, 28
    bm_grid = []
    for iv in range(nv_b + 1):
        vv = -1.0 + 2.0 * (iv / float(nv_b))
        u_limit = max(0.04, (max(0.0, 1.0 - (abs(vv) ** 2.70))) ** (1.0 / 2.70))
        row_b = []
        for iu in range(nu_b + 1):
            uu = (-1.0 + 2.0 * (iu / float(nu_b))) * u_limit
            row_b.append((bm_bm.verts.new(back_pt(uu * 0.975, vv * 0.975)), uu, vv))
        bm_grid.append(row_b)
    for iv in range(nv_b):
        for iu in range(nu_b):
            v00, u00, w00 = bm_grid[iv][iu]
            v10, u10, w10 = bm_grid[iv][iu + 1]
            v11, u11, w11 = bm_grid[iv + 1][iu + 1]
            v01, u01, w01 = bm_grid[iv + 1][iu]
            f = bm_bm.faces.new((v00, v10, v11, v01))
            for lp, (ua, va) in zip(f.loops, ((u00, w00), (u10, w10), (u11, w11), (u01, w01))):
                lp[uv_bm].uv = (ua * 2.5 + 0.5, va * 2.7 + 0.5)
    bmesh.ops.recalc_face_normals(bm_bm, faces=bm_bm.faces)
    bm_mesh = bpy.data.meshes.new("Chair_Aeron_BackMesh")
    bm_bm.to_mesh(bm_mesh)
    bm_bm.free()
    bm_obj = bpy.data.objects.new("Chair_Aeron_BackMesh", bm_mesh)
    bm_obj.data.materials.append(mats["AeronMesh"])
    link_to_collection(bm_obj, col)
    for p in bm_obj.data.polygons:
        p.use_smooth = True
    ensure_lightmap_uv(bm_obj)

    # 5. Seamless Matte Black Butterfly Spine + Dual PostureFit Cradle + Mesh Headrest (hugging rear contour cleanly)
    create_tube_polyline(
        "Chair_Aeron_YSpine_Trunk", col,
        [tw(0.04, 0.0, 0.398), tw(0.18, 0.0, 0.422), tw(0.242, 0.0, 0.495), back_pt(0.0, -0.58, 0.020), back_pt(0.0, -0.20, 0.020)],
        0.020, mats["ObsidianBlack"], segs=16,
    )
    create_sphere("Chair_Aeron_SpineHub", col, back_pt(0.0, -0.22, 0.020), (0.028, 0.028, 0.028), mats["ObsidianBlack"], subdiv=2)
    for ysgn in (-1.0, 1.0):
        create_tube_polyline(
            f"Chair_Aeron_YSpine_Wing_{ysgn:+.0f}", col,
            [back_pt(0.0, -0.22, 0.020), back_pt(ysgn * 0.44, -0.04, 0.018), back_pt(ysgn * 0.90, 0.14, 0.010)],
            0.013, mats["ObsidianBlack"], segs=14,
        )
        create_tube_polyline(
            f"Chair_Aeron_YSpine_Lower_{ysgn:+.0f}", col,
            [back_pt(0.0, -0.52, 0.020), back_pt(ysgn * 0.46, -0.45, 0.016), back_pt(ysgn * 0.85, -0.35, 0.008)],
            0.012, mats["ObsidianBlack"], segs=14,
        )
    # Smooth Curved Headrest Cradle atop upper arch (neck hidden neatly behind pad)
    create_tube_polyline(
        "Chair_Aeron_Headrest_Neck", col,
        [back_pt(0.0, 0.92, 0.014), tw(0.265, 0.0, 1.075), tw(0.242, 0.0, 1.14)],
        0.013, mats["ObsidianBlack"], segs=14,
    )
    hr_frame = create_cylinder("Chair_Aeron_Headrest_Pad", col, tw(0.218, 0.0, 1.155), 0.056, 0.25, mats["ObsidianBlack"], segs=22, rot_deg=(90, 0, yaw))
    for v in hr_frame.data.vertices:
        v.co = Vector((v.co.x * 0.62, v.co.y, v.co.z))
    hr_frame.data.update()

    # 6. Clean Underslung 4D Matte Black Armrests (curving cleanly from under TiltHousing, never cutting behind spine!)
    for asgn in (-1.0, 1.0):
        create_tube_polyline(
            f"Chair_Aeron_ArmStalk_{asgn:+.0f}", col,
            [tw(0.015, asgn * 0.075, 0.395), tw(0.015, asgn * 0.235, 0.415), tw(0.010, asgn * 0.285, 0.495), tw(0.005, asgn * 0.285, 0.648)],
            0.014, mats["ObsidianBlack"], segs=14,
        )
        create_box(f"Chair_Aeron_ArmPad_{asgn:+.0f}", col, tw(-0.025, asgn * 0.285, 0.668), (0.255, 0.088, 0.026), mats["ObsidianBlack"], rot_deg=(0, 0, yaw - asgn * 4.0), bevel=0.011)

    # =====================================================================
    # B. DUAL MONITORS (UNCHANGED 34" LG ULTRAWIDE + 24" CODING IDE)
    # =====================================================================
    m_center = Vector((-3.34, 2.02, 1.05))
    radius_curve = 1.45
    n_seg = 9
    span_deg = 27.0
    bm_scr = bmesh.new()
    bm_bez = bmesh.new()
    uv_scr = bm_scr.loops.layers.uv.verify()
    scr_h, bez_h = 0.335, 0.365
    for i in range(n_seg):
        t0, t1 = i / float(n_seg), (i + 1) / float(n_seg)
        a0 = math.radians(-span_deg * 0.5 + t0 * span_deg)
        a1 = math.radians(-span_deg * 0.5 + t1 * span_deg)
        x0 = m_center.x + radius_curve * (1.0 - math.cos(a0))
        y0 = m_center.y + radius_curve * math.sin(a0)
        x1 = m_center.x + radius_curve * (1.0 - math.cos(a1))
        y1 = m_center.y + radius_curve * math.sin(a1)
        v_bl = bm_scr.verts.new((x0 + 0.012, y0, m_center.z - scr_h * 0.5))
        v_br = bm_scr.verts.new((x1 + 0.012, y1, m_center.z - scr_h * 0.5))
        v_tr = bm_scr.verts.new((x1 + 0.012, y1, m_center.z + scr_h * 0.5))
        v_tl = bm_scr.verts.new((x0 + 0.012, y0, m_center.z + scr_h * 0.5))
        f = bm_scr.faces.new((v_bl, v_br, v_tr, v_tl))
        f.loops[0][uv_scr].uv = (t0, 0.0)
        f.loops[1][uv_scr].uv = (t1, 0.0)
        f.loops[2][uv_scr].uv = (t1, 1.0)
        f.loops[3][uv_scr].uv = (t0, 1.0)

        b_bl = bm_bez.verts.new((x0 - 0.015, y0, m_center.z - bez_h * 0.5))
        b_br = bm_bez.verts.new((x1 - 0.015, y1, m_center.z - bez_h * 0.5))
        b_tr = bm_bez.verts.new((x1 - 0.015, y1, m_center.z + bez_h * 0.5))
        b_tl = bm_bez.verts.new((x0 - 0.015, y0, m_center.z + bez_h * 0.5))
        bm_bez.faces.new((b_tl, b_tr, b_br, b_bl))
        f_bl = bm_bez.verts.new((x0 + 0.008, y0, m_center.z - bez_h * 0.5))
        f_br = bm_bez.verts.new((x1 + 0.008, y1, m_center.z - bez_h * 0.5))
        f_tr = bm_bez.verts.new((x1 + 0.008, y1, m_center.z + bez_h * 0.5))
        f_tl = bm_bez.verts.new((x0 + 0.008, y0, m_center.z + bez_h * 0.5))
        bm_bez.faces.new((f_bl, f_br, f_tr, f_tl))
        bm_bez.faces.new((b_tl, f_tl, f_tr, b_tr))
        bm_bez.faces.new((b_bl, b_br, f_br, f_bl))

    m_scr = bpy.data.meshes.new("Monitor_Main_Screen")
    bm_scr.to_mesh(m_scr)
    bm_scr.free()
    o_scr = bpy.data.objects.new("Monitor_Main_Screen", m_scr)
    o_scr.data.materials.append(mats["MonitorMain"])
    link_to_collection(o_scr, col)
    ensure_lightmap_uv(o_scr)

    m_bez = bpy.data.meshes.new("Monitor_Main_Bezel")
    bm_bez.to_mesh(m_bez)
    bm_bez.free()
    o_bez = bpy.data.objects.new("Monitor_Main_Bezel", m_bez)
    o_bez.data.materials.append(mats["VRGear_Dark"])
    link_to_collection(o_bez, col)
    add_uvs(o_bez)

    create_box("Monitor_Main_Chin", col, (-3.332, 2.02, 0.866), (0.024, 0.22, 0.022), mats["VRGear_Dark"], bevel=0.003)
    create_decal_quad("Monitor_LG_Chin", col, (-3.318, 2.02, 0.866), 0.14, 0.017, Vector((1.0, 0.0, 0.0)), mats["LGChin"])
    create_box("Monitor_Main_Stand", col, (-3.395, 2.02, 0.90), (0.042, 0.065, 0.27), mats["MetalDark"], rot_deg=(0, -6, 0), bevel=0.005)
    for wing_ang, wy in [(28, 1.92), (-28, 2.12)]:
        create_box(f"Monitor_LG_Wing_{wing_ang}", col, (-3.31, wy, 0.77), (0.24, 0.032, 0.016), mats["MetalDark"], rot_deg=(0, 0, wing_ang), bevel=0.004)
    create_cylinder("Monitor_LG_HexRing", col, (-3.368, 2.02, 1.05), 0.11, 0.014, mats["UltraGearRGB"], segs=6, rot_deg=(0, 90, 0), smooth=False)
    create_cylinder("Monitor_LG_HexHub", col, (-3.364, 2.02, 1.05), 0.095, 0.018, mats["VRGear_Dark"], segs=6, rot_deg=(0, 90, 0), smooth=False)

    create_box("Monitor_Side_Stand", col, (-3.32, 1.49, 0.94), (0.04, 0.05, 0.34), mats["MetalDark"], rot_deg=(0, 0, 26))
    create_box("Monitor_Side_Base", col, (-3.28, 1.49, 0.77), (0.14, 0.18, 0.015), mats["MetalDark"], rot_deg=(0, 0, 26), bevel=0.004)
    create_box("Monitor_Side_Bezel", col, (-3.26, 1.50, 1.12), (0.026, 0.31, 0.50), mats["VRGear_Dark"], rot_deg=(0, 0, 26), bevel=0.005)
    create_decal_quad("Monitor_Side_Screen", col, (-3.245, 1.507, 1.12), 0.285, 0.475, Vector((1.0, 0.0, 0.0)), mats["MonitorSide"], rot_z_deg=26.0)

    create_box("Monitor_Lightbar_Body", col, (-3.31, 2.02, 1.244), (0.028, 0.44, 0.022), mats["MetalDark"], bevel=0.005)
    create_box("Monitor_Lightbar_LED", col, (-3.296, 2.02, 1.232), (0.012, 0.40, 0.008), mats["HanjiGlow"])

    # =====================================================================
    # C. UNDER-DESK PC BUILDING SIMULATOR RTX 4090 TOWER (BELOW DESK TOP)
    # =====================================================================
    pc_x, pc_y = -3.08, 2.34
    stand_z = 0.036

    # Ventilated Oak & Matte Steel Under-Desk PC Floor Stand (Z: 0.000..0.036, Y: 2.208..2.472)
    for fx_s in (-0.215, 0.215):
        for fy_s in (-0.115, 0.115):
            create_cylinder(f"PC_FloorStand_Foot_{fx_s:+.2f}_{fy_s:+.2f}", col, (pc_x + fx_s, pc_y + fy_s, 0.008), 0.012, 0.016, mats["VRGear_Dark"], segs=10)
    create_box("PC_FloorStand_FrameL", col, (pc_x - 0.220, pc_y, 0.021), (0.022, 0.255, 0.016), mats["MetalDark"])
    create_box("PC_FloorStand_FrameR", col, (pc_x + 0.220, pc_y, 0.021), (0.022, 0.255, 0.016), mats["MetalDark"])
    for slat_i, slat_x in enumerate((-0.175, -0.058, 0.058, 0.175)):
        create_box(f"PC_FloorStand_Slat_{slat_i}", col, (pc_x + slat_x, pc_y, 0.031), (0.088, 0.262, 0.010), mats["WoodDark"], bevel=0.002)

    # Case Aluminum Feet + Panoramic Dual-Chamber Chassis (Z: 0.036..0.516 -> 20.4cm clean clearance below desk)
    for fx_c in (-0.195, 0.195):
        for fy_c in (-0.095, 0.095):
            create_cylinder(f"PC_Case_Foot_{fx_c:+.2f}_{fy_c:+.2f}", col, (pc_x + fx_c, pc_y + fy_c, stand_z + 0.010), 0.018, 0.020, mats["BambuAluminum"], segs=12)

    cz_bot = stand_z + 0.020   # 0.056
    cz_top = stand_z + 0.480   # 0.516
    cz_mid = (cz_bot + cz_top) * 0.5
    ch_h = cz_top - cz_bot     # 0.460
    create_box("PC_Chassis_Back", col, (pc_x, pc_y + 0.106, cz_mid), (0.455, 0.022, ch_h), mats["MetalDark"])
    create_box("PC_Chassis_TrayWall", col, (pc_x, pc_y + 0.088, cz_mid + 0.045), (0.435, 0.008, ch_h - 0.110), mats["VRGear_Dark"])
    create_box("PC_Chassis_Top", col, (pc_x, pc_y, cz_top - 0.012), (0.455, 0.235, 0.024), mats["MetalDark"], bevel=0.004)
    create_box("PC_Chassis_TopFilter", col, (pc_x - 0.01, pc_y + 0.005, cz_top + 0.001), (0.37, 0.145, 0.004), mats["VRGear_Dark"])
    create_box("PC_Chassis_BottomBase", col, (pc_x, pc_y, cz_bot + 0.009), (0.455, 0.235, 0.018), mats["MetalDark"], bevel=0.003)
    create_box("PC_Chassis_Rear", col, (pc_x - 0.216, pc_y, cz_mid), (0.024, 0.235, ch_h), mats["MetalDark"])
    create_box("PC_Chassis_CornerPost", col, (pc_x + 0.216, pc_y + 0.106, cz_mid), (0.022, 0.022, ch_h), mats["MetalDark"])

    # PSU Shroud (Z: 0.056..0.146) with Side RM1000x Cutout & Top Intake Louvers
    shroud_top = cz_bot + 0.090  # 0.146
    create_box("PC_Chassis_PSUShroud", col, (pc_x, pc_y, (cz_bot + shroud_top) * 0.5), (0.440, 0.218, 0.090), mats["MetalDark"], bevel=0.004)
    create_box("PC_PSU_WindowRecess", col, (pc_x - 0.115, pc_y - 0.108, cz_bot + 0.046), (0.165, 0.006, 0.054), mats["VRGear_Dark"])
    create_decal_quad("PC_PSU_Label", col, (pc_x - 0.115, pc_y - 0.112, cz_bot + 0.046), 0.155, 0.048, Vector((0.0, -1.0, 0.0)), mats["PSULabel"])
    create_cylinder("PC_Case_PowerBtn", col, (pc_x + 0.185, pc_y - 0.088, cz_top + 0.001), 0.008, 0.004, mats["PCGlow"], segs=14)
    create_box("PC_Case_TopIO", col, (pc_x + 0.145, pc_y - 0.088, cz_top + 0.001), (0.045, 0.012, 0.004), mats["BambuAluminum"])

    # Rear I/O Panel, 7 Horizontal PCIe Slot Brackets, & Physical DP/AC Cords
    create_box("PC_Rear_IOShield", col, (pc_x - 0.228, pc_y + 0.045, cz_bot + 0.310), (0.006, 0.048, 0.155), mats["BambuAluminum"])
    for slot_i in range(7):
        create_box(f"PC_Rear_PCIeBracket_{slot_i}", col, (pc_x - 0.228, pc_y + 0.012, cz_bot + 0.125 + slot_i * 0.019), (0.006, 0.088, 0.014), mats["VRGear_Dark"])
    create_tube_polyline("PC_Rear_ACCord", col, [Vector((pc_x - 0.228, pc_y - 0.01, cz_bot + 0.045)), Vector((pc_x - 0.34, pc_y + 0.02, 0.055)), Vector((pc_x - 0.44, pc_y + 0.08, 0.020))], 0.0055, mats["VRGear_Dark"], segs=8)
    create_tube_polyline("PC_Monitor_DPCable", col, [Vector((pc_x - 0.228, pc_y - 0.005, 0.245)), Vector((pc_x - 0.35, pc_y - 0.04, 0.26)), Vector((-3.45, 2.22, 0.56)), Vector((-3.39, 2.08, 0.92))], 0.0042, mats["VRGear_Dark"], segs=8)

    # MotherBoard Cable Grommets (3 Oval Rubber Channels)
    for gy_z in (0.205, 0.315, 0.405):
        create_box(f"PC_Tray_Grommet_{gy_z:.3f}", col, (pc_x + 0.105, pc_y + 0.083, gy_z), (0.032, 0.010, 0.068), mats["VRGear_Dark"], bevel=0.003)

    # Full ATX Motherboard + Standoffs + Brushed VRM Heatsinks + Capacitors + M.2 + PCH + 4x DDR5 + CMOS + PCIe Slots
    mb_y = pc_y + 0.072
    create_box("PC_Motherboard", col, (pc_x - 0.042, mb_y, cz_bot + 0.265), (0.305, 0.010, 0.305), mats["VRGear_Dark"])
    create_box("PC_MB_IOArmor", col, (pc_x - 0.165, mb_y - 0.020, 0.370), (0.048, 0.036, 0.145), mats["MetalDark"], bevel=0.005)
    create_box("PC_MB_VRMTop", col, (pc_x - 0.062, mb_y - 0.016, 0.428), (0.125, 0.028, 0.030), mats["BambuAluminum"], bevel=0.004)
    for fin_i in range(5):
        create_box(f"PC_MB_VRMRib_{fin_i}", col, (pc_x - 0.108 + fin_i * 0.022, mb_y - 0.032, 0.428), (0.010, 0.006, 0.028), mats["BambuAluminum"])
    for cap_i in range(6):
        create_cylinder(f"PC_MB_Cap_{cap_i}", col, (pc_x - 0.115 + cap_i * 0.020, mb_y - 0.012, 0.402), 0.0045, 0.010, mats["BambuAluminum"], segs=10, rot_deg=(90, 0, 0))
    create_box("PC_MB_M2Heatsink", col, (pc_x - 0.045, mb_y - 0.008, 0.292), (0.105, 0.009, 0.026), mats["BambuAluminum"], bevel=0.003)
    create_box("PC_MB_PCHHeatsink", col, (pc_x + 0.055, mb_y - 0.010, 0.205), (0.088, 0.014, 0.078), mats["RTXShroud"], bevel=0.004)
    create_cylinder("PC_MB_CMOS", col, (pc_x - 0.095, mb_y - 0.007, 0.210), 0.010, 0.004, mats["StainlessSteel"], segs=14, rot_deg=(90, 0, 0))
    for pcie_z in (0.258, 0.195):
        create_box(f"PC_MB_PCIeSlot_{pcie_z:.3f}", col, (pc_x - 0.068, mb_y - 0.009, pcie_z), (0.105, 0.012, 0.010), mats["StainlessSteel"])

    # 4x DDR5 RAM Modules (Aluminum Heatspreaders + Warm Glow Diffuser Bars)
    for ridx in range(4):
        rx = pc_x + 0.022 + ridx * 0.014
        create_box(f"PC_RAM_Body_{ridx}", col, (rx, mb_y - 0.020, 0.352), (0.007, 0.032, 0.125), mats["MetalDark"], bevel=0.001)
        create_box(f"PC_RAM_{ridx}", col, (rx, mb_y - 0.036, 0.352), (0.005, 0.006, 0.120), mats["PCGlow"])

    # Braided Sleeved Cables + Aluminum Cable Combs (24-pin ATX + Dual 8-pin EPS + Front Panel)
    for st_i, dz_c in enumerate((-0.014, -0.005, 0.005, 0.014)):
        create_tube_polyline(
            f"PC_Cable_ATX24_{st_i}", col,
            [Vector((pc_x + 0.086, mb_y - 0.012, 0.340 + dz_c)), Vector((pc_x + 0.112, mb_y - 0.028, 0.335 + dz_c)), Vector((pc_x + 0.114, pc_y + 0.082, 0.320 + dz_c * 0.7))],
            0.0026, mats["VRGear_Dark"], segs=6,
        )
    create_box("PC_Cable_ATXComb", col, (pc_x + 0.104, mb_y - 0.024, 0.336), (0.006, 0.010, 0.038), mats["BambuAluminum"])
    for eps_i, ex_off in enumerate((-0.145, -0.130)):
        create_tube_polyline(
            f"PC_Cable_EPS_{eps_i}", col,
            [Vector((pc_x + ex_off, mb_y - 0.010, 0.460)), Vector((pc_x + ex_off, pc_y + 0.086, 0.476))],
            0.0028, mats["VRGear_Dark"], segs=6,
        )
    create_tube_polyline("PC_Cable_FrontPanel", col, [Vector((pc_x + 0.04, mb_y - 0.008, 0.172)), Vector((pc_x + 0.055, pc_y + 0.068, shroud_top))], 0.0032, mats["VRGear_Dark"], segs=6)

    # 360mm AIO Liquid Cooler: Machined Pump + 42°C LCD + Dual Rotaries + Smooth Braided Hoses + 360 Radiator
    create_cylinder("PC_AIO_Block", col, (pc_x - 0.052, pc_y + 0.032, 0.355), 0.036, 0.044, mats["MetalDark"], segs=18, rot_deg=(90, 0, 0))
    create_decal_quad("PC_AIO_LCD", col, (pc_x - 0.052, pc_y + 0.009, 0.355), 0.054, 0.054, Vector((0.0, -1.0, 0.0)), mats["AIOLcd"])
    create_box("PC_AIO_Radiator", col, (pc_x - 0.005, pc_y + 0.015, 0.480), (0.382, 0.124, 0.028), mats["VRGear_Dark"], bevel=0.003)
    for ta_i, z_pipe in enumerate((0.365, 0.342)):
        create_tube_polyline(
            f"PC_AIO_Tube_{ta_i}", col,
            [Vector((pc_x - 0.022, pc_y + 0.022, z_pipe)), Vector((pc_x + 0.035, pc_y - 0.008, z_pipe + 0.025)), Vector((pc_x + 0.095, pc_y - 0.018, 0.415 - ta_i * 0.015)), Vector((pc_x + 0.145, pc_y + 0.015, 0.472))],
            0.0085, mats["VRGear_Dark"], segs=10,
        )

    # 7x Real Multi-Blade 120mm PWM Case/Radiator Fans (Batched Blade Rotor Mesh + Chamfered Frame + Diffuser Ring)
    def add_pc_fan(fan_name: str, center, axis: str, fan_r: float = 0.048, led_ring: bool = True):
        cx_f, cy_f, cz_f = center
        bm_f = bmesh.new()
        mat_rot = Euler((0.0, math.radians(90) if axis == "X" else 0.0, 0.0), "XYZ").to_matrix()
        def fv(lx: float, ly: float, lz: float) -> Vector:
            return Vector((cx_f, cy_f, cz_f)) + (mat_rot @ Vector((lx, ly, lz)))

        # Square outer housing ring (4 chamfered corner pillars + side rails) & central motor hub
        half_f = fan_r + 0.008
        th_f = 0.010
        segs_o = 16
        r_in, r_out = fan_r * 0.90, fan_r * 1.03
        for bi in range(segs_o):
            a0 = 2.0 * math.pi * bi / segs_o
            a1 = 2.0 * math.pi * (bi + 1) / segs_o
            c0, s0, c1, s1 = math.cos(a0), math.sin(a0), math.cos(a1), math.sin(a1)
            vo = [bm_f.verts.new(fv(c0 * r_out, s0 * r_out, -th_f)), bm_f.verts.new(fv(c1 * r_out, s1 * r_out, -th_f)),
                  bm_f.verts.new(fv(c1 * r_out, s1 * r_out, th_f)), bm_f.verts.new(fv(c0 * r_out, s0 * r_out, th_f)),
                  bm_f.verts.new(fv(c0 * r_in, s0 * r_in, -th_f)), bm_f.verts.new(fv(c1 * r_in, s1 * r_in, -th_f)),
                  bm_f.verts.new(fv(c1 * r_in, s1 * r_in, th_f)), bm_f.verts.new(fv(c0 * r_in, s0 * r_in, th_f))]
            bm_f.faces.new((vo[0], vo[1], vo[2], vo[3]))
            bm_f.faces.new((vo[5], vo[4], vo[7], vo[6]))
            bm_f.faces.new((vo[3], vo[2], vo[6], vo[7]))
            bm_f.faces.new((vo[4], vo[5], vo[1], vo[0]))
        # 7 pitched aerodynamic fan blades + solid central hub
        for b_idx in range(7):
            ba = 2.0 * math.pi * b_idx / 7.0
            cb, sb = math.cos(ba), math.sin(ba)
            txb, tyb = -sb, cb
            v0 = bm_f.verts.new(fv(cb * fan_r * 0.25 + txb * 0.008, sb * fan_r * 0.25 + tyb * 0.008, -th_f * 0.45))
            v1 = bm_f.verts.new(fv(cb * fan_r * 0.87 + txb * 0.013, sb * fan_r * 0.87 + tyb * 0.013, -th_f * 0.25))
            v2 = bm_f.verts.new(fv(cb * fan_r * 0.87 - txb * 0.011, sb * fan_r * 0.87 - tyb * 0.011, th_f * 0.45))
            v3 = bm_f.verts.new(fv(cb * fan_r * 0.25 - txb * 0.006, sb * fan_r * 0.25 - tyb * 0.006, th_f * 0.40))
            bm_f.faces.new((v0, v1, v2, v3))
        bmesh.ops.recalc_face_normals(bm_f, faces=bm_f.faces)
        f_mesh = bpy.data.meshes.new(fan_name)
        bm_f.to_mesh(f_mesh)
        bm_f.free()
        f_obj = bpy.data.objects.new(fan_name, f_mesh)
        f_obj.data.materials.append(mats["VRGear_Dark"])
        link_to_collection(f_obj, col)
        add_uvs(f_obj)
        rot_hub = (0, 90, 0) if axis == "X" else (0, 0, 0)
        create_cylinder(f"{fan_name}_Hub", col, center, fan_r * 0.27, th_f * 1.4, mats["MetalDark"], segs=12, rot_deg=rot_hub)
        if led_ring:
            create_cylinder(f"{fan_name}_Glow", col, fv(0, 0, -th_f * 0.92), fan_r * 0.92, 0.004, mats["PCGlow"], segs=16, rot_deg=rot_hub)

    for fx_i, fx_off in enumerate((-0.118, 0.0, 0.118)):
        add_pc_fan(f"PC_TopFan_{fx_i}", (pc_x + fx_off, pc_y + 0.015, 0.455), "Z")
        add_pc_fan(f"PC_BotFan_{fx_i}", (pc_x + fx_off, pc_y + 0.005, shroud_top + 0.011), "Z")
    add_pc_fan("PC_RearFan", (pc_x - 0.194, pc_y + 0.020, 0.365), "X", fan_r=0.044)

    # Flagship GEFORCE RTX 4090 3.5-Slot GPU (Shroud + Backplate + Real Aluminum Fin Array + Heatpipes + 3 Fans + Anti-Sag + 12VHPWR)
    gpu_z = 0.246
    create_box("PC_RTX4090_Shroud", col, (pc_x - 0.015, pc_y - 0.008, gpu_z), (0.336, 0.138, 0.068), mats["RTXShroud"], bevel=0.007)
    create_box("PC_RTX4090_Backplate", col, (pc_x - 0.015, pc_y - 0.006, gpu_z + 0.036), (0.332, 0.134, 0.005), mats["BambuAluminum"], bevel=0.002)
    bm_fin = bmesh.new()
    for fi in range(18):
        fx_fin = (pc_x - 0.155) + fi * 0.0175
        bm_b = bmesh.ops.create_cube(bm_fin, size=1.0)
        bmesh.ops.scale(bm_fin, vec=(0.003, 0.016, 0.050), verts=bm_b["verts"])
        bmesh.ops.translate(bm_fin, vec=(fx_fin, pc_y - 0.072, gpu_z), verts=bm_b["verts"])
    bmesh.ops.recalc_face_normals(bm_fin, faces=bm_fin.faces)
    fin_mesh = bpy.data.meshes.new("PC_RTX4090_FinArray")
    bm_fin.to_mesh(fin_mesh)
    bm_fin.free()
    fin_obj = bpy.data.objects.new("PC_RTX4090_FinArray", fin_mesh)
    fin_obj.data.materials.append(mats["StainlessSteel"])
    link_to_collection(fin_obj, col)
    add_uvs(fin_obj)

    create_decal_quad("PC_RTX4090_Badge", col, (pc_x - 0.005, pc_y - 0.081, gpu_z + 0.004), 0.23, 0.036, Vector((0.0, -1.0, 0.0)), mats["RTXBadge"])
    for fx_off in (-0.105, -0.005, 0.095):
        create_cylinder(f"PC_GPU_Fan_{fx_off:+.2f}", col, (pc_x + fx_off, pc_y - 0.008, gpu_z - 0.034), 0.042, 0.008, mats["VRGear_Dark"], segs=16)
    for hz in (gpu_z - 0.022, gpu_z + 0.024):
        create_tube_polyline(f"PC_GPU_Heatpipe_{hz:.3f}", col, [Vector((pc_x - 0.155, pc_y - 0.074, hz)), Vector((pc_x + 0.135, pc_y - 0.074, hz))], 0.0038, mats["CopperPipe"], segs=8)
    create_cylinder("PC_GPU_AntiSag", col, (pc_x + 0.148, pc_y - 0.032, (shroud_top + gpu_z - 0.034) * 0.5), 0.0085, (gpu_z - 0.034) - shroud_top, mats["BambuAluminum"], segs=12)
    create_box("PC_12VHPWR_Plug", col, (pc_x + 0.092, pc_y - 0.042, gpu_z + 0.036), (0.024, 0.020, 0.018), mats["VRGear_Dark"], bevel=0.003)
    create_tube_polyline("PC_12VHPWR_Cable", col, [Vector((pc_x + 0.092, pc_y - 0.048, gpu_z + 0.038)), Vector((pc_x + 0.125, pc_y - 0.068, gpu_z - 0.018)), Vector((pc_x + 0.105, pc_y + 0.015, shroud_top + 0.004))], 0.0065, mats["VRGear_Dark"], segs=8)

    # Crystal-Clear Side & Front Tempered Glass + Ceramic Perimeter Trim + Knurled Thumbscrews
    glass_h = ch_h - 0.120  # 0.340
    glass_z = shroud_top + glass_h * 0.5 + 0.010  # ~0.326
    create_box("PC_Glass_Side", col, (pc_x, pc_y - 0.114, glass_z), (0.432, 0.006, glass_h), mats["GlassClear"])
    create_box("PC_Glass_Front", col, (pc_x + 0.222, pc_y - 0.004, glass_z), (0.006, 0.214, glass_h), mats["GlassClear"])
    for gx_b in (-0.206, 0.206):
        for gz_b in (glass_z - glass_h * 0.45, glass_z + glass_h * 0.45):
            create_cylinder(f"PC_Glass_Screw_{gx_b:+.2f}_{gz_b:.2f}", col, (pc_x + gx_b, pc_y - 0.118, gz_b), 0.005, 0.006, mats["BambuAluminum"], segs=10, rot_deg=(90, 0, 0))

    # =====================================================================
    # D. 75% CNC FULL-ALUMINUM KEYBOARD + LOGITECH SUPERLIGHT 2 + STUDIO SM7B MIC
    # =====================================================================
    kb_c = Vector((-3.02, 2.08, 0.779))
    tilt_rad = math.radians(6.0)
    tilt_m = Euler((0.0, tilt_rad, 0.0), "XYZ").to_matrix()

    create_box("Desk_KB_Case", col, (kb_c.x, kb_c.y, kb_c.z), (0.142, 0.326, 0.020), mats["BambuAluminum"], rot_deg=(0, 6, 0), bevel=0.005)
    create_box("Desk_KB_BrassLip", col, (kb_c.x - 0.068, kb_c.y, kb_c.z + 0.003), (0.008, 0.312, 0.012), mats["MetalBrass"], rot_deg=(0, 6, 0), bevel=0.002)
    create_box("Desk_KB_Plate", col, (kb_c.x, kb_c.y, kb_c.z + 0.007), (0.128, 0.312, 0.006), mats["VRGear_Dark"], rot_deg=(0, 6, 0))

    # Build sculpted Cherry-profile tapered keycap meshes (alphas, mods, terracotta accents)
    bm_ka, bm_km, bm_kc = bmesh.new(), bmesh.new(), bmesh.new()
    def add_keycap(bm_tgt, lx: float, ly: float, sx: float, sy: float, sz: float = 0.009):
        hx, hy = sx * 0.5, sy * 0.5
        tx, ty = hx * 0.70, hy * 0.74
        base_z, top_z = 0.010, 0.010 + sz
        pts_l = [
            Vector((lx - hx, ly - hy, base_z)), Vector((lx + hx, ly - hy, base_z)),
            Vector((lx + hx, ly + hy, base_z)), Vector((lx - hx, ly + hy, base_z)),
            Vector((lx - tx - 0.001, ly - ty, top_z)), Vector((lx + tx - 0.001, ly - ty, top_z)),
            Vector((lx + tx - 0.001, ly + ty, top_z)), Vector((lx - tx - 0.001, ly + ty, top_z)),
        ]
        vs = [bm_tgt.verts.new(kb_c + (tilt_m @ p)) for p in pts_l]
        for face in [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 6, 7)]:
            bm_tgt.faces.new([vs[i] for i in face])

    kb_rows = [
        (-0.052, [( -0.140, 0.016, "acc" )] + [( -0.120 + i * 0.0192, 0.0155, "alp" if (i // 4) % 2 == 0 else "mod") for i in range(13)]),
        (-0.031, [( -0.140 + i * 0.0195, 0.0155, "alp") for i in range(13)] + [(0.118, 0.032, "mod"), (0.144, 0.0155, "mod")]),
        (-0.010, [(-0.136, 0.025, "mod")] + [(-0.111 + i * 0.0195, 0.0155, "alp") for i in range(12)] + [(0.125, 0.024, "mod"), (0.144, 0.0155, "mod")]),
        (0.011,  [(-0.133, 0.030, "mod")] + [(-0.105 + i * 0.0195, 0.0155, "alp") for i in range(11)] + [(0.114, 0.036, "acc"), (0.144, 0.0155, "mod")]),
        (0.032,  [(-0.129, 0.038, "mod")] + [(-0.097 + i * 0.0195, 0.0155, "alp") for i in range(10)] + [(0.102, 0.026, "mod"), (0.124, 0.0155, "acc"), (0.144, 0.0155, "mod")]),
        (0.053,  [(-0.138, 0.020, "mod"), (-0.116, 0.020, "mod"), (-0.094, 0.020, "mod"), (-0.022, 0.112, "alp"), (0.048, 0.019, "mod"), (0.070, 0.019, "mod"), (0.103, 0.0155, "acc"), (0.124, 0.0155, "acc"), (0.144, 0.0155, "acc")]),
    ]
    for lx, cols in kb_rows:
        for ly, ky_len, ktype in cols:
            tgt = bm_kc if ktype == "acc" else (bm_km if ktype == "mod" else bm_ka)
            add_keycap(tgt, lx, ly, 0.0155, ky_len)

    for mesh_name, bm_k, mat_k in [("Desk_KB_Alphas", bm_ka, mats["KeycapAlpha"]), ("Desk_KB_Mods", bm_km, mats["VRGear_Dark"]), ("Desk_KB_Accents", bm_kc, mats["Terracotta"])]:
        mk = bpy.data.meshes.new(mesh_name)
        bm_k.to_mesh(mk)
        bm_k.free()
        ok = bpy.data.objects.new(mesh_name, mk)
        ok.data.materials.append(mat_k)
        link_to_collection(ok, col)
        add_uvs(ok, box_scale=4.0)

    knob_p = kb_c + (tilt_m @ Vector((-0.052, 0.142, 0.015)))
    create_cylinder("Desk_KB_RotaryKnob", col, knob_p, 0.0088, 0.012, mats["MetalBrass"], segs=20, rot_deg=(0, 6, 0))
    coil_pts = [Vector((-3.105, 2.13, 0.782))]
    for ci in range(18):
        ang_c = ci * math.pi * 0.75
        coil_pts.append(Vector((-3.128 + 0.009 * math.cos(ang_c), 2.14 + ci * 0.0065, 0.774 + 0.007 * math.sin(ang_c))))
    create_tube_polyline("Desk_KB_CableCoil", col, coil_pts, 0.0028, mats["VRGear_Dark"], segs=6)
    create_cylinder("Desk_KB_Aviator", col, (-3.13, 2.275, 0.773), 0.0065, 0.036, mats["StainlessSteel"], segs=14, rot_deg=(90, 0, 0))
    create_tube_polyline("Desk_KB_CableTail", col, [Vector((-3.13, 2.293, 0.773)), Vector((-3.24, 2.34, 0.768)), Vector((-3.34, 2.40, 0.768))], 0.0028, mats["VRGear_Dark"], segs=6)

    # Logitech G Pro X Superlight 2 Wireless Mouse (smooth subsurfed shell, 125x63.5x40mm)
    ms_c = Vector((-3.02, 1.81, 0.768))
    ms_rot = Euler((0.0, 0.0, math.radians(8.0)), "XYZ").to_matrix()
    bm_ms = bmesh.new()
    nx_m, ny_m = 10, 7
    rings = []
    for ix in range(nx_m):
        u = -1.0 + 2.0 * (ix / float(nx_m - 1))  # -1 = nose (-X), +1 = palm back (+X)
        w_prof = 0.0318 * math.sqrt(max(0.08, 1.0 - (u * 0.90) ** 2)) * (0.90 if -0.45 < u < 0.1 else 1.0)
        h_prof = 0.040 * math.exp(-((u - 0.12) ** 2) * 1.15) * (0.58 if u < -0.55 else 1.0)
        x_val = u * 0.0625
        row_top, row_bot = [], []
        for iy in range(ny_m):
            v = -1.0 + 2.0 * (iy / float(ny_m - 1))
            y_val = v * w_prof
            z_top = max(0.004, h_prof * math.sqrt(max(0.0, 1.0 - (v * 0.94) ** 2)))
            row_top.append(bm_ms.verts.new(ms_c + ms_rot @ Vector((x_val, y_val, z_top))))
            row_bot.append(bm_ms.verts.new(ms_c + ms_rot @ Vector((x_val, y_val * 0.88, 0.001))))
        rings.append((row_top, row_bot))
    for ix in range(nx_m - 1):
        t0, b0 = rings[ix]
        t1, b1 = rings[ix + 1]
        for iy in range(ny_m - 1):
            bm_ms.faces.new((t0[iy], t1[iy], t1[iy + 1], t0[iy + 1]))
            bm_ms.faces.new((b0[iy], b0[iy + 1], b1[iy + 1], b1[iy]))
        bm_ms.faces.new((b0[0], t0[0], t1[0], b1[0]))
        bm_ms.faces.new((b0[-1], b1[-1], t1[-1], t0[-1]))
    for iy in range(ny_m - 1):
        bm_ms.faces.new((rings[0][1][iy], rings[0][1][iy + 1], rings[0][0][iy + 1], rings[0][0][iy]))
        bm_ms.faces.new((rings[-1][1][iy], rings[-1][0][iy], rings[-1][0][iy + 1], rings[-1][1][iy + 1]))
    bmesh.ops.recalc_face_normals(bm_ms, faces=bm_ms.faces)
    ms_mesh = bpy.data.meshes.new("Desk_Mouse_GPX2")
    bm_ms.to_mesh(ms_mesh)
    bm_ms.free()
    ms_obj = bpy.data.objects.new("Desk_Mouse_GPX2", ms_mesh)
    ms_obj.data.materials.append(mats["QuestWhite"])
    link_to_collection(ms_obj, col)
    apply_subsurf(ms_obj, levels=2)
    add_uvs(ms_obj)

    wheel_p = ms_c + ms_rot @ Vector((-0.036, 0.0, 0.021))
    create_cylinder("Desk_Mouse_Wheel", col, wheel_p, 0.011, 0.006, mats["VRGear_Dark"], segs=20, rot_deg=(90, 0, 8))
    for tb_i, tb_x in enumerate((-0.008, 0.012)):
        tb_p = ms_c + ms_rot @ Vector((tb_x, -0.029, 0.018))
        create_box(f"Desk_Mouse_SideBtn_{tb_i}", col, tb_p, (0.015, 0.005, 0.006), mats["MetalDark"], rot_deg=(0, 0, 8), bevel=0.002)
    create_cylinder("Desk_Mouse_LightspeedPuck", col, (-3.18, 1.81, 0.772), 0.012, 0.008, mats["VRGear_Dark"], segs=18)

    # Articulated Twin-Strut Studio Boom Arm + Spider Yoke + Shure SM7B Dynamic Broadcast Mic
    create_box("BoomMic_Clamp", col, (-2.83, 2.30, 0.765), (0.044, 0.044, 0.038), mats["MetalDark"], bevel=0.005)
    for off_b in (-0.007, 0.007):
        create_tube_polyline(f"BoomMic_LowerStrut_{off_b:.3f}", col, [Vector((-2.83, 2.30 + off_b, 0.785)), Vector((-2.90, 2.26 + off_b, 0.99))], 0.0042, mats["MetalDark"], segs=8)
        create_tube_polyline(f"BoomMic_UpperStrut_{off_b:.3f}", col, [Vector((-2.90, 2.26 + off_b, 1.005)), Vector((-2.97, 2.18 + off_b, 0.945))], 0.0040, mats["MetalDark"], segs=8)
    create_cylinder("BoomMic_ElbowKnuckle", col, (-2.90, 2.26, 0.998), 0.014, 0.024, mats["MetalDark"], segs=16, rot_deg=(90, 0, 0))
    create_cylinder("BoomMic_TensionKnob", col, (-2.90, 2.244, 0.998), 0.009, 0.012, mats["MetalBrass"], segs=14, rot_deg=(90, 0, 0))

    mic_c = Vector((-2.98, 2.16, 0.90))
    mic_yaw = -26.0
    mrot = Euler((0.0, math.radians(-14.0), math.radians(mic_yaw)), "XYZ").to_matrix()
    create_box("BoomMic_YokeTop", col, mic_c + Vector((0, 0, 0.040)), (0.018, 0.070, 0.008), mats["MetalDark"], rot_deg=(0, 0, mic_yaw), bevel=0.002)
    for ysgn in (-0.032, 0.032):
        create_box(f"BoomMic_YokeArm_{ysgn:.2f}", col, mic_c + mrot @ Vector((0, ysgn, 0.018)), (0.014, 0.006, 0.044), mats["MetalDark"], rot_deg=(0, -14, mic_yaw))
    create_cylinder("BoomMic_SM7B_Body", col, mic_c + mrot @ Vector((-0.020, 0, 0)), 0.024, 0.095, mats["VRGear_Dark"], segs=22, rot_deg=(0, 76, mic_yaw))
    create_cylinder("BoomMic_SM7B_Ring", col, mic_c + mrot @ Vector((0.016, 0, 0)), 0.025, 0.010, mats["StainlessSteel"], segs=22, rot_deg=(0, 76, mic_yaw))
    create_sphere("BoomMic_SM7B_Windscreen", col, mic_c + mrot @ Vector((0.044, 0, 0)), (0.042, 0.025, 0.025), mats["VRGear_Dark"], rot_deg=(0, -14, mic_yaw), subdiv=3)

    # =====================================================================
    # E. REAL-CURVED MODDED META QUEST 3 (ZIP-TIED BABBLE CAM + REAR AUX POWERBANK)
    #    + OFFICIAL META QUEST PRO TOUCH PRO CONTROLLERS CHARGING ON DOCK
    #    + MAKER 4-DRAWER TOOLBOX CHEST WHERE OLD PC TOWER ORIGINALLY STOOD
    # =====================================================================
    # 1. Maker 4-Drawer Steel/Oak Toolbox Chest at L-Desk Inner Corner (-3.04, 2.54)
    tbx, tby = -3.04, 2.54
    create_box("Maker_Toolbox_Body", col, (tbx, tby, 0.90), (0.36, 0.24, 0.28), mats["ObsidianBlack"], bevel=0.008)
    create_box("Maker_Toolbox_TopLid", col, (tbx, tby, 1.055), (0.37, 0.25, 0.036), mats["WireRed"], bevel=0.006)
    create_box("Maker_Toolbox_TopHandle", col, (tbx, tby, 1.088), (0.14, 0.018, 0.016), mats["StainlessSteel"], bevel=0.003)
    for d_i, dz_t in enumerate((0.80, 0.865, 0.93, 0.995)):
        create_box(f"Maker_Toolbox_Drawer_{d_i}", col, (tbx + 0.182, tby, dz_t), (0.012, 0.21, 0.052), mats["WireRed"], bevel=0.003)
        create_box(f"Maker_Toolbox_Pull_{d_i}", col, (tbx + 0.191, tby, dz_t + 0.012), (0.008, 0.16, 0.010), mats["StainlessSteel"], bevel=0.002)

    # 2. Smooth Curved Sculpted Meta Quest 3 Visor (Organic Subsurf Shell — Zero Boxiness!)
    hx, hy = -3.08, 1.56
    qy = -30.0
    qrot = Euler((0.0, 0.0, math.radians(qy)), "XYZ").to_matrix()
    def qpt(lx: float, ly: float, lz: float) -> Vector:
        return Vector((hx, hy, 0.945)) + (qrot @ Vector((lx, ly, lz)))

    create_cylinder("VR_Stand_Base", col, (hx, hy, 0.772), 0.072, 0.020, mats["WoodDark"], segs=24)
    create_cylinder("VR_Stand_Stem", col, (hx, hy, 0.85), 0.013, 0.14, mats["MetalDark"], segs=16)
    create_cylinder("VR_Stand_Cradle", col, (hx, hy, 0.922), 0.056, 0.020, mats["WoodDark"], segs=20, rot_deg=(90, 0, qy))

    # Build continuous curved pill-shell visor mesh (`subsurf=2`) matching real Quest 3 smooth wrap-around silhouette
    bm_q3 = bmesh.new()
    nu_q, nv_q = 14, 10
    q_front, q_back = [], []
    for iu in range(nu_q):
        u = -1.0 + 2.0 * (iu / float(nu_q - 1))
        ang = u * 0.52  # wrap-around curve around head
        ly = 0.086 * math.sin(ang) / math.sin(0.52)
        curve_x = -0.020 * (u * u)
        rf, rb = [], []
        for iv in range(nv_q):
            v = -1.0 + 2.0 * (iv / float(nv_q - 1))
            edge_taper = math.sqrt(max(0.18, 1.0 - 0.55 * (u * u) * (v * v)))
            lz = v * 0.041 * edge_taper
            dome = 0.012 * max(0.0, 1.0 - (u * u * 0.65 + v * v * 0.85))
            rf.append(bm_q3.verts.new(qpt(0.068 + curve_x + dome, ly, lz)))
            rb.append(bm_q3.verts.new(qpt(0.016 + curve_x * 0.7, ly * 0.94, lz * 0.94)))
        q_front.append(rf)
        q_back.append(rb)
    for iu in range(nu_q - 1):
        for iv in range(nv_q - 1):
            bm_q3.faces.new((q_front[iu][iv], q_front[iu + 1][iv], q_front[iu + 1][iv + 1], q_front[iu][iv + 1]))
            bm_q3.faces.new((q_back[iu][iv], q_back[iu][iv + 1], q_back[iu + 1][iv + 1], q_back[iu + 1][iv]))
        bm_q3.faces.new((q_back[iu][0], q_back[iu + 1][0], q_front[iu + 1][0], q_front[iu][0]))
        bm_q3.faces.new((q_front[iu][-1], q_front[iu + 1][-1], q_back[iu + 1][-1], q_back[iu][-1]))
    for iv in range(nv_q - 1):
        bm_q3.faces.new((q_back[0][iv], q_front[0][iv], q_front[0][iv + 1], q_back[0][iv + 1]))
        bm_q3.faces.new((q_front[-1][iv], q_back[-1][iv], q_back[-1][iv + 1], q_front[-1][iv + 1]))
    bmesh.ops.recalc_face_normals(bm_q3, faces=bm_q3.faces)
    q3_mesh = bpy.data.meshes.new("VR_Quest3_Visor")
    bm_q3.to_mesh(q3_mesh)
    bm_q3.free()
    q3_obj = bpy.data.objects.new("VR_Quest3_Visor", q3_mesh)
    q3_obj.data.materials.append(mats["QuestWhite"])
    link_to_collection(q3_obj, col)
    apply_subsurf(q3_obj, levels=2)
    add_uvs(q3_obj)

    # Soft Curved Facial Interface Cushion behind Visor
    gask_pts = [qpt(0.012 - 0.018 * math.cos(th) ** 2, 0.076 * math.sin(th), 0.036 * math.cos(th)) for th in [2.0 * math.pi * k / 32.0 for k in range(32)]]
    create_tube_polyline("VR_Quest3_FacialCushion", col, gask_pts, 0.014, mats["ObsidianBlack"], segs=12, closed=True)

    # Signature Quest 3 Flush Oval Glossy Camera Pills (Left, Center, Right) + Bottom IPD Wheel & Volume Rocker
    for pill_name, py_off, px_off, pz_rot in [("L", -0.044, 0.071, -18), ("C", 0.0, 0.079, 0), ("R", 0.044, 0.071, 18)]:
        pill = create_cylinder(f"VR_Quest3_CamPill_{pill_name}", col, qpt(px_off, py_off, 0.002), 0.0085, 0.006, mats["LensGloss"], segs=18, rot_deg=(0, 90, qy + pz_rot))
        for v in pill.data.vertices:
            v.co = Vector((v.co.x, v.co.y, v.co.z * 1.95))
        pill.data.update()
    create_cylinder("VR_Quest3_IPDWheel", col, qpt(0.036, -0.042, -0.039), 0.007, 0.006, mats["MetalDark"], segs=12, rot_deg=(0, 0, qy))
    create_box("VR_Quest3_VolRocker", col, qpt(0.036, 0.042, -0.039), (0.007, 0.024, 0.005), mats["QuestWhite"], rot_deg=(0, 0, qy), bevel=0.0015)

    # Official Open-Source Project Babble 3D-Printed Quest 3 Adapter Mount (`babble_q3_mount`) + FDM Case (`babble_fdm_case`)!
    m_pos = qpt(0.034, 0.0, -0.056)
    babble_mnt = import_cc0_prop("babble_q3_mount", col, "VR_Babble_3DPrintAdapter", (m_pos.x, m_pos.y, m_pos.z - 0.012), target_width=0.068, rot_deg=(90, 0, qy + 90), max_tris=2704, do_outline=False)
    if babble_mnt is not None:
        babble_mnt.data.materials.clear()
        babble_mnt.data.materials.append(mats["FilamentPLA"])
    # 3D-Printed Clip Collar + Brass M3 Screw + Official Babble FDM Tracker Case + IR Camera + Dual IR LEDs + 0.91" OLED
    create_box("VR_Babble_AdapterClip", col, qpt(0.042, 0.0, -0.041), (0.036, 0.058, 0.009), mats["FilamentPLA"], rot_deg=(0, 6, qy), bevel=0.002)
    create_cylinder("VR_Babble_M3Bolt", col, qpt(0.044, 0.022, -0.049), 0.0032, 0.014, mats["MetalBrass"], segs=8, rot_deg=(90, 0, qy))
    babble_case = import_cc0_prop("babble_fdm_case", col, "VR_Babble_3DPrintCase", (qpt(0.045, 0.0, -0.070).x, qpt(0.045, 0.0, -0.070).y, qpt(0.045, 0.0, -0.070).z), target_width=0.048, rot_deg=(8, 0, qy), max_tris=2460, do_outline=False)
    if babble_case is not None:
        babble_case.data.materials.clear()
        babble_case.data.materials.append(mats["FilamentPLA"])
    create_decal_quad("VR_PaperTracker_OLED", col, qpt(0.062, 0.0, -0.056), 0.025, 0.012, Vector((1.0, 0.0, 0.0)), mats["PaperOLED"], rot_z_deg=qy)
    create_cylinder("VR_Babble_IRCamLens", col, qpt(0.038, 0.0, -0.065), 0.0075, 0.009, mats["LensGloss"], segs=16, rot_deg=(0, -35, qy))
    for ir_dy in (-0.012, 0.012):
        create_sphere(f"VR_Babble_IRLed_{ir_dy:+.3f}", col, qpt(0.046, ir_dy, -0.064), (0.0026, 0.0026, 0.0026), mats["IRLedRed"], subdiv=1)
    create_tube_polyline("VR_Babble_USBC", col, [qpt(0.042, -0.024, -0.055), qpt(0.034, -0.072, -0.044), qpt(0.022, -0.092, -0.014), qpt(0.018, -0.084, 0.002)], 0.0024, mats["ObsidianBlack"], segs=8)

    # Ergonomic Halo Strap + Matte-Black Auxiliary Powerbank Cinch-Strapped with Visible Nylon Zip-Ties (케이블타이 + 래칫 헤드 + 꼬리!)
    for arm_tag, ay_sgn in [("L", -1.0), ("R", 1.0)]:
        create_tube_polyline(
            f"VR_Strap_Arm_{arm_tag}", col,
            [qpt(0.018, 0.083 * ay_sgn, 0.0), qpt(-0.042, 0.088 * ay_sgn, 0.012), qpt(-0.108, 0.068 * ay_sgn, -0.004), qpt(-0.132, 0.020 * ay_sgn, -0.010)],
            0.010, mats["QuestWhite"], segs=12,
        )
    create_tube_polyline("VR_Top_Strap", col, [qpt(0.028, 0.0, 0.038), qpt(-0.040, 0.0, 0.072), qpt(-0.118, 0.0, 0.018)], 0.010, mats["ObsidianBlack"], segs=10)
    create_sculpted_cushion("VR_Strap_BackPad", col, qpt(-0.122, 0.0, -0.008), (0.024, 0.114, 0.048), mats["ObsidianBlack"], rot_deg=(0, 0, qy), pinch=0.02)
    # Matte-Black Auxiliary Powerbank (Anker-style) Zip-Tied onto Rear Halo Strap!
    create_box("VR_AuxPowerbank_Body", col, qpt(-0.148, 0.0, -0.006), (0.026, 0.098, 0.060), mats["ObsidianBlack"], rot_deg=(0, 0, qy), bevel=0.006)
    for led_i in range(4):
        create_sphere(f"VR_Battery_LED_{led_i}", col, qpt(-0.162, -0.018 + led_i * 0.012, 0.014), (0.0028, 0.0028, 0.0028), mats["VRGear_LED"], subdiv=1)
    # Two Bold Visible Nylon Zip-Ties Wrapping Tightly Around Rear Strap + Powerbank with Ratchet Lock Blocks & Trimmed Tails!
    for pzt_i, pzt_y in enumerate((-0.028, 0.028)):
        pzt_loop = [
            qpt(-0.108, pzt_y, 0.024), qpt(-0.164, pzt_y, 0.027),
            qpt(-0.164, pzt_y, -0.039), qpt(-0.108, pzt_y, -0.037),
        ]
        create_tube_polyline(f"VR_Powerbank_ZipTie_{pzt_i}", col, pzt_loop, 0.0032, mats["MetalDark"], segs=6, closed=True)
        create_box(f"VR_Powerbank_ZipHead_{pzt_i}", col, qpt(-0.164, pzt_y, -0.014), (0.008, 0.008, 0.009), mats["ObsidianBlack"], rot_deg=(0, 0, qy))
        create_box(f"VR_Powerbank_ZipTail_{pzt_i}", col, qpt(-0.171, pzt_y, -0.022), (0.014, 0.003, 0.005), mats["MetalDark"], rot_deg=(0, 32, qy))
    create_tube_polyline(
        "VR_AuxPower_USBC", col,
        [qpt(-0.148, -0.049, -0.006), qpt(-0.118, -0.090, -0.012), qpt(-0.055, -0.098, 0.008), qpt(0.008, -0.086, 0.002)],
        0.0030, mats["WireRed"], segs=8,
    )

    # 3. Official Meta Quest Touch Pro Compact Charging Dock (Authentic Rounded Puck Base + Horizontal Amber/Green Bar LEDs + Outward V-Seated Controllers!)
    dk_x, dk_y = -3.14, 2.44
    # Rounded stadium/puck-shaped matte-obsidian charging base (2 cylinders + center bridge)
    create_box("VR_TouchPro_DockBase", col, (dk_x, dk_y, 0.772), (0.145, 0.118, 0.022), mats["ObsidianBlack"], bevel=0.008)
    create_cylinder("VR_TouchPro_DockCapL", col, (dk_x - 0.072, dk_y, 0.772), 0.059, 0.022, mats["ObsidianBlack"], segs=24)
    create_cylinder("VR_TouchPro_DockCapR", col, (dk_x + 0.072, dk_y, 0.772), 0.059, 0.022, mats["ObsidianBlack"], segs=24)
    # Recessed magnetic pogo-pin cradle wells angled outward in V-formation
    create_cylinder("VR_TouchPro_WellL", col, (dk_x - 0.068, dk_y + 0.004, 0.783), 0.042, 0.006, mats["MetalDark"], segs=20)
    create_cylinder("VR_TouchPro_WellR", col, (dk_x + 0.068, dk_y + 0.004, 0.783), 0.042, 0.006, mats["MetalDark"], segs=20)
    # Signature Meta Compact Dock Horizontal Linear Bar Status LEDs (Amber = Charging, Green = Full!)
    create_box("VR_TouchPro_ChargeBarL", col, (dk_x - 0.068, dk_y - 0.058, 0.773), (0.024, 0.005, 0.0045), mats["ChargeAmberLED"])
    create_box("VR_TouchPro_ChargeBarR", col, (dk_x + 0.068, dk_y - 0.058, 0.773), (0.024, 0.005, 0.0045), mats["VRGear_LED"])
    create_tube_polyline(
        "VR_TouchPro_DockCable", col,
        [Vector((dk_x, dk_y + 0.059, 0.768)), Vector((dk_x + 0.03, dk_y + 0.14, 0.766)), Vector((dk_x + 0.10, 2.68, 0.766)), Vector((dk_x + 0.12, 2.74, 0.72))],
        0.0028, mats["ObsidianBlack"], segs=8,
    )
    # Official WebXR Touch Pro controllers seated upright-slanted outward in authentic V-posture (handles nested into magnetic charging cradle!)
    import_cc0_prop("quest_pro_left", col, "CC0_QuestPro_Touch_L", (dk_x - 0.068, dk_y + 0.004, 0.784), target_width=0.132, rot_deg=(58, -28, 14), max_tris=4200, do_outline=False, tint_override=(0.14, 0.15, 0.17, 1.0))
    import_cc0_prop("quest_pro_right", col, "CC0_QuestPro_Touch_R", (dk_x + 0.068, dk_y + 0.004, 0.784), target_width=0.132, rot_deg=(58, 28, -14), max_tris=4200, do_outline=False, tint_override=(0.14, 0.15, 0.17, 1.0))

    # =====================================================================
    # F. 3 ASSEMBLED SLIMEVR IMU TRACKERS + DIY SOLDERING/MULTIMETER WORKBENCH + BAMBU LAB X1C/AMS
    # =====================================================================
    create_box("SlimeVR_Dock_Tray", col, (-2.88, 1.74, 0.772), (0.24, 0.088, 0.016), mats["WoodDark"], bevel=0.004)
    for idx, tx_puck in enumerate((-2.955, -2.88, -2.805)):
        create_box(f"SlimeVR_Lower_{idx+1}", col, (tx_puck, 1.74, 0.784), (0.045, 0.048, 0.009), mats["SlimePurple"], bevel=0.004)
        create_box(f"SlimeVR_Upper_{idx+1}", col, (tx_puck, 1.74, 0.791), (0.043, 0.046, 0.008), mats["QuestWhite"], bevel=0.003)
        create_top_decal_quad(f"SlimeVR_Decal_{idx+1}", col, (tx_puck, 1.74, 0.7955), 0.036, 0.038, mats["SlimeTop"], rot_z_deg=0.0)
        create_box(f"SlimeVR_Strap_{idx+1}", col, (tx_puck, 1.74, 0.781), (0.028, 0.076, 0.005), mats["CushionB"], bevel=0.002)
        create_sphere(f"SlimeVR_LED_{idx+1}", col, (tx_puck + 0.016, 1.74, 0.794), (0.003, 0.003, 0.003), mats["VRGear_LED"], subdiv=1)

    # Anti-Static Silicone ESD Soldering Mat + Raised Component Organizer Compartments
    create_box("ESD_Mat_Base", col, (-2.18, 2.46, 0.763), (0.58, 0.34, 0.006), mats["ESDMat"], bevel=0.002)
    for div_x in (-2.44, -2.30, -2.16, -2.02, -1.90):
        create_box(f"ESD_Mat_Rib_{div_x:.2f}", col, (div_x, 2.595, 0.768), (0.006, 0.055, 0.008), mats["ESDMat"])

    # Open DIY SlimeVR Tracker Kit on ESD Mat (ESP32/BNO085 PCB + Header Pins + Open Lavender Case + LiPo + Parts Box)
    create_box("SlimeDIY_PCB", col, (-2.24, 2.42, 0.770), (0.052, 0.038, 0.004), mats["PCBGreen"], bevel=0.001)
    create_box("SlimeDIY_IMUChip", col, (-2.24, 2.42, 0.774), (0.012, 0.012, 0.003), mats["VRGear_Dark"])
    create_box("SlimeDIY_USBC", col, (-2.262, 2.42, 0.774), (0.008, 0.010, 0.004), mats["StainlessSteel"])
    for pin_i in range(5):
        create_cylinder(f"SlimeDIY_Pin_{pin_i}", col, (-2.25 + pin_i * 0.006, 2.404, 0.775), 0.0012, 0.007, mats["MetalBrass"], segs=6)
    create_box("SlimeDIY_OpenShell", col, (-2.14, 2.42, 0.774), (0.048, 0.050, 0.014), mats["SlimePurple"], bevel=0.004)
    create_box("SlimeDIY_OpenCavity", col, (-2.14, 2.42, 0.778), (0.038, 0.040, 0.010), mats["VRGear_Dark"])
    create_box("SlimeDIY_LiPo", col, (-2.24, 2.48, 0.771), (0.034, 0.026, 0.006), mats["StainlessSteel"], bevel=0.002)
    create_tube_polyline("SlimeDIY_WireRed", col, [Vector((-2.23, 2.465, 0.772)), Vector((-2.235, 2.442, 0.773))], 0.0014, mats["WireRed"], segs=6)
    create_tube_polyline("SlimeDIY_WireBlk", col, [Vector((-2.25, 2.465, 0.772)), Vector((-2.248, 2.442, 0.773))], 0.0014, mats["VRGear_Dark"], segs=6)
    create_box("DIY_PartsBox_Base", col, (-2.44, 2.34, 0.774), (0.12, 0.08, 0.018), mats["QuestWhite"], bevel=0.003)
    create_box("DIY_PartsBox_Lid", col, (-2.44, 2.34, 0.785), (0.122, 0.082, 0.004), mats["GlassClear"], bevel=0.002)

    # Digital Soldering Station + Brass Wool + Soldering Iron + Solder Spool
    create_box("Solder_Station_Base", col, (-2.55, 2.58, 0.805), (0.12, 0.14, 0.085), mats["VRGear_Dark"], bevel=0.008)
    create_decal_quad("Solder_Station_LCD", col, (-2.55, 2.508, 0.822), 0.072, 0.034, Vector((0.0, -1.0, 0.0)), mats["SolderLCD"])
    create_cylinder("Solder_Station_Knob", col, (-2.55, 2.508, 0.786), 0.012, 0.014, mats["MetalBrass"], segs=16, rot_deg=(90, 0, 0))
    create_box("Solder_Stand_Base", col, (-2.42, 2.57, 0.772), (0.07, 0.09, 0.016), mats["MetalDark"], bevel=0.004)
    create_cylinder("Solder_BrassWool", col, (-2.42, 2.59, 0.790), 0.022, 0.024, mats["MetalBrass"], segs=14)
    create_cylinder("Solder_Iron_Handle", col, (-2.38, 2.54, 0.825), 0.009, 0.10, mats["ESDMat"], segs=14, rot_deg=(58, 0, -25))
    create_cylinder("Solder_Iron_Tip", col, (-2.41, 2.56, 0.788), 0.003, 0.055, mats["StainlessSteel"], segs=10, rot_deg=(58, 0, -25))
    create_tube_polyline("Solder_Iron_Cord", col, [Vector((-2.51, 2.53, 0.78)), Vector((-2.45, 2.48, 0.77)), Vector((-2.35, 2.50, 0.86))], 0.0035, mats["VRGear_Dark"], segs=6)
    create_cylinder("Solder_WireSpool", col, (-2.36, 2.42, 0.782), 0.026, 0.036, mats["StainlessSteel"], segs=16)

    # Digital Multimeter Resting Naturally Flat on Workbench + Smooth Organic Curved Test Probe Leads
    mm_c = Vector((-1.82, 2.48, 0.782))
    mm_rot = Euler((math.radians(88.0), 0.0, math.radians(-22.0)), "XYZ").to_matrix()
    create_box("Multimeter_Holster", col, mm_c, (0.086, 0.038, 0.146), mats["MultimeterYellow"], rot_deg=(88, 0, -22), bevel=0.008)
    create_box("Multimeter_Faceplate", col, mm_c + mm_rot @ Vector((0, -0.018, 0.002)), (0.072, 0.008, 0.130), mats["VRGear_Dark"], rot_deg=(88, 0, -22), bevel=0.004)
    create_box("Multimeter_ScreenBacking", col, mm_c + mm_rot @ Vector((0, -0.023, 0.038)), (0.056, 0.003, 0.034), mats["MultimeterLCD"], rot_deg=(88, 0, -22), planar_uv=True)
    create_cylinder("Multimeter_Dial", col, mm_c + mm_rot @ Vector((0, -0.024, -0.005)), 0.022, 0.008, mats["MetalDark"], segs=18, rot_deg=(178, 0, -22))
    create_tube_polyline(
        "Multimeter_LeadRed", col,
        [mm_c + mm_rot @ Vector((-0.022, -0.018, -0.058)), Vector((-1.88, 2.34, 0.771)), Vector((-2.02, 2.35, 0.770)), Vector((-2.14, 2.39, 0.771)), Vector((-2.19, 2.41, 0.772))],
        0.0028, mats["WireRed"], segs=8,
    )
    create_tube_polyline(
        "Multimeter_LeadBlk", col,
        [mm_c + mm_rot @ Vector((0.0, -0.018, -0.058)), Vector((-1.83, 2.31, 0.771)), Vector((-1.98, 2.31, 0.770)), Vector((-2.15, 2.36, 0.771)), Vector((-2.22, 2.395, 0.772))],
        0.0028, mats["VRGear_Dark"], segs=8,
    )
    create_cylinder("Multimeter_ProbeTipRed", col, (-2.205, 2.412, 0.774), 0.0018, 0.035, mats["StainlessSteel"], segs=8, rot_deg=(84, 0, 72))
    create_cylinder("Multimeter_ProbeTipBlk", col, (-2.225, 2.398, 0.774), 0.0018, 0.035, mats["StainlessSteel"], segs=8, rot_deg=(84, 0, 110))

    # =====================================================================
    # G. BAMBU LAB X1C ENCLOSED COREXY 3D PRINTER (389x389x457mm) + TOP AMS (368x283x224mm)
    # =====================================================================
    bx, by, bz = -1.34, 2.46, 0.76
    pw, pd, ph = 0.389, 0.389, 0.457
    create_box("Bambu_Frame_Base", col, (bx, by, bz + 0.024), (pw, pd, 0.048), mats["VRGear_Dark"], bevel=0.004)
    create_box("Bambu_Frame_Top", col, (bx, by, bz + ph - 0.018), (pw, pd, 0.036), mats["VRGear_Dark"], bevel=0.004)
    create_box("Bambu_Frame_Back", col, (bx, by + pd * 0.5 - 0.012, bz + ph * 0.5), (pw, 0.024, ph), mats["BambuAluminum"])
    create_box("Bambu_Side_L", col, (bx - pw * 0.5 + 0.010, by, bz + ph * 0.5), (0.020, pd - 0.02, ph - 0.02), mats["BambuAluminum"])
    create_box("Bambu_Side_R", col, (bx + pw * 0.5 - 0.010, by, bz + ph * 0.5), (0.020, pd - 0.02, ph - 0.02), mats["BambuAluminum"])
    for cx_p in (-pw * 0.5 + 0.015, pw * 0.5 - 0.015):
        create_box(f"Bambu_FrontPillar_{cx_p:.2f}", col, (bx + cx_p, by - pd * 0.5 + 0.015, bz + ph * 0.5), (0.030, 0.030, ph), mats["VRGear_Dark"], bevel=0.004)

    # Front Smoked Glass Door + Slim Handle + Angled Touchscreen UI
    create_box("Bambu_Door_Glass", col, (bx, by - pd * 0.5 + 0.008, bz + ph * 0.5), (pw - 0.064, 0.006, ph - 0.088), mats["GlassClear"])
    create_box("Bambu_Door_Handle", col, (bx + 0.145, by - pd * 0.5 + 0.001, bz + ph * 0.55), (0.012, 0.014, 0.095), mats["MetalDark"], bevel=0.002)
    create_box("Bambu_Screen_Bezel", col, (bx - 0.105, by - pd * 0.5 - 0.004, bz + ph - 0.024), (0.096, 0.014, 0.058), mats["VRGear_Dark"], rot_deg=(0, 0, 0), bevel=0.003)
    create_decal_quad("Bambu_Screen_UI", col, (bx - 0.105, by - pd * 0.5 - 0.012, bz + ph - 0.024), 0.086, 0.050, Vector((0.0, -1.0, 0.0)), mats["BambuUI"])

    # Illuminated Interior Chamber: PEI Bed + Half-Printed SlimeCase + CoreXY Carbon Gantry + Toolhead
    create_box("Bambu_ChamberLED", col, (bx, by - pd * 0.5 + 0.05, bz + ph - 0.042), (0.28, 0.018, 0.008), mats["HanjiGlow"])
    create_box("Bambu_BuildPlate", col, (bx, by + 0.01, bz + 0.145), (0.256, 0.256, 0.008), mats["VRGear_Dark"], bevel=0.002)
    create_box("Bambu_BedCarriage", col, (bx, by + 0.01, bz + 0.132), (0.22, 0.22, 0.016), mats["MetalDark"])
    create_box("Bambu_PrintPart", col, (bx, by + 0.01, bz + 0.158), (0.046, 0.048, 0.018), mats["QuestWhite"], bevel=0.003)
    for zx_r in (-0.125, 0.125):
        create_cylinder(f"Bambu_ZRod_{zx_r:.2f}", col, (bx + zx_r, by + 0.01, bz + ph * 0.5), 0.005, ph - 0.06, mats["StainlessSteel"], segs=10)
    create_box("Bambu_GantryRailY", col, (bx, by + 0.01, bz + 0.345), (0.31, 0.014, 0.014), mats["MetalDark"])
    create_box("Bambu_Toolhead", col, (bx, by + 0.01, bz + 0.315), (0.064, 0.068, 0.088), mats["RTXShroud"], bevel=0.006)
    create_cylinder("Bambu_Nozzle", col, (bx, by + 0.01, bz + 0.264), 0.005, 0.016, mats["MetalBrass"], segs=10)
    create_tube_polyline("Bambu_PTFE_Tube", col, [Vector((bx, by + 0.01, bz + 0.36)), Vector((bx - 0.04, by + 0.08, bz + ph - 0.01)), Vector((bx - 0.02, by + 0.16, bz + ph + 0.03))], 0.0032, mats["QuestWhite"], segs=8)

    # Top-Mounted Bambu Lab AMS (4-Spool Automated Material System under Smoked Lid)
    ams_z = bz + ph
    create_box("Bambu_AMS_Body", col, (bx, by + 0.02, ams_z + 0.056), (0.368, 0.283, 0.112), mats["QuestWhite"], bevel=0.012)
    create_box("Bambu_AMS_Trim", col, (bx, by - 0.122, ams_z + 0.065), (0.352, 0.008, 0.024), mats["VRGear_Dark"])
    create_box("Bambu_AMS_Lid", col, (bx, by + 0.02, ams_z + 0.168), (0.360, 0.275, 0.112), mats["GlassClear"], bevel=0.014)
    for sp_idx, sp_mat in enumerate([mats["VRGear_Dark"], mats["QuestWhite"], mats["CushionB"], mats["CushionA"]]):
        sx_sp = bx - 0.120 + sp_idx * 0.080
        create_cylinder(f"Bambu_AMS_Spool_{sp_idx+1}", col, (sx_sp, by + 0.02, ams_z + 0.135), 0.072, 0.056, sp_mat, segs=22, rot_deg=(0, 90, 0))
        create_cylinder(f"Bambu_AMS_SpoolHub_{sp_idx+1}", col, (sx_sp, by + 0.02, ams_z + 0.135), 0.026, 0.060, mats["MetalDark"], segs=14, rot_deg=(0, 90, 0))

    # =====================================================================
    # H. UNOPENED COUPANG & AMAZON DELIVERY PARCEL BOXES UNDER 3D PRINTER WORKBENCH!
    # =====================================================================
    def build_unopened_parcel(pname: str, cx: float, cy: float, base_z: float, sx: float, sy: float, sz: float, yaw: float, brand: str):
        top_mat = mats["ParcelCoupangTop"] if brand == "coupang" else mats["ParcelAmazonTop"]
        create_box(f"{pname}_Body", col, (cx, cy, base_z + sz * 0.5), (sx, sy, sz), mats["ParcelKraft"], rot_deg=(0, 0, yaw), bevel=0.004, uv_scale=1.6)
        create_top_decal_quad(f"{pname}_TopLabel", col, (cx, cy, base_z + sz + 0.0012), sx * 0.985, sy * 0.985, top_mat, rot_z_deg=yaw)
        # Front-facing label decal on -Y side so parcel branding & waybill read clearly even at eye-level!
        p_rot = Euler((0.0, 0.0, math.radians(yaw)), "XYZ").to_matrix()
        front_p = Vector((cx, cy, base_z + sz * 0.5)) + p_rot @ Vector((0.0, -sy * 0.5 - 0.0014, 0.0))
        create_decal_quad(f"{pname}_FrontPrint", col, front_p, sx * 0.94, sz * 0.92, Vector((0.0, -1.0, 0.0)), top_mat, rot_z_deg=yaw)

    build_unopened_parcel("Parcel_Box_AmazonLg", -1.42, 2.48, 0.0, 0.42, 0.34, 0.25, -7.0, "amazon")
    build_unopened_parcel("Parcel_Box_CoupangTop", -1.44, 2.49, 0.25, 0.34, 0.27, 0.19, 12.0, "coupang")
    build_unopened_parcel("Parcel_Box_CoupangBase", -1.90, 2.50, 0.0, 0.38, 0.30, 0.22, 6.0, "coupang")
    build_unopened_parcel("Parcel_Box_AmazonSmall", -1.88, 2.48, 0.22, 0.25, 0.23, 0.14, -16.0, "amazon")

    # Shift West PC Desk, Chair, Monitors, PC Tower, Quest 3, Toolbox & SlimeVR cleanly -1.10m to expanded West Wing!
    workbench_keep_prefixes = (
        "Workbench_", "JejuPoster_", "Pegboard_", "Tool_", "ESD_", "SlimeDIY_",
        "DIY_", "Solder_", "Multimeter_", "Bambu_", "Parcel_",
        "VR_TouchPro_", "CC0_QuestPro_",
    )
    for obj in col.all_objects:
        if not obj.name.startswith(workbench_keep_prefixes):
            obj.location.x -= 1.10


# =====================================================================
# 5. JEJU VERANDA TERRACE, BOTANICAL TANGERINE TREE & PICKUPS
# =====================================================================
def build_terrace_and_props(col, mats, table_top_z: float):
    # Weathered Wooden Veranda Deck stopping cleanly at Y = 4.78 (Concept-2 garden border outside!)
    create_box("Veranda_WoodDeck", col, (0.95, 3.80, -0.02), (4.96, 1.96, 0.12), mats["WoodDeck"], uv_scale=0.35)
    create_box("Veranda_DeckStep_Trim", col, (0.95, 4.78, -0.02), (5.00, 0.08, 0.13), mats["WoodDark"], bevel=0.008)

    # Veranda Bench + Sculpted Cushions + Low Asian Tea Table
    create_box("Veranda_Bench_Top", col, (2.15, 3.35, 0.42), (1.36, 0.44, 0.05), mats["WoodDeck"], bevel=0.009)
    for bx in (1.60, 2.70):
        create_box(f"Veranda_Bench_Leg_{bx:.1f}", col, (bx, 3.35, 0.22), (0.075, 0.38, 0.38), mats["WoodDark"], bevel=0.005)
    create_sculpted_cushion("Veranda_Bench_CushionA", col, (1.85, 3.35, 0.475), (0.44, 0.38, 0.065), mats["CushionB"])
    create_sculpted_cushion("Veranda_Bench_CushionB", col, (2.42, 3.35, 0.475), (0.44, 0.38, 0.065), mats["CushionCream"])
    import_cc0_prop("chinese_tea_table", col, "CC0_Veranda_TeaTable", (1.05, 3.36, 0.04), target_width=0.52, rot_deg=(0, 0, 12), max_tris=2400)

    # Ribbed Korean Hanging Eaves Paper Lantern + Tassel (shifted neatly to East corner clear of Scenic Terrace Mirror)
    lx, ly = 3.16, 4.48
    create_cylinder("Eaves_Lantern_Cord", col, (lx, ly, 2.26), 0.006, 0.30, mats["MetalDark"], segs=8)
    create_cylinder("Eaves_Lantern_Body", col, (lx, ly, 1.98), 0.115, 0.28, mats["HanjiGlow"], segs=18)
    for rz in (1.89, 1.94, 1.99, 2.04, 2.09):
        create_cylinder(f"Eaves_Lantern_Rib_{rz:.2f}", col, (lx, ly, rz), 0.119, 0.007, mats["WoodDark"], segs=18)
    create_cylinder("Eaves_Lantern_CapT", col, (lx, ly, 2.13), 0.088, 0.032, mats["WoodDark"], segs=16)
    create_cylinder("Eaves_Lantern_CapB", col, (lx, ly, 1.83), 0.088, 0.032, mats["WoodDark"], segs=16)
    create_cylinder("Eaves_Lantern_Tassel", col, (lx, ly, 1.74), 0.015, 0.14, mats["CushionA"], segs=8, radius2=0.004)

    # Scenic Veranda Full-Height Architectural Mirror (rot_z = -32 deg -> faces SW directly toward open cafe glass doors & veranda!)
    tm_x, tm_y, tm_yaw = 2.40, 4.24, -32.0
    tm_rot = Euler((0.0, 0.0, math.radians(tm_yaw)), "XYZ").to_matrix()
    tm_fwd = tm_rot @ Vector((0.0, -1.0, 0.0))    # exact SW mirror front normal
    tm_right = tm_rot @ Vector((1.0, 0.0, 0.0))   # exact mirror horizontal right axis
    create_box("TerraceMirror_BasePlinth", col, (tm_x, tm_y, 0.075), (1.08, 0.16, 0.07), mats["WoodDark"], rot_deg=(0, 0, tm_yaw), bevel=0.006)
    create_box("TerraceMirror_Frame", col, (tm_x, tm_y, 0.99), (1.04, 0.055, 1.80), mats["WoodDark"], rot_deg=(0, 0, tm_yaw), bevel=0.008)
    create_box("TerraceMirror_BrassTrim", col, (tm_x + tm_fwd.x * 0.022, tm_y + tm_fwd.y * 0.022, 0.99), (0.97, 0.014, 1.73), mats["MetalBrass"], rot_deg=(0, 0, tm_yaw), bevel=0.003)
    create_box("TerraceMirror_Surface_Placeholder", col, (tm_x + tm_fwd.x * 0.030, tm_y + tm_fwd.y * 0.030, 0.99), (0.93, 0.010, 1.69), mats["MirrorGlass"], rot_deg=(0, 0, tm_yaw))
    # Compact Rear A-Frame Oak Easel Struts tucked neatly behind mirror
    for sgn in (-0.34, 0.34):
        p_top = Vector((tm_x, tm_y, 1.18)) + tm_right * sgn - tm_fwd * 0.03
        p_bot = Vector((tm_x, tm_y, 0.04)) + tm_right * sgn - tm_fwd * 0.24
        create_tube_polyline(f"TerraceMirror_EaselLeg_{'L' if sgn < 0 else 'R'}", col, [p_bot, p_top], 0.018, mats["WoodDark"], segs=8, smooth_curve=False)
    # Dedicated mini MIRROR control card mounted cleanly on right frame side facing exact SW
    tp_pos = Vector((tm_x, tm_y, 1.16)) + tm_right * 0.69
    create_box("TerraceMirror_Panel_Post", col, (tp_pos.x, tp_pos.y, 0.58), (0.042, 0.042, 1.10), mats["WoodDark"], rot_deg=(0, 0, tm_yaw), bevel=0.004)
    create_box("TerraceMirror_Panel_Frame", col, (tp_pos.x, tp_pos.y, tp_pos.z), (0.34, 0.032, 0.44), mats["WoodDark"], rot_deg=(0, 0, tm_yaw), bevel=0.005)
    create_box("TerraceMirror_Panel_Backplate", col, (tp_pos.x + tm_fwd.x * 0.018, tp_pos.y + tm_fwd.y * 0.018, tp_pos.z), (0.30, 0.010, 0.40), mats["MetalDark"], rot_deg=(0, 0, tm_yaw))

    # Potted Citrus Tree inside Veranda Corner
    tx, ty = -1.05, 4.22
    create_cylinder("TangerineTree_Pot", col, (tx, ty, 0.22), 0.19, 0.40, mats["Terracotta"], segs=20, radius2=0.26)
    create_cylinder("TangerineTree_PotRim", col, (tx, ty, 0.42), 0.275, 0.04, mats["Terracotta"], segs=20)
    create_cylinder("TangerineTree_Soil", col, (tx, ty, 0.41), 0.24, 0.02, mats["JejuBasalt"], segs=16)
    create_tube_polyline("TangerineTree_Trunk", col, [Vector((tx, ty, 0.42)), Vector((tx + 0.02, ty - 0.02, 0.68)), Vector((tx - 0.02, ty + 0.02, 0.95)), Vector((tx, ty, 1.22))], 0.042, mats["WoodDark"], segs=10)
    create_tube_polyline("TangerineTree_Branch1", col, [Vector((tx - 0.01, ty, 0.88)), Vector((tx + 0.18, ty - 0.12, 1.06)), Vector((tx + 0.28, ty - 0.18, 1.18))], 0.022, mats["WoodDark"], segs=8)
    create_tube_polyline("TangerineTree_Branch2", col, [Vector((tx, ty + 0.01, 0.94)), Vector((tx - 0.22, ty + 0.10, 1.12)), Vector((tx - 0.30, ty + 0.16, 1.24))], 0.022, mats["WoodDark"], segs=8)
    create_tube_polyline("TangerineTree_Branch3", col, [Vector((tx, ty, 1.02)), Vector((tx + 0.04, ty + 0.24, 1.22))], 0.018, mats["WoodDark"], segs=8)

    # Build 140+ individually oriented crisp stylized citrus leaf tufts into 1 clean combined mesh
    rng = random.Random(4242)
    bm_leaves = bmesh.new()
    canopy_centers = [
        Vector((tx, ty, 1.32)), Vector((tx + 0.24, ty - 0.14, 1.18)),
        Vector((tx - 0.26, ty + 0.12, 1.20)), Vector((tx + 0.04, ty + 0.22, 1.24)),
        Vector((tx - 0.04, ty - 0.20, 1.16)),
    ]
    for _ in range(145):
        c = canopy_centers[rng.randrange(len(canopy_centers))]
        off = Vector((rng.gauss(0, 0.13), rng.gauss(0, 0.13), rng.gauss(0, 0.10)))
        pos = c + off
        rot = Euler((rng.uniform(-0.8, 0.8), rng.uniform(-0.8, 0.8), rng.uniform(0, 6.28)), "XYZ").to_matrix()
        lw, ll = rng.uniform(0.042, 0.068), rng.uniform(0.085, 0.125)
        v0 = bm_leaves.verts.new(pos + rot @ Vector((0, 0, 0)))
        v1 = bm_leaves.verts.new(pos + rot @ Vector((lw * 0.5, ll * 0.45, 0.012)))
        v2 = bm_leaves.verts.new(pos + rot @ Vector((0, ll, -0.01)))
        v3 = bm_leaves.verts.new(pos + rot @ Vector((-lw * 0.5, ll * 0.45, 0.012)))
        bm_leaves.faces.new((v0, v1, v2, v3))
    leaf_mesh = bpy.data.meshes.new("TangerineTree_Leaves")
    bm_leaves.to_mesh(leaf_mesh)
    bm_leaves.free()
    leaf_obj = bpy.data.objects.new("TangerineTree_Leaves", leaf_mesh)
    leaf_obj.data.materials.append(mats["FoliageGreen"])
    link_to_collection(leaf_obj, col)
    add_uvs(leaf_obj, box_scale=2.0)

    for fi in range(18):
        c = canopy_centers[fi % len(canopy_centers)]
        ang = fi * 2.39996
        rad = rng.uniform(0.16, 0.25)
        fp = c + Vector((math.cos(ang) * rad, math.sin(ang) * rad, rng.uniform(-0.08, 0.10)))
        create_sphere(f"TangerineTree_Fruit_{fi:02d}", col, fp, (0.042, 0.042, 0.036), mats["TangerineOrange"], subdiv=2)

    # Organic Voronoi/Noise-Displaced Porous Jeju Basalt Stone Wall (현무암 돌담) + CC0 Boulders + CC0 Ferns!
    stone_idx = 0
    def make_basalt_boulder(pos, scale, seed):
        nonlocal stone_idx
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0)
        r_loc = random.Random(seed)
        for v in bm.verts:
            # Angular volcanic facet distortion
            n = 1.0 + 0.22 * math.sin(v.co.x * 3.7 + seed) * math.cos(v.co.y * 4.1 - seed) + r_loc.uniform(-0.10, 0.10)
            v.co = Vector((v.co.x * scale[0] * n, v.co.y * scale[1] * n, v.co.z * scale[2] * n))
        mesh = bpy.data.meshes.new(f"BasaltStone_{stone_idx:03d}")
        bm.to_mesh(mesh)
        bm.free()
        obj = bpy.data.objects.new(f"BasaltStone_{stone_idx:03d}", mesh)
        obj.location = pos
        obj.rotation_euler = Euler((r_loc.uniform(0, 0.4), r_loc.uniform(0, 0.4), r_loc.uniform(0, 3.14)), "XYZ")
        obj.data.materials.append(mats["JejuBasalt"])
        link_to_collection(obj, col)
        add_uvs(obj, box_scale=0.9)
        stone_idx += 1

    for row_idx, row_z in enumerate((0.13, 0.33, 0.52, 0.69)):
        n_stones = 24
        offset_x = 0.11 if row_idx % 2 == 1 else 0.0
        for i in range(n_stones):
            sx = -1.62 + offset_x + i * (5.16 / (n_stones - 1)) + rng.uniform(-0.04, 0.04)
            sy = 5.38 + rng.uniform(-0.04, 0.04)
            sz = row_z + rng.uniform(-0.022, 0.022)
            sc = (rng.uniform(0.15, 0.22), rng.uniform(0.13, 0.19), rng.uniform(0.10, 0.14))
            make_basalt_boulder((sx, sy, sz), sc, 1000 + stone_idx)
    for side_x in (-1.78, 3.60):
        for row_idx, row_z in enumerate((0.13, 0.33, 0.52, 0.69)):
            offset_y = 0.11 if row_idx % 2 == 1 else 0.0
            for i in range(11):
                sy = 3.22 + offset_y + i * 0.195 + rng.uniform(-0.03, 0.03)
                sc = (rng.uniform(0.13, 0.18), rng.uniform(0.15, 0.20), rng.uniform(0.10, 0.13))
                make_basalt_boulder((side_x, sy, row_z), sc, 2000 + stone_idx)

    # Outdoor Basalt Stone Curb & Garden Soil Strip strictly outside deck planks (Y = 5.06) matching Concept-2
    create_box("Terrace_Planter_Curb", col, (0.95, 4.86, -0.02), (4.92, 0.08, 0.08), mats["WoodDark"], bevel=0.006)
    create_box("Terrace_Garden_Soil", col, (0.95, 5.06, -0.06), (4.90, 0.38, 0.10), mats["JejuBasalt"], uv_scale=0.6)

    # CC0 Botanical Ferns rooted cleanly in the outdoor soil strip (outside deck planks!) + Accent Boulders
    for idx, (fx, fh, fyaw) in enumerate([
        (-1.15, 0.42, 25), (0.35, 0.36, -18),
        (1.85, 0.40, 65), (2.88, 0.44, -45),
    ]):
        import_cc0_prop("fern_02", col, f"CC0_PorchFern_{idx}", (fx, 5.10, -0.04), target_height=fh, rot_deg=(0, 0, fyaw), max_tris=1800, is_foliage=True, reuse_mesh=True)
    import_cc0_prop("boulder_01", col, "CC0_GardenBoulder_A", (-1.55, 5.45, -0.22), target_height=0.55, rot_deg=(0, 0, 30), max_tris=1800, tint_override=(0.24, 0.26, 0.29, 1.0))
    import_cc0_prop("boulder_01", col, "CC0_GardenBoulder_B", (3.25, 5.42, -0.22), target_height=0.48, rot_deg=(0, 0, 140), max_tris=1800, tint_override=(0.24, 0.26, 0.29, 1.0))

    # Pickupable Hero Props (cleanly spaced on Kitchen Island Countertop at X=-2.62, Y=-0.22, Z=table_top_z)
    create_cylinder("Prop_Teapot", col, (-2.66, -0.34, table_top_z + 0.055), 0.062, 0.105, mats["CeramicWhite"], segs=18)
    create_cylinder("Prop_TeaMug_A", col, (-2.50, -0.44, table_top_z + 0.040), 0.034, 0.080, mats["CeramicWhite"], segs=16)
    create_cylinder("Prop_TeaMug_B", col, (-2.48, -0.26, table_top_z + 0.040), 0.034, 0.080, mats["Terracotta"], segs=16)

    bowl = import_cc0_prop("wooden_bowl_01", col, "Prop_Tangerine_Bowl", (-2.62, -0.60, table_top_z), target_width=0.20, max_tris=1800)
    if bowl is None:
        create_cylinder("Prop_Tangerine_Bowl", col, (-2.62, -0.60, table_top_z + 0.032), 0.10, 0.062, mats["WoodDark"], segs=16)
    for tidx, tpos in enumerate([
        (-2.65, -0.61, table_top_z + 0.055),
        (-2.59, -0.58, table_top_z + 0.055),
        (-2.62, -0.63, table_top_z + 0.080),
    ]):
        create_sphere(f"Prop_Tangerine_{tidx+1}", col, tpos, (0.032, 0.032, 0.027), mats["TangerineOrange"], subdiv=2)

    lantern = import_cc0_prop("wooden_lantern_01", col, "Prop_HandLantern", (1.15, 4.50, 0.04), target_height=0.30, rot_deg=(0, 0, -25), max_tris=2200)
    if lantern is None:
        create_cylinder("Prop_HandLantern", col, (1.15, 4.50, 0.15), 0.075, 0.20, mats["HanjiGlow"], segs=12)

    create_sculpted_cushion("Prop_ThrowPillow", col, (1.18, -0.52, 0.07), (0.38, 0.38, 0.10), mats["CushionA"], rot_deg=(0, 0, 22))


# =====================================================================
# 6. MODERN JEJU ROADVIEW COASTAL VISTA: OPEN OCEAN, WHITE BUCKWHEAT FIELDS (메밀밭),
#    LUSH GRASS MEADOWS (풀밭), LIGHTHOUSE & DISTINCT MODERN JEJU ARCHITECTURE
# =====================================================================
def build_jeju_vista(col, mats):
    # Coastal terrain sloping gracefully from veranda (Y=5.4, Z=-0.22) down to shimmering Jeju shoreline (Y=42, Z=-6.8)!
    bm = bmesh.new()
    nx, ny = 52, 40
    x_min, x_max = -98.0, 98.0
    y_min, y_max = -24.0, 56.0
    grid = []

    def hill_z(px: float, py: float) -> float:
        if py < 6.0 and abs(px) < 11.5:
            return -0.22
        st = max(0.0, (py - 5.4) / 39.0)
        # Gentle coastal slope dropping cleanly below sea level (Z=-6.8) past Y=42, rising slightly on left/right flanks
        flank_lift = 1.65 * min(1.0, (abs(px) / 34.0) ** 1.6) * min(1.0, st * 1.4)
        base = -0.22 - 7.4 * (st ** 1.08) + flank_lift
        undul = 0.34 * math.sin(px * 0.09 + py * 0.05) + 0.16 * math.cos(px * 0.19 - py * 0.11) * min(1.0, st)
        return base + undul

    for iy in range(ny):
        y = y_min + (iy / float(ny - 1)) * (y_max - y_min)
        row = []
        for ix in range(nx):
            x = x_min + (ix / float(nx - 1)) * (x_max - x_min)
            row.append(bm.verts.new((x, y, hill_z(x, y))))
        grid.append(row)
    for iy in range(ny - 1):
        for ix in range(nx - 1):
            bm.faces.new((grid[iy][ix], grid[iy][ix + 1], grid[iy + 1][ix + 1], grid[iy + 1][ix]))
    tmesh = bpy.data.meshes.new("Jeju_Hillside_Terrain")
    bm.to_mesh(tmesh)
    bm.free()
    tobj = bpy.data.objects.new("Jeju_Hillside_Terrain", tmesh)
    tobj.data.materials.append(mats["HillsideGrass"])
    link_to_collection(tobj, col)
    for p in tobj.data.polygons:
        p.use_smooth = True
    add_uvs(tobj, box_scale=0.16)

    # Winding Basalt Cobblestone Olle-gil Coastal Road curving gracefully through the buckwheat fields down to the sea!
    bm_lane = bmesh.new()
    lane_steps = 30
    lane_rows = []
    for li in range(lane_steps):
        t = li / float(lane_steps - 1)
        ly = 7.4 + t * 33.0
        lx = -2.0 + 4.4 * math.sin(t * 2.4) + 1.8 * t
        lw = 2.5
        lz_l = hill_z(lx - lw * 0.5, ly) + 0.08
        lz_r = hill_z(lx + lw * 0.5, ly) + 0.08
        lane_rows.append((bm_lane.verts.new((lx - lw * 0.5, ly, lz_l)), bm_lane.verts.new((lx + lw * 0.5, ly, lz_r))))
    for li in range(lane_steps - 1):
        bm_lane.faces.new((lane_rows[li][0], lane_rows[li][1], lane_rows[li + 1][1], lane_rows[li + 1][0]))
    lmesh = bpy.data.meshes.new("Jeju_Olle_CobbleLane")
    bm_lane.to_mesh(lmesh)
    bm_lane.free()
    lobj = bpy.data.objects.new("Jeju_Olle_CobbleLane", lmesh)
    lobj.data.materials.append(mats["CobbleLane"])
    link_to_collection(lobj, col)
    add_uvs(lobj, box_scale=0.45)

    # Wide-Open Shimmering Jeju Sea Directly Visible from Veranda (Z = -6.80, Y = 36..220!)
    bm_sea = bmesh.new()
    sx_n, sy_n = 42, 24
    s_grid = []
    for iy in range(sy_n):
        sy_v = 36.0 + (iy / float(sy_n - 1)) * 184.0
        srow = []
        for ix in range(sx_n):
            sx_v = -165.0 + (ix / float(sx_n - 1)) * 330.0
            srow.append(bm_sea.verts.new((sx_v, sy_v, -6.80)))
        s_grid.append(srow)
    for iy in range(sy_n - 1):
        for ix in range(sx_n - 1):
            bm_sea.faces.new((s_grid[iy][ix], s_grid[iy][ix + 1], s_grid[iy + 1][ix + 1], s_grid[iy + 1][ix]))
    sea_mesh = bpy.data.meshes.new("Jeju_Sea_Far")
    bm_sea.to_mesh(sea_mesh)
    bm_sea.free()
    sea_obj = bpy.data.objects.new("Jeju_Sea_Far", sea_mesh)
    sea_obj.data.materials.append(mats["SeaFar"])
    link_to_collection(sea_obj, col)
    add_uvs(sea_obj, box_scale=0.02)

    # Coastal Basalt Breakwater + Iconic Jeju Red-and-White Lighthouse with Glowing Warm Beacon + 2 Distant Fishing Boats!
    lh_x, lh_y, lh_z = 16.5, 54.0, -6.55
    create_box("Jeju_Breakwater", col, (lh_x - 6.8, lh_y + 0.8, lh_z - 0.15), (15.5, 2.8, 1.8), mats["JejuBasalt"], rot_deg=(0, 0, -10), bevel=0.16)
    create_cylinder("Jeju_Lighthouse_Base", col, (lh_x, lh_y, lh_z + 1.25), 1.25, 1.9, mats["JejuBasalt"], segs=16)
    create_cylinder("Jeju_Lighthouse_ShaftA", col, (lh_x, lh_y, lh_z + 3.65), 1.00, 3.0, mats["CeramicWhite"], segs=18, radius2=0.80)
    create_cylinder("Jeju_Lighthouse_Stripe", col, (lh_x, lh_y, lh_z + 5.85), 0.80, 1.55, mats["CamelliaRed"], segs=18, radius2=0.70)
    create_cylinder("Jeju_Lighthouse_Gallery", col, (lh_x, lh_y, lh_z + 6.75), 0.98, 0.24, mats["ObsidianBlack"], segs=18)
    create_cylinder("Jeju_Lighthouse_Beacon", col, (lh_x, lh_y, lh_z + 7.40), 0.58, 1.10, mats["StreetLampGlow"], segs=16)
    create_cylinder("Jeju_Lighthouse_Dome", col, (lh_x, lh_y, lh_z + 8.15), 0.68, 0.65, mats["CamelliaRed"], segs=16, radius2=0.08)

    for b_i, (bx_b, by_b, byaw) in enumerate([(-6.5, 68.0, 18), (6.0, 82.0, -24)]):
        create_box(f"Jeju_FishingBoat_Hull_{b_i}", col, (bx_b, by_b, -6.55), (3.4, 1.25, 0.68), mats["CeramicWhite"], rot_deg=(0, 0, byaw), bevel=0.12)
        create_box(f"Jeju_FishingBoat_Cabin_{b_i}", col, (bx_b, by_b, -5.92), (1.3, 0.90, 0.80), mats["RoofTile_Blue"], rot_deg=(0, 0, byaw), bevel=0.05)
        create_sphere(f"Jeju_FishingBoat_Lamp_{b_i}", col, (bx_b, by_b, -5.25), (0.22, 0.22, 0.22), mats["StreetLampGlow"], subdiv=1)

    # Volcanic Oreum Silhouettes Framing Left & Far-Right Horizons (leaving the Center-to-East Ocean & Skybox Wide Open!)
    for idx, (oname, opos, osc) in enumerate([
        ("Oreum_Left", (-54.0, 96.0, -8.0), (48.0, 24.0, 23.5)),
        ("Oreum_FarLeft", (-102.0, 122.0, -9.0), (54.0, 26.0, 27.0)),
        ("Oreum_Right", (66.0, 102.0, -8.5), (46.0, 24.0, 21.0)),
    ]):
        o_obj = create_sphere(oname, col, opos, (1.0, 1.0, 1.0), mats["OreumFar"], subdiv=4, smooth=True)
        for v in o_obj.data.vertices:
            r2 = v.co.x * v.co.x + v.co.y * v.co.y
            crater = 0.20 * math.exp(-r2 * 14.0) if v.co.z > 0.35 else 0.0
            ridge = 0.11 * math.sin(v.co.x * 6.5 + idx * 1.4) * math.cos(v.co.y * 5.2 - idx) + 0.05 * math.sin(v.co.x * 13.0 + v.co.z * 9.0)
            v.co = Vector((v.co.x * osc[0] * (1.0 + ridge), v.co.y * osc[1] * (1.0 + ridge), max(0.0, v.co.z - crater) * osc[2]))
        o_obj.data.update()
        add_uvs(o_obj, box_scale=0.045)

    # =====================================================================
    # ICONIC JEJU WHITE BUCKWHEAT BLOSSOM FIELDS (제주 메밀밭) + LUSH GRASS MEADOWS (풀밭)!
    # =====================================================================
    rng = random.Random(909)
    bm_bw_leaves = bmesh.new()
    bm_bw_flowers = bmesh.new()

    # 3 Sweeping Terraced Buckwheat Blossom Plots framing the Olle-gil road & overlooking the open ocean!
    buckwheat_plots = [
        (-14.5, -1.6, 10.2, 29.5, 250),  # West rolling buckwheat meadow
        (2.4, 15.5, 10.8, 32.0, 290),    # Center-East foreground-to-coast buckwheat field!
        (-10.5, 13.5, 25.0, 36.2, 185),  # Coastal overlook buckwheat terrace right above the sea!
    ]
    for x0, x1, y0, y1, n_tufts in buckwheat_plots:
        # Subtle lush dark-emerald buckwheat foliage carpet base
        for _ in range(n_tufts):
            fx = rng.uniform(x0, x1)
            fy = rng.uniform(y0, y1)
            # Keep Olle-gil cobble lane clear
            lane_t = max(0.0, min(1.0, (fy - 7.4) / 33.0))
            lane_cx = -2.0 + 4.4 * math.sin(lane_t * 2.4) + 1.8 * lane_t
            if abs(fx - lane_cx) < 1.95:
                continue
            fz = hill_z(fx, fy)
            # Green leafy clump base
            rl = rng.uniform(0.36, 0.62)
            res_l = bmesh.ops.create_icosphere(bm_bw_leaves, subdivisions=1, radius=1.0)
            for v in res_l["verts"]:
                v.co = Vector((fx + v.co.x * rl, fy + v.co.y * rl, fz + 0.14 + v.co.z * 0.14))
            # 4 delicate snow-white buckwheat blossom caps blooming above the emerald leaves
            for bi in range(4):
                ba = rng.uniform(0, 6.283)
                br = rng.uniform(0.04, rl * 0.72)
                bfx, bfy = fx + math.cos(ba) * br, fy + math.sin(ba) * br
                bfz = fz + rng.uniform(0.24, 0.38)
                rb = rng.uniform(0.14, 0.25)
                res_b = bmesh.ops.create_icosphere(bm_bw_flowers, subdivisions=1, radius=1.0)
                for v in res_b["verts"]:
                    v.co = Vector((bfx + v.co.x * rb, bfy + v.co.y * rb, bfz + v.co.z * (rb * 0.42)))

    bw_l_mesh = bpy.data.meshes.new("Jeju_Buckwheat_Foliage")
    bm_bw_leaves.to_mesh(bw_l_mesh)
    bm_bw_leaves.free()
    bw_l_obj = bpy.data.objects.new("Jeju_Buckwheat_Foliage", bw_l_mesh)
    bw_l_obj.data.materials.append(mats["FoliageGreen"])
    link_to_collection(bw_l_obj, col)
    add_uvs(bw_l_obj, box_scale=1.2)

    bw_f_mesh = bpy.data.meshes.new("Jeju_Buckwheat_Blossoms")
    bm_bw_flowers.to_mesh(bw_f_mesh)
    bm_bw_flowers.free()
    bw_f_obj = bpy.data.objects.new("Jeju_Buckwheat_Blossoms", bw_f_mesh)
    bw_f_obj.data.materials.append(mats["BuckwheatWhite"])
    link_to_collection(bw_f_obj, col)
    add_uvs(bw_f_obj, box_scale=1.6)

    # Lush Natural Jeju Meadow Grass Tufts (풀밭) + Delicate Arched Coastal Silver Grass Plumes (억새)
    bm_grass_a = bmesh.new()
    bm_grass_b = bmesh.new()
    for gi in range(340):
        gx = rng.uniform(-24.0, 26.0)
        gy = rng.uniform(6.2, 37.0)
        lane_t = max(0.0, min(1.0, (gy - 7.4) / 33.0))
        lane_cx = -2.0 + 4.4 * math.sin(lane_t * 2.4) + 1.8 * lane_t
        if abs(gx - lane_cx) < 1.65:
            continue
        gz = hill_z(gx, gy)
        tgt_bm = bm_grass_a if (gi % 3 != 0) else bm_grass_b
        for bl in range(5):
            ang_g = bl * 1.25 + rng.uniform(-0.3, 0.3)
            gh = rng.uniform(0.22, 0.48)
            gw = rng.uniform(0.032, 0.055)
            lean_g = rng.uniform(0.10, 0.24)
            dx_g, dy_g = math.cos(ang_g), math.sin(ang_g)
            px_g, py_g = -dy_g * gw, dx_g * gw
            p0 = Vector((gx, gy, gz - 0.02))
            p_mid = Vector((gx + dx_g * lean_g * 0.45, gy + dy_g * lean_g * 0.45, gz + gh * 0.62))
            p_tip = Vector((gx + dx_g * lean_g, gy + dy_g * lean_g, gz + gh))
            v0 = tgt_bm.verts.new(p0 - Vector((px_g, py_g, 0)))
            v1 = tgt_bm.verts.new(p0 + Vector((px_g, py_g, 0)))
            v2 = tgt_bm.verts.new(p_mid + Vector((px_g * 0.65, py_g * 0.65, 0)))
            v3 = tgt_bm.verts.new(p_mid - Vector((px_g * 0.65, py_g * 0.65, 0)))
            v4 = tgt_bm.verts.new(p_tip)
            tgt_bm.faces.new((v0, v1, v2, v3))
            tgt_bm.faces.new((v3, v2, v4))

    for m_name, bm_g, gmat in [
        ("Jeju_MeadowGrass_Emerald", bm_grass_a, mats["FoliageGreen"]),
        ("Jeju_MeadowGrass_Sunlit", bm_grass_b, mats["FoliageLight"]),
    ]:
        gm = bpy.data.meshes.new(m_name)
        bm_g.to_mesh(gm)
        bm_g.free()
        go = bpy.data.objects.new(m_name, gm)
        go.data.materials.append(gmat)
        link_to_collection(go, col)
        add_uvs(go, box_scale=1.5)

    # =====================================================================
    # 10 DISTINCT MODERN JEJU ROADVIEW HOUSES (4 ARCHITECTURAL STYLES, ZERO CLUTTER!)
    # Placed gracefully on Left & Right coastal flanks so Center-to-East Ocean & Buckwheat Fields stay wide open!
    # =====================================================================
    modern_jeju_houses = [
        # (x, y, style, yaw_deg, accent_roof_mat)
        (-16.5, 15.5, "modern_villa", 14.0, mats["RoofTile_Dark"]),      # Left foreground: Modern White Stucco & Basalt Cube Villa/Cafe
        (-25.5, 25.0, "doljip", 8.0, mats["RoofTile_Dark"]),             # Left mid: Authentic Renovated Jeju Basalt Stone House (돌집)
        (-15.0, 29.5, "rural_tin", 18.0, mats["RoofTile_Blue"]),         # Left coastal: Pastel-Blue Tin-Roof Jeju House + Greenhouse
        (-28.0, 38.0, "modern_2f", 12.0, mats["RoofTile_Dark"]),         # Far-left cliff: 2-Story Modern Jeju Pension
        (-6.2, 23.5, "doljip", -12.0, mats["RoofTile_Orange"]),          # Mid-left nestled by buckwheat field: Low Jeju Stone Cottage
        (20.5, 16.0, "modern_2f", -16.0, mats["RoofTile_Dark"]),         # Right foreground: Modern 2F Jeju Coastal Villa & Glass Balcony
        (28.5, 24.5, "modern_villa", -20.0, mats["RoofTile_Dark"]),      # Right mid: Modern White Cube Jeju Cafe
        (19.5, 30.5, "rural_tin", -10.0, mats["RoofTile_Green"]),        # Right coastal: Sage-Green Roof Jeju Farmhouse
        (33.5, 36.0, "doljip", -14.0, mats["RoofTile_Dark"]),            # Far-right ridge: Traditional Basalt Jeju Dol-Jip
        (-36.0, 17.0, "rural_tin", 22.0, mats["RoofTile_Orange"]),       # Outer-left meadow farmhouse
    ]

    for idx, (hx, hy, style, yaw, rmat) in enumerate(modern_jeju_houses):
        hz = hill_z(hx, hy)
        yr = math.radians(yaw)
        cy, sy = math.cos(yr), math.sin(yr)
        def hpt(lx: float, ly: float, lz: float):
            return (hx + lx * cy - ly * sy, hy + lx * sy + ly * cy, hz + lz)

        if style == "modern_villa":
            # Modern Jeju White-Stucco & Basalt Cube Villa / Cafe (flat parapet roof + huge warm floor-to-ceiling glass + wood terrace)
            w, d, h = 7.2, 4.8, 3.25
            create_box(f"JejuModVilla_Plinth_{idx}", col, (hx, hy, hz - 0.15), (w + 0.8, d + 0.9, 0.95), mats["JejuBasalt"], rot_deg=(0, 0, yaw), bevel=0.04)
            create_box(f"JejuModVilla_Main_{idx}", col, hpt(-0.8, 0.0, h * 0.5 + 0.12), (w * 0.72, d, h), mats["CeramicWhite"], rot_deg=(0, 0, yaw), bevel=0.03)
            create_box(f"JejuModVilla_StoneWing_{idx}", col, hpt(w * 0.30, 0.25, h * 0.52 + 0.12), (w * 0.36, d * 0.86, h * 1.06), mats["JejuBasalt"], rot_deg=(0, 0, yaw), bevel=0.03)
            create_box(f"JejuModVilla_RoofCap_{idx}", col, (hx, hy, hz + h + 0.22), (w + 0.55, d + 0.65, 0.22), mats["ObsidianBlack"], rot_deg=(0, 0, yaw), bevel=0.02)
            # Huge modern cafe-style glowing floor-to-ceiling panoramic windows + sleek black aluminum mullions
            create_box(f"JejuModVilla_WinFrame_{idx}", col, hpt(-0.85, -d * 0.50, 1.52), (4.10, 0.14, 2.25), mats["ObsidianBlack"], rot_deg=(0, 0, yaw))
            create_box(f"JejuModVilla_WinGlow_{idx}", col, hpt(-0.85, -d * 0.52, 1.52), (3.92, 0.06, 2.08), mats["VillageWindows"], rot_deg=(0, 0, yaw))
            for mx in (-1.3, 0.0, 1.3):
                create_box(f"JejuModVilla_Mull_{idx}_{mx:+.1f}", col, hpt(-0.85 + mx, -d * 0.545, 1.52), (0.045, 0.04, 2.12), mats["ObsidianBlack"], rot_deg=(0, 0, yaw))
            create_box(f"JejuModVilla_Deck_{idx}", col, hpt(-0.5, -d * 0.68, 0.22), (w * 0.88, 1.45, 0.14), mats["WoodDeck"], rot_deg=(0, 0, yaw), bevel=0.01)
            create_box(f"JejuModVilla_EaveLED_{idx}", col, hpt(-0.85, -d * 0.56, h + 0.06), (4.20, 0.05, 0.04), mats["StreetLampGlow"], rot_deg=(0, 0, yaw))
            import_cc0_prop("exterior_aircon_unit", col, f"CC0_ModVillaAC_{idx}", hpt(w * 0.52, -0.4, 0.30), target_height=0.55, rot_deg=(0, 0, yaw + 180), max_tris=900, reuse_mesh=True, do_outline=False)

        elif style == "modern_2f":
            # Two-Story Modern Jeju Coastal Pension (Basalt 1F + Cantilevered White 2F + Glass Balcony!)
            w, d = 6.8, 4.6
            create_box(f"JejuPen_Base_{idx}", col, (hx, hy, hz + 1.15), (w, d, 2.75), mats["JejuBasalt"], rot_deg=(0, 0, yaw), bevel=0.04)
            create_box(f"JejuPen_2F_{idx}", col, hpt(0.45, -0.25, 3.85), (w * 0.92, d * 1.06, 2.65), mats["CeramicWhite"], rot_deg=(0, 0, yaw), bevel=0.03)
            create_box(f"JejuPen_Roof_{idx}", col, hpt(0.45, -0.25, 5.24), (w * 0.98, d * 1.14, 0.18), mats["ObsidianBlack"], rot_deg=(0, 0, yaw))
            # 1F & 2F wide glowing architectural windows + glass balcony railing
            create_box(f"JejuPen_Win1F_{idx}", col, hpt(-0.4, -d * 0.51, 1.35), (3.4, 0.08, 1.75), mats["VillageWindows"], rot_deg=(0, 0, yaw))
            create_box(f"JejuPen_Win2F_{idx}", col, hpt(0.45, -d * 0.78, 3.88), (4.4, 0.08, 1.85), mats["VillageWindows"], rot_deg=(0, 0, yaw))
            create_box(f"JejuPen_BalcRail_{idx}", col, hpt(0.45, -d * 0.92, 3.05), (4.8, 0.04, 0.85), mats["GlassClear"], rot_deg=(0, 0, yaw))
            create_box(f"JejuPen_BalcTop_{idx}", col, hpt(0.45, -d * 0.92, 3.48), (4.84, 0.06, 0.05), mats["ObsidianBlack"], rot_deg=(0, 0, yaw))
            create_box(f"JejuPen_PorchLamp_{idx}", col, hpt(2.1, -d * 0.52, 1.85), (0.14, 0.14, 0.22), mats["StreetLampGlow"], rot_deg=(0, 0, yaw))

        elif style == "doljip":
            # Renovated Authentic Jeju Dol-Jip (Low volcanic basalt walls + hipped dark zinc/terracotta roof + warm wood glass doors)
            w, d, h = 6.2, 4.0, 2.35
            create_box(f"JejuDoljip_Wall_{idx}", col, (hx, hy, hz + h * 0.5), (w, d, h + 0.55), mats["JejuBasalt"], rot_deg=(0, 0, yaw), bevel=0.06)
            create_wedge_prism(f"JejuDoljip_Roof_{idx}", col, (hx, hy, hz + h + 0.15), w + 1.15, d + 1.15, 1.38, rmat, rot_deg=(0, 0, yaw), gable_mat=rmat)
            create_box(f"JejuDoljip_Ridge_{idx}", col, (hx, hy, hz + h + 1.56), (0.28, d + 1.18, 0.14), mats["RoofTile_Dark"], rot_deg=(0, 0, yaw))
            create_box(f"JejuDoljip_Porch_{idx}", col, hpt(0.0, -d * 0.62, 0.18), (w * 0.86, 0.95, 0.14), mats["WoodFloor"], rot_deg=(0, 0, yaw))
            for wx_off in (-1.55, 0.0, 1.55):
                create_box(f"JejuDoljip_WinF_{idx}_{wx_off:+.1f}", col, hpt(wx_off, -d * 0.50, 1.24), (1.18, 0.14, 1.48), mats["WoodDark"], rot_deg=(0, 0, yaw))
                create_box(f"JejuDoljip_Win_{idx}_{wx_off:+.1f}", col, hpt(wx_off, -d * 0.525, 1.24), (1.02, 0.06, 1.32), mats["VillageWindows"], rot_deg=(0, 0, yaw))
            create_box(f"JejuDoljip_Sconce_{idx}", col, hpt(2.45, -d * 0.53, 1.72), (0.12, 0.12, 0.18), mats["StreetLampGlow"], rot_deg=(0, 0, yaw))

        else:
            # Rural Jeju Colored Tin-Roof Farm Cottage + Arched White Jeju Citrus Greenhouse (감귤 비닐하우스)
            w, d, h = 5.4, 3.8, 2.55
            create_box(f"JejuRural_Plinth_{idx}", col, (hx, hy, hz - 0.12), (w + 0.35, d + 0.35, 0.80), mats["JejuBasalt"], rot_deg=(0, 0, yaw), bevel=0.04)
            create_box(f"JejuRural_Body_{idx}", col, (hx, hy, hz + h * 0.5 + 0.10), (w, d, h), mats["PlasterWall"], rot_deg=(0, 0, yaw))
            create_wedge_prism(f"JejuRural_Roof_{idx}", col, (hx, hy, hz + h + 0.08), w + 0.90, d + 0.90, 1.35, rmat, rot_deg=(0, 0, yaw), gable_mat=mats["PlasterWall"])
            create_box(f"JejuRural_Ridge_{idx}", col, (hx, hy, hz + h + 1.46), (0.26, d + 0.94, 0.12), rmat, rot_deg=(0, 0, yaw))
            for wx_off in (-1.35, 1.35):
                create_box(f"JejuRural_WinF_{idx}_{wx_off:+.1f}", col, hpt(wx_off, -d * 0.50, 1.38), (1.15, 0.12, 0.72), mats["WoodDark"], rot_deg=(0, 0, yaw))
                create_box(f"JejuRural_Win_{idx}_{wx_off:+.1f}", col, hpt(wx_off, -d * 0.525, 1.38), (0.98, 0.06, 0.58), mats["VillageWindows"], rot_deg=(0, 0, yaw))
            create_box(f"JejuRural_Door_{idx}", col, hpt(0.0, -d * 0.50, 1.00), (0.76, 0.08, 1.65), mats["WoodDark"], rot_deg=(0, 0, yaw))
            create_box(f"JejuRural_Mail_{idx}", col, hpt(-2.8, -d * 0.78, 1.02), (0.24, 0.16, 0.28), mats["CamelliaRed"], rot_deg=(0, 0, yaw), bevel=0.02)
            # Signature Jeju Arched Translucent Citrus Greenhouse (비닐하우스) beside rural house!
            gh_c = hpt(w * 0.78 + 1.6, 0.8, 0.85)
            create_cylinder(f"JejuGreenhouse_{idx}", col, gh_c, 1.35, 5.2, mats["HanjiPaper"], segs=14, rot_deg=(90, 0, yaw))

    # Low Volcanic Basalt Stone Field Dividers (제주 밭담) Framing the Buckwheat Fields + Natural Coastal Basalt Shoreline Rocks
    bm_alleys = bmesh.new()
    for widx, (wx, wy, wlen, wyaw) in enumerate([
        (-8.8, 10.6, 7.6, 6), (8.2, 11.2, 8.8, -5), (-11.5, 22.0, 9.0, 10),
        (10.8, 22.5, 9.5, -8), (-6.0, 32.5, 10.0, 4), (9.0, 33.5, 10.0, -6),
    ]):
        wrad = math.radians(wyaw)
        c_w, s_w = math.cos(wrad), math.sin(wrad)
        n_seg = int(wlen / 0.44)
        step = wlen / float(max(1, n_seg))
        for r_idx, row_z in enumerate((0.15, 0.37)):
            stagger = 0.5 * step if (r_idx % 2 == 1) else 0.0
            for si in range(n_seg):
                t_off = -wlen * 0.5 + (si + 0.5) * step + stagger
                if t_off > wlen * 0.52:
                    continue
                sx = wx + t_off * c_w + rng.uniform(-0.04, 0.04)
                sy = wy + t_off * s_w + rng.uniform(-0.04, 0.04)
                sz = hill_z(sx, sy) + row_z + rng.uniform(-0.02, 0.02)
                res = bmesh.ops.create_icosphere(bm_alleys, subdivisions=1, radius=1.0)
                rx, ry_s, rz_s = rng.uniform(0.28, 0.36), rng.uniform(0.22, 0.30), rng.uniform(0.14, 0.19)
                rmat_s = Euler((rng.uniform(-0.18, 0.18), rng.uniform(-0.18, 0.18), wrad + rng.uniform(-0.25, 0.25)), "XYZ").to_matrix()
                for v in res["verts"]:
                    v.co = Vector((sx, sy, sz)) + rmat_s @ Vector((v.co.x * rx, v.co.y * ry_s, v.co.z * rz_s))
    # Organic Jeju black volcanic basalt shoreline rocks where meadow meets the ocean (Y = 36..39)
    for si in range(44):
        rx_s = -34.0 + si * 1.65 + rng.uniform(-0.45, 0.45)
        ry_s = 36.8 + rng.uniform(-1.0, 1.8)
        rz_s = -6.72 + rng.uniform(-0.18, 0.32)
        res = bmesh.ops.create_icosphere(bm_alleys, subdivisions=1, radius=1.0)
        sx_r, sy_r, sz_r = rng.uniform(0.65, 1.45), rng.uniform(0.55, 1.15), rng.uniform(0.35, 0.72)
        rmat_r = Euler((rng.uniform(-0.2, 0.2), rng.uniform(-0.2, 0.2), rng.uniform(0, 6.28)), "XYZ").to_matrix()
        for v in res["verts"]:
            v.co = Vector((rx_s, ry_s, rz_s)) + rmat_r @ Vector((v.co.x * sx_r, v.co.y * sy_r, v.co.z * sz_r))
    am = bpy.data.meshes.new("Village_AlleyStoneWalls")
    bm_alleys.to_mesh(am)
    bm_alleys.free()
    aobj = bpy.data.objects.new("Village_AlleyStoneWalls", am)
    aobj.data.materials.append(mats["JejuBasalt"])
    link_to_collection(aobj, col)
    add_uvs(aobj, box_scale=0.8)

    # Cinema-Grade Multi-Layer Botanical Coastal Pine & Camellia Trees (placed to frame flanks, never blocking ocean!)
    def spawn_lush_jeju_tree(tname: str, base_pos, height: float, yaw_deg: float, variant: int, has_camellias: bool = False):
        bx, by, bz = base_pos
        sc = height / 4.2
        ry = math.radians(yaw_deg)
        cy, sy = math.cos(ry), math.sin(ry)
        tr_rng = random.Random(3100 + variant * 73)

        trunk_h = 2.05 * sc
        lean_x = tr_rng.uniform(-0.22, 0.24) * sc
        trunk_pts = [
            Vector((bx, by, bz - 0.15)),
            Vector((bx + lean_x * 0.35, by + 0.06 * sc, bz + trunk_h * 0.48)),
            Vector((bx + lean_x, by + 0.08 * sc, bz + trunk_h)),
        ]
        create_tube_polyline(f"{tname}_Trunk", col, trunk_pts, 0.14 * sc, mats["WoodDark"], segs=8)
        top_pt = trunk_pts[-1]
        for b_i, ang_b in enumerate((0.0, 1.55, 3.15, 4.70)):
            ba = ang_b + ry + tr_rng.uniform(-0.25, 0.25)
            blen = (0.76 + (b_i % 2) * 0.16) * sc
            b_mid = Vector((top_pt.x + math.cos(ba) * blen * 0.55, top_pt.y + math.sin(ba) * blen * 0.55, top_pt.z + 0.42 * sc))
            b_end = Vector((top_pt.x + math.cos(ba) * blen, top_pt.y + math.sin(ba) * blen, top_pt.z + 0.78 * sc))
            create_tube_polyline(f"{tname}_Limb_{b_i}", col, [top_pt, b_mid, b_end], 0.064 * sc, mats["WoodDark"], segs=6)

        fol_mats = [mats["FoliageDark"], mats["FoliageGreen"], mats["FoliageLight"]]
        bms = [bmesh.new(), bmesh.new(), bmesh.new()]
        crown_specs = [
            (-0.88, 0.30, 2.08, 0.58, 0.52, 0.28, 0), (0.84, -0.32, 2.16, 0.60, 0.54, 0.30, 0),
            (0.18, 0.82, 2.22, 0.56, 0.50, 0.28, 0), (-0.26, -0.78, 2.12, 0.54, 0.48, 0.26, 0),
            (0.02, 0.02, 2.38, 0.74, 0.68, 0.34, 0), (-0.62, -0.54, 2.26, 0.52, 0.46, 0.26, 0),
            (-0.64, 0.54, 2.60, 0.56, 0.50, 0.30, 1), (0.66, 0.46, 2.68, 0.58, 0.52, 0.32, 1),
            (0.50, -0.58, 2.58, 0.54, 0.48, 0.30, 1), (-0.56, -0.46, 2.54, 0.54, 0.48, 0.28, 1),
            (0.10, -0.08, 2.86, 0.64, 0.58, 0.34, 1), (0.82, 0.08, 2.48, 0.48, 0.44, 0.26, 1),
            (-0.80, -0.06, 2.44, 0.48, 0.44, 0.26, 1), (-0.40, 0.20, 3.16, 0.48, 0.44, 0.26, 2),
            (0.42, -0.18, 3.22, 0.46, 0.42, 0.26, 2), (0.06, 0.38, 3.34, 0.44, 0.40, 0.24, 2),
            (-0.14, -0.26, 3.30, 0.42, 0.38, 0.24, 2), (0.00, 0.02, 3.58, 0.44, 0.42, 0.24, 2),
        ]
        for c_i, (lx, ly, lz, rx, ry_s, rz_s, m_i) in enumerate(crown_specs):
            wx = bx + lean_x * 0.6 + (lx * cy - ly * sy) * sc
            wy = by + (lx * sy + ly * cy) * sc
            wz = bz + lz * sc
            res = bmesh.ops.create_icosphere(bms[m_i], subdivisions=2, radius=1.0)
            for v in res["verts"]:
                lobe = 1.0 + 0.24 * math.sin(v.co.x * 6.4 + c_i * 1.9) * math.cos(v.co.y * 5.8 - variant) + 0.14 * math.sin(v.co.z * 9.0 + c_i)
                v.co = Vector((wx + v.co.x * rx * sc * lobe, wy + v.co.y * ry_s * sc * lobe, wz + v.co.z * rz_s * sc * (0.95 + 0.16 * math.cos(v.co.x * 7.0))))
        for m_i, bm_c in enumerate(bms):
            cm = bpy.data.meshes.new(f"{tname}_Canopy_{m_i}")
            bm_c.to_mesh(cm)
            bm_c.free()
            co = bpy.data.objects.new(f"{tname}_Canopy_{m_i}", cm)
            co.data.materials.append(fol_mats[m_i])
            link_to_collection(co, col)
            for p in co.data.polygons:
                p.use_smooth = True
            add_uvs(co, box_scale=1.2)

        if has_camellias:
            bm_fl = bmesh.new()
            for fi in range(14):
                ang_f = fi * 2.39996 + ry
                rad_f = tr_rng.uniform(0.55, 1.08) * sc
                fz = bz + tr_rng.uniform(2.15, 3.30) * sc
                fx = bx + lean_x * 0.5 + math.cos(ang_f) * rad_f
                fy = by + math.sin(ang_f) * rad_f
                res_f = bmesh.ops.create_icosphere(bm_fl, subdivisions=1, radius=0.068 * sc)
                for v in res_f["verts"]:
                    v.co += Vector((fx, fy, fz))
            fm = bpy.data.meshes.new(f"{tname}_Camellias")
            bm_fl.to_mesh(fm)
            bm_fl.free()
            fo = bpy.data.objects.new(f"{tname}_Camellias", fm)
            fo.data.materials.append(mats["CamelliaRed"])
            link_to_collection(fo, col)
            add_uvs(fo)

    # Lush Coastal Garden Trees framing Left & Right borders (keeping central ocean view wide open!)
    foreground_trees = [
        ((-8.2, 8.2), 4.5, 22, 0, True),
        ((9.2, 8.4), 4.6, -38, 1, True),
        ((-6.2, 6.8), 3.7, 110, 2, True),
        ((6.4, 6.9), 3.8, -75, 3, True),
        ((-6.5, -4.8), 3.8, 15, 4, False),
        ((-0.9, -6.2), 4.2, 82, 0, False),
        ((7.4, -4.8), 4.3, 140, 1, False),
        ((-12.5, 12.2), 5.0, 52, 2, True),
        ((14.5, 12.8), 4.8, -18, 3, True),
        ((-21.0, 19.5), 4.6, 40, 1, True),
        ((24.5, 20.5), 4.7, -55, 0, True),
        ((-19.0, 33.5), 4.4, 88, 3, False),
        ((24.0, 33.0), 4.5, -28, 2, False),
    ]
    for tidx, ((tx, ty), th, tyaw, tvar, has_cam) in enumerate(foreground_trees):
        tz = hill_z(tx, ty) if ty > 5.0 else -0.24
        spawn_lush_jeju_tree(f"JejuGardenTree_{tidx:02d}", (tx, ty, tz), th, tyaw, tvar, has_camellias=has_cam)

    # Compact Poly Haven CC0 Shrubs along Stone Wall & Courtyard (strictly outside all exterior walls!)
    foreground_shrubs = [
        ("shrub_03", (-2.1, 5.65), 0.72, 12),
        ("shrub_03", (0.4, 5.72), 0.65, 88),
        ("shrub_03", (2.7, 5.68), 0.70, -32),
        ("shrub_03", (-4.8, 5.60), 0.85, 55),
        ("shrub_03", (4.7, 5.75), 0.86, 145),
        ("shrub_03", (-5.8, -4.40), 0.68, -18),
        ("shrub_03", (-1.4, -4.95), 0.72, 74),
        ("shrub_03", (7.85, -2.55), 0.88, 200),
    ]
    for fidx, (mid, (fx, fy), fh, fyaw) in enumerate(foreground_shrubs):
        fz = hill_z(fx, fy) if fy > 5.0 else -0.24
        import_cc0_prop(mid, col, f"CC0_GardenShrub_{fidx:02d}", (fx, fy, fz), target_height=fh, rot_deg=(0, 0, fyaw), max_tris=2600, is_foliage=True, do_outline=False, reuse_mesh=True)

    # Vintage Korean Roadview Utility Poles + Transformers + Glowing Sodium Streetlamps along Coastal Road!
    pole_coords = [(-18.5, 19.0), (-8.5, 22.0), (14.5, 21.5), (25.5, 23.0)]
    pole_tops = []
    for pidx, (px, py) in enumerate(pole_coords):
        pz = hill_z(px, py)
        create_cylinder(f"UtilityPole_{pidx:02d}", col, (px, py, pz + 3.1), 0.10, 6.2, mats["MetalDark"], segs=10, radius2=0.072)
        create_box(f"UtilityPole_Arm_{pidx:02d}", col, (px, py, pz + 5.6), (1.35, 0.08, 0.08), mats["MetalDark"])
        for ins_x in (-0.48, 0.0, 0.48):
            create_cylinder(f"UtilityPole_Insulator_{pidx:02d}_{ins_x:+.1f}", col, (px + ins_x, py, pz + 5.70), 0.030, 0.11, mats["CeramicWhite"], segs=8)
        if pidx in (1, 2):
            create_cylinder(f"UtilityPole_Transformer_{pidx:02d}", col, (px + 0.26, py + 0.05, pz + 4.78), 0.16, 0.48, mats["SteelAnthracite"], segs=12)
        create_tube_polyline(
            f"StreetLamp_Arm_{pidx:02d}", col,
            [Vector((px, py, pz + 4.35)), Vector((px, py - 0.52, pz + 4.66)), Vector((px, py - 0.98, pz + 4.60))],
            0.020, mats["MetalDark"], segs=6,
        )
        create_box(f"StreetLamp_Hood_{pidx:02d}", col, (px, py - 1.00, pz + 4.62), (0.18, 0.30, 0.065), mats["MetalDark"], bevel=0.014)
        create_sphere(f"StreetLamp_Bulb_{pidx:02d}", col, (px, py - 1.00, pz + 4.55), (0.10, 0.14, 0.055), mats["StreetLampGlow"], subdiv=1)
        pole_tops.append(Vector((px, py, pz + 5.66)))
    for i in range(len(pole_tops) - 1):
        p0, p1 = pole_tops[i], pole_tops[i + 1]
        for wire_off, sag_amt in ((-0.48, 0.50), (0.48, 0.48)):
            pts = []
            for k in range(7):
                t = k / 6.0
                pt = p0.lerp(p1, t) + Vector((0, wire_off, -sag_amt * math.sin(math.pi * t)))
                pts.append(pt)
            create_tube_polyline(f"PowerWire_{i}_{wire_off:.2f}", col, pts, 0.013, mats["MetalDark"], segs=5)


# =====================================================================
# EXPORT, MANIFEST & EEVEE RENDERS
# =====================================================================
def count_collection_tris(col) -> int:
    total = 0
    for obj in col.all_objects:
        if obj.type == "MESH":
            for poly in obj.data.polygons:
                total += max(1, len(poly.vertices) - 2)
    return total


def export_collections(collections: list) -> None:
    os.makedirs(MODEL_DIR, exist_ok=True)
    export_map = {
        "col_Architecture": "Architecture.fbx",
        "col_Furniture_1F": "Furniture_1F.fbx",
        "col_Furniture_2F_Loft": "Furniture_2F_Loft.fbx",
        "col_VRSetup_Desk": "VRSetup_Desk.fbx",
        "col_Jeju_Terrace_Props": "Jeju_Terrace_Props.fbx",
        "col_Jeju_Vista": "Jeju_Neighborhood_Vista.fbx",
    }
    total_tris = 0
    for col in collections:
        tris = count_collection_tris(col)
        total_tris += tris
        fbx_name = export_map[col.name]
        fbx_path = os.path.join(MODEL_DIR, fbx_name)
        bpy.ops.object.select_all(action="DESELECT")
        for obj in col.all_objects:
            obj.select_set(True)
        bpy.ops.export_scene.fbx(
            filepath=fbx_path,
            use_selection=True,
            apply_scale_options="FBX_SCALE_ALL",
            bake_space_transform=True,
            axis_forward="-Z",
            axis_up="Y",
            mesh_smooth_type="FACE",
            path_mode="AUTO",
            embed_textures=False,
        )
        print(f"[FBX] Exported {fbx_name}: {tris} tris ({os.path.getsize(fbx_path) // 1024} KB)")
    print(f"[BlenderTotal] Total World Triangles = {total_tris}")

    with open(MANIFEST_PATH, "w", encoding="utf-8") as mf:
        json.dump(CC0_MANIFEST, mf, indent=2, ensure_ascii=False)
    print(f"[Manifest] Wrote {len(CC0_MANIFEST)} CC0 materials -> {os.path.basename(MANIFEST_PATH)}")


def setup_eevee_lighting_and_render(col_arch) -> None:
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.eevee.taa_render_samples = 24
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.render.image_settings.file_format = "PNG"

    world = bpy.data.worlds.new("JejuSunsetWorld")
    scene.world = world
    world.use_nodes = True
    wnodes = world.node_tree.nodes
    wlinks = world.node_tree.links
    wnodes.clear()
    wout = wnodes.new("ShaderNodeOutputWorld")
    wbg = wnodes.new("ShaderNodeBackground")
    wbg.inputs["Color"].default_value = (0.95, 0.58, 0.36, 1.0)
    wbg.inputs["Strength"].default_value = 0.85
    wlinks.new(wbg.outputs["Background"], wout.inputs["Surface"])

    col_cam = get_or_create_collection("col_PreviewLightsCams")

    sun_data = bpy.data.lights.new("Preview_Sun", type="SUN")
    sun_data.energy = 3.2
    sun_data.color = (1.0, 0.72, 0.44)
    sun_obj = bpy.data.objects.new("Preview_Sun", sun_data)
    sun_obj.rotation_euler = Euler((math.radians(68), math.radians(-18), math.radians(155)), "XYZ")
    link_to_collection(sun_obj, col_cam)

    for lname, lpos, energy in [
        ("Preview_Lamp_Hanji", (1.78, 0.56, 0.65), 115.0),
        ("Preview_Lamp_CeilingFill", (0.48, -0.30, 3.00), 145.0),
        ("Preview_Lamp_DeskFill", (-2.50, 2.02, 1.65), 85.0),
        ("Preview_Lamp_Loft", (1.65, 1.25, 2.95), 85.0),
        ("Preview_Lamp_Veranda", (2.75, 4.46, 1.90), 95.0),
        ("Preview_Lamp_Bath", (4.32, -1.76, 2.25), 65.0),
    ]:
        ld = bpy.data.lights.new(lname, type="POINT")
        ld.energy = energy
        ld.color = (1.0, 0.80, 0.54)
        ld.shadow_soft_size = 0.25
        lo = bpy.data.objects.new(lname, ld)
        lo.location = lpos
        link_to_collection(lo, col_cam)

    def render_cam(cam_name: str, loc, target, out_file: str, lens: float = 24.0):
        cd = bpy.data.cameras.new(cam_name)
        cd.lens = lens
        cd.clip_end = 400.0
        co = bpy.data.objects.new(cam_name, cd)
        co.location = loc
        co.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
        link_to_collection(co, col_cam)
        scene.camera = co
        scene.render.filepath = os.path.join(ARTIFACT_DIR, out_file)
        bpy.ops.render.render(write_still=True)
        print(f"[Render] Saved {out_file}")

    render_cam("Cam_01_Hero", (-2.05, -2.05, 1.48), (0.35, 2.15, 1.22), "blender_01_interior_hero.png", lens=19.0)
    render_cam("Cam_02_VRDesk", (-2.75, 0.92, 1.42), (-4.02, 2.04, 0.80), "blender_02_vr_desk_detail.png", lens=20.0)
    render_cam("Cam_03_Terrace", (0.42, 3.12, 1.48), (1.75, 4.95, 1.02), "blender_03_terrace_view.png", lens=19.0)
    render_cam("Cam_05_MakerBench", (-2.10, 0.95, 1.24), (-2.42, 2.48, 0.68), "blender_05_maker_workbench.png", lens=19.0)
    render_cam("Cam_06_PCAeron", (-3.72, 1.50, 0.34), (-4.17, 2.34, 0.28), "blender_06_pc_aeron_detail.png", lens=24.0)
    render_cam("Cam_07_BathInterior", (3.62, -1.72, 1.48), (5.35, -1.85, 1.25), "blender_07_bathroom_detail.png", lens=18.0)
    render_cam("Cam_08_EntryWashTower", (-3.22, -2.18, 1.28), (-4.35, -1.35, 1.05), "blender_08_entry_korean_detail.png", lens=20.0)
    render_cam("Cam_09_IslandSofaBunk", (2.30, 0.65, 1.56), (-1.45, -0.35, 0.86), "blender_09_island_sofabed_bunk.png", lens=18.0)

    cutaway_hide = [
        o for o in bpy.data.objects
        if o.name.startswith(("Roof_", "Ceiling_", "Rafter_", "Bath_Ceiling", "Veranda_Eaves", "Veranda_Tile", "Wall_Front", "Wall_Gable_Front", "Wall_Left", "TV_", "ProjectorScreen_", "Mirror_", "MirrorPanel_", "SpawnPanel_", "RosterPanel_", "WallArt_Botanical_", "Wall_AC_"))
    ]
    for o in cutaway_hide:
        o.hide_render = True
    render_cam("Cam_04_Cutaway", (-6.5, -6.5, 7.2), (0.4, 0.4, 0.8), "blender_04_isometric_cutaway.png", lens=24.0)
    for o in cutaway_hide:
        o.hide_render = False


def main() -> None:
    clear_scene()
    mats = build_materials()

    col_arch = get_or_create_collection("col_Architecture")
    col_f1 = get_or_create_collection("col_Furniture_1F")
    col_f2 = get_or_create_collection("col_Furniture_2F_Loft")
    col_vr = get_or_create_collection("col_VRSetup_Desk")
    col_ter = get_or_create_collection("col_Jeju_Terrace_Props")
    col_vis = get_or_create_collection("col_Jeju_Vista")

    build_architecture(col_arch, mats)
    build_furniture_1f(col_f1, mats)
    tea_tbl = bpy.data.objects.get("Kitchen_Island_Top")
    table_top_z = 0.901
    if tea_tbl and tea_tbl.type == "MESH":
        table_top_z = tea_tbl.location.z + max(v.co.z for v in tea_tbl.data.vertices)

    build_furniture_2f(col_f2, mats)
    build_vr_setup(col_vr, mats)
    build_terrace_and_props(col_ter, mats, table_top_z)
    build_jeju_vista(col_vis, mats)

    export_collections([col_arch, col_f1, col_f2, col_vr, col_ter, col_vis])
    setup_eevee_lighting_and_render(col_arch)

    os.makedirs(os.path.dirname(BLEND_PATH), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print("[build_jeju_world] COMPLETE")


if __name__ == "__main__":
    main()
