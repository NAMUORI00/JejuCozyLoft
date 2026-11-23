"""Build the complete JejuCozyLoft VRChat world in Blender 5.2.2 LTS,
export 6 modular FBXs, and render 4 EEVEE visual verification previews."""

import math
import os
import random
import bpy
import bmesh
from mathutils import Euler, Vector

PROJ_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
TEX_DIR = os.path.join(PROJ_ROOT, "Assets", "JejuCozyLoft", "Textures")
MODEL_DIR = os.path.join(PROJ_ROOT, "Assets", "JejuCozyLoft", "Models")
BLEND_PATH = os.path.join(PROJ_ROOT, "BlenderSource", "JejuCozyLoft.blend")
ARTIFACT_DIR = r"C:\Users\yskim\.gemini\antigravity\brain\adad649f-dfca-4039-b7c5-b2b9fe672d6b"


def clear_scene() -> None:
    bpy.ops.wm.read_factory_settings(use_empty=True)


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
    elif tex_prefix:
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
            nmap.inputs["Strength"].default_value = 0.45
            links.new(n_img.outputs["Color"], nmap.inputs["Color"])
            links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])

    return mat


def build_materials() -> dict:
    m = {}
    m["WoodFloor"] = make_material(
        "Mat_WoodFloor", base_color=(0.56, 0.38, 0.23, 1), roughness=0.48,
        tex_prefix="floor_wood", tint_color=(1.0, 0.90, 0.78, 1.0), uv_scale=0.35
    )
    m["WoodDark"] = make_material(
        "Mat_WoodDark", base_color=(0.30, 0.19, 0.11, 1), roughness=0.52,
        tex_prefix="deck_wood", tint_color=(0.76, 0.56, 0.42, 1.0), uv_scale=0.45
    )
    m["WoodDeck"] = make_material(
        "Mat_WoodDeck", base_color=(0.38, 0.25, 0.16, 1), roughness=0.58,
        tex_prefix="deck_wood", tint_color=(0.92, 0.78, 0.65, 1.0), uv_scale=0.35
    )
    m["PlasterWall"] = make_material(
        "Mat_PlasterWall", base_color=(0.94, 0.90, 0.83, 1), roughness=0.84
    )
    m["HanjiPaper"] = make_material(
        "Mat_HanjiPaper", base_color=(0.97, 0.93, 0.84, 1), roughness=0.85,
        direct_tex="hanji_paper_diff.png", emission_color=(1.0, 0.88, 0.68, 1.0), emission_strength=0.28
    )
    m["HanjiGlow"] = make_material(
        "Mat_HanjiGlow", base_color=(1.0, 0.89, 0.68, 1), roughness=0.70,
        direct_tex="hanji_paper_diff.png", emission_color=(1.0, 0.78, 0.44, 1.0), emission_strength=2.6
    )
    m["JejuBasalt"] = make_material(
        "Mat_JejuBasalt", base_color=(0.14, 0.15, 0.17, 1), roughness=0.90,
        tex_prefix="jeju_basalt", tint_color=(0.30, 0.32, 0.36, 1.0), uv_scale=0.8
    )
    m["WovenRug"] = make_material(
        "Mat_WovenRug", base_color=(0.72, 0.63, 0.50, 1), roughness=0.90,
        tex_prefix="woven_fabric", tint_color=(0.95, 0.88, 0.76, 1.0), uv_scale=1.2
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
        "Mat_GlassClear", base_color=(0.82, 0.90, 0.95, 1), roughness=0.06, alpha=0.18
    )
    m["GlassClear"].blend_method = "BLEND"
    m["MirrorGlass"] = make_material(
        "Mat_MirrorGlass", base_color=(0.76, 0.81, 0.84, 1), roughness=0.12, metallic=0.92
    )
    m["MetalDark"] = make_material(
        "Mat_MetalDark", base_color=(0.15, 0.16, 0.18, 1), roughness=0.38, metallic=0.75
    )
    m["CeramicWhite"] = make_material(
        "Mat_CeramicWhite", base_color=(0.93, 0.90, 0.85, 1), roughness=0.25
    )
    m["VRGear_Dark"] = make_material(
        "Mat_VRGear_Dark", base_color=(0.14, 0.15, 0.17, 1), roughness=0.40, metallic=0.25
    )
    m["VRGear_LED"] = make_material(
        "Mat_VRGear_LED", base_color=(0.30, 0.95, 0.50, 1), roughness=0.2,
        emission_color=(0.30, 0.95, 0.50, 1.0), emission_strength=3.0
    )
    m["MonitorMain"] = make_material(
        "Mat_MonitorMain", base_color=(0.9, 0.9, 0.9, 1), roughness=0.2,
        direct_tex="monitor_main_screen.png", emission_color=(1, 1, 1, 1), emission_strength=1.1
    )
    m["MonitorSide"] = make_material(
        "Mat_MonitorSide", base_color=(0.9, 0.9, 0.9, 1), roughness=0.2,
        direct_tex="monitor_side_screen.png", emission_color=(1, 1, 1, 1), emission_strength=1.0
    )
    m["PCGlow"] = make_material(
        "Mat_PCGlow", base_color=(1.0, 0.68, 0.35, 1), roughness=0.2,
        emission_color=(1.0, 0.64, 0.32, 1.0), emission_strength=2.2
    )
    m["ProjectorScreen"] = make_material(
        "Mat_ProjectorScreen", base_color=(0.90, 0.89, 0.87, 1), roughness=0.75,
        emission_color=(0.12, 0.11, 0.10, 1.0), emission_strength=0.3
    )
    m["PosterJeju"] = make_material(
        "Mat_PosterJeju", base_color=(1, 1, 1, 1), roughness=0.65,
        direct_tex="jeju_poster_art.png"
    )
    m["FoliageGreen"] = make_material(
        "Mat_FoliageGreen", base_color=(0.19, 0.42, 0.21, 1), roughness=0.78
    )
    m["TangerineOrange"] = make_material(
        "Mat_TangerineOrange", base_color=(0.95, 0.46, 0.08, 1), roughness=0.42
    )
    m["Terracotta"] = make_material(
        "Mat_Terracotta", base_color=(0.66, 0.34, 0.22, 1), roughness=0.78
    )
    m["VillageWindows"] = make_material(
        "Mat_VillageWindows", base_color=(1.0, 0.82, 0.48, 1), roughness=0.3,
        emission_color=(1.0, 0.78, 0.38, 1.0), emission_strength=2.6
    )
    m["HillsideGrass"] = make_material(
        "Mat_HillsideGrass", base_color=(0.24, 0.36, 0.20, 1), roughness=0.92
    )
    m["OreumFar"] = make_material(
        "Mat_OreumFar", base_color=(0.25, 0.29, 0.36, 1), roughness=0.95
    )
    m["SeaFar"] = make_material(
        "Mat_SeaFar", base_color=(0.22, 0.33, 0.44, 1), roughness=0.25
    )
    m["FairyGlow"] = make_material(
        "Mat_FairyGlow", base_color=(1.0, 0.86, 0.56, 1), roughness=0.2,
        emission_color=(1.0, 0.82, 0.44, 1.0), emission_strength=3.5
    )
    return m


def add_uvs(obj, box_scale: float = 0.5, do_lightmap_uv: bool = True) -> None:
    if obj.type != "MESH" or len(obj.data.polygons) == 0:
        return
    mesh = obj.data
    while len(mesh.uv_layers) < 1:
        mesh.uv_layers.new(name="UVMap")
    mesh.uv_layers[0].name = "UVMap"

    # Box projection in world space onto UV0 so textures tile consistently without stretching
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


