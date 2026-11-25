"""Model the north-coast entry court and inland residential view. Coordinates below are Unity east/right X and inland Z."""
from pathlib import Path
import csv, math, random
import bpy
from mathutils import Vector

def scenic_height(z, elevation):
    # Keep the inhabited foothills at their surveyed height. Accentuate the distant
    # north face to frame its broad summit above the houses when viewed from the gate.
    t = min(1.0, max(0.0, (z - 49.0) / 65.0))
    return -.26 + (elevation + .26) * (1.0 + 2.30 * t * t * (3.0 - 2.0 * t))


def build_courtyard(builder,col):
    rng=random.Random(98735)
    def mat(key):
        return bpy.data.materials["Mat_"+key]
    def block(name,x,z,y,w,d,h,key,bevel=.007,yaw=0):
        return builder.create_box(name,col,(-x,-z,y),(w,d,h),mat(key),rot_deg=(0,0,yaw),bevel=bevel,uv_scale=.6)
    def unite(items,name):
        if len(items)>1:
            with bpy.context.temp_override(active_object=items[0],object=items[0],selected_editable_objects=items,selected_objects=items):
                bpy.ops.object.join()
        if items:items[0].name=name
    def pitched(obj,slope,top_only=False):
        for v in obj.data.vertices:
            if not top_only or v.co.z>0:
                wx=-(v.co.x+obj.location.x)
                v.co.z+=(wx+5.20)*slope
        obj.data.update()
    # The annex is capped by one continuous pitched roof above the level ceiling.
    roof=block("Wing_BathRoof",-5.20,1.78,2.94,3.70,3.06,.09,"RoofTile_Dark",.003)
    pitched(roof,.125)
    for z,edge in ((.42,"North"),(3.14,"South")):
        g=block("Wing_BathFascia_"+edge,-5.20,z,2.743,3.47,.12,.296,"PlasterWall",0)
        pitched(g,.125,True)
    block("Wing_BathFascia_Eave",-6.88,1.78,2.648,.12,2.84,.103,"PlasterWall")
    block("Wing_BathFascia_Inner",-3.48,1.78,2.85,.12,2.84,.51,"PlasterWall")
    block("Court_Floor",1.92,4.98,-.22,5.68,4.24,.16,"CobbleLane",0)
    # Existing camellia and garden tree share the planted side; route and gate run along the clear side.
    block("Court_PlantBed",.78,5.46,-.122,2.23,2.52,.042,"HillsideGrass",.02)
    stones=[]
    for row in range(5):
        for k in range(2):
            x=3.40+k*.57-.14*row
            stones.append(block("Court_Paver",x,4.03+row*.64,-.124,.545,.60,.047,"ConcreteTTP",.018,yaw=rng.uniform(-2,2)))
    unite(stones,"Court_PathPavers")
    def wall(label,x0,z0,x1,z1):
        along_x=abs(x1-x0)>abs(z1-z0)
        span=abs(x1-x0) if along_x else abs(z1-z0)
        count=max(2,round(span/.53))
        pieces=[]
        for row in range(4):
            cuts=[0]+[span*(i+(0.34 if row%2 else 0)+rng.uniform(-.13,.13))/count for i in range(1,count)]+[span]
            for a,b in zip(cuts,cuts[1:]):
                t=(a+b)/2/span
                xx=x0+(x1-x0)*t;zz=z0+(z1-z0)*t
                length=b-a-.011;thick=rng.uniform(.30,.36);h=rng.uniform(.188,.214)
                pieces.append(block("Court_LavaStone",xx,zz,-.14+.099+row*.199+rng.uniform(-.011,.011),
                                    length if along_x else thick,thick if along_x else length,h,"JejuBasalt",rng.uniform(.035,.051),rng.uniform(-2.7,2.7)))
        unite(pieces,"Court_Wall_"+label)
    wall("Left",-.92,2.86,-.92,7.10)
    wall("Right",4.76,2.86,4.76,7.10)
    wall("FrontL",-.92,7.10,2.05,7.10)
    wall("FrontR",3.52,7.10,4.76,7.10)
    for x in (2.04,3.53):
        block("Court_GatePier",x,7.10,.34,.24,.32,.96,"JejuBasalt",.035)
        block("Court_PierCap",x,7.10,.811,.27,.35,.055,"ConcreteTTP",.012)
    gate=[]
    for x in (2.17,3.40):gate.append(block("Court_Iron",x,7.085,.33,.045,.07,.89,"MetalDark",.003))
    for y in (.0,.73):gate.append(block("Court_Iron",2.785,7.085,y,1.28,.07,.042,"MetalDark",.003))
    unite(gate,"Court_GateFrame")
    slats=[block("Court_Slat",2.215+i*.104,7.084,.35,.081,.031,.84,"WoodDark",.005) for i in range(12)]
    unite(slats,"Court_GateSlats")
    block("Court_GateLatch",3.32,7.040,.55,.105,.043,.024,"StainlessSteel",.004)
    # Modern local lane: white mineral render, low parapets, large dark frames, solar panels and meters.
    block("Inland_Lane",.0,9.15,-.22,40,3.80,.085,"CobbleLane",0,yaw=2.5)
    for i in (-1,1):
        block("Inland_Kerb",i*10.3,11.03,-.145,17,.17,.16,"ConcreteTTP",.015,yaw=2.5)
    def house(name,cx,cz,width,depth,h,roofkey,solar=False):
        groups={}
        def part(key,dx,dz,y,w,d,hh,bev=.012):
            obj=block("Detail",cx+dx,cz+dz,y,w,d,hh,key,bev)
            groups.setdefault(key,[]).append(obj)
            return obj
        base=-.28;face=-depth/2
        part("PlasterWall",0,0,base+h/2,width,depth,h,.04)
        part(roofkey,0,0,base+h+.08,width+.32,depth+.42,.16,.018)
        part("ConcreteTTP",0,0,-.095,width+.16,depth+.14,.37)
        for dx,bay in ((-.22*width,.28*width),(.19*width,.22*width)):
            part("MetalDark",dx,face-.037,1.46,bay+.15,.09,1.26)
            part("VillageWindows",dx,face-.092,1.46,bay,.026,1.13)
            part("MetalDark",dx+.10,face-.11,1.46,.034,.042,1.15)
            part("ConcreteTTP",dx,face-.095,.824,bay+.22,.20,.063)
        part("WoodDark",width*.426,face-.045,.91,.88,.08,1.98)
        part("StainlessSteel",width*.389,face-.10,.93,.034,.05,.29)
        part(roofkey,width*.395,face-.27,2.04,1.50,.71,.095)
        part("ConcreteTTP",width*.393,face-.30,-.067,1.42,.69,.21)
        part("MetalDark",-width*.438,face-.08,.93,.315,.17,.47)
        part("StainlessSteel",-width*.438,face-.08,1.67,.035,.035,1.0)
        for i in range(4):
            part("ConcreteTTP",-width*.44+i*.13,face-.04,2.18,.075,.05,.20)
        if solar:
            for k in range(3):
                dx=-1.20+k*1.14
                part("MetalDark",dx,.12,base+h+.27,1.11,1.60,.10)
                part("SolarBlue",dx,.12,base+h+.334,1.06,1.56,.03)
        for key,items in groups.items():unite(items,"Inland_"+name+"_"+key)
    house("CourtyardHouse",-6.9,14.65,6.7,5.1,2.96,"RoofTile_Dark",True)
    house("GardenHouse",9.6,17.15,7.6,5.8,3.51,"RoofTile_Green")
    house("Studio",-12.15,21.80,5.21,4.0,3.34,"RoofTile_Blue")
    # Utility lighting on the residential side, grocery crates and sorted recycling beside a service door.
    for x,z in ((-4.2,11.64),(9.2,10.54)):
        block("Inland_LampPole",x,z,1.85,.094,.094,4.18,"MetalDark")
        block("Inland_LampArm",x,z-.30,3.88,.085,.64,.075,"MetalDark")
        block("Inland_LampHousing",x,z-.59,3.82,.24,.36,.10,"MetalDark")
        block("Inland_AlleyLight",x,z-.59,3.765,.19,.28,.019,"StreetLampGlow")
    for i,key in enumerate(("CabinetSage","MetalDark")):
        block("Inland_Bin",5.72+i*.45,13.54,.19,.38,.39,.72,key,.027)
        block("Inland_BinLid",5.72+i*.45,13.54,.55,.41,.42,.052,"ObsidianBlack")
    # Sampled Hallasan DEM. Geographic north points behind the veranda, with the gate facing 190 degrees.
    with (Path(__file__).parent/'hallasan_heights.csv').open(encoding='utf8') as stream:
        heights=[[int(v) for v in row] for row in csv.reader(line for line in stream if not line.startswith('#'))]
    nz,nx=len(heights),len(heights[0])
    vertices=[];faces=[]
    for j,row in enumerate(heights):
        z=22+j*244/(nz-1)
        merge=min(1,max(0,(z-22)/18))
        for i,h in enumerate(row):
            x=-140+i*280/(nx-1)
            vertices.append((-x,-z,scenic_height(z,-.26+merge*h*.0092)))
            if j and i:
                k=j*nx+i;faces.append((k-nx-1,k-nx,k,k-1))
    mesh=bpy.data.meshes.new("HallasanElevation");mesh.from_pydata(vertices,[],faces);mesh.update()
    terrain=bpy.data.objects.new("Inland_Hallasan",mesh);col.objects.link(terrain);mesh.materials.append(mat("OreumFar"))
    for poly in mesh.polygons:poly.use_smooth=True
    uv=mesh.uv_layers.new(name="TerrainUV")
    for loop in mesh.loops:
        xx,yy,zz=mesh.vertices[loop.vertex_index].co;uv.data[loop.index].uv=(xx*.035,yy*.035)


    from frontage_details import finish_frontage
    finish_frontage(builder,col,block,mat,unite)
