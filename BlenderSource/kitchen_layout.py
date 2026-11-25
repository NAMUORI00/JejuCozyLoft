"""Finish the assembled Blender house and export the additional kitchen shell for Unity."""
import os
import bpy
from mathutils import Vector


def fit_kitchen(builder):
    col = builder.get_or_create_collection("col_KitchenWing")
    if len(col.objects):
        raise RuntimeError("Kitchen wing already exists in this Blender scene")

    def box(name, limits, material, bevel=0.002, uv_scale=0.65):
        x0, x1, y0, y1, z0, z1 = limits
        size = (x1 - x0, y1 - y0, z1 - z0)
        center = ((x0+x1)/2, (y0+y1)/2, (z0+z1)/2)
        return builder.create_box(name, col, center, size,
                                  bpy.data.materials["Mat_" + material], bevel=bevel, uv_scale=uv_scale)

    # Original west wall is split around a level, 1.55 m wide cased opening.
    box("Wing_Junction_South", (-4.83,-4.69,-2.87,-0.72,0,3.85), "PlasterWall")
    box("Wing_Junction_North", (-4.83,-4.69,0.91,2.87,0,3.85), "PlasterWall")
    box("Wing_Junction_Header", (-4.83,-4.69,-0.72,0.91,2.39,3.85), "PlasterWall")
    for label,lo,hi in (("South",-0.72,-0.68),("North",0.87,0.91)):
        box("Wing_Jamb_"+label,(-4.855,-4.665,lo,hi,0,2.39),"WalnutVeneer",0.003)
    box("Wing_Jamb_Head",(-4.855,-4.665,-0.68,0.87,2.35,2.39),"WalnutVeneer",0.003)
    box("Wing_Threshold",(-4.84,-4.67,-0.68,0.87,-0.012,0.003),"TerrazzoStone")
    box("Wing_BaseHall_S",(-4.695,-4.665,-1.38,-0.72,0,0.09),"WoodDark")
    box("Wing_BaseHall_N",(-4.695,-4.665,0.91,2.78,0,0.09),"WoodDark")
    # West kitchen counter, central island, high north window toward the terrace.
    box("Wing_Floor",(-8.44,-4.76,-1.48,2.65,-0.15,0),"WoodFloor",0,0.35)
    box("Wing_Wall_W",(-8.50,-8.36,-1.54,2.71,-0.12,3.55),"PlasterWall")
    box("Wing_Wall_S",(-8.36,-4.79,-1.55,-1.41,-0.12,3.55),"PlasterWall")
    for label,extent in (
        ("Left",(-8.36,-7.96,2.57,2.71,-0.12,3.55)),
        ("Right",(-5.80,-4.79,2.57,2.71,-0.12,3.55)),
        ("Sill",(-7.96,-5.80,2.57,2.71,-0.12,1.17)),
        ("Lintel",(-7.96,-5.80,2.57,2.71,2.16,3.55))):
        box("Wing_Wall_N_"+label,extent,"PlasterWall")
    box("Wing_WindowGlass",(-7.96,-5.80,2.625,2.635,1.17,2.16),"GlassClear")
    for i,x in enumerate((-7.96,-6.88,-5.80)):
        box("Wing_WindowStile_"+str(i),(x-0.018,x+0.018,2.57,2.67,1.16,2.17),"WalnutVeneer")
    for i,z in enumerate((1.17,2.16)):
        box("Wing_WindowRail_"+str(i),(-7.98,-5.78,2.55,2.68,z-.02,z+.02),"WalnutVeneer")
    box("Wing_Ceiling",(-8.49,-4.72,-1.54,2.70,3.48,3.56),"PlasterWall")
    box("Wing_Roof",(-8.62,-4.70,-1.65,2.82,3.56,3.64),"RoofTile_Dark",0.005)
    box("Wing_BaseSouth",(-8.35,-4.82,-1.413,-1.39,0,0.085),"WoodDark")
    box("Wing_BaseNorth",(-8.35,-4.82,2.55,2.573,0,0.085),"WoodDark")
    for y in (-1.10,2.20):
        box("Wing_HeaderTrim_"+str(y),(-8.35,-4.82,y,y+0.065,3.41,3.48),"WoodDark")

    # Fixed sidelight extends the glazed entry screen into the widened foyer.
    box("Wing_Entry_Sidelight",(-3.07,-2.18,-1.435,-1.404,.45,2.07),"GlassClear")
    box("Wing_Entry_Wainscot",(-3.07,-2.18,-1.455,-1.40,0,.45),"WalnutVeneer")
    for label,height in (("Head",2.07),("Rail",.445)):
        box("Wing_Entry_"+label,(-3.08,-2.15,-1.458,-1.395,height,height+.045),"WalnutVeneer")
    box("Wing_Entry_Post",(-2.21,-2.15,-1.46,-1.395,0,2.115),"WalnutVeneer")
    # A flush stone band marks the wet zone without a raised shower kerb.
    box("Wing_Bath_WetStrip",(5.75,5.83,-3.075,-.48,-.012,-.008),"TerrazzoStone")
    from courtyard_layout import build_courtyard
    build_courtyard(builder,col)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in col.objects:
        obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(builder.MODEL_DIR,"KitchenWing.fbx"),
        use_selection=True, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True,
        axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE", path_mode="AUTO", embed_textures=False)

    # Six base FBX modules retain their reusable local arrangement. Apply the same offsets
    # as JejuResidentialLayout only to the assembled .blend and its cutaway views.
    for obj in list(bpy.context.scene.objects):
        n = obj.name
        def span(axis, width_delta, center_delta):
            width=obj.dimensions[axis]
            obj.scale[axis] *= (width+width_delta)/width
            obj.location[axis] += center_delta
        if n in ("Floor_1F_EntryBridge","Floor_Entryway_Tile","Entry_Step_Trim_N"):
            span(0,.86,.43)
        elif n == "Floor_1F_Main":
            span(0,-.86,.43)
        elif n.startswith(("Entry_Partition_","RosterPanel_")) or n=="Entry_Step_Trim":
            obj.location.x += .86
        elif n in ("Bath_Floor_Tile","Bath_Ceiling","Bath_Wall_North","Bath_Wall_South"):
            span(0,.90,.45)
        elif n.startswith(("Bath_Wall_East","Bath_Clerestory","Bath_Shower_","Bath_Tub_","CC0_Bath_")) or n in ("Bath_Water_Surface","Bath_VentFan"):
            obj.location.x += .90
        elif n.startswith(("Bath_Toilet_","Bath_Towel")):
            obj.location.x += .55
        elif n.startswith(("Bath_Vanity_","Bath_Mirror_")) or n=="Bath_CeilingLight":
            obj.location.x += .40
        elif n in ("Bath_Door_JambN","Bath_Door_Handle","Bath_Door_FrostStrip","Bath_Switch_Plate"):
            obj.location.y += .18
        elif n in ("Wall_Right_OverBathDoor","Bath_Door_Header","Bath_Door_Panel","Bath_Threshold"):
            span(1,.18,.09)
        elif n in ("Wall_Right_North","Baseboard_Right_North"):
            span(1,-.18,.09)
        elif n in ("Wall_Left","Baseboard_Left_Main","Roof_Bath_Annex"):
            obj.hide_render=True
            obj.hide_set(True)
        elif n.startswith(("Kitchen_Island_","Prop_Tea","Prop_Tangerine")):
            obj.location += Vector((-3.65, 0.60, 0))
            if n.startswith("Kitchen_Island_Cord_"):
                obj.scale.z *= 1.50/2.15
                obj.location.z -= 0.325
        elif n.startswith(("Kitchen_","CC0_Kitchen_", "WashTower_", "Home_KitchenOut")):
            obj.location += Vector((-3.67,0.62,0))
    bpy.context.view_layer.update()