def set_planar_uv(obj) -> None:
    """Fill [0,1]x[0,1] UV0 on single-quad/box faces (screens, posters)."""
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
    if len(mesh.uv_layers) < 2:
        mesh.uv_layers.new(name="UVMap_Lightmap")
    mesh.uv_layers.active_index = 1
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66.0), island_margin=0.03)
    bpy.ops.object.mode_set(mode="OBJECT")
    obj.select_set(False)
    mesh.uv_layers.active_index = 0


def create_box(
    name: str,
    col,
    center: tuple[float, float, float],
    size: tuple[float, float, float],
    mat,
    rot_deg: tuple[float, float, float] = (0.0, 0.0, 0.0),
    bevel: float = 0.0,
    uv_scale: float = 0.5,
    planar_uv: bool = False,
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
    name: str,
    col,
    center: tuple[float, float, float],
    radius: float,
    depth: float,
    mat,
    segs: int = 14,
    rot_deg: tuple[float, float, float] = (0.0, 0.0, 0.0),
    smooth: bool = True,
):
    bm = bmesh.new()
    bmesh.ops.create_cone(
        bm, cap_ends=True, cap_tris=False, segments=segs, radius1=radius, radius2=radius, depth=depth
    )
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


def create_sphere(
    name: str,
    col,
    center: tuple[float, float, float],
    scale: tuple[float, float, float],
    mat,
    subdiv: int = 2,
    smooth: bool = True,
):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0)
    bmesh.ops.scale(bm, vec=scale, verts=bm.verts)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new(name, mesh)
    obj.location = center
    obj.data.materials.append(mat)
    link_to_collection(obj, col)
    if smooth:
        for p in obj.data.polygons:
            p.use_smooth = True
    add_uvs(obj)
    return obj


def create_wedge_prism(
    name: str,
    col,
    origin: tuple[float, float, float],
    width_x: float,
    depth_y: float,
    height_z: float,
    mat,
    rot_deg: tuple[float, float, float] = (0.0, 0.0, 0.0),
):
    """Symmetric gable prism centered in X and Y, base at Z=0, ridge along Y."""
    hx, hy = width_x * 0.5, depth_y * 0.5
    verts = [
        (-hx, -hy, 0.0), (hx, -hy, 0.0), (hx, hy, 0.0), (-hx, hy, 0.0),
        (0.0, -hy, height_z), (0.0, hy, height_z),
    ]
    faces = [
        (0, 3, 2, 1),
        (0, 1, 4),
        (3, 5, 2),
        (0, 4, 5, 3),
        (1, 2, 5, 4),
    ]
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = origin
    obj.rotation_euler = Euler([math.radians(a) for a in rot_deg], "XYZ")
    obj.data.materials.append(mat)
    link_to_collection(obj, col)
    add_uvs(obj, box_scale=0.35)
    return obj


