"""Middle-distance orchards and two homes that sit outside the playable low stone wall."""
import math,os,bpy,bmesh
from mathutils import Vector,Matrix
def fit_outlook(builder):
    col=builder.get_or_create_collection("col_InlandBackdrop")
    def copy(obj,name,matrix):
        clone=obj.copy();clone.name=name;col.objects.link(clone)
        clone.matrix_world=matrix@obj.matrix_world
        return clone
    def place(x,z,h=0):return Matrix.Translation(Vector((-x,-z,h)))
    def subset_tree():
        old=bpy.data.objects["Jeju_DeciduousTree_Leaves"]
        mesh=old.data.copy();bm=bmesh.new();bm.from_mesh(mesh)
        bmesh.ops.delete(bm,geom=[v for v in bm.verts if (v.co.x+.9)**2+(v.co.y+6.2)**2>4.1**2 or v.co.y>-2.0],context='VERTS')
        bm.to_mesh(mesh);bm.free();return mesh
    leaves=subset_tree()
    trunk=bpy.data.objects["JejuGardenTree_05"]
    for i,(x,z,h,k) in enumerate([(-1.45,17.,-.22,.62),(-2.95,18.3,-.22,.67),(-4.82,20.,-.22,.68),(7.7,23.3,-.22,.59),(10.1,25.1,-.05,.74),(13.,29.,.0,.78),(1.45,27.,-.18,.52),(-3.6,33.1,.15,.66),(-8.,34.,.22,.82),(-13.,32.,.21,.88),(17.1,27.4,.02,.87)]):
        rot=Matrix.Rotation(math.radians(i*47),4,"Z")
        scale=Matrix.Scale(k,4)
        m=place(x,z,h)@rot@scale@place(-.9,-6.2,.36)
        crown=bpy.data.objects.new("Inland_OrchardCrown_"+str(i),leaves);col.objects.link(crown);crown.matrix_world=m
        # Source trunk was already moved to open the sightline, so use its shape and rotation around its own base.
        tr=trunk.copy();tr.name="Inland_OrchardTrunk_"+str(i);col.objects.link(tr)
        tr.matrix_world=place(x,z,h)@rot@scale@Matrix.Translation(-trunk.location)@trunk.matrix_world
    # Retain the facade and roof construction of the original nearby homes with different setbacks and rotation.
    groups=list(bpy.data.objects)
    for source,cx,cz,newx,newz,rot,k in (("CourtyardHouse",-6.9,14.65,-10.5,29.3,24,.81),("GardenHouse",9.6,17.15,14.2,38.4,-29,.83)):
        m=place(newx,newz,.08)@Matrix.Rotation(math.radians(rot),4,'Z')@Matrix.Scale(k,4)@place(-cx,-cz)
        for o in groups:
            if o.name.startswith("Inland_"+source+"_"):copy(o,"Inland_Far_"+o.name[7:],m)
    def block(n,x,z,y,w,d,h,key,bevel=.01):
        return builder.create_box(n,col,(-x,-z,y),(w,d,h),bpy.data.materials["Mat_"+key],bevel=bevel,uv_scale=.45)
    # Low garden boundaries, gateposts and a second lane receding toward the mountain through the orchard.
    block("Inland_OrchardWallLeft",-4.0,21.1,.095,9.4,.29,.64,"JejuBasalt",.05)
    block("Inland_OrchardWallRight",11.8,23.7,.12,7.3,.28,.72,"JejuBasalt",.04)
    block("Inland_InnerLane",4.4,17.3,-.177,2.55,12.9,.074,"ConcreteTTP")
    for j in range(3):
        block("Inland_Gutter",.84+j*.66,11.04,-.13,.56,.14,.036,"MetalDark")
    # Shared draw meshes for repeated crowns avoid multiplying geometry in the Unity FBX.
    bpy.ops.object.select_all(action="DESELECT")
    for obj in col.objects:obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(builder.MODEL_DIR,"InlandBackdrop.fbx"),use_selection=True,
        apply_scale_options="FBX_SCALE_ALL",bake_space_transform=True,axis_forward="-Z",axis_up="Y",
        mesh_smooth_type="FACE",path_mode="AUTO",embed_textures=False)

