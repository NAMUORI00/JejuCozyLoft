"""Street-level details, tree clearances and a three-rail Jeju entrance gate."""
import math
import bpy,bmesh
from mathutils import Vector

def finish_frontage(builder,col,block,mat,unite):
    def cyl(name,x,z,y,r,h,key,axis="up",segs=12):
        rot=(0,90,0) if axis=="across" else (90,0,0) if axis=="along" else (0,0,0)
        return builder.create_cylinder(name,col,(-x,-z,y),r,h,mat(key),segs=segs,rot_deg=rot)
    # Modern residence with traditional basalt posts and three removable timber rails in the closed position.
    for old in list(col.objects):
        if old.name.startswith(("Court_GatePier","Court_PierCap","Court_GateFrame","Court_GateSlats","Court_GateLatch")):
            bpy.data.objects.remove(old,do_unlink=True)
    for x in (2.04,3.53):
        post=block("Court_GatePier",x,7.10,.345,.29,.38,.97,"JejuBasalt",.037)
        for row,y in enumerate((.065,.325,.590)):
            radius=.056 if row==0 else .053
            cut=cyl("RailSocket",x,7.10,y,radius+.015,.48,"MetalDark","across",20)
            mod=post.modifiers.new("Timber socket","BOOLEAN");mod.operation="DIFFERENCE";mod.solver="EXACT";mod.object=cut
            with bpy.context.temp_override(object=post,active_object=post):bpy.ops.object.modifier_apply(modifier=mod.name)
            bpy.data.objects.remove(cut,do_unlink=True)
    for i,y in enumerate((.065,.325,.590)):
        cyl("Court_Jeongnang_Rail_"+str(i),2.785,7.10,y,.055-i*.002,1.81,"WoodDark","across",18)
    block("Court_Mailbox",3.84,7.04,.62,.42,.24,.35,"MetalDark",.022)
    block("Court_MailSlot",3.84,6.90,.70,.31,.04,.033,"StainlessSteel",.004)
    block("Court_Doorbell",3.49,6.89,.65,.089,.04,.20,"MetalDark",.006)
    cyl("Court_BellSwitch",3.49,6.858,.60,.017,.014,"StainlessSteel","along",14)
    # Relocate both entire crowns with their source trunks. Each authored leaf card has nine connected vertices.
    old=bpy.data.objects["Jeju_DeciduousTree_Leaves"]
    leaves=old.copy();leaves.data=old.data.copy();leaves.name="Inland_RelocatedCanopies";col.objects.link(leaves)
    vv=leaves.data.vertices
    assert len(vv)%9==0
    moves=[(-6.5,-4.8,-4.25,-.40),(-.9,-6.2,3.65,-.25)]
    for first in range(0,len(vv),9):
        group=[vv[first+i] for i in range(9)]
        center=sum((v.co for v in group),Vector())/9
        dist,dx,dy=min(((center.x-x)**2+(center.y-y)**2,dx,dy) for x,y,dx,dy in moves)
        if dist<4.25**2 and center.y< -2.15:
            for v in group:v.co+=Vector((dx,dy,0))
    leaves.data.update();old.hide_render=True;old.hide_set(True)
    for j,(_,_,dx,dy) in enumerate(moves):
        bpy.data.objects["JejuGardenTree_"+str(j+4).zfill(2)].location+=Vector((dx,dy,0))
    # Existing CC0 pine and evergreen shrub mesh copies frame the side gardens.
    def foliage(source,name,x,z,scale,yaw):
        tree=bpy.data.objects[source].copy()
        tree.name=name;col.objects.link(tree);tree.location=Vector((-x,-z,-.24))
        tree.scale*=scale;tree.rotation_euler.z+=math.radians(yaw)
    foliage("JejuGardenTree_06","Inland_CoastalPine",-7.8,10.1,.74,22)
    foliage("JejuGardenTree_06","Inland_GardenPine",12.1,13.9,.91,62)
    for i,(x,z,s) in enumerate(((-2.0,12.6,.68),(-3.2,12.8,.82),(6.9,14.2,.79),(7.8,14.6,.64),(-.60,5.52,.56))):
        foliage("CC0_GardenShrub_06","Inland_Evergreen_"+str(i),x,z,s,i*51)
    # Duplicate a complete parked compact car using its existing body and the detail islands batched in Vista_Kit meshes.
    body=bpy.data.objects["JejuCar_ChevySpark_Blue_Body"]
    car=body.copy();col.objects.link(car);car.name="Inland_ParkedCompact"
    bounds=[body.matrix_world@Vector(c) for c in body.bound_box]
    lo=Vector(tuple(min(v[k] for v in bounds) for k in range(3)));hi=Vector(tuple(max(v[k] for v in bounds) for k in range(3)))
    offset=Vector((4.75,-11.98,-.205))-Vector(((lo.x+hi.x)/2,(lo.y+hi.y)/2,lo.z));car.location+=offset
    for source in list(bpy.context.scene.objects):
        if not source.name.startswith("Vista_Kit_"):continue
        low=lo-Vector((.26,.26,.18));high=hi+Vector((.26,.26,.13))
        bm=bmesh.new();bm.from_mesh(source.data)
        remove=[v for v in bm.verts if any(v.co[i]<low[i] or v.co[i]>high[i] for i in range(3))]
        bmesh.ops.delete(bm,geom=remove,context='VERTS')
        if not bm.faces:bm.free();continue
        mesh=bpy.data.meshes.new("CompactDetail");bm.to_mesh(mesh);bm.free()
        obj=bpy.data.objects.new("Inland_Compact_"+source.name[10:],mesh);col.objects.link(obj)
        mesh.materials.append(source.data.materials[0]);obj.location=offset
    # Street drainage, service lines, an outdoor condenser, and garden beds sit outside the gate.
    cyl("Inland_Manhole",1.05,9.57,-.164,.32,.038,"MetalDark",segs=24)
    grate=[]
    for x in (-1.45,3.85):
        grate.append(block("Grate",x,7.45,-.149,.42,.23,.024,"MetalDark",.006))
        for j in range(5):grate.append(block("Slot",x-.14+j*.068,7.45,-.133,.018,.19,.009,"StainlessSteel",.002))
    bymat={}
    for o in grate:bymat.setdefault(o.data.materials[0].name,[]).append(o)
    for k,v in bymat.items():unite(v,"Inland_Drain_"+k)
    cyl("Inland_UtilityPole",-2.95,11.5,2.76,.13,6.05,"ConcreteTTP")
    for j in range(2):
        cyl("Inland_PoleBand",-2.95,11.5,1.05+j*.20,.136,.047,"MetalDark")
    for x in (-3.15,-2.75):cyl("Inland_Insulator",x,11.5,5.64,.06,.17,"PlasterWall",segs=10)
    for j in range(2):
        path=[Vector((-x,-(11.5+(x+3)*.13),5.57+.18*j-.49*(1-((x-6)/9)**2))) for x in (-3,0,3,6,9,12,15)]
        c=bpy.data.curves.new("ServiceCable","CURVE");c.dimensions="3D";c.bevel_depth=.014;c.bevel_resolution=1;c.resolution_u=4
        spline=c.splines.new("BEZIER");spline.bezier_points.add(len(path)-1)
        for q,v in zip(spline.bezier_points,path):
            q.co=v;q.handle_left_type="AUTO";q.handle_right_type="AUTO"
        o=bpy.data.objects.new("Inland_ServiceCable",c);col.objects.link(o);c.materials.append(mat("MetalDark"))
    for x,z in ((-7.4,11.65),(7.05,13.88)):
        block("Inland_Condenser",x,z,.13,.73,.32,.62,"ConcreteTTP",.027)
        cyl("Inland_CondenserFan",x+.085,z-.179,.17,.202,.032,"MetalDark","along",20)
        for k in range(5):block("Inland_CondenserVent",x+.08,z-.204,.055+k*.054,.32,.015,.014,"StainlessSteel",.002)
    # Low vegetable trellis and a small set of planters beside the lane.
    for x in (-1.8,-.88):
        block("Inland_RaisedBed",x,14.10,-.105,.81,2.17,.26,"WoodDark",.025)
        block("Inland_Planting",x,14.10,.050,.73,2.00,.15,"HillsideGrass",.048)
    for x in (-1.89,-.79):
        for z in (13.19,15.05):cyl("Inland_GardenStake",x,z,.44,.017,1.18,"MetalDark",segs=8)
    block("Inland_Trellis",-1.34,14.11,.98,1.17,.024,.024,"SteelAnthracite",.002)

