using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace JejuCozyLoft.Editor
{
public static partial class JejuGuestLayout
{
    // Keep world-space UVs continuous through the joints and around the clear openings.
    static void WallFinish(string name, bool alongX, float plane, int normalSign, Material material,
        float left, float right, float top, params Rect[] holes)
    {
        var xs=new SortedSet<float>{left,right};var ys=new SortedSet<float>{-.015f,top};
        foreach(var h in holes){xs.Add(h.xMin);xs.Add(h.xMax);ys.Add(h.yMin);ys.Add(h.yMax);}
        var xx=xs.ToArray();var yy=ys.ToArray();var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
        for(int i=0;i<xx.Length-1;i++)for(int k=0;k<yy.Length-1;k++){
            var mid=new Vector2((xx[i]+xx[i+1])*.5f,(yy[k]+yy[k+1])*.5f);
            if(holes.Any(h=>h.Contains(mid)))continue;
            int start=v.Count;
            foreach(var q in new[]{new Vector2(xx[i],yy[k]),new Vector2(xx[i+1],yy[k]),new Vector2(xx[i+1],yy[k+1]),new Vector2(xx[i],yy[k+1])}){
                v.Add(alongX?V(q.x,q.y,plane):V(plane,q.y,q.x));uv.Add(q*.58f);
            }
            var forward=alongX?normalSign>0:normalSign<0;
            foreach(int n in forward?new[]{0,1,2,0,2,3}:new[]{0,2,1,0,3,2})tri.Add(start+n);
        }
        var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();mesh.RecalculateTangents();
        var path=F+name+".asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(saved){EditorUtility.CopySerialized(mesh,saved);UnityEngine.Object.DestroyImmediate(mesh);}else{saved=mesh;AssetDatabase.CreateAsset(saved,path);}
        var t=New(name,Vector3.zero);t.gameObject.AddComponent<MeshFilter>().sharedMesh=saved;t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
    }
    static void SealJunctions()
    {
        var edge=T("Wall_Right_South").GetComponent<Renderer>().bounds;
        var end=T("Bath_Wall_South").GetComponent<Renderer>().bounds;
        var wall=T("Wall_Right_North").GetComponent<Renderer>().sharedMaterial;
        var tile=T("Bath_Wall_South").GetComponent<Renderer>().sharedMaterial;
        float near=edge.max.z-.014f, far=end.max.z;
        Shape("BathCornerReturn",V(edge.center.x,1.29f,(near+far)*.5f),V(.128f,2.65f,far-near),tile,true);
        var door=new Rect(1.40f,-.015f,1.02f,2.095f);
        WallFinish("LivingBathPlaster",false,-3.381f,+1,wall,-2.788f,2.79f,3.844f,door);
        WallFinish("BathDoorTileLining",false,-3.540f,-1,tile,.418f,3.143f,2.568f,door);
        var kMat=T("Wing_Junction_North").GetComponent<Renderer>().sharedMaterial;
        var passage=new Rect(-.91f,-.015f,1.63f,2.405f);
        WallFinish("KitchenOpeningWest",false,4.681f,-1,kMat,-2.804f,2.803f,3.845f,passage);
        WallFinish("KitchenOpeningEast",false,4.839f,1,kMat,-2.64f,1.48f,3.54f,passage);
        WallFinish("EntryFrontLining",true,2.781f,-1,wall,-3.39f,4.69f,3.845f,
            new Rect(3.44f,-.015f,.94f,2.135f),new Rect(-1.71f,2.20f,1.95f,.59f));
        var slab=T("Loft_Floor_Slab").GetComponent<Renderer>().bounds;
        var fascia=T("Loft_Front_Fascia");fascia.position+=Vector3.down*.014f;Record(fascia);
        // Finish the entire slab with one continuous plank layer. The nosing belongs to the stair.
        var floor=Shape("LoftOakLanding",V(slab.center.x,slab.max.y+.0029f,slab.center.z-.0015f),V(slab.size.x,.005f,slab.size.z-.003f),T("Loft_Floor_Slab").GetComponent<Renderer>().sharedMaterial);
        var bridge=T("Floor_1F_EntryBridge");var b=bridge.GetComponent<Renderer>().bounds;var main=T("Floor_1F_Main").GetComponent<Renderer>().bounds;
        var l=bridge.localScale;l.x*= (b.max.x-main.max.x)/b.size.x;bridge.localScale=l;bridge.position+=Vector3.right*(main.max.x-b.min.x)*.5f;Record(bridge);
    }

    sealed class GroundPatch
    {
        readonly Vector3[] vertices;readonly int[] tris;readonly Bounds bounds;
        public GroundPatch(Transform t){var f=t.GetComponent<MeshFilter>();vertices=f.sharedMesh.vertices.Select(t.TransformPoint).ToArray();tris=f.sharedMesh.triangles;bounds=t.GetComponent<Renderer>().bounds;}
        public float Height(float x,float z,float fallback){
            if(x<bounds.min.x||x>bounds.max.x||z<bounds.min.z||z>bounds.max.z)return fallback;
            for(int n=0;n<tris.Length;n+=3){
                var a=vertices[tris[n]];var b=vertices[tris[n+1]];var c=vertices[tris[n+2]];
                var u=b-a;var v=c-a;float dx=x-a.x,dz=z-a.z,d=u.x*v.z-u.z*v.x;
                if(Mathf.Abs(d)<.00001f)continue;
                float s=(dx*v.z-dz*v.x)/d,t=(u.x*dz-u.z*dx)/d;
                if(s>=-.0001f&&t>=-.0001f&&s+t<=1.0001f)return Mathf.Max(fallback,a.y+s*u.y+t*v.y);
            }return fallback;
        }
    }
    static void ExtendVillage()
    {
        var surrounding=New("CoastalVillageExtensions",Vector3.zero);
        var hill=new GroundPatch(T("Inland_Hallasan"));var coast=new GroundPatch(T("Jeju_Hillside_Terrain"));
        float Ground(float x,float z){float y=hill.Height(x,z,coast.Height(x,z,-10000f));return y < -9990f ? -.30f:y;}
        var cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        var asphalt=Surface("CoastAsphalt",new Color(.23f,.245f,.245f),.08f);
        var kerb=Surface("DistrictKerbstone",new Color(.52f,.52f,.48f),.20f);
        var render=Surface("DistrictLimeRender",new Color(.75f,.72f,.66f),.21f);
        render.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(A+"Textures/plaster_wall_diff.png");Record(render);var basalt=M("Inland_Basalt");var metal=M("Mat_MetalDark");
        var line=Surface("WeatheredRoadPaint",new Color(.70f,.69f,.62f),.1f);
        var amber=Surface("RoadCentreOchre",new Color(.78f,.54f,.16f),.1f);
        var glass=M("Inland_GlassStudio");var wood=M("Mat_WoodDark");
        var windowWarm=Surface("DistrictWarmGlass",new Color(.22f,.29f,.32f),.48f);
        var windowQuiet=Surface("DistrictQuietGlass",new Color(.23f,.30f,.32f),.46f);
        var streetLamp=Surface("LaneOpal",new Color(.70f,.70f,.65f),.22f);
        foreach(var mat in new[]{windowWarm,windowQuiet,streetLamp}){mat.EnableKeyword("_EMISSION");Record(mat);}
        var sector=new Dictionary<string,Dictionary<Material,List<CombineInstance>>>();
        void Add(string zone,Mesh mesh,Material mat,Matrix4x4 transform,int sub=0){
            if(!sector.TryGetValue(zone,out var batch))sector[zone]=batch=new Dictionary<Material,List<CombineInstance>>();
            if(!batch.TryGetValue(mat,out var part))batch[mat]=part=new List<CombineInstance>();
            part.Add(new CombineInstance{mesh=mesh,subMeshIndex=sub,transform=transform});
        }
        void Box(string zone,Vector3 p,Vector3 size,Material mat,float yaw=0){
            Add(zone,cube,mat,Matrix4x4.TRS(p,Quaternion.Euler(0,yaw,0),size));
        }
        void Stamp(string zone,Transform t,Matrix4x4 relocation){
            var f=t.GetComponent<MeshFilter>();var r=t.GetComponent<MeshRenderer>();
            if(!f||!r||!r.enabled||!t.gameObject.activeInHierarchy)return;
            var mats=r.sharedMaterials;
            for(int i=0;i<Mathf.Min(f.sharedMesh.subMeshCount,mats.Length);i++)if(mats[i]){
                var mat=mats[i];if(t.name.Contains("House_")||t.name.StartsWith("Inland_Studio_")){
                    if(t.name.EndsWith("PlasterWall"))mat=render;
                    if(t.name.EndsWith("VillageWindows"))mat=windowQuiet;
                }Add(zone,f.sharedMesh,mat,relocation*t.localToWorldMatrix,i);
            }
        }
        var temporaryMeshes=new List<Mesh>();
        void Ribbon(string zone,List<Vector2> axis,float left,float right,float rise,Material mat,bool dashed=false){
            var verts=new List<Vector3>();var tex=new List<Vector2>();var ix=new List<int>();
            for(int i=0;i<axis.Count-1;i++){
                if(dashed&&i%4>=2)continue;
                int start=verts.Count;
                foreach(var e in new[]{(i,left),(i,right),(i+1,left),(i+1,right)}){
                    var pt=axis[e.Item1];var tangent=(axis[Mathf.Min(axis.Count-1,e.Item1+1)]-axis[Mathf.Max(0,e.Item1-1)]).normalized;
                    var q=pt+new Vector2(tangent.y,-tangent.x)*e.Item2;
                    verts.Add(V(q.x,Ground(q.x,q.y)+rise,q.y));tex.Add(q*.23f);
                }
                ix.AddRange(new[]{start,start+2,start+1,start+1,start+2,start+3});
            }
            var m=new Mesh();m.SetVertices(verts);m.SetUVs(0,tex);m.SetTriangles(ix,0);m.RecalculateNormals();
            // Ribbons always face up even when a road runs in the opposite direction.
            if(m.normals[0].y<0){ArrayReverseTriangles(m);}
            m.RecalculateTangents();temporaryMeshes.Add(m);Add(zone,m,mat,Matrix4x4.identity);
        }
        void Road(string zone,List<Vector2> axis,float half,bool major){
            Ribbon(zone,axis,-half,half,.105f,asphalt);
            foreach(int d in new[]{-1,1}){
                Ribbon(zone,axis,d*half-.14f,d*half+.14f,.125f,kerb);
                if(major)Ribbon(zone,axis,d*(half-.40f)-.047f,d*(half-.40f)+.047f,.128f,line);
            }
            if(major)Ribbon(zone,axis,-.06f,.06f,.132f,amber);
        }
        float mainZ(float x)=>28.6f+2.15f*Mathf.Sin(x*.044f);
        var mainRoad=new List<Vector2>();for(int i=-50;i<=50;i++)mainRoad.Add(new Vector2(i*1.75f,mainZ(i*1.75f)));
        Road("CrossVillageRoad",mainRoad,3.22f,true);
        // Link the road ends seen from the gate with the coastal district on both sides of the house.
        foreach(int sign in new[]{-1,1}){
            var zone=sign<0?"WestLane":"EastLane";var axis=new List<Vector2>();
            foreach(var pt in new[]{new Vector2(sign*19.7f,9.15f+sign*.86f),new Vector2(sign*28,8.8f+sign*1.2f),new Vector2(sign*36,4),new Vector2(sign*42,-7),new Vector2(sign*45,-19),new Vector2(sign*44,-31)}){
                if(axis.Count==0){axis.Add(pt);continue;}var prev=axis.Last();int n=Mathf.CeilToInt(Vector2.Distance(prev,pt)/1.8f);
                for(int a=1;a<=n;a++)axis.Add(Vector2.Lerp(prev,pt,a/(float)n));
            }
            Road(zone,axis,2.15f,false);
        }
        var link=new List<Vector2>();for(int i=0;i<=6;i++)link.Add(new Vector2(4.4f+.17f*i,23.55f+(mainZ(5.4f)-3.22f-23.55f)*i/6f));Road("GateLaneLink",link,1.23f,false);
        string[] houseNames={"Inland_CourtyardHouse_","Inland_GardenHouse_","Inland_Studio_"};
        var origins=new[]{new Vector2(-6.9f,14.65f),new Vector2(9.60f,17.15f),new Vector2(-12.15f,21.80f)};
        void House(float x,float z,int type,float angle,float sx,float sy){
            string zone=(x<0?"West":"East")+(z<7?"CoastHomes":"InlandHomes");
            var o=origins[type];float y=Ground(x,z);var rot=Quaternion.Euler(0,angle,0);
            var tx=Matrix4x4.TRS(V(x,y-.02f,z),rot,V(sx,sy,sx))*Matrix4x4.Translate(V(-o.x,.28f,-o.y));
            foreach(var t in original.Where(t=>t&&t.name.StartsWith(houseNames[type],StringComparison.Ordinal)))Stamp(zone,t,tx);
            // Deep dark-stone footing stays buried where the hillside drops below the facade.
            Box(zone,V(x,y-.43f,z),V((type==2?5.05f:6.55f)*sx,1.05f,(type==2?3.91f:4.91f)*sx),basalt,angle);
            var windows=new[]{windowWarm,windowQuiet};
            float wh=type==2?5.21f:type==0?6.70f:7.60f;
            float depth=type==2?4.00f:type==0?5.10f:5.80f;
            void Detail(Vector3 offset,Vector3 dim,Material mat,float faceAngle){
                Box(zone,V(x,y,z)+rot*Vector3.Scale(offset,V(sx,sy,sx)),Vector3.Scale(dim,V(sx,sy,sx)),mat,angle+faceAngle);
            }
            for(int face=0;face<3;face++){
                var turn=Quaternion.Euler(0,face==0?0:face==1?90:-90,0);
                float front=(face==0?depth:wh)*.5f,span=(face==0?wh:depth)*.25f;
                float yaw=face==0?0:face==1?90:-90;
                foreach(int side in new[]{-1,1}){
                    float cx=span*side, zf=front+.034f;
                    var center=turn*V(cx,1.64f,zf);Detail(center,V(1.31f,.96f,.068f),metal,yaw);
                    var light=windows[(face+(side>0?1:0)+type)%2];
                    Detail(turn*V(cx,1.65f,zf+.047f),V(1.19f,.82f,.029f),light,yaw);
                    Detail(turn*V(cx+.16f,1.65f,zf+.070f),V(.054f,.87f,.02f),metal,yaw);
                    Detail(turn*V(cx,1.12f,zf+.04f),V(1.43f,.075f,.21f),kerb,yaw);
                    if((type+face)%2==0)Detail(turn*V(cx,2.20f,zf+.09f),V(1.51f,.09f,.39f),wood,yaw);
                }
            }
        }
        House(-23,17,0,18,.96f,1.08f);House(21.8f,19.2f,2,-37,1.12f,1.03f);
        House(33,15.1f,0,12,1.14f,1.18f);House(-36.5f,15,1,22,1.02f,1.02f);
        House(-19.0f,-1.5f,2,70,1.0f,1.12f);House(22.8f,-.5f,1,-68,.98f,1.12f);
        House(-34,-3.0f,0,70,1.0f,1.05f);House(32.8f,-7,2,-65,1.05f,1);
        House(-47,4.0f,0,88,1.18f,1.1f);House(53,-1,1,-106,1.03f,1.05f);
        float[] inland={-68,-54,-39,-26,-11,13,27,44,60,76};
        for(int i=0;i<inland.Length;i++){float x=inland[i];House(x,mainZ(x)+8+i%3,i%3,i%3*11-12,.92f+i%3*.10f,1+i%4*.15f);}
        var evergreen=M("Inland_Evergreens");
        void Tree(float x,float z,int idx,float height,float angle){
            var verts=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
            var basePoint=V(x,Ground(x,z)-.05f,z);bool pine=idx%3==0;
            for(int face=0;face<2;face++){
                var r=Quaternion.Euler(0,angle+face*79f,0)*Vector3.right*height*(pine?.45f:.41f);
                int first=verts.Count;verts.Add(basePoint-r);verts.Add(basePoint+r);verts.Add(basePoint+Vector3.up*height+r);verts.Add(basePoint+Vector3.up*height-r);
                float u=pine?.002f:.502f;uv.AddRange(new[]{new Vector2(u,0),new Vector2(u+.496f,0),new Vector2(u+.496f,1),new Vector2(u,1)});
                foreach(int v in new[]{0,2,1,0,3,2})tris.Add(first+v);
            }
            var m=new Mesh();m.SetVertices(verts);m.SetUVs(0,uv);m.SetTriangles(tris,0);m.RecalculateNormals();temporaryMeshes.Add(m);
            Add(x<0?"WestWindbreak":"EastWindbreak",m,evergreen,Matrix4x4.identity);
        }
        float[] avenue={-73,-60,-54,-33,-19,-8,15,22,39,55,68,80};
        for(int i=0;i<avenue.Length;i++){float x=avenue[i];Tree(x,mainZ(x)+5.15f+(i%3)*.50f,i,new[]{6.6f,4.7f,7.6f,5.4f,6.2f}[i%5],i*51);}
        foreach(var q in new[]{V(-13.2f,3.2f,3.1f),V(-26,4.7f,13),V(-28,6.2f,-1),V(-22,3.1f,-8),V(16.2f,2.6f,7.8f),V(25.1f,5.3f,15.4f),V(29,6.4f,-4.2f),V(21,3.7f,-8),V(-16,5.2f,23.5f),V(14.5f,4.3f,23.6f),V(.01f,1.25f,14.70f)})Tree(q.x,q.z,(int)Mathf.Abs(q.x)%3,q.y,q.x*8);
        // A village bus shelter and a stone boundary give the end of the entrance lane a destination.
        float stopX=8.9f, stopZ=mainZ(stopX)+4.63f, gy=Ground(stopX,stopZ);
        Box("BusShelter",V(stopX,gy+.13f,stopZ),V(5.50f,.25f,2.05f),kerb);
        foreach(float x in new[]{stopX-2.19f,stopX+2.19f})foreach(float z in new[]{stopZ-.66f,stopZ+.63f})
            Box("BusShelter",V(x,gy+1.39f,z),V(.085f,2.45f,.085f),metal);
        Box("BusShelter",V(stopX,gy+2.67f,stopZ),V(4.90f,.19f,1.90f),metal);
        Box("BusShelter",V(stopX,gy+1.39f,stopZ+.65f),V(4.3f,1.70f,.065f),glass);
        Box("BusShelter",V(stopX-.36f,gy+.65f,stopZ+.18f),V(2.54f,.12f,.44f),wood);
        foreach(float x in new[]{stopX-1.4f,stopX+.72f})Box("BusShelter",V(x,gy+.4f,stopZ+.18f),V(.10f,.54f,.32f),metal);
        Box("BusShelter",V(stopX+1.54f,gy+1.54f,stopZ+.55f),V(.60f,.81f,.065f),kerb);
        for(int i=0;i<9;i++){float x=-66+i*17.5f,z=mainZ(x)+3.72f,y=Ground(x,z);
            Box("StreetFurniture",V(x,y+2.36f,z),V(.13f,4.83f,.13f),metal);
            Box("StreetFurniture",V(x,y+4.75f,z-.42f),V(.12f,.115f,.95f),metal);
            Box("StreetFurniture",V(x,y+4.69f,z-.89f),V(.33f,.10f,.62f),streetLamp);
        }
        foreach(float x in new[]{-25f,-17.2f,18.4f,26.8f}){float z=x<0?13.5f:15f;Box("GardenWalls",V(x,Ground(x,z)+.32f,z),V(5.8f,.76f,.37f),basalt, x<0?10:-12);}
        // Park the inland compact parallel to the street on its own pull-off.
        var parked=T("Inland_ParkedCompact");var pb=parked.GetComponent<Renderer>().bounds;
        float bayX=-14.62f,bayZ=10.70f,baseY=Ground(bayX,bayZ)+.105f;
        Box("ParkingBay",V(bayX,baseY-.086f,bayZ),V(5.12f,.17f,2.72f),asphalt,2.5f);
        var shift=V(bayX-pb.center.x,baseY-pb.min.y,bayZ-pb.center.z);
        foreach(var c in original.Where(t=>t&&(t==parked||t.name.StartsWith("Inland_Compact_")))){Stamp("ParkedHatchback",c,Matrix4x4.Translate(shift));Hide(c);}
        for(int side=-1;side<=1;side+=2)Box("ParkingBay",V(bayX+side*2.43f,baseY+.009f,bayZ),V(.075f,.012f,2.5f),line,2.5f);
        // Move the complete SUV, including the mechanical and glazing parts batched into the village.
        var sport=root.GetComponentsInChildren<MeshRenderer>(true).First(r=>r.name.StartsWith("JejuCar_KiaSportage_"));
        var srcBounds=sport.bounds;float px=25.35f,pz=5.82f;
        var bayHeight=Ground(px,pz)+.12f;
        var srcPos=srcBounds.center;var dy=bayHeight-Ground(srcPos.x,srcPos.z);
        var delta=V(px-srcPos.x,dy,pz-srcPos.z);
        var relocation=Matrix4x4.Translate(delta);
        Stamp("SportageInBay",sport.transform,relocation);Hide(sport.transform);
        var accept=new HashSet<string>{"ObsidianBlack","BambuAluminum","CarPaintWhite","CeramicWhite","ChromeMirror","FishingLampCool","FishingLampWarm","LensGloss","MultimeterYellow","MetalDark","CamelliaRed","StainlessSteel","GlassClear","SteelAnthracite","OrangeAccent"};
        var range=srcBounds;range.Expand(V(.64f,1.05f,.64f));int faces=0;
        foreach(var t in original.Where(t=>t&&t.name.StartsWith("Vista_Kit_")&&accept.Contains(t.name.Substring(10)))){
            var mf=t.GetComponent<MeshFilter>();var rend=t.GetComponent<MeshRenderer>();if(!rend.bounds.Intersects(range))continue;
            var source=mf.sharedMesh;var vv=source.vertices;var ix=source.triangles;var transform=t.localToWorldMatrix;
            var inBox=vv.Select(v=>range.Contains(transform.MultiplyPoint3x4(v))).ToArray();
            var keep=new List<int>();var move=new List<int>();for(int i=0;i<ix.Length;i+=3){
                var target=inBox[ix[i]]&&inBox[ix[i+1]]&&inBox[ix[i+2]]?move:keep;
                target.Add(ix[i]);target.Add(ix[i+1]);target.Add(ix[i+2]);
            }
            if(move.Count==0)continue;faces+=move.Count/3;
            var remainder=UnityEngine.Object.Instantiate(source);remainder.name=t.name+" Street";remainder.triangles=keep.ToArray();remainder.RecalculateBounds();
            AssetDatabase.CreateAsset(remainder,F+"StreetMesh_"+t.name+".asset");mf.sharedMesh=remainder;Record(mf);
            var indexes=move.Distinct().ToArray();var remap=new Dictionary<int,int>();for(int i=0;i<indexes.Length;i++)remap[indexes[i]]=i;
            var part=new Mesh();part.vertices=indexes.Select(i=>vv[i]).ToArray();if(source.normals.Length==vv.Length){var normals=source.normals;part.normals=indexes.Select(i=>normals[i]).ToArray();}
            if(source.uv.Length==vv.Length){var st=source.uv;part.uv=indexes.Select(i=>st[i]).ToArray();}
            part.triangles=move.Select(i=>remap[i]).ToArray();if(part.normals.Length==0)part.RecalculateNormals();
            part.RecalculateTangents();temporaryMeshes.Add(part);Add("SportageInBay",part,rend.sharedMaterial,relocation*transform);
        }
        if(faces<300)throw new Exception("Missing batched vehicle detail "+faces);
        Box("EastPassingBay",V(px,bayHeight-.065f,pz),V(5.95f,.15f,3.05f),asphalt);
        // Short entry apron to the village lane. Keep the lighting pole, foliage and stone walls outside.
        Box("EastPassingBay",V(px,bayHeight-.085f,pz+1.96f),V(5.94f,.13f,.98f),asphalt);
        foreach(int side in new[]{-1,1})Box("EastPassingBay",V(px+side*2.77f,bayHeight+.021f,pz),V(.077f,.015f,2.76f),line);


        foreach(var old in root.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.name.StartsWith("JejuCar_")&&r.gameObject.activeInHierarchy)){
            var b=old.bounds;var c=b.center;float yaw=old.name.Contains("Morning")?28f:old.name.Contains("Spark")?12f:-6f;
            var right=Quaternion.Euler(0,yaw,0)*Vector3.right;var path=new List<Vector2>();
            for(int i=0;i<=8;i++){var v=c+right*((i/8f-.5f)*(b.size.x+1.0f));path.Add(new Vector2(v.x,v.z));}
            Ribbon("CoastalParkingAprons",path,-1.42f,1.42f,.080f,asphalt);
            foreach(int d in new[]{-1,1})Ribbon("CoastalParkingAprons",path,d*1.35f-.027f,d*1.35f+.027f,.103f,line);
        }
        var hull=Surface("LinerHull",new Color(.14f,.20f,.27f),.36f);
        var ivory=Surface("LinerDeck",new Color(.82f,.82f,.76f),.31f);
        var funnel=Surface("LinerFunnel",new Color(.49f,.25f,.16f),.26f);
        var cabin=Surface("LinerCabinGlass",new Color(.19f,.31f,.34f),.47f);
        void Tier(string zone,float len,float beam,float y0,float y1,float rake,Material mat){
            float[] xx={-.5f,-.43f,-.27f,.25f,.39f,.50f};float[] widths={.39f,.87f,1,1,.71f,.035f};
            var v=new List<Vector3>();var ix=new List<int>();var uv=new List<Vector2>();
            void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d){int k=v.Count;v.AddRange(new[]{a,b,c,d});uv.AddRange(new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right});foreach(int j in new[]{0,1,2,0,2,3})ix.Add(k+j);}
            Vector3 Pt(int n,int s,bool top)=>V(xx[n]*len*(top?1:rake),top?y1:y0,s*widths[n]*beam*.5f*(top?1:.81f));
            for(int n=0;n<xx.Length-1;n++){
                Face(Pt(n,-1,true),Pt(n,1,true),Pt(n+1,1,true),Pt(n+1,-1,true));
                Face(Pt(n,-1,false),Pt(n,-1,true),Pt(n+1,-1,true),Pt(n+1,-1,false));
                Face(Pt(n+1,1,false),Pt(n+1,1,true),Pt(n,1,true),Pt(n,1,false));
            }Face(Pt(0,1,false),Pt(0,1,true),Pt(0,-1,true),Pt(0,-1,false));
            var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(ix,0);m.RecalculateNormals();m.RecalculateTangents();temporaryMeshes.Add(m);Add(zone,m,mat,Matrix4x4.identity);
        }
        Tier("PassingLiner",30,4.9f,-.51f,1.35f,.89f,hull);
        Tier("PassingLiner",26.5f,4.5f,1.34f,2.23f,.95f,ivory);
        Tier("PassingLiner",24,4.12f,2.21f,2.59f,.97f,cabin);
        Tier("PassingLiner",24.6f,4.22f,2.58f,2.81f,.97f,ivory);
        Tier("PassingLiner",19.8f,3.85f,2.80f,3.44f,.98f,ivory);
        Tier("PassingLiner",17.5f,3.57f,3.42f,3.88f,.95f,cabin);
        Tier("PassingLiner",17.8f,3.66f,3.87f,4.08f,.97f,ivory);
        Box("PassingLiner",V(-3.0f,4.68f,0),V(2.82f,1.48f,1.54f),funnel);
        Box("PassingLiner",V(-3.0f,5.41f,0),V(2.92f,.18f,1.62f),hull);
        for(int side=-1;side<=1;side+=2)for(int i=0;i<15;i++)
            Box("PassingLiner",V(-8f+i*1.03f,3.12f,side*1.91f),V(.64f,.26f,.06f),cabin);
        var sphere=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        Add("PassingAircraft",sphere,ivory,Matrix4x4.TRS(Vector3.zero,Quaternion.identity,V(1.70f,.15f,.19f)));
        foreach(int side in new[]{-1,1}){
            Box("PassingAircraft",V(-.12f,0,side*.35f),V(.19f,.045f,.83f),ivory,side*-22f);
            Box("PassingAircraft",V(-.63f,.02f,side*.17f),V(.12f,.04f,.36f),ivory,side*-25f);
        }
        Box("PassingAircraft",V(-.64f,.11f,0),V(.19f,.25f,.05f),hull);
        foreach(var batch in sector){
            var obj=New(batch.Key,Vector3.zero,surrounding);var sorted=batch.Value.OrderBy(v=>v.Key.name).ToArray();var subs=new List<CombineInstance>();var tmp=new List<Mesh>();
            foreach(var layer in sorted){var m=new Mesh{indexFormat=IndexFormat.UInt32};m.CombineMeshes(layer.Value.ToArray(),true,true);tmp.Add(m);subs.Add(new CombineInstance{mesh=m,transform=Matrix4x4.identity});}
            var combined=new Mesh{name=batch.Key,indexFormat=IndexFormat.UInt32};combined.CombineMeshes(subs.ToArray(),false,false);
            var path=F+"Vista_"+batch.Key+".asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(saved){EditorUtility.CopySerialized(combined,saved);UnityEngine.Object.DestroyImmediate(combined);}else{saved=combined;AssetDatabase.CreateAsset(saved,path);}
            obj.gameObject.AddComponent<MeshFilter>().sharedMesh=saved;obj.gameObject.AddComponent<MeshRenderer>().sharedMaterials=sorted.Select(x=>x.Key).ToArray();
            foreach(var m in tmp)UnityEngine.Object.DestroyImmediate(m);
        }
        foreach(var m in temporaryMeshes)UnityEngine.Object.DestroyImmediate(m);
        var weather=original.Select(t=>t?t.GetComponent<JejuTimeWeatherController>():null).First(c=>c);
        weather.cruiseLiner=surrounding.Find("PassingLiner");weather.highAircraft=surrounding.Find("PassingAircraft");
        weather.districtWarmGlass=windowWarm;weather.districtQuietGlass=windowQuiet;weather.districtRoadLamp=streetLamp;
        var trail=New("HighAltitudeWake",Vector3.zero,weather.highAircraft);
        var vm=new List<Vector3>();var uv2=new List<Vector2>();var indices=new List<int>();
        for(int i=0;i<=32;i++){float t=i/32f;float wy=.026f+.64f*t, wave=.19f*Mathf.Sin(t*7)*t;foreach(int d in new[]{-1,1}){vm.Add(V(-.91f-t*33f,wave+wy*d,0));uv2.Add(new Vector2(t,(d+1)*.5f));}if(i<32){int k=2*i;indices.AddRange(new[]{k,k+2,k+1,k+1,k+2,k+3});}}
        var plume=new Mesh{name="HighAltitudeWake"};plume.SetVertices(vm);plume.SetUVs(0,uv2);plume.SetTriangles(indices,0);AssetDatabase.CreateAsset(plume,F+"VapourRibbon.asset");
        var vap=Surface("WakeVapour",Color.white);vap.shader=Shader.Find("Jeju/HighAltitudeVapour");Record(vap);
        trail.gameObject.AddComponent<MeshFilter>().sharedMesh=plume;trail.gameObject.AddComponent<MeshRenderer>().sharedMaterial=vap;
        weather.cruiseLiner.position=V(-130,-6.82f,-133);weather.highAircraft.position=V(-141,43,-159);
        weather.cruiseLiner.gameObject.SetActive(false);weather.highAircraft.gameObject.SetActive(false);Sync(weather);
        DressVestibule();RefitStairRail();RehangLoftLighting();
    }
    static void RehangLoftLighting()
    {
        var rafter=T("Rafter_R_1.1");var f=rafter.GetComponent<MeshFilter>();
        var surface=rafter.gameObject.AddComponent<MeshCollider>();surface.sharedMesh=f.sharedMesh;
        Physics.SyncTransforms();float z=rafter.GetComponent<Renderer>().bounds.center.z;
        var mounts=new Vector3[2];int index=0;var metal=M("Mat_MetalDark");
        foreach(float x in new[]{-1.92f,.02f}){
            if(!surface.Raycast(new Ray(V(x,3.25f,z),Vector3.up),out var hit,2.1f))throw new Exception("Missing timber over loft light");
            mounts[index]=hit.point;
            Shape("FestoonMount"+index,hit.point-Vector3.up*.012f,V(.062f,.038f,.076f),metal);
            index++;
        }
        UnityEngine.Object.DestroyImmediate(surface);
        Vector3 Cable(float t){var v=Vector3.Lerp(mounts[0],mounts[1],t);v.y-=.025f+.30f*4*t*(1-t);return v;}
        var points=Enumerable.Range(0,37).Select(i=>Cable(i/36f)).ToArray();
        RailTube("AnchoredFestoonCable",points,.006f,metal);
        Hide(T("FairyLight_Wire"));var weather=original.Select(t=>t?t.GetComponent<JejuTimeWeatherController>():null).First(k=>k);
        var glass=Surface("WarmOpalBulbs",new Color(.83f,.77f,.62f),.27f);glass.EnableKeyword("_EMISSION");Record(glass);
        // The opal globes stay visible when switched off. The warm emission follows the house lamps.
        for(int i=0;i<13;i++){
            Hide(T("FairyBulb_"+i.ToString("00")));var point=Cable((i+.35f)/12.70f);
            Shape("FestoonSocket"+i,point-Vector3.up*.022f,V(.021f,.030f,.021f),metal,false,PrimitiveType.Cylinder);
            Shape("FestoonOpal"+i,point-Vector3.up*.068f,V(.047f,.071f,.047f),glass,false,PrimitiveType.Sphere);
        }
        weather.festoonGlass=glass;
        var kitchen=Lamp("KitchenCeilingWash",V(6.65f,3.37f,-.49f),1.2f,5.1f);
        var diffuser=M("CabinetDiffuser");
        Shape("KitchenCeilingTrim",V(6.65f,3.466f,-.49f),V(.258f,.018f,.258f),metal,false,PrimitiveType.Cylinder);
        Shape("KitchenCeilingOpal",V(6.65f,3.446f,-.49f),V(.223f,.012f,.223f),diffuser,false,PrimitiveType.Cylinder);
        var living=Lamp("PendantWarmBounce",T("Ceiling_Pendant_Shade").position-Vector3.up*.12f,1.2f,5.8f);
        var stair=Lamp("LandingFloorWash",V(-2.98f,2.15f,-.81f),1f,3.15f);
        Shape("StairRecessTrim",V(-2.98f,2.102f,-.816f),V(.12f,.018f,.12f),metal,false,PrimitiveType.Cylinder);
        Shape("StairRecessLens",V(-2.98f,2.086f,-.816f),V(.098f,.012f,.098f),diffuser,false,PrimitiveType.Cylinder);
        stair.transform.position=V(-2.98f,2.02f,-.81f);
        var loft=Lamp("LoftFestoonBounce",Cable(.55f)-Vector3.up*.28f,1f,3.45f);
        weather.interiorLights=weather.interiorLights.Concat(new[]{kitchen,living,stair,loft}).ToArray();
        foreach(var l in weather.interiorLights)if(l){if(l.name=="Lamp_Bathroom")l.range=4.45f;if(l.name=="Lamp_LoftBedside")l.range=3.60f;Record(l);}
        Sync(weather);
    }

    static Transform RailTube(string name,Vector3[] path,float radius,Material material)
    {
        var verts=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var idx=new List<int>();float length=0;const int sides=16;
        for(int i=0;i<path.Length;i++){
            if(i>0)length+=Vector3.Distance(path[i-1],path[i]);
            var axis=(path[Mathf.Min(i+1,path.Length-1)]-path[Mathf.Max(0,i-1)]).normalized;
            var b=Vector3.Cross(axis,Vector3.up);if(b.sqrMagnitude<.0001f)b=Vector3.Cross(axis,Vector3.forward);b.Normalize();var c=Vector3.Cross(axis,b);
            for(int k=0;k<sides;k++){float a=k*Mathf.PI*2/sides;var n=b*Mathf.Cos(a)+c*Mathf.Sin(a);verts.Add(path[i]+radius*n);normals.Add(n);uv.Add(new Vector2(k/(float)sides,length));}
        }
        for(int i=0;i<path.Length-1;i++)for(int k=0;k<sides;k++){int a=i*sides+k,b=i*sides+(k+1)%sides;idx.AddRange(new[]{a,b,a+sides,b,b+sides,a+sides});}
        var mesh=new Mesh{name=name};mesh.SetVertices(verts);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetTriangles(idx,0);mesh.RecalculateTangents();AssetDatabase.CreateAsset(mesh,F+name+".asset");
        var t=New(name,Vector3.zero);t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;return t;
    }
    static void RefitStairRail()
    {
        foreach(var t in original.Where(t=>t&&(t.name=="Stair_WallHandrail"||t.name.StartsWith("Stair_WallBrk"))))Hide(t);
        const float x=-3.297f;var oak=T("Stair_WallHandrail").GetComponent<Renderer>().sharedMaterial;var steel=M("Mat_MetalDark");
        RailTube("ContinuousOakWallRail",new[]{V(-3.389f,1.265f,1.25f),V(x-.024f,1.265f,1.25f),V(x-.006f,1.270f,1.245f),V(x,1.283f,1.232f),
            V(x,3.086f,-.533f),V(x,3.099f,-.555f),V(x,3.102f,-.582f),V(x,3.102f,-.89f),V(x-.010f,3.102f,-.907f),V(x-.032f,3.102f,-.913f),V(-3.389f,3.102f,-.913f)},.023f,oak);
        for(int i=0;i<4;i++){
            float z=new[]{.99f,.396f,-.206f,-.734f}[i];float y=z<-.582f?3.102f:1.283f+(1.232f-z)*(3.086f-1.283f)/(1.232f+.533f);
            var rosette=Shape("RailWallRosette"+i,V(-3.380f,y-.095f,z),V(.063f,.008f,.063f),steel,false,PrimitiveType.Cylinder);
            rosette.transform.rotation=Quaternion.Euler(0,0,90);
            RailTube("RailSupportArm"+i,new[]{V(-3.381f,y-.095f,z),V(x-.033f,y-.095f,z),V(x-.013f,y-.088f,z),V(x,y-.071f,z),V(x,y-.008f,z)},.008f,steel);
            var saddle=Shape("RailSaddle"+i,V(x,y-.020f,z),V(.029f,.011f,.061f),steel);
            saddle.transform.rotation=Quaternion.Euler(z<-.582f?0:45.6f,0,0);
        }
    }


    static void DressVestibule()
    {
        foreach(var t in original.Where(t=>t&&(t.name.StartsWith("Entry_Slipper_")||t.name=="CC0_Entry_Shoes"||t.name=="Entry_ShoeCabinet_NicheLED")))Hide(t);
        var door=M("CabinetOak");var metal=M("Mat_MetalDark");
        for(int i=0;i<2;i++){
            float z=1.70f+.523f*i;
            Shape("ClosedShoeCabinetDoor",V(4.376f,1.157f,z),V(.028f,1.98f,.518f),door);
            Shape("CabinetFingerPull",V(4.357f,1.01f,z+(i==0?.22f:-.22f)),V(.013f,.17f,.017f),metal);
        }
        var mat=Shape("InnerEntryWovenMat",V(3.98f,.0056f,1.064f),V(.98f,.009f,.51f),M("Mat_WovenRug"));
        var frame=Shape("EntryMatBoundEdge",V(3.98f,.0031f,1.064f),V(1.004f,.005f,.534f),M("Mat_WoodDark"));
        var t0=New("FoldedUmbrella",V(4.558f,-.057f,1.332f));t0.rotation=Quaternion.Euler(-5,0,-4);
        var fabric=Surface("UmbrellaCharcoal",new Color(.16f,.22f,.24f),.21f);var verts=new List<Vector3>();var tri=new List<int>();
        float[] yy={.029f,.24f,.53f,.65f},rr={.009f,.048f,.062f,.029f};
        for(int i=0;i<4;i++)for(int j=0;j<24;j++){float ang=j*Mathf.PI/12+i*.095f;float r=rr[i]*(j%2==0?1:.68f);verts.Add(V(r*Mathf.Cos(ang),yy[i],r*Mathf.Sin(ang)));}
        for(int i=0;i<3;i++)for(int j=0;j<24;j++){int a=i*24+j,b=i*24+(j+1)%24;tri.AddRange(new[]{a,a+24,b,b,a+24,b+24});}
        var me=new Mesh{name="FoldedUmbrella"};me.SetVertices(verts);me.SetTriangles(tri,0);me.RecalculateNormals();AssetDatabase.CreateAsset(me,F+"FoldedUmbrella.asset");
        t0.gameObject.AddComponent<MeshFilter>().sharedMesh=me;t0.gameObject.AddComponent<MeshRenderer>().sharedMaterial=fabric;
        var lr=t0.gameObject.AddComponent<LineRenderer>();lr.useWorldSpace=false;lr.widthMultiplier=.018f;lr.sharedMaterial=metal;lr.numCapVertices=4;lr.numCornerVertices=3;
        var path=new List<Vector3>{V(0,0,0),V(0,.753f,0)};for(int i=0;i<=16;i++){float a=Mathf.PI*i/16;path.Add(V(0,.753f+.043f*Mathf.Sin(a),.043f-.043f*Mathf.Cos(a)));}path.Add(V(0,.716f,.086f));lr.positionCount=path.Count;lr.SetPositions(path.ToArray());
    }
    static void ArrayReverseTriangles(Mesh mesh){
        var triangles=mesh.triangles;for(int i=0;i<triangles.Length;i+=3){int tmp=triangles[i];triangles[i]=triangles[i+1];triangles[i+1]=tmp;}
        mesh.triangles=triangles;mesh.RecalculateNormals();
    }
}
}