# =====================================================================
# 1. ARCHITECTURE
# =====================================================================
def build_architecture(col, mats):
    # Main 1F floor (excludes sunken entryway X:-3.6..-2.0, Y:-2.8..-1.1)
    create_box("Floor_1F_Main", col, (0.7, 0.0, -0.05), (5.4, 5.6, 0.10), mats["WoodFloor"], uv_scale=0.35)
    create_box("Floor_1F_EntryBridge", col, (-2.8, 0.85, -0.05), (1.6, 3.9, 0.10), mats["WoodFloor"], uv_scale=0.35)
    # Recessed entryway tile (Z = -0.06m top)
    create_box("Floor_Entryway_Tile", col, (-2.8, -1.95, -0.11), (1.6, 1.7, 0.10), mats["JejuBasalt"], uv_scale=0.7)
    create_box("Entry_Step_Trim", col, (-1.98, -1.95, -0.025), (0.06, 1.72, 0.055), mats["WoodDark"])
    create_box("Entry_Step_Trim_N", col, (-2.80, -1.08, -0.025), (1.64, 0.06, 0.055), mats["WoodDark"])

    # Exterior walls
    # -X Left wall (full height X = -3.66)
    create_box("Wall_Left", col, (-3.66, 0.0, 1.925), (0.14, 5.74, 3.85), mats["PlasterWall"])
    # +X Right wall (X = +3.46)
    create_box("Wall_Right", col, (3.46, 0.0, 1.925), (0.14, 5.74, 3.85), mats["PlasterWall"])
    # -Y Front wall (Y = -2.86)
    create_box("Wall_Front", col, (-0.1, -2.86, 1.925), (7.12, 0.14, 3.85), mats["PlasterWall"])
    # Front entryway wooden door frame & door panel
    create_box("Entry_Door_Panel", col, (-2.82, -2.78, 1.02), (0.94, 0.05, 2.08), mats["WoodDark"])
    create_box("Entry_Door_Lock", col, (-2.44, -2.74, 1.10), (0.07, 0.04, 0.18), mats["MetalDark"])
    create_box("Entry_Door_LED", col, (-2.44, -2.718, 1.15), (0.03, 0.01, 0.03), mats["VRGear_LED"])

    # +Y Back wall (split around the wide sliding terrace door X:-0.75..+2.15, Z:0..2.18)
    create_box("Wall_Back_Left", col, (-2.225, 2.86, 1.925), (2.95, 0.14, 3.85), mats["PlasterWall"])
    create_box("Wall_Back_Right", col, (2.825, 2.86, 1.925), (1.35, 0.14, 3.85), mats["PlasterWall"])
    # Upper back wall above terrace door (split around small 2F loft hanji window X:0.35..1.25, Z:2.85..3.50)
    create_box("Wall_Back_AboveDoor_L", col, (-0.20, 2.86, 3.015), (1.10, 0.14, 1.67), mats["PlasterWall"])
    create_box("Wall_Back_AboveDoor_R", col, (1.70, 2.86, 3.015), (0.90, 0.14, 1.67), mats["PlasterWall"])
    create_box("Wall_Back_UnderLoftWin", col, (0.80, 2.86, 2.515), (0.90, 0.14, 0.67), mats["PlasterWall"])
    create_box("Wall_Back_OverLoftWin", col, (0.80, 2.86, 3.675), (0.90, 0.14, 0.35), mats["PlasterWall"])
    # Small 2F loft back window (hanji lattice)
    create_box("Loft_BackWin_Frame", col, (0.80, 2.86, 3.175), (0.94, 0.14, 0.68), mats["WoodDark"])
    create_box("Loft_BackWin_Hanji", col, (0.80, 2.845, 3.175), (0.84, 0.08, 0.58), mats["HanjiGlow"])
    for wz in (3.04, 3.31):
        create_box(f"Loft_BackWin_BarH_{wz:.2f}", col, (0.80, 2.82, wz), (0.84, 0.06, 0.025), mats["WoodDark"])
    for wx in (0.58, 0.80, 1.02):
        create_box(f"Loft_BackWin_BarV_{wx:.2f}", col, (wx, 2.82, 3.175), (0.025, 0.06, 0.58), mats["WoodDark"])

    # Gable triangles (-Y and +Y walls up to ridge Z=4.90 at X=-0.10)
    for y_pos, tag in [(-2.86, "Front"), (2.86, "Back")]:
        verts = [(-3.73, y_pos - 0.07, 3.85), (3.53, y_pos - 0.07, 3.85), (-0.10, y_pos - 0.07, 4.92),
                 (-3.73, y_pos + 0.07, 3.85), (3.53, y_pos + 0.07, 3.85), (-0.10, y_pos + 0.07, 4.92)]
        faces = [(0, 1, 2), (3, 5, 4), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)]
        gm = bpy.data.meshes.new(f"Wall_Gable_{tag}")
        gm.from_pydata(verts, [], faces)
        gm.update()
        gobj = bpy.data.objects.new(f"Wall_Gable_{tag}", gm)
        gobj.data.materials.append(mats["PlasterWall"])
        link_to_collection(gobj, col)
        add_uvs(gobj, box_scale=0.45)

    # Interior exposed wooden columns & horizontal beams
    for x in (-3.54, 3.34):
        for y in (-2.74, 0.0, 2.74):
            create_box(f"Col_Wood_{x:.1f}_{y:.1f}", col, (x, y, 1.92), (0.14, 0.14, 3.84), mats["WoodDark"])
    create_box("Beam_Top_Left", col, (-3.54, 0.0, 3.82), (0.14, 5.72, 0.16), mats["WoodDark"])
    create_box("Beam_Top_Right", col, (3.34, 0.0, 3.82), (0.14, 5.72, 0.16), mats["WoodDark"])
    create_box("Beam_Ridge_Center", col, (-0.10, 0.0, 4.82), (0.18, 5.72, 0.22), mats["WoodDark"])

    # Sloped gable roof panels (split left/right so isometric cutout can hide only roof!)
    # Slope angle: rise 1.07m over half-span 3.63m -> atan2(1.07, 3.63) = 16.42 deg
    slope_deg = math.degrees(math.atan2(1.07, 3.63))
    half_len = math.hypot(1.07, 3.63) + 0.35
    create_box(
        "Roof_Slope_Left", col, (-2.00, 0.0, 4.41), (half_len, 6.20, 0.14),
        mats["RoofTile_Dark"], rot_deg=(0.0, -slope_deg, 0.0), uv_scale=0.45
    )
    create_box(
        "Roof_Slope_Right", col, (1.80, 0.0, 4.41), (half_len, 6.20, 0.14),
        mats["RoofTile_Dark"], rot_deg=(0.0, slope_deg, 0.0), uv_scale=0.45
    )
    create_box("Roof_Ridge_Cap", col, (-0.10, 0.0, 5.02), (0.34, 6.24, 0.14), mats["RoofTile_Dark"])
    # Exposed interior rafters
    for y in (-2.2, -1.1, 0.0, 1.1, 2.2):
        create_box(f"Rafter_L_{y:.1f}", col, (-1.85, y, 4.30), (3.70, 0.10, 0.14), mats["WoodDark"], rot_deg=(0.0, -slope_deg, 0.0))
        create_box(f"Rafter_R_{y:.1f}", col, (1.65, y, 4.30), (3.70, 0.10, 0.14), mats["WoodDark"], rot_deg=(0.0, slope_deg, 0.0))

    # 3-panel Korean wood/hanji sliding terrace doors (X:-0.75..+2.15, Z:0..2.18)
    create_box("Terrace_DoorFrame_Top", col, (0.70, 2.82, 2.18), (3.00, 0.16, 0.12), mats["WoodDark"])
    create_box("Terrace_DoorFrame_L", col, (-0.75, 2.82, 1.09), (0.09, 0.16, 2.18), mats["WoodDark"])
    create_box("Terrace_DoorFrame_R", col, (2.15, 2.82, 1.09), (0.09, 0.16, 2.18), mats["WoodDark"])
    create_box("Terrace_DoorTrack_Bot", col, (0.70, 2.82, 0.02), (2.90, 0.14, 0.04), mats["WoodDark"])

    # Left-parked panel (glass) & right-parked double hanji-lattice door leaving 1.9m open center!
    def build_sliding_door(prefix: str, cx: float, cy: float, is_hanji: bool):
        w, h = 0.96, 2.10
        create_box(f"{prefix}_StileL", col, (cx - w * 0.47, cy, 1.07), (0.05, 0.04, h), mats["WoodDark"])
        create_box(f"{prefix}_StileR", col, (cx + w * 0.47, cy, 1.07), (0.05, 0.04, h), mats["WoodDark"])
        create_box(f"{prefix}_RailB", col, (cx, cy, 0.07), (w, 0.04, 0.10), mats["WoodDark"])
        create_box(f"{prefix}_RailT", col, (cx, cy, 2.09), (w, 0.04, 0.08), mats["WoodDark"])
        if is_hanji:
            create_box(f"{prefix}_Hanji", col, (cx, cy, 1.08), (w - 0.08, 0.015, h - 0.14), mats["HanjiPaper"])
            for gz in (0.45, 0.85, 1.25, 1.65):
                create_box(f"{prefix}_GridH_{gz:.1f}", col, (cx, cy, gz), (w - 0.08, 0.024, 0.02), mats["WoodDark"])
            for gx in (-0.22, 0.0, 0.22):
                create_box(f"{prefix}_GridV_{gx:.1f}", col, (cx + gx, cy, 1.08), (0.02, 0.024, h - 0.14), mats["WoodDark"])
        else:
            create_box(f"{prefix}_Glass", col, (cx, cy, 1.08), (w - 0.08, 0.015, h - 0.14), mats["GlassClear"])

    build_sliding_door("SlidingDoor_LeftOpen", -0.32, 2.78, False)
    build_sliding_door("SlidingDoor_RightHanji", 1.66, 2.83, True)

    # 2F Attic Loft Mezzanine (X:-0.75..+3.38, Y:+0.75..+2.78, Z_top = 2.25m)
    create_box("Loft_Floor_Slab", col, (1.315, 1.765, 2.19), (4.13, 2.03, 0.12), mats["WoodFloor"], uv_scale=0.35)
    create_box("Loft_Front_Fascia", col, (1.315, 0.75, 2.19), (4.15, 0.09, 0.18), mats["WoodDark"])
    create_box("Loft_Left_Beam", col, (-0.75, 1.765, 2.19), (0.09, 2.05, 0.18), mats["WoodDark"])
    # Back wall post & overhead diagonal knee brace (keeps 1F floor completely open & obstacle-free!)
    create_box("Loft_Back_Post", col, (-0.78, 2.72, 1.12), (0.12, 0.12, 2.24), mats["WoodDark"])
    create_box("Loft_KneeBrace", col, (-0.75, 1.12, 1.98), (0.08, 0.62, 0.08), mats["WoodDark"], rot_deg=(-42, 0, 0))

    # Loft Safety Railing (along Y=0.76 from X=-0.75..+2.45, plus left edge X=-0.75 Y=0.76..2.75)
    rail_z_top = 3.05
    create_box("Loft_Rail_FrontTop", col, (0.85, 0.76, rail_z_top), (3.22, 0.06, 0.06), mats["WoodDark"])
    for rx in (-0.75, -0.35, 0.05, 0.45, 0.85, 1.25, 1.65, 2.05, 2.45):
        create_box(f"Loft_Rail_PostF_{rx:.2f}", col, (rx, 0.76, 2.65), (0.045, 0.045, 0.80), mats["WoodDark"])
    create_box("Loft_Rail_SideTop", col, (-0.75, 1.76, rail_z_top), (0.06, 2.02, 0.06), mats["WoodDark"])
    for ry in (1.16, 1.56, 1.96, 2.36, 2.74):
        create_box(f"Loft_Rail_PostS_{ry:.2f}", col, (-0.75, ry, 2.65), (0.045, 0.045, 0.80), mats["WoodDark"])

    # Staircase along +X wall (X=+2.45..+3.36, climbing from Y=-2.00 Z=0.0 to Y=+0.75 Z=2.25)
    num_steps = 11
    y0, y1 = -2.00, 0.75
    z1 = 2.25
    step_dy = (y1 - y0) / num_steps
    step_dz = z1 / num_steps
    for i in range(num_steps):
        sy = y0 + (i + 0.5) * step_dy
        sz = (i + 0.5) * step_dz
        create_box(f"Stair_Tread_{i:02d}", col, (2.92, sy, sz), (0.88, step_dy + 0.02, step_dz), mats["WoodFloor"])
    # Stair stringer & balustrade handrail
    stair_len = math.hypot(y1 - y0, z1)
    stair_ang = math.degrees(math.atan2(z1, y1 - y0))
    create_box("Stair_Stringer", col, (2.46, (y0 + y1) * 0.5, z1 * 0.5), (0.06, stair_len + 0.1, 0.16), mats["WoodDark"], rot_deg=(stair_ang, 0.0, 0.0))
    create_box("Stair_Handrail", col, (2.46, (y0 + y1) * 0.5, z1 * 0.5 + 0.80), (0.055, stair_len + 0.12, 0.055), mats["WoodDark"], rot_deg=(stair_ang, 0.0, 0.0))
    for k in range(6):
        t = k / 5.0
        py = y0 + t * (y1 - y0)
        pz = t * z1 + 0.40
        create_box(f"Stair_Post_{k}", col, (2.46, py, pz), (0.045, 0.045, 0.82), mats["WoodDark"])

    # Smooth invisible stair ramp collider mesh for VR locomotion
    ramp_verts = [
        (2.48, y0 - 0.05, 0.0), (3.36, y0 - 0.05, 0.0),
        (3.36, y1, z1), (2.48, y1, z1),
        (2.48, y0 - 0.05, -0.08), (3.36, y0 - 0.05, -0.08),
        (3.36, y1, z1 - 0.08), (2.48, y1, z1 - 0.08),
    ]
    ramp_faces = [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]
    rm = bpy.data.meshes.new("Stairs_Ramp_Collider")
    rm.from_pydata(ramp_verts, [], ramp_faces)
    rm.update()
    robj = bpy.data.objects.new("Stairs_Ramp_Collider", rm)
    robj.data.materials.append(mats["WoodDark"])
    link_to_collection(robj, col)
    add_uvs(robj)

    # Korean tiled veranda eaves (처마, X:-1.7..+3.6, Y:+2.88..+5.15, Z:2.72 -> 2.32)
    eave_ang = math.degrees(math.atan2(0.40, 2.30))
    create_box("Veranda_Eaves_Roof", col, (0.95, 4.00, 2.52), (5.30, 2.35, 0.12), mats["RoofTile_Dark"], rot_deg=(-eave_ang, 0.0, 0.0), uv_scale=0.5)
    for ex in (-1.50, -0.25, 1.00, 2.25, 3.40):
        create_box(f"Veranda_Rafter_{ex:.2f}", col, (ex, 4.00, 2.41), (0.08, 2.30, 0.10), mats["WoodDark"], rot_deg=(-eave_ang, 0.0, 0.0))
    create_box("Veranda_Post_L", col, (-1.52, 4.95, 1.18), (0.12, 0.12, 2.32), mats["WoodDark"])
    create_box("Veranda_Post_R", col, (3.42, 4.95, 1.18), (0.12, 0.12, 2.32), mats["WoodDark"])


