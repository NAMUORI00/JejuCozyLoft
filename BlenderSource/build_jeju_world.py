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
from mathutils import Euler, Matrix, Vector

PROJ_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
TEX_DIR = os.path.join(PROJ_ROOT, "Assets", "JejuCozyLoft", "Textures")
PROP_TEX_DIR = os.path.join(TEX_DIR, "Props")
RAW_MODEL_DIR = os.path.join(PROJ_ROOT, "BlenderSource", "RawModels")
MANIFEST_PATH = os.path.join(PROJ_ROOT, "BlenderSource", "cc0_material_manifest.json")
MODEL_DIR = os.path.join(PROJ_ROOT, "Assets", "JejuCozyLoft", "Models")
BLEND_PATH = os.path.join(PROJ_ROOT, "BlenderSource", "JejuCozyLoft.blend")
ARTIFACT_DIR = os.path.join(PROJ_ROOT, "Builds", "Previews")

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
        "Mat_WoodFloor", base_color=(0.38, 0.24, 0.14, 1), roughness=0.46,
        tex_prefix="floor_wood", tint_color=(0.74, 0.60, 0.48, 1.0), uv_scale=0.35
    )
    m["WoodDark"] = make_material(
        "Mat_WoodDark", base_color=(0.20, 0.12, 0.07, 1), roughness=0.52,
        tex_prefix="deck_wood", tint_color=(0.54, 0.38, 0.27, 1.0), uv_scale=0.45
    )
    m["WoodDeck"] = make_material(
        "Mat_WoodDeck", base_color=(0.28, 0.18, 0.11, 1), roughness=0.58,
        tex_prefix="deck_wood", tint_color=(0.68, 0.54, 0.42, 1.0), uv_scale=0.35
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
        "Mat_SheerCurtain", base_color=(0.20, 0.19, 0.22, 1), roughness=0.90, alpha=0.95
    )
    m["BlackStarCurtain"] = make_material(
        "Mat_BlackStarCurtain", base_color=(1, 1, 1, 1), roughness=0.92,
        direct_tex="curtain_black_stars.png"
    )
    m["HomelabScreen"] = make_material(
        "Mat_HomelabScreen", base_color=(1, 1, 1, 1), roughness=0.22,
        direct_tex="homelab_server_monitor.png", emission_color=(0.88, 0.94, 1.0, 1.0), emission_strength=0.72
    )
    m["ConvStoreSign"] = make_material(
        "Mat_ConvStoreSign", base_color=(1, 1, 1, 1), roughness=0.24,
        direct_tex="conv_store_sign.png", emission_color=(0.96, 0.98, 1.0, 1.0), emission_strength=1.15
    )
    m["LocalMartSign"] = make_material(
        "Mat_LocalMartSign", base_color=(1, 1, 1, 1), roughness=0.28,
        direct_tex="local_mart_sign.png", emission_color=(1.0, 0.92, 0.76, 1.0), emission_strength=0.95
    )
    m["IcicleIce"] = make_material(
        "Mat_IcicleIce", base_color=(0.84, 0.93, 1.0, 1), roughness=0.08, alpha=0.76
    )
    m["TurbineBeaconRed"] = make_material(
        "Mat_TurbineBeaconRed", base_color=(1.0, 0.16, 0.12, 1), roughness=0.20,
        emission_color=(1.0, 0.18, 0.12, 1.0), emission_strength=4.5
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
    m["LGGramScreen"] = make_material(
        "Mat_LGGramScreen", base_color=(1, 1, 1, 1), roughness=0.22,
        direct_tex="lg_gram_screen.png", emission_color=(0.88, 0.93, 1.0, 1.0), emission_strength=0.48
    )
    m["LGGramLid"] = make_material(
        "Mat_LGGramLid", base_color=(0.95, 0.96, 0.97, 1), roughness=0.34, metallic=0.14,
        direct_tex="lg_gram_lid.png"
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
    # Cinema Exterior Diorama & Night Fishing Fleet Materials
    m["FishingLampWarm"] = make_material(
        "Mat_FishingLampWarm", base_color=(1.0, 0.92, 0.72, 1), roughness=0.15,
        emission_color=(1.0, 0.88, 0.62, 1.0), emission_strength=3.4
    )
    m["FishingLampCool"] = make_material(
        "Mat_FishingLampCool", base_color=(0.86, 0.96, 1.0, 1), roughness=0.15,
        emission_color=(0.82, 0.95, 1.0, 1.0), emission_strength=3.6
    )
    m["BoatWaterReflect"] = make_material(
        "Mat_BoatWaterReflect", base_color=(1.0, 0.92, 0.76, 1), roughness=0.10,
        emission_color=(1.0, 0.90, 0.72, 1.0), emission_strength=1.4, alpha=0.55
    )
    m["BuckwheatStem"] = make_material(
        "Mat_BuckwheatStem", base_color=(0.56, 0.30, 0.34, 1), roughness=0.82
    )
    m["ConcreteTTP"] = make_material(
        "Mat_ConcreteTTP", base_color=(0.54, 0.54, 0.51, 1), roughness=0.88
    )
    m["OrangeAccent"] = make_material(
        "Mat_OrangeAccent", base_color=(0.92, 0.44, 0.10, 1), roughness=0.45
    )
    m["SolarBlue"] = make_material(
        "Mat_SolarBlue", base_color=(0.07, 0.14, 0.28, 1), roughness=0.14, metallic=0.55
    )
    m["TruckBlue"] = make_material(
        "Mat_TruckBlue", base_color=(0.11, 0.32, 0.68, 1), roughness=0.28, metallic=0.35
    )
    m["ChromeMirror"] = make_material(
        "Mat_ChromeMirror", base_color=(0.88, 0.90, 0.93, 1), roughness=0.06, metallic=0.95
    )
    m["OnggiClay"] = make_material(
        "Mat_OnggiClay", base_color=(0.30, 0.17, 0.11, 1), roughness=0.26, metallic=0.05
    )
    m["RoofStraw"] = make_material(
        "Mat_RoofStraw", base_color=(0.68, 0.58, 0.38, 1), roughness=0.92
    )
    # Modern Korean Designer Architectural Furniture Finishes (distinct from honey-oak WoodFloor!)
    m["CabinetCashmere"] = make_material(
        "Mat_CabinetCashmere", base_color=(0.92, 0.90, 0.87, 1), roughness=0.42,
        direct_tex="furn_cashmere_matte.png"
    )
    m["WalnutVeneer"] = make_material(
        "Mat_WalnutVeneer", base_color=(0.30, 0.22, 0.16, 1), roughness=0.44,
        direct_tex="furn_smoked_walnut.png"
    )
    m["CabinetSage"] = make_material(
        "Mat_CabinetSage", base_color=(0.60, 0.64, 0.58, 1), roughness=0.46,
        direct_tex="furn_sage_matte.png"
    )
    m["TerrazzoStone"] = make_material(
        "Mat_TerrazzoStone", base_color=(0.93, 0.92, 0.89, 1), roughness=0.30,
        direct_tex="furn_terrazzo_top.png"
    )
    # AAA ArchViz upgrade materials (photographic alpha reeds/tree leaves, deep-lit store interiors, LED mirror halo, clearcoat car paints)
    m["ReedPlumeAlpha"] = make_material(
        "Mat_ReedPlumeAlpha", base_color=(1, 1, 1, 1), roughness=0.72,
        direct_tex="jeju_reed_plume_alpha.png", alpha=1.0
    )
    _enable_alpha_cutout(m["ReedPlumeAlpha"])
    m["TreeLeafCanopy"] = make_material(
        "Mat_TreeLeafCanopy", base_color=(1, 1, 1, 1), roughness=0.62,
        direct_tex="jeju_tree_leaves_alpha.png", alpha=1.0
    )
    _enable_alpha_cutout(m["TreeLeafCanopy"])
    m["RoadLampWhite"] = make_material(
        "Mat_RoadLampWhite", base_color=(0.94, 0.98, 1.0, 1), roughness=0.18,
        emission_color=(0.92, 0.97, 1.0, 1), emission_strength=4.8
    )
    m["ConvStoreInterior"] = make_material(
        "Mat_ConvStoreInterior", base_color=(1, 1, 1, 1), roughness=0.40,
        direct_tex="conv_store_interior.png", emission_color=(1.0, 1.0, 1.0, 1.0), emission_strength=1.6
    )
    m["MirrorHaloLED"] = make_material(
        "Mat_MirrorHaloLED", base_color=(1.0, 0.84, 0.62, 1), roughness=0.30,
        emission_color=(1.0, 0.74, 0.46, 1.0), emission_strength=3.2
    )
    m["CarPaintWhite"] = make_material(
        "Mat_CarPaintWhite", base_color=(0.90, 0.90, 0.88, 1), roughness=0.08, metallic=0.45
    )
    m["CarPaintSage"] = make_material(
        "Mat_CarPaintSage", base_color=(0.55, 0.63, 0.55, 1), roughness=0.10, metallic=0.48
    )
    m["CarPaintGraphite"] = make_material(
        "Mat_CarPaintGraphite", base_color=(0.15, 0.16, 0.18, 1), roughness=0.08, metallic=0.68
    )
    for ck in ("CarPaintWhite", "CarPaintSage", "CarPaintGraphite"):
        _enable_clearcoat(m[ck])
    return m


def _principled(mat):
    if mat is None or not mat.use_nodes or mat.node_tree is None:
        return None
    return next((n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)


def _enable_alpha_cutout(mat) -> None:
    """Wire the diffuse image alpha into the BSDF alpha so crossed foliage cards render as clean cutouts in EEVEE."""
    bsdf = _principled(mat)
    if bsdf is None:
        return
    img = next((n for n in mat.node_tree.nodes if n.type == "TEX_IMAGE" and n.image is not None), None)
    if img is None:
        return
    mat.node_tree.links.new(img.outputs["Alpha"], bsdf.inputs["Alpha"])
    for attr, val in (("blend_method", "CLIP"), ("surface_render_method", "DITHERED")):
        try:
            setattr(mat, attr, val)
        except (AttributeError, TypeError, ValueError):
            pass
    try:
        mat.use_backface_culling = False
    except AttributeError:
        pass


def _enable_clearcoat(mat) -> None:
    """Glossy automotive clearcoat layer on top of the metallic base paint (Principled v2 'Coat' inputs)."""
    bsdf = _principled(mat)
    if bsdf is None:
        return
    for sock_name, val in (("Coat Weight", 1.0), ("Coat Roughness", 0.03), ("Coat IOR", 1.5)):
        if sock_name in bsdf.inputs:
            bsdf.inputs[sock_name].default_value = val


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

    # Strip sparse confetti leaf cards from island_tree_01 / island_tree_02 BEFORE decimation so 100% of the
    # triangle budget preserves the photogrammetry trunk & sculpted branches (replaced by lush Jeju_DeciduousTree_Leaves!)
    if model_id in ("island_tree_01", "island_tree_02") and len(obj.material_slots) >= 2:
        leaf_slots = set()
        for s_idx, slot in enumerate(obj.material_slots):
            s_mat = slot.material
            if s_mat is None:
                continue
            has_alpha = False
            if s_mat.use_nodes and s_mat.node_tree:
                bsdf_s = next((n for n in s_mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
                if bsdf_s and _find_upstream_image(bsdf_s.inputs["Alpha"]) is not None:
                    has_alpha = True
            sname = s_mat.name.lower()
            if has_alpha or s_mat.blend_method == "CLIP" or any(k in sname for k in ("leaf", "leaves", "foliage", "canopy")):
                leaf_slots.add(s_idx)
        if not leaf_slots and len(obj.material_slots) >= 3:
            leaf_slots.add(1)
        if leaf_slots:
            bm_strip = bmesh.new()
            bm_strip.from_mesh(obj.data)
            drop_f = [f for f in bm_strip.faces if f.material_index in leaf_slots]
            if drop_f and len(drop_f) < len(bm_strip.faces):
                bmesh.ops.delete(bm_strip, geom=drop_f, context="FACES")
                orph_v = [v for v in bm_strip.verts if not v.link_faces]
                if orph_v:
                    bmesh.ops.delete(bm_strip, geom=orph_v, context="VERTS")
                orig_mats = [sl.material for sl in obj.material_slots]
                keep_slots = [i for i in range(len(orig_mats)) if i not in leaf_slots]
                remap = {old_i: new_i for new_i, old_i in enumerate(keep_slots)}
                for f in bm_strip.faces:
                    if f.material_index in remap:
                        f.material_index = remap[f.material_index]
                bm_strip.to_mesh(obj.data)
                obj.data.materials.clear()
                for ki in keep_slots:
                    obj.data.materials.append(orig_mats[ki])
                obj.data.update()
            bm_strip.free()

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


def create_pleated_curtain(name: str, col, center, width_x: float, height_z: float, mat, folds: int = 12, rot_z_deg: float = 0.0):
    """Sinusoidal pleated curtain panel with crisp upright UV mapping & optional Z rotation."""
    bm = bmesh.new()
    nx, nz = folds * 4, 10
    grid = []
    rz = Euler((0.0, 0.0, math.radians(rot_z_deg)), "XYZ").to_matrix()
    for iz in range(nz):
        tz = iz / float(nz - 1)
        z = (tz - 0.5) * height_z
        row = []
        for ix in range(nx):
            tx = ix / float(nx - 1)
            x = (tx - 0.5) * width_x
            # Folds deepen gently toward bottom
            amp = 0.030 + 0.014 * (1.0 - tz)
            y = amp * math.sin(tx * folds * math.pi * 2.0)
            p_loc = rz @ Vector((x, y, z))
            row.append(bm.verts.new((p_loc.x, p_loc.y, p_loc.z)))
        grid.append(row)
    uv_layer = bm.loops.layers.uv.new("UVMap")
    for iz in range(nz - 1):
        v0 = (iz / float(nz - 1)) * height_z * 0.72
        v1 = ((iz + 1) / float(nz - 1)) * height_z * 0.72
        for ix in range(nx - 1):
            u0 = (ix / float(nx - 1)) * width_x * 0.72
            u1 = ((ix + 1) / float(nx - 1)) * width_x * 0.72
            f = bm.faces.new((grid[iz][ix], grid[iz][ix + 1], grid[iz + 1][ix + 1], grid[iz + 1][ix]))
            for lp, uvc in zip(f.loops, [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]):
                lp[uv_layer].uv = uvc
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = center
    obj.data.materials.append(mat)
    link_to_collection(obj, col)
    for p in obj.data.polygons:
        p.use_smooth = True
    ensure_lightmap_uv(obj)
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
    # 2F Loft Perimeter Baseboards + 1F Wall-to-Ceiling Ledger Crown Trim + Veranda Roof-to-Wall Flashing Joinery!
    create_box("Loft_Baseboard_Back", col, (1.315, 2.78, 2.29), (4.10, 0.028, 0.08), mats["WoodDark"], bevel=0.004)
    create_box("Loft_Baseboard_East", col, (3.38, 1.77, 2.29), (0.028, 2.02, 0.08), mats["WoodDark"], bevel=0.004)
    create_box("Wall_Crown_Front", col, (-0.65, -2.78, 3.80), (8.06, 0.06, 0.08), mats["WoodDark"], bevel=0.005)
    create_box("Wall_Crown_Back", col, (-0.65, 2.78, 3.80), (8.06, 0.06, 0.08), mats["WoodDark"], bevel=0.005)
    create_box("Veranda_Roof_Flashing", col, (0.95, 2.945, 2.48), (5.04, 0.07, 0.10), mats["MetalDark"], bevel=0.005)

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

    # Chamfered interior structural corner columns & recessed east pilaster (semi-recessed into walls -> ZERO desk/fridge/furniture mesh collisions!)
    col_positions = [(-4.71, -2.81), (-4.71, 2.81), (3.41, -2.81), (3.41, 0.0), (3.41, 2.81)]
    for x, y in col_positions:
        create_box(f"Col_Plinth_{x:.1f}_{y:.1f}", col, (x, y, 0.05), (0.14, 0.14, 0.10), mats["JejuBasalt"], bevel=0.01)
        create_box(f"Col_Wood_{x:.1f}_{y:.1f}", col, (x, y, 1.96), (0.12, 0.12, 3.74), mats["WoodDark"], bevel=0.01)
    create_box("Beam_Top_Left", col, (-4.69, 0.0, 3.82), (0.14, 5.72, 0.17), mats["WoodDark"], bevel=0.008)
    create_box("Beam_Top_Right", col, (3.39, 0.0, 3.82), (0.14, 5.72, 0.17), mats["WoodDark"], bevel=0.008)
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

    # Modern Korean Recessed Curtain Pelmet Box (커튼박스) & Ceiling Track over Terrace Cafe Doors (clears 2F soffit cleanly!)
    create_box("Curtain_PelmetFront", col, (0.76, 2.525, 2.08), (3.08, 0.018, 0.10), mats["WoodDark"], bevel=0.003)
    create_box("Curtain_PelmetRetL", col, (-0.775, 2.597, 2.08), (0.012, 0.125, 0.10), mats["WoodDark"])
    create_box("Curtain_PelmetRetR", col, (2.30, 2.66, 2.08), (0.012, 0.26, 0.10), mats["WoodDark"])
    create_box("Curtain_CeilingTrack", col, (0.70, 2.62, 2.115), (3.12, 0.028, 0.020), mats["MetalDark"])
    create_pleated_curtain("Curtain_Left", col, (-0.56, 2.62, 1.09), 0.42, 2.00, mats["SheerCurtain"], folds=8)
    create_pleated_curtain("Curtain_Right", col, (1.96, 2.62, 1.09), 0.42, 2.00, mats["SheerCurtain"], folds=8)

    # 2F Attic Loft Mezzanine (Flush Z=2.25 Deck + Shadow-Gap Fascia Reveal + Recessed Under-Loft Cove LED & Architectural Downlights!)
    create_box("Loft_Floor_Slab", col, (1.315, 1.765, 2.19), (4.13, 2.03, 0.12), mats["WoodFloor"], uv_scale=0.35)
    create_box("Loft_Front_Fascia", col, (1.315, 0.75, 2.155), (4.16, 0.095, 0.19), mats["CabinetCashmere"], bevel=0.008)
    create_box("Loft_Left_Beam", col, (-0.75, 1.765, 2.155), (0.095, 2.06, 0.19), mats["CabinetCashmere"], bevel=0.008)
    create_box("Loft_Front_ShadowGap", col, (1.315, 0.75, 2.058), (4.17, 0.098, 0.012), mats["MetalDark"])
    create_box("Loft_Left_ShadowGap", col, (-0.75, 1.765, 2.058), (0.098, 2.07, 0.012), mats["MetalDark"])
    create_box("Loft_Back_Post", col, (-0.84, 2.72, 1.12), (0.12, 0.12, 2.24), mats["WoodDark"], bevel=0.008)
    create_box("Loft_Front_Plinth", col, (-0.75, 0.76, 0.05), (0.17, 0.17, 0.10), mats["JejuBasalt"], bevel=0.01)
    create_box("Loft_Front_Post", col, (-0.75, 0.76, 1.10), (0.13, 0.13, 2.18), mats["WoodDark"], bevel=0.008)
    # Structural matte-black steel post-cap saddle collars locking vertical loft columns seamlessly into 2F slab!
    create_box("Loft_FrontPost_Cap", col, (-0.75, 0.76, 2.125), (0.155, 0.155, 0.045), mats["SteelAnthracite"], bevel=0.004)
    create_box("Loft_BackPost_Cap", col, (-0.84, 2.72, 2.125), (0.145, 0.145, 0.045), mats["SteelAnthracite"], bevel=0.004)
    # Sleek matte-black steel gusset angle brackets (replacing chunky rustic timber knee braces)
    create_box("Loft_SteelBracket_Y", col, (-0.75, 0.90, 2.00), (0.055, 0.24, 0.018), mats["SteelAnthracite"], rot_deg=(45, 0, 0), bevel=0.003)
    create_box("Loft_SteelBracket_X", col, (-0.61, 0.76, 2.00), (0.24, 0.055, 0.018), mats["SteelAnthracite"], rot_deg=(0, -45, 0), bevel=0.003)
    # Recessed Under-Loft Cove LED Channels + Architectural Recessed Downlights + Smoke Detector
    create_box("Loft_CoveChannel_F", col, (1.315, 0.81, 2.124), (3.92, 0.024, 0.016), mats["MetalDark"])
    create_box("Loft_CoveLED_F", col, (1.315, 0.81, 2.118), (3.90, 0.012, 0.008), mats["HanjiGlow"])
    create_box("Loft_CoveLED_L", col, (-0.69, 1.78, 2.118), (0.012, 1.96, 0.008), mats["HanjiGlow"])
    for dl_i, (dlx, dly) in enumerate([(0.35, 1.72), (1.65, 1.72), (2.35, 1.72)]):
        create_cylinder(f"Loft_DownlightTrim_{dl_i}", col, (dlx, dly, 2.127), 0.072, 0.006, mats["CeramicWhite"], segs=16)
        create_cylinder(f"Loft_DownlightBaffle_{dl_i}", col, (dlx, dly, 2.122), 0.058, 0.005, mats["MetalDark"], segs=16)
        create_cylinder(f"Loft_DownlightGlow_{dl_i}", col, (dlx, dly, 2.118), 0.042, 0.004, mats["HanjiGlow"], segs=14)
    create_cylinder("Loft_SmokeDetector_1F", col, (1.0, 1.25, 2.116), 0.050, 0.022, mats["CeramicWhite"], segs=16)

    # Modern Korean Architectural Loft Tempered-Glass Safety Guard (1.03m tall: Steel Base Shoe + Clear Tempered Glass + Oak Top Cap!)
    create_box("Loft_GuardShoe_F", col, (0.85, 0.785, 2.29), (3.24, 0.045, 0.080), mats["SteelAnthracite"], bevel=0.003)
    create_box("Loft_GuardShoe_S", col, (-0.725, 1.77, 2.29), (0.045, 2.02, 0.080), mats["SteelAnthracite"], bevel=0.003)
    for gx_p in (-0.21, 0.85, 1.91):
        create_box(f"Loft_GuardGlass_F_{gx_p:+.2f}", col, (gx_p, 0.785, 2.78), (1.04, 0.012, 0.90), mats["GlassClear"])
    for gy_p in (1.295, 2.285):
        create_box(f"Loft_GuardGlass_S_{gy_p:+.2f}", col, (-0.725, gy_p, 2.78), (0.012, 0.98, 0.90), mats["GlassClear"])
    for gp_x in (0.32, 1.38):
        create_box(f"Loft_GuardMull_F_{gp_x:.2f}", col, (gp_x, 0.785, 2.765), (0.024, 0.036, 0.96), mats["SteelAnthracite"])
    create_box("Loft_GuardMull_S", col, (-0.725, 1.79, 2.765), (0.036, 0.024, 0.96), mats["SteelAnthracite"])
    create_box("Loft_GuardCap_F", col, (0.85, 0.785, 3.255), (3.26, 0.060, 0.045), mats["WoodFloor"], bevel=0.006)
    create_box("Loft_GuardCap_S", col, (-0.725, 1.77, 3.255), (0.060, 2.04, 0.045), mats["WoodFloor"], bevel=0.006)
    create_box("Loft_GuardCornerPost", col, (-0.75, 0.76, 2.765), (0.052, 0.052, 1.03), mats["SteelAnthracite"], bevel=0.004)
    create_box("Loft_GuardNewel", col, (2.45, 0.76, 2.765), (0.072, 0.072, 1.03), mats["WoodFloor"], bevel=0.005)
    # Crisp Oak Window Stool, Apron & Roller Blind Box around Pierced Loft Sky Window (Loft_BackWin_*)
    create_box("Loft_WinStool", col, (0.80, 2.735, 2.80), (1.44, 0.11, 0.025), mats["WoodFloor"], bevel=0.004)
    create_box("Loft_WinApron", col, (0.80, 2.784, 2.765), (1.30, 0.018, 0.045), mats["WoodFloor"])
    create_box("Loft_WinBlindBox", col, (0.80, 2.745, 3.555), (1.36, 0.075, 0.070), mats["CeramicWhite"], bevel=0.004)
    # Loft Back & East Baseboards
    create_box("Baseboard_LoftBack", col, (1.315, 2.784, 2.285), (4.10, 0.012, 0.070), mats["WoodDark"])
    create_box("Baseboard_LoftEast", col, (3.384, 1.765, 2.285), (0.012, 2.03, 0.070), mats["WoodDark"])

    # Modern Korean Residential Staircase (White Plaster Risers + Oak Overhanging Tread Caps + Non-Slip Nosing + Under-Nosing Step LED + Steel Stringer & Balusters + Wall Handrail!)
    num_steps = 11
    y0, y1, z1 = -1.45, 0.75, 2.25
    step_dy = (y1 - y0) / num_steps
    step_dz = z1 / num_steps
    for i in range(num_steps):
        yf = y0 + i * step_dy
        top = (i + 1) * step_dz
        create_box(f"Stair_Tread_{i:02d}", col, (2.92, yf + 0.10, top - 0.117), (0.86, step_dy + 0.02, step_dz - 0.028), mats["PlasterWall"])
        create_box(f"Stair_OakCap_{i:02d}", col, (2.92, yf + 0.08, top - 0.015), (0.88, step_dy + 0.042, 0.030), mats["WoodFloor"], bevel=0.005)
        create_box(f"Stair_NonSlip_{i:02d}", col, (2.92, yf - 0.020, top + 0.002), (0.82, 0.024, 0.004), mats["ObsidianBlack"])
        create_box(f"Stair_StepLED_{i:02d}", col, (2.92, yf - 0.018, top - 0.036), (0.78, 0.006, 0.006), mats["HanjiGlow"])
        # Slim steel flat-bar balusters (2 per step, spacing <= 10cm!)
        for bx_off, bh_off in ((0.05, 0.92), (0.15, 1.02)):
            create_box(f"Stair_Baluster_{i:02d}_{bx_off:.2f}", col, (2.468, yf + bx_off, top + bh_off * 0.5), (0.012, 0.028, bh_off), mats["SteelAnthracite"])
    stair_len = math.hypot(y1 - y0, z1)
    stair_ang = math.degrees(math.atan2(z1, y1 - y0))
    create_box("Stair_SteelStringer", col, (2.452, (y0 + y1) * 0.5, z1 * 0.5), (0.018, stair_len + 0.14, 0.20), mats["SteelAnthracite"], rot_deg=(stair_ang, 0, 0), bevel=0.003)
    create_box("Stair_Handrail", col, (2.468, -0.45, 2.127), (0.050, 2.92, 0.055), mats["WoodFloor"], rot_deg=(stair_ang, 0, 0), bevel=0.006)
    create_box("Stair_HandrailTopRun", col, (2.468, 0.655, 3.15), (0.050, 0.21, 0.055), mats["WoodFloor"], bevel=0.005)
    create_box("Stair_BottomNewel", col, (2.468, -1.47, 0.56), (0.070, 0.070, 1.12), mats["WoodFloor"], bevel=0.005)
    # East Wall-Mounted Ergonomic Round Oak Handrail + 4 Matte Steel Brackets (clears Bath_Switch_Plate cleanly!)
    create_tube_polyline(
        "Stair_WallHandrail", col,
        [Vector((3.39, -1.25, 1.27)), Vector((3.324, -1.25, 1.27)), Vector((3.324, 0.55, 3.11)), Vector((3.324, 0.95, 3.11)), Vector((3.39, 0.95, 3.11))],
        0.020, mats["WoodFloor"], segs=12,
    )
    for bi, (by_b, bz_b) in enumerate([(-0.95, 1.576), (-0.35, 2.190), (0.25, 2.803), (0.80, 3.11)]):
        create_cylinder(f"Stair_WallBrkRos_{bi}", col, (3.385, by_b, bz_b - 0.065), 0.026, 0.010, mats["SteelAnthracite"], segs=12, rot_deg=(0, 90, 0))
        create_tube_polyline(
            f"Stair_WallBrkArm_{bi}", col,
            [Vector((3.385, by_b, bz_b - 0.065)), Vector((3.345, by_b, bz_b - 0.065)), Vector((3.324, by_b, bz_b - 0.022))],
            0.006, mats["SteelAnthracite"], segs=6,
        )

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

    # Slim Oak Slat Divider tucked cleanly at Y = 1.315 between WashTower (Y<=1.29) & PC Desk (Y>=1.40) -> ZERO desk/monitor collision!
    for idx, sx in enumerate((-3.52, -3.41, -3.30, -3.19, -3.08, -2.97)):
        create_box(f"Kitchen_WoodSlatDivider_{idx}", col, (sx + wx_shift, 1.315, 1.25), (0.036, 0.036, 2.50), mats["WoodDark"], bevel=0.004)

    # Modern Korean Designer Kitchen Island (Matte Sage-Greige Base + Smoked Walnut Slats + Cream Terrazzo Top + Real CC0 Modern Bar Stools!)
    ix, iy = -2.62, -0.22
    create_box("Kitchen_Island_Base", col, (ix - 0.06, iy, 0.43), (0.58, 1.38, 0.86), mats["CabinetSage"], bevel=0.008)
    for slat_i in range(9):
        sy_s = iy - 0.58 + slat_i * 0.145
        create_box(f"Kitchen_Island_Slat_{slat_i}", col, (ix + 0.235, sy_s, 0.43), (0.016, 0.045, 0.78), mats["WalnutVeneer"], bevel=0.003)
    create_box("Kitchen_Island_Top", col, (ix + 0.02, iy, 0.88), (0.78, 1.48, 0.042), mats["TerrazzoStone"], bevel=0.008)
    create_cylinder("Kitchen_Island_Tray", col, (ix - 0.04, iy + 0.16, 0.912), 0.13, 0.022, mats["WalnutVeneer"], segs=22)
    create_cylinder("Kitchen_Island_Cup", col, (ix - 0.08, iy + 0.14, 0.955), 0.034, 0.075, mats["CeramicWhite"], segs=16)
    for p_i, py_p in enumerate((iy - 0.34, iy + 0.34)):
        create_cylinder(f"Kitchen_Island_Cord_{p_i}", col, (ix, py_p, 3.05), 0.004, 2.15, mats["MetalDark"], segs=8)
        create_cylinder(f"Kitchen_Island_Shade_{p_i}", col, (ix, py_p, 1.94), 0.075, 0.11, mats["MetalBrass"], segs=18, radius2=0.032)
        create_sphere(f"Kitchen_Island_Bulb_{p_i}", col, (ix, py_p, 1.90), (0.032, 0.032, 0.032), mats["HanjiGlow"], subdiv=1)
    for st_tag, sty in [("A", iy - 0.36), ("B", iy + 0.36)]:
        sx_s = ix + 0.50
        st_imp = import_cc0_prop("bar_chair_round_01", col, f"Kitchen_Island_Stool_{st_tag}", (sx_s, sty, 0.0), target_height=0.68, rot_deg=(0, 0, -90), max_tris=3200, reuse_mesh=(st_tag == "B"))
        if st_imp is None:
            create_sculpted_cushion(f"Kitchen_Island_Stool_{st_tag}", col, (sx_s, sty, 0.63), (0.34, 0.34, 0.065), mats["CushionCream"], pinch=0.06)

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

    # Modern Smoked-Walnut & Cream Terrazzo Designer TV Media Console (distinct from oak floor!)
    create_box("MediaConsole_Body", col, (0.72, -2.48, 0.26), (2.16, 0.44, 0.36), mats["WalnutVeneer"], bevel=0.008)
    create_box("MediaConsole_Top", col, (0.72, -2.48, 0.45), (2.20, 0.46, 0.03), mats["TerrazzoStone"], bevel=0.005)
    for lx in (-0.28, 0.72, 1.72):
        create_cylinder(f"MediaConsole_Foot_{lx:.2f}", col, (lx, -2.48, 0.04), 0.024, 0.08, mats["MetalDark"], segs=10)
    for sx in range(10):
        bx = -0.22 + sx * 0.21
        create_box(f"MediaConsole_Slat_{sx}", col, (bx, -2.255, 0.26), (0.032, 0.014, 0.30), mats["SteelAnthracite"])
    import_cc0_prop("cassette_player", col, "CC0_CassettePlayer", (0.05, -2.44, 0.465), target_height=0.12, rot_deg=(90, 0, 12), max_tris=2200)
    import_cc0_prop("potted_plant_02", col, "CC0_Console_Plant", (1.54, -2.44, 0.465), target_height=0.28, max_tris=2800, is_foliage=True)

    # Sleek Modern Luxury Floating Wall Mirror (Z = 0.28..1.98, clear of the floor so it never reads as a door!)
    #   recessed matte-black standoff backing 0.025m off the plaster wall + ultra-slim 16mm brushed-brass bevel trim
    #   + warm perimeter LED backlight halo tucked behind the glass edges washing the plaster wall with soft light.
    mir_x, mir_z0, mir_z1, mir_w = -0.99, 0.28, 1.98, 0.86
    mir_h = mir_z1 - mir_z0
    mir_zc = (mir_z0 + mir_z1) * 0.5
    wall_y = -2.79
    trim = 0.016
    create_box("Mirror_Backing_Standoff", col, (mir_x, wall_y + 0.0125, mir_zc), (mir_w - 0.12, 0.025, mir_h - 0.12), mats["ObsidianBlack"], bevel=0.004)
    create_box("Mirror_Surface_Placeholder", col, (mir_x, wall_y + 0.031, mir_zc), (mir_w - 2 * trim, 0.012, mir_h - 2 * trim), mats["MirrorGlass"])
    create_box("Mirror_Trim_Top", col, (mir_x, wall_y + 0.032, mir_z1 - trim * 0.5), (mir_w, 0.018, trim), mats["MetalBrass"], bevel=0.003)
    create_box("Mirror_Trim_Bottom", col, (mir_x, wall_y + 0.032, mir_z0 + trim * 0.5), (mir_w, 0.018, trim), mats["MetalBrass"], bevel=0.003)
    for side_tag, sx_m in (("L", -1.0), ("R", 1.0)):
        create_box(f"Mirror_Trim_{side_tag}", col, (mir_x + sx_m * (mir_w * 0.5 - trim * 0.5), wall_y + 0.032, mir_zc), (trim, 0.018, mir_h - 2 * trim), mats["MetalBrass"], bevel=0.003)
    # Hidden LED halo strips in the 25mm shadow gap (inset 35mm from the glass edge) -> soft warm glow bleeding onto the wall
    led_in = 0.035
    led_y = wall_y + 0.016
    create_box("Mirror_HaloLED_Top", col, (mir_x, led_y, mir_z1 - led_in), (mir_w - 2 * led_in, 0.010, 0.012), mats["MirrorHaloLED"])
    create_box("Mirror_HaloLED_Bottom", col, (mir_x, led_y, mir_z0 + led_in), (mir_w - 2 * led_in, 0.010, 0.012), mats["MirrorHaloLED"])
    for side_tag, sx_m in (("L", -1.0), ("R", 1.0)):
        create_box(f"Mirror_HaloLED_{side_tag}", col, (mir_x + sx_m * (mir_w * 0.5 - led_in), led_y, mir_zc), (0.012, 0.010, mir_h - 2 * led_in), mats["MirrorHaloLED"])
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
    # Modern Korean Matte Cashmere-Cream Built-In Under-Stair Drawers, Bookcase & Under-Loft Wardrobe (crisp architectural contrast against honey-oak floor!)
    create_box("UnderStair_Cabinet", col, (2.92, 0.34, 0.57), (0.86, 0.76, 1.14), mats["CabinetCashmere"], bevel=0.008)
    for dz in (0.22, 0.57, 0.92):
        create_box(f"UnderStair_DrawerFace_{dz:.2f}", col, (2.48, 0.34, dz), (0.025, 0.66, 0.25), mats["CabinetCashmere"], bevel=0.005)
        create_box(f"UnderStair_DrawerPull_{dz:.2f}", col, (2.462, 0.34, dz + 0.07), (0.012, 0.14, 0.014), mats["MetalBrass"], bevel=0.003)

    create_box("UnderStair_Bookcase", col, (2.92, -0.34, 0.34), (0.84, 0.56, 0.68), mats["CabinetCashmere"], bevel=0.006)
    for sz in (0.22, 0.46):
        create_box(f"UnderStair_BookShelf_{sz:.2f}", col, (2.88, -0.34, sz), (0.80, 0.50, 0.025), mats["WalnutVeneer"])

    # Slimmed Built-In Matte Cashmere Wardrobe with Champagne-Brass Handles tucked flush against East wall!
    create_box("UnderLoft_Wardrobe", col, (3.04, 1.72, 1.04), (0.60, 1.44, 2.04), mats["CabinetCashmere"], bevel=0.008)
    for wy in (1.36, 2.08):
        create_box(f"UnderLoft_Wardrobe_Door_{wy:.2f}", col, (2.73, wy, 1.04), (0.025, 0.68, 1.96), mats["CabinetCashmere"], bevel=0.005)
        create_box(f"UnderLoft_Wardrobe_Handle_{wy:.2f}", col, (2.71, wy + (0.26 if wy < 1.7 else -0.26), 1.05), (0.016, 0.018, 0.32), mats["MetalBrass"], bevel=0.004)

    # 2F Modern Korean Lived-In Bunk-Bed Loft Mezzanine (Slatted Oak Temba-Board Headboard + Layered Quilted Bedding + Draped Throw + Floating Bedside Shelf!)
    create_box("Loft_Bed_Platform", col, (0.95, 2.02, 2.31), (1.96, 1.36, 0.12), mats["WoodDark"], bevel=0.01)
    create_sculpted_cushion("Loft_Futon_Mattress", col, (0.95, 2.02, 2.45), (1.86, 1.26, 0.16), mats["CushionCream"], pinch=0.05)
    # Layered Quilted Duvet + Turned-Back Cuff + Natural Draped Knit Throw over Foot of Bed
    duvet = create_sculpted_cushion("Loft_Blanket", col, (0.68, 2.02, 2.555), (1.36, 1.30, 0.072), mats["CushionCream"], pinch=0.09)
    for v in duvet.data.vertices:
        if v.co.z > 0.0:
            v.co.z += 0.0055 * abs(math.sin(v.co.y * 22.0))
    duvet.data.update()
    create_sculpted_cushion("Loft_Duvet_Cuff", col, (1.30, 2.02, 2.60), (0.18, 1.30, 0.052), mats["CushionA"], rot_deg=(0, 8, 0), pinch=0.04)
    # Draped sage/oat throw blanket over foot of bed (smooth curved mesh)
    bm_th = bmesh.new()
    th_u, th_v = 12, 18
    th_grid = []
    for iu in range(th_u):
        u = iu / float(th_u - 1)
        if u < 0.65:
            t_f = u / 0.65
            px = 0.44 - t_f * 0.40
            pz = 2.602 - 0.012 * (t_f * t_f)
        else:
            t_d = (u - 0.65) / 0.35
            ang = t_d * (math.pi * 0.5)
            px = 0.04 - 0.048 * math.sin(ang)
            pz = 2.590 - 0.175 * (1.0 - math.cos(ang))
        row_v = []
        for iv in range(th_v):
            v = iv / float(th_v - 1)
            py = 1.42 + v * 1.20
            rip = 0.008 * math.sin(v * 18.0 + u * 4.0)
            row_v.append(bm_th.verts.new((px, py, pz + rip)))
        th_grid.append(row_v)
    for iu in range(th_u - 1):
        for iv in range(th_v - 1):
            bm_th.faces.new((th_grid[iu][iv], th_grid[iu + 1][iv], th_grid[iu + 1][iv + 1], th_grid[iu][iv + 1]))
    th_mesh = bpy.data.meshes.new("Loft_KnitThrow")
    bm_th.to_mesh(th_mesh)
    bm_th.free()
    th_obj = bpy.data.objects.new("Loft_KnitThrow", th_mesh)
    th_obj.data.materials.append(mats["CushionB"])
    link_to_collection(th_obj, col)
    sol_th = th_obj.modifiers.new("Solidify", "SOLIDIFY")
    sol_th.thickness = 0.012
    bpy.context.view_layer.objects.active = th_obj
    bpy.ops.object.modifier_apply(modifier="Solidify")
    for p in th_obj.data.polygons:
        p.use_smooth = True
    add_uvs(th_obj)

    # 3 Plump Layered Pillows
    create_sculpted_cushion("Loft_Pillow_A", col, (1.64, 1.72, 2.60), (0.34, 0.54, 0.14), mats["CushionCream"], rot_deg=(0, -18, 5))
    create_sculpted_cushion("Loft_Pillow_B", col, (1.66, 2.30, 2.60), (0.34, 0.54, 0.14), mats["CushionCream"], rot_deg=(0, -18, -6))
    import_cc0_prop("throw_pillows_01", col, "CC0_Loft_ThrowPillow", (1.46, 2.04, 2.58), target_width=0.38, rot_deg=(0, -42, 14), max_tris=2200)

    # Minimalist 2F Loft Sleeping Sanctuary: Bed Mattress + Warm Mood Lamp + FULL-LOFT PERIMETER Black Starry Blackout Curtains!
    # (Curtains wrap cleanly around the ENTIRE 2F loft edge X=-0.72..2.44, Y=0.80..2.74, while keeping the 2F ocean window completely separate!)
    # Slim Matte-Black Perimeter Curtain Track Frame along the entire open edge of the 2F Loft (Z=2.25..3.74)
    for bx_p, by_p in [(-0.72, 0.80), (-0.72, 2.74), (2.44, 0.80)]:
        create_cylinder(f"Loft_CurtainPost_{bx_p:.2f}_{by_p:.2f}", col, (bx_p, by_p, 2.995), 0.016, 1.49, mats["ObsidianBlack"], segs=14)
    create_cylinder("Loft_CurtainRail_Front", col, (0.86, 0.80, 3.74), 0.014, 3.18, mats["ObsidianBlack"], segs=12, rot_deg=(0, 90, 0))
    create_cylinder("Loft_CurtainRail_West", col, (-0.72, 1.77, 3.74), 0.014, 1.96, mats["ObsidianBlack"], segs=12, rot_deg=(90, 0, 0))
    create_cylinder("Loft_CurtainRail_EastReturn", col, (2.44, 1.12, 3.74), 0.014, 0.66, mats["ObsidianBlack"], segs=12, rot_deg=(90, 0, 0))

    # Full-Loft Wraparound Pleated Matte-Black Star-Patterned Blackout Curtains (복층 전체를 감싸는 별 패턴 까만 암막커튼 — 창문은 별도!)
    create_pleated_curtain("Loft_StarCurtain_WestFull", col, (-0.70, 1.77, 3.00), 1.90, 1.48, mats["BlackStarCurtain"], folds=14, rot_z_deg=90.0)
    create_pleated_curtain("Loft_StarCurtain_FrontL", col, (-0.18, 0.82, 3.00), 1.06, 1.48, mats["BlackStarCurtain"], folds=9, rot_z_deg=0.0)
    create_pleated_curtain("Loft_StarCurtain_FrontR", col, (1.84, 0.82, 3.00), 1.18, 1.48, mats["BlackStarCurtain"], folds=10, rot_z_deg=0.0)
    create_pleated_curtain("Loft_StarCurtain_EastReturn", col, (2.42, 1.12, 3.00), 0.60, 1.48, mats["BlackStarCurtain"], folds=5, rot_z_deg=90.0)

    # Minimalist Warm Frosted-Glass Bedside Mood Lamp resting cleanly on the 2F floor beside the mattress (exact Unity anchor name: Loft_Bedside_Lamp!)
    create_cylinder("Loft_MoodLamp_Base", col, (2.22, 2.48, 2.268), 0.088, 0.036, mats["WalnutVeneer"], segs=22)
    create_cylinder("Loft_MoodLamp_Ring", col, (2.22, 2.48, 2.288), 0.072, 0.008, mats["MetalBrass"], segs=20)
    create_sphere("Loft_Bedside_Lamp", col, (2.22, 2.48, 2.382), (0.108, 0.108, 0.102), mats["HanjiGlow"], subdiv=3, smooth=True)
    create_cylinder("Loft_SmokeDetector_2F", col, (2.58, 1.80, 4.02), 0.052, 0.024, mats["CeramicWhite"], segs=16, rot_deg=(0, 15.6, 0))

    # Authentic Modern Korean Wall Switches, Smart Home Wallpad (월패드), Entry Coat Rail & Media Console Tray (1F & 2F)!
    def add_wall_plate(pname: str, pos, facing: str, is_outlet: bool = False):
        if facing in ("S", "N"):
            create_box(f"{pname}_Plate", col, pos, (0.074, 0.010, 0.120), mats["CeramicWhite"], bevel=0.002)
            dy_f = -0.006 if facing == "S" else 0.006
            if is_outlet:
                for dz_o in (-0.026, 0.026):
                    create_cylinder(f"{pname}_Out_{dz_o:+.3f}", col, (pos[0], pos[1] + dy_f, pos[2] + dz_o), 0.017, 0.006, mats["MetalDark"], segs=12, rot_deg=(90, 0, 0))
            else:
                create_box(f"{pname}_Rocker", col, (pos[0], pos[1] + dy_f, pos[2]), (0.048, 0.005, 0.042), mats["KeycapAlpha"], bevel=0.001)
        else:
            create_box(f"{pname}_Plate", col, pos, (0.010, 0.074, 0.120), mats["CeramicWhite"], bevel=0.002)
            dx_f = -0.006 if facing == "W" else 0.006
            if is_outlet:
                for dz_o in (-0.026, 0.026):
                    create_cylinder(f"{pname}_Out_{dz_o:+.3f}", col, (pos[0] + dx_f, pos[1], pos[2] + dz_o), 0.017, 0.006, mats["MetalDark"], segs=12, rot_deg=(0, 90, 0))
            else:
                create_box(f"{pname}_Rocker", col, (pos[0] + dx_f, pos[1], pos[2]), (0.005, 0.048, 0.042), mats["KeycapAlpha"], bevel=0.001)

    # 2F Loft & 1F Korean Wall Switches / Outlets / Smart Wallpad
    add_wall_plate("Loft_BedOutlet", (1.60, 2.785, 2.68), "S", is_outlet=True)
    add_wall_plate("Loft_BedDimmer", (1.76, 2.785, 2.68), "S", is_outlet=False)
    add_wall_plate("Loft_StairTopSw", (3.385, 1.05, 3.45), "W", is_outlet=False)
    add_wall_plate("Loft_LandingOut", (3.385, 2.30, 2.55), "W", is_outlet=True)
    add_wall_plate("Home_EntryMasterSw", (-2.88, -2.785, 1.20), "N", is_outlet=False)
    add_wall_plate("Home_TVOutlet", (1.95, -2.785, 0.30), "N", is_outlet=True)
    add_wall_plate("Home_TerraceSw", (-1.00, 2.785, 1.20), "S", is_outlet=False)
    add_wall_plate("Home_UnderLoftSw", (3.385, 2.58, 1.20), "W", is_outlet=False)
    add_wall_plate("Home_KitchenOut", (-4.685, -1.15, 1.06), "E", is_outlet=True)
    # Sleek Korean Home IoT Wallpad (월패드) by Entryway Hall
    create_box("Home_Wallpad_Frame", col, (-2.12, -2.782, 1.45), (0.22, 0.014, 0.15), mats["ObsidianBlack"], bevel=0.004)
    create_box("Home_Wallpad_Screen", col, (-2.12, -2.773, 1.45), (0.195, 0.004, 0.125), mats["ACLedDisplay"])
    # Entryway Oak Coat Rail + 4 Matte Steel Pegs + Hanging Canvas Tote Bag
    create_box("Home_CoatRail", col, (-2.56, -2.778, 1.68), (0.50, 0.024, 0.070), mats["WoodFloor"], bevel=0.004)
    for pi, px_c in enumerate((-2.74, -2.62, -2.50, -2.38)):
        create_cylinder(f"Home_CoatPeg_{pi}", col, (px_c, -2.738, 1.675), 0.010, 0.070, mats["SteelAnthracite"], segs=10, rot_deg=(82, 0, 0))
    create_sculpted_cushion("Home_CanvasTote", col, (-2.62, -2.734, 1.45), (0.25, 0.055, 0.30), mats["CushionCream"], pinch=0.03)
    create_tube_polyline("Home_ToteStrap", col, [Vector((-2.70, -2.734, 1.58)), Vector((-2.62, -2.734, 1.69)), Vector((-2.54, -2.734, 1.58))], 0.007, mats["CushionCream"], segs=6)
    # Media Console Tray + TV Remote + 2 Cork Coasters (keeping carpet living room 100% open!)
    create_cylinder("Home_ConsoleTray", col, (1.52, -2.42, 0.476), 0.145, 0.018, mats["WoodFloor"], segs=20)
    create_box("Home_TVRemote", col, (1.48, -2.42, 0.494), (0.044, 0.158, 0.016), mats["ObsidianBlack"], rot_deg=(0, 0, 14), bevel=0.003)
    create_cylinder("Home_Coaster_1", col, (1.58, -2.38, 0.489), 0.044, 0.006, mats["Terracotta"], segs=16)
    create_cylinder("Home_Coaster_2", col, (1.59, -2.46, 0.489), 0.044, 0.006, mats["Terracotta"], segs=16)

    # Draped dark wire + 13 warm Edison-style fairy light bulbs along loft front curtain rail
    wire_pts = []
    for i in range(13):
        t = i / 12.0
        fx = -0.02 + t * 1.94
        sag = 0.10 * math.sin(math.pi * t)
        fz = 3.74 - sag
        wire_pts.append(Vector((fx, 1.29, fz)))
        create_sphere(f"FairyBulb_{i:02d}", col, (fx, 1.29, fz - 0.025), (0.020, 0.020, 0.028), mats["FairyGlow"], subdiv=1)
    create_tube_polyline("FairyLight_Wire", col, wire_pts, 0.0035, mats["MetalDark"], segs=6)


# =====================================================================
# 4. HYPER-DETAILED VRCHAT PLAYER DESK & EQUIPMENT
# =====================================================================
def build_vr_setup(col, mats):
    # =====================================================================
    # A. L-SHAPED MODERN SMOKED-WALNUT PC + VR + MAKER WORKBENCH WITH RECESSED CABLE GROMMETS (ZERO COLUMN/WALL COLLISIONS!)
    # =====================================================================
    # After -1.10 X shift: Desk spans X=-4.56..-3.86, Y=1.40..2.68 -> 7.5cm clear of NW corner column & 6.7cm clear of oak slat divider!
    create_box("Desk_Tabletop", col, (-3.11, 2.04, 0.74), (0.70, 1.28, 0.04), mats["WalnutVeneer"], bevel=0.009)
    for dy in (1.46, 2.60):
        create_box(f"Desk_LegFront_{dy:.2f}", col, (-2.82, dy, 0.36), (0.045, 0.045, 0.72), mats["MetalDark"], bevel=0.004)
        create_box(f"Desk_LegBack_{dy:.2f}", col, (-3.41, dy, 0.36), (0.045, 0.045, 0.72), mats["MetalDark"], bevel=0.004)
        create_box(f"Desk_LegFoot_{dy:.2f}", col, (-3.115, dy, 0.02), (0.64, 0.045, 0.04), mats["MetalDark"], bevel=0.004)
    # Recessed Matte-Black Round Desk Cable Grommet Cap (책상 전선홀 캡 Ø64mm) on West PC Desk!
    create_cylinder("Desk_CableGrommet_Ring", col, (-3.39, 2.24, 0.7615), 0.032, 0.004, mats["ObsidianBlack"], segs=22)
    create_cylinder("Desk_CableGrommet_Hole", col, (-3.39, 2.24, 0.7625), 0.023, 0.004, mats["VRGear_Dark"], segs=18)
    create_box("Desk_CableGrommet_Slot", col, (-3.39, 2.24, 0.764), (0.016, 0.036, 0.003), mats["ObsidianBlack"])
    # Large Extended Matte-Dark Desk Mat (under both Left-Center Keyboard & Right-Side Logitech POWERPLAY Pad!)
    create_box("Desk_Mat", col, (-3.01, 2.05, 0.7625), (0.38, 0.86, 0.005), mats["VRGear_Dark"], bevel=0.002)

    # Extended Maker Return Wing along North Wall joining Desk_Tabletop cleanly edge-to-edge at X=-3.86 (ZERO overlap!)
    create_box("Workbench_Return_Top", col, (-2.50, 2.46, 0.74), (2.72, 0.54, 0.04), mats["WalnutVeneer"], bevel=0.009)
    # Recessed matte-black steel L-desk joinery plate locking PC Desk & Workbench seamlessly underneath!
    create_box("Workbench_LJoint_Spline", col, (-3.86, 2.44, 0.715), (0.12, 0.44, 0.012), mats["MetalDark"], bevel=0.002)
    for gx_wb, gname in [(-3.44, "L"), (-1.62, "R")]:
        create_cylinder(f"Workbench_GrommetRing_{gname}", col, (gx_wb, 2.66, 0.7615), 0.030, 0.004, mats["ObsidianBlack"], segs=20)
        create_cylinder(f"Workbench_GrommetHole_{gname}", col, (gx_wb, 2.66, 0.7625), 0.021, 0.004, mats["VRGear_Dark"], segs=16)
    create_box("Workbench_LegFront", col, (-1.14, 2.24, 0.36), (0.045, 0.045, 0.72), mats["MetalDark"], bevel=0.004)
    create_box("Workbench_LegBack", col, (-1.14, 2.68, 0.36), (0.045, 0.045, 0.72), mats["MetalDark"], bevel=0.004)
    create_box("Workbench_LegFoot", col, (-1.14, 2.46, 0.02), (0.045, 0.50, 0.04), mats["MetalDark"], bevel=0.004)
    create_box("Workbench_Crossbar", col, (-2.51, 2.66, 0.67), (2.68, 0.035, 0.045), mats["MetalDark"], bevel=0.003)

    # Upper Shelf on West Wall + Calm Ink-Wash Gallery Print & Smoked-Walnut Tool Pegboard on North Wall
    create_box("Desk_WallShelf", col, (-3.46, 1.98, 1.88), (0.24, 1.04, 0.032), mats["WalnutVeneer"], bevel=0.005)
    for sy in (1.62, 2.34):
        create_box(f"Desk_ShelfBracket_{sy:.2f}", col, (-3.52, sy, 1.81), (0.14, 0.022, 0.11), mats["MetalDark"])
    import_cc0_prop("book_encyclopedia_set_01", col, "CC0_Desk_Books", (-3.45, 2.24, 1.896), target_width=0.30, rot_deg=(0, 0, 90), max_tris=2200)
    import_cc0_prop("ceramic_vase_01", col, "CC0_Desk_Vase", (-3.45, 1.90, 1.896), target_height=0.22, max_tris=1800)
    import_cc0_prop("potted_plant_02", col, "CC0_Desk_ShelfPlant", (-3.45, 1.66, 1.896), target_height=0.26, max_tris=2400, is_foliage=True)

    create_box("JejuPoster_Frame", col, (-2.22, 2.775, 1.74), (0.54, 0.028, 0.72), mats["WalnutVeneer"], bevel=0.005)
    create_box("JejuPoster_Mat", col, (-2.22, 2.762, 1.74), (0.46, 0.012, 0.62), mats["CushionCream"])
    create_decal_quad("JejuPoster_Art", col, (-2.22, 2.754, 1.74), 0.40, 0.54, Vector((0.0, -1.0, 0.0)), mats["PosterJeju"])

    # Wide Smoked-Walnut Maker Wall Pegboard (positioned cleanly above LG Gram screen at Z=1.07..1.51m, keeps Touch Pro controllers hung like tools beside screwdrivers!)
    create_box("Pegboard_Panel", col, (-3.26, 2.772, 1.29), (0.94, 0.022, 0.44), mats["WalnutVeneer"], bevel=0.005)
    create_box("Pegboard_FrameTop", col, (-3.26, 2.760, 1.505), (0.94, 0.014, 0.016), mats["MetalDark"])
    create_box("Pegboard_FrameBot", col, (-3.26, 2.760, 1.075), (0.94, 0.014, 0.016), mats["MetalDark"])
    create_box("Pegboard_Shelf", col, (-3.50, 2.712, 1.15), (0.36, 0.10, 0.018), mats["WoodFloor"], bevel=0.003)
    for peg_x in (-3.64, -3.57, -3.44, -3.37):
        create_cylinder(f"Pegboard_Pin_{peg_x:.2f}", col, (peg_x, 2.756, 1.38), 0.004, 0.028, mats["MetalDark"], segs=8, rot_deg=(90, 0, 0))
    for px_t, col_t, h_t in [(-3.64, mats["ESDMat"], 0.14), (-3.57, mats["WireRed"], 0.15), (-3.44, mats["MultimeterYellow"], 0.13), (-3.37, mats["MetalDark"], 0.16)]:
        create_cylinder(f"Tool_Handle_{px_t:.2f}", col, (px_t, 2.744, 1.35), 0.009, h_t * 0.45, col_t, segs=12)
        create_cylinder(f"Tool_Shaft_{px_t:.2f}", col, (px_t, 2.744, 1.28), 0.003, h_t * 0.60, mats["StainlessSteel"], segs=8)
    # Flush-cutter pliers hanging beside screwdrivers
    create_box("Tool_PlierHead", col, (-3.28, 2.744, 1.37), (0.016, 0.009, 0.036), mats["StainlessSteel"], bevel=0.002)
    create_box("Tool_PlierGripL", col, (-3.292, 2.744, 1.31), (0.009, 0.009, 0.092), mats["ESDMat"], rot_deg=(0, 8, 0), bevel=0.002)
    create_box("Tool_PlierGripR", col, (-3.268, 2.744, 1.31), (0.009, 0.009, 0.092), mats["ESDMat"], rot_deg=(0, -8, 0), bevel=0.002)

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
    # Grounded Flush LG UltraGear Monitor Stand Base Hub + Angled V-Wings seated cleanly ON TOP of Desk_Tabletop (Z=0.760 -> zero desk clipping!)
    create_box("Monitor_LG_BaseHub", col, (-3.385, 2.02, 0.770), (0.078, 0.092, 0.018), mats["MetalDark"], bevel=0.005)
    create_box("Monitor_Main_Stand", col, (-3.395, 2.02, 0.918), (0.044, 0.066, 0.280), mats["MetalDark"], rot_deg=(0, -5, 0), bevel=0.005)
    for wing_ang, wy in [(28, 1.915), (-28, 2.125)]:
        create_box(f"Monitor_LG_Wing_{wing_ang}", col, (-3.30, wy, 0.7685), (0.24, 0.032, 0.015), mats["MetalDark"], rot_deg=(0, 0, wing_ang), bevel=0.004)
    create_cylinder("Monitor_LG_HexRing", col, (-3.368, 2.02, 1.05), 0.11, 0.014, mats["UltraGearRGB"], segs=6, rot_deg=(0, 90, 0), smooth=False)
    create_cylinder("Monitor_LG_HexHub", col, (-3.364, 2.02, 1.05), 0.095, 0.018, mats["VRGear_Dark"], segs=6, rot_deg=(0, 90, 0), smooth=False)

    create_box("Monitor_Side_Stand", col, (-3.31, 1.54, 0.945), (0.04, 0.05, 0.34), mats["MetalDark"], rot_deg=(0, 0, 26))
    create_box("Monitor_Side_Base", col, (-3.27, 1.54, 0.7685), (0.14, 0.18, 0.015), mats["MetalDark"], rot_deg=(0, 0, 26), bevel=0.004)
    create_box("Monitor_Side_Bezel", col, (-3.25, 1.55, 1.12), (0.026, 0.31, 0.50), mats["VRGear_Dark"], rot_deg=(0, 0, 26), bevel=0.005)
    create_decal_quad("Monitor_Side_Screen", col, (-3.235, 1.557, 1.12), 0.285, 0.475, Vector((1.0, 0.0, 0.0)), mats["MonitorSide"], rot_z_deg=26.0)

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
    create_tube_polyline("PC_Rear_ACCord", col, [Vector((pc_x - 0.228, pc_y - 0.01, cz_bot + 0.045)), Vector((pc_x - 0.29, pc_y - 0.04, 0.065)), Vector((pc_x - 0.32, pc_y - 0.08, 0.042))], 0.0055, mats["VRGear_Dark"], segs=8)
    # Monitor DisplayPort cord routed cleanly UP through the recessed Desk_CableGrommet at (-3.42, 2.24, 0.76)!
    create_tube_polyline("PC_Monitor_DPCable", col, [Vector((pc_x - 0.228, pc_y - 0.005, 0.245)), Vector((-3.40, 2.28, 0.35)), Vector((-3.42, 2.24, 0.762)), Vector((-3.41, 2.12, 0.84)), Vector((-3.39, 2.05, 0.94))], 0.0042, mats["VRGear_Dark"], segs=8)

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
    # D. RIGHT-HANDED PC DESK: 75% ALUMINUM KEYBOARD (LEFT-CENTER) + LOGITECH POWERPLAY CHARGING PAD
    #    STACKED ON LARGE DESK MAT + WHITE LOGITECH G PRO X SUPERLIGHT (RIGHT HAND) + SHURE SM7B MIC!
    # =====================================================================
    kb_c = Vector((-3.00, 1.84, 0.779))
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
    coil_pts = [Vector((-3.085, 1.89, 0.782))]
    for ci in range(18):
        ang_c = ci * math.pi * 0.75
        coil_pts.append(Vector((-3.112 + 0.009 * math.cos(ang_c), 1.90 + ci * 0.0065, 0.774 + 0.007 * math.sin(ang_c))))
    create_tube_polyline("Desk_KB_CableCoil", col, coil_pts, 0.0028, mats["VRGear_Dark"], segs=6)
    create_cylinder("Desk_KB_Aviator", col, (-3.115, 2.035, 0.773), 0.0065, 0.036, mats["StainlessSteel"], segs=14, rot_deg=(90, 0, 0))
    create_tube_polyline("Desk_KB_CableTail", col, [Vector((-3.115, 2.053, 0.773)), Vector((-3.26, 2.14, 0.768)), Vector((-3.42, 2.24, 0.764))], 0.0028, mats["VRGear_Dark"], segs=6)

    # Logitech POWERPLAY Wireless Charging Mousepad stacked cleanly ON TOP of the right side of the Large Desk Mat!
    pp_x, pp_y = -3.01, 2.27
    create_box("Desk_Powerplay_Base", col, (pp_x, pp_y, 0.7668), (0.278, 0.324, 0.0026), mats["ObsidianBlack"], bevel=0.001)
    create_box("Desk_Powerplay_Cloth", col, (pp_x, pp_y, 0.7690), (0.274, 0.320, 0.0020), mats["SteelAnthracite"], bevel=0.0008)
    # Iconic Top-Left Matte-Black POWERPLAY Wireless Charging Control Module + Subtle Cyan-White G Logo LED + Grommet Cable!
    create_box("Desk_Powerplay_Module", col, (pp_x - 0.146, pp_y - 0.105, 0.7725), (0.044, 0.112, 0.011), mats["ObsidianBlack"], bevel=0.003)
    create_box("Desk_Powerplay_GLogo", col, (pp_x - 0.146, pp_y - 0.105, 0.7785), (0.014, 0.014, 0.0014), mats["FishingLampCool"])
    create_tube_polyline(
        "Desk_Powerplay_Cable", col,
        [Vector((pp_x - 0.168, pp_y - 0.105, 0.772)), Vector((-3.28, 2.18, 0.768)), Vector((-3.42, 2.24, 0.764))],
        0.0024, mats["ObsidianBlack"], segs=8,
    )

    # Right-Handed Logitech G PRO X Superlight Wireless Mouse resting 100% flush on the POWERPLAY Pad!
    ms_c = Vector((pp_x, pp_y, 0.7700))
    ms_rot = Euler((0.0, 0.0, math.radians(-6.0)), "XYZ").to_matrix()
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
    create_cylinder("Desk_Mouse_Wheel", col, wheel_p, 0.011, 0.006, mats["VRGear_Dark"], segs=20, rot_deg=(90, 0, -6))
    for tb_i, tb_x in enumerate((-0.008, 0.012)):
        tb_p = ms_c + ms_rot @ Vector((tb_x, -0.029, 0.018))
        create_box(f"Desk_Mouse_SideBtn_{tb_i}", col, tb_p, (0.015, 0.005, 0.006), mats["MetalDark"], rot_deg=(0, 0, -6), bevel=0.002)
    # Remove separate Lightspeed puck since POWERPLAY handles wireless charging & receiver!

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

    # 3. Physically-Grounded Wall-Hung Meta Quest Touch Pro Controllers Hanging Naturally by Knuckle Grip / Wrist Hand Straps!
    for tag, hx_w, led_mat, r_ang in [
        ("L", -3.10, mats["ChargeAmberLED"], (78, -6, 176)),
        ("R", -2.92, mats["VRGear_LED"],     (78,  6, 184)),
    ]:
        # Single sleek matte-black pegboard tool hook pin (Z=1.425) + tiny charging LED dot
        create_cylinder(f"VR_TouchPro_PegPin_{tag}", col, (hx_w, 2.742, 1.425), 0.005, 0.044, mats["MetalDark"], segs=10, rot_deg=(90, 0, 0))
        create_cylinder(f"VR_TouchPro_PegLip_{tag}", col, (hx_w, 2.720, 1.432), 0.005, 0.016, mats["MetalDark"], segs=10, rot_deg=(24, 0, 0))
        create_box(f"VR_TouchPro_WallLED_{tag}", col, (hx_w, 2.758, 1.448), (0.014, 0.004, 0.004), led_mat)
        # Taut woven nylon wrist/hand strap loop pulled straight down by gravity from peg hook to controller handle!
        strap_loop = [
            Vector((hx_w - 0.005, 2.726, 1.426)),
            Vector((hx_w - 0.010, 2.732, 1.355)),
            Vector((hx_w - 0.007, 2.730, 1.298)),
            Vector((hx_w + 0.007, 2.730, 1.298)),
            Vector((hx_w + 0.010, 2.732, 1.355)),
            Vector((hx_w + 0.005, 2.726, 1.426)),
        ]
        create_tube_polyline(f"VR_TouchPro_HandStrap_{tag}", col, strap_loop, 0.0032, mats["ObsidianBlack"], segs=6, closed=True)
        # Matte-black silicone knuckle grip sleeve & strap cinch collar around controller handle
        create_cylinder(f"VR_TouchPro_StrapCinch_{tag}", col, (hx_w, 2.730, 1.318), 0.009, 0.012, mats["MetalDark"], segs=10)
        # Official WebXR Touch Pro controller suspended naturally downward by gravity directly from the hand strap!
        mod_id = "quest_pro_left" if tag == "L" else "quest_pro_right"
        import_cc0_prop(
            mod_id, col, f"CC0_QuestPro_Touch_{tag}",
            (hx_w, 2.725, 1.242), target_width=0.125, rot_deg=r_ang,
            max_tris=4200, do_outline=False, tint_override=(0.14, 0.15, 0.17, 1.0),
        )
    # Neat charging wire clipped along the pegboard edge down behind the workbench
    create_tube_polyline(
        "VR_TouchPro_WallWire", col,
        [Vector((-3.10, 2.758, 1.448)), Vector((-2.92, 2.758, 1.448)), Vector((-2.81, 2.758, 1.36)), Vector((-2.81, 2.758, 0.72))],
        0.0024, mats["ObsidianBlack"], segs=8,
    )

    # 4. Ultra-Slim Pearl-White LG Gram 16 Laptop + Physically-Grounded Logitech MX Vertical Mouse on Maker Workbench
    gx, gy, gz, gyaw = -3.22, 2.40, 0.761, -10.0
    g_rot = Euler((0.0, 0.0, math.radians(gyaw)), "XYZ").to_matrix()
    def gpt(lx: float, ly: float, lz: float) -> Vector:
        return Vector((gx, gy, gz)) + (g_rot @ Vector((lx, ly, lz)))

    # Ultra-thin tapered magnesium alloy pearl-white chassis (356 x 244 x 14 mm) + rubber feet + front thumb notch
    create_box("LG_Gram_BaseBody", col, gpt(0.0, 0.0, 0.0075), (0.356, 0.244, 0.013), mats["QuestWhite"], rot_deg=(0, 0, gyaw), bevel=0.0035)
    for fx in (-0.15, 0.15):
        for fy in (-0.095, 0.095):
            create_cylinder(f"LG_Gram_Foot_{fx:+.2f}_{fy:+.2f}", col, gpt(fx, fy, 0.0012), 0.008, 0.0024, mats["MetalDark"], segs=10)
    create_box("LG_Gram_ThumbNotch", col, gpt(0.0, -0.121, 0.012), (0.048, 0.006, 0.004), mats["MetalDark"], rot_deg=(0, 0, gyaw))
    # Recessed matte keyboard deck + signature LG Gram full-width chiclet keyboard (with compact numpad!) + centered glass touchpad
    create_box("LG_Gram_KeyWell", col, gpt(0.0, 0.020, 0.0142), (0.326, 0.118, 0.0016), mats["KeycapAlpha"], rot_deg=(0, 0, gyaw))
    for kr in range(5):
        ky = 0.068 - kr * 0.022
        for kc in range(15):
            kx = -0.147 + kc * 0.021
            kw = 0.0185
            if kr == 4 and 4 <= kc <= 8:
                continue
            create_box(f"LG_Gram_Key_{kr}_{kc}", col, gpt(kx, ky, 0.0156), (kw, 0.017, 0.0022), mats["CeramicWhite"], rot_deg=(0, 0, gyaw), bevel=0.0005)
    create_box("LG_Gram_Spacebar", col, gpt(-0.021, -0.020, 0.0156), (0.102, 0.017, 0.0022), mats["CeramicWhite"], rot_deg=(0, 0, gyaw), bevel=0.0005)
    create_box("LG_Gram_Touchpad", col, gpt(-0.016, -0.078, 0.0144), (0.116, 0.072, 0.0014), mats["CeramicWhite"], rot_deg=(0, 0, gyaw), bevel=0.0008)
    create_box("LG_Gram_Hinge", col, gpt(0.0, 0.116, 0.015), (0.265, 0.011, 0.009), mats["ObsidianBlack"], rot_deg=(0, 0, gyaw), bevel=0.002)

    # Ultra-Slim 16:10 Open Lid (tilted ~106 deg back -> +16 deg lean from vertical!) + Narrow Black Bezel + Crisp Display + 'gram' Lid Logo!
    lid_tilt = 16.0  # lean back into +Y
    lid_rad = math.radians(lid_tilt)
    lid_h = 0.236
    # Center of lid panel along local tilted plane anchored at hinge (0, 0.118, 0.016)
    lid_cy = 0.118 + (lid_h * 0.5) * math.sin(lid_rad)
    lid_cz = 0.016 + (lid_h * 0.5) * math.cos(lid_rad)
    create_box("LG_Gram_LidShell", col, gpt(0.0, lid_cy, lid_cz), (0.356, 0.0055, lid_h), mats["QuestWhite"], rot_deg=(-lid_tilt, 0, gyaw), bevel=0.002)
    # Narrow matte black display bezel facing maker (-Y local)
    bezel_off = -0.0030
    create_box(
        "LG_Gram_Bezel", col,
        gpt(0.0, lid_cy + bezel_off * math.cos(lid_rad), lid_cz - bezel_off * math.sin(lid_rad)),
        (0.346, 0.0016, lid_h - 0.008), mats["ObsidianBlack"], rot_deg=(-lid_tilt, 0, gyaw),
    )
    # Glowing 16:10 Maker Display Quad (exact -lid_tilt plane + upright horizontal UVs -> 100% crisp, zero rotation or clipping!)
    def make_tilted_panel(pname: str, l_off: float, pw_q: float, ph_q: float, mat_q, flip_x: bool = False):
        bm_q = bmesh.new()
        hw, hh = pw_q * 0.5, ph_q * 0.5
        def lpt(ux, uz):
            ly = lid_cy + l_off * math.cos(lid_rad) + uz * math.sin(lid_rad)
            lz = lid_cz - l_off * math.sin(lid_rad) + uz * math.cos(lid_rad)
            return gpt(ux, ly, lz)
        if not flip_x:
            vs = [bm_q.verts.new(lpt(-hw, -hh)), bm_q.verts.new(lpt(hw, -hh)), bm_q.verts.new(lpt(hw, hh)), bm_q.verts.new(lpt(-hw, hh))]
        else:
            vs = [bm_q.verts.new(lpt(hw, -hh)), bm_q.verts.new(lpt(-hw, -hh)), bm_q.verts.new(lpt(-hw, hh)), bm_q.verts.new(lpt(hw, hh))]
        fq = bm_q.faces.new(vs)
        uv_l = bm_q.loops.layers.uv.new("UVMap")
        for lp, uv_c in zip(fq.loops, [(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)]):
            lp[uv_l].uv = uv_c
        mq = bpy.data.meshes.new(pname)
        bm_q.to_mesh(mq)
        bm_q.free()
        oq = bpy.data.objects.new(pname, mq)
        oq.data.materials.append(mat_q)
        link_to_collection(oq, col)

    make_tilted_panel("LG_Gram_Display", -0.0046, 0.334, 0.208, mats["LGGramScreen"], flip_x=False)
    make_tilted_panel("LG_Gram_BackLogo", 0.0038, 0.340, 0.220, mats["LGGramLid"], flip_x=True)
    # Authentic Physically-Grounded Logitech MX Vertical Ergonomic Office Mouse on a Compact Stitched Mouse Pad!
    # Placed comfortably clear of LG Gram (-3.22 -> right edge -3.04), Workbench front (Y=2.18), SlimeVR (Y=2.55) & DC PSU (X=-2.72)!
    # Real Logitech MX Vertical specs: 78.5mm wide x 120mm long x 78.5mm tall, WIDE FLAT SOLE flush on pad, 57-deg vertical handshake slope!
    vpad_c = Vector((-2.885, 2.350, gz + 0.0012))
    create_box("LG_Gram_MousePad", col, vpad_c, (0.190, 0.205, 0.0024), mats["VRGear_Dark"], rot_deg=(0, 0, -4.0), bevel=0.0008)
    vm_c = Vector((-2.885, 2.346, gz + 0.0024))  # exact top surface of LG_Gram_MousePad (Z = 0.7634) -> ZERO floating, ZERO clipping!
    vm_yaw = -4.0
    vm_rot = Euler((0.0, 0.0, math.radians(vm_yaw)), "XYZ").to_matrix()
    def vmp(lx, ly, lz):
        return vm_c + vm_rot @ Vector((lx, ly, lz))

    # 1. Flat Rigid Bottom Sole & PTFE Glide Base (78.5 x 120 mm) resting 100% flat on mouse pad!
    bm_vbase = bmesh.new()
    vb_segs = 20
    vb_bot, vb_top = [], []
    for iseg in range(vb_segs):
        ang = 2.0 * math.pi * iseg / float(vb_segs)
        ca, sa = math.cos(ang), math.sin(ang)
        # Asymmetric ergonomic footprint: slightly wider right palm rest (+X), tapered front nose (+Y), rounded heel (-Y)
        rx_b = 0.0395 if ca >= 0.0 else 0.0365
        ry_b = 0.060 if sa >= 0.0 else 0.056
        # Slight natural pinch near front-left thumb zone
        pinch = 1.0 - 0.12 * max(0.0, sa) ** 2
        px_b = rx_b * pinch * ca
        py_b = ry_b * sa
        vb_bot.append(bm_vbase.verts.new(vmp(px_b * 0.96, py_b * 0.96, 0.0000)))
        vb_top.append(bm_vbase.verts.new(vmp(px_b, py_b, 0.0055)))
    for iseg in range(vb_segs):
        jn = (iseg + 1) % vb_segs
        bm_vbase.faces.new((vb_bot[iseg], vb_bot[jn], vb_top[jn], vb_top[iseg]))
    bm_vbase.faces.new(list(reversed(vb_bot)))
    bm_vbase.faces.new(vb_top)
    bmesh.ops.recalc_face_normals(bm_vbase, faces=bm_vbase.faces)
    vb_mesh = bpy.data.meshes.new("LG_Gram_MXVertical_Base")
    bm_vbase.to_mesh(vb_mesh)
    bm_vbase.free()
    vb_obj = bpy.data.objects.new("LG_Gram_MXVertical_Base", vb_mesh)
    vb_obj.data.materials.append(mats["MetalDark"])
    link_to_collection(vb_obj, col)
    for p in vb_obj.data.polygons:
        p.use_smooth = True
    add_uvs(vb_obj)

    # 2. Sculpted 57-Degree Asymmetric Handshake Shell rising flush from the wide flat base (Z = 0.0045 -> 0.0775)!
    # Double bottom support loops keep base edge razor-flat under Subsurf (zero egg/spinning-top rounding!)
    bm_vm = bmesh.new()
    # Profile slices: (z_height, left_x_thumb, right_x_palm, front_y, back_y, thumb_scoop_depth)
    vm_slices = [
        (0.0042, -0.0355,  0.0390,  0.0585, -0.0545, 0.0000),  # flush skirt ring 0 (locked to base plinth!)
        (0.0075, -0.0360,  0.0385,  0.0580, -0.0540, 0.0005),  # crisp support ring 1
        (0.0160, -0.0345,  0.0345,  0.0565, -0.0525, 0.0045),  # lower thumb shelf & palm base
        (0.0280, -0.0315,  0.0275,  0.0530, -0.0485, 0.0075),  # sculpted concave thumb cradle (left) + 57 deg finger slope (right)
        (0.0420, -0.0290,  0.0185,  0.0475, -0.0435, 0.0060),  # mid-height handshake grip
        (0.0560, -0.0265,  0.0085,  0.0405, -0.0370, 0.0020),  # upper click paddle / thumb button ridge
        (0.0680, -0.0235, -0.0015,  0.0320, -0.0290, 0.0000),  # crown taper
        (0.0755, -0.0195, -0.0085,  0.0240, -0.0215, 0.0000),  # brushed silver top crest seat
        (0.0775, -0.0165, -0.0115,  0.0180, -0.0160, 0.0000),  # top cap closure
    ]
    v_segs = 18
    ring_verts = []
    for zv, x_l, x_r, y_f, y_b, scoop_d in vm_slices:
        cx_s = 0.5 * (x_l + x_r)
        rx_s = 0.5 * (x_r - x_l)
        cy_s = 0.5 * (y_f + y_b)
        ry_s = 0.5 * (y_f - y_b)
        r_v = []
        for iseg in range(v_segs):
            ang = 2.0 * math.pi * iseg / float(v_segs)
            ca, sa = math.cos(ang), math.sin(ang)
            # Subtle thumb scoop on left-mid flank (-X, slight +Y)
            thumb_indent = scoop_d * max(0.0, -ca) * math.exp(-((sa - 0.15) / 0.65) ** 2)
            # Gentle front nose taper (+Y)
            nose_taper = 1.0 - 0.10 * max(0.0, sa) ** 2
            px_v = cx_s + (rx_s * nose_taper) * ca + thumb_indent
            py_v = cy_s + ry_s * sa
            r_v.append(bm_vm.verts.new(vmp(px_v, py_v, zv)))
        ring_verts.append(r_v)
    for ir in range(len(ring_verts) - 1):
        for iseg in range(v_segs):
            jn = (iseg + 1) % v_segs
            bm_vm.faces.new((ring_verts[ir][iseg], ring_verts[ir][jn], ring_verts[ir + 1][jn], ring_verts[ir + 1][iseg]))
    bm_vm.faces.new(list(reversed(ring_verts[0])))
    bm_vm.faces.new(ring_verts[-1])
    bmesh.ops.recalc_face_normals(bm_vm, faces=bm_vm.faces)
    vm_mesh = bpy.data.meshes.new("LG_Gram_MXVertical_Body")
    bm_vm.to_mesh(vm_mesh)
    bm_vm.free()
    vm_obj = bpy.data.objects.new("LG_Gram_MXVertical_Body", vm_mesh)
    vm_obj.data.materials.append(mats["ObsidianBlack"])
    link_to_collection(vm_obj, col)
    apply_subsurf(vm_obj, levels=1)
    for p in vm_obj.data.polygons:
        p.use_smooth = True
    add_uvs(vm_obj)

    # 3. Signature Satin Brushed-Aluminum Top Spine + Cursor-Speed DPI Button + 57-Deg Angled Scroll Wheel + Dual Thumb Side Buttons + Front USB-C!
    create_box("LG_Gram_MXVertical_TopRidge", col, vmp(-0.0145, 0.001, 0.0772), (0.011, 0.044, 0.0045), mats["BambuAluminum"], rot_deg=(4, -18, vm_yaw), bevel=0.002)
    create_box("LG_Gram_MXVertical_DPIBtn", col, vmp(-0.0145, 0.004, 0.0796), (0.0055, 0.011, 0.0018), mats["MetalDark"], rot_deg=(4, -18, vm_yaw), bevel=0.0006)
    # Recessed textured scroll wheel nestled cleanly into the 57-deg right-front click plane
    create_cylinder("LG_Gram_MXVertical_Wheel", col, vmp(0.0075, 0.032, 0.052), 0.0095, 0.0065, mats["MetalDark"], segs=18, rot_deg=(0, 33, vm_yaw))
    # Dual brushed-aluminum thumb forward/back buttons perched cleanly above the left thumb scoop
    for tb_i, tb_y in enumerate((-0.008, 0.012)):
        create_box(f"LG_Gram_MXVertical_ThumbBtn_{tb_i}", col, vmp(-0.0285, tb_y, 0.051), (0.0045, 0.0145, 0.0055), mats["BambuAluminum"], rot_deg=(0, -16, vm_yaw), bevel=0.0012)
    create_box("LG_Gram_MXVertical_USBC", col, vmp(0.0, 0.057, 0.012), (0.010, 0.004, 0.0045), mats["MetalDark"], rot_deg=(0, 0, vm_yaw))
    # Clean White USB-C Power Cable curving smoothly into left workbench cable grommet at (-3.44, 2.66, 0.762)!
    create_tube_polyline(
        "LG_Gram_USBC_Cable", col,
        [gpt(-0.178, 0.088, 0.008), Vector((-3.40, 2.54, 0.766)), Vector((-3.44, 2.66, 0.762)), Vector((-3.44, 2.66, 0.705))],
        0.0024, mats["QuestWhite"], segs=8,
    )

    # =====================================================================
    # F. 3 ASSEMBLED SLIMEVR IMU TRACKERS (RELOCATED CLEANLY BETWEEN LG GRAM LAPTOP & MAKER WORKBENCH!)
    #    + DIY SOLDERING/MULTIMETER WORKBENCH + BAMBU LAB X1C/AMS
    # =====================================================================
    sv_x, sv_y = -2.87, 2.55
    create_box("SlimeVR_Dock_Tray", col, (sv_x, sv_y, 0.770), (0.21, 0.082, 0.016), mats["WalnutVeneer"], bevel=0.004)
    for idx, dx_puck in enumerate((-0.066, 0.0, 0.066)):
        tx_puck = sv_x + dx_puck
        create_box(f"SlimeVR_Lower_{idx+1}", col, (tx_puck, sv_y, 0.782), (0.044, 0.046, 0.009), mats["SlimePurple"], bevel=0.004)
        create_box(f"SlimeVR_Upper_{idx+1}", col, (tx_puck, sv_y, 0.789), (0.042, 0.044, 0.008), mats["QuestWhite"], bevel=0.003)
        create_top_decal_quad(f"SlimeVR_Decal_{idx+1}", col, (tx_puck, sv_y, 0.7935), 0.035, 0.036, mats["SlimeTop"], rot_z_deg=0.0)
        create_box(f"SlimeVR_Strap_{idx+1}", col, (tx_puck, sv_y, 0.779), (0.026, 0.072, 0.005), mats["CushionB"], bevel=0.002)
        create_sphere(f"SlimeVR_LED_{idx+1}", col, (tx_puck + 0.015, sv_y, 0.792), (0.003, 0.003, 0.003), mats["VRGear_LED"], subdiv=1)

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

    # =====================================================================
    # I. KOREAN 220V WALL OUTLETS, 6-OUTLET & 4-OUTLET INDIVIDUALLY-SWITCHED POWER STRIPS, ROUTED CORDS & ELECTRICAL MAKER TOOLS!
    # =====================================================================
    def build_korean_wall_outlet(oname: str, cx: float, cy: float, cz: float, facing: str = "S", plugged_left: bool = True, plugged_right: bool = False):
        """Authentic Korean Type-F 2-gang grounded 220V wall outlet plate (120x74mm) with recessed Schuko wells & optional plugged cords."""
        if facing == "S":  # mounted on North wall (Y ~ 2.755), facing -Y
            create_box(f"{oname}_Plate", col, (cx, cy, cz), (0.122, 0.012, 0.076), mats["CeramicWhite"], bevel=0.003)
            for idx_s, dx in enumerate((-0.028, 0.028)):
                create_cylinder(f"{oname}_Well_{idx_s}", col, (cx + dx, cy - 0.005, cz), 0.020, 0.008, mats["MetalDark"], segs=16, rot_deg=(90, 0, 0))
                if (idx_s == 0 and plugged_left) or (idx_s == 1 and plugged_right):
                    create_cylinder(f"{oname}_Plug_{idx_s}", col, (cx + dx, cy - 0.020, cz), 0.017, 0.032, mats["ObsidianBlack"], segs=14, rot_deg=(90, 0, 0))
        else:  # mounted on West wall (X ~ -4.62), facing +X
            create_box(f"{oname}_Plate", col, (cx, cy, cz), (0.012, 0.122, 0.076), mats["CeramicWhite"], bevel=0.003)
            for idx_s, dy in enumerate((-0.028, 0.028)):
                create_cylinder(f"{oname}_Well_{idx_s}", col, (cx + 0.005, cy + dy, cz), 0.020, 0.008, mats["MetalDark"], segs=16, rot_deg=(0, 90, 0))
                if (idx_s == 0 and plugged_left) or (idx_s == 1 and plugged_right):
                    create_cylinder(f"{oname}_Plug_{idx_s}", col, (cx + 0.020, cy + dy, cz), 0.017, 0.032, mats["ObsidianBlack"], segs=14, rot_deg=(0, 90, 0))

    def build_power_strip(sname: str, cx: float, cy: float, cz: float, n_sockets: int, rot_z: float = 0.0, plugged_mask=()):
        """Korean individually-switched multi-tap power strip (개별 스위치 멀티탭) with glowing red/amber rocker switches & plugged cords."""
        length = 0.07 + n_sockets * 0.056
        s_rot = Euler((0.0, 0.0, math.radians(rot_z)), "XYZ").to_matrix()
        def spt(lx: float, ly: float, lz: float) -> Vector:
            return Vector((cx, cy, cz)) + (s_rot @ Vector((lx, ly, lz)))
        create_box(f"{sname}_Body", col, spt(0.0, 0.0, 0.0), (length, 0.068, 0.036), mats["CeramicWhite"], rot_deg=(0, 0, rot_z), bevel=0.005)
        create_box(f"{sname}_Trim", col, spt(0.0, 0.0, 0.0185), (length - 0.012, 0.056, 0.003), mats["KeycapAlpha"], rot_deg=(0, 0, rot_z))
        # Master breaker switch on left end
        create_box(f"{sname}_MasterSw", col, spt(-length * 0.5 + 0.024, 0.0, 0.021), (0.018, 0.026, 0.008), mats["WireRed"], rot_deg=(0, 0, rot_z))
        for si in range(n_sockets):
            sx_l = -length * 0.5 + 0.064 + si * 0.054
            create_cylinder(f"{sname}_Sock_{si}", col, spt(sx_l, 0.009, 0.017), 0.018, 0.008, mats["MetalDark"], segs=14)
            sw_mat = mats["IRLedRed"] if (si in plugged_mask) else mats["MetalDark"]
            create_box(f"{sname}_Sw_{si}", col, spt(sx_l, -0.021, 0.021), (0.016, 0.012, 0.006), sw_mat, rot_deg=(0, 0, rot_z))
            if si in plugged_mask:
                # Realistic plugged-in AC cord head / GaN adapter brick
                if si == 0 and n_sockets == 4:
                    create_box(f"{sname}_GaNBrick", col, spt(sx_l, 0.009, 0.044), (0.034, 0.036, 0.052), mats["QuestWhite"], rot_deg=(0, 0, rot_z), bevel=0.005)
                else:
                    create_cylinder(f"{sname}_PlugHead_{si}", col, spt(sx_l, 0.009, 0.034), 0.015, 0.032, mats["ObsidianBlack"], segs=12)

    # 1. Korean 220V Wall Outlets behind PC Desk (West wall) & behind Maker Workbench (North wall)
    build_korean_wall_outlet("Elec_Outlet_PCWall", -4.605, 1.88, 0.36, facing="E", plugged_left=True, plugged_right=True)
    build_korean_wall_outlet("Elec_Outlet_WBL", -3.48, 2.755, 0.42, facing="S", plugged_left=True, plugged_right=False)
    build_korean_wall_outlet("Elec_Outlet_WBR", -1.72, 2.755, 0.42, facing="S", plugged_left=True, plugged_right=True)

    # 2. Under-PC-Desk 6-Outlet Individual-Switch Power Strip + Under-Workbench Cable Duct & 4-Outlet Power Strip!
    build_power_strip("Elec_PowerStrip_PC6", -4.42, 2.26, 0.020, 6, rot_z=90.0, plugged_mask=(0, 1, 2, 3, 4))
    create_box("Elec_CableDuct_WB", col, (-2.50, 2.68, 0.705), (2.40, 0.062, 0.042), mats["MetalDark"], bevel=0.004)
    build_power_strip("Elec_PowerStrip_WB4", -2.74, 2.66, 0.778, 4, rot_z=0.0, plugged_mask=(0, 1, 2, 3))

    # 3. Clean Grommet-Routed Power Cords (STRICTLY above floor Z>=0.032m, passing through recessed desk cable grommets — ZERO desk/floor clipping!)
    create_tube_polyline(
        "Elec_Cord_PCStripToWall", col,
        [Vector((-4.42, 2.06, 0.036)), Vector((-4.52, 1.98, 0.068)), Vector((-4.56, 1.88, 0.22)), Vector((-4.58, 1.852, 0.36))],
        0.0048, mats["ObsidianBlack"], segs=8,
    )
    create_tube_polyline(
        "Elec_Cord_PSUToStrip", col,
        [Vector((-4.40, 2.26, 0.072)), Vector((-4.46, 2.22, 0.058)), Vector((-4.42, 2.18, 0.048))],
        0.0050, mats["ObsidianBlack"], segs=8,
    )
    # Monitor power cord coming cleanly DOWN from the recessed PC desk grommet (-4.52, 2.24, 0.76) straight into the 6-outlet strip!
    create_tube_polyline(
        "Elec_Cord_MonitorsToStrip", col,
        [Vector((-4.52, 2.24, 0.762)), Vector((-4.53, 2.25, 0.48)), Vector((-4.48, 2.27, 0.16)), Vector((-4.42, 2.28, 0.052))],
        0.0040, mats["ObsidianBlack"], segs=8,
    )
    # Workbench 4-strip power cord passing cleanly DOWN through left workbench grommet (-3.44, 2.66, 0.76) -> Wall Outlet (-3.48, 2.755, 0.42)!
    create_tube_polyline(
        "Elec_Cord_WBStripToWall", col,
        [Vector((-2.90, 2.66, 0.778)), Vector((-3.24, 2.67, 0.768)), Vector((-3.44, 2.66, 0.762)), Vector((-3.46, 2.70, 0.56)), Vector((-3.508, 2.735, 0.42))],
        0.0046, mats["ObsidianBlack"], segs=8,
    )
    create_tube_polyline(
        "Elec_Cord_SolderToStrip", col,
        [Vector((-2.55, 2.65, 0.79)), Vector((-2.62, 2.68, 0.774)), Vector((-2.68, 2.66, 0.798))],
        0.0036, mats["ObsidianBlack"], segs=8,
    )
    # Bambu Lab X1C power cord passing cleanly DOWN through right workbench grommet (-1.62, 2.66, 0.76) -> Wall Outlet (-1.72, 2.755, 0.42)!
    create_tube_polyline(
        "Elec_Cord_BambuToWall", col,
        [Vector((-1.34, 2.66, 0.79)), Vector((-1.52, 2.67, 0.772)), Vector((-1.62, 2.66, 0.762)), Vector((-1.68, 2.71, 0.56)), Vector((-1.748, 2.735, 0.42))],
        0.0048, mats["ObsidianBlack"], segs=8,
    )

    # 4. Expanded Electrical & Electronics Maker Tool Kit on Workbench (DC Power Supply, Wire Stripper, Blue Desoldering Pump, Caliper, Heat-Shrink Box, Electrical Tape Rolls!)
    # Compact Benchtop Variable DC Power Supply (30V/10A Maker Bench PSU beside Soldering Station!)
    psu_x, psu_y, psu_z = -2.72, 2.48, 0.761
    create_box("Elec_DCPSU_Body", col, (psu_x, psu_y, psu_z + 0.072), (0.092, 0.168, 0.144), mats["SteelAnthracite"], bevel=0.006)
    create_box("Elec_DCPSU_Front", col, (psu_x, psu_y - 0.085, psu_z + 0.072), (0.084, 0.006, 0.132), mats["ObsidianBlack"], bevel=0.003)
    create_box("Elec_DCPSU_LED_V", col, (psu_x, psu_y - 0.089, psu_z + 0.114), (0.064, 0.003, 0.018), mats["ChargeAmberLED"])
    create_box("Elec_DCPSU_LED_A", col, (psu_x, psu_y - 0.089, psu_z + 0.090), (0.064, 0.003, 0.018), mats["VRGear_LED"])
    for kx_p in (-0.022, 0.022):
        create_cylinder(f"Elec_DCPSU_Knob_{kx_p:+.3f}", col, (psu_x + kx_p, psu_y - 0.094, psu_z + 0.056), 0.010, 0.014, mats["MetalDark"], segs=12, rot_deg=(90, 0, 0))
    create_cylinder("Elec_DCPSU_PostRed", col, (psu_x - 0.022, psu_y - 0.093, psu_z + 0.022), 0.007, 0.014, mats["WireRed"], segs=10, rot_deg=(90, 0, 0))
    create_cylinder("Elec_DCPSU_PostBlk", col, (psu_x + 0.022, psu_y - 0.093, psu_z + 0.022), 0.007, 0.014, mats["ObsidianBlack"], segs=10, rot_deg=(90, 0, 0))

    # Yellow/Black Automatic Wire Stripper resting naturally beside ESD mat
    ws_c = Vector((-1.98, 2.34, 0.770))
    create_box("Elec_WireStripper_Head", col, ws_c + Vector((0.0, 0.036, 0.0)), (0.026, 0.044, 0.010), mats["MetalDark"], rot_deg=(0, 0, -24), bevel=0.002)
    create_box("Elec_WireStripper_GripL", col, ws_c + Vector((-0.015, -0.022, 0.0)), (0.014, 0.086, 0.011), mats["MultimeterYellow"], rot_deg=(0, 0, -14), bevel=0.003)
    create_box("Elec_WireStripper_GripR", col, ws_c + Vector((0.014, -0.026, 0.0)), (0.014, 0.086, 0.011), mats["MultimeterYellow"], rot_deg=(0, 0, -34), bevel=0.003)

    # Iconic Blue/Silver Aluminum Desoldering Pump (납흡입기) & Digital Vernier Caliper
    create_cylinder("Elec_SolderSucker_Body", col, (-2.04, 2.56, 0.774), 0.011, 0.135, mats["RoofTile_Blue"], segs=14, rot_deg=(90, 0, 62))
    create_cylinder("Elec_SolderSucker_Tip", col, (-1.97, 2.596, 0.774), 0.0045, 0.032, mats["CeramicWhite"], segs=10, rot_deg=(90, 0, 62))
    create_box("Elec_Caliper_Beam", col, (-2.18, 2.54, 0.769), (0.165, 0.016, 0.003), mats["StainlessSteel"], rot_deg=(0, 0, 8))
    create_box("Elec_Caliper_Head", col, (-2.23, 2.534, 0.773), (0.052, 0.034, 0.008), mats["ObsidianBlack"], rot_deg=(0, 0, 8), bevel=0.002)
    create_box("Elec_Caliper_Jaw", col, (-2.256, 2.505, 0.769), (0.012, 0.044, 0.003), mats["StainlessSteel"], rot_deg=(0, 0, 8))

    # Heat-Shrink Tubing Compartment Box + 3 Stacked Electrical Insulating Tape Rolls (Black / Yellow / Red)
    create_box("Elec_HeatShrinkBox", col, (-1.70, 2.59, 0.778), (0.135, 0.088, 0.028), mats["GlassClear"], rot_deg=(0, 0, -8), bevel=0.003)
    for hsi, (hs_x, hs_m) in enumerate([(-1.74, mats["ObsidianBlack"]), (-1.71, mats["WireRed"]), (-1.68, mats["RoofTile_Blue"]), (-1.65, mats["MultimeterYellow"])]):
        create_cylinder(f"Elec_HeatShrinkTube_{hsi}", col, (hs_x, 2.59, 0.774), 0.006, 0.068, hs_m, segs=8, rot_deg=(90, 0, -8))
    for ti, (tx_t, ty_t, tz_t, tmat) in enumerate([
        (-1.66, 2.34, 0.771, mats["ObsidianBlack"]),
        (-1.66, 2.34, 0.789, mats["MultimeterYellow"]),
        (-1.73, 2.30, 0.771, mats["WireRed"]),
    ]):
        create_cylinder(f"Elec_InsulTape_{ti}", col, (tx_t, ty_t, tz_t), 0.028, 0.017, tmat, segs=18)
        create_cylinder(f"Elec_InsulTapeCore_{ti}", col, (tx_t, ty_t, tz_t), 0.015, 0.019, mats["ParcelKraft"], segs=14)

    # 5. UNDER-WORKBENCH HOMELAB CORNER (BESIDE PARCEL BOXES):
    #    Synology 4-Bay NAS (DS923+) + 3xGPU AI Workstation Server Tower + 15.6" Portable Telemetry Monitor on Top!
    # A) Synology 4-Bay DiskStation NAS at (-3.06, 2.48, 0.0)
    nx_s, ny_s = -3.06, 2.48
    create_box("Homelab_Synology_Chassis", col, (nx_s, ny_s, 0.088), (0.202, 0.228, 0.168), mats["ObsidianBlack"], bevel=0.006)
    for ft_x in (-0.082, 0.082):
        for ft_y in (-0.092, 0.092):
            create_cylinder(f"Homelab_Synology_Foot_{ft_x:+.2f}_{ft_y:+.2f}", col, (nx_s + ft_x, ny_s + ft_y, 0.004), 0.010, 0.008, mats["MetalDark"], segs=10)
    # 4 Vertical Hot-Swap HDD Drive Bays + Green Drive Activity LEDs + Blue Power LED!
    for bi in range(4):
        bx_bay = nx_s - 0.072 + bi * 0.038
        create_box(f"Homelab_Synology_Bay_{bi}", col, (bx_bay, ny_s - 0.114, 0.088), (0.032, 0.008, 0.132), mats["SteelAnthracite"], bevel=0.002)
        create_box(f"Homelab_Synology_BayLatch_{bi}", col, (bx_bay, ny_s - 0.119, 0.044), (0.022, 0.005, 0.026), mats["MetalDark"])
        create_box(f"Homelab_Synology_BayLED_{bi}", col, (nx_s + 0.082, ny_s - 0.115, 0.128 - bi * 0.016), (0.010, 0.004, 0.004), mats["VRGear_LED"])
    create_box("Homelab_Synology_PwrLED", col, (nx_s + 0.082, ny_s - 0.115, 0.056), (0.012, 0.005, 0.008), mats["FishingLampCool"])
    create_box("Homelab_Synology_USBFront", col, (nx_s + 0.082, ny_s - 0.115, 0.032), (0.008, 0.004, 0.016), mats["MetalDark"])

    # B) 3xGPU AI Workstation Server Tower at (-2.64, 2.45, 0.0) (size 0.44W x 0.34D x 0.44H -> Z=0.0..0.448, plenty clear under Z=0.72 desk!)
    # Oriented sideways along workbench so its open/tinted glass side window faces the room (-Y) showcasing all 3 GPUs running!
    wx_s, wy_s = -2.64, 2.45
    for ft_x in (-0.19, 0.19):
        for ft_y in (-0.13, 0.13):
            create_cylinder(f"Homelab_Server_Foot_{ft_x:+.2f}_{ft_y:+.2f}", col, (wx_s + ft_x, wy_s + ft_y, 0.008), 0.016, 0.016, mats["MetalDark"], segs=12)
    # Matte-black workstation frame (top, bottom, rear, right front intake mesh, interior motherboard backplate + dark glass window!)
    create_box("Homelab_Server_Bottom", col, (wx_s, wy_s, 0.024), (0.44, 0.28, 0.018), mats["ObsidianBlack"], bevel=0.004)
    create_box("Homelab_Server_Top", col, (wx_s, wy_s, 0.444), (0.44, 0.28, 0.018), mats["ObsidianBlack"], bevel=0.004)
    create_box("Homelab_Server_Back", col, (wx_s, wy_s + 0.132, 0.234), (0.44, 0.018, 0.42), mats["ObsidianBlack"], bevel=0.004)
    create_box("Homelab_Server_RearIO", col, (wx_s - 0.212, wy_s, 0.234), (0.018, 0.28, 0.42), mats["SteelAnthracite"], bevel=0.004)
    create_box("Homelab_Server_FrontMesh", col, (wx_s + 0.212, wy_s, 0.234), (0.020, 0.28, 0.42), mats["MetalDark"], bevel=0.004)
    # Front intake subtle power/disk LEDs + 3x front intake fan rings visible through dark mesh
    for fi_s, fz_s in enumerate((0.11, 0.23, 0.35)):
        create_cylinder(f"Homelab_Server_Fan_{fi_s}", col, (wx_s + 0.198, wy_s, fz_s), 0.052, 0.022, mats["SteelAnthracite"], segs=16, rot_deg=(0, 90, 0))
    create_box("Homelab_Server_PwrLED", col, (wx_s + 0.223, wy_s - 0.09, 0.41), (0.004, 0.016, 0.006), mats["FishingLampCool"])
    create_box("Homelab_Server_HDDLED", col, (wx_s + 0.223, wy_s - 0.06, 0.41), (0.004, 0.012, 0.006), mats["ChargeAmberLED"])
    # Server Workstation Motherboard + Dual-Tower CPU Cooler + 3x Stacked High-Power GPUs running inside!
    create_box("Homelab_Server_Mobo", col, (wx_s - 0.02, wy_s + 0.115, 0.238), (0.34, 0.010, 0.36), mats["SteelAnthracite"])
    create_box("Homelab_Server_CPUCooler", col, (wx_s - 0.05, wy_s + 0.04, 0.355), (0.11, 0.13, 0.11), mats["BambuAluminum"], bevel=0.005)
    create_box("Homelab_Server_PSUShroud", col, (wx_s - 0.11, wy_s + 0.02, 0.062), (0.18, 0.20, 0.068), mats["ObsidianBlack"], bevel=0.004)
    for gi, (gz_g, led_m) in enumerate([(0.245, mats["FishingLampCool"]), (0.185, mats["VRGear_LED"]), (0.125, mats["ChargeAmberLED"])]):
        # Thick dual-slot workstation GPU shroud + brushed aluminum backplate + copper heatpipes + glowing side status bar!
        create_box(f"Homelab_Server_GPU_{gi}_Body", col, (wx_s - 0.02, wy_s + 0.01, gz_g), (0.31, 0.135, 0.044), mats["RTXShroud"], bevel=0.004)
        create_box(f"Homelab_Server_GPU_{gi}_Backplate", col, (wx_s - 0.02, wy_s + 0.01, gz_g + 0.023), (0.31, 0.132, 0.004), mats["BambuAluminum"])
        create_box(f"Homelab_Server_GPU_{gi}_LED", col, (wx_s + 0.02, wy_s - 0.060, gz_g + 0.004), (0.11, 0.004, 0.009), led_m)
        create_cylinder(f"Homelab_Server_GPU_{gi}_Pipe", col, (wx_s - 0.02, wy_s - 0.058, gz_g - 0.010), 0.004, 0.26, mats["CopperPipe"], segs=8, rot_deg=(0, 90, 0))
        # Braided 12VHPWR power cable curving cleanly into GPU front edge
        create_tube_polyline(
            f"Homelab_Server_GPU_{gi}_Cable", col,
            [Vector((wx_s + 0.08, wy_s - 0.058, gz_g)), Vector((wx_s + 0.14, wy_s - 0.068, gz_g - 0.015)), Vector((wx_s + 0.15, wy_s + 0.04, 0.055))],
            0.0042, mats["ObsidianBlack"], segs=6,
        )
    # Dark Tinted Tempered Glass Viewing Window on Front (-Y) + 4 Corner Frame Rails
    create_box("Homelab_Server_Glass", col, (wx_s, wy_s - 0.136, 0.234), (0.41, 0.006, 0.39), mats["WashTowerGlass"])
    for fx_r in (-0.212, 0.212):
        create_box(f"Homelab_Server_FrameV_{fx_r:+.2f}", col, (wx_s + fx_r, wy_s - 0.136, 0.234), (0.016, 0.012, 0.42), mats["ObsidianBlack"])
    # 10GbE Ethernet cable linking Synology NAS <-> 3xGPU Workstation Server cleanly along floor baseboard
    create_tube_polyline(
        "Homelab_NAS_10GbE_Cable", col,
        [Vector((nx_s, ny_s + 0.115, 0.06)), Vector((nx_s + 0.06, ny_s + 0.18, 0.032)), Vector((wx_s - 0.21, wy_s + 0.14, 0.032)), Vector((wx_s - 0.21, wy_s + 0.04, 0.16))],
        0.0038, mats["TruckBlue"], segs=6,
    )

    # C) Slim 15.6" Portable USB-C Telemetry Monitor lying cleanly FLAT face-up on top of the 3xGPU Workstation Server (Z = 0.453..0.466)!
    pm_x, pm_y, pm_z = wx_s, wy_s, 0.453
    # Thin folded dark-charcoal magnetic smart folio mat resting flush on server top + slim anodized aluminum monitor body lying flat!
    create_box("Homelab_PortMon_Folio", col, (pm_x, pm_y, pm_z + 0.002), (0.354, 0.214, 0.004), mats["VRGear_Dark"], rot_deg=(0, 0, -4), bevel=0.001)
    create_box("Homelab_PortMon_Chassis", col, (pm_x, pm_y, pm_z + 0.0085), (0.346, 0.206, 0.009), mats["ObsidianBlack"], rot_deg=(0, 0, -4), bevel=0.0025)
    # Crisp upward-facing 16:10 GPU/NAS monitoring display quad lying flush on top bezel!
    create_top_decal_quad("Homelab_PortMon_Display", col, (pm_x, pm_y, pm_z + 0.0135), 0.324, 0.190, mats["HomelabScreen"], rot_z_deg=-4.0)
    # Slim USB-C video/power cable running cleanly from portable monitor left side down to workstation rear IO
    create_tube_polyline(
        "Homelab_PortMon_USBC", col,
        [Vector((pm_x - 0.173, pm_y + 0.02, pm_z + 0.009)), Vector((wx_s - 0.226, wy_s + 0.02, 0.44)), Vector((wx_s - 0.222, wy_s + 0.02, 0.24))],
        0.0028, mats["ObsidianBlack"], segs=6,
    )

    # Shift West PC Desk, Chair, Monitors, PC Tower, Quest 3, Toolbox & SlimeVR cleanly -1.10m to expanded West Wing!
    workbench_keep_prefixes = (
        "Workbench_", "JejuPoster_", "Pegboard_", "Tool_", "ESD_", "SlimeDIY_",
        "SlimeVR_", "DIY_", "Solder_", "Multimeter_", "Bambu_", "Parcel_",
        "VR_TouchPro_", "CC0_QuestPro_", "LG_Gram_", "Elec_", "Homelab_",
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

    # Simple-Is-Best Veranda Accessories (ZERO bulky mirror furniture blocking ocean view or foot traffic!)
    # 1. Slim Frameless VRChat Mirror Toggle UI Plates (mounted cleanly on wall by Veranda Window inside & on Veranda Wall outside!)
    create_box("VerandaWindow_MirrorUI_Frame", col, (-0.98, 2.778, 1.32), (0.34, 0.020, 0.44), mats["WoodDark"], bevel=0.004)
    create_box("VerandaWindow_MirrorUI_Backplate", col, (-0.98, 2.766, 1.32), (0.30, 0.010, 0.40), mats["MetalDark"])
    create_box("VerandaOutside_MirrorUI_Frame", col, (2.56, 2.942, 1.32), (0.34, 0.020, 0.44), mats["WoodDark"], bevel=0.004)
    create_box("VerandaOutside_MirrorUI_Backplate", col, (2.56, 2.954, 1.32), (0.30, 0.010, 0.40), mats["MetalDark"])

    # 2. Compact Matte-Black Outdoor Carbon Radiant Patio Heater tucked neatly in far-west eaves corner (-1.28, 3.26) — zero traffic obstruction!
    hx_p, hy_p = -1.28, 3.26
    create_cylinder("Veranda_Heater_Base", col, (hx_p, hy_p, 0.065), 0.145, 0.042, mats["ObsidianBlack"], segs=20)
    create_cylinder("Veranda_Heater_Body", col, (hx_p, hy_p, 0.56), 0.072, 0.96, mats["SteelAnthracite"], segs=20)
    create_cylinder("Veranda_Heater_Grille", col, (hx_p + 0.036, hy_p + 0.036, 0.62), 0.048, 0.62, mats["ObsidianBlack"], segs=16)
    create_cylinder("Veranda_Heater_GlowTube", col, (hx_p + 0.044, hy_p + 0.044, 0.62), 0.016, 0.56, mats["ChargeAmberLED"], segs=12)
    create_cylinder("Veranda_Heater_Cap", col, (hx_p, hy_p, 1.05), 0.080, 0.026, mats["ObsidianBlack"], segs=20)

    # 3. Minimalist Cordless Pedestal Breeze Fan tucked cleanly in far-east corner beside wall (3.12, 3.28) — zero traffic obstruction!
    fx_p, fy_p = 3.12, 3.28
    create_cylinder("Veranda_Fan_Base", col, (fx_p, fy_p, 0.058), 0.14, 0.028, mats["CeramicWhite"], segs=20)
    create_cylinder("Veranda_Fan_Stem", col, (fx_p, fy_p, 0.48), 0.014, 0.82, mats["BambuAluminum"], segs=14)
    create_cylinder("Veranda_Fan_Motor", col, (fx_p, fy_p, 0.90), 0.044, 0.095, mats["CeramicWhite"], segs=16, rot_deg=(78, 0, -28))
    create_cylinder("Veranda_Fan_GuardRim", col, (fx_p - 0.03, fy_p + 0.04, 0.91), 0.155, 0.048, mats["MetalDark"], segs=24, rot_deg=(78, 0, -28))
    create_cylinder("Veranda_Fan_Hub", col, (fx_p - 0.03, fy_p + 0.04, 0.91), 0.034, 0.026, mats["CeramicWhite"], segs=14, rot_deg=(78, 0, -28))

    # 4. Physically Sculpted, Organically Clustered Winter Eaves Icicles & Frozen Glaze Lip (`Veranda_Eaves_Icicles`)
    #    Natural-law water-drip formation: flared frozen root collars fused to an undulating eaves ice glaze lip,
    #    grouped around rafter & tile-valley drip points with multi-ring freeze ripples + rounded frozen droplet tips!
    bm_ice = bmesh.new()
    rng_ice = random.Random(7701)
    z_eave_lip = 2.215
    y_eave_lip = 4.775

    # 11 natural drip-point clusters aligned to veranda rafters (-1.50..-0.68..3.40) + mid-span tile valleys
    icicle_clusters = [
        -1.46, -1.06, -0.68, -0.24, 0.14, 0.56, 0.96, 1.42, 1.78, 2.58, 3.34
    ]

    # Irregular thin frozen glaze strip (`eaves ice lip`) hugging the timber drip edge & thickening at drip clusters
    lip_n = 48
    lip_rings = []
    for li in range(lip_n + 1):
        lx_i = -1.52 + (li / float(lip_n)) * 4.94
        # Thicken slightly near natural drip clusters, taper thin between them
        d_cl = min(abs(lx_i - cx_c) for cx_c in icicle_clusters)
        cl_w = math.exp(-(d_cl * d_cl) / 0.018)
        thick_y = 0.014 + 0.012 * cl_w + 0.003 * math.sin(lx_i * 19.0)
        drop_z = 0.016 + 0.024 * cl_w + 0.005 * abs(math.sin(lx_i * 13.7))
        ly_off = y_eave_lip + 0.006 * math.sin(lx_i * 7.3)
        ring_l = [
            bm_ice.verts.new((lx_i, ly_off - thick_y * 0.55, z_eave_lip + 0.014)),
            bm_ice.verts.new((lx_i, ly_off + thick_y * 0.65, z_eave_lip + 0.012)),
            bm_ice.verts.new((lx_i, ly_off + thick_y * 0.45, z_eave_lip - drop_z)),
            bm_ice.verts.new((lx_i, ly_off - thick_y * 0.35, z_eave_lip - drop_z * 0.85)),
        ]
        lip_rings.append(ring_l)
    for li in range(lip_n):
        r0, r1 = lip_rings[li], lip_rings[li + 1]
        for k in range(4):
            kn = (k + 1) % 4
            bm_ice.faces.new((r0[k], r1[k], r1[kn], r0[kn]))
    bm_ice.faces.new(list(reversed(lip_rings[0])))
    bm_ice.faces.new(lip_rings[-1])

    def add_sculpted_icicle(ix: float, iy: float, ih: float, r_root: float, phase: float):
        segs = 10
        # 8 vertical rings: flared root collar -> freeze-ring rippled tapered shaft -> neck -> rounded frozen droplet tip!
        t_profile = [
            (0.000, 1.48),  # Flared frozen root collar hugging eaves lip
            (0.075, 1.04),  # Upper collar blend
            (0.220, 0.84),  # Freeze-ripple 1
            (0.400, 0.65),  # Freeze-ripple 2
            (0.590, 0.47),  # Freeze-ripple 3
            (0.780, 0.30),  # Lower slender shaft
            (0.925, 0.16),  # Narrow neck just above droplet
            (0.978, 0.21),  # Frozen pendant water droplet bead swell!
        ]
        rings_i = []
        lean_x = rng_ice.uniform(-0.004, 0.004)
        lean_y = rng_ice.uniform(-0.003, 0.005)
        for ri, (tv, rf) in enumerate(t_profile):
            ripple = 1.0 + (0.15 * math.sin(tv * 24.0 + phase) if 0.15 <= tv <= 0.86 else 0.0)
            rad = max(0.0020, r_root * rf * ripple)
            rz = z_eave_lip + 0.006 - ih * tv
            cx_r = ix + lean_x * tv
            cy_r = iy + lean_y * tv
            ring_v = []
            for si in range(segs):
                ang = (si / float(segs)) * 2.0 * math.pi
                irreg = 1.0 + 0.08 * math.sin(ang * 3.0 + phase + ri * 0.7)
                ring_v.append(bm_ice.verts.new((cx_r + math.cos(ang) * rad * irreg, cy_r + math.sin(ang) * rad * irreg, rz)))
            rings_i.append(ring_v)
        for ri in range(len(rings_i) - 1):
            r0, r1 = rings_i[ri], rings_i[ri + 1]
            for si in range(segs):
                sn = (si + 1) % segs
                bm_ice.faces.new((r0[si], r0[sn], r1[sn], r1[si]))
        # Cap top collar + rounded frozen droplet tip vertex
        bm_ice.faces.new(list(reversed(rings_i[0])))
        v_tip = bm_ice.verts.new((ix + lean_x, iy + lean_y, z_eave_lip + 0.006 - ih))
        for si in range(segs):
            sn = (si + 1) % segs
            bm_ice.faces.new((rings_i[-1][si], rings_i[-1][sn], v_tip))

    for ci_idx, cx_c in enumerate(icicle_clusters):
        # 1 Hero main icicle (0.26..0.44m) at drip focal point
        add_sculpted_icicle(
            cx_c + rng_ice.uniform(-0.015, 0.015),
            y_eave_lip + rng_ice.uniform(-0.012, 0.012),
            rng_ice.uniform(0.26, 0.44),
            rng_ice.uniform(0.014, 0.021),
            ci_idx * 1.37,
        )
        # 1-2 shorter slender satellite icicles flanking the hero drip point (0.09..0.22m)
        n_sat = 2 if (ci_idx % 3 != 1) else 1
        for si_s in range(n_sat):
            sgn_s = -1.0 if si_s == 0 else 1.0
            sx_s = cx_c + sgn_s * rng_ice.uniform(0.038, 0.078)
            if -1.50 <= sx_s <= 3.40:
                add_sculpted_icicle(
                    sx_s,
                    y_eave_lip + rng_ice.uniform(-0.012, 0.012),
                    rng_ice.uniform(0.09, 0.22),
                    rng_ice.uniform(0.0085, 0.0135),
                    ci_idx * 2.1 + si_s * 3.1,
                )
        # 1-2 tiny frozen starter nubs (0.04..0.08m) along the cluster shoulder
        for ni_s in range(2 if ci_idx % 2 == 0 else 1):
            sgn_n = 1.0 if ni_s == 0 else -1.0
            nx_s = cx_c + sgn_n * rng_ice.uniform(0.095, 0.165)
            if -1.50 <= nx_s <= 3.40:
                add_sculpted_icicle(
                    nx_s,
                    y_eave_lip + rng_ice.uniform(-0.010, 0.010),
                    rng_ice.uniform(0.04, 0.08),
                    rng_ice.uniform(0.0055, 0.0095),
                    ci_idx * 0.9 + ni_s * 4.2,
                )

    bmesh.ops.recalc_face_normals(bm_ice, faces=bm_ice.faces)
    im_ice = bpy.data.meshes.new("Veranda_Eaves_Icicles")
    bm_ice.to_mesh(im_ice)
    bm_ice.free()
    o_ice = bpy.data.objects.new("Veranda_Eaves_Icicles", im_ice)
    o_ice.data.materials.append(mats["IcicleIce"])
    link_to_collection(o_ice, col)
    for p in o_ice.data.polygons:
        p.use_smooth = True
    add_uvs(o_ice)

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
            # Tabular porous Jeju volcanic basalt distortion (flattened top/bottom, organic smooth sides)
            n = 1.0 + 0.16 * math.sin(v.co.x * 3.7 + seed) * math.cos(v.co.y * 4.1 - seed) + r_loc.uniform(-0.08, 0.08)
            vz = max(-0.74, min(0.74, v.co.z))
            v.co = Vector((v.co.x * scale[0] * n, v.co.y * scale[1] * n, vz * scale[2] * n))
        mesh = bpy.data.meshes.new(f"BasaltStone_{stone_idx:03d}")
        bm.to_mesh(mesh)
        bm.free()
        obj = bpy.data.objects.new(f"BasaltStone_{stone_idx:03d}", mesh)
        obj.location = pos
        obj.rotation_euler = Euler((r_loc.uniform(-0.14, 0.14), r_loc.uniform(-0.14, 0.14), r_loc.uniform(0, 3.14)), "XYZ")
        obj.data.materials.append(mats["JejuBasalt"])
        link_to_collection(obj, col)
        for p in obj.data.polygons:
            p.use_smooth = True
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

    # Outdoor Basalt Stone Curb & Tidy Dark Pebble Strip strictly outside deck planks (Y = 5.06) — ZERO veranda weeds!
    create_box("Terrace_Planter_Curb", col, (0.95, 4.86, -0.02), (4.92, 0.08, 0.08), mats["WoodDark"], bevel=0.006)
    create_box("Terrace_Garden_Soil", col, (0.95, 5.06, -0.06), (4.90, 0.38, 0.10), mats["JejuBasalt"], uv_scale=0.6)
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

    # Authentic Layered Jeju Village Road Topology (NO artificial straight road shooting out from behind the house!)
    # 1) Narrow curved basalt-cobble Jeju Olle village alley (올레 돌담 골목길) running laterally from West village behind
    #    a foreground stone-walled buckwheat/camellia garden (Y=14..18), bending naturally NE around a blind basalt corner,
    #    and T-junctioning into the East-West Jeju Coastal Road (해안도로) at (11.8, 33.4)!
    def alley_xy(t: float):
        mt = 1.0 - t
        # Cubic Bezier: P0=(-24.0, 14.2) -> P1=(-10.5, 14.0) -> P2=(7.5, 20.5) -> P3=(11.8, 33.4)
        ax = (mt ** 3) * (-24.0) + 3 * (mt ** 2) * t * (-10.5) + 3 * mt * (t ** 2) * 7.5 + (t ** 3) * 11.8
        ay = (mt ** 3) * 14.2 + 3 * (mt ** 2) * t * 14.0 + 3 * mt * (t ** 2) * 20.5 + (t ** 3) * 33.4
        return ax, ay

    def coastal_road_y(x: float) -> float:
        return 32.8 + 1.35 * math.sin(x * 0.065)

    alley_samples = [alley_xy(i / 40.0) for i in range(41)]
    def is_on_jeju_road(px: float, py: float, pad_alley: float = 1.85, pad_coast: float = 2.65) -> bool:
        # Check East-West Coastal Road (해안도로)
        if abs(py - coastal_road_y(px)) < pad_coast and -46.0 <= px <= 46.0:
            return True
        # Check curved village Olle alley
        pad2 = pad_alley * pad_alley
        for ax, ay in alley_samples:
            dx_r = px - ax
            dy_r = py - ay
            if dx_r * dx_r + dy_r * dy_r < pad2:
                return True
        # Check short harbor slipway spur (from coastal road down to harbor slipway at x=1.8, y=33..41)
        if abs(px - 1.8) < 2.2 and 32.5 <= py <= 41.5:
            return True
        return False

    bm_lane = bmesh.new()
    # A) Winding Narrow Jeju Stone Village Alley (올레길, width = 2.1m)
    lane_steps = 36
    lane_rows = []
    for li in range(lane_steps):
        t = li / float(lane_steps - 1)
        lx, ly = alley_xy(t)
        t_n = min(1.0, t + 0.01)
        t_p = max(0.0, t - 0.01)
        tx_v, ty_v = alley_xy(t_n)[0] - alley_xy(t_p)[0], alley_xy(t_n)[1] - alley_xy(t_p)[1]
        tlen = max(1e-5, math.hypot(tx_v, ty_v))
        nx_v, ny_v = -ty_v / tlen, tx_v / tlen
        hw = 1.05
        p_l = (lx - nx_v * hw, ly - ny_v * hw)
        p_r = (lx + nx_v * hw, ly + ny_v * hw)
        lane_rows.append((
            bm_lane.verts.new((p_l[0], p_l[1], hill_z(p_l[0], p_l[1]) + 0.07)),
            bm_lane.verts.new((p_r[0], p_r[1], hill_z(p_r[0], p_r[1]) + 0.07)),
        ))
    for li in range(lane_steps - 1):
        bm_lane.faces.new((lane_rows[li][0], lane_rows[li][1], lane_rows[li + 1][1], lane_rows[li + 1][0]))

    # B) Authentic East-West Jeju Coastal Road (제주 해안도로, width = 4.2m hugging shoreline contour!)
    cr_steps = 44
    cr_rows = []
    for ci in range(cr_steps):
        cx_r = -46.0 + (ci / float(cr_steps - 1)) * 92.0
        cy_r = coastal_road_y(cx_r)
        dy_dx = 1.35 * 0.065 * math.cos(cx_r * 0.065)
        nlen = math.hypot(-dy_dx, 1.0)
        nx_c, ny_c = -dy_dx / nlen, 1.0 / nlen
        hw_c = 2.10
        pl_c = (cx_r - nx_c * hw_c, cy_r - ny_c * hw_c)
        pr_c = (cx_r + nx_c * hw_c, cy_r + ny_c * hw_c)
        cr_rows.append((
            bm_lane.verts.new((pl_c[0], pl_c[1], hill_z(pl_c[0], pl_c[1]) + 0.085)),
            bm_lane.verts.new((pr_c[0], pr_c[1], hill_z(pr_c[0], pr_c[1]) + 0.085)),
        ))
    for ci in range(cr_steps - 1):
        bm_lane.faces.new((cr_rows[ci][0], cr_rows[ci][1], cr_rows[ci + 1][1], cr_rows[ci + 1][0]))

    # C) Short Harbor Slipway Access Spur branching down from Coastal Road (X=1.8, Y=33.0 -> 41.0)
    sp_rows = []
    for si in range(9):
        sy_s = 33.2 + (si / 8.0) * 7.8
        sx_s = 1.8 - 0.15 * math.sin(si * 0.4)
        hw_s = 1.45
        sp_rows.append((
            bm_lane.verts.new((sx_s - hw_s, sy_s, hill_z(sx_s - hw_s, sy_s) + 0.07)),
            bm_lane.verts.new((sx_s + hw_s, sy_s, hill_z(sx_s + hw_s, sy_s) + 0.07)),
        ))
    for si in range(8):
        bm_lane.faces.new((sp_rows[si][0], sp_rows[si][1], sp_rows[si + 1][1], sp_rows[si + 1][0]))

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

    # =====================================================================
    # BATCHED VISTA KIT HELPER (keeps 450+ architectural & coastal details draw-call friendly!)
    # =====================================================================
    kit_bms: dict[str, bmesh.types.BMesh] = {}
    def kbm(mkey: str) -> bmesh.types.BMesh:
        if mkey not in kit_bms:
            kit_bms[mkey] = bmesh.new()
        return kit_bms[mkey]

    def kit_box(mkey: str, c, size, rot_deg=(0.0, 0.0, 0.0)):
        bm_k = kbm(mkey)
        rm = Euler((math.radians(rot_deg[0]), math.radians(rot_deg[1]), math.radians(rot_deg[2])), "XYZ").to_matrix().to_4x4()
        sm = Matrix.Diagonal((size[0], size[1], size[2], 1.0))
        tm = Matrix.Translation(Vector(c))
        bmesh.ops.create_cube(bm_k, size=1.0, matrix=tm @ rm @ sm)

    def kit_cyl(mkey: str, c, r1: float, h: float, segs: int = 10, rot_deg=(0.0, 0.0, 0.0), r2=None):
        bm_k = kbm(mkey)
        rm = Euler((math.radians(rot_deg[0]), math.radians(rot_deg[1]), math.radians(rot_deg[2])), "XYZ").to_matrix().to_4x4()
        tm = Matrix.Translation(Vector(c))
        bmesh.ops.create_cone(
            bm_k, cap_ends=True, cap_tris=False, segments=segs,
            radius1=r1, radius2=(r1 if r2 is None else r2), depth=h, matrix=tm @ rm,
        )

    def kit_ico(mkey: str, c, scale, subdiv: int = 1, rot_deg=(0.0, 0.0, 0.0)):
        bm_k = kbm(mkey)
        rm = Euler((math.radians(rot_deg[0]), math.radians(rot_deg[1]), math.radians(rot_deg[2])), "XYZ").to_matrix().to_4x4()
        sm = Matrix.Diagonal((scale[0], scale[1], scale[2], 1.0))
        tm = Matrix.Translation(Vector(c))
        bmesh.ops.create_icosphere(bm_k, subdivisions=subdiv, radius=1.0, matrix=tm @ rm @ sm)

    rng = random.Random(909)

    # =====================================================================
    # A. L-SHAPED JEJU HARBOR BASIN (포구), SLIPWAY (선착장), 44 TETRAPODS (테트라포드),
    #    HIGH-DETAIL LIGHTHOUSE & MOORED + NIGHT SQUID FISHING FLEET (갈치잡이 집어등 어선)!
    # =====================================================================
    lh_x, lh_y, lh_z = 16.5, 54.0, -6.55
    # Main seaward breakwater arm + shore-connected root arm forming a real L-harbor basin + crown wave wall!
    create_box("Jeju_Breakwater", col, (lh_x - 6.8, lh_y + 0.8, lh_z - 0.15), (15.5, 3.0, 1.85), mats["JejuBasalt"], rot_deg=(0, 0, -10), bevel=0.14)
    kit_box("ConcreteTTP", (lh_x - 6.6, lh_y + 1.85, lh_z + 0.85), (15.2, 0.65, 0.95), rot_deg=(0, 0, -10))
    # Root arm connecting breakwater cleanly back to basalt coast at (-1.5, 40.5)
    kit_box("JejuBasalt", (-0.1, 48.2, lh_z - 0.12), (2.8, 16.2, 1.90), rot_deg=(0, 0, -14))
    kit_box("ConcreteTTP", (-1.1, 48.2, lh_z + 0.80), (0.60, 15.8, 0.85), rot_deg=(0, 0, -14))
    # Sloped concrete/basalt harbor slipway (선착장) where the Olle-gil lane reaches the water!
    kit_box("ConcreteTTP", (1.8, 43.2, -6.55), (3.4, 5.2, 0.55), rot_deg=(-8, 0, -6))
    for st_i in range(5):
        kit_box("JejuBasalt", (3.6, 41.4 + st_i * 0.55, -5.85 - st_i * 0.18), (0.95, 0.52, 0.24))
    # 5 Harbor Mooring Bollards along breakwater inner quay
    for bi in range(5):
        bx_bol = 4.6 + bi * 2.55
        by_bol = 54.6 - bi * 0.44
        kit_cyl("ObsidianBlack", (bx_bol, by_bol, lh_z + 0.95), 0.14, 0.38, segs=10)
        kit_cyl("ObsidianBlack", (bx_bol, by_bol, lh_z + 1.16), 0.20, 0.08, segs=10)

    # 44 Coastal Harbor Concrete Tetrapods (테트라포드 TTP) tumbled along seaward breakwater face & lighthouse head!
    tet_dirs = [Vector((1, 1, 1)).normalized(), Vector((1, -1, -1)).normalized(), Vector((-1, 1, -1)).normalized(), Vector((-1, -1, 1)).normalized()]
    def add_tetrapod(tc, sc: float, r_eul):
        bm_t = kbm("ConcreteTTP")
        rm_base = Euler(r_eul, "XYZ").to_matrix().to_4x4()
        tm_base = Matrix.Translation(Vector(tc))
        for td in tet_dirs:
            q = Vector((0, 0, 1)).rotation_difference(td).to_matrix().to_4x4()
            off = Matrix.Translation(td * (0.48 * sc))
            bmesh.ops.create_cone(
                bm_t, cap_ends=True, cap_tris=False, segments=6,
                radius1=0.31 * sc, radius2=0.16 * sc, depth=0.96 * sc,
                matrix=tm_base @ rm_base @ off @ q,
            )
    # Prominent Visible Seaside Concrete Tetrapods (테트라포드 TTP) tumbled along BOTH the near coastal breakwater elbow/shoreline AND lighthouse head!
    for ti in range(24):
        row_t = ti % 2
        u_t = (ti // 2) / 11.0
        # Near-side coastal protection armor along breakwater elbow & seaward shoreline (directly visible from veranda!)
        tx_t = -5.5 + u_t * 21.5 + rng.uniform(-0.30, 0.30)
        ty_t = 44.5 + u_t * 10.5 - row_t * 1.45 + rng.uniform(-0.25, 0.25)
        if 3.0 < tx_t < 15.0 and 45.5 < ty_t < 53.0:
            ty_t += 5.5  # keep inner harbor boat basin open!
        tz_t = -6.38 - row_t * 0.28 + rng.uniform(-0.14, 0.24)
        add_tetrapod((tx_t, ty_t, tz_t), rng.uniform(0.95, 1.25), (rng.uniform(0, 6.28), rng.uniform(0, 6.28), rng.uniform(0, 6.28)))
    for ti in range(18):
        ang_h = -1.2 + (ti / 17.0) * 4.4
        rad_h = rng.uniform(2.1, 3.8)
        add_tetrapod((lh_x + math.cos(ang_h) * rad_h, lh_y + math.sin(ang_h) * rad_h, rng.uniform(-6.68, -6.05)), rng.uniform(0.92, 1.22), (rng.uniform(0, 6.28), rng.uniform(0, 6.28), rng.uniform(0, 6.28)))
    # Extra iconic seaside Tetrapod breakwater groin on the left coastal rocks (-11..-3, Y=41..46) clearly visible from veranda!
    for ti in range(14):
        tx_g = -12.5 + (ti % 7) * 1.55 + rng.uniform(-0.25, 0.25)
        ty_g = 41.2 + (ti // 7) * 1.55 + rng.uniform(-0.25, 0.25)
        add_tetrapod((tx_g, ty_g, rng.uniform(-6.55, -6.02)), rng.uniform(0.98, 1.24), (rng.uniform(0, 6.28), rng.uniform(0, 6.28), rng.uniform(0, 6.28)))

    # Upgraded Iconic Jeju Red-and-White Lighthouse (Gallery Railing + 6 Lantern Mullions + Lens Core + Ladder + Door + Lightning Rod!)
    create_cylinder("Jeju_Lighthouse_Base", col, (lh_x, lh_y, lh_z + 1.25), 1.32, 1.9, mats["JejuBasalt"], segs=16)
    kit_box("ObsidianBlack", (lh_x - 0.95, lh_y - 0.85, lh_z + 1.25), (0.62, 0.16, 1.38), rot_deg=(0, 0, -45))
    create_cylinder("Jeju_Lighthouse_ShaftA", col, (lh_x, lh_y, lh_z + 3.65), 1.02, 3.0, mats["CeramicWhite"], segs=18, radius2=0.80)
    create_cylinder("Jeju_Lighthouse_Stripe", col, (lh_x, lh_y, lh_z + 5.85), 0.80, 1.55, mats["CamelliaRed"], segs=18, radius2=0.70)
    create_cylinder("Jeju_Lighthouse_Gallery", col, (lh_x, lh_y, lh_z + 6.72), 1.04, 0.22, mats["ObsidianBlack"], segs=18)
    # Gallery safety handrail (12 posts + top ring)
    for gi in range(12):
        ag = gi * (2.0 * math.pi / 12.0)
        kit_cyl("ObsidianBlack", (lh_x + math.cos(ag) * 0.96, lh_y + math.sin(ag) * 0.96, lh_z + 7.22), 0.024, 0.86, segs=6)
    rail_pts = [Vector((lh_x + math.cos(k * 2.0 * math.pi / 16.0) * 0.96, lh_y + math.sin(k * 2.0 * math.pi / 16.0) * 0.96, lh_z + 7.64)) for k in range(16)]
    create_tube_polyline("Jeju_Lighthouse_RailTop", col, rail_pts, 0.026, mats["ObsidianBlack"], segs=6, closed=True)
    # Lantern room: outer dark glass shell + 6 structural mullions + bright inner Fresnel lens core!
    create_cylinder("Jeju_Lighthouse_LanternGlass", col, (lh_x, lh_y, lh_z + 7.38), 0.62, 1.12, mats["GlassClear"], segs=14)
    create_cylinder("Jeju_Lighthouse_Beacon", col, (lh_x, lh_y, lh_z + 7.38), 0.38, 0.88, mats["FishingLampWarm"], segs=14)
    for mi in range(6):
        am = mi * (math.pi / 3.0)
        kit_cyl("ObsidianBlack", (lh_x + math.cos(am) * 0.63, lh_y + math.sin(am) * 0.63, lh_z + 7.38), 0.032, 1.15, segs=6)
    create_cylinder("Jeju_Lighthouse_Dome", col, (lh_x, lh_y, lh_z + 8.15), 0.72, 0.64, mats["CamelliaRed"], segs=16, radius2=0.10)
    kit_cyl("ObsidianBlack", (lh_x, lh_y, lh_z + 8.85), 0.022, 0.95, segs=6)
    # External steel maintenance ladder up the lighthouse shaft
    for lx_l in (-0.18, 0.18):
        kit_cyl("MetalDark", (lh_x + lx_l, lh_y - 0.92, lh_z + 4.35), 0.022, 4.6, segs=6, rot_deg=(-4, 0, 0))
    for ri in range(10):
        kit_cyl("MetalDark", (lh_x, lh_y - 0.94 + ri * 0.028, lh_z + 2.35 + ri * 0.44), 0.016, 0.38, segs=6, rot_deg=(0, 90, 0))

    # 3 Detailed Moored Korean Harbor Fishing Boats (어선) tucked peacefully inside our L-Harbor Basin!
    def build_detailed_fishing_boat(bname: str, bx_b: float, by_b: float, byaw: float, sc: float = 1.0, night_fleet: bool = False):
        br = math.radians(byaw)
        cb, sb = math.cos(br), math.sin(br)
        def bpt(lx, ly, lz):
            return (bx_b + (lx * cb - ly * sb) * sc, by_b + (lx * sb + ly * cb) * sc, -6.78 + lz * sc)
        # Sculpted tapered hull (main white body + pointed bow + blue sheer band + red waterline stripe)
        kit_box("CeramicWhite", bpt(0.0, 0.0, 0.34), (3.6 * sc, 1.35 * sc, 0.68 * sc), rot_deg=(0, 0, byaw))
        kit_cyl("CeramicWhite", bpt(2.05, 0.0, 0.44), 0.68 * sc, 1.25 * sc, segs=6, rot_deg=(0, 82, byaw), r2=0.06 * sc)
        kit_box("TruckBlue", bpt(0.0, 0.0, 0.66), (3.72 * sc, 1.40 * sc, 0.14 * sc), rot_deg=(0, 0, byaw))
        kit_box("CamelliaRed", bpt(0.0, 0.0, 0.06), (3.55 * sc, 1.32 * sc, 0.16 * sc), rot_deg=(0, 0, byaw))
        # Aft wheelhouse cabin + dark window band + roof overhang + mast & cross spar
        kit_box("CeramicWhite", bpt(-0.65, 0.0, 1.12), (1.28 * sc, 1.02 * sc, 0.96 * sc), rot_deg=(0, 0, byaw))
        kit_box("ObsidianBlack", bpt(-0.52, 0.0, 1.26), (1.16 * sc, 1.06 * sc, 0.34 * sc), rot_deg=(0, 0, byaw))
        kit_box("TruckBlue", bpt(-0.65, 0.0, 1.64), (1.52 * sc, 1.18 * sc, 0.10 * sc), rot_deg=(0, 0, byaw))
        kit_cyl("MetalDark", bpt(-0.35, 0.0, 2.35), 0.036 * sc, 1.85 * sc, segs=6)
        kit_cyl("MetalDark", bpt(-0.35, 0.0, 2.75), 0.025 * sc, 1.45 * sc, segs=6, rot_deg=(90, 0, byaw))
        if not night_fleet:
            # Moored harbor boat props: bright orange buoys & deck glow
            for bu_x in (-1.35, 0.55, 1.25):
                kit_ico("OrangeAccent", bpt(bu_x, 0.72, 0.55), (0.16 * sc, 0.16 * sc, 0.16 * sc), subdiv=1)
            kit_ico("FishingLampWarm", bpt(-0.35, 0.0, 3.25), (0.12 * sc, 0.12 * sc, 0.12 * sc), subdiv=1)
        else:
            # Iconic Jeju Night Squid/Hairtail Fishing Boat (갈치잡이 집어등 어선):
            # Delicate overhead lamp boom strung with 6 crisp alternating warm/cool star-like metal-halide bulbs!
            kit_cyl("MetalDark", bpt(0.20, 0.0, 2.35), 0.022 * sc, 3.6 * sc, segs=6, rot_deg=(0, 90, byaw))
            n_bulbs = 6
            for li in range(n_bulbs):
                lx_b = -1.45 + li * (3.1 / float(n_bulbs - 1))
                lmat = "FishingLampWarm" if (li % 2 == 0) else "FishingLampCool"
                kit_ico(lmat, bpt(lx_b, 0.0, 2.25), (0.115 * sc, 0.115 * sc, 0.115 * sc), subdiv=1)
            # Animated vertical shimmer reflection strip trailing from the boat toward the veranda (-Y) on the ocean surface!
            ref_len = 7.5 + (by_b - 75.0) * 0.14
            ref_w = 0.90 + (by_b - 75.0) * 0.012
            bm_r = bmesh.new()
            v0 = bm_r.verts.new((bx_b - ref_w * 0.5, by_b - 0.5, -6.75))
            v1 = bm_r.verts.new((bx_b + ref_w * 0.5, by_b - 0.5, -6.75))
            v2 = bm_r.verts.new((bx_b + ref_w * 0.28, by_b - 0.5 - ref_len, -6.75))
            v3 = bm_r.verts.new((bx_b - ref_w * 0.28, by_b - 0.5 - ref_len, -6.75))
            f = bm_r.faces.new((v0, v1, v2, v3))
            uv_l = bm_r.loops.layers.uv.new("UVMap")
            uvs_r = [(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)]
            for lp, uv_c in zip(f.loops, uvs_r):
                lp[uv_l].uv = uv_c
            rm_o = bpy.data.meshes.new(f"{bname}_WaterReflect")
            bm_r.to_mesh(rm_o)
            bm_r.free()
            ro = bpy.data.objects.new(f"{bname}_WaterReflect", rm_o)
            ro.data.materials.append(mats["BoatWaterReflect"])
            link_to_collection(ro, col)

    # 3 Moored Harbor Boats inside L-basin
    for mi, (mbx, mby, myaw) in enumerate([(7.5, 49.0, -8), (11.2, 50.4, -12), (14.2, 48.2, -22)]):
        build_detailed_fishing_boat(f"Jeju_HarborBoat_{mi}", mbx, mby, myaw, sc=0.88, night_fleet=False)

    # 8 Independent Movable Far-Horizon Jeju Night Fishing Boats (Jeju_NightFleet_0..7):
    # Positioned far out (Y = 148..204m) so at night hulls vanish into the dark ocean leaving star-like 집어등 lights + water shimmer!
    # In Unity (JejuTimeWeatherController), they sail out around sunset, anchor far out glowing at night, and move away & vanish in daytime!
    night_boats = [
        (-54.0, 148.0, 12, 0.62),
        (-26.0, 162.0, -16, 0.64),
        (-4.0,  176.0, 8,  0.66),
        (19.0,  156.0, -20, 0.62),
        (42.0,  182.0, 14, 0.68),
        (-40.0, 192.0, 20, 0.70),
        (8.0,   202.0, -10, 0.72),
        (64.0,  168.0, -14, 0.66),
    ]
    for ni, (nbx, nby, nyaw, nsc) in enumerate(night_boats):
        root_nf = bpy.data.objects.new(f"Jeju_NightFleet_{ni}", None)
        root_nf.location = (nbx, nby, -6.78)
        col.objects.link(root_nf)
        br = math.radians(nyaw)
        cb, sb = math.cos(br), math.sin(br)
        def nfpt(lx, ly, lz):
            return ((lx * cb - ly * sb) * nsc, (lx * sb + ly * cb) * nsc, lz * nsc)
        # Compact low-profile dark-slate hull & cabin (subtly visible at dusk/dawn, melts into night sea at 150-200m!)
        bm_h = bmesh.new()
        rm_h = Euler((0.0, 0.0, br), "XYZ").to_matrix().to_4x4()
        bmesh.ops.create_cube(bm_h, size=1.0, matrix=Matrix.Translation(Vector(nfpt(0, 0, 0.28))) @ rm_h @ Matrix.Diagonal((3.4 * nsc, 1.15 * nsc, 0.56 * nsc, 1.0)))
        bmesh.ops.create_cube(bm_h, size=1.0, matrix=Matrix.Translation(Vector(nfpt(-0.55, 0, 0.86))) @ rm_h @ Matrix.Diagonal((1.05 * nsc, 0.82 * nsc, 0.68 * nsc, 1.0)))
        hm = bpy.data.meshes.new(f"Jeju_NightFleet_{ni}_Hull")
        bm_h.to_mesh(hm)
        bm_h.free()
        ho = bpy.data.objects.new(f"Jeju_NightFleet_{ni}_Hull", hm)
        ho.data.materials.append(mats["SteelAnthracite"])
        ho.parent = root_nf
        link_to_collection(ho, col)
        add_uvs(ho)

        # Crisp pinpoint star-like 집어등 (warm & cool metal-halide bulb cluster floating on the far horizon!)
        bm_lw = bmesh.new()
        bm_lc = bmesh.new()
        for li in range(5):
            lx_b = -1.25 + li * 0.625
            tgt_l = bm_lw if (li % 2 == 0) else bm_lc
            bmesh.ops.create_icosphere(
                tgt_l, subdivisions=1, radius=1.0,
                matrix=Matrix.Translation(Vector(nfpt(lx_b, 0.0, 1.72))) @ Matrix.Diagonal((0.26 * nsc, 0.26 * nsc, 0.26 * nsc, 1.0)),
            )
        for tag_l, bm_l, mat_l in [("Warm", bm_lw, mats["FishingLampWarm"]), ("Cool", bm_lc, mats["FishingLampCool"])]:
            lm = bpy.data.meshes.new(f"Jeju_NightFleet_{ni}_Lamps{tag_l}")
            bm_l.to_mesh(lm)
            bm_l.free()
            lo = bpy.data.objects.new(f"Jeju_NightFleet_{ni}_Lamps{tag_l}", lm)
            lo.data.materials.append(mat_l)
            lo.parent = root_nf
            link_to_collection(lo, col)
            add_uvs(lo)

        # Shimmering vertical starlight reflection strip trailing toward veranda (-Y) on the night ocean!
        ref_len = 14.0 + (nby - 145.0) * 0.16
        ref_w = 1.35 + (nby - 145.0) * 0.014
        bm_r = bmesh.new()
        v0 = bm_r.verts.new((-ref_w * 0.5, -0.4, 0.04))
        v1 = bm_r.verts.new((ref_w * 0.5, -0.4, 0.04))
        v2 = bm_r.verts.new((ref_w * 0.24, -0.4 - ref_len, 0.04))
        v3 = bm_r.verts.new((-ref_w * 0.24, -0.4 - ref_len, 0.04))
        fr = bm_r.faces.new((v0, v1, v2, v3))
        uv_l = bm_r.loops.layers.uv.new("UVMap")
        for lp, uv_c in zip(fr.loops, [(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)]):
            lp[uv_l].uv = uv_c
        rm_o = bpy.data.meshes.new(f"Jeju_NightFleet_{ni}_WaterReflect")
        bm_r.to_mesh(rm_o)
        bm_r.free()
        ro = bpy.data.objects.new(f"Jeju_NightFleet_{ni}_WaterReflect", rm_o)
        ro.data.materials.append(mats["BoatWaterReflect"])
        ro.parent = root_nf
        link_to_collection(ro, col)

    # =====================================================================
    # B. SCULPTED VOLCANIC OREUMS WITH CRATER RIMS & DENSE FOREST CANOPY SILHOUETTES
    #    (Oreum_Right moved to (112, 60) -> Center-to-East 0°–50° Ocean Horizon WIDE OPEN!)
    # =====================================================================
    oreum_specs = [
        ("Oreum_Left",    (-58.0, 98.0, -8.5),  (46.0, 25.0, 22.5), False),
        ("Oreum_FarLeft", (-108.0, 124.0, -9.2), (54.0, 28.0, 26.5), False),
        ("Oreum_Right",   (112.0, 60.0, -9.0),  (42.0, 26.0, 21.0), True),  # Seongsan-style tuff cone on far east flank!
    ]
    bm_oreum_pines = bmesh.new()
    for idx, (oname, opos, osc, is_tuff) in enumerate(oreum_specs):
        o_obj = create_sphere(oname, col, opos, (1.0, 1.0, 1.0), mats["OreumFar"], subdiv=4, smooth=True)
        for v in o_obj.data.vertices:
            ang_v = math.atan2(v.co.y, v.co.x)
            r_xy = math.hypot(v.co.x, v.co.y)
            crater = (0.24 if is_tuff else 0.18) * math.exp(-r_xy * r_xy * 12.0) if v.co.z > 0.30 else 0.0
            gullies = (0.14 if is_tuff else 0.08) * (abs(math.sin(ang_v * (9.0 if is_tuff else 6.0) + idx)) ** 1.8) * r_xy
            ridge = 0.10 * math.sin(v.co.x * 5.8 + idx * 1.4) * math.cos(v.co.y * 4.8 - idx)
            vz = max(0.0, v.co.z - crater - gullies * 0.25)
            v.co = Vector((v.co.x * osc[0] * (1.0 + ridge), v.co.y * osc[1] * (1.0 + ridge), vz * osc[2]))
        o_obj.data.update()
        add_uvs(o_obj, box_scale=0.045)
        # Low-profile multi-tier tapered Jeju coastal pine (곰솔) canopy silhouettes along Oreum flanks & ridge
        # (2 stacked irregular 7-sided conifer tiers seated snugly on the volcanic surface — ZERO bloated potato lumps!)
        def add_oreum_pine_tier(cx_p: float, cy_p: float, cz_p: float, r_bot: float, r_top: float, th_p: float, rot_p: float, seed_p: int):
            segs = 7
            v_bot = []
            v_top = []
            for si in range(segs):
                a_s = rot_p + (si / float(segs)) * 2.0 * math.pi
                jb = 1.0 + 0.16 * math.sin(si * 2.7 + seed_p * 1.3)
                jt = 1.0 + 0.14 * math.cos(si * 3.1 - seed_p * 0.9)
                v_bot.append(bm_oreum_pines.verts.new((cx_p + math.cos(a_s) * r_bot * jb, cy_p + math.sin(a_s) * r_bot * jb, cz_p)))
                v_top.append(bm_oreum_pines.verts.new((cx_p + math.cos(a_s) * r_top * jt, cy_p + math.sin(a_s) * r_top * jt, cz_p + th_p)))
            for si in range(segs):
                sn = (si + 1) % segs
                bm_oreum_pines.faces.new((v_bot[si], v_bot[sn], v_top[sn], v_top[si]))
            v_apex = bm_oreum_pines.verts.new((cx_p, cy_p, cz_p + th_p * 1.18))
            for si in range(segs):
                sn = (si + 1) % segs
                bm_oreum_pines.faces.new((v_top[si], v_top[sn], v_apex))

        oreum_tiers = [
            (28, 0.62, 0.95, 1.55, 2.40),  # Lower flank dense pine forest apron
            (26, 0.34, 0.68, 1.40, 2.15),  # Mid slope overlapping conifer canopy
            (18, 0.14, 0.42, 1.25, 1.85),  # Upper ridge & crater-rim jagged low-profile treeline
        ]
        for tier_i, (tier_n, pr_lo, pr_hi, rs_lo, rs_hi) in enumerate(oreum_tiers):
            for pi in range(tier_n):
                t_frac = (pi + rng.uniform(0.15, 0.85)) / float(tier_n)
                if opos[0] < 0:
                    pa = -2.85 + t_frac * 3.65  # Veranda-facing south/east & west skyline of Oreum_Left/FarLeft
                else:
                    pa = 1.45 + t_frac * 3.70   # Veranda-facing west/south & north skyline of Oreum_Right
                pr = rng.uniform(pr_lo, pr_hi)
                ux = math.cos(pa) * pr
                uy = math.sin(pa) * pr
                uz = math.sqrt(max(0.02, 1.0 - pr * pr))
                crater_p = (0.24 if is_tuff else 0.18) * math.exp(-pr * pr * 12.0) if uz > 0.30 else 0.0
                gullies_p = (0.14 if is_tuff else 0.08) * (abs(math.sin(pa * (9.0 if is_tuff else 6.0) + idx)) ** 1.8) * pr
                ridge_p = 0.10 * math.sin(ux * 5.8 + idx * 1.4) * math.cos(uy * 4.8 - idx)
                vz_p = max(0.0, uz - crater_p - gullies_p * 0.25)
                px_p = opos[0] + ux * osc[0] * (1.0 + ridge_p)
                py_p = opos[1] + uy * osc[1] * (1.0 + ridge_p)
                pz_p = opos[2] + vz_p * osc[2] - 0.45
                r_b = rng.uniform(rs_lo, rs_hi)
                rot_p = rng.uniform(0.0, 6.28)
                h1 = r_b * rng.uniform(0.76, 0.96)
                h2 = r_b * rng.uniform(0.62, 0.80)
                add_oreum_pine_tier(px_p, py_p, pz_p, r_b, r_b * 0.44, h1, rot_p, pi * 13 + tier_i)
                add_oreum_pine_tier(px_p + rng.uniform(-0.22, 0.22), py_p + rng.uniform(-0.22, 0.22), pz_p + h1 * 0.62, r_b * 0.68, r_b * 0.14, h2, rot_p + 0.55, pi * 29 + tier_i)
    bmesh.ops.recalc_face_normals(bm_oreum_pines, faces=bm_oreum_pines.faces)
    op_m = bpy.data.meshes.new("Jeju_Oreum_RimForest")
    bm_oreum_pines.to_mesh(op_m)
    bm_oreum_pines.free()
    op_o = bpy.data.objects.new("Jeju_Oreum_RimForest", op_m)
    op_o.data.materials.append(mats["FoliageDark"])
    link_to_collection(op_o, col)
    for p in op_o.data.polygons:
        p.use_smooth = True
    add_uvs(op_o, box_scale=0.2)

    # Distant Volcanic Offshore Islet (제주 섶섬/비양도 스타일 작은 섬) framing far east sea without blocking horizon!
    islet = create_sphere("Jeju_Offshore_Islet", col, (48.0, 178.0, -7.2), (10.5, 6.2, 4.4), mats["OreumFar"], subdiv=2, smooth=True)
    for v in islet.data.vertices:
        v.co.z = max(0.0, v.co.z)
    islet.data.update()

    # =====================================================================
    # VILLAGE HOUSE SPECS & CLEAN FOOTPRINT EXCLUSION HELPER
    # (Defined ahead of meadows/shrubs so grass wraps naturally AROUND every house, yard & shop with ZERO clipping!)
    # =====================================================================
    modern_jeju_houses = [
        (-16.5, 15.5, "modern_villa", 14.0, mats["RoofTile_Dark"]),      # 0: Left foreground Modern Villa/Cafe (with solar panels)
        (-25.5, 25.0, "doljip", 8.0, mats["RoofTile_Dark"]),             # 1: Left mid Basalt Dol-Jip
        (-15.0, 29.5, "rural_tin", 18.0, mats["RoofTile_Blue"]),         # 2: Left coastal Blue-Roof Cement Farmhouse + Solar + Greenhouse
        (-28.0, 38.0, "modern_2f", 12.0, mats["RoofTile_Dark"]),         # 3: Far-left 2F Modern Jeju Pension + Solar
        (-6.2, 23.5, "jeju_cement", -12.0, mats["RoofTile_Blue"]),       # 4: Mid-left Authentic Modern Jeju Cement & Corrugated Panel-Roof House (시멘트 + 팔레트 지붕!)
        (20.5, 16.0, "modern_2f", -16.0, mats["RoofTile_Dark"]),         # 5: Right foreground 2F Coastal Pension + Solar
        (28.5, 24.5, "modern_villa", -20.0, mats["RoofTile_Dark"]),      # 6: Right mid Modern White Cube Jeju Cafe + Solar
        (19.5, 30.5, "rural_tin", -10.0, mats["RoofTile_Green"]),        # 7: Right coastal Sage-Green Cement Farmhouse + Solar + Citrus Crates
        (33.5, 36.0, "doljip", -14.0, mats["RoofTile_Dark"]),            # 8: Far-right ridge Basalt Dol-Jip
        (-36.0, 17.0, "rural_tin", 22.0, mats["RoofTile_Orange"]),       # 9: Outer-left meadow cement farmhouse
        (-22.5, 19.5, "modern_villa", 16.0, mats["RoofTile_Dark"]),      # 10: Extra West Village Modern Jeju Villa + Solar
        (25.5, 19.0, "rural_tin", -12.0, mats["RoofTile_Blue"]),         # 11: Extra East Village Coastal Cement Cottage + Solar
        (-19.5, 25.5, "modern_villa", 14.0, mats["RoofTile_Dark"]),      # 12: Mid-West Cozy Village Residence + Solar (keeps East 24h Convenience Store wide open!)
    ]

    # Precomputed oriented bounding boxes (cx, cy, cos_yaw, sin_yaw, lx_min, lx_max, ly_min, ly_max) for every building
    building_exclusions = []
    for hx_e, hy_e, st_e, yaw_e, _ in modern_jeju_houses:
        r_e = math.radians(yaw_e)
        ce, se = math.cos(r_e), math.sin(r_e)
        if st_e == "modern_villa":
            building_exclusions.append((hx_e, hy_e, ce, se, -4.4, 4.4, -4.4, 3.1))
        elif st_e == "modern_2f":
            building_exclusions.append((hx_e, hy_e, ce, se, -4.1, 4.2, -4.5, 3.0))
        elif st_e == "jeju_cement":
            building_exclusions.append((hx_e, hy_e, ce, se, -4.5, 4.1, -4.3, 2.8))
        elif st_e == "doljip":
            building_exclusions.append((hx_e, hy_e, ce, se, -4.7, 3.8, -4.4, 2.7))
        else:  # rural_tin (+ side water tank & arched citrus greenhouse!)
            building_exclusions.append((hx_e, hy_e, ce, se, -4.5, 7.6, -3.1, 3.9))
    # 24h Convenience Store (15.4, 24.8, yaw=-12) & Local Neighborhood Mart (-12.4, 21.8, yaw=14)
    for sx_e, sy_e, syaw_e, xlo, xhi, ylo, yhi in [
        (15.4, 24.8, -12.0, -4.4, 4.4, -4.4, 3.2),
        (-12.4, 21.8, 14.0, -3.8, 3.8, -3.5, 2.9),
    ]:
        r_e = math.radians(syaw_e)
        building_exclusions.append((sx_e, sy_e, math.cos(r_e), math.sin(r_e), xlo, xhi, ylo, yhi))

    def is_near_house(px: float, py: float, pad: float = 0.45) -> bool:
        # Keep main JejuCozyLoft house, veranda & walled courtyard completely clear
        if -8.4 - pad <= px <= 9.2 + pad and py <= 6.35 + pad:
            return True
        for cx_e, cy_e, ce, se, xlo, xhi, ylo, yhi in building_exclusions:
            dx_e = px - cx_e
            dy_e = py - cy_e
            lx = dx_e * ce + dy_e * se
            ly = -dx_e * se + dy_e * ce
            if (xlo - pad) <= lx <= (xhi + pad) and (ylo - pad) <= ly <= (yhi + pad):
                return True
        # Keep parked vehicles, bus stop & Haenyeo bulteok clear
        if (abs(px - (-8.2)) < 3.5 + pad and abs(py - 12.6) < 2.3 + pad):
            return True
        if (abs(px - (-0.4)) < 2.8 + pad and abs(py - 21.2) < 2.6 + pad):
            return True
        if (abs(px - 4.2) < 3.6 + pad and abs(py - 30.6) < 2.3 + pad):
            return True
        if (abs(px - 15.2) < 2.9 + pad and abs(py - 19.8) < 2.2 + pad):
            return True
        if (abs(px - 16.4) < 3.0 + pad and abs(py - 31.2) < 2.6 + pad):
            return True
        if math.hypot(px - 4.2, py - 39.2) < 2.4 + pad:
            return True
        return False

    # =====================================================================
    # C. LUSH KNEE-HIGH CALM JEJU GRASS & REED MEADOW (제주 잔잔한 풀밭·갈대밭) + COASTAL HILL SHRUBS!
    #    (Continuous soft knee-high interlocking meadow carpet across ALL visible fields & flanks -> ZERO bald slopes!)
    # =====================================================================
    # Photographic alpha-cutout crossed foliage cards (Jeju_Reed_Cards): wider interlocking knee-high tufts
    # with exact [0,0]..[1,1] UVs (v=0 contour-rooted into hill_z(px,py)-0.04, v=1 = soft swaying grass/reed tips)
    # -> drives JejuFoliageWind.shader root-locked gentle sway + backlit subsurface translucency.
    bm_reed_cards = bmesh.new()
    reed_uv = bm_reed_cards.loops.layers.uv.verify()

    def add_reed_card_tuft(fx: float, fy: float, fz: float, h: float, n_cards: int, segs_v: int, wind_ang: float):
        base_rot = rng.uniform(0.0, math.pi)
        for ci in range(n_cards):
            ca = base_rot + ci * (math.pi / n_cards) + rng.uniform(-0.16, 0.16)
            dx_c, dy_c = math.cos(ca), math.sin(ca)
            nx_c, ny_c = -dy_c, dx_c
            # Wide knee-high interlocking meadow cards so adjacent tufts blend into a soft continuous carpet!
            w_half = h * rng.uniform(0.95, 1.35)
            cup = h * rng.uniform(0.04, 0.09) * (1.0 if rng.random() < 0.5 else -1.0)
            lean = h * rng.uniform(0.05, 0.13)
            lx_c = math.cos(wind_ang + rng.uniform(-0.25, 0.25)) * lean
            ly_c = math.sin(wind_ang + rng.uniform(-0.25, 0.25)) * lean
            # Sample terrain height at the 3 horizontal card anchors so wide cards hug hillsides with ZERO floating edges
            col_z0 = [
                hill_z(fx + dx_c * s_u * w_half * 0.88, fy + dy_c * s_u * w_half * 0.88) - 0.04
                for s_u in (-1.0, 0.0, 1.0)
            ]
            rows = []
            for k in range(segs_v + 1):
                v_t = k / float(segs_v)
                bend = v_t * v_t
                row = []
                for col_i, u_t in enumerate((0.0, 0.5, 1.0)):
                    s_u = (u_t - 0.5) * 2.0
                    spread = w_half * (0.88 + 0.12 * v_t)
                    cupped = cup * (s_u * s_u) * (0.30 + 0.70 * v_t)
                    px = fx + dx_c * s_u * spread + nx_c * cupped + lx_c * bend
                    py = fy + dy_c * s_u * spread + ny_c * cupped + ly_c * bend
                    cz = col_z0[col_i] + h * v_t
                    row.append(bm_reed_cards.verts.new((px, py, cz)))
                rows.append(row)
            for k in range(segs_v):
                v0_t, v1_t = k / float(segs_v), (k + 1) / float(segs_v)
                for j, (u0_t, u1_t) in enumerate(((0.0, 0.5), (0.5, 1.0))):
                    f_c = bm_reed_cards.faces.new((rows[k][j], rows[k][j + 1], rows[k + 1][j + 1], rows[k + 1][j]))
                    f_c.smooth = True
                    for loop, uv in zip(f_c.loops, ((u0_t, v0_t), (u1_t, v0_t), (u1_t, v1_t), (u0_t, v1_t))):
                        loop[reed_uv].uv = uv

    reed_meadow_plots = [
        (-14.5, 11.5, 6.0, 14.2, 0.72),    # 0: Foreground terrace beyond courtyard wall (lush knee-high grass carpet!)
        (-24.0, -0.5, 15.2, 30.5, 0.85),   # 1: West rolling coastal meadow
        (0.5, 17.5, 15.5, 30.5, 0.82),     # 2: Center-East coastal meadow between alley & coastal road
        (8.8, 38.0, 2.5, 34.5, 0.96),      # 3: East open hill flank right up to courtyard stone wall (ZERO bare green slope!)
        (-38.0, -8.5, 2.5, 34.0, 1.08),    # 4: West outer hill flank right up to courtyard stone wall
    ]
    for plot_i, (x0, x1, y0, y1, row_sp) in enumerate(reed_meadow_plots):
        y_cur = y0
        while y_cur <= y1:
            x_cur = x0 + rng.uniform(0.0, row_sp * 0.55)
            while x_cur <= x1:
                fx = x_cur + rng.uniform(-0.26, 0.26)
                fy = y_cur + rng.uniform(-0.24, 0.24)
                x_cur += row_sp
                # Avoid double-stacking where flank plots meet inner plots
                if plot_i == 3 and ((fx <= 11.5 and 6.0 <= fy <= 14.2) or (fx <= 17.5 and 15.5 <= fy <= 30.5)):
                    continue
                if plot_i == 4 and ((fx >= -14.5 and 6.0 <= fy <= 14.2) or (fx >= -24.0 and 15.2 <= fy <= 30.5)):
                    continue
                if is_on_jeju_road(fx, fy, pad_alley=1.90, pad_coast=2.80):
                    continue
                if is_near_house(fx, fy, pad=0.45):
                    continue
                fz = hill_z(fx, fy)
                if fz < -6.30:
                    continue
                wind_ang = 0.55 + rng.uniform(-0.35, 0.35)
                if fy < 15.5 and abs(fx) < 16.0:
                    # Near foreground: calm natural knee-high grass/reed meadow (~0.34–0.50m)
                    add_reed_card_tuft(fx, fy, fz, rng.uniform(0.34, 0.50), 3, 2, wind_ang)
                elif abs(fx) <= 22.0 and fy <= 30.5:
                    # Mid fields: fuller knee-high meadow (~0.42–0.58m)
                    add_reed_card_tuft(fx, fy, fz, rng.uniform(0.42, 0.58), 3 if rng.random() < 0.35 else 2, 2, wind_ang)
                else:
                    # Outer east/west hill flanks: lush rolling hillside grass/reed carpet (~0.48–0.68m)
                    add_reed_card_tuft(fx, fy, fz, rng.uniform(0.48, 0.68), 2, 1 if abs(fx) > 26.0 else 2, wind_ang)
            y_cur += row_sp * 1.10

    # Lush coastal verge & seaward slope meadow strips behind the East-West Coastal Road (y = coastal_road_y + 2.4 .. +7.5)
    verge_placed = 0
    for pi in range(210):
        if verge_placed >= 135:
            break
        px_e = rng.uniform(-34.0, 36.0)
        py_e = coastal_road_y(px_e) + rng.uniform(2.40, 7.50)
        if abs(px_e - 1.8) < 2.8 or is_on_jeju_road(px_e, py_e, pad_alley=1.55, pad_coast=2.25):
            continue
        if is_near_house(px_e, py_e, pad=0.35):
            continue
        pz_e = hill_z(px_e, py_e)
        if pz_e < -6.35:
            continue
        add_reed_card_tuft(px_e, py_e, pz_e, rng.uniform(0.48, 0.68), 3 if rng.random() < 0.40 else 2, 2, 0.55 + rng.uniform(-0.3, 0.3))
        verge_placed += 1

    rc_mesh = bpy.data.meshes.new("Jeju_Reed_Cards")
    bm_reed_cards.to_mesh(rc_mesh)
    bm_reed_cards.free()
    rc_obj = bpy.data.objects.new("Jeju_Reed_Cards", rc_mesh)
    rc_obj.data.materials.append(mats["ReedPlumeAlpha"])
    link_to_collection(rc_obj, col)
    ensure_lightmap_uv(rc_obj)

    # Distant Smooth Organic Evergreen Scrub Canopy (Jeju_Hill_Shrubs — ONLY on far peripheral headlands |x| >= 32!
    # Near/mid visible hills use photorealistic GPU-instanced CC0 `shrub_03` + coastal trees below so ZERO low-poly blobs appear!)
    bm_hill_shrubs = bmesh.new()

    def add_hill_shrub_cluster(sx: float, sy: float, base_r: float, base_h: float, lobes: int = 2):
        for li in range(lobes):
            if li == 0:
                ox, oy = 0.0, 0.0
                sc_l = 1.0
            else:
                la = rng.uniform(0.0, 6.283)
                ld = base_r * rng.uniform(0.42, 0.80)
                ox, oy = math.cos(la) * ld, math.sin(la) * ld
                sc_l = rng.uniform(0.65, 0.88)
            lx_s, ly_s = sx + ox, sy + oy
            lz_s = hill_z(lx_s, ly_s)
            if lz_s < -6.30:
                continue
            rx = base_r * sc_l * rng.uniform(0.90, 1.15)
            ry = base_r * sc_l * rng.uniform(0.86, 1.14)
            rz = base_h * sc_l * rng.uniform(0.82, 1.10)
            rm_s = Euler((rng.uniform(-0.10, 0.10), rng.uniform(-0.10, 0.10), rng.uniform(0.0, 6.28)), "XYZ").to_matrix()
            res_s = bmesh.ops.create_icosphere(bm_hill_shrubs, subdivisions=2, radius=1.0)
            for v in res_s["verts"]:
                vz_l = max(-0.35, v.co.z)
                jit = 1.0 + 0.09 * math.sin(v.co.x * 4.5 + li * 1.7) * math.cos(v.co.y * 4.1 - sx)
                v.co = Vector((lx_s, ly_s, lz_s + rz * 0.30)) + rm_s @ Vector((v.co.x * rx * jit, v.co.y * ry * jit, vz_l * rz * jit))

    shrub_zones = [
        # Distant peripheral headlands & outer flanks (|x| >= 33m — sleek low-profile coastal scrub toward Oreums!)
        (32,  33.0,  72.0,  9.0, 40.0, 1.10, 2.05, 0.70, 1.35),  # Far-east coastal headland wooded scrub toward Oreum_Right
        (30, -72.0, -33.0,  9.0, 40.0, 1.10, 2.05, 0.70, 1.35),  # Far-west headland wooded scrub toward Oreum_Left
    ]
    for z_cnt, zx0, zx1, zy0, zy1, zr0, zr1, zh0, zh1 in shrub_zones:
        placed_s = 0
        for _ in range(z_cnt * 3):
            if placed_s >= z_cnt:
                break
            sx = rng.uniform(zx0, zx1)
            sy = rng.uniform(zy0, zy1)
            if is_on_jeju_road(sx, sy, pad_alley=2.15, pad_coast=3.10):
                continue
            if is_near_house(sx, sy, pad=0.85):
                continue
            if 29.8 <= sx <= 39.2 and 23.0 <= sy <= 31.8:
                continue
            if hill_z(sx, sy) < -6.20:
                continue
            add_hill_shrub_cluster(sx, sy, rng.uniform(zr0, zr1), rng.uniform(zh0, zh1), lobes=2)
            placed_s += 1

    hs_mesh = bpy.data.meshes.new("Jeju_Hill_Shrubs")
    bm_hill_shrubs.to_mesh(hs_mesh)
    bm_hill_shrubs.free()
    hs_obj = bpy.data.objects.new("Jeju_Hill_Shrubs", hs_mesh)
    hs_obj.data.materials.append(mats["FoliageGreen"])
    link_to_collection(hs_obj, col)
    for p in hs_obj.data.polygons:
        p.use_smooth = True
    add_uvs(hs_obj, box_scale=0.6)

    # =====================================================================
    # D. 4 EVERYDAY KOREAN STREET VEHICLES (KIA SPORTAGE NQ5, KIA MORNING, HYUNDAI PALISADE & CHEVROLET SPARK)
    #    PARKED NATURALLY ALONG JEJU VILLAGE ALLEY, CONVENIENCE STORE APRON & EAST-WEST COASTAL ROAD!
    #    + JEJU-STYLE SPACED BASALT ROADSIDE GUARD BOULDERS (제주식 현무암 가드레일)!
    # =====================================================================
    def build_korean_vehicle(vname: str, cx_v: float, cy_v: float, yaw_deg: float, style: str):
        cz_v = hill_z(cx_v, cy_v)
        # Sample terrain slope along vehicle forward (+Y local) and right (+X local) so all 4 tires sit grounded!
        vr = math.radians(yaw_deg)
        vc, vs = math.cos(vr), math.sin(vr)
        fwd_x, fwd_y = -vs, vc
        rgt_x, rgt_y = vc, vs
        pitch_rad = math.atan2(hill_z(cx_v + fwd_x * 1.4, cy_v + fwd_y * 1.4) - hill_z(cx_v - fwd_x * 1.4, cy_v - fwd_y * 1.4), 2.8)
        roll_rad = -math.atan2(hill_z(cx_v + rgt_x * 0.8, cy_v + rgt_y * 0.8) - hill_z(cx_v - rgt_x * 0.8, cy_v - rgt_y * 0.8), 1.6)
        v_rot = Euler((pitch_rad, roll_rad, vr), "XYZ").to_matrix()
        v_rot_deg = (math.degrees(pitch_rad), math.degrees(roll_rad), yaw_deg)
        def vp(lx: float, ly: float, lz: float):
            p = Vector((cx_v, cy_v, cz_v)) + v_rot @ Vector((lx, ly, lz))
            return (p.x, p.y, p.z)

        if style == "sportage":
            # Kia Sportage NQ5 (기아 스포티지: W=1.86, L=4.66, H=1.66) — Pearl White + boomerang LED DRLs + silver roof rails!
            body_mat, roof_mat, plate_mat = "CarPaintWhite", "CarPaintWhite", "CeramicWhite"
            w_b, l_b, wr, wb_f, wb_r = 1.86, 4.66, 0.37, -1.38, 1.38
            prof = [
                (-2.33, 0.34, 0.86, 0.87), (-2.20, 0.30, 1.04, 0.91), (-1.40, 0.28, 1.12, 0.93),
                (-0.90, 0.28, 1.14, 0.93), (-0.34, 0.28, 1.63, 0.79), (1.18, 0.28, 1.62, 0.78),
                (2.04, 0.32, 1.20, 0.89), (2.29, 0.36, 1.06, 0.87), (2.33, 0.42, 0.74, 0.83),
            ]
        elif style == "morning":
            # Kia Morning (기아 모닝 경차 해치백: W=1.60, L=3.60, H=1.49) — Sloped short hood (NOT boxy Ray!), Mint-Sage!
            body_mat, roof_mat, plate_mat = "CarPaintSage", "CarPaintSage", "CeramicWhite"
            w_b, l_b, wr, wb_f, wb_r = 1.60, 3.60, 0.29, -1.14, 1.14
            prof = [
                (-1.80, 0.25, 0.72, 0.73), (-1.66, 0.23, 0.88, 0.77), (-1.16, 0.22, 0.97, 0.79),
                (-0.80, 0.22, 1.01, 0.80), (-0.28, 0.22, 1.48, 0.70), (1.06, 0.22, 1.47, 0.69),
                (1.62, 0.25, 1.12, 0.76), (1.77, 0.29, 0.90, 0.75), (1.80, 0.33, 0.58, 0.71),
            ]
        elif style == "palisade":
            # Hyundai Palisade (현대 팰리세이드 플래그십 3열 SUV: W=1.97, L=4.99, H=1.75) — Deep Graphite Metallic + vertical DRLs!
            body_mat, roof_mat, plate_mat = "CarPaintGraphite", "CarPaintGraphite", "CeramicWhite"
            w_b, l_b, wr, wb_f, wb_r = 1.97, 4.99, 0.39, -1.46, 1.46
            prof = [
                (-2.49, 0.36, 0.96, 0.93), (-2.36, 0.32, 1.14, 0.97), (-1.45, 0.30, 1.22, 0.985),
                (-0.92, 0.30, 1.24, 0.985), (-0.32, 0.30, 1.74, 0.84), (1.64, 0.30, 1.73, 0.83),
                (2.24, 0.34, 1.32, 0.95), (2.45, 0.38, 1.14, 0.93), (2.49, 0.44, 0.78, 0.89),
            ]
        else:  # "spark"
            # Chevrolet Spark M400 (쉐보레 스파크 해치백: W=1.60, L=3.60, H=1.48) — Glossy Coastal Blue Metallic!
            body_mat, roof_mat, plate_mat = "TruckBlue", "TruckBlue", "CeramicWhite"
            w_b, l_b, wr, wb_f, wb_r = 1.60, 3.60, 0.29, -1.14, 1.12
            prof = [
                (-1.80, 0.24, 0.70, 0.73), (-1.68, 0.22, 0.84, 0.77), (-1.18, 0.21, 0.95, 0.79),
                (-0.84, 0.21, 0.99, 0.80), (-0.22, 0.21, 1.47, 0.69), (1.02, 0.21, 1.45, 0.68),
                (1.60, 0.24, 1.10, 0.76), (1.76, 0.28, 0.88, 0.75), (1.80, 0.32, 0.56, 0.71),
            ]

        # Build crisp sculpted automotive multi-slice body mesh (exact dimensions, tight crease loops -> ZERO subsurf shrinkage or floating glass!)
        bm_c = bmesh.new()
        slices = []
        for py_c, z_bot, z_top, hw_c in prof:
            z_belt = z_bot + (z_top - z_bot) * 0.56
            hw_top = hw_c * (0.85 if z_top > 1.30 else 0.94)
            hw_bot = hw_c * 0.93
            ring = [
                bm_c.verts.new(vp(-hw_bot, py_c, z_bot)),
                bm_c.verts.new(vp( hw_bot, py_c, z_bot)),
                bm_c.verts.new(vp( hw_c,   py_c, z_belt)),
                bm_c.verts.new(vp( hw_top, py_c, z_top)),
                bm_c.verts.new(vp(-hw_top, py_c, z_top)),
                bm_c.verts.new(vp(-hw_c,   py_c, z_belt)),
            ]
            slices.append(ring)
        for si in range(len(slices) - 1):
            r0, r1 = slices[si], slices[si + 1]
            for ki in range(6):
                kn = (ki + 1) % 6
                bm_c.faces.new((r0[ki], r0[kn], r1[kn], r1[ki]))
        bm_c.faces.new(list(reversed(slices[0])))
        bm_c.faces.new(slices[-1])
        bmesh.ops.bevel(bm_c, geom=list(bm_c.edges), offset=0.045, segments=2, affect='EDGES', clamp_overlap=True)
        bmesh.ops.recalc_face_normals(bm_c, faces=bm_c.faces)
        cm = bpy.data.meshes.new(f"JejuCar_{vname}_Body")
        bm_c.to_mesh(cm)
        bm_c.free()
        co = bpy.data.objects.new(f"JejuCar_{vname}_Body", cm)
        co.data.materials.append(mats[body_mat])
        link_to_collection(co, col)
        for p in co.data.polygons:
            p.use_smooth = True
        add_uvs(co, box_scale=0.6)

        # Lower matte-black rocker cladding + panoramic roof / SUV silver roof rails + rear roof spoiler!
        kit_box("ObsidianBlack", vp(0.0, 0.0, wr * 0.90), (w_b * 0.96, l_b * 0.90, 0.16 if style in ("sportage", "palisade") else 0.12), rot_deg=v_rot_deg)
        z_roof_top = max(prof[4][2], prof[5][2])
        if style in ("sportage", "palisade"):
            kit_box("ObsidianBlack", vp(0.0, 0.42, z_roof_top + 0.008), (w_b * 0.66, l_b * 0.36, 0.026), rot_deg=v_rot_deg)
            for rx_r in (-w_b * 0.34, w_b * 0.34):
                kit_box("BambuAluminum", vp(rx_r, 0.50 if style == "palisade" else 0.40, z_roof_top + 0.032), (0.042, l_b * (0.44 if style == "palisade" else 0.38), 0.042), rot_deg=v_rot_deg)
            kit_box(body_mat, vp(0.0, prof[5][0] + 0.16, prof[5][2] - 0.03), (w_b * 0.72, 0.28, 0.055), rot_deg=(v_rot_deg[0] - 8, v_rot_deg[1], yaw_deg))
        else:
            kit_box(body_mat, vp(0.0, prof[5][0] + 0.12, prof[5][2] - 0.02), (w_b * 0.68, 0.20, 0.045), rot_deg=(v_rot_deg[0] - 6, v_rot_deg[1], yaw_deg))
            kit_box("ObsidianBlack", vp(0.0, prof[5][0] - 0.18, prof[5][2] + 0.035), (0.035, 0.12, 0.055), rot_deg=v_rot_deg)

        # ---- Exact body-surface sampler (mirrors the lofted ring construction above) so glass, pillars & seams sit flush ----
        prof_ys = [p_r[0] for p_r in prof]

        def ring_vals(p_r):
            _, zb_r, zt_r, hw_r = p_r
            return (zb_r, zb_r + (zt_r - zb_r) * 0.56, zt_r, hw_r * 0.93, hw_r, hw_r * (0.85 if zt_r > 1.30 else 0.94))

        def ring_at(py_q: float):
            py_q = max(prof_ys[0], min(prof_ys[-1], py_q))
            i_r = 0
            while i_r < len(prof) - 2 and py_q > prof_ys[i_r + 1]:
                i_r += 1
            ra, rb = ring_vals(prof[i_r]), ring_vals(prof[i_r + 1])
            t_r = (py_q - prof_ys[i_r]) / max(1e-5, prof_ys[i_r + 1] - prof_ys[i_r])
            return tuple(ra[k] + (rb[k] - ra[k]) * t_r for k in range(6))

        def side_x(py_q: float, z_q: float) -> float:
            zb_r, zbl_r, zt_r, hwb_r, hwc_r, hwt_r = ring_at(py_q)
            if z_q >= zbl_r:
                s_r = (z_q - zbl_r) / max(1e-5, zt_r - zbl_r)
                return hwc_r + (hwt_r - hwc_r) * s_r
            s_r = (z_q - zb_r) / max(1e-5, zbl_r - zb_r)
            return hwb_r + (hwc_r - hwb_r) * s_r

        def win_top(py_q: float) -> float:
            r_q = ring_at(py_q)
            return r_q[1] + (r_q[2] - r_q[1]) * 0.86

        def side_panel(mkey: str, sgn: float, y0: float, y1: float, z_lo_fn, z_hi_fn, off: float = 0.007, steps: int = 6):
            ys_ok = [y0 + (y1 - y0) * (q / 48.0) for q in range(49)]
            ys_ok = [yq for yq in ys_ok if z_hi_fn(yq) - z_lo_fn(yq) > 0.03]
            if len(ys_ok) < 2:
                return
            ya, yb = ys_ok[0], ys_ok[-1]
            bm_p = kbm(mkey)
            ys_s = sorted(set([ya + (yb - ya) * (q / float(steps)) for q in range(steps + 1)] + [yk for yk in prof_ys if ya + 1e-3 < yk < yb - 1e-3]))
            cols_v = []
            for yq in ys_s:
                zl = z_lo_fn(yq)
                zh = max(zl + 0.002, z_hi_fn(yq))
                cols_v.append((
                    bm_p.verts.new(vp(sgn * (side_x(yq, zl) + off), yq, zl)),
                    bm_p.verts.new(vp(sgn * (side_x(yq, zh) + off), yq, zh)),
                ))
            for q in range(len(cols_v) - 1):
                lo0, hi0 = cols_v[q]
                lo1, hi1 = cols_v[q + 1]
                if sgn > 0:
                    bm_p.faces.new((lo0, lo1, hi1, hi0))
                else:
                    bm_p.faces.new((lo0, hi0, hi1, lo1))

        def top_glass(mkey: str, i_a: int, i_b: int, t0: float, t1: float, w_frac: float, off: float = 0.008):
            ra, rb = ring_vals(prof[i_a]), ring_vals(prof[i_b])
            ya_g, yb_g = prof_ys[i_a], prof_ys[i_b]

            def at(t_g):
                return (ya_g + (yb_g - ya_g) * t_g, ra[2] + (rb[2] - ra[2]) * t_g, (ra[5] + (rb[5] - ra[5]) * t_g) * w_frac)

            y0g, z0g, w0g = at(t0)
            y1g, z1g, w1g = at(t1)
            ln_g = max(1e-5, math.hypot(y1g - y0g, z1g - z0g))
            ny_g, nz_g = -(z1g - z0g) / ln_g * off, (y1g - y0g) / ln_g * off
            bm_p = kbm(mkey)
            va = bm_p.verts.new(vp(-w0g, y0g + ny_g, z0g + nz_g))
            vb = bm_p.verts.new(vp(w0g, y0g + ny_g, z0g + nz_g))
            vc = bm_p.verts.new(vp(w1g, y1g + ny_g, z1g + nz_g))
            vd = bm_p.verts.new(vp(-w1g, y1g + ny_g, z1g + nz_g))
            bm_p.faces.new((va, vb, vc, vd))

        # Flush tinted glass greenhouse: raked windshield + rear hatch glass + B/C pillars (Palisade gets iconic 3-row silver C-pillar!)
        top_glass("LensGloss", 3, 4, 0.07, 0.93, 0.86)
        top_glass("LensGloss", 5, 6, 0.08, 0.90, 0.86)
        z_belt_cab = ring_at(prof_ys[4])[1]
        z_win_lo = z_belt_cab + 0.055
        y_B = prof_ys[4] + (0.36 if style == "palisade" else 0.45) * (prof_ys[5] - prof_ys[4])
        y_C = prof_ys[5] + 0.45 * (prof_ys[6] - prof_ys[5])
        y_fd = wb_f + wr + 0.12
        y_rd = wb_r - wr - 0.10
        def belt_win_lo(yq: float) -> float:
            if style in ("morning", "spark"):
                return z_win_lo + max(0.0, (yq - prof_ys[3]) * 0.032)
            return z_win_lo
        for sgn in (-1.0, 1.0):
            side_panel("LensGloss", sgn, prof_ys[3] + 0.04, y_B - 0.05, belt_win_lo, win_top)
            if style == "palisade":
                y_C_mid = prof_ys[4] + 0.72 * (prof_ys[5] - prof_ys[4])
                side_panel("LensGloss", sgn, y_B + 0.05, y_C_mid - 0.10, belt_win_lo, win_top)
                side_panel("BambuAluminum", sgn, y_C_mid - 0.10, y_C_mid + 0.12, lambda yq: z_win_lo - 0.02,
                           lambda yq: ring_at(yq)[1] + (ring_at(yq)[2] - ring_at(yq)[1]) * 0.95, off=0.008, steps=1)
                side_panel("LensGloss", sgn, y_C_mid + 0.12, y_C, belt_win_lo, win_top)
            else:
                side_panel("LensGloss", sgn, y_B + 0.05, y_C, belt_win_lo, win_top)
            side_panel("ObsidianBlack", sgn, y_B - 0.05, y_B + 0.05, lambda yq: z_win_lo - 0.02,
                       lambda yq: ring_at(yq)[1] + (ring_at(yq)[2] - ring_at(yq)[1]) * 0.93, off=0.006, steps=1)
            for y_seam in (y_fd, y_B, y_rd):
                side_panel("ObsidianBlack", sgn, y_seam - 0.006, y_seam + 0.006, lambda yq: wr * 0.92 + 0.10,
                           lambda yq: ring_at(yq)[1], off=0.004, steps=1)
                side_panel("ObsidianBlack", sgn, y_seam - 0.006, y_seam + 0.006, lambda yq: ring_at(yq)[1],
                           lambda yq: z_win_lo - 0.035, off=0.004, steps=1)
            for y_h in (y_B - 0.28, y_rd - 0.24):
                kit_box("BambuAluminum", vp(sgn * (side_x(y_h, z_belt_cab - 0.07) + 0.008), y_h, z_belt_cab - 0.07), (0.018, 0.16, 0.030), rot_deg=v_rot_deg)
        mir_y = -0.68 if style in ("sportage", "palisade") else -0.54
        mir_z = z_belt_cab + 0.04
        for msgn in (-1.0, 1.0):
            kit_box(body_mat, vp(msgn * (w_b * 0.53), mir_y, mir_z), (0.15, 0.105, 0.080), rot_deg=v_rot_deg)
            kit_box("LensGloss", vp(msgn * (w_b * 0.53 + 0.005), mir_y + 0.055, mir_z), (0.12, 0.012, 0.060), rot_deg=v_rot_deg)

        # Model-Specific Iconic Korean Front Grilles, Signature DRLs & Tail Lamps!
        y_front, y_rear = prof_ys[0], prof_ys[-1]
        zf_lo, zf_hi = prof[0][1], prof[0][2]
        zr_lo, zr_hi = prof[-1][1], prof[-1][2]
        z_tail = (zr_hi + prof[-2][2]) * 0.5

        if style == "sportage":
            # Kia Sportage NQ5: bold full-width black mesh tiger-nose grille + signature boomerang '< >' LED DRLs!
            g_w, g_z, g_h = w_b * 0.72, zf_lo + (zf_hi - zf_lo) * 0.50, (zf_hi - zf_lo) * 0.44
            kit_box("ObsidianBlack", vp(0.0, y_front - 0.006, g_z), (g_w, 0.018, g_h), rot_deg=v_rot_deg)
            for q in range(4):
                kit_box("SteelAnthracite", vp(0.0, y_front - 0.014, g_z - g_h * 0.42 + g_h * 0.84 * q / 3.0), (g_w * 0.96, 0.012, 0.011), rot_deg=v_rot_deg)
            for dx_s in (-1.0, 1.0):
                kit_box("FishingLampCool", vp(dx_s * (w_b * 0.36), y_front - 0.022, g_z + g_h * 0.24), (0.19, 0.016, 0.024), rot_deg=(v_rot_deg[0], v_rot_deg[1] + dx_s * 34, yaw_deg))
                kit_box("FishingLampCool", vp(dx_s * (w_b * 0.36), y_front - 0.022, g_z - g_h * 0.14), (0.19, 0.016, 0.024), rot_deg=(v_rot_deg[0], v_rot_deg[1] - dx_s * 34, yaw_deg))
                kit_box("ObsidianBlack", vp(dx_s * (w_b * 0.42), y_front - 0.014, g_z + 0.04), (0.14, 0.018, 0.14), rot_deg=v_rot_deg)
            kit_box("ObsidianBlack", vp(0.0, y_rear + 0.005, z_tail), (w_b * 0.82, 0.025, 0.11), rot_deg=v_rot_deg)
            kit_box("CamelliaRed", vp(0.0, y_rear + 0.014, z_tail + 0.01), (w_b * 0.78, 0.018, 0.042), rot_deg=v_rot_deg)
            for dx_t in (-1.0, 1.0):
                kit_box("CamelliaRed", vp(dx_t * (w_b * 0.36), y_rear + 0.016, z_tail - 0.02), (0.22, 0.020, 0.085), rot_deg=v_rot_deg)
        elif style == "palisade":
            # Hyundai Palisade: tall upright parametric cascading grille with chrome surround + signature VERTICAL cascading LED DRL blades!
            g_w, g_z, g_h = w_b * 0.50, zf_lo + (zf_hi - zf_lo) * 0.50, (zf_hi - zf_lo) * 0.56
            kit_box("ObsidianBlack", vp(0.0, y_front - 0.006, g_z), (g_w, 0.020, g_h), rot_deg=v_rot_deg)
            for dz_f in (-1.0, 1.0):
                kit_box("ChromeMirror", vp(0.0, y_front - 0.018, g_z + dz_f * (g_h * 0.5 + 0.016)), (g_w + 0.06, 0.026, 0.032), rot_deg=v_rot_deg)
            for dx_f in (-1.0, 1.0):
                kit_box("ChromeMirror", vp(dx_f * (g_w * 0.5 + 0.016), y_front - 0.018, g_z), (0.032, 0.026, g_h + 0.06), rot_deg=v_rot_deg)
                kit_box("FishingLampCool", vp(dx_f * (w_b * 0.41), y_front - 0.024, g_z + 0.03), (0.038, 0.018, g_h * 0.88), rot_deg=v_rot_deg)
                kit_box("ObsidianBlack", vp(dx_f * (w_b * 0.35), y_front - 0.016, g_z - 0.02), (0.09, 0.018, g_h * 0.65), rot_deg=v_rot_deg)
                kit_box("ObsidianBlack", vp(dx_f * (w_b * 0.41), y_rear + 0.008, z_tail - 0.02), (0.14, 0.026, 0.36), rot_deg=v_rot_deg)
                kit_box("CamelliaRed", vp(dx_f * (w_b * 0.41), y_rear + 0.018, z_tail - 0.02), (0.085, 0.020, 0.30), rot_deg=v_rot_deg)
            for q in range(5):
                kit_box("SteelAnthracite", vp(0.0, y_front - 0.014, g_z - g_h * 0.42 + g_h * 0.84 * q / 4.0), (g_w * 0.96, 0.014, 0.015), rot_deg=v_rot_deg)
            for q in range(6):
                kit_box("SteelAnthracite", vp(-g_w * 0.42 + g_w * 0.84 * q / 5.0, y_front - 0.014, g_z), (0.014, 0.014, g_h * 0.94), rot_deg=v_rot_deg)
        elif style == "morning":
            # Kia Morning: signature compact Kia tiger-nose upper grille + lower intake + swept headlamps + vertical C-shape tail lamps!
            g_w, g_z, g_h = w_b * 0.56, zf_lo + (zf_hi - zf_lo) * 0.34, (zf_hi - zf_lo) * 0.28
            kit_box("ObsidianBlack", vp(0.0, y_front - 0.008, zf_hi - 0.06), (w_b * 0.44, 0.020, 0.075), rot_deg=v_rot_deg)
            kit_box("ObsidianBlack", vp(0.0, y_front - 0.006, g_z), (g_w, 0.016, g_h), rot_deg=v_rot_deg)
            for dx_m in (-1.0, 1.0):
                kit_box("FishingLampCool", vp(dx_m * (w_b * 0.34), y_front - 0.018, zf_hi - 0.05), (0.24, 0.018, 0.085), rot_deg=(v_rot_deg[0], v_rot_deg[1] + dx_m * 10, yaw_deg))
                kit_box("CamelliaRed", vp(dx_m * (w_b * 0.39), y_rear + 0.014, z_tail + 0.02), (0.11, 0.022, 0.24), rot_deg=v_rot_deg)
                kit_box("CamelliaRed", vp(dx_m * (w_b * 0.33), y_rear + 0.014, z_tail + 0.11), (0.14, 0.020, 0.045), rot_deg=v_rot_deg)
        else:  # "spark"
            # Chevrolet Spark M400: signature dual-port split front grille + tiny golden bowtie emblem + rounded-square tail lamps!
            g_w, g_z, g_h = w_b * 0.56, zf_lo + (zf_hi - zf_lo) * 0.30, (zf_hi - zf_lo) * 0.28
            kit_box("ObsidianBlack", vp(0.0, y_front - 0.008, zf_hi - 0.07), (w_b * 0.46, 0.018, 0.065), rot_deg=v_rot_deg)
            kit_box("ObsidianBlack", vp(0.0, y_front - 0.006, g_z), (g_w, 0.018, g_h), rot_deg=v_rot_deg)
            kit_box("ChromeMirror", vp(0.0, y_front - 0.016, zf_hi - 0.115), (w_b * 0.48, 0.018, 0.018), rot_deg=v_rot_deg)
            kit_box("MultimeterYellow", vp(0.0, y_front - 0.022, zf_hi - 0.115), (0.11, 0.018, 0.036), rot_deg=v_rot_deg)
            for dx_k in (-1.0, 1.0):
                kit_box("FishingLampCool", vp(dx_k * (w_b * 0.35), y_front - 0.018, zf_hi - 0.06), (0.24, 0.018, 0.075), rot_deg=(v_rot_deg[0], v_rot_deg[1] + dx_k * 12, yaw_deg))
                kit_box("CamelliaRed", vp(dx_k * (w_b * 0.37), y_rear + 0.014, z_tail + 0.02), (0.17, 0.024, 0.17), rot_deg=v_rot_deg)
                kit_box("CeramicWhite", vp(dx_k * (w_b * 0.37), y_rear + 0.018, z_tail + 0.02), (0.06, 0.018, 0.055), rot_deg=v_rot_deg)

        # Standard Korean White License Plates (front & rear)
        kit_box(plate_mat, vp(0.0, y_front - 0.030, zf_lo + 0.13), (0.50, 0.012, 0.105), rot_deg=v_rot_deg)
        kit_box(plate_mat, vp(0.0, y_rear + 0.018, zr_lo + 0.13), (0.50, 0.012, 0.105), rot_deg=v_rot_deg)

        # Smooth curved wheel-arch flares wrapping each tyre (12-segment swept arcs) instead of boxy fenders
        def fender_arch(wx_s: float, wy_s: float):
            sgn_a = 1.0 if wx_s > 0 else -1.0
            bm_a = kbm("ObsidianBlack")
            r_in, r_out = wr + 0.03, wr + 0.095
            x_in, x_out = abs(wx_s) - 0.06, abs(wx_s) + 0.13
            secs = []
            for q in range(13):
                a_q = math.radians(8.0 + 164.0 * q / 12.0)
                ca_q, sa_q = math.cos(a_q), math.sin(a_q)
                secs.append([
                    bm_a.verts.new(vp(sgn_a * xx, wy_s + ca_q * rr, wr + sa_q * rr))
                    for rr, xx in ((r_in, x_in), (r_out, x_in), (r_out, x_out), (r_in, x_out))
                ])
            arch_faces = []
            for q in range(12):
                for k in range(4):
                    kn = (k + 1) % 4
                    arch_faces.append(bm_a.faces.new((secs[q][k], secs[q][kn], secs[q + 1][kn], secs[q + 1][k])))
            arch_faces.append(bm_a.faces.new(secs[0]))
            arch_faces.append(bm_a.faces.new(list(reversed(secs[-1]))))
            bmesh.ops.recalc_face_normals(bm_a, faces=arch_faces)

        # 4 Grounded Tires + Curved Wheel Arch Flares + Machined Alloy Rims!
        for wx_s in (-w_b * 0.46, w_b * 0.46):
            for wy_s in (wb_f, wb_r):
                kit_cyl("ObsidianBlack", vp(wx_s, wy_s, wr), wr, 0.23, segs=16, rot_deg=(0, 90, yaw_deg))
                kit_cyl("ChromeMirror", vp(wx_s * 1.03, wy_s, wr), wr * 0.62, 0.21, segs=14, rot_deg=(0, 90, yaw_deg))
                kit_cyl("MetalDark", vp(wx_s * 1.045, wy_s, wr), wr * 0.24, 0.21, segs=10, rot_deg=(0, 90, yaw_deg))
                fender_arch(wx_s, wy_s)

    # 1. Kia Sportage NQ5 (기아 스포티지, Pearl White) parked in the West village gravel bay along the curved stone alley!
    kit_box("CobbleLane", (-8.2, 12.6, hill_z(-8.2, 12.6) + 0.02), (5.4, 2.45, 0.14), rot_deg=(0, 0, -8))
    build_korean_vehicle("KiaSportage_White", -8.2, 12.6, 82.0, "sportage")
    # 2. Kia Morning (기아 모닝 경차 해치백, Mint-Sage) tucked beside the curved basalt alley wall!
    build_korean_vehicle("KiaMorning_Sage", -0.4, 21.2, 118.0, "morning")
    # 3. Hyundai Palisade (현대 팰리세이드 3열 SUV, Deep Graphite) parked along the East-West Coastal Road shoulder!
    build_korean_vehicle("HyundaiPalisade_Graphite", 4.2, 30.6, -84.0, "palisade")
    # 4. Chevrolet Spark M400 (쉐보레 스파크, Coastal Blue) parked cleanly on the 24h Convenience Store verge apron!
    kit_box("CobbleLane", (15.2, 19.8, hill_z(15.2, 19.8) + 0.02), (4.4, 2.20, 0.14), rot_deg=(0, 0, -12))
    build_korean_vehicle("ChevySpark_Blue", 15.2, 19.8, 78.0, "spark")

    # Authentic Jeju-Style Spaced Volcanic Basalt Roadside Guard Boulders (제주식 도로옆 현무암 자연석 방호석 가드레일!)
    # Placed sporadically every ~2.4m along the seaward shoulder of the East-West Coastal Road (leaving harbor slipway X=0..3.6 open!)
    bx_g = -42.0
    gi_b = 0
    while bx_g <= 42.0:
        if not (-0.4 <= bx_g <= 4.0):
            by_g = coastal_road_y(bx_g) + 2.48 + rng.uniform(-0.14, 0.14)
            bz_g = hill_z(bx_g, by_g)
            brx = rng.uniform(0.42, 0.60)
            bry = rng.uniform(0.36, 0.50)
            brz = rng.uniform(0.36, 0.52)
            kit_ico("JejuBasalt", (bx_g, by_g, bz_g + brz * 0.62), (brx, bry, brz), subdiv=2, rot_deg=(rng.uniform(-10, 10), rng.uniform(-10, 10), rng.uniform(0, 360)))
            # Every 3rd gap, tuck a slim Korean orange-white roadside safety delineator bollard (시선유도봉) between boulders!
            if gi_b % 3 == 1 and bx_g + 1.2 <= 42.0 and not (-0.4 <= bx_g + 1.2 <= 4.0):
                dx_b = bx_g + 1.25
                dy_b = coastal_road_y(dx_b) + 2.38
                dz_b = hill_z(dx_b, dy_b)
                kit_cyl("OrangeAccent", (dx_b, dy_b, dz_b + 0.38), 0.042, 0.76, segs=8)
                kit_cyl("CeramicWhite", (dx_b, dy_b, dz_b + 0.58), 0.045, 0.10, segs=8)
                kit_cyl("CeramicWhite", (dx_b, dy_b, dz_b + 0.36), 0.045, 0.10, segs=8)
            gi_b += 1
        bx_g += rng.uniform(2.25, 2.75)

    # 4. Authentic Jeju Roadview Props (도로 반사경, 올레길 이정표, 현무암 버스 정류장, 해녀 불턱, 주상절리 — NO Dol-Hareubang!)
    # Roadside Convex Traffic Safety Mirror (도로 반사경) right at the outer blind bend of the curved stone alley at (8.5, 23.6)!
    rm_z = hill_z(8.5, 23.6)
    kit_cyl("MultimeterYellow", (8.5, 23.6, rm_z + 1.25), 0.055, 2.50, segs=10)
    for sb_i in range(5):
        kit_cyl("ObsidianBlack", (8.5, 23.6, rm_z + 0.35 + sb_i * 0.42), 0.060, 0.18, segs=10)
    kit_cyl("OrangeAccent", (8.44, 23.54, rm_z + 2.38), 0.42, 0.14, segs=16, rot_deg=(82, 0, 38))
    kit_ico("ChromeMirror", (8.39, 23.49, rm_z + 2.38), (0.37, 0.11, 0.37), subdiv=2, rot_deg=(0, 0, 38))

    # Jeju Olle-gil Wooden Directional Signpost + Blue & Orange Ribbons (올레길 이정표) beside curved village stone wall at (-1.2, 15.2)
    ol_z = hill_z(-1.2, 15.2)
    kit_box("JejuBasalt", (-1.2, 15.2, ol_z + 0.18), (0.48, 0.48, 0.36))
    kit_box("WoodDark", (-1.2, 15.2, ol_z + 1.05), (0.12, 0.12, 1.72))
    kit_box("TruckBlue", (-1.00, 15.18, ol_z + 1.62), (0.52, 0.04, 0.14), rot_deg=(0, 0, -14))
    kit_box("OrangeAccent", (-1.40, 15.18, ol_z + 1.44), (0.50, 0.04, 0.14), rot_deg=(0, 0, 16))
    for rib_i, rmat_o in enumerate(("TruckBlue", "OrangeAccent", "TruckBlue", "OrangeAccent")):
        kit_box(rmat_o, (-1.12 + rib_i * 0.04, 15.12, ol_z + 1.22 - rib_i * 0.03), (0.035, 0.012, 0.34), rot_deg=(14, rib_i * 6, -12))

    # Rural Basalt Jeju Bus Stop Shelter (버스 정류장) seated naturally along the East-West Coastal Road at (16.4, 31.2)!
    bsz = hill_z(16.4, 31.2)
    kit_box("JejuBasalt", (16.4, 30.4, bsz + 1.15), (3.10, 0.30, 2.30), rot_deg=(0, 0, 4))
    kit_box("JejuBasalt", (14.95, 31.0, bsz + 1.15), (0.28, 1.35, 2.30), rot_deg=(0, 0, 4))
    kit_box("ConcreteTTP", (16.4, 31.0, bsz + 2.36), (3.55, 1.85, 0.20), rot_deg=(0, 0, 4))
    kit_box("WoodFloor", (16.4, 30.85, bsz + 0.48), (2.45, 0.46, 0.08), rot_deg=(0, 0, 4))
    kit_cyl("MetalDark", (14.35, 31.4, bsz + 1.25), 0.045, 2.50, segs=8)
    kit_cyl("TruckBlue", (14.35, 31.44, bsz + 2.32), 0.28, 0.05, segs=14, rot_deg=(90, 0, 4))

    # Haenyeo Stone Windbreak Ring (해녀 불턱) + Bright Orange Tewak Floats (테왁) at (4.2, 39.2)
    btz = hill_z(4.2, 39.2)
    for bsi in range(16):
        ba_s = bsi * (2.0 * math.pi / 16.0)
        if abs(ba_s - 4.7) < 0.55:
            continue  # entry gap
        kit_ico("JejuBasalt", (4.2 + math.cos(ba_s) * 1.55, 39.2 + math.sin(ba_s) * 1.55, btz + 0.38), (0.36, 0.34, 0.42), subdiv=1)
    for tw_i, (twx, twy) in enumerate([(3.6, 38.6), (4.6, 38.9), (4.8, 39.6), (3.8, 39.8)]):
        kit_ico("OrangeAccent", (twx, twy, btz + 0.16), (0.18, 0.18, 0.16), subdiv=1)

    # Coastal Columnar Basalt Outcrops (제주 주상절리) on Left & Right Sea Flanks!
    for clx, cly in [(-28.0, 40.5), (30.5, 41.0)]:
        for ci in range(18):
            cx_c = clx + (ci % 6) * 0.85 + rng.uniform(-0.18, 0.18)
            cy_c = cly + (ci // 6) * 0.85 + rng.uniform(-0.18, 0.18)
            ch_c = rng.uniform(1.4, 3.4)
            kit_cyl("JejuBasalt", (cx_c, cy_c, -6.9 + ch_c * 0.5), rng.uniform(0.36, 0.48), ch_c, segs=6)

    # Small Jeju Tangerine Orchard (감귤밭 3x3) on East Flank (x=31..38, y=24..30)
    for ox_i in range(3):
        for oy_i in range(3):
            tx_o = 31.5 + ox_i * 2.8 + rng.uniform(-0.3, 0.3)
            ty_o = 24.5 + oy_i * 2.7 + rng.uniform(-0.3, 0.3)
            tz_o = hill_z(tx_o, ty_o)
            kit_cyl("WoodDark", (tx_o, ty_o, tz_o + 0.65), 0.11, 1.30, segs=6)
            kit_ico("FoliageGreen", (tx_o, ty_o, tz_o + 1.55), (1.05, 1.05, 0.82), subdiv=2)
            for fr_i in range(7):
                fa = fr_i * 0.9 + ox_i
                kit_ico("OrangeAccent", (tx_o + math.cos(fa) * 0.88, ty_o + math.sin(fa) * 0.88, tz_o + 1.48 + (fr_i % 2) * 0.25), (0.10, 0.10, 0.09), subdiv=1)

    # =====================================================================
    # E. 13 HIGH-DETAIL MODERN JEJU ROADVIEW HOUSES (5 ARCHITECTURAL STYLES, ZERO CLUTTER!)
    #    (modern_villa, modern_2f, jeju_cement [시멘트+팔레트/칼라강판 지붕], doljip, rural_tin —
    #     recessed windows/mullions/curtains, corrugated panel roof ribs, gutters, downspouts, solar panels, water tanks!)
    # =====================================================================
    # Note: `modern_jeju_houses` list is defined above (before meadows) so grass/shrubs exclude every footprint cleanly.
    def add_corrugated_roof_ribs(rmat_key: str, roof_w: float, roof_d: float, roof_h: float, roof_z0: float, n_ribs: int, hpt_fn, yaw_deg: float):
        """Adds crisp 3D raised corrugated metal/slate panel sheet ribs running down BOTH slopes of an X-ridge pitched roof."""
        half_d = roof_d * 0.5
        slope_len = math.hypot(half_d, roof_h)
        slope_deg = math.degrees(math.atan2(roof_h, half_d))
        for ri in range(n_ribs):
            rx_r = -roof_w * 0.47 + ri * (roof_w * 0.94 / float(max(1, n_ribs - 1)))
            # Front slope (-Y facing veranda) & rear slope (+Y)
            kit_box(rmat_key, hpt_fn(rx_r, -half_d * 0.5, roof_z0 + roof_h * 0.5 + 0.036), (0.055, slope_len + 0.04, 0.056), rot_deg=(slope_deg, 0, yaw_deg))
            kit_box(rmat_key, hpt_fn(rx_r,  half_d * 0.5, roof_z0 + roof_h * 0.5 + 0.036), (0.055, slope_len + 0.04, 0.056), rot_deg=(-slope_deg, 0, yaw_deg))
        # Crisp metal ridge flashing cap + bargeboard fascia trims on left & right gable ends
        kit_box("RoofTile_Dark", hpt_fn(0.0, 0.0, roof_z0 + roof_h + 0.05), (roof_w + 0.08, 0.28, 0.11), rot_deg=(0, 0, yaw_deg))
        for sx_b in (-roof_w * 0.5, roof_w * 0.5):
            kit_box("MetalDark", hpt_fn(sx_b, -half_d * 0.5, roof_z0 + roof_h * 0.5 + 0.01), (0.07, slope_len + 0.08, 0.14), rot_deg=(slope_deg, 0, yaw_deg))
            kit_box("MetalDark", hpt_fn(sx_b,  half_d * 0.5, roof_z0 + roof_h * 0.5 + 0.01), (0.07, slope_len + 0.08, 0.14), rot_deg=(-slope_deg, 0, yaw_deg))
        kit_box("MetalDark", hpt_fn(0.0, -half_d, roof_z0 - 0.03), (roof_w + 0.06, 0.06, 0.12), rot_deg=(0, 0, yaw_deg))
        return slope_deg

    for idx, (hx, hy, style, yaw, rmat) in enumerate(modern_jeju_houses):
        hz = hill_z(hx, hy)
        yr = math.radians(yaw)
        cy, sy = math.cos(yr), math.sin(yr)
        rmat_key = next((k for k, v in mats.items() if v == rmat), "RoofTile_Dark")
        def hpt(lx: float, ly: float, lz: float):
            return (hx + lx * cy - ly * sy, hy + lx * sy + ly * cy, hz + lz)

        def add_recessed_win(lx, ly_face, lz, ww, wh, mullions=2, frame_mat="ObsidianBlack"):
            # Architectural lintel + sill + jambs + recessed glowing glass + subtle Hanji curtains + mullions!
            kit_box(frame_mat, hpt(lx, ly_face - 0.04, lz + wh * 0.5 + 0.06), (ww + 0.22, 0.22, 0.12), rot_deg=(0, 0, yaw))
            kit_box(frame_mat, hpt(lx, ly_face - 0.06, lz - wh * 0.5 - 0.04), (ww + 0.26, 0.26, 0.08), rot_deg=(0, 0, yaw))
            for jx in (-ww * 0.5 - 0.05, ww * 0.5 + 0.05):
                kit_box(frame_mat, hpt(lx + jx, ly_face - 0.03, lz), (0.10, 0.18, wh), rot_deg=(0, 0, yaw))
            kit_box("VillageWindows", hpt(lx, ly_face + 0.02, lz), (ww, 0.04, wh), rot_deg=(0, 0, yaw))
            # Layered interior Hanji curtain silhouettes on edges
            for csgn in (-1.0, 1.0):
                kit_box("HanjiPaper", hpt(lx + csgn * ww * 0.37, ly_face - 0.015, lz), (ww * 0.22, 0.02, wh * 0.92), rot_deg=(0, 0, yaw))
            for mi in range(mullions):
                mx = -ww * 0.5 + (mi + 1) * (ww / float(mullions + 1))
                kit_box(frame_mat, hpt(lx + mx, ly_face - 0.04, lz), (0.045, 0.05, wh), rot_deg=(0, 0, yaw))

        if style == "modern_villa":
            w, d, h = 7.2, 4.8, 3.25
            create_box(f"JejuModVilla_Plinth_{idx}", col, (hx, hy, hz - 0.68), (w + 0.8, d + 0.9, 1.95), mats["JejuBasalt"], rot_deg=(0, 0, yaw), bevel=0.04)
            create_box(f"JejuModVilla_Main_{idx}", col, hpt(-0.8, 0.0, h * 0.5 + 0.12), (w * 0.72, d, h), mats["CeramicWhite"], rot_deg=(0, 0, yaw), bevel=0.03)
            create_box(f"JejuModVilla_StoneWing_{idx}", col, hpt(w * 0.30, 0.25, h * 0.52 + 0.12), (w * 0.36, d * 0.86, h * 1.06), mats["JejuBasalt"], rot_deg=(0, 0, yaw), bevel=0.03)
            # Recessed parapet roof walls + coping + cantilevered window canopy + warm downlights
            kit_box("ObsidianBlack", (hx, hy, hz + h + 0.24), (w + 0.45, d + 0.55, 0.26), rot_deg=(0, 0, yaw))
            kit_box("ObsidianBlack", hpt(-0.85, -d * 0.50 - 0.55, h + 0.05), (4.65, 1.15, 0.16), rot_deg=(0, 0, yaw))
            for dlx in (-2.2, -0.85, 0.50):
                kit_cyl("StreetLampGlow", hpt(dlx, -d * 0.50 - 0.55, h - 0.04), 0.09, 0.04, segs=8)
            add_recessed_win(-0.85, -d * 0.50, 1.50, 4.05, 2.15, mullions=3)
            # Vertical cedar wood sun-fins on basalt wing + deck pergola (posts + beams + 7 rafters)
            for fi in range(6):
                kit_box("WoodFloor", hpt(w * 0.16 + fi * 0.30, -d * 0.18 - 0.05, 1.72), (0.06, 0.32, 2.25), rot_deg=(0, 0, yaw))
            create_box(f"JejuModVilla_Deck_{idx}", col, hpt(-0.5, -d * 0.70, 0.22), (w * 0.88, 1.55, 0.14), mats["WoodDeck"], rot_deg=(0, 0, yaw), bevel=0.01)
            for p_x in (-3.2, 2.1):
                kit_box("WoodDark", hpt(p_x, -d * 0.84, 1.48), (0.12, 0.12, 2.45), rot_deg=(0, 0, yaw))
            kit_box("WoodDark", hpt(-0.55, -d * 0.84, 2.72), (5.55, 0.14, 0.14), rot_deg=(0, 0, yaw))
            for rfi in range(7):
                kit_box("WoodDark", hpt(-3.0 + rfi * 0.82, -d * 0.68, 2.82), (0.06, 1.65, 0.12), rot_deg=(0, 0, yaw))
            # 2x3 Tilted Dark-Blue Rooftop Solar Panels + Downspout + Basalt Gateposts (문주)
            for sx_s in (-2.0, -0.8, 0.4):
                for sy_s in (-0.8, 0.8):
                    kit_box("SolarBlue", hpt(sx_s, sy_s, h + 0.56), (1.02, 1.45, 0.05), rot_deg=(24, 0, yaw))
            kit_cyl("MetalDark", hpt(-3.42, -d * 0.52, 1.65), 0.045, 3.25, segs=6)
            for gx_p in (-2.6, 0.2):
                kit_box("JejuBasalt", hpt(gx_p, -d * 1.15, 0.62), (0.48, 0.48, 1.24), rot_deg=(0, 0, yaw))
                kit_box("ObsidianBlack", hpt(gx_p, -d * 1.15, 1.26), (0.54, 0.54, 0.06), rot_deg=(0, 0, yaw))
            kit_box("StreetLampGlow", hpt(-2.6, -d * 1.22, 0.92), (0.24, 0.05, 0.14), rot_deg=(0, 0, yaw))
            import_cc0_prop("exterior_aircon_unit", col, f"CC0_ModVillaAC_{idx}", hpt(w * 0.52, -0.4, 0.30), target_height=0.55, rot_deg=(0, 0, yaw + 180), max_tris=900, reuse_mesh=True, do_outline=False)

        elif style == "modern_2f":
            # FIXED Two-Story Modern Jeju Coastal Pension (Deep Slope-Rooted Basalt Foundation + Flush 2F Glass + Cantilevered Balcony!)
            w, d = 6.8, 4.6
            create_box(f"JejuPen_Fnd_{idx}", col, (hx, hy, hz - 0.72), (w + 0.4, d + 0.4, 1.85), mats["JejuBasalt"], rot_deg=(0, 0, yaw), bevel=0.04)
            create_box(f"JejuPen_Base_{idx}", col, (hx, hy, hz + 1.15), (w, d, 2.75), mats["JejuBasalt"], rot_deg=(0, 0, yaw), bevel=0.04)
            create_box(f"JejuPen_2F_{idx}", col, hpt(0.45, -0.25, 3.85), (w * 0.92, d * 1.06, 2.65), mats["CeramicWhite"], rot_deg=(0, 0, yaw), bevel=0.03)
            create_box(f"JejuPen_Roof_{idx}", col, hpt(0.45, -0.25, 5.24), (w * 0.98, d * 1.14, 0.20), mats["ObsidianBlack"], rot_deg=(0, 0, yaw))
            # Grounded Cantilevered 2F Balcony Slab + Warm Wood Soffit + Downlights + Glass Rail + 6 Steel Standoffs!
            kit_box("CeramicWhite", hpt(0.45, -3.45, 2.60), (4.95, 1.65, 0.22), rot_deg=(0, 0, yaw))
            kit_box("WoodDeck", hpt(0.45, -3.45, 2.48), (4.85, 1.55, 0.05), rot_deg=(0, 0, yaw))
            for dlx in (-1.2, 0.45, 2.1):
                kit_cyl("StreetLampGlow", hpt(dlx, -3.45, 2.44), 0.09, 0.04, segs=8)
            add_recessed_win(-0.4, -d * 0.50, 1.35, 3.4, 1.75, mullions=2)
            add_recessed_win(0.45, -2.69, 3.88, 4.4, 1.85, mullions=3)  # flush with 2F face!
            create_box(f"JejuPen_BalcRail_{idx}", col, hpt(0.45, -4.22, 3.16), (4.85, 0.04, 0.92), mats["GlassClear"], rot_deg=(0, 0, yaw))
            kit_box("ObsidianBlack", hpt(0.45, -4.22, 3.63), (4.90, 0.06, 0.05), rot_deg=(0, 0, yaw))
            for sp_i in range(6):
                kit_box("MetalDark", hpt(-1.90 + sp_i * 0.94, -4.22, 3.16), (0.04, 0.05, 0.94), rot_deg=(0, 0, yaw))
            # 7 Vertical Cedar Louver Slats on 2F side + Rooftop Stair Penthouse + Stainless Water Tank + 2x3 Solar Panels!
            for cli in range(7):
                kit_box("WoodFloor", hpt(-2.55, -2.4 + cli * 0.34, 3.88), (0.10, 0.08, 2.25), rot_deg=(0, 0, yaw))
            kit_box("CeramicWhite", hpt(-1.6, 0.8, 5.88), (1.65, 1.85, 1.12), rot_deg=(0, 0, yaw))
            kit_cyl("StainlessSteel", hpt(2.35, 1.05, 6.05), 0.48, 1.05, segs=12)
            for sx_s in (-0.4, 0.7):
                for sy_s in (-0.9, 0.5):
                    kit_box("SolarBlue", hpt(sx_s, sy_s, 5.56), (0.98, 1.35, 0.05), rot_deg=(24, 0, yaw))
            kit_box("StreetLampGlow", hpt(2.15, -d * 0.54, 1.85), (0.16, 0.14, 0.24), rot_deg=(0, 0, yaw))
            kit_cyl("MetalDark", hpt(3.38, -d * 0.52, 2.55), 0.045, 5.10, segs=6)

        elif style == "jeju_cement":
            # Authentic Modern Jeju Coastal Cement & Corrugated Panel-Roof House (제주 시멘트 + 팔레트/칼라강판 지붕 주택!)
            w, d, h = 6.4, 4.2, 2.75
            create_box(f"JejuCement_Plinth_{idx}", col, (hx, hy, hz - 0.68), (w + 0.45, d + 0.45, 1.90), mats["JejuBasalt"], rot_deg=(0, 0, yaw), bevel=0.04)
            # Weathered exposed concrete lower/main body + crisp cement-plaster upper band + concrete belt course
            create_box(f"JejuCement_BodyLow_{idx}", col, (hx, hy, hz + 0.12 + 0.92), (w, d, 1.84), mats["ConcreteTTP"], rot_deg=(0, 0, yaw), bevel=0.02)
            create_box(f"JejuCement_BodyTop_{idx}", col, (hx, hy, hz + 0.12 + 1.84 + 0.455), (w - 0.04, d - 0.04, 0.91), mats["PlasterWall"], rot_deg=(0, 0, yaw), bevel=0.02)
            kit_box("ConcreteTTP", hpt(0.0, 0.0, 1.96), (w + 0.12, d + 0.12, 0.10), rot_deg=(0, 0, yaw))
            # Low-pitched corrugated colored metal/slate panel roof (ridge along local X -> wide ribbed slope facing veranda!)
            roof_w, roof_d, roof_h, roof_z0 = w + 1.05, d + 1.10, 1.18, h + 0.12
            create_wedge_prism(f"JejuCement_Roof_{idx}", col, (hx, hy, hz + roof_z0), roof_d, roof_w, roof_h, rmat, rot_deg=(0, 0, yaw + 90.0), gable_mat=mats["ConcreteTTP"])
            slope_deg = add_corrugated_roof_ribs(rmat_key, roof_w, roof_d, roof_h, roof_z0, 16, hpt, yaw)
            # Half-round rain gutter along front eave + corner rainwater downspout + elbow
            kit_cyl("MetalDark", hpt(0.0, -roof_d * 0.5 - 0.04, roof_z0 - 0.06), 0.055, roof_w + 0.10, segs=8, rot_deg=(0, 90, yaw))
            kit_cyl("MetalDark", hpt(w * 0.5 + 0.06, -d * 0.5 - 0.06, roof_z0 * 0.5), 0.042, roof_z0 - 0.08, segs=8)
            kit_cyl("MetalDark", hpt(w * 0.5 + 0.06, -d * 0.5 - 0.30, roof_z0 - 0.14), 0.042, 0.52, segs=8, rot_deg=(72, 0, yaw))
            # Modern Korean aluminum-framed recessed windows + warm porch sconce
            add_recessed_win(-1.55, -d * 0.50, 1.48, 2.05, 1.25, mullions=2, frame_mat="StainlessSteel")
            add_recessed_win(1.95, -d * 0.50, 1.48, 1.25, 1.15, mullions=1, frame_mat="StainlessSteel")
            kit_box("StreetLampGlow", hpt(0.95, -d * 0.54, 2.05), (0.14, 0.12, 0.22), rot_deg=(0, 0, yaw))
            # Poured concrete front terrace & step slab + modern dark steel entry door + glass/polycarbonate awning
            create_box(f"JejuCement_Terrace_{idx}", col, hpt(0.0, -d * 0.50 - 0.55, 0.20), (w * 0.92, 1.08, 0.26), mats["ConcreteTTP"], rot_deg=(0, 0, yaw), bevel=0.02)
            kit_box("ConcreteTTP", hpt(0.35, -d * 0.50 - 1.20, 0.07), (1.42, 0.36, 0.16), rot_deg=(0, 0, yaw))
            kit_box("SteelAnthracite", hpt(0.35, -d * 0.50 - 0.02, 1.18), (0.94, 0.08, 1.98), rot_deg=(0, 0, yaw))
            kit_box("StainlessSteel", hpt(0.68, -d * 0.50 - 0.07, 1.15), (0.04, 0.06, 0.32), rot_deg=(0, 0, yaw))
            kit_box("GlassClear", hpt(0.35, -d * 0.50 - 0.58, 2.34), (1.68, 1.08, 0.04), rot_deg=(14, 0, yaw))
            for bx_a in (-0.42, 1.12):
                kit_box("MetalDark", hpt(bx_a, -d * 0.50 - 0.52, 2.28), (0.05, 1.02, 0.06), rot_deg=(14, 0, yaw))
            # Outdoor Aircon Unit + Stainless Steel Water Tank on Side Steel Stand + Tilted Roof Solar Array!
            import_cc0_prop("exterior_aircon_unit", col, f"CC0_CementHouseAC_{idx}", hpt(w * 0.50 + 0.36, -0.5, 0.28), target_height=0.58, rot_deg=(0, 0, yaw + 180), max_tris=900, reuse_mesh=True, do_outline=False)
            kit_box("MetalDark", hpt(-w * 0.50 - 0.65, 0.85, 0.58), (0.94, 0.94, 1.05), rot_deg=(0, 0, yaw))
            kit_cyl("StainlessSteel", hpt(-w * 0.50 - 0.65, 0.85, 1.62), 0.46, 1.08, segs=14)
            kit_cyl("StainlessSteel", hpt(-w * 0.50 - 0.65, 0.85, 2.22), 0.46, 0.16, segs=14, r2=0.14)
            ly_sp = -roof_d * 0.24
            lz_sp = roof_z0 + roof_h * 0.52 + 0.11
            for sp_x in (-1.55, 0.0, 1.55):
                kit_box("MetalDark", hpt(sp_x, ly_sp, lz_sp), (1.30, 1.52, 0.05), rot_deg=(slope_deg, 0, yaw))
                kit_box("SolarBlue", hpt(sp_x, ly_sp - 0.015, lz_sp + 0.032), (1.22, 1.44, 0.03), rot_deg=(slope_deg, 0, yaw))
            # Low Volcanic Basalt Stone Yard Wall (올레담) contour-grounded & road-cleared around the cement house!
            wy_yard = -d * 0.50 - 1.50
            for gp_x in (-0.65, 1.35):
                gpx, gpy, _ = hpt(gp_x, wy_yard, 0.0)
                if not is_on_jeju_road(gpx, gpy, pad_alley=1.45, pad_coast=2.50):
                    gpz = hill_z(gpx, gpy)
                    kit_box("JejuBasalt", (gpx, gpy, gpz + 0.52), (0.42, 0.42, 1.08), rot_deg=(0, 0, yaw))
                    kit_box("ConcreteTTP", (gpx, gpy, gpz + 1.08), (0.48, 0.48, 0.06), rot_deg=(0, 0, yaw))
            for wx_s in (-3.25, -2.70, -2.15, -1.60, -1.12, 1.82, 2.35, 2.85):
                spx, spy, _ = hpt(wx_s, wy_yard, 0.0)
                if not is_on_jeju_road(spx, spy, pad_alley=1.45, pad_coast=2.50):
                    spz = hill_z(spx, spy)
                    kit_ico("JejuBasalt", (spx, spy, spz + 0.22), (0.32, 0.26, 0.28), subdiv=1)
                    kit_ico("JejuBasalt", (spx + 0.06, spy, spz + 0.56), (0.27, 0.23, 0.24), subdiv=1)
            for sgn_w in (-1.0, 1.0):
                for wy_s in (-3.15, -2.55, -1.95, -1.35):
                    spx, spy, _ = hpt(sgn_w * 3.50, wy_s, 0.0)
                    if not is_on_jeju_road(spx, spy, pad_alley=1.45, pad_coast=2.50):
                        spz = hill_z(spx, spy)
                        kit_ico("JejuBasalt", (spx, spy, spz + 0.22), (0.26, 0.32, 0.28), subdiv=1)
                        kit_ico("JejuBasalt", (spx, spy + 0.06, spz + 0.56), (0.23, 0.27, 0.24), subdiv=1)

        elif style == "doljip":
            # Renovated Authentic Jeju Dol-Jip (Deep Slope-Rooted Basalt Foundation + Standing-Seam Roof + 정낭 + 장독대!)
            w, d, h = 6.2, 4.0, 2.35
            create_box(f"JejuDoljip_Fnd_{idx}", col, (hx, hy, hz - 0.72), (w + 0.35, d + 0.35, 1.80), mats["JejuBasalt"], rot_deg=(0, 0, yaw), bevel=0.04)
            create_box(f"JejuDoljip_Wall_{idx}", col, (hx, hy, hz + h * 0.5), (w, d, h + 0.55), mats["JejuBasalt"], rot_deg=(0, 0, yaw), bevel=0.06)
            # Corner basalt quoins
            for qx in (-w * 0.5, w * 0.5):
                for qy in (-d * 0.5, d * 0.5):
                    kit_box("JejuBasalt", hpt(qx, qy, h * 0.5), (0.42, 0.42, h + 0.15), rot_deg=(0, 0, yaw))
            create_wedge_prism(f"JejuDoljip_Roof_{idx}", col, (hx, hy, hz + h + 0.15), w + 1.15, d + 1.15, 1.38, rmat, rot_deg=(0, 0, yaw), gable_mat=rmat)
            kit_box("RoofTile_Dark", (hx, hy, hz + h + 1.56), (0.28, d + 1.18, 0.14), rot_deg=(0, 0, yaw))
            # Standing-seam ribs & exposed rafter tails along front eave
            for rbi in range(9):
                rx_r = -w * 0.48 + rbi * (w * 0.96 / 8.0)
                kit_box("WoodDark", hpt(rx_r, -d * 0.62, h + 0.12), (0.07, 0.35, 0.09), rot_deg=(0, 0, yaw))
            # Basalt Chimney + Korean Wooden 툇마루 Porch & 디딤돌 Step
            kit_box("JejuBasalt", hpt(w * 0.36, d * 0.34, h + 1.25), (0.52, 0.52, 1.15), rot_deg=(0, 0, yaw))
            kit_box("ObsidianBlack", hpt(w * 0.36, d * 0.34, h + 1.85), (0.62, 0.62, 0.08), rot_deg=(0, 0, yaw))
            create_box(f"JejuDoljip_Porch_{idx}", col, hpt(0.0, -d * 0.62, 0.22), (w * 0.86, 0.98, 0.14), mats["WoodFloor"], rot_deg=(0, 0, yaw))
            kit_box("JejuBasalt", hpt(0.0, -d * 0.82, 0.08), (0.90, 0.52, 0.18), rot_deg=(0, 0, yaw))  # 디딤돌
            for wx_off in (-1.55, 0.0, 1.55):
                add_recessed_win(wx_off, -d * 0.50, 1.24, 1.06, 1.34, mullions=1, frame_mat="WoodDark")
            kit_box("StreetLampGlow", hpt(2.45, -d * 0.54, 1.72), (0.14, 0.14, 0.20), rot_deg=(0, 0, yaw))
            # High-Craft Iconic Jeju Jeongnang Gate (정주석 2개에 실제 구멍 홈 3개 + 자연 곡선 나무 정낭 3개 중 1개 비스듬히 내려둠 + 좌우 올레 돌담!) + Jangdokdae Onggi Jars!
            for jx in (-1.30, 1.30):
                # Sculpted tapered volcanic basalt Jeongjuseok pillar with 3 dark carved mortise sockets!
                kit_box("JejuBasalt", hpt(jx, -d * 1.18, 0.10), (0.44, 0.42, 0.22), rot_deg=(0, 0, yaw))
                kit_box("JejuBasalt", hpt(jx, -d * 1.18, 0.62), (0.32, 0.30, 1.08), rot_deg=(0, 0, yaw))
                kit_ico("JejuBasalt", hpt(jx, -d * 1.18, 1.18), (0.17, 0.16, 0.10), subdiv=2)
                for jz_h in (0.34, 0.66, 0.98):
                    kit_cyl("ObsidianBlack", hpt(jx, -d * 1.18, jz_h), 0.068, 0.34, segs=10, rot_deg=(0, 90, yaw))
            # 2 horizontal weathered cedar Jeongnang logs + 1 top log resting diagonally down to ground (authentic Jeju 'owner nearby' signal!)
            for jz_l, r_log in ((0.34, 0.052), (0.66, 0.048)):
                kit_cyl("WoodDark", hpt(0.0, -d * 1.18, jz_l), r_log, 2.95, segs=10, rot_deg=(0, 90, yaw), r2=r_log * 0.86)
            kit_cyl("WoodDark", hpt(0.15, -d * 1.24, 0.52), 0.048, 2.90, segs=10, rot_deg=(0, 70, yaw + 4), r2=0.040)
            # Flanking low volcanic basalt Olle gate wing walls
            for wx_g in (-2.45, 2.45):
                for sgi in range(4):
                    kit_ico("JejuBasalt", hpt(wx_g + (sgi - 1.5) * 0.48, -d * 1.18, 0.32), (0.32, 0.28, 0.36), subdiv=2)
                    kit_ico("JejuBasalt", hpt(wx_g + (sgi - 1.5) * 0.48 + 0.12, -d * 1.18, 0.72), (0.28, 0.25, 0.28), subdiv=2)
            kit_box("JejuBasalt", hpt(-w * 0.62, -0.4, 0.16), (1.35, 0.95, 0.32), rot_deg=(0, 0, yaw))
            for ji, (jox, joy, jsc) in enumerate([(-0.35, -0.18, 1.0), (0.05, -0.15, 0.85), (0.38, -0.12, 0.72), (-0.18, 0.22, 0.90)]):
                kit_cyl("OnggiClay", hpt(-w * 0.62 + jox, -0.4 + joy, 0.32 + 0.24 * jsc), 0.18 * jsc, 0.48 * jsc, segs=10, r2=0.14 * jsc)

        else:
            # Rural Jeju Cement & Corrugated Colored Panel-Roof Farmhouse (시멘트 하단 + 미장 상단 + 팔레트/칼라강판 리브 지붕 + 태양광 + 감귤 하우스!)
            w, d, h = 5.4, 3.8, 2.55
            create_box(f"JejuRural_Plinth_{idx}", col, (hx, hy, hz - 0.68), (w + 0.35, d + 0.35, 1.85), mats["JejuBasalt"], rot_deg=(0, 0, yaw), bevel=0.04)
            # Cohesive Jeju cement lower wall (ConcreteTTP) + upper cement plaster band (PlasterWall) + belt trim
            create_box(f"JejuRural_BodyLow_{idx}", col, (hx, hy, hz + 0.10 + 0.74), (w, d, 1.48), mats["ConcreteTTP"], rot_deg=(0, 0, yaw))
            create_box(f"JejuRural_BodyTop_{idx}", col, (hx, hy, hz + 0.10 + 1.48 + 0.535), (w - 0.03, d - 0.03, 1.07), mats["PlasterWall"], rot_deg=(0, 0, yaw))
            kit_box("ConcreteTTP", hpt(0.0, 0.0, 1.58), (w + 0.10, d + 0.10, 0.09), rot_deg=(0, 0, yaw))
            # Corrugated colored panel pitched roof (ridge along local X -> 12 raised panel ribs facing veranda!)
            roof_w, roof_d, roof_h, roof_z0 = w + 0.96, d + 0.96, 1.24, h + 0.08
            create_wedge_prism(f"JejuRural_Roof_{idx}", col, (hx, hy, hz + roof_z0), roof_d, roof_w, roof_h, rmat, rot_deg=(0, 0, yaw + 90.0), gable_mat=mats["ConcreteTTP"])
            slope_deg = add_corrugated_roof_ribs(rmat_key, roof_w, roof_d, roof_h, roof_z0, 12, hpt, yaw)
            # Half-round rain gutter + downspout + Yagi TV antenna + blue water tank!
            kit_cyl("MetalDark", hpt(0.0, -roof_d * 0.5 - 0.04, roof_z0 - 0.05), 0.055, roof_w + 0.08, segs=6, rot_deg=(0, 90, yaw))
            kit_cyl("MetalDark", hpt(w * 0.50 + 0.08, -d * 0.52, h * 0.52), 0.042, h, segs=6)
            kit_cyl("MetalDark", hpt(-1.8, 0.0, roof_z0 + roof_h + 0.75), 0.025, 1.45, segs=6)
            kit_cyl("MetalDark", hpt(-1.8, 0.0, roof_z0 + roof_h + 1.35), 0.018, 1.05, segs=6, rot_deg=(90, 0, yaw))
            kit_cyl("TruckBlue", hpt(-w * 0.68, 0.8, 1.45), 0.46, 0.95, segs=12)  # iconic Korean blue water tank!
            kit_box("MetalDark", hpt(-w * 0.68, 0.8, 0.52), (0.88, 0.88, 0.95), rot_deg=(0, 0, yaw))
            for wx_off in (-1.35, 1.35):
                add_recessed_win(wx_off, -d * 0.50, 1.38, 1.02, 0.68, mullions=1, frame_mat="StainlessSteel")
            kit_box("WoodDark", hpt(0.0, -d * 0.50, 1.00), (0.78, 0.10, 1.65), rot_deg=(0, 0, yaw))
            kit_box("GlassClear", hpt(0.0, -d * 0.66, 2.02), (1.55, 0.88, 0.05), rot_deg=(12, 0, yaw))  # polycarbonate door awning
            kit_box("CamelliaRed", hpt(-2.8, -d * 0.78, 1.02), (0.24, 0.16, 0.28), rot_deg=(0, 0, yaw))
            # Modern Jeju Rooftop Solar Panel Array (flush on front-facing corrugated slope!)
            ly_sp = -roof_d * 0.24
            lz_sp = roof_z0 + roof_h * 0.52 + 0.10
            for sp_x in (-1.35, 0.0, 1.35):
                kit_box("MetalDark", hpt(sp_x, ly_sp, lz_sp), (1.16, 1.44, 0.05), rot_deg=(slope_deg, 0, yaw))
                kit_box("SolarBlue", hpt(sp_x, ly_sp - 0.015, lz_sp + 0.032), (1.10, 1.36, 0.03), rot_deg=(slope_deg, 0, yaw))
            gh_c = hpt(w * 0.78 + 1.6, 0.8, 0.85)
            create_cylinder(f"JejuGreenhouse_{idx}", col, gh_c, 1.35, 5.2, mats["HanjiPaper"], segs=14, rot_deg=(90, 0, yaw))
            for rbi in range(6):
                kit_cyl("MetalDark", hpt(w * 0.78 + 1.6, -1.6 + rbi * 0.96, 0.85), 1.38, 0.04, segs=14, rot_deg=(90, 0, yaw))
            for ci in range(4):
                kit_box("OrangeAccent" if ci % 2 == 0 else "MultimeterYellow", hpt(w * 0.56 + (ci % 2) * 0.58, -1.85, 0.22 + (ci // 2) * 0.34), (0.54, 0.44, 0.32), rot_deg=(0, 0, yaw))

    # Flush all batched VistaKit bmeshes into crisp per-material meshes!
    for mkey, bm_k in kit_bms.items():
        if len(bm_k.verts) == 0:
            bm_k.free()
            continue
        km = bpy.data.meshes.new(f"Vista_Kit_{mkey}")
        bm_k.to_mesh(km)
        bm_k.free()
        ko = bpy.data.objects.new(f"Vista_Kit_{mkey}", km)
        ko.data.materials.append(mats[mkey])
        link_to_collection(ko, col)
        if mkey in ("JejuBasalt", "ChromeMirror", "ConcreteTTP", "FoliageGreen"):
            for p in ko.data.polygons:
                p.use_smooth = True
        add_uvs(ko, box_scale=0.8)
    kit_bms.clear()  # reuse kit_box()/kit_cyl() for the village shop storefront details (flushed again as Vista_ShopKit_*)

    # Layered Volcanic Basalt Stone Field & Alley Walls (제주 밭담·올레담 — breaks straight sightline naturally from house to coastal road!)
    batdam_walls = [
        (-1.2, 14.2, 11.5, 12),   # Foreground garden basalt 밭담 screening the curved alley naturally behind our yard!
        (9.2, 16.5, 9.2, 34),     # East-side curved alley border wall guiding the lane gently NE!
        (-10.5, 19.2, 9.5, 16),   # North side of curved alley framing the west reed meadow!
        (1.8, 22.8, 10.5, 22),    # Mid-ground stone field divider between alley & coastal road!
        (-8.0, 29.2, 10.0, 4),    # South verge 밭담 along West coastal road!
        (15.5, 27.0, 8.8, -10),   # East coastal field stone wall!
    ]
    kei_px, kei_py = -0.4, 21.2   # Casper/Ray kei car parking notch carved into the alley-side 밭담
    bm_alleys = bmesh.new()
    for widx, (wx, wy, wlen, wyaw) in enumerate(batdam_walls):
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
                if is_on_jeju_road(sx, sy, pad_alley=1.60, pad_coast=2.60):
                    continue
                if math.hypot(sx - kei_px, sy - kei_py) < 2.55:
                    continue
                sz = hill_z(sx, sy) + row_z + rng.uniform(-0.02, 0.02)
                res = bmesh.ops.create_icosphere(bm_alleys, subdivisions=1, radius=1.0)
                rx, ry_s, rz_s = rng.uniform(0.28, 0.36), rng.uniform(0.22, 0.30), rng.uniform(0.14, 0.19)
                rmat_s = Euler((rng.uniform(-0.18, 0.18), rng.uniform(-0.18, 0.18), wrad + rng.uniform(-0.25, 0.25)), "XYZ").to_matrix()
                for v in res["verts"]:
                    v.co = Vector((sx, sy, sz)) + rmat_s @ Vector((v.co.x * rx, v.co.y * ry_s, v.co.z * rz_s))
    for si in range(48):
        rx_s = -36.0 + si * 1.55 + rng.uniform(-0.45, 0.45)
        ry_s = 36.8 + rng.uniform(-1.0, 2.0)
        rz_s = -6.72 + rng.uniform(-0.18, 0.34)
        res = bmesh.ops.create_icosphere(bm_alleys, subdivisions=2, radius=1.0)
        sx_r, sy_r, sz_r = rng.uniform(0.75, 1.55), rng.uniform(0.60, 1.25), rng.uniform(0.32, 0.65)
        rmat_r = Euler((rng.uniform(-0.15, 0.15), rng.uniform(-0.15, 0.15), rng.uniform(0, 6.28)), "XYZ").to_matrix()
        for v in res["verts"]:
            vz_f = max(-0.68, min(0.68, v.co.z))
            v.co = Vector((rx_s, ry_s, rz_s)) + rmat_r @ Vector((v.co.x * sx_r, v.co.y * sy_r, vz_f * sz_r))
    am = bpy.data.meshes.new("Village_AlleyStoneWalls")
    bm_alleys.to_mesh(am)
    bm_alleys.free()
    aobj = bpy.data.objects.new("Village_AlleyStoneWalls", am)
    aobj.data.materials.append(mats["JejuBasalt"])
    link_to_collection(aobj, col)
    for p in aobj.data.polygons:
        p.use_smooth = True
    add_uvs(aobj, box_scale=0.8)

    # Real Poly Haven CC0 Photogrammetry Garden Trees (stripped of sparse confetti cards -> paired with lush Jeju_DeciduousTree_Leaves!)
    #   island_tree_01/02 = broadleaf coastal garden trees framing the veranda flanks; pine_tree_01 = seaward Jeju black pines (곰솔);
    #   shrub_03 understory clumps ground the hero trunks. reuse_mesh=True + do_outline=False -> one decimated import per model.
    island_tree_tris = 4800
    deciduous_tree_objs = []
    foreground_trees = [
        # (model, (x, y), height, yaw, understory shrubs)
        ("island_tree_01", (-8.2, 8.2), 4.6, 22, True),
        ("island_tree_02", (9.2, 8.4), 4.7, -38, True),
        ("island_tree_02", (-6.2, 6.8), 3.8, 110, True),
        ("island_tree_01", (6.4, 6.9), 3.9, -75, True),
        ("island_tree_02", (-6.5, -4.8), 3.9, 15, False),
        ("island_tree_01", (-0.9, -6.2), 4.3, 82, False),
        ("pine_tree_01", (7.4, -4.8), 5.0, 140, False),
        ("island_tree_01", (-12.5, 12.2), 5.1, 52, True),
        ("island_tree_02", (14.5, 12.8), 4.9, -18, True),
        ("pine_tree_01", (-21.0, 19.5), 5.6, 40, False),
        ("pine_tree_01", (24.5, 20.5), 5.7, -55, False),
        ("pine_tree_01", (-19.0, 33.5), 5.2, 88, False),
        ("pine_tree_01", (24.0, 33.0), 5.3, -28, False),
    ]
    for tidx, (t_model, (tx, ty), th, tyaw, t_under) in enumerate(foreground_trees):
        tz = hill_z(tx, ty) if ty > 5.0 else -0.24
        t_tris = 4200 if t_model == "pine_tree_01" else island_tree_tris
        t_obj = import_cc0_prop(
            t_model, col, f"JejuGardenTree_{tidx:02d}", (tx, ty, tz - 0.12), target_height=th, rot_deg=(0, 0, tyaw),
            max_tris=t_tris, is_foliage=True, do_outline=False, reuse_mesh=True,
        )
        if t_obj is not None and t_model in ("island_tree_01", "island_tree_02"):
            deciduous_tree_objs.append((t_obj, th))
        if t_under:
            ur = math.radians(tyaw)
            ux = tx + 0.58 * math.cos(ur) - 0.24 * math.sin(ur)
            uy = ty + 0.58 * math.sin(ur) + 0.24 * math.cos(ur)
            uz = hill_z(ux, uy) if uy > 5.0 else -0.24
            import_cc0_prop(
                "shrub_03", col, f"JejuGardenTree_{tidx:02d}_Understory", (ux, uy, uz - 0.04), target_height=0.64,
                rot_deg=(0, 0, tyaw + 45), max_tris=2600, is_foliage=True, do_outline=False, reuse_mesh=True,
            )

    # Compact Poly Haven CC0 Shrubs strictly outside the courtyard basalt wall (y >= 6.22 -> ZERO veranda weeds!)
    foreground_shrubs = [
        ("shrub_03", (-2.1, 6.28), 0.62, 12),
        ("shrub_03", (0.4, 6.32), 0.58, 88),
        ("shrub_03", (2.7, 6.30), 0.62, -32),
        ("shrub_03", (-4.8, 6.22), 0.74, 55),
        ("shrub_03", (4.7, 6.28), 0.74, 145),
        ("shrub_03", (-5.8, -4.40), 0.68, -18),
        ("shrub_03", (-1.4, -4.95), 0.72, 74),
        ("shrub_03", (7.85, -2.55), 0.88, 200),
    ]
    for fidx, (mid, (fx, fy), fh, fyaw) in enumerate(foreground_shrubs):
        fz = hill_z(fx, fy) if fy > 5.0 else -0.24
        import_cc0_prop(mid, col, f"CC0_GardenShrub_{fidx:02d}", (fx, fy, fz), target_height=fh, rot_deg=(0, 0, fyaw), max_tris=2600, is_foliage=True, do_outline=False, reuse_mesh=True)

    # Real Poly Haven Photogrammetry CC0 Nature Assets (GPU-instanced via reuse_mesh=True for photorealistic grass, wildflowers, coastal basalt rocks & coastal pines!)
    photo_grass_spots = [
        (-4.5, 6.5, 0.42, 12), (-2.6, 6.8, 0.38, 65), (-0.4, 6.5, 0.36, 130), (1.8, 6.7, 0.40, -40), (4.2, 6.5, 0.42, 85),
        (-6.2, 9.2, 0.48, 22), (-1.2, 8.6, 0.38, -75), (3.4, 9.4, 0.44, 155), (6.5, 9.8, 0.46, 10),
        (-7.8, 14.5, 0.50, 95), (5.8, 14.2, 0.48, -28), (-5.2, 20.5, 0.52, 44), (8.2, 19.6, 0.50, 120),
        (-2.2, 26.8, 0.48, -55), (10.5, 26.2, 0.52, 70), (1.5, 33.5, 0.50, 15),
    ]
    for gi, (gx, gy, gh, gyaw) in enumerate(photo_grass_spots):
        import_cc0_prop("grass_medium_01", col, f"CC0_PhotoGrass_{gi:02d}", (gx, gy, hill_z(gx, gy) - 0.04), target_height=gh, rot_deg=(0, 0, gyaw), max_tris=2200, is_foliage=True, do_outline=False, reuse_mesh=True)

    # Lush photogrammetry coastal grass clumps (grass_medium_02) strictly outside courtyard wall (y >= 6.25) & every stone 밭담 edge
    edge_grass_spots = [(-5.9, 6.25), (-3.4, 6.25), (-0.9, 6.32), (1.55, 6.30), (3.7, 6.28), (5.9, 6.25)]
    for (wx, wy, wlen, wyaw) in batdam_walls:
        wrad = math.radians(wyaw)
        c_w, s_w = math.cos(wrad), math.sin(wrad)
        n_c = max(2, int(wlen / 2.2))
        for ci in range(n_c):
            t_off = -wlen * 0.5 + (ci + 0.5) * (wlen / n_c) + rng.uniform(-0.3, 0.3)
            off = (1.0 if ci % 2 == 0 else -1.0) * rng.uniform(0.42, 0.62)
            gx = wx + t_off * c_w - s_w * off
            gy = wy + t_off * s_w + c_w * off
            if is_on_jeju_road(gx, gy, pad_alley=1.30, pad_coast=2.30) or math.hypot(gx - kei_px, gy - kei_py) < 2.6:
                continue
            edge_grass_spots.append((gx, gy))
    for egi, (gx, gy) in enumerate(edge_grass_spots):
        gz = hill_z(gx, gy) if gy > 5.0 else -0.22
        import_cc0_prop(
            "grass_medium_02", col, f"CC0_EdgeGrass_{egi:02d}", (gx, gy, gz - 0.04), target_height=rng.uniform(0.34, 0.52),
            rot_deg=(0, 0, rng.uniform(0.0, 360.0)), max_tris=1200, is_foliage=True, do_outline=False, reuse_mesh=True,
        )

    photo_flower_spots = [
        (-3.2, 7.6, 0.34, 18), (0.8, 7.8, 0.32, 94), (3.9, 8.2, 0.35, -52),
        (-5.5, 11.8, 0.38, 45), (4.8, 12.4, 0.36, 130), (7.2, 15.8, 0.38, -20),
        (-7.4, 18.2, 0.40, 72), (6.4, 21.5, 0.38, 160), (9.2, 24.0, 0.40, -85),
    ]
    for fi, (fx, fy, fh, fyaw) in enumerate(photo_flower_spots):
        import_cc0_prop("flower_heliophila", col, f"CC0_PhotoFlower_{fi:02d}", (fx, fy, hill_z(fx, fy) - 0.03), target_height=fh, rot_deg=(0, 0, fyaw), max_tris=1800, is_foliage=True, do_outline=False, reuse_mesh=True)

    photo_coast_rocks = [
        (-16.5, 38.5, 1.45, 20), (-11.0, 39.2, 1.35, 85), (-5.8, 39.8, 1.25, -30), (6.5, 39.5, 1.30, 140),
        (12.2, 39.0, 1.40, 55), (18.5, 38.5, 1.50, -65), (24.5, 39.2, 1.65, 110), (-22.0, 39.0, 1.60, 175),
    ]
    for ri, (rx, ry, rh, ryaw) in enumerate(photo_coast_rocks):
        import_cc0_prop("coast_rocks_01", col, f"CC0_CoastRock_{ri:02d}", (rx, ry, -6.75), target_height=rh, rot_deg=(0, 0, ryaw), max_tris=2400, do_outline=False, reuse_mesh=True, tint_override=(0.24, 0.25, 0.27, 1.0))

    photo_pines = [
        (-13.5, 11.5, 5.4, 18), (-19.5, 22.5, 5.8, 92), (16.5, 12.2, 5.2, -40),
        (23.5, 22.0, 5.6, 135), (-25.5, 34.0, 5.5, 64), (27.0, 34.5, 5.4, -18),
        # Lush East open hill flank pines & coastal trees (eliminates bare right-hand slope!)
        (23.0, 11.2, 5.5, 30), (28.5, 12.6, 5.9, -62), (34.5, 14.2, 6.2, 115),
        (39.0, 18.5, 6.0, 48), (35.0, 21.0, 5.4, -85), (41.5, 25.5, 6.3, 142),
        (36.5, 32.5, 5.8, 22), (43.0, 33.0, 6.1, -35),
        # Lush West hill flank pines framing the western village & Oreum apron
        (-24.5, 11.8, 5.6, -24), (-31.0, 12.8, 6.0, 74), (-37.5, 23.0, 6.2, -110),
        (-33.5, 28.5, 5.8, 42), (-39.5, 31.5, 6.1, 158), (-29.5, 21.0, 5.5, -52),
    ]
    for pi, (px, py, ph, pyaw) in enumerate(photo_pines):
        if is_on_jeju_road(px, py, pad_alley=1.8, pad_coast=2.8) or is_near_house(px, py, pad=0.65):
            continue
        t_mdl = "pine_tree_01" if (pi % 3 != 2) else ("island_tree_01" if px > 0 else "island_tree_02")
        t_max = 4200 if t_mdl == "pine_tree_01" else island_tree_tris
        t_obj = import_cc0_prop(t_mdl, col, f"CC0_CoastalPine_{pi:02d}", (px, py, hill_z(px, py) - 0.15), target_height=ph, rot_deg=(0, 0, pyaw), max_tris=t_max, is_foliage=True, do_outline=False, reuse_mesh=True)
        if t_obj is not None and t_mdl in ("island_tree_01", "island_tree_02"):
            deciduous_tree_objs.append((t_obj, ph))

    # Lush Volumetric Broadleaf Tree Canopies (`Jeju_DeciduousTree_Leaves`, Mat_TreeLeafCanopy)
    # Wraps EVERY `island_tree_01` & `island_tree_02` sculpted trunk/branch skeleton with 38-42 layered,
    # multi-angle, gently cupped crossed leaf-branch cards -> rich AAA foliage + seasonal Unity leaf shedding/regrowth!
    bm_leaves = bmesh.new()
    leaf_uv = bm_leaves.loops.layers.uv.verify()
    rng_lf = random.Random(4049)

    def add_cupped_leaf_card(center: Vector, u_axis: Vector, v_axis: Vector, n_axis: Vector, w_c: float, h_c: float, cup_d: float, flip_u: bool):
        rows_l = []
        for rv, vt in enumerate((0.0, 0.5, 1.0)):
            sv = (vt - 0.5) * 2.0
            row_l = []
            for cu, ut in enumerate((0.0, 0.5, 1.0)):
                su = (ut - 0.5) * 2.0
                # Gentle spherical dome cupping outward along n_axis so sunlight wraps volumetrically around the crown!
                dome = cup_d * (1.0 - 0.5 * (su * su + sv * sv))
                pos = center + u_axis * (su * w_c * 0.5) + v_axis * (sv * h_c * 0.5) + n_axis * dome
                row_l.append(bm_leaves.verts.new(pos))
            rows_l.append(row_l)
        u_vals = (1.0, 0.5, 0.0) if flip_u else (0.0, 0.5, 1.0)
        v_vals = (0.0, 0.5, 1.0)
        for rv in range(2):
            for cu in range(2):
                f_l = bm_leaves.faces.new((rows_l[rv][cu], rows_l[rv][cu + 1], rows_l[rv + 1][cu + 1], rows_l[rv + 1][cu]))
                f_l.smooth = True
                uvs = (
                    (u_vals[cu], v_vals[rv]),
                    (u_vals[cu + 1], v_vals[rv]),
                    (u_vals[cu + 1], v_vals[rv + 1]),
                    (u_vals[cu], v_vals[rv + 1]),
                )
                for lp, uvc in zip(f_l.loops, uvs):
                    lp[leaf_uv].uv = uvc

    for t_obj, th in deciduous_tree_objs:
        mw_t = Matrix.Translation(t_obj.location) @ t_obj.rotation_euler.to_matrix().to_4x4()
        w_verts = [mw_t @ v.co for v in t_obj.data.vertices]
        if not w_verts:
            continue
        z_min = min(v.z for v in w_verts)
        z_max = max(v.z for v in w_verts)
        h_t = max(1.5, z_max - z_min)
        upper_v = [v for v in w_verts if v.z >= z_min + h_t * 0.44]
        if not upper_v:
            upper_v = w_verts
        cx_t = sum(v.x for v in upper_v) / float(len(upper_v))
        cy_t = sum(v.y for v in upper_v) / float(len(upper_v))
        crown_c = Vector((cx_t, cy_t, z_min + h_t * 0.62))
        # Favor outer branch tips & upper forks, spaced cleanly via greedy minimum-distance filter
        upper_sorted = sorted(upper_v, key=lambda v: (v - crown_c).length + rng_lf.uniform(-0.25, 0.25), reverse=True)
        anchors = []
        target_anchors = 40
        for min_sp in (h_t * 0.145, h_t * 0.105, h_t * 0.070):
            min_sp2 = min_sp * min_sp
            for v in upper_sorted:
                if len(anchors) >= target_anchors:
                    break
                if all((v - a).length_squared >= min_sp2 for a in anchors):
                    anchors.append(v)
            if len(anchors) >= 34:
                break
        # Add 4-6 crown-apex fill anchors so the top silhouette is always lush & full
        crown_r = max(0.85, min(2.4, h_t * 0.36))
        while len(anchors) < 38:
            ang_f = rng_lf.uniform(0.0, 6.283)
            rad_f = crown_r * rng_lf.uniform(0.22, 0.88)
            zf = z_min + h_t * rng_lf.uniform(0.62, 0.96)
            anchors.append(Vector((cx_t + math.cos(ang_f) * rad_f, cy_t + math.sin(ang_f) * rad_f, zf)))

        sc_t = max(0.84, min(1.22, h_t / 4.4))
        for p_a in anchors:
            out_v = p_a - crown_c
            if out_v.length < 0.08:
                out_v = Vector((rng_lf.uniform(-1, 1), rng_lf.uniform(-1, 1), 0.9))
            out_n = (out_v.normalized() + Vector((0.0, 0.0, 0.38))).normalized()
            ref_up = Vector((0.0, 0.0, 1.0)) if abs(out_n.z) < 0.88 else Vector((1.0, 0.0, 0.0))
            t_u = out_n.cross(ref_up).normalized()
            t_v = t_u.cross(out_n).normalized()
            # Place a crossed pair of gently cupped leaf-branch clusters at each branch anchor (volumetric from ALL angles!)
            for ci_l in range(2):
                spin = rng_lf.uniform(0.0, 6.283) if ci_l == 0 else (rng_lf.uniform(1.15, 2.00))
                if ci_l == 0:
                    ca_u = t_u * math.cos(spin) + t_v * math.sin(spin)
                    ca_v = -t_u * math.sin(spin) + t_v * math.cos(spin)
                    tilt = rng_lf.uniform(0.28, 0.58)
                    c_n = (out_n * (1.0 - tilt) + ca_v * tilt).normalized()
                    c_v = c_n.cross(ca_u).normalized()
                    c_u = ca_u
                    pos_c = p_a + out_n * rng_lf.uniform(0.04, 0.22)
                else:
                    # Intersecting perpendicular card rotated ~75° around branch axis for full 3D crown volume
                    c_n = (t_u * math.cos(spin) + out_n * math.sin(spin) + Vector((0.0, 0.0, 0.25))).normalized()
                    c_u = c_n.cross(Vector((0.0, 0.0, 1.0)) if abs(c_n.z) < 0.9 else Vector((1.0, 0.0, 0.0))).normalized()
                    c_v = c_n.cross(c_u).normalized()
                    pos_c = p_a + Vector((rng_lf.uniform(-0.14, 0.14), rng_lf.uniform(-0.14, 0.14), rng_lf.uniform(-0.08, 0.14)))
                wc = rng_lf.uniform(0.95, 1.55) * sc_t
                hc = rng_lf.uniform(0.90, 1.45) * sc_t
                add_cupped_leaf_card(pos_c, c_u, c_v, c_n, wc, hc, rng_lf.uniform(0.10, 0.17) * sc_t, rng_lf.random() < 0.5)

    lf_mesh = bpy.data.meshes.new("Jeju_DeciduousTree_Leaves")
    bm_leaves.to_mesh(lf_mesh)
    bm_leaves.free()
    lf_obj = bpy.data.objects.new("Jeju_DeciduousTree_Leaves", lf_mesh)
    lf_obj.data.materials.append(mats["TreeLeafCanopy"])
    link_to_collection(lf_obj, col)
    ensure_lightmap_uv(lf_obj)

    # Photorealistic GPU-instanced CC0 coastal shrubs (`shrub_03`) across near/mid East & West hillside flanks!
    # Replaces low-poly green blobs on the visible right-hand slope with real photogrammetry evergreen foliage.
    hill_photo_shrubs = [
        # East open hill flank (x = 12..34, y = 6..32)
        (12.2,  7.4, 1.05,  18), (15.2,  8.8, 1.25,  94), (18.4,  9.2, 1.35, -42), (21.8,  8.6, 1.40, 145),
        (25.5, 10.4, 1.48,  62), (29.8, 11.8, 1.55, -18), (13.6, 11.4, 1.18, 128), (17.2, 12.6, 1.28,  34),
        (22.4, 14.2, 1.38, -76), (27.4, 15.2, 1.45, 162), (31.8, 16.5, 1.52,  52), (18.2, 19.2, 1.25, -24),
        (23.2, 23.4, 1.32,  88), (29.5, 21.5, 1.42, -55), (26.0, 27.8, 1.36, 112), (32.4, 29.8, 1.48,  15),
        (22.5, 34.5, 1.20, -90), (29.0, 35.0, 1.32,  46),
        # West hillside flank (x = -34..-12, y = 7..33)
        (-13.2,  9.2, 1.15,  40), (-16.8, 10.5, 1.30, -68), (-21.4, 11.8, 1.42, 134), (-26.8, 13.4, 1.48,  22),
        (-31.2, 15.5, 1.52, -35), (-20.2, 17.0, 1.26,  92), (-27.8, 19.8, 1.38, -120), (-32.4, 24.0, 1.46,  64),
        (-24.2, 29.5, 1.35, 158), (-31.5, 31.0, 1.42, -48), (-18.5, 33.8, 1.22,  14), (-28.0, 35.5, 1.34, 106),
    ]
    for hsi, (hsx, hsy, hsh, hsyaw) in enumerate(hill_photo_shrubs):
        if is_on_jeju_road(hsx, hsy, pad_alley=1.85, pad_coast=2.80) or is_near_house(hsx, hsy, pad=0.60):
            continue
        import_cc0_prop("shrub_03", col, f"CC0_HillShrub_{hsi:02d}", (hsx, hsy, hill_z(hsx, hsy) - 0.08), target_height=hsh, rot_deg=(0, 0, hsyaw), max_tris=2600, is_foliage=True, do_outline=False, reuse_mesh=True)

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
    # F. LIVING JEJU SEASIDE VILLAGE SHOPS (24H CONVENIENCE STORE + LOCAL MART)
    #    + COASTAL ROAD STREETLAMPS (해안도로 가로등) + 3 JEJU OFFSHORE WIND TURBINES (풍력발전기)!
    # =====================================================================
    # 1. Authentic Jeju Seaside 24h Convenience Store (제주 24시 해안 편의점) at (15.4, 24.8, yaw=-12 deg)
    #    Real architectural depth: rear service block + side piers + header frame a 1.6m-deep recessed clear-glass storefront
    #    with slim anodized-black mullions, sliding double entrance doors, lit interior (backdrop + 3D gondolas + LED strips).
    csx, csy, csyaw = 15.4, 24.8, -12.0
    csz = hill_z(csx, csy)
    csr = math.radians(csyaw)
    csc, css = math.cos(csr), math.sin(csr)
    def cspt(lx, ly, lz):
        return (csx + lx * csc - ly * css, csy + lx * css + ly * csc, csz + lz)
    cs_rot = (0, 0, csyaw)
    cs_face = Vector((css, -csc, 0.0))  # storefront outward normal (local -Y, toward village & terrace)

    def csk(mkey: str, lx: float, ly: float, lz: float, size):
        kit_box(mkey, cspt(lx, ly, lz), size, rot_deg=cs_rot)

    create_box("JejuConvStore_Plinth", col, (csx, csy, csz - 0.72), (7.6, 5.4, 1.95), mats["ConcreteTTP"], rot_deg=cs_rot)
    create_box("JejuConvStore_Body", col, cspt(0.0, 0.9, 1.72), (6.6, 2.6, 3.10), mats["CeramicWhite"], rot_deg=cs_rot, bevel=0.03)
    for side_tag, sx_p in (("L", -3.16), ("R", 3.16)):
        create_box(f"JejuConvStore_Pier_{side_tag}", col, cspt(sx_p, -1.3, 1.72), (0.28, 1.8, 3.10), mats["CeramicWhite"], rot_deg=cs_rot, bevel=0.02)
    create_box("JejuConvStore_Header", col, cspt(0.0, -1.3, 2.985), (6.04, 1.8, 0.57), mats["CeramicWhite"], rot_deg=cs_rot)
    create_box("JejuConvStore_FloorSlab", col, cspt(0.0, -1.3, 0.235), (6.04, 1.8, 0.13), mats["JejuBasalt"], rot_deg=cs_rot)
    create_box("JejuConvStore_InteriorFloor", col, cspt(0.0, -1.2, 0.305), (6.02, 1.6, 0.012), mats["TerrazzoStone"], rot_deg=cs_rot)
    create_box("JejuConvStore_Parapet", col, cspt(0.0, 0.0, 3.48), (6.8, 4.6, 0.52), mats["SteelAnthracite"], rot_deg=cs_rot)
    # Illuminated interior rear backdrop (exact (0,0)..(1,1) UVs) 1.6m behind the glass
    create_decal_quad("JejuConvStore_InteriorBackdrop", col, cspt(0.0, -0.405, 1.50), 6.0, 2.40, cs_face, mats["ConvStoreInterior"])
    # Bright glowing 24h Convenience Store Signboard facing village & terrace (-Y local)
    create_box("JejuConvStore_SignBox", col, cspt(0.0, -2.26, 3.12), (6.2, 0.16, 0.78), mats["ObsidianBlack"], rot_deg=cs_rot)
    create_decal_quad("JejuConvStore_SignFront", col, cspt(0.0, -2.35, 3.12), 6.0, 0.72, cs_face, mats["ConvStoreSign"])

    # Recessed clear-glass storefront (glass line 0.2m behind the pier faces)
    gy_f = -2.0
    for gx_c in (-1.97, 1.97):
        csk("GlassClear", gx_c, gy_f, 1.50, (2.10, 0.012, 2.36))
    csk("GlassClear", 0.0, gy_f, 2.43, (1.84, 0.012, 0.50))
    for mx_s in (-3.02, -2.0, -0.92, 0.92, 2.0, 3.02):
        csk("ObsidianBlack", mx_s, gy_f, 1.50, (0.05, 0.08, 2.40))
    csk("ObsidianBlack", 0.0, gy_f, 2.68, (6.08, 0.08, 0.06))
    csk("ObsidianBlack", 0.0, gy_f, 0.335, (6.08, 0.10, 0.05))
    csk("ObsidianBlack", 0.0, gy_f, 2.16, (1.84, 0.08, 0.06))
    csk("ObsidianBlack", 0.0, gy_f - 0.07, 2.27, (0.30, 0.05, 0.07))  # automatic-door motion sensor
    # Sliding double entrance doors on offset tracks + vertical chrome pull handles on the glass
    for leaf_x, leaf_y, hdl_x in ((-0.45, gy_f - 0.035, -0.10), (0.45, gy_f - 0.065, 0.10)):
        csk("GlassClear", leaf_x, leaf_y, 1.23, (0.86, 0.010, 1.70))
        for st_dx in (-0.45, 0.45):
            csk("ObsidianBlack", leaf_x + st_dx, leaf_y, 1.23, (0.04, 0.035, 1.82))
        csk("ObsidianBlack", leaf_x, leaf_y, 2.115, (0.94, 0.035, 0.05))
        csk("ObsidianBlack", leaf_x, leaf_y, 0.37, (0.94, 0.035, 0.10))
        kit_cyl("ChromeMirror", cspt(hdl_x, leaf_y - 0.05, 1.08), 0.012, 0.46, segs=10)
        for hz in (0.90, 1.26):
            kit_cyl("ChromeMirror", cspt(hdl_x, leaf_y - 0.026, hz), 0.007, 0.05, segs=8, rot_deg=(90, 0, csyaw))

    # 2 interior 3D snack gondola shelves stocked with colourful product rows + 3 cool ceiling LED light strips
    prod_keys = ("OrangeAccent", "TruckBlue", "CamelliaRed", "MultimeterYellow", "CabinetSage", "CeramicWhite", "ParcelKraft")
    for gx_c in (-1.75, 1.75):
        csk("ObsidianBlack", gx_c, -1.15, 0.37, (1.70, 0.50, 0.12))
        csk("CeramicWhite", gx_c, -1.15, 1.00, (1.70, 0.04, 1.38))
        for sd in (-1.0, 1.0):
            for lvl in range(4):
                zl = 0.52 + lvl * 0.31
                csk("StainlessSteel", gx_c, -1.15 + sd * 0.13, zl, (1.66, 0.22, 0.018))
                if sd < 0:
                    for pi_s in range(7):
                        ph_s = rng.uniform(0.12, 0.22)
                        csk(prod_keys[(lvl * 3 + pi_s + int(gx_c > 0)) % len(prod_keys)], gx_c - 0.71 + pi_s * 0.237, -1.28, zl + 0.009 + ph_s * 0.5, (0.19, 0.16, ph_s))
    for led_y in (-1.75, -1.15, -0.60):
        csk("FishingLampCool", 0.0, led_y, 2.688, (5.6, 0.07, 0.02))

    # Concrete/basalt tiled exterior wainscot + cast-concrete cap trim
    for sx_p in (-3.16, 3.16):
        csk("JejuBasalt", sx_p, -2.22, 0.56, (0.30, 0.04, 0.62))
        csk("ConcreteTTP", sx_p, -2.235, 0.895, (0.32, 0.07, 0.05))
        csk("JejuBasalt", sx_p * 1.05, 0.0, 0.56, (0.04, 4.44, 0.62))
        csk("ConcreteTTP", sx_p * 1.05, 0.0, 0.895, (0.07, 4.46, 0.05))
    csk("JejuBasalt", 0.0, 2.22, 0.56, (6.68, 0.04, 0.62))
    csk("ConcreteTTP", 0.0, 2.235, 0.895, (6.70, 0.07, 0.05))
    # Roof parapet coping ring
    for cy_c in (-2.22, 2.22):
        csk("ConcreteTTP", 0.0, cy_c, 3.77, (6.92, 0.30, 0.06))
    for cx_c in (-3.31, 3.31):
        csk("ConcreteTTP", cx_c, 0.0, 3.77, (0.30, 4.72, 0.06))
    # Overhanging fascia canopy + 3 warm recessed exterior downlights
    csk("SteelAnthracite", 0.0, -2.65, 2.67, (6.90, 0.90, 0.10))
    csk("CeramicWhite", 0.0, -2.65, 2.616, (6.80, 0.86, 0.008))
    for dl_x in (-2.0, 0.0, 2.0):
        kit_cyl("MetalDark", cspt(dl_x, -2.72, 2.607), 0.085, 0.012, segs=16)
        kit_cyl("StreetLampGlow", cspt(dl_x, -2.72, 2.599), 0.060, 0.008, segs=16)

    # Outdoor Convenience Store Wooden Parasol Table + White Ice Chest + Rooftop Solar Panels!
    create_cylinder("JejuConvStore_ParasolPole", col, cspt(-2.1, -3.15, 1.28), 0.028, 2.35, mats["MetalDark"], segs=10)
    create_cylinder("JejuConvStore_ParasolTop", col, cspt(-2.1, -3.15, 2.42), 1.05, 0.28, mats["CabinetSage"], segs=10, radius2=0.06)
    create_cylinder("JejuConvStore_TableTop", col, cspt(-2.1, -3.15, 0.80), 0.52, 0.06, mats["WoodDeck"], segs=14)
    create_box("JejuConvStore_IceChest", col, cspt(2.35, -2.55, 0.56), (1.05, 0.62, 0.84), mats["CeramicWhite"], rot_deg=cs_rot, bevel=0.02)
    for sp_c in (-1.6, 0.0, 1.6):
        create_box(f"JejuConvStore_Solar_{sp_c:+.1f}", col, cspt(sp_c, 0.2, 3.92), (1.35, 1.65, 0.05), mats["SolarBlue"], rot_deg=(-22, 0, csyaw))

    # 2. Cozy Jeju Local Neighborhood Mart (동네 마트) on West Village Corner at (-12.4, 21.8, yaw=+14 deg)
    #    Same real-depth treatment: 1.2m recessed glazed shopfront between basalt-wainscot piers, warm-lit interior.
    lmx, lmy, lmyaw = -12.4, 21.8, 14.0
    lmz = hill_z(lmx, lmy)
    lmr = math.radians(lmyaw)
    lmc, lms = math.cos(lmr), math.sin(lmr)
    def lmpt(lx, ly, lz):
        return (lmx + lx * lmc - ly * lms, lmy + lx * lms + ly * lmc, lmz + lz)
    lm_rot = (0, 0, lmyaw)
    lm_face = Vector((lms, -lmc, 0.0))

    def lmk(mkey: str, lx: float, ly: float, lz: float, size):
        kit_box(mkey, lmpt(lx, ly, lz), size, rot_deg=lm_rot)

    create_box("JejuLocalMart_Plinth", col, (lmx, lmy, lmz - 0.72), (6.4, 4.8, 1.95), mats["JejuBasalt"], rot_deg=lm_rot)
    create_box("JejuLocalMart_Body", col, lmpt(0.0, 0.6, 1.60), (5.6, 2.8, 2.88), mats["PlasterWall"], rot_deg=lm_rot)
    for side_tag, sx_p in (("L", -2.55), ("R", 2.55)):
        create_box(f"JejuLocalMart_Pier_{side_tag}", col, lmpt(sx_p, -1.4, 1.60), (0.50, 1.2, 2.88), mats["PlasterWall"], rot_deg=lm_rot)
    create_box("JejuLocalMart_Header", col, lmpt(0.0, -1.4, 2.58), (4.6, 1.2, 0.92), mats["PlasterWall"], rot_deg=lm_rot)
    create_box("JejuLocalMart_FloorSlab", col, lmpt(0.0, -1.4, 0.22), (4.6, 1.2, 0.12), mats["JejuBasalt"], rot_deg=lm_rot)
    create_box("JejuLocalMart_InteriorFloor", col, lmpt(0.0, -1.32, 0.286), (4.58, 1.04, 0.012), mats["WoodDeck"], rot_deg=lm_rot)
    create_box("JejuLocalMart_Roof", col, lmpt(0.0, 0.0, 3.12), (5.9, 4.3, 0.24), mats["RoofTile_Orange"], rot_deg=lm_rot)
    create_decal_quad("JejuLocalMart_InteriorBackdrop", col, lmpt(0.0, -0.805, 1.20), 4.6, 1.84, lm_face, mats["ConvStoreInterior"])
    create_box("JejuLocalMart_SignBox", col, lmpt(0.0, -2.06, 2.74), (4.8, 0.15, 0.72), mats["WoodDark"], rot_deg=lm_rot)
    create_decal_quad("JejuLocalMart_SignFront", col, lmpt(0.0, -2.15, 2.74), 4.6, 0.66, lm_face, mats["LocalMartSign"])
    create_box("JejuLocalMart_Awning", col, lmpt(0.0, -2.42, 2.18), (5.2, 0.96, 0.08), mats["TruckBlue"], rot_deg=(18, 0, lmyaw))
    # Glazed shopfront with dark aluminium frames + sliding double doors + chrome pulls
    lgy = -1.85
    for gx_c in (-1.55, 1.55):
        lmk("GlassClear", gx_c, lgy, 1.20, (1.50, 0.012, 1.80))
    for mx_s in (-2.3, -0.8, 0.8, 2.3):
        lmk("MetalDark", mx_s, lgy, 1.20, (0.05, 0.07, 1.84))
    lmk("MetalDark", 0.0, lgy, 2.10, (4.64, 0.07, 0.05))
    lmk("MetalDark", 0.0, lgy, 0.31, (4.64, 0.09, 0.05))
    for leaf_x, leaf_y, hdl_x in ((-0.40, lgy - 0.03, -0.08), (0.40, lgy - 0.06, 0.08)):
        lmk("GlassClear", leaf_x, leaf_y, 1.17, (0.74, 0.010, 1.62))
        for st_dx in (-0.39, 0.39):
            lmk("MetalDark", leaf_x + st_dx, leaf_y, 1.17, (0.04, 0.03, 1.74))
        lmk("MetalDark", leaf_x, leaf_y, 2.03, (0.82, 0.03, 0.05))
        lmk("MetalDark", leaf_x, leaf_y, 0.35, (0.82, 0.03, 0.09))
        kit_cyl("ChromeMirror", lmpt(hdl_x, leaf_y - 0.045, 1.05), 0.011, 0.40, segs=10)
    # Interior: snack gondola + tangerine produce display table + warm LED strips
    lmk("ObsidianBlack", -1.30, -1.20, 0.35, (1.40, 0.44, 0.12))
    lmk("CeramicWhite", -1.30, -1.20, 0.92, (1.40, 0.04, 1.22))
    for lvl in range(3):
        zl = 0.52 + lvl * 0.34
        lmk("StainlessSteel", -1.30, -1.32, zl, (1.36, 0.20, 0.018))
        for pi_s in range(6):
            ph_s = rng.uniform(0.12, 0.22)
            lmk(prod_keys[(lvl * 2 + pi_s) % len(prod_keys)], -1.88 + pi_s * 0.232, -1.33, zl + 0.009 + ph_s * 0.5, (0.18, 0.15, ph_s))
    lmk("WoodDark", 1.25, -1.25, 0.62, (1.30, 0.62, 0.05))
    for lg_x in (-0.6, 0.6):
        lmk("WoodDark", 1.25 + lg_x, -1.25, 0.45, (0.05, 0.56, 0.30))
    for ci_t in range(2):
        lmk("OrangeAccent", 0.85 + ci_t * 0.80, -1.25, 0.735, (0.52, 0.42, 0.17))
        for fr_i in range(5):
            kit_ico("TangerineOrange", lmpt(0.85 + ci_t * 0.80 + rng.uniform(-0.16, 0.16), -1.25 + rng.uniform(-0.12, 0.12), 0.85), (0.045, 0.045, 0.040), subdiv=1)
    for led_y in (-1.55, -1.05):
        lmk("FishingLampWarm", 0.0, led_y, 2.105, (4.3, 0.06, 0.018))
    # Basalt wainscot on the shopfront piers + concrete cap
    for sx_p in (-2.55, 2.55):
        lmk("JejuBasalt", sx_p, -2.02, 0.55, (0.52, 0.04, 0.60))
        lmk("ConcreteTTP", sx_p, -2.035, 0.875, (0.54, 0.07, 0.05))
    # Stacked Jeju tangerine harvest crates & drink crates out front of the local mart!
    for ci_m in range(6):
        c_m = mats["OrangeAccent"] if (ci_m % 2 == 0) else mats["TruckBlue"]
        create_box(f"JejuLocalMart_Crate_{ci_m}", col, lmpt(-1.8 + (ci_m % 3) * 0.62, -2.42, 0.34 + (ci_m // 3) * 0.34), (0.54, 0.44, 0.32), c_m, rot_deg=lm_rot)
    for sp_m in (-1.2, 0.8):
        create_box(f"JejuLocalMart_Solar_{sp_m:+.1f}", col, lmpt(sp_m, 0.2, 3.48), (1.35, 1.55, 0.05), mats["SolarBlue"], rot_deg=(-22, 0, lmyaw))

    # Flush the batched storefront detail kit (glass, mullions, gondolas, LEDs, wainscot, coping, downlights)
    for mkey, bm_k in kit_bms.items():
        if len(bm_k.verts) == 0:
            bm_k.free()
            continue
        km = bpy.data.meshes.new(f"Vista_ShopKit_{mkey}")
        bm_k.to_mesh(km)
        bm_k.free()
        ko = bpy.data.objects.new(f"Vista_ShopKit_{mkey}", km)
        ko.data.materials.append(mats[mkey])
        link_to_collection(ko, col)
        if mkey == "ChromeMirror":
            for p in ko.data.polygons:
                p.use_smooth = True
        add_uvs(ko, box_scale=0.8)
    kit_bms.clear()

    # 3A. 6 Classic Korean `ㄱ`-Shaped Bright White LED Coastal Road Streetlights (한국 도로 ㄱ자 하얀색 LED 가로등)
    for sl_i, sl_x in enumerate((-26.0, -15.5, -4.5, 9.5, 20.5, 31.5)):
        sl_y = coastal_road_y(sl_x) - 2.38
        sl_z = hill_z(sl_x, sl_y)
        # Cast concrete pedestal base collar + tall galvanized steel tapered vertical pole (6.2m)
        create_cylinder(f"CoastStreetLamp_Base_{sl_i:02d}", col, (sl_x, sl_y, sl_z + 0.24), 0.17, 0.52, mats["ConcreteTTP"], segs=10, radius2=0.14)
        create_cylinder(f"CoastStreetLamp_Pole_{sl_i:02d}", col, (sl_x, sl_y, sl_z + 3.15), 0.095, 6.20, mats["StainlessSteel"], segs=12, radius2=0.058)
        # Crisp Korean `ㄱ`-shape 90-degree bent horizontal cantilever arm (~1.8m reaching over asphalt road!)
        create_tube_polyline(
            f"CoastStreetLamp_Arm_{sl_i:02d}", col,
            [
                Vector((sl_x, sl_y, sl_z + 5.95)),
                Vector((sl_x, sl_y + 0.12, sl_z + 6.20)),
                Vector((sl_x, sl_y + 0.34, sl_z + 6.26)),
                Vector((sl_x, sl_y + 1.82, sl_z + 6.24)),
            ],
            0.036, mats["StainlessSteel"], segs=8,
        )
        # Sleek flat rectangular modern Korean LED cobra head + bright cool-white LED lens (`RoadLampWhite`)!
        create_box(f"CoastStreetLamp_Head_{sl_i:02d}", col, (sl_x, sl_y + 1.92, sl_z + 6.23), (0.28, 0.56, 0.065), mats["MetalDark"], bevel=0.014)
        create_box(f"CoastStreetLamp_Glow_{sl_i:02d}", col, (sl_x, sl_y + 1.92, sl_z + 6.188), (0.21, 0.44, 0.024), mats["RoadLampWhite"])

    # 3B. 5 Cozy Warm-Yellow Residential Alley & Sidewalk Security Lamps (인도·주택가 노란색 보안등 가로등)
    #     Placed strictly off road asphalt along the curved basalt village lane & near the cement house/villas!
    alley_lamp_spots = [
        (-13.8, 13.0, 0.0),   # West village alley entrance near villa & IONIQ/Sportage bay
        (-5.2,  14.9, 12.0),  # Foreground stone-wall alley curve near Olle signpost
        ( 2.4,  18.8, 28.0),  # Mid-village basalt alley curve opposite Kia Morning & cement house
        ( 9.8,  23.6, 52.0),  # East alley bend approaching convenience store
        (17.8,  17.8, -18.0), # Residential sidewalk corner between 2F coastal pension & convenience store
    ]
    for al_i, (ax_l, ay_l, ayaw_l) in enumerate(alley_lamp_spots):
        az_l = hill_z(ax_l, ay_l)
        ar_l = math.radians(ayaw_l)
        ac_l, as_l = math.cos(ar_l), math.sin(ar_l)
        # Arm reaches ~0.72m outward toward alley/sidewalk
        dx_arm, dy_arm = -as_l, ac_l
        h_al = 3.95
        create_cylinder(f"AlleyStreetLamp_Base_{al_i:02d}", col, (ax_l, ay_l, az_l + 0.16), 0.12, 0.36, mats["JejuBasalt"], segs=8, radius2=0.095)
        create_cylinder(f"AlleyStreetLamp_Pole_{al_i:02d}", col, (ax_l, ay_l, az_l + h_al * 0.5), 0.058, h_al, mats["MetalDark"], segs=10, radius2=0.042)
        create_tube_polyline(
            f"AlleyStreetLamp_Arm_{al_i:02d}", col,
            [
                Vector((ax_l, ay_l, az_l + h_al - 0.16)),
                Vector((ax_l + dx_arm * 0.34, ay_l + dy_arm * 0.34, az_l + h_al + 0.12)),
                Vector((ax_l + dx_arm * 0.72, ay_l + dy_arm * 0.72, az_l + h_al + 0.04)),
            ],
            0.020, mats["MetalDark"], segs=6,
        )
        hx_a, hy_a, hz_a = ax_l + dx_arm * 0.74, ay_l + dy_arm * 0.74, az_l + h_al + 0.02
        create_cylinder(f"AlleyStreetLamp_Hood_{al_i:02d}", col, (hx_a, hy_a, hz_a), 0.18, 0.08, mats["MetalDark"], segs=12, radius2=0.05)
        create_sphere(f"AlleyStreetLamp_Glow_{al_i:02d}", col, (hx_a, hy_a, hz_a - 0.075), (0.095, 0.095, 0.085), mats["StreetLampGlow"], subdiv=2)

    # 4. 3 Tasteful Distant Jeju Offshore & Coastal Wind Turbines (제주 신창·김녕 해상 풍력발전기 — 독립 회전 로터 + 항공장애등!)
    #    Spaced far out so the central ocean & lighthouse vista stays wide open and serene.
    #    Each Jeju_WindRotor_{i} is a separate non-static centered-pivot mesh spinning in Blender XZ plane (Unity XY plane around local Z!)
    #    for autonomous wind-gust + grid-curtailment (출력제어/컷테일) stop-and-spin physics in JejuTimeWeatherController.cs!
    wind_turbine_specs = [
        (-74.0, 144.0, 22.0),  # 0: Far-west coastal headland
        (-34.0, 168.0, 23.5),  # 1: Distant west-center offshore turbine
        ( 64.0, 150.0, 23.0),  # 2: Distant east offshore turbine
    ]
    for wi, (wx_t, wy_t, th_t) in enumerate(wind_turbine_specs):
        base_z = -6.95
        hub_z = base_z + th_t + 3.2
        # Concrete/yellow offshore monopile transition piece + tall sleek white tapered tubular tower
        create_cylinder(f"Jeju_WindTowerBase_{wi}", col, (wx_t, wy_t, base_z + 1.8), 1.35, 3.8, mats["MultimeterYellow"], segs=14, radius2=1.12)
        create_cylinder(f"Jeju_WindTower_{wi}", col, (wx_t, wy_t, base_z + 3.2 + th_t * 0.5), 1.05, th_t, mats["CeramicWhite"], segs=16, radius2=0.52)
        # Sleek streamlined white nacelle + pulsing red aviation warning beacon on top!
        create_box(f"Jeju_WindNacelle_{wi}", col, (wx_t, wy_t + 0.55, hub_z), (1.35, 3.40, 1.30), mats["CeramicWhite"], bevel=0.18)
        create_sphere(f"Jeju_WindBeacon_{wi}", col, (wx_t, wy_t + 1.25, hub_z + 0.85), (0.20, 0.20, 0.20), mats["TurbineBeaconRed"], subdiv=1)
        # Separate centered-pivot 3-Blade Aerodynamic Rotor (local origin at hub -> spins cleanly around Unity local Z!)
        bm_rot = bmesh.new()
        # Aerodynamic nose spinner cone pointing toward -Y (seaward/viewer facing)
        bmesh.ops.create_cone(
            bm_rot, cap_ends=True, cap_tris=False, segments=14,
            radius1=0.68, radius2=0.10, depth=1.65,
            matrix=Matrix.Translation(Vector((0.0, -0.55, 0.0))) @ Euler((math.radians(90.0), 0.0, 0.0), "XYZ").to_matrix().to_4x4(),
        )
        blade_len = th_t * 0.45
        for bi_t in range(3):
            b_ang = math.radians(bi_t * 120.0 + wi * 37.0)
            cb, sb = math.cos(b_ang), math.sin(b_ang)
            # Tapered 5-section swept airfoil blade radiating cleanly in Blender XZ plane (Y=0)!
            b_prof = [
                (0.45, 0.34, 0.22), (blade_len * 0.22, 0.54, 0.24),
                (blade_len * 0.55, 0.38, 0.16), (blade_len * 0.85, 0.20, 0.09),
                (blade_len,        0.06, 0.03),
            ]
            b_rings = []
            for r_dist, chord, thick in b_prof:
                # Radial unit vector (cb, 0, sb), tangential vector (-sb, 0, cb)
                p_c = Vector((cb * r_dist, -0.18, sb * r_dist))
                t_v = Vector((-sb, 0.0, cb))
                y_v = Vector((0.0, 1.0, 0.0))
                b_rings.append([
                    bm_rot.verts.new(p_c + t_v * (chord * 0.45) + y_v * (thick * 0.5)),
                    bm_rot.verts.new(p_c - t_v * (chord * 0.55) + y_v * (thick * 0.2)),
                    bm_rot.verts.new(p_c - t_v * (chord * 0.55) - y_v * (thick * 0.2)),
                    bm_rot.verts.new(p_c + t_v * (chord * 0.45) - y_v * (thick * 0.5)),
                ])
            for ri_b in range(len(b_rings) - 1):
                r0, r1 = b_rings[ri_b], b_rings[ri_b + 1]
                for ki_b in range(4):
                    kn_b = (ki_b + 1) % 4
                    bm_rot.faces.new((r0[ki_b], r0[kn_b], r1[kn_b], r1[ki_b]))
            bm_rot.faces.new(b_rings[-1])
        bmesh.ops.recalc_face_normals(bm_rot, faces=bm_rot.faces)
        rm_w = bpy.data.meshes.new(f"Jeju_WindRotor_{wi}")
        bm_rot.to_mesh(rm_w)
        bm_rot.free()
        ro_w = bpy.data.objects.new(f"Jeju_WindRotor_{wi}", rm_w)
        ro_w.location = Vector((wx_t, wy_t - 1.25, hub_z))
        ro_w.data.materials.append(mats["CeramicWhite"])
        link_to_collection(ro_w, col)
        for p in ro_w.data.polygons:
            p.use_smooth = True
        add_uvs(ro_w, box_scale=0.3)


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
        os.makedirs(ARTIFACT_DIR, exist_ok=True)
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
        if o.name.startswith(("Inland_","Wing_BathRoof","Wing_BathFascia","Wing_Roof", "Wing_Ceiling", "Wing_Wall_W", "Wing_Wall_S", "Wing_Junction_", "Wing_HeaderTrim_", "Wing_Jamb_", "Roof_", "Ceiling_", "Rafter_", "Bath_Ceiling", "Veranda_Eaves", "Veranda_Tile", "Wall_Front", "Wall_Gable_Front", "Wall_Left", "TV_", "ProjectorScreen_", "Mirror_", "MirrorPanel_", "SpawnPanel_", "RosterPanel_", "WallArt_Botanical_", "Wall_AC_"))
    ]
    previous_visibility = {o: o.hide_render for o in cutaway_hide}
    for o in cutaway_hide:
        o.hide_render = True
    render_cam("Cam_04_Cutaway", (-12.0, -13.0, 11.3), (-1.15, 0.35, 1.0), "blender_04_isometric_cutaway.png", lens=24.0)
    for o in cutaway_hide:
        o.hide_render = previous_visibility[o]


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
    import sys
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    from kitchen_layout import fit_kitchen
    fit_kitchen(sys.modules[__name__])
    from frontage_backdrop import fit_outlook
    fit_outlook(sys.modules[__name__])
    setup_eevee_lighting_and_render(col_arch)

    os.makedirs(os.path.dirname(BLEND_PATH), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print("[build_jeju_world] COMPLETE")


if __name__ == "__main__":
    main()

