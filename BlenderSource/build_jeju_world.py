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
        "Mat_PlasterWall", base_color=(0.94, 0.90, 0.83, 1), roughness=0.84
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
        "Mat_VRGear_Dark", base_color=(0.13, 0.14, 0.16, 1), roughness=0.38, metallic=0.28
    )
    m["VRGear_LED"] = make_material(
        "Mat_VRGear_LED", base_color=(0.30, 0.95, 0.50, 1), roughness=0.2,
        emission_color=(0.30, 0.95, 0.50, 1.0), emission_strength=3.0
    )
    m["MonitorMain"] = make_material(
        "Mat_MonitorMain", base_color=(0.9, 0.9, 0.9, 1), roughness=0.2,
        direct_tex="monitor_main_screen.png", emission_color=(1, 1, 1, 1), emission_strength=1.15
    )
    m["MonitorSide"] = make_material(
        "Mat_MonitorSide", base_color=(0.9, 0.9, 0.9, 1), roughness=0.2,
        direct_tex="monitor_side_screen.png", emission_color=(1, 1, 1, 1), emission_strength=1.05
    )
    m["PCGlow"] = make_material(
        "Mat_PCGlow", base_color=(1.0, 0.68, 0.35, 1), roughness=0.2,
        emission_color=(1.0, 0.64, 0.32, 1.0), emission_strength=2.4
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
        "Mat_FoliageGreen", base_color=(0.16, 0.38, 0.17, 1), roughness=0.62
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
        "Mat_HillsideGrass", base_color=(0.24, 0.36, 0.20, 1), roughness=0.92
    )
    m["OreumFar"] = make_material(
        "Mat_OreumFar", base_color=(0.25, 0.29, 0.36, 1), roughness=0.95
    )
    m["SeaFar"] = make_material(
        "Mat_SeaFar", base_color=(0.22, 0.33, 0.44, 1), roughness=0.22
    )
    m["FairyGlow"] = make_material(
        "Mat_FairyGlow", base_color=(1.0, 0.86, 0.56, 1), roughness=0.2,
        emission_color=(1.0, 0.82, 0.44, 1.0), emission_strength=3.6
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
    for fn in os.listdir(model_dir):
        low = fn.lower()
        if low.endswith(".gltf") or low.endswith(".glb"):
            gltf_path = os.path.join(model_dir, fn)
        elif low.endswith(".fbx"):
            fbx_path = os.path.join(model_dir, fn)

    before_objs = set(bpy.data.objects)
    if gltf_path:
        bpy.ops.import_scene.gltf(filepath=gltf_path)
    elif fbx_path:
        bpy.ops.import_scene.fbx(filepath=fbx_path)
    else:
        print(f"  WARN: no gltf/fbx in {model_dir}")
        return None

    new_objs = [o for o in bpy.data.objects if o not in before_objs]
    meshes = [o for o in new_objs if o.type == "MESH" and len(o.data.polygons) > 0]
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


def create_sphere(name: str, col, center, scale, mat, subdiv: int = 2, smooth: bool = True):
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


def create_tube_polyline(name: str, col, points: list[Vector], radius: float, mat, segs: int = 8):
    """Create a smooth 3D tube along a list of Vector points (cables, AIO tubes, fairy wires)."""
    bm = bmesh.new()
    rings = []
    for idx, p in enumerate(points):
        if idx == 0:
            tan = (points[1] - p).normalized()
        elif idx == len(points) - 1:
            tan = (p - points[-2]).normalized()
        else:
            tan = (points[idx + 1] - points[idx - 1]).normalized()
        up = Vector((0, 0, 1)) if abs(tan.z) < 0.92 else Vector((1, 0, 0))
        side = tan.cross(up).normalized()
        up2 = side.cross(tan).normalized()
        ring = []
        for k in range(segs):
            ang = 2.0 * math.pi * k / segs
            vpos = p + (side * math.cos(ang) + up2 * math.sin(ang)) * radius
            ring.append(bm.verts.new(vpos))
        rings.append(ring)
    for i in range(len(rings) - 1):
        for k in range(segs):
            kn = (k + 1) % segs
            bm.faces.new((rings[i][k], rings[i][kn], rings[i + 1][kn], rings[i + 1][k]))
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


# =====================================================================
# 1. ARCHITECTURE (HIGH-DETAIL KOREAN-JEJU FUSION)
# =====================================================================
def build_architecture(col, mats):
    # Main 1F floor + Entryway recessed dark basalt stone tile + beveled wood threshold
    create_box("Floor_1F_Main", col, (0.7, 0.0, -0.05), (5.4, 5.6, 0.10), mats["WoodFloor"], uv_scale=0.35)
    create_box("Floor_1F_EntryBridge", col, (-2.8, 0.85, -0.05), (1.6, 3.9, 0.10), mats["WoodFloor"], uv_scale=0.35)
    create_box("Floor_Entryway_Tile", col, (-2.8, -1.95, -0.11), (1.6, 1.7, 0.10), mats["JejuBasalt"], uv_scale=0.7)
    create_box("Entry_Step_Trim", col, (-1.98, -1.95, -0.025), (0.07, 1.74, 0.06), mats["WoodDark"], bevel=0.008)
    create_box("Entry_Step_Trim_N", col, (-2.80, -1.08, -0.025), (1.66, 0.07, 0.06), mats["WoodDark"], bevel=0.008)

    # Interior & exterior walls
    create_box("Wall_Left", col, (-3.66, 0.0, 1.925), (0.14, 5.74, 3.85), mats["PlasterWall"])
    create_box("Wall_Right", col, (3.46, 0.0, 1.925), (0.14, 5.74, 3.85), mats["PlasterWall"])
    create_box("Wall_Front", col, (-0.1, -2.86, 1.925), (7.12, 0.14, 3.85), mats["PlasterWall"])

    # Korean studio entry door with recessed paneling & smart digital door lock
    create_box("Entry_Door_Frame", col, (-2.82, -2.79, 1.05), (1.04, 0.09, 2.14), mats["WoodDark"], bevel=0.008)
    create_box("Entry_Door_Panel", col, (-2.82, -2.775, 1.02), (0.92, 0.05, 2.06), mats["WoodDark"])
    create_box("Entry_Door_Handle", col, (-2.44, -2.735, 1.00), (0.04, 0.04, 0.14), mats["MetalDark"], bevel=0.006)
    create_box("Entry_Door_Lock", col, (-2.44, -2.74, 1.15), (0.075, 0.04, 0.18), mats["MetalDark"], bevel=0.005)
    create_box("Entry_Door_LED", col, (-2.44, -2.718, 1.19), (0.032, 0.01, 0.032), mats["VRGear_LED"])

    # Back wall around sliding terrace door & 2F loft back window
    create_box("Wall_Back_Left", col, (-2.225, 2.86, 1.925), (2.95, 0.14, 3.85), mats["PlasterWall"])
    create_box("Wall_Back_Right", col, (2.825, 2.86, 1.925), (1.35, 0.14, 3.85), mats["PlasterWall"])
    create_box("Wall_Back_AboveDoor_L", col, (-0.20, 2.86, 3.015), (1.10, 0.14, 1.67), mats["PlasterWall"])
    create_box("Wall_Back_AboveDoor_R", col, (1.70, 2.86, 3.015), (0.90, 0.14, 1.67), mats["PlasterWall"])
    create_box("Wall_Back_UnderLoftWin", col, (0.80, 2.86, 2.515), (0.90, 0.14, 0.67), mats["PlasterWall"])
    create_box("Wall_Back_OverLoftWin", col, (0.80, 2.86, 3.675), (0.90, 0.14, 0.35), mats["PlasterWall"])

    # Intricate 2F loft back hanji lattice window
    create_box("Loft_BackWin_Frame", col, (0.80, 2.86, 3.175), (0.96, 0.16, 0.70), mats["WoodDark"], bevel=0.006)
    create_box("Loft_BackWin_Hanji", col, (0.80, 2.845, 3.175), (0.84, 0.06, 0.58), mats["HanjiGlow"])
    for wz in (2.98, 3.11, 3.24, 3.37):
        create_box(f"Loft_BackWin_BarH_{wz:.2f}", col, (0.80, 2.815, wz), (0.84, 0.05, 0.018), mats["WoodDark"])
    for wx in (0.50, 0.65, 0.80, 0.95, 1.10):
        create_box(f"Loft_BackWin_BarV_{wx:.2f}", col, (wx, 2.815, 3.175), (0.018, 0.05, 0.58), mats["WoodDark"])

    # Baseboard moldings (걸레받이) along interior 1F walls
    create_box("Baseboard_Left", col, (-3.58, 0.0, 0.045), (0.03, 5.56, 0.09), mats["WoodDark"], bevel=0.005)
    create_box("Baseboard_Right", col, (3.38, 0.0, 0.045), (0.03, 5.56, 0.09), mats["WoodDark"], bevel=0.005)
    create_box("Baseboard_Front", col, (-0.1, -2.78, 0.045), (6.94, 0.03, 0.09), mats["WoodDark"], bevel=0.005)
    create_box("Baseboard_BackL", col, (-2.22, 2.78, 0.045), (2.78, 0.03, 0.09), mats["WoodDark"], bevel=0.005)
    create_box("Baseboard_BackR", col, (2.80, 2.78, 0.045), (1.20, 0.03, 0.09), mats["WoodDark"], bevel=0.005)

    # Gable triangles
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

    # Chamfered interior wood columns & stone plinths (주춧돌)
    for x in (-3.54, 3.34):
        for y in (-2.74, 0.0, 2.74):
            create_box(f"Col_Plinth_{x:.1f}_{y:.1f}", col, (x, y, 0.05), (0.17, 0.17, 0.10), mats["JejuBasalt"], bevel=0.01)
            create_box(f"Col_Wood_{x:.1f}_{y:.1f}", col, (x, y, 1.96), (0.14, 0.14, 3.74), mats["WoodDark"], bevel=0.01)
    create_box("Beam_Top_Left", col, (-3.54, 0.0, 3.82), (0.15, 5.72, 0.17), mats["WoodDark"], bevel=0.008)
    create_box("Beam_Top_Right", col, (3.34, 0.0, 3.82), (0.15, 5.72, 0.17), mats["WoodDark"], bevel=0.008)
    create_box("Beam_Ridge_Center", col, (-0.10, 0.0, 4.78), (0.18, 5.72, 0.22), mats["WoodDark"], bevel=0.01)

    # Interior wood ceiling paneling (천장 반자) + outer tiled roof + exposed chamfered rafters
    slope_deg = math.degrees(math.atan2(1.07, 3.63))
    half_len = math.hypot(1.07, 3.63) + 0.35
    create_box("Ceiling_Wood_Left", col, (-1.94, 0.0, 4.35), (half_len - 0.1, 5.72, 0.06), mats["WoodFloor"], rot_deg=(0.0, -slope_deg, 0.0), uv_scale=0.4)
    create_box("Ceiling_Wood_Right", col, (1.74, 0.0, 4.35), (half_len - 0.1, 5.72, 0.06), mats["WoodFloor"], rot_deg=(0.0, slope_deg, 0.0), uv_scale=0.4)
    create_box("Roof_Slope_Left", col, (-2.00, 0.0, 4.46), (half_len, 6.20, 0.10), mats["RoofTile_Dark"], rot_deg=(0.0, -slope_deg, 0.0), uv_scale=0.45)
    create_box("Roof_Slope_Right", col, (1.80, 0.0, 4.46), (half_len, 6.20, 0.10), mats["RoofTile_Dark"], rot_deg=(0.0, slope_deg, 0.0), uv_scale=0.45)
    create_box("Roof_Ridge_Cap", col, (-0.10, 0.0, 5.04), (0.34, 6.24, 0.14), mats["RoofTile_Dark"], bevel=0.01)

    for y in (-2.2, -1.1, 0.0, 1.1, 2.2):
        create_box(f"Rafter_L_{y:.1f}", col, (-1.85, y, 4.28), (3.70, 0.095, 0.13), mats["WoodDark"], rot_deg=(0.0, -slope_deg, 0.0), bevel=0.008)
        create_box(f"Rafter_R_{y:.1f}", col, (1.65, y, 4.28), (3.70, 0.095, 0.13), mats["WoodDark"], rot_deg=(0.0, slope_deg, 0.0), bevel=0.008)

    # Traditional Korean fine-lattice sliding doors (띠살문) + brass pulls + sheer curtains!
    create_box("Terrace_DoorFrame_Top", col, (0.70, 2.82, 2.18), (3.04, 0.18, 0.12), mats["WoodDark"], bevel=0.008)
    create_box("Terrace_DoorFrame_L", col, (-0.75, 2.82, 1.09), (0.10, 0.18, 2.18), mats["WoodDark"], bevel=0.006)
    create_box("Terrace_DoorFrame_R", col, (2.15, 2.82, 1.09), (0.10, 0.18, 2.18), mats["WoodDark"], bevel=0.006)
    create_box("Terrace_DoorTrack_Bot", col, (0.70, 2.82, 0.02), (2.94, 0.16, 0.04), mats["WoodDark"])

    def build_sliding_door(prefix: str, cx: float, cy: float, is_hanji: bool):
        w, h = 0.96, 2.10
        create_box(f"{prefix}_StileL", col, (cx - w * 0.47, cy, 1.07), (0.055, 0.045, h), mats["WoodDark"], bevel=0.004)
        create_box(f"{prefix}_StileR", col, (cx + w * 0.47, cy, 1.07), (0.055, 0.045, h), mats["WoodDark"], bevel=0.004)
        create_box(f"{prefix}_RailB", col, (cx, cy, 0.09), (w, 0.045, 0.14), mats["WoodDark"])
        create_box(f"{prefix}_RailT", col, (cx, cy, 2.09), (w, 0.045, 0.08), mats["WoodDark"])
        create_box(f"{prefix}_Pull", col, (cx + (0.36 if is_hanji else -0.36), cy - 0.026, 0.98), (0.032, 0.012, 0.12), mats["MetalBrass"], bevel=0.003)
        if is_hanji:
            create_box(f"{prefix}_Hanji", col, (cx, cy, 1.08), (w - 0.08, 0.014, h - 0.14), mats["HanjiPaper"])
            for gz in (0.32, 0.56, 0.80, 1.04, 1.28, 1.52, 1.76, 1.94):
                create_box(f"{prefix}_GridH_{gz:.2f}", col, (cx, cy, gz), (w - 0.08, 0.026, 0.015), mats["WoodDark"])
            for gx in (-0.30, -0.15, 0.0, 0.15, 0.30):
                create_box(f"{prefix}_GridV_{gx:.2f}", col, (cx + gx, cy, 1.08), (0.015, 0.026, h - 0.14), mats["WoodDark"])
        else:
            create_box(f"{prefix}_Glass", col, (cx, cy, 1.08), (w - 0.08, 0.014, h - 0.14), mats["GlassClear"])

    build_sliding_door("SlidingDoor_LeftOpen", -0.32, 2.78, False)
    build_sliding_door("SlidingDoor_RightHanji", 1.66, 2.83, True)

    # Brass curtain rod + pleated sheer linen curtains flanking doorway
    create_cylinder("Curtain_Rod", col, (0.70, 2.66, 2.13), 0.012, 3.30, mats["MetalBrass"], segs=10, rot_deg=(0, 90, 0))
    create_pleated_curtain("Curtain_Left", col, (-0.72, 2.65, 1.10), 0.58, 2.02, mats["SheerCurtain"], folds=9)
    create_pleated_curtain("Curtain_Right", col, (2.06, 2.65, 1.10), 0.52, 2.02, mats["SheerCurtain"], folds=8)

    # 2F Attic Loft Mezzanine
    create_box("Loft_Floor_Slab", col, (1.315, 1.765, 2.19), (4.13, 2.03, 0.12), mats["WoodFloor"], uv_scale=0.35)
    create_box("Loft_Front_Fascia", col, (1.315, 0.75, 2.19), (4.16, 0.095, 0.19), mats["WoodDark"], bevel=0.008)
    create_box("Loft_Left_Beam", col, (-0.75, 1.765, 2.19), (0.095, 2.06, 0.19), mats["WoodDark"], bevel=0.008)
    create_box("Loft_Back_Post", col, (-0.78, 2.72, 1.12), (0.12, 0.12, 2.24), mats["WoodDark"], bevel=0.008)
    create_box("Loft_KneeBrace", col, (-0.75, 1.12, 1.98), (0.085, 0.62, 0.085), mats["WoodDark"], rot_deg=(-42, 0, 0), bevel=0.006)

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

    # Bullnose Staircase + Ramp Collider
    num_steps = 11
    y0, y1, z1 = -2.00, 0.75, 2.25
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
    for px in (-1.52, 3.42):
        create_box(f"Veranda_Plinth_{px:.2f}", col, (px, 4.95, 0.07), (0.18, 0.18, 0.14), mats["JejuBasalt"], bevel=0.01)
        create_box(f"Veranda_Post_{px:.2f}", col, (px, 4.95, 1.22), (0.125, 0.125, 2.24), mats["WoodDark"], bevel=0.008)


# =====================================================================
# 2. FURNITURE 1F (WITH CC0 MODELS + SCULPTED SOFT FURNITURE)
# =====================================================================
def build_furniture_1f(col, mats):
    # Entryway shoe rack & Spawn Control Panel Bezel
    create_box("Entry_ShoeRack_Top", col, (-3.36, -2.42, 0.62), (0.36, 0.72, 0.03), mats["WoodDark"], bevel=0.005)
    create_box("Entry_ShoeRack_Mid", col, (-3.36, -2.42, 0.30), (0.36, 0.72, 0.025), mats["WoodDark"], bevel=0.004)
    create_box("Entry_ShoeRack_SideA", col, (-3.36, -2.76, 0.30), (0.36, 0.03, 0.66), mats["WoodDark"])
    create_box("Entry_ShoeRack_SideB", col, (-3.36, -2.08, 0.30), (0.36, 0.03, 0.66), mats["WoodDark"])
    for idx, sy in enumerate((-2.56, -2.28)):
        create_sculpted_cushion(f"Entry_Slipper_L_{idx}", col, (-3.36, sy - 0.05, 0.34), (0.24, 0.09, 0.05), mats["CushionB"])
        create_sculpted_cushion(f"Entry_Slipper_R_{idx}", col, (-3.36, sy + 0.05, 0.34), (0.24, 0.09, 0.05), mats["CushionB"])

    # Spawn panel wooden frame + bezel on -X wall
    create_box("SpawnPanel_Frame", col, (-3.575, -1.92, 1.42), (0.045, 1.26, 0.80), mats["WoodDark"], bevel=0.008)
    create_box("SpawnPanel_Backplate", col, (-3.550, -1.92, 1.42), (0.015, 1.14, 0.68), mats["MetalDark"])

    # Woven Herringbone Rug + Authentic CC0 Chinese/East-Asian Tea Table (`LowTable_Top`)
    create_box("Lounge_WovenRug", col, (0.25, 0.10, 0.012), (2.48, 2.08, 0.024), mats["WovenRug"], bevel=0.008, uv_scale=0.8)
    tea_tbl = import_cc0_prop("chinese_tea_table", col, "LowTable_Top", (0.25, 0.15, 0.024), target_width=0.98, max_tris=3500)
    if tea_tbl is None:
        create_box("LowTable_Top", col, (0.25, 0.15, 0.35), (0.98, 0.76, 0.045), mats["WoodFloor"], bevel=0.008)

    # Determine actual tabletop Z surface from LowTable_Top
    table_top_z = 0.385
    if tea_tbl is not None:
        table_top_z = tea_tbl.location.z + max(v.co.z for v in tea_tbl.data.vertices)

    # 4 Plush Sculpted Lounge Floor Cushions clearly spaced around 0.98m low tea table
    cushion_spots = [
        ("Lounge_Cushion_01", (0.25, -0.62, 0.072), mats["CushionA"], 6),
        ("Lounge_Cushion_02", (0.25, 0.92, 0.072), mats["CushionB"], -8),
        ("Lounge_Cushion_03", (-0.56, 0.15, 0.072), mats["CushionCream"], 4),
        ("Lounge_Cushion_04", (1.06, 0.15, 0.072), mats["CushionA"], -5),
    ]
    for cname, cpos, cmat, yaw in cushion_spots:
        create_sculpted_cushion(cname, col, cpos, (0.48, 0.48, 0.09), cmat, rot_deg=(0, 0, yaw))

    # Slatted Korean Hanji Floor Lamp beside lounge
    lx, ly = 1.38, 0.96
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

    # CC0 Tea Set centerpiece + CC0 Carved Wooden Bowl + Jeju Tangerines on table
    import_cc0_prop("tea_set_01", col, "CC0_TeaSet_Center", (0.08, 0.18, table_top_z), target_width=0.34, rot_deg=(0, 0, 22), max_tris=2800)

    # Full-length Wooden Mirror Frame + 2 Mirror Cushions + CC0 Houseplant + Wall Clock
    create_box("Mirror_Frame_Back", col, (-3.54, -0.35, 0.96), (0.055, 1.04, 1.84), mats["WoodDark"], bevel=0.008)
    create_box("Mirror_Surface_Placeholder", col, (-3.508, -0.35, 0.96), (0.015, 0.90, 1.70), mats["MirrorGlass"])
    create_sculpted_cushion("Mirror_Cushion_01", col, (-2.62, -0.58, 0.06), (0.50, 0.50, 0.095), mats["CushionB"], rot_deg=(0, 0, 6))
    create_sculpted_cushion("Mirror_Cushion_02", col, (-2.58, 0.02, 0.06), (0.50, 0.50, 0.095), mats["CushionCream"], rot_deg=(0, 0, 16))
    import_cc0_prop("potted_plant_01", col, "CC0_Mirror_Plant", (-2.96, -1.00, 0.0), target_height=0.82, max_tris=3800, is_foliage=True)
    import_cc0_prop("wall_clock", col, "CC0_WallClock", (-1.82, 2.775, 2.15), target_height=0.38, rot_deg=(0, 0, 180), max_tris=1800)

    # Jeju wall poster + shelves + brackets + CC0 leather encyclopedia books + ceramic vase + potted plant
    create_box("JejuPoster_Frame", col, (-3.575, 0.42, 1.48), (0.028, 0.46, 0.60), mats["WoodDark"], bevel=0.005)
    create_box("JejuPoster_Art", col, (-3.558, 0.42, 1.48), (0.01, 0.40, 0.52), mats["PosterJeju"], planar_uv=True)
    create_box("WallShelf_Lower", col, (-3.45, 0.44, 0.80), (0.24, 0.72, 0.03), mats["WoodFloor"], bevel=0.005)
    for by in (0.22, 0.66):
        create_box(f"WallShelf_Lower_Bracket_{by:.2f}", col, (-3.48, by, 0.73), (0.18, 0.022, 0.11), mats["MetalDark"])
    create_box("WallShelf_Upper", col, (-3.45, 1.38, 1.88), (0.22, 1.25, 0.03), mats["WoodFloor"], bevel=0.005)
    for by in (0.88, 1.88):
        create_box(f"WallShelf_Upper_Bracket_{by:.2f}", col, (-3.48, by, 1.81), (0.16, 0.022, 0.11), mats["MetalDark"])
    import_cc0_prop("book_encyclopedia_set_01", col, "CC0_Shelf_Books", (-3.44, 1.06, 1.895), target_width=0.46, rot_deg=(0, 0, 90), max_tris=2400)
    import_cc0_prop("ceramic_vase_01", col, "CC0_Shelf_Vase", (-3.44, 1.56, 1.895), target_height=0.26, max_tris=1800)
    import_cc0_prop("potted_plant_02", col, "CC0_Shelf_SmallPlant", (-3.44, 1.84, 1.895), target_height=0.24, max_tris=2800, is_foliage=True)

    # Detailed Korean Kitchenette (counter + sink + curved gooseneck faucet + induction + retro fridge + CC0 kettle)
    create_box("Kitchen_Counter_Base", col, (-2.80, 2.48, 0.425), (1.46, 0.56, 0.85), mats["WoodFloor"], bevel=0.006)
    create_box("Kitchen_Counter_Top", col, (-2.80, 2.48, 0.865), (1.48, 0.58, 0.035), mats["CeramicWhite"], bevel=0.005)
    create_box("Kitchen_Sink_Basin", col, (-3.14, 2.48, 0.878), (0.48, 0.38, 0.025), mats["MetalDark"])
    create_tube_polyline(
        "Kitchen_Gooseneck_Faucet", col,
        [Vector((-3.14, 2.68, 0.89)), Vector((-3.14, 2.68, 1.07)), Vector((-3.14, 2.63, 1.14)), Vector((-3.14, 2.55, 1.13)), Vector((-3.14, 2.52, 1.05))],
        0.013, mats["MetalDark"], segs=10
    )
    create_box("Kitchen_Induction_Glass", col, (-2.42, 2.46, 0.888), (0.44, 0.40, 0.014), mats["VRGear_Dark"], bevel=0.003)
    create_box("Kitchen_UpperCabinet", col, (-2.80, 2.60, 1.72), (1.44, 0.34, 0.55), mats["WoodDark"], bevel=0.006)
    create_box("Kitchen_MiniFridge", col, (-1.82, 2.46, 0.52), (0.48, 0.52, 1.04), mats["CeramicWhite"], bevel=0.03)
    create_box("Kitchen_MiniFridge_Handle", col, (-1.96, 2.185, 0.74), (0.14, 0.025, 0.035), mats["MetalDark"], bevel=0.006)
    import_cc0_prop("vintage_electric_kettle", col, "CC0_Kitchen_Kettle", (-2.74, 2.42, 0.882), target_height=0.26, rot_deg=(0, 0, -35), max_tris=2500)

    # Front Wall (-Y): 16:9 Projector Screen + CC0 Chinese Console Table + CC0 Cassette Player + Ceiling Mini-Projector
    create_box("ProjectorScreen_Frame", col, (0.35, -2.755, 1.58), (2.28, 0.045, 1.32), mats["WoodDark"], bevel=0.008)
    create_box("ProjectorScreen_Surface", col, (0.35, -2.73, 1.58), (2.20, 0.015, 1.24), mats["ProjectorScreen"], planar_uv=True)
    console = import_cc0_prop("chinese_console_table", col, "MediaConsole_Body", (0.35, -2.48, 0.0), target_height=0.62, max_tris=3500)
    console_z = 0.62
    if console is None:
        create_box("MediaConsole_Body", col, (0.35, -2.54, 0.24), (1.72, 0.42, 0.44), mats["WoodDark"])
        console_z = 0.46
    import_cc0_prop("cassette_player", col, "CC0_CassettePlayer", (-0.12, -2.46, console_z), target_width=0.38, rot_deg=(0, 0, 8), max_tris=2200)
    import_cc0_prop("potted_plant_02", col, "CC0_Console_Plant", (0.86, -2.46, console_z), target_height=0.30, max_tris=2800, is_foliage=True)

    # Ceiling mini-projector
    create_cylinder("Projector_MountPole", col, (0.35, 0.15, 4.02), 0.018, 1.52, mats["MetalDark"], segs=12)
    create_box("Projector_Body", col, (0.35, 0.15, 3.24), (0.28, 0.25, 0.11), mats["CeramicWhite"], bevel=0.02)
    create_cylinder("Projector_Lens", col, (0.35, 0.00, 3.24), 0.044, 0.05, mats["MetalDark"], segs=16, rot_deg=(90, 0, 0))


# =====================================================================
# 3. FURNITURE 2F LOFT
# =====================================================================
def build_furniture_2f(col, mats):
    # Under-stair paneled drawer cabinet + shelves
    create_box("UnderStair_Cabinet", col, (2.92, 0.36, 0.54), (0.86, 0.76, 1.06), mats["WoodDark"], bevel=0.008)
    for dz in (0.22, 0.54, 0.86):
        create_box(f"UnderStair_DrawerFace_{dz:.2f}", col, (2.48, 0.36, dz), (0.025, 0.66, 0.25), mats["WoodFloor"], bevel=0.005)
        create_sphere(f"UnderStair_Knob_{dz:.2f}", col, (2.46, 0.36, dz), (0.018, 0.018, 0.018), mats["MetalBrass"], subdiv=1)

    # 2F Attic Loft Futon Bed (soft sculpted futon, draped blanket, pillows)
    create_box("Loft_Bed_Platform", col, (0.95, 2.02, 2.31), (1.92, 1.32, 0.12), mats["WoodDark"], bevel=0.01)
    create_sculpted_cushion("Loft_Futon_Mattress", col, (0.95, 2.02, 2.44), (1.84, 1.24, 0.15), mats["CushionCream"], pinch=0.06)
    create_sculpted_cushion("Loft_Blanket", col, (0.68, 2.02, 2.525), (1.24, 1.24, 0.075), mats["CushionA"], pinch=0.08)
    create_sculpted_cushion("Loft_Pillow_A", col, (1.60, 1.75, 2.57), (0.34, 0.48, 0.11), mats["CushionCream"], rot_deg=(0, -8, 6))
    create_sculpted_cushion("Loft_Pillow_B", col, (1.60, 2.28, 2.57), (0.34, 0.48, 0.11), mats["CushionB"], rot_deg=(0, -8, -5))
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
    # Walnut/Oak Desk + Dark Metal Frame + Stitched Deskmat
    create_box("Desk_Tabletop", col, (-3.15, 1.35, 0.74), (0.76, 1.54, 0.04), mats["WoodFloor"], bevel=0.009)
    for dy in (0.64, 2.06):
        create_box(f"Desk_LegFront_{dy:.2f}", col, (-2.82, dy, 0.36), (0.045, 0.045, 0.72), mats["MetalDark"], bevel=0.004)
        create_box(f"Desk_LegBack_{dy:.2f}", col, (-3.48, dy, 0.36), (0.045, 0.045, 0.72), mats["MetalDark"], bevel=0.004)
        create_box(f"Desk_LegFoot_{dy:.2f}", col, (-3.15, dy, 0.02), (0.70, 0.045, 0.04), mats["MetalDark"], bevel=0.004)
    create_box("Desk_Mat", col, (-3.03, 1.24, 0.764), (0.38, 0.86, 0.007), mats["VRGear_Dark"], bevel=0.003)

    # Ergonomic Mesh Office Chair (contoured seat, lumbar backrest, armrests, 5-star wheels)
    cx, cy, yaw = -2.42, 1.32, -16.0
    create_sculpted_cushion("Chair_Seat", col, (cx, cy, 0.475), (0.48, 0.48, 0.075), mats["VRGear_Dark"], rot_deg=(0, 0, yaw), pinch=0.05)
    create_box("Chair_BackFrame", col, (cx + 0.22, cy + 0.06, 0.86), (0.045, 0.45, 0.66), mats["MetalDark"], rot_deg=(0, 8, yaw), bevel=0.015)
    create_sculpted_cushion("Chair_BackCushion", col, (cx + 0.20, cy + 0.05, 0.86), (0.06, 0.41, 0.60), mats["VRGear_Dark"], rot_deg=(0, 8, yaw), pinch=0.06)
    for side_off in (-0.25, 0.25):
        create_box(f"Chair_Armrest_{side_off:.2f}", col, (cx - 0.02, cy + side_off, 0.64), (0.26, 0.06, 0.03), mats["VRGear_Dark"], rot_deg=(0, 0, yaw), bevel=0.008)
        create_box(f"Chair_ArmStem_{side_off:.2f}", col, (cx + 0.04, cy + side_off, 0.54), (0.035, 0.035, 0.19), mats["MetalDark"])
    create_cylinder("Chair_Stem", col, (cx, cy, 0.25), 0.030, 0.38, mats["MetalDark"], segs=14)
    for k in range(5):
        ang = k * (2.0 * math.pi / 5.0)
        dx, dy = math.cos(ang), math.sin(ang)
        create_box(f"Chair_BaseLeg_{k}", col, (cx + dx * 0.16, cy + dy * 0.16, 0.065), (0.30, 0.038, 0.032), mats["MetalDark"], rot_deg=(0, 0, math.degrees(ang)), bevel=0.005)
        create_cylinder(f"Chair_Caster_{k}", col, (cx + dx * 0.29, cy + dy * 0.29, 0.028), 0.026, 0.032, mats["VRGear_Dark"], segs=10, rot_deg=(90, 0, math.degrees(ang)))

    # 9-Segment Curved 34" Ultrawide Monitor + Aluminum V-Stand + Bias Glow Strip
    m_center = Vector((-3.34, 1.34, 1.04))
    radius_curve = 1.45
    n_seg = 9
    span_deg = 28.0
    seg_w = (2.0 * math.pi * radius_curve * (span_deg / 360.0)) / n_seg
    bm_scr = bmesh.new()
    bm_bez = bmesh.new()
    uv_scr = bm_scr.loops.layers.uv.verify()
    scr_h, bez_h = 0.34, 0.37
    for i in range(n_seg):
        t0, t1 = i / float(n_seg), (i + 1) / float(n_seg)
        a0 = math.radians(-span_deg * 0.5 + t0 * span_deg)
        a1 = math.radians(-span_deg * 0.5 + t1 * span_deg)
        # Curve concavely facing +X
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

        # Back bezel shell
        b_bl = bm_bez.verts.new((x0 - 0.015, y0 * 1.0, m_center.z - bez_h * 0.5))
        b_br = bm_bez.verts.new((x1 - 0.015, y1 * 1.0, m_center.z - bez_h * 0.5))
        b_tr = bm_bez.verts.new((x1 - 0.015, y1 * 1.0, m_center.z + bez_h * 0.5))
        b_tl = bm_bez.verts.new((x0 - 0.015, y0 * 1.0, m_center.z + bez_h * 0.5))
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

    create_box("Monitor_Main_Stand", col, (-3.39, 1.34, 0.90), (0.04, 0.06, 0.28), mats["MetalDark"], bevel=0.005)
    create_box("Monitor_Main_Foot", col, (-3.34, 1.34, 0.77), (0.18, 0.30, 0.016), mats["MetalDark"], bevel=0.005)
    create_box("Monitor_BiasLED", col, (-3.36, 1.34, 1.04), (0.015, 0.42, 0.03), mats["PCGlow"])

    # Vertical 24" Side Monitor
    create_box("Monitor_Side_Stand", col, (-3.34, 0.84, 0.92), (0.04, 0.05, 0.32), mats["MetalDark"], rot_deg=(0, 0, -24))
    create_box("Monitor_Side_Bezel", col, (-3.28, 0.84, 1.07), (0.028, 0.32, 0.52), mats["VRGear_Dark"], rot_deg=(0, 0, -24), bevel=0.005)
    create_box("Monitor_Side_Screen", col, (-3.264, 0.847, 1.07), (0.008, 0.29, 0.49), mats["MonitorSide"], rot_deg=(0, 0, -24), planar_uv=True)

    # Detailed Tempered-Glass Mid-Tower PC Case (motherboard, dual-fan GPU, AIO tubes, 3 halo front fans, RAM!)
    pc_x, pc_y = -3.15, 1.92
    create_box("PC_Chassis_Back", col, (pc_x, pc_y + 0.10, 0.98), (0.44, 0.03, 0.45), mats["MetalDark"])
    create_box("PC_Chassis_Top", col, (pc_x, pc_y, 1.195), (0.44, 0.23, 0.025), mats["MetalDark"])
    create_box("PC_Chassis_Bot", col, (pc_x, pc_y, 0.80), (0.44, 0.23, 0.09), mats["MetalDark"])
    create_box("PC_Chassis_Front", col, (pc_x + 0.21, pc_y, 0.98), (0.025, 0.23, 0.45), mats["MetalDark"])
    create_box("PC_Chassis_Rear", col, (pc_x - 0.21, pc_y, 0.98), (0.025, 0.23, 0.45), mats["MetalDark"])
    create_box("PC_Motherboard", col, (pc_x - 0.03, pc_y + 0.06, 1.01), (0.28, 0.015, 0.30), mats["VRGear_Dark"])
    create_box("PC_GPU_Body", col, (pc_x - 0.02, pc_y - 0.01, 0.94), (0.26, 0.11, 0.045), mats["VRGear_Dark"], bevel=0.004)
    create_box("PC_GPU_LED", col, (pc_x - 0.02, pc_y - 0.068, 0.945), (0.18, 0.008, 0.012), mats["PCGlow"])
    create_cylinder("PC_AIO_Block", col, (pc_x - 0.05, pc_y + 0.02, 1.05), 0.034, 0.035, mats["PCGlow"], segs=16, rot_deg=(90, 0, 0))
    create_tube_polyline("PC_AIO_TubeA", col, [Vector((pc_x - 0.03, pc_y + 0.01, 1.06)), Vector((pc_x + 0.04, pc_y - 0.02, 1.12)), Vector((pc_x + 0.06, pc_y + 0.02, 1.17))], 0.009, mats["VRGear_Dark"])
    create_tube_polyline("PC_AIO_TubeB", col, [Vector((pc_x - 0.03, pc_y + 0.01, 1.03)), Vector((pc_x + 0.06, pc_y - 0.03, 1.09)), Vector((pc_x + 0.09, pc_y + 0.02, 1.17))], 0.009, mats["VRGear_Dark"])
    for ridx in range(2):
        create_box(f"PC_RAM_{ridx}", col, (pc_x + 0.015 + ridx * 0.016, pc_y + 0.03, 1.06), (0.008, 0.035, 0.11), mats["PCGlow"])
    for fz in (0.90, 1.01, 1.12):
        create_cylinder(f"PC_FrontFan_{fz:.2f}", col, (pc_x + 0.185, pc_y, fz), 0.048, 0.02, mats["PCGlow"], segs=16, rot_deg=(0, 90, 0))
    create_box("PC_Case_Glass", col, (pc_x, pc_y - 0.112, 1.01), (0.40, 0.008, 0.36), mats["GlassClear"])

    # Mechanical Keyboard with sculpted keycap rows + Ergonomic Wireless Mouse + Desk Lamp CC0
    create_box("Desk_Keyboard_Base", col, (-3.03, 1.32, 0.774), (0.145, 0.365, 0.018), mats["MetalDark"], bevel=0.004)
    create_box("Desk_Keyboard_Glow", col, (-3.03, 1.32, 0.771), (0.150, 0.370, 0.006), mats["PCGlow"])
    for row_i in range(4):
        rx = -3.08 + row_i * 0.032
        create_box(f"Desk_KeyRow_{row_i}", col, (rx, 1.32, 0.790), (0.024, 0.34, 0.012), mats["VRGear_Dark"], bevel=0.002)
    create_sphere("Desk_Mouse", col, (-3.03, 1.00, 0.780), (0.056, 0.034, 0.022), mats["VRGear_Dark"], subdiv=2)
    import_cc0_prop("desk_lamp_arm_01", col, "CC0_DeskLamp", (-3.40, 1.72, 0.76), target_height=0.52, rot_deg=(0, 0, -55), max_tris=3000)

    # Scissor Boom Mic + Shock Mount + Circular Pop Filter + Condenser Mic (front-right corner, clear of screens)
    create_tube_polyline("BoomMic_Arm", col, [Vector((-2.82, 1.72, 0.76)), Vector((-2.90, 1.66, 0.99)), Vector((-3.02, 1.56, 0.93))], 0.010, mats["MetalDark"])
    create_cylinder("BoomMic_Body", col, (-3.02, 1.56, 0.87), 0.024, 0.09, mats["VRGear_Dark"], segs=14, rot_deg=(0, 14, 0))
    create_cylinder("BoomMic_Grille", col, (-3.01, 1.56, 0.93), 0.025, 0.045, mats["MetalDark"], segs=14, rot_deg=(0, 14, 0))
    create_cylinder("BoomMic_PopFilter", col, (-2.95, 1.53, 0.92), 0.055, 0.006, mats["VRGear_Dark"], segs=18, rot_deg=(0, 90, -25))

    # Detailed VR Headset (HMD) on Walnut Display Stand + Coiled Link Cable
    hx, hy = -2.93, 0.72
    create_cylinder("VR_Stand_Base", col, (hx, hy, 0.772), 0.082, 0.022, mats["WoodDark"], segs=18)
    create_cylinder("VR_Stand_Stem", col, (hx, hy, 0.90), 0.015, 0.24, mats["MetalDark"], segs=12)
    create_cylinder("VR_Stand_Cradle", col, (hx, hy, 1.02), 0.065, 0.025, mats["WoodDark"], segs=14, rot_deg=(90, 0, -20))
    create_sculpted_cushion("VR_HMD_Visor", col, (hx + 0.045, hy, 1.035), (0.095, 0.175, 0.092), mats["VRGear_Dark"], rot_deg=(0, 0, -20), pinch=0.0)
    create_box("VR_HMD_Faceplate", col, (hx + 0.088, hy - 0.015, 1.035), (0.014, 0.145, 0.068), mats["MetalDark"], rot_deg=(0, 0, -20), bevel=0.005)
    create_cylinder("VR_HMD_CamL", col, (hx + 0.092, hy - 0.055, 1.035), 0.012, 0.010, mats["GlassClear"], segs=12, rot_deg=(0, 90, -20))
    create_cylinder("VR_HMD_CamR", col, (hx + 0.092, hy + 0.025, 1.035), 0.012, 0.010, mats["GlassClear"], segs=12, rot_deg=(0, 90, -20))
    create_tube_polyline("VR_HMD_HaloStrap", col, [Vector((hx + 0.02, hy - 0.08, 1.04)), Vector((hx - 0.07, hy - 0.07, 1.05)), Vector((hx - 0.11, hy, 1.02)), Vector((hx - 0.06, hy + 0.07, 1.05)), Vector((hx + 0.02, hy + 0.08, 1.04))], 0.018, mats["CushionB"])
    create_tube_polyline("VR_Link_Cable", col, [Vector((hx + 0.01, hy + 0.08, 1.01)), Vector((hx - 0.08, hy + 0.10, 0.80)), Vector((hx - 0.16, hy + 0.18, 0.77)), Vector((-3.25, 0.92, 0.77))], 0.005, mats["VRGear_Dark"])

    # 2 Detailed Ergonomic VR Controllers on Magnetic Dock
    create_box("VR_Ctrl_Dock", col, (-3.13, 0.74, 0.775), (0.12, 0.22, 0.028), mats["MetalDark"], bevel=0.006)
    for cy_off, tag in [(-0.055, "L"), (0.055, "R")]:
        create_cylinder(f"VR_Ctrl_Grip_{tag}", col, (-3.13, 0.74 + cy_off, 0.84), 0.021, 0.12, mats["VRGear_Dark"], segs=14, rot_deg=(0, 14, 0))
        create_cylinder(f"VR_Ctrl_Head_{tag}", col, (-3.10, 0.74 + cy_off, 0.90), 0.036, 0.024, mats["VRGear_Dark"], segs=16, rot_deg=(12, 0, 0))
        create_sphere(f"VR_Ctrl_LED_{tag}", col, (-3.08, 0.74 + cy_off, 0.915), (0.005, 0.005, 0.005), mats["VRGear_LED"], subdiv=1)

    # 3 Hexagonal FBT Tracker Pucks with Straps on Walnut Tray + Wall Mounting Brackets
    create_box("FBT_Charging_Tray", col, (-3.44, 0.45, 0.825), (0.17, 0.36, 0.022), mats["WoodDark"], bevel=0.005)
    for by in (0.34, 0.56):
        create_box(f"FBT_Tray_Bracket_{by:.2f}", col, (-3.50, by, 0.785), (0.11, 0.018, 0.065), mats["MetalDark"])
    for idx, ty in enumerate((0.33, 0.45, 0.57)):
        create_cylinder(f"FBT_Puck_{idx+1}", col, (-3.44, ty, 0.856), 0.038, 0.028, mats["VRGear_Dark"], segs=6, smooth=False)
        create_box(f"FBT_Strap_{idx+1}", col, (-3.44, ty, 0.838), (0.11, 0.042, 0.008), mats["CushionB"], bevel=0.002)
        create_sphere(f"FBT_Puck_LED_{idx+1}", col, (-3.41, ty, 0.868), (0.006, 0.006, 0.006), mats["VRGear_LED"], subdiv=1)

    # 2 Corner SteamVR Base Stations 2.0
    for tag, pos, rot in [
        ("BaseStation_NW", (-3.48, 2.66, 3.25), (30, 0, -135)),
        ("BaseStation_SE", (3.26, -2.66, 3.25), (30, 0, 45)),
    ]:
        create_box(tag, col, pos, (0.095, 0.085, 0.090), mats["VRGear_Dark"], rot_deg=rot, bevel=0.015)
        led_pos = (pos[0] + (0.032 if pos[0] < 0 else -0.032), pos[1] + (-0.032 if pos[1] > 0 else 0.032), pos[2] - 0.015)
        create_sphere(f"{tag}_LED", col, led_pos, (0.007, 0.007, 0.007), mats["VRGear_LED"], subdiv=1)


# =====================================================================
# 5. JEJU VERANDA TERRACE, BOTANICAL TANGERINE TREE & PICKUPS
# =====================================================================
def build_terrace_and_props(col, mats, table_top_z: float):
    # Weathered Wooden Veranda Deck (툇마루)
    create_box("Veranda_WoodDeck", col, (0.95, 3.94, -0.02), (5.20, 2.24, 0.12), mats["WoodDeck"], uv_scale=0.35)
    create_box("Veranda_DeckStep_Trim", col, (0.95, 5.05, -0.02), (5.24, 0.085, 0.135), mats["WoodDark"], bevel=0.008)

    # Veranda Bench + 2 Sculpted Cushions
    create_box("Veranda_Bench_Top", col, (2.05, 3.35, 0.42), (1.36, 0.44, 0.05), mats["WoodDeck"], bevel=0.009)
    for bx in (1.50, 2.60):
        create_box(f"Veranda_Bench_Leg_{bx:.1f}", col, (bx, 3.35, 0.22), (0.075, 0.38, 0.38), mats["WoodDark"], bevel=0.005)
    create_sculpted_cushion("Veranda_Bench_CushionA", col, (1.75, 3.35, 0.475), (0.44, 0.38, 0.065), mats["CushionB"])
    create_sculpted_cushion("Veranda_Bench_CushionB", col, (2.32, 3.35, 0.475), (0.44, 0.38, 0.065), mats["CushionCream"])

    # Ribbed Korean Hanging Eaves Paper Lantern + Tassel
    lx, ly = 2.75, 4.58
    create_cylinder("Eaves_Lantern_Cord", col, (lx, ly, 2.26), 0.006, 0.30, mats["MetalDark"], segs=8)
    create_cylinder("Eaves_Lantern_Body", col, (lx, ly, 1.98), 0.115, 0.28, mats["HanjiGlow"], segs=18)
    for rz in (1.89, 1.94, 1.99, 2.04, 2.09):
        create_cylinder(f"Eaves_Lantern_Rib_{rz:.2f}", col, (lx, ly, rz), 0.119, 0.007, mats["WoodDark"], segs=18)
    create_cylinder("Eaves_Lantern_CapT", col, (lx, ly, 2.13), 0.088, 0.032, mats["WoodDark"], segs=16)
    create_cylinder("Eaves_Lantern_CapB", col, (lx, ly, 1.83), 0.088, 0.032, mats["WoodDark"], segs=16)
    create_cylinder("Eaves_Lantern_Tassel", col, (lx, ly, 1.74), 0.015, 0.14, mats["CushionA"], segs=8, radius2=0.004)

    # Potted Jeju Tangerine Tree (귤나무): upright tapered pot + branches + 145 angled leaves + 18 tangerines!
    tx, ty = -1.05, 4.32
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

    for row_idx, row_z in enumerate((0.14, 0.36, 0.58, 0.78)):
        n_stones = 24
        offset_x = 0.11 if row_idx % 2 == 1 else 0.0
        for i in range(n_stones):
            sx = -1.62 + offset_x + i * (5.16 / (n_stones - 1)) + rng.uniform(-0.04, 0.04)
            sy = 5.18 + rng.uniform(-0.04, 0.04)
            sz = row_z + rng.uniform(-0.025, 0.025)
            sc = (rng.uniform(0.15, 0.22), rng.uniform(0.13, 0.19), rng.uniform(0.11, 0.15))
            make_basalt_boulder((sx, sy, sz), sc, 1000 + stone_idx)
    for side_x in (-1.70, 3.55):
        for row_idx, row_z in enumerate((0.14, 0.36, 0.58, 0.78)):
            offset_y = 0.11 if row_idx % 2 == 1 else 0.0
            for i in range(11):
                sy = 2.98 + offset_y + i * 0.205 + rng.uniform(-0.03, 0.03)
                sc = (rng.uniform(0.13, 0.18), rng.uniform(0.15, 0.21), rng.uniform(0.11, 0.14))
                make_basalt_boulder((side_x, sy, row_z), sc, 2000 + stone_idx)

    # Raised Jeju Basalt Stone Curb & Volcanic Soil Planter Trough along outer veranda edge
    create_box("Terrace_Planter_Curb", col, (0.95, 4.92, 0.10), (4.84, 0.30, 0.14), mats["WoodDark"], bevel=0.008)
    create_box("Terrace_Planter_Soil", col, (0.95, 4.92, 0.135), (4.76, 0.24, 0.08), mats["JejuBasalt"], uv_scale=0.6)

    # CC0 Botanical Ferns rooted in volcanic soil planter border + Accent Boulders
    for idx, (fx, fh, fyaw) in enumerate([
        (-1.15, 0.36, 25), (0.35, 0.32, -18),
        (1.85, 0.35, 65), (2.88, 0.38, -45),
    ]):
        import_cc0_prop("fern_02", col, f"CC0_PorchFern_{idx}", (fx, 4.95, 0.15), target_height=fh, rot_deg=(0, 0, fyaw), max_tris=1800, is_foliage=True, reuse_mesh=True)
    import_cc0_prop("boulder_01", col, "CC0_GardenBoulder_A", (-1.55, 5.45, -0.22), target_height=0.55, rot_deg=(0, 0, 30), max_tris=1800, tint_override=(0.24, 0.26, 0.29, 1.0))
    import_cc0_prop("boulder_01", col, "CC0_GardenBoulder_B", (3.25, 5.42, -0.22), target_height=0.48, rot_deg=(0, 0, 140), max_tris=1800, tint_override=(0.24, 0.26, 0.29, 1.0))

    # Pickupable Hero Props (exact names preserved for JejuPickupRespawn & VRCPickup!)
    # Sculpted Tea Pot + 2 Mugs on LowTable_Top
    create_cylinder("Prop_Teapot", col, (0.48, 0.02, table_top_z + 0.065), 0.068, 0.11, mats["CeramicWhite"], segs=18)
    create_cylinder("Prop_TeaMug_A", col, (0.32, -0.08, table_top_z + 0.045), 0.038, 0.085, mats["CeramicWhite"], segs=16)
    create_cylinder("Prop_TeaMug_B", col, (0.62, -0.06, table_top_z + 0.045), 0.038, 0.085, mats["Terracotta"], segs=16)

    bowl = import_cc0_prop("wooden_bowl_01", col, "Prop_Tangerine_Bowl", (0.50, 0.28, table_top_z), target_width=0.23, max_tris=1800)
    if bowl is None:
        create_cylinder("Prop_Tangerine_Bowl", col, (0.50, 0.28, table_top_z + 0.032), 0.11, 0.065, mats["WoodDark"], segs=16)
    for tidx, tpos in enumerate([
        (0.47, 0.27, table_top_z + 0.055),
        (0.53, 0.30, table_top_z + 0.055),
        (0.50, 0.24, table_top_z + 0.082),
    ]):
        create_sphere(f"Prop_Tangerine_{tidx+1}", col, tpos, (0.032, 0.032, 0.027), mats["TangerineOrange"], subdiv=2)

    lantern = import_cc0_prop("wooden_lantern_01", col, "Prop_HandLantern", (1.15, 4.62, 0.04), target_height=0.30, rot_deg=(0, 0, -25), max_tris=2200)
    if lantern is None:
        create_cylinder("Prop_HandLantern", col, (1.15, 4.62, 0.15), 0.075, 0.20, mats["HanjiGlow"], segs=12)

    create_sculpted_cushion("Prop_ThrowPillow", col, (-2.85, -0.35, 0.11), (0.34, 0.34, 0.10), mats["CushionA"], rot_deg=(0, 0, 22))


# =====================================================================
# 6. JEJU HILLSIDE VILLAGE & OREUM VISTA
# =====================================================================
def build_jeju_vista(col, mats):
    bm = bmesh.new()
    nx, ny = 28, 24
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

    def hill_z(px: float, py: float) -> float:
        st = max(0.0, (py - 5.2) / (y_max - 5.2))
        return -0.25 - 14.5 * (st ** 0.88) + 0.85 * math.sin(px * 0.08 + st * 2.5)

    create_box("Jeju_Sea_Far", col, (0.0, 125.0, -17.5), (260.0, 110.0, 0.5), mats["SeaFar"], uv_scale=0.02)

    # Smoothly Sculpted Volcanic Jeju Oreum Cones with subtle crater dip & organic ridge silhouette
    for idx, (oname, opos, osc) in enumerate([
        ("Oreum_Center", (4.0, 108.0, -14.0), (54.0, 26.0, 26.5)),
        ("Oreum_Left", (-52.0, 118.0, -15.0), (48.0, 24.0, 22.0)),
        ("Oreum_Right", (56.0, 114.0, -15.0), (45.0, 22.0, 19.5)),
    ]):
        o_obj = create_sphere(oname, col, opos, (1.0, 1.0, 1.0), mats["OreumFar"], subdiv=4, smooth=True)
        for v in o_obj.data.vertices:
            r2 = v.co.x * v.co.x + v.co.y * v.co.y
            crater = 0.24 * math.exp(-r2 * 18.0) if v.co.z > 0.35 else 0.0
            ridge = 0.08 * math.sin(v.co.x * 5.0 + idx) * math.cos(v.co.y * 4.5 - idx)
            v.co = Vector((v.co.x * osc[0] * (1.0 + ridge), v.co.y * osc[1] * (1.0 + ridge), max(0.0, v.co.z - crater) * osc[2]))
        o_obj.data.update()

    # 24 Detailed Jeju Village Houses with plaster gables & tiled pitched roofs
    rng = random.Random(909)
    roof_mats = [mats["RoofTile_Blue"], mats["RoofTile_Orange"], mats["RoofTile_Green"], mats["RoofTile_Dark"]]
    house_positions = [
        (-12.0, 14.0), (-4.0, 16.5), (5.5, 15.0), (14.0, 17.5),
        (-22.0, 22.0), (-10.5, 25.0), (1.0, 26.0), (11.5, 24.5), (23.0, 26.0),
        (-28.0, 35.0), (-15.0, 37.0), (-3.5, 36.0), (8.0, 38.0), (19.5, 35.0), (31.0, 38.0),
        (-20.0, 50.0), (-7.0, 52.0), (6.0, 50.0), (18.0, 53.0),
        (-14.0, 66.0), (2.0, 68.0), (16.0, 65.0), (-26.0, 60.0), (26.0, 58.0),
    ]
    for idx, (hx, hy) in enumerate(house_positions):
        hz = hill_z(hx, hy)
        w, d, h = rng.uniform(4.2, 5.8), rng.uniform(3.4, 4.6), rng.uniform(2.4, 3.1)
        yaw = rng.uniform(-22.0, 22.0)
        rmat = roof_mats[idx % len(roof_mats)]
        create_box(f"VillageHouse_Body_{idx:02d}", col, (hx, hy, hz + h * 0.5), (w, d, h), mats["PlasterWall"], rot_deg=(0, 0, yaw))
        create_wedge_prism(f"VillageHouse_Roof_{idx:02d}", col, (hx, hy, hz + h), w + 0.65, d + 0.65, 1.4, rmat, rot_deg=(0, 0, yaw), gable_mat=mats["PlasterWall"])
        create_box(f"VillageHouse_WinFrame_{idx:02d}", col, (hx, hy - d * 0.48, hz + h * 0.55), (w * 0.52, 0.16, 0.68), mats["WoodDark"], rot_deg=(0, 0, yaw))
        create_box(f"VillageHouse_Win_{idx:02d}", col, (hx, hy - d * 0.50, hz + h * 0.55), (w * 0.45, 0.12, 0.58), mats["VillageWindows"], rot_deg=(0, 0, yaw))

    # 12 Instanced Botanical CC0 Trees scattered cleanly across Jeju hillside!
    for tidx in range(12):
        tx_pos = rng.uniform(-34.0, 34.0)
        ty_pos = rng.uniform(10.0, 56.0)
        tz_pos = hill_z(tx_pos, ty_pos)
        th = rng.uniform(3.2, 5.2)
        t_obj = import_cc0_prop("tree_small_02", col, f"CC0_VillageTree_{tidx:02d}", (tx_pos, ty_pos, tz_pos), target_height=th, rot_deg=(0, 0, rng.uniform(0, 360)), max_tris=3500, is_foliage=True, do_outline=False, reuse_mesh=True)
        if t_obj is None:
            create_sphere(f"VillageTree_{tidx:02d}", col, (tx_pos, ty_pos, tz_pos + th * 0.4), (1.6, 1.6, 1.4), mats["FoliageGreen"], subdiv=1)

    # Utility Poles + Draped Catenary Power Lines!
    pole_coords = [(-16.0, 18.0), (-6.0, 21.5), (4.5, 22.5), (15.5, 21.0), (25.0, 23.0)]
    pole_tops = []
    for pidx, (px, py) in enumerate(pole_coords):
        pz = hill_z(px, py)
        create_cylinder(f"UtilityPole_{pidx:02d}", col, (px, py, pz + 3.2), 0.10, 6.4, mats["MetalDark"], segs=10)
        create_box(f"UtilityPole_Arm_{pidx:02d}", col, (px, py, pz + 5.8), (1.4, 0.08, 0.08), mats["MetalDark"])
        pole_tops.append(Vector((px, py, pz + 5.8)))
    for i in range(len(pole_tops) - 1):
        p0, p1 = pole_tops[i], pole_tops[i + 1]
        for wire_off in (-0.45, 0.45):
            pts = []
            for k in range(7):
                t = k / 6.0
                pt = p0.lerp(p1, t) + Vector((0, wire_off, -0.55 * math.sin(math.pi * t)))
                pts.append(pt)
            create_tube_polyline(f"PowerWire_{i}_{wire_off:.1f}", col, pts, 0.015, mats["MetalDark"], segs=5)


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
        ("Preview_Lamp_Hanji", (1.38, 0.96, 0.65), 140.0),
        ("Preview_Lamp_CeilingFill", (0.20, 0.45, 3.10), 175.0),
        ("Preview_Lamp_DeskFill", (-2.60, 1.35, 1.65), 100.0),
        ("Preview_Lamp_Loft", (1.65, 1.25, 2.95), 95.0),
        ("Preview_Lamp_Veranda", (2.75, 4.58, 1.90), 115.0),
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
        co.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
        link_to_collection(co, col_cam)
        scene.camera = co
        scene.render.filepath = os.path.join(ARTIFACT_DIR, out_file)
        bpy.ops.render.render(write_still=True)
        print(f"[Render] Saved {out_file}")

    render_cam("Cam_01_Hero", (-2.45, -2.05, 1.48), (0.65, 2.90, 1.35), "blender_01_interior_hero.png", lens=21.0)
    render_cam("Cam_02_VRDesk", (-1.15, -0.85, 1.45), (-3.25, 0.95, 1.05), "blender_02_vr_desk_detail.png", lens=24.0)
    render_cam("Cam_03_Terrace", (3.08, 3.18, 1.62), (-1.20, 5.40, 0.92), "blender_03_terrace_view.png", lens=20.0)

    cutaway_hide = [
        o for o in bpy.data.objects
        if o.name.startswith(("Roof_", "Ceiling_Wood_", "Rafter_", "Veranda_Eaves", "Veranda_Tile", "Wall_Front", "Wall_Gable_Front", "Wall_Left", "ProjectorScreen_"))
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
    tea_tbl = bpy.data.objects.get("LowTable_Top")
    table_top_z = 0.385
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