# =====================================================================
# 2. FURNITURE 1F
# =====================================================================
def build_furniture_1f(col, mats):
    # Entryway shoe rack & wall-mounted Spawn Control Panel Bezel
    create_box("Entry_ShoeRack_Top", col, (-3.36, -2.42, 0.62), (0.36, 0.72, 0.03), mats["WoodDark"])
    create_box("Entry_ShoeRack_Mid", col, (-3.36, -2.42, 0.30), (0.36, 0.72, 0.025), mats["WoodDark"])
    create_box("Entry_ShoeRack_SideA", col, (-3.36, -2.76, 0.30), (0.36, 0.03, 0.66), mats["WoodDark"])
    create_box("Entry_ShoeRack_SideB", col, (-3.36, -2.08, 0.30), (0.36, 0.03, 0.66), mats["WoodDark"])
    for idx, sy in enumerate((-2.56, -2.28)):
        create_box(f"Entry_Slipper_L_{idx}", col, (-3.36, sy - 0.05, 0.34), (0.24, 0.09, 0.05), mats["CushionB"])
        create_box(f"Entry_Slipper_R_{idx}", col, (-3.36, sy + 0.05, 0.34), (0.24, 0.09, 0.05), mats["CushionB"])

    # Spawn control panel wooden frame on -X wall (facing +X)
    create_box("SpawnPanel_Frame", col, (-3.575, -1.92, 1.42), (0.04, 1.24, 0.78), mats["WoodDark"])
    create_box("SpawnPanel_Backplate", col, (-3.552, -1.92, 1.42), (0.015, 1.14, 0.68), mats["MetalDark"])

    # Woven rug + low Korean/Japanese floor table + 4 lounge cushions + Hanji floor lamp
    create_box("Lounge_WovenRug", col, (0.25, 0.10, 0.01), (2.45, 2.05, 0.02), mats["WovenRug"], bevel=0.005, uv_scale=0.8)
    create_box("LowTable_Top", col, (0.25, 0.15, 0.35), (1.16, 0.76, 0.045), mats["WoodFloor"], bevel=0.008)
    for lx in (-0.25, 0.75):
        for ly in (-0.16, 0.46):
            create_box(f"LowTable_Leg_{lx:.2f}_{ly:.2f}", col, (lx, ly, 0.165), (0.06, 0.06, 0.33), mats["WoodDark"])

    cushion_spots = [
        ("Lounge_Cushion_01", (0.25, -0.45, 0.055), mats["CushionA"]),
        ("Lounge_Cushion_02", (0.25, 0.75, 0.055), mats["CushionB"]),
        ("Lounge_Cushion_03", (-0.58, 0.15, 0.055), mats["CushionCream"]),
        ("Lounge_Cushion_04", (1.08, 0.15, 0.055), mats["CushionA"]),
    ]
    for cname, cpos, cmat in cushion_spots:
        create_box(cname, col, cpos, (0.46, 0.46, 0.085), cmat, rot_deg=(0, 0, 8 if "02" in cname else -6), bevel=0.028)

    # Hanji floor lamp beside lounge table
    create_box("HanjiFloorLamp_Frame", col, (1.30, 0.92, 0.32), (0.28, 0.28, 0.62), mats["WoodDark"])
    create_box("HanjiFloorLamp_Shade", col, (1.30, 0.92, 0.33), (0.24, 0.24, 0.54), mats["HanjiGlow"])

    # Full-length Wooden Mirror Frame + 2 Mirror Cushions on -X wall (Y = -0.35)
    create_box("Mirror_Frame_Back", col, (-3.54, -0.35, 0.95), (0.05, 1.02, 1.82), mats["WoodDark"])
    create_box("Mirror_Surface_Placeholder", col, (-3.51, -0.35, 0.95), (0.015, 0.90, 1.70), mats["MirrorGlass"])
    create_box("Mirror_Cushion_01", col, (-2.62, -0.58, 0.055), (0.48, 0.48, 0.09), mats["CushionB"], bevel=0.03)
    create_box("Mirror_Cushion_02", col, (-2.58, 0.02, 0.055), (0.48, 0.48, 0.09), mats["CushionCream"], rot_deg=(0, 0, 14), bevel=0.03)

    # Jeju wall poster + floating vinyl/book/plant shelves near mirror (-X wall)
    create_box("JejuPoster_Frame", col, (-3.575, 0.42, 1.48), (0.025, 0.46, 0.60), mats["WoodDark"])
    create_box("JejuPoster_Art", col, (-3.560, 0.42, 1.48), (0.01, 0.40, 0.52), mats["PosterJeju"], planar_uv=True)
    create_box("WallShelf_Lower", col, (-3.45, 0.44, 0.80), (0.24, 0.72, 0.03), mats["WoodFloor"])
    create_box("WallShelf_Upper", col, (-3.45, 1.38, 1.88), (0.22, 1.25, 0.03), mats["WoodFloor"])
    for i, (by, bh, bmat) in enumerate([
        (1.02, 0.24, mats["CushionA"]), (1.07, 0.22, mats["CushionB"]),
        (1.12, 0.25, mats["RoofTile_Blue"]), (1.58, 0.28, mats["WoodDark"]),
        (1.64, 0.28, mats["RoofTile_Orange"]),
    ]):
        create_box(f"ShelfBook_{i}", col, (-3.44, by, 1.90 + bh * 0.5), (0.16, 0.038, bh), bmat)
    # Small indoor potted plant on upper shelf
    create_cylinder("ShelfPlant_Pot", col, (-3.44, 1.82, 1.97), 0.075, 0.13, mats["Terracotta"], segs=12)
    create_sphere("ShelfPlant_LeavesA", col, (-3.44, 1.82, 2.09), (0.12, 0.12, 0.09), mats["FoliageGreen"], subdiv=1)

    # Compact Korean Kitchenette (back-left corner X:-3.54..-1.65, Y:+2.22..+2.78)
    create_box("Kitchen_Counter_Base", col, (-2.80, 2.48, 0.425), (1.46, 0.56, 0.85), mats["WoodFloor"])
    create_box("Kitchen_Counter_Top", col, (-2.80, 2.48, 0.865), (1.48, 0.58, 0.035), mats["CeramicWhite"])
    create_box("Kitchen_Sink_Basin", col, (-3.12, 2.48, 0.875), (0.48, 0.38, 0.025), mats["MetalDark"])
    create_cylinder("Kitchen_Faucet", col, (-3.12, 2.66, 0.99), 0.018, 0.22, mats["MetalDark"], segs=10)
    create_box("Kitchen_UpperCabinet", col, (-2.80, 2.60, 1.72), (1.44, 0.34, 0.55), mats["WoodDark"])
    create_box("Kitchen_MiniFridge", col, (-1.82, 2.46, 0.52), (0.48, 0.52, 1.04), mats["CeramicWhite"], bevel=0.02)
    create_box("Kitchen_MiniFridge_Handle", col, (-1.96, 2.19, 0.74), (0.14, 0.03, 0.03), mats["MetalDark"])
    create_cylinder("Kitchen_Kettle", col, (-2.50, 2.45, 0.96), 0.075, 0.16, mats["MetalDark"], segs=12)

    # Front Wall (-Y): 16:9 Projector Screen + Media Console + Ceiling Mini-Projector
    create_box("ProjectorScreen_Frame", col, (0.35, -2.755, 1.58), (2.28, 0.04, 1.32), mats["WoodDark"])
    create_box("ProjectorScreen_Surface", col, (0.35, -2.73, 1.58), (2.20, 0.015, 1.24), mats["ProjectorScreen"], planar_uv=True)
    create_box("MediaConsole_Body", col, (0.35, -2.54, 0.24), (1.72, 0.42, 0.44), mats["WoodDark"])
    create_box("MediaConsole_Speaker", col, (-0.25, -2.52, 0.52), (0.32, 0.16, 0.14), mats["MetalDark"])
    create_cylinder("MediaConsole_Pot", col, (0.95, -2.52, 0.52), 0.08, 0.14, mats["Terracotta"], segs=12)
    create_sphere("MediaConsole_Plant", col, (0.95, -2.52, 0.65), (0.14, 0.14, 0.10), mats["FoliageGreen"], subdiv=1)

    # Ceiling mini-projector suspended from central ridge/beam area
    create_cylinder("Projector_MountPole", col, (0.35, 0.15, 4.02), 0.02, 1.52, mats["MetalDark"], segs=10)
    create_box("Projector_Body", col, (0.35, 0.15, 3.24), (0.26, 0.24, 0.11), mats["CeramicWhite"], bevel=0.015)
    create_cylinder("Projector_Lens", col, (0.35, 0.01, 3.24), 0.042, 0.05, mats["MetalDark"], segs=14, rot_deg=(90, 0, 0))


# =====================================================================
# 3. FURNITURE 2F LOFT
# =====================================================================
def build_furniture_2f(col, mats):
    # Under-stair storage drawers & cozy bookshelf nook (tucked cleanly under stair slope Y=-0.2..+0.72)
    create_box("UnderStair_Cabinet", col, (2.92, 0.36, 0.54), (0.86, 0.76, 1.06), mats["WoodDark"])
    for sz in (0.30, 0.62, 0.92):
        create_box(f"UnderStair_Shelf_{sz:.2f}", col, (2.46, 0.36, sz), (0.04, 0.72, 0.24), mats["WoodFloor"])

    # 2F Attic Loft Futon Bed (on loft Z=2.25m, X:+0.05..+1.95, Y:+1.35..+2.68)
    create_box("Loft_Bed_Platform", col, (0.95, 2.02, 2.31), (1.92, 1.32, 0.12), mats["WoodDark"], bevel=0.01)
    create_box("Loft_Futon_Mattress", col, (0.95, 2.02, 2.44), (1.84, 1.24, 0.15), mats["CushionCream"], bevel=0.03)
    create_box("Loft_Blanket", col, (0.68, 2.02, 2.52), (1.22, 1.22, 0.06), mats["CushionA"], bevel=0.02)
    create_box("Loft_Pillow_A", col, (1.62, 1.75, 2.57), (0.34, 0.48, 0.11), mats["CushionCream"], rot_deg=(0, -8, 6), bevel=0.03)
    create_box("Loft_Pillow_B", col, (1.62, 2.28, 2.57), (0.34, 0.48, 0.11), mats["CushionB"], rot_deg=(0, -8, -5), bevel=0.03)

    # Bedside table + warm hanji night lamp + loft bookshelf
    create_box("Loft_Bedside_Table", col, (1.76, 1.15, 2.43), (0.36, 0.36, 0.36), mats["WoodDark"])
    create_cylinder("Loft_Bedside_Lamp", col, (1.76, 1.15, 2.71), 0.085, 0.20, mats["HanjiGlow"], segs=12)
    create_box("Loft_Bookshelf", col, (-0.42, 2.48, 2.78), (0.58, 0.36, 1.06), mats["WoodDark"])
    for bz in (2.52, 2.86):
        create_box(f"Loft_BookRow_{bz:.2f}", col, (-0.42, 2.46, bz), (0.42, 0.22, 0.20), mats["RoofTile_Blue"])

    # Fairy string lights along loft front beam & back rafters
    for i in range(11):
        t = i / 10.0
        fx = -0.55 + t * 2.75
        sag = 0.16 * math.sin(math.pi * t)
        fz = 3.72 - sag
        create_sphere(f"FairyBulb_{i:02d}", col, (fx, 1.38, fz), (0.028, 0.028, 0.028), mats["FairyGlow"], subdiv=1)


# =====================================================================
# 4. VRCHAT USER PC DESK & EQUIPMENT
# =====================================================================
def build_vr_setup(col, mats):
    # Desk along -X wall (X = -3.12, Y = 1.35)
    create_box("Desk_Tabletop", col, (-3.15, 1.35, 0.74), (0.74, 1.48, 0.04), mats["WoodFloor"], bevel=0.008)
    for dy in (0.66, 2.04):
        create_box(f"Desk_LegFrame_{dy:.2f}", col, (-3.15, dy, 0.36), (0.68, 0.05, 0.72), mats["MetalDark"])
    create_box("Desk_Mat", col, (-3.04, 1.25, 0.763), (0.36, 0.82, 0.006), mats["VRGear_Dark"])

    # Ergonomic desk chair (X = -2.42, Y = 1.35, rotated casually toward desk)
    create_box("Chair_Seat", col, (-2.44, 1.32, 0.47), (0.48, 0.48, 0.07), mats["VRGear_Dark"], rot_deg=(0, 0, -14), bevel=0.02)
    create_box("Chair_Backrest", col, (-2.22, 1.38, 0.84), (0.07, 0.44, 0.64), mats["VRGear_Dark"], rot_deg=(0, 8, -14), bevel=0.02)
    create_cylinder("Chair_Stem", col, (-2.44, 1.32, 0.25), 0.032, 0.38, mats["MetalDark"], segs=10)
    for k in range(5):
        ang = k * (2.0 * math.pi / 5.0)
        create_box(
            f"Chair_BaseLeg_{k}", col,
            (-2.44 + math.cos(ang) * 0.16, 1.32 + math.sin(ang) * 0.16, 0.05),
            (0.30, 0.04, 0.035), mats["MetalDark"], rot_deg=(0, 0, math.degrees(ang))
        )

    # Curved 27" Main Monitor (facing +X) + Vertical 22" Side Monitor
    create_box("Monitor_Main_Stand", col, (-3.39, 1.34, 0.90), (0.04, 0.06, 0.28), mats["MetalDark"])
    create_box("Monitor_Main_Bezel", col, (-3.33, 1.34, 1.04), (0.03, 0.62, 0.36), mats["VRGear_Dark"])
    create_box("Monitor_Main_Screen", col, (-3.312, 1.34, 1.04), (0.008, 0.59, 0.33), mats["MonitorMain"], planar_uv=True)

    create_box("Monitor_Side_Stand", col, (-3.34, 0.86, 0.92), (0.04, 0.05, 0.32), mats["MetalDark"], rot_deg=(0, 0, -24))
    create_box("Monitor_Side_Bezel", col, (-3.28, 0.86, 1.07), (0.03, 0.32, 0.52), mats["VRGear_Dark"], rot_deg=(0, 0, -24))
    create_box("Monitor_Side_Screen", col, (-3.264, 0.867, 1.07), (0.008, 0.29, 0.49), mats["MonitorSide"], rot_deg=(0, 0, -24), planar_uv=True)

    # Glass-panel ATX PC Tower on right end of desk (Y = 1.92)
    create_box("PC_Case_Body", col, (-3.15, 1.90, 0.98), (0.44, 0.23, 0.44), mats["MetalDark"])
    # Open window cutout + warm internal GPU/cooler glow
    create_box("PC_Internal_Cavity", col, (-3.15, 1.82, 0.98), (0.36, 0.14, 0.36), mats["VRGear_Dark"])
    create_box("PC_Internal_GPU", col, (-3.15, 1.79, 0.95), (0.28, 0.08, 0.045), mats["PCGlow"])
    create_cylinder("PC_Internal_Cooler", col, (-3.16, 1.79, 1.06), 0.055, 0.05, mats["PCGlow"], segs=12, rot_deg=(90, 0, 0))
    create_box("PC_Case_Glass", col, (-3.15, 1.775, 0.98), (0.40, 0.008, 0.39), mats["GlassClear"])

    # Keyboard, Mouse & Boom Mic + Headphones
    create_box("Desk_Keyboard", col, (-3.04, 1.32, 0.775), (0.14, 0.36, 0.022), mats["VRGear_Dark"])
    create_box("Desk_Keyboard_Glow", col, (-3.04, 1.32, 0.786), (0.11, 0.33, 0.005), mats["PCGlow"])
    create_box("Desk_Mouse", col, (-3.04, 1.04, 0.778), (0.11, 0.065, 0.03), mats["VRGear_Dark"], bevel=0.008)
    create_box("BoomMic_Arm", col, (-3.36, 1.62, 1.05), (0.24, 0.025, 0.025), mats["MetalDark"], rot_deg=(0, 28, -35))
    create_cylinder("BoomMic_Head", col, (-3.18, 1.48, 0.99), 0.026, 0.07, mats["VRGear_Dark"], segs=10, rot_deg=(0, 65, 0))

    # VR Headset (HMD) on Wooden Stand (left-front desk corner Y=0.72)
    create_cylinder("VR_Stand_Base", col, (-2.94, 0.72, 0.775), 0.075, 0.025, mats["WoodDark"], segs=14)
    create_cylinder("VR_Stand_Stem", col, (-2.94, 0.72, 0.90), 0.016, 0.24, mats["WoodDark"], segs=10)
    create_box("VR_HMD_Visor", col, (-2.90, 0.72, 1.02), (0.11, 0.18, 0.095), mats["VRGear_Dark"], rot_deg=(0, 0, -20), bevel=0.018)
    create_box("VR_HMD_Strap", col, (-2.98, 0.72, 1.02), (0.14, 0.16, 0.055), mats["CushionB"], rot_deg=(0, 0, -20), bevel=0.01)

    # 2 VR Controllers on small charging cradle (Y = 0.72, X = -3.14)
    create_box("VR_Ctrl_Dock", col, (-3.12, 0.74, 0.775), (0.12, 0.22, 0.03), mats["MetalDark"])
    for cy_off, tag in [(-0.055, "L"), (0.055, "R")]:
        create_cylinder(f"VR_Ctrl_Grip_{tag}", col, (-3.12, 0.74 + cy_off, 0.84), 0.022, 0.12, mats["VRGear_Dark"], segs=10, rot_deg=(0, 12, 0))
        create_cylinder(f"VR_Ctrl_Ring_{tag}", col, (-3.10, 0.74 + cy_off, 0.91), 0.042, 0.018, mats["VRGear_Dark"], segs=14, rot_deg=(90, 0, 0))

    # 3 FBT Tracker Pucks on Wooden Charging Tray (on wall shelf next to desk X=-3.44, Y=0.45, Z=0.83)
    create_box("FBT_Charging_Tray", col, (-3.44, 0.45, 0.825), (0.16, 0.34, 0.02), mats["WoodDark"])
    for idx, ty in enumerate((0.34, 0.45, 0.56)):
        create_cylinder(f"FBT_Puck_{idx+1}", col, (-3.44, ty, 0.855), 0.036, 0.032, mats["VRGear_Dark"], segs=8)
        create_sphere(f"FBT_Puck_LED_{idx+1}", col, (-3.415, ty, 0.865), (0.006, 0.006, 0.006), mats["VRGear_LED"], subdiv=1)

    # 2 Corner-mounted Lighthouse Base Stations
    for tag, pos, rot in [
        ("BaseStation_NW", (-3.48, 2.66, 3.25), (30, 0, -135)),
        ("BaseStation_SE", (3.26, -2.66, 3.25), (30, 0, 45)),
    ]:
        create_box(tag, col, pos, (0.085, 0.085, 0.085), mats["VRGear_Dark"], rot_deg=rot, bevel=0.01)
        led_pos = (pos[0] + (0.03 if pos[0] < 0 else -0.03), pos[1] + (-0.03 if pos[1] > 0 else 0.03), pos[2] - 0.02)
        create_sphere(f"{tag}_LED", col, led_pos, (0.008, 0.008, 0.008), mats["VRGear_LED"], subdiv=1)


# =====================================================================
# 5. JEJU VERANDA TERRACE & PICKUP PROPS
# =====================================================================
def build_terrace_and_props(col, mats):
    # Weathered wooden veranda deck (툇마루, X:-1.65..+3.55, Y:+2.82..+5.05, Z_top = 0.04m)
    create_box("Veranda_WoodDeck", col, (0.95, 3.94, -0.02), (5.20, 2.24, 0.12), mats["WoodDeck"], uv_scale=0.35)
    create_box("Veranda_DeckStep_Trim", col, (0.95, 5.05, -0.02), (5.24, 0.08, 0.13), mats["WoodDark"])

    # Wooden bench + 2 sit cushions on veranda (X=+1.95, Y=+3.40)
    create_box("Veranda_Bench_Top", col, (2.05, 3.35, 0.42), (1.35, 0.44, 0.05), mats["WoodDeck"], bevel=0.008)
    for bx in (1.50, 2.60):
        create_box(f"Veranda_Bench_Leg_{bx:.1f}", col, (bx, 3.35, 0.22), (0.07, 0.38, 0.38), mats["WoodDark"])
    create_box("Veranda_Bench_CushionA", col, (1.75, 3.35, 0.475), (0.44, 0.38, 0.065), mats["CushionB"], bevel=0.02)
    create_box("Veranda_Bench_CushionB", col, (2.32, 3.35, 0.475), (0.44, 0.38, 0.065), mats["CushionCream"], bevel=0.02)

    # Hanging warm paper lantern under veranda eaves
    create_cylinder("Eaves_Lantern_Cord", col, (2.75, 4.58, 2.26), 0.008, 0.30, mats["MetalDark"], segs=6)
    create_cylinder("Eaves_Lantern_Body", col, (2.75, 4.58, 1.98), 0.12, 0.28, mats["HanjiGlow"], segs=12)
    create_cylinder("Eaves_Lantern_CapT", col, (2.75, 4.58, 2.13), 0.09, 0.03, mats["WoodDark"], segs=12)
    create_cylinder("Eaves_Lantern_CapB", col, (2.75, 4.58, 1.83), 0.09, 0.03, mats["WoodDark"], segs=12)

    # Potted Jeju Tangerine Tree (귤나무) on left side of veranda (X=-1.05, Y=4.32)
    create_cylinder("TangerineTree_Pot", col, (-1.05, 4.32, 0.24), 0.26, 0.40, mats["Terracotta"], segs=14)
    create_cylinder("TangerineTree_Trunk", col, (-1.05, 4.32, 0.68), 0.05, 0.56, mats["WoodDark"], segs=8)
    create_cylinder("TangerineTree_BranchA", col, (-0.95, 4.26, 0.92), 0.025, 0.30, mats["WoodDark"], segs=6, rot_deg=(15, 28, 0))
    create_cylinder("TangerineTree_BranchB", col, (-1.16, 4.38, 0.95), 0.025, 0.30, mats["WoodDark"], segs=6, rot_deg=(-15, -26, 0))
    canopy_clusters = [
        ((-1.05, 4.32, 1.32), (0.34, 0.32, 0.24)),
        ((-0.80, 4.22, 1.15), (0.24, 0.24, 0.19)),
        ((-1.28, 4.40, 1.17), (0.24, 0.23, 0.19)),
        ((-1.02, 4.55, 1.21), (0.23, 0.23, 0.18)),
        ((-1.05, 4.10, 1.16), (0.23, 0.22, 0.18)),
    ]
    for i, (cpos, csc) in enumerate(canopy_clusters):
        create_sphere(f"TangerineTree_Canopy_{i}", col, cpos, csc, mats["FoliageGreen"], subdiv=2)
    tangerine_fruits = [
        (-0.68, 4.15, 1.14), (-0.84, 3.94, 1.24), (-1.18, 3.92, 1.22),
        (-1.38, 4.24, 1.16), (-0.94, 4.66, 1.25), (-1.14, 4.38, 1.54),
        (-0.74, 4.44, 1.08), (-1.28, 4.12, 1.06), (-0.95, 3.96, 1.06), (-1.08, 4.02, 1.38),
    ]
    for i, fpos in enumerate(tangerine_fruits):
        create_sphere(f"TangerineTree_Fruit_{i}", col, fpos, (0.044, 0.044, 0.038), mats["TangerineOrange"], subdiv=1)

    # Organic Porous Jeju Basalt Stone Wall (현무암 돌담) along veranda border (tightly interlocked!)
    rng = random.Random(202611)
    stone_idx = 0
    for row_idx, row_z in enumerate((0.14, 0.36, 0.58, 0.78)):
        n_stones = 25
        offset_x = 0.11 if row_idx % 2 == 1 else 0.0
        for i in range(n_stones):
            sx = -1.62 + offset_x + i * (5.16 / (n_stones - 1)) + rng.uniform(-0.04, 0.04)
            sy = 5.18 + rng.uniform(-0.04, 0.04)
            sz = row_z + rng.uniform(-0.025, 0.025)
            sc = (rng.uniform(0.16, 0.23), rng.uniform(0.14, 0.20), rng.uniform(0.12, 0.16))
            obj = create_sphere(f"BasaltStone_{stone_idx:03d}", col, (sx, sy, sz), sc, mats["JejuBasalt"], subdiv=1, smooth=False)
            obj.rotation_euler = Euler((rng.uniform(0, 0.5), rng.uniform(0, 0.5), rng.uniform(0, 3.14)), "XYZ")
            stone_idx += 1
    for side_x in (-1.70, 3.55):
        for row_idx, row_z in enumerate((0.14, 0.36, 0.58, 0.78)):
            offset_y = 0.11 if row_idx % 2 == 1 else 0.0
            for i in range(11):
                sy = 2.98 + offset_y + i * 0.205 + rng.uniform(-0.03, 0.03)
                sc = (rng.uniform(0.14, 0.19), rng.uniform(0.16, 0.22), rng.uniform(0.12, 0.15))
                obj = create_sphere(f"BasaltStone_{stone_idx:03d}", col, (side_x, sy, row_z), sc, mats["JejuBasalt"], subdiv=1, smooth=False)
                obj.rotation_euler = Euler((rng.uniform(0, 0.4), rng.uniform(0, 0.4), rng.uniform(0, 3.14)), "XYZ")
                stone_idx += 1

    # Porch ferns tucked cleanly inside stone corner
    for fidx, (fx, fy) in enumerate([(-1.35, 4.78), (3.12, 4.72)]):
        create_sphere(f"PorchFern_{fidx}", col, (fx, fy, 0.12), (0.20, 0.18, 0.12), mats["FoliageGreen"], subdiv=1)

    # Pickupable Props (clean individual meshes!)
    create_cylinder("Prop_Teapot", col, (0.18, 0.18, 0.43), 0.072, 0.11, mats["CeramicWhite"], segs=12)
    create_cylinder("Prop_TeaMug_A", col, (-0.02, 0.05, 0.415), 0.038, 0.085, mats["CeramicWhite"], segs=10)
    create_cylinder("Prop_TeaMug_B", col, (0.42, 0.02, 0.415), 0.038, 0.085, mats["Terracotta"], segs=10)
    create_cylinder("Prop_Tangerine_Bowl", col, (0.50, 0.28, 0.405), 0.11, 0.065, mats["WoodDark"], segs=14)
    for tidx, tpos in enumerate([(0.47, 0.27, 0.46), (0.53, 0.30, 0.46), (0.50, 0.24, 0.485)]):
        create_sphere(f"Prop_Tangerine_{tidx+1}", col, tpos, (0.032, 0.032, 0.027), mats["TangerineOrange"], subdiv=1)
    create_cylinder("Prop_HandLantern", col, (1.15, 4.62, 0.15), 0.075, 0.20, mats["HanjiGlow"], segs=10)
    create_box("Prop_ThrowPillow", col, (-2.85, -0.35, 0.12), (0.34, 0.34, 0.10), mats["CushionA"], rot_deg=(0, 0, 22), bevel=0.03)


# =====================================================================
# 6. JEJU HILLSIDE VILLAGE & OREUM VISTA
# =====================================================================
def build_jeju_vista(col, mats):
    # Surrounding ground & sloping hillside terrain (wraps smoothly around house pad so no sky gap!)
    bm = bmesh.new()
    nx, ny = 24, 22
    x_min, x_max = -95.0, 95.0
    y_min, y_max = -22.0, 98.0
    grid = []
    for iy in range(ny):
        ty = iy / float(ny - 1)
        y = y_min + ty * (y_max - y_min)
        row = []
        for ix in range(nx):
            tx = ix / float(nx - 1)
            x = x_min + tx * (x_max - x_min)
            slope_t = max(0.0, (y - 5.2) / (y_max - 5.2))
            z = -0.25 - 14.5 * (slope_t ** 0.88) + 0.85 * math.sin(x * 0.08 + slope_t * 2.5)
            if y < 6.2 and abs(x) < 10.0:
                z = -0.22
            row.append(bm.verts.new((x, y, z)))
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
    add_uvs(tobj, box_scale=0.05)

    # Helper matching hillside slope height for village objects
    def hill_z(px: float, py: float) -> float:
        st = max(0.0, (py - 5.2) / (y_max - 5.2))
        return -0.25 - 14.5 * (st ** 0.88) + 0.85 * math.sin(px * 0.08 + st * 2.5)

    # Distant coastal sea plane
    create_box("Jeju_Sea_Far", col, (0.0, 125.0, -17.5), (260.0, 110.0, 0.5), mats["SeaFar"], uv_scale=0.02)

    # Distant Jeju Oreum (오름) volcanic hill silhouettes
    oreum_specs = [
        ("Oreum_Center", (4.0, 108.0, -14.0), (54.0, 26.0, 26.5)),
        ("Oreum_Left", (-52.0, 118.0, -15.0), (48.0, 24.0, 22.0)),
        ("Oreum_Right", (56.0, 114.0, -15.0), (45.0, 22.0, 19.5)),
    ]
    for oname, opos, osc in oreum_specs:
        create_sphere(oname, col, opos, osc, mats["OreumFar"], subdiv=2)

    # 22 stylized Jeju neighborhood houses scattered down the hillside
    rng = random.Random(909)
    roof_mats = [mats["RoofTile_Blue"], mats["RoofTile_Orange"], mats["RoofTile_Green"], mats["RoofTile_Dark"]]
    house_positions = [
        (-12.0, 14.0), (-4.0, 16.5), (5.5, 15.0), (14.0, 17.5),
        (-22.0, 22.0), (-10.5, 25.0), (1.0, 26.0), (11.5, 24.5), (23.0, 26.0),
        (-28.0, 35.0), (-15.0, 37.0), (-3.5, 36.0), (8.0, 38.0), (19.5, 35.0), (31.0, 38.0),
        (-20.0, 50.0), (-7.0, 52.0), (6.0, 50.0), (18.0, 53.0),
        (-14.0, 66.0), (2.0, 68.0), (16.0, 65.0),
    ]
    for idx, (hx, hy) in enumerate(house_positions):
        hz = hill_z(hx, hy)
        w = rng.uniform(4.2, 5.8)
        d = rng.uniform(3.4, 4.6)
        h = rng.uniform(2.3, 3.0)
        yaw = rng.uniform(-22.0, 22.0)
        rmat = roof_mats[idx % len(roof_mats)]
        create_box(f"VillageHouse_Body_{idx:02d}", col, (hx, hy, hz + h * 0.5), (w, d, h), mats["PlasterWall"], rot_deg=(0, 0, yaw))
        create_wedge_prism(f"VillageHouse_Roof_{idx:02d}", col, (hx, hy, hz + h), w + 0.55, d + 0.55, 1.35, rmat, rot_deg=(0, 0, yaw))
        # Separate emissive window strip facing back toward our house!
        create_box(f"VillageHouse_Win_{idx:02d}", col, (hx, hy - d * 0.48, hz + h * 0.55), (w * 0.48, 0.14, 0.62), mats["VillageWindows"], rot_deg=(0, 0, yaw))

    # Stylized Jeju village greenery / tangerine & camellia trees
    for tidx in range(28):
        tx_pos = rng.uniform(-34.0, 34.0)
        ty_pos = rng.uniform(10.0, 58.0)
        tz_pos = hill_z(tx_pos, ty_pos)
        rad = rng.uniform(1.1, 2.2)
        create_sphere(f"VillageTree_{tidx:02d}", col, (tx_pos, ty_pos, tz_pos + rad * 0.9), (rad, rad, rad * 0.85), mats["FoliageGreen"], subdiv=1)

    # 6 Utility Poles with horizontal cross-arms along the hillside lane
    pole_coords = [(-16.0, 18.0), (-6.0, 21.5), (4.5, 22.5), (15.5, 21.0), (-11.0, 42.0), (10.5, 44.0)]
    for pidx, (px, py) in enumerate(pole_coords):
        pz = hill_z(px, py)
        create_cylinder(f"UtilityPole_{pidx:02d}", col, (px, py, pz + 3.2), 0.10, 6.4, mats["MetalDark"], segs=8)
        create_box(f"UtilityPole_Arm_{pidx:02d}", col, (px, py, pz + 5.8), (1.4, 0.08, 0.08), mats["MetalDark"])


# =====================================================================
# LIGHTING, CAMERAS & MODULAR FBX EXPORT + PREVIEW RENDERS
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
            path_mode="COPY",
            embed_textures=False,
        )
        print(f"[FBX] Exported {fbx_name}: {tris} tris ({os.path.getsize(fbx_path) // 1024} KB)")
    print(f"[BlenderTotal] Total World Triangles = {total_tris}")


def setup_eevee_lighting_and_render(col_arch) -> None:
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.eevee.taa_render_samples = 24
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.render.image_settings.file_format = "PNG"

    # Warm golden sunset sky background in EEVEE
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

    # Sunset Sun light
    sun_data = bpy.data.lights.new("Preview_Sun", type="SUN")
    sun_data.energy = 3.2
    sun_data.color = (1.0, 0.72, 0.44)
    sun_obj = bpy.data.objects.new("Preview_Sun", sun_data)
    sun_obj.rotation_euler = Euler((math.radians(68), math.radians(-18), math.radians(155)), "XYZ")
    link_to_collection(sun_obj, col_cam)

    # Cozy warm indoor point lights
    for lname, lpos, energy in [
        ("Preview_Lamp_Hanji", (1.30, 0.92, 0.65), 140.0),
        ("Preview_Lamp_CeilingFill", (0.20, 0.45, 3.10), 180.0),
        ("Preview_Lamp_DeskFill", (-2.60, 1.35, 1.65), 95.0),
        ("Preview_Lamp_Loft", (1.65, 1.25, 2.95), 90.0),
        ("Preview_Lamp_Veranda", (2.75, 4.58, 1.90), 110.0),
    ]:
        ld = bpy.data.lights.new(lname, type="POINT")
        ld.energy = energy
        ld.color = (1.0, 0.78, 0.50)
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
        direction = Vector(target) - Vector(loc)
        co.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
        link_to_collection(co, col_cam)
        scene.camera = co
        scene.render.filepath = os.path.join(ARTIFACT_DIR, out_file)
        bpy.ops.render.render(write_still=True)
        print(f"[Render] Saved {out_file}")

    render_cam("Cam_01_Hero", (-2.45, -2.05, 1.48), (0.65, 2.90, 1.35), "blender_01_interior_hero.png", lens=21.0)
    render_cam("Cam_02_VRDesk", (-1.15, -0.85, 1.45), (-3.25, 0.95, 1.05), "blender_02_vr_desk_detail.png", lens=24.0)
    render_cam("Cam_03_Terrace", (3.08, 3.18, 1.62), (-1.20, 5.40, 0.92), "blender_03_terrace_view.png", lens=20.0)

    # Temporarily hide roofs & cutaway front/left walls for clear isometric floorplan inspection
    cutaway_hide = [
        o for o in bpy.data.objects
        if o.name.startswith(("Roof_", "Rafter_", "Veranda_Eaves", "Wall_Front", "Wall_Gable_Front", "Wall_Left", "ProjectorScreen_"))
    ]
    for o in cutaway_hide:
        o.hide_render = True
    render_cam("Cam_04_Cutaway", (-6.2, -6.2, 6.8), (0.2, 0.8, 0.9), "blender_04_isometric_cutaway.png", lens=26.0)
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
    build_furniture_2f(col_f2, mats)
    build_vr_setup(col_vr, mats)
    build_terrace_and_props(col_ter, mats)
    build_jeju_vista(col_vis, mats)

    export_collections([col_arch, col_f1, col_f2, col_vr, col_ter, col_vis])
    setup_eevee_lighting_and_render(col_arch)

    os.makedirs(os.path.dirname(BLEND_PATH), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print("[build_jeju_world] COMPLETE")


if __name__ == "__main__":
    main()
