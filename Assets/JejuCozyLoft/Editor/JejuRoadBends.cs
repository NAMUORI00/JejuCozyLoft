using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using O=UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
 public static partial class JejuGuestLayout
 {
    sealed partial class Croft
    {
        // Carry the exact crown and two footways at each end of Seolchon into
        // the low saddle. Positive lateral distance points toward the uplands.
        sealed class Bend {
            public readonly int sign;
            readonly Vector3 start;
            readonly float phase,radius,incline;
            readonly float startAngle,arc;
            public readonly float adjustment;
            public readonly float passage;
            public readonly Vector3[] line=new Vector3[105];
            public Bend(int side,Vector3 south,Vector3 north){
                sign=side;
                var levels=new StreetLevel();
                adjustment=levels.Shift(south);
                north.y+=levels.Shift(north);south.y+=adjustment;
                start=(south+north)*.5f;
                var n=north-south;incline=n.y/6.44f;
                startAngle=Atan2(-sign*n.x,n.z);
                radius=side==1?18.30f:18.74f;
                phase=side<0?.013f:.002f;
                arc=radius*(.5f*PI-startAngle);
                passage=side<0?33.5f:34f;
                for(int i=0;i<line.Length;i++)line[i]=Place(i*.5f,0);
                if((Place(0,-3.22f)-south).magnitude>.015f||(Place(0,3.22f)-north).magnitude>.015f)
                    throw new Exception("Lane mouth "+side+" "+Place(0,-3.22f)+" vs "+south);
            }
            public Vector3 Across(float d){
                float a=Min(.5f*PI,startAngle+d/radius);
                return V(-sign*Sin(a),0,Cos(a));
            }
            public Vector3 Along(float d){
                var n=Across(d);return V(n.z*sign,0,-n.x*sign);
            }
            public Vector3 Place(float distance,float across){
                float angle=startAngle+Min(distance,arc)/radius;
                float eastward=radius*(Sin(angle)-Sin(startAngle));
                float uphill=radius*(Cos(startAngle)-Cos(angle))+Max(0,distance-arc);
                float rise=sign<0?.088f:.058f;
                float ramp=Max(0,distance);
                float grade=phase*ramp+(rise-phase)*(ramp-7.3f*(1-Exp(-ramp/7.3f)));
                float cant=Lerp(incline,.012f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,18f,distance)));
                return start+V(sign*eastward,grade+cant*across,uphill)+Across(distance)*across;
            }
            public float Project(Vector3 p,out float distance){
                float closest=1e6f;
                distance=0;
                int selected=0;
                for(int i=0;i<line.Length;i++){
                    float dx=p.x-line[i].x,dz=p.z-line[i].z;
                    float r=dx*dx+dz*dz;
                    if(r<closest){closest=r;selected=i;}
                }
                distance=selected*.5f;
                float along=Vector3.Dot(Along(distance),p-line[selected]);
                distance+=along;
                return Vector3.Dot(p-Place(distance,0),Across(distance));
            }
        }
        Bend eastPass,westPass;
        Bend Pass(Vector3 p)=>p.x<0?westPass:eastPass;
        readonly VillageSurface asphalt=new VillageSurface(),streetLamps=new VillageSurface();
        Headlands.TopPatch mainRoad,continuation,western,eastern,fields;
        void CutRoad(string node,string label){
            Transform t=T(node);
            var mf=t.GetComponent<MeshFilter>();var old=mf.sharedMesh;
            var m=O.Instantiate(old);
            var v=m.vertices;int changed=0;
            for(int i=0;i<v.Length;i++){
                var p=t.TransformPoint(v[i]);
                if(Abs(p.x)<84.72f||Abs(p.x)>119||p.z<16||p.z>79)continue;
                var turn=Pass(p);float cross=turn.Project(p,out float d);
                if(d< -2.74f||d>55f||Abs(cross)>10.25f)continue;
                float deck=turn.Place(d,cross).y;
                float rounding=SmoothStep(0,1,InverseLerp(6.71f,10.21f,Abs(cross)));
                float shoulder=SmoothStep(0,1,InverseLerp(-2.72f,-.05f,d));
                float clearance=Lerp(.688f,1.17f,SmoothStep(0,1,InverseLerp(21,45,d)));
                float goal=Lerp(p.y,Min(p.y,deck-clearance),shoulder*(1-rounding));
                if(p.y-goal<.0001f)continue;
                p.y=goal;v[i]=t.InverseTransformPoint(p);changed++;
            }
            Debug.Log("CURVE GRADE "+label+" lowered="+changed);
            if(changed==0){O.DestroyImmediate(m);return;}
            m.name=label;m.vertices=v;m.RecalculateNormals();m.RecalculateBounds();
            mf.sharedMesh=IslandDrive.Save(m,F+label+".asset");Record(mf);
            foreach(var collider in t.GetComponents<MeshCollider>())if(collider.sharedMesh==old){
                collider.sharedMesh=mf.sharedMesh;Record(collider);
            }
        }
        float Terrain(Vector3 p){
            float top=north.Height(p.x,p.z,-20);
            top=fields.Height(p.x,p.z,top);
            return (p.x<0?western:eastern).Height(p.x,p.z,top);
        }
        void Lay(Bend b){
            Vector3 Edge(float d,int side)=>b.Place(d,side*3.22f)+up*.116f;
            Vector3 Outer(float d,int side)=>Edge(d,side)+b.Across(d)*(side<0?-1.88f:2.08f)+up*((side<0?-.028f:.073f)+side*b.adjustment*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,8.5f,d))));
            float baseU=b.sign>0?175.83f:0;
            var metal=Dye(0x575B56);
            var basalt=Dye(0x4C4B46,12);var slate=Dye(0x868176,0);
            var rail=Dye(0x878E89);var gold=Dye(0xEAB448,1);
            var reflector=Dye(0xE4DFCC,9);
            for(int j=0;j<103;j++){
                float s=j*.5f,e=(j+1)*.5f;
                float a=baseU+s*b.sign,c=baseU+e*b.sign;
                asphalt.Strip(b.Place(s,-3.22f),b.Place(s,3.22f),b.Place(e,-3.22f),b.Place(e,3.22f),VillageSurface.Main,a,c,-3.22f,3.22f);
                foreach(int side in new[]{-1,1}){
                    Vector3 pa=Outer(s,side),pc=Outer(e,side),outward=b.Across(s)*side;
                    float width=side<0?1.88f:2.08f;
                    asphalt.Curb(Edge(s,side),pa,Edge(e,side),pc,a,c,width,VillageSurface.Town);
                    // Keep the old curb section. Continue a stone-faced fill down
                    // to local soil, even where the valley falls below the crossing.
                    Panel(pa-up*.701f,pc-up*.701f,pc-up*4.21f,pa-up*4.21f,outward,basalt);
                    if(j>=1&&s<b.passage){
                        var next=b.Across(e)*side;
                        Vector3 u=pa+outward*.083f,v=pc+next*.083f;
                        float h=side==1?.67f:.407f;
                        var rise=h*up;
                        Panel(u-up*.16f,v-up*.16f,v+rise,u+rise,-outward,basalt);
                        Panel(u+rise,v+rise,v+rise+next*.26f,u+rise+outward*.26f,up,slate);
                        Panel(u+outward*.26f+rise,v+next*.26f+rise,v+next*.26f-up*1.11f,u+outward*.26f-up*1.11f,outward,basalt);
                        if(side<0){
                            Vector3 oa=pa+outward*.04f,oc=pc+next*.04f;
                            Rail(oa+up*.736f,oc+up*.736f,up,.118f,.21f,rail);
                            if(j%4==1){
                                Rail(oa+up*.342f,oa+up*.932f,outward,.091f,.085f,metal);
                                Rail(oa+up*.832f-outward*.039f,oa+up*.938f-outward*.039f,outward,.099f,.051f,j%8==1?gold:reflector);
                            }
                        }
                        if(side==1&&j%20==12)streetLamps.Lamp(pa-outward*.324f,-outward,5.03f);
                    }
                }
            }
            UnderTrees(b);
        }
        // Short covered section where the grade continues into the ridge. The
        // last bus axle disappears only after it has cleared the turn.
        void UnderTrees(Bend b){
            float s=b.passage;
            var lime=Dye(0x928D80,11);var slate=Dye(0x585854,12);
            var dark=Dye(0x181919,11);var shell=Dye(0x514F4A,12);
            Vector3 Arch(float d,float t,float radius){
                return b.Place(d,(radius+2.94f)*Sin(t))+up*(3.25f+radius*Cos(t));
            }
            // The rough grassy berm covers the crown of the cut.
            Vector3 Soil(float d,float k){
                var p=b.Place(d,k);
                float mound=6.634f+.48f*Sin(.67f*k+.38f*d)+.20f*Cos(.71f*d+.24f*k);
                float fade=SmoothStep(0,1,InverseLerp(5.71f,12.18f,Abs(k)));
                float toe=SmoothStep(0,1,InverseLerp(s+.15f,s-2.25f,d));
                float baseline=Terrain(p);
                p.y=Lerp(p.y+mound,baseline-.33f,Max(fade,toe));
                return p;
            }
            float front=s+.58f;
            foreach(int side in new[]{-1,1})for(int i=0;i<4;i++){
                float at=s+1.21f+i*4.6f;
                var high=b.Place(at,side*4.72f)+up*4.239f;
                Rail(high-b.Along(s)*.498f,high+b.Along(s)*.498f,up,.198f,.129f,Dye(0x53514A,1));
                Rail(high-b.Along(s)*.427f-up*.078f,high+b.Along(s)*.427f-up*.078f,up,.173f,.049f,Dye(0xDBC58A,14));
                streetLamps.lamps.Add(high-b.Across(s)*side*1.92f);
                var p=b.Place(at,side*5.417f);
                Rail(p+up*.764f,p+up*.972f,b.Across(s),.159f,.106f,Dye(0xBA854E,14));
            }
            for(int j=0;j<20;j++){
                float d=front+j*.98f;
                for(int i=-11;i<11;i++){
                    float k=i*1.15f;
                    Panel(Soil(d,k),Soil(d,k+1.15f),Soil(d+.98f,k+1.15f),Soil(d+.98f,k),up,Dye(0x52613F,13,R(.91f,1.06f)));
                }
            }
            for(int j=0;j<20;j++){
                float theta0=-PI*.5f+j*PI/20f,theta1=theta0+PI/20;
                Vector3 x=Arch(s,theta0,2.52f),y=Arch(s,theta1,2.52f);
                var back=-b.Along(s);
                var a=Arch(s,theta0,3.06f);var c=Arch(s,theta1,3.06f);
                Panel(x,y,c,a,back,lime);
                Panel(x,Arch(51,theta0,2.52f),Arch(51,theta1,2.52f),y,-up,dark);
                Panel(a,c,c-back*.77f,a-back*.77f,up,lime);
                float cross0=6*Sin(theta0),cross1=6*Sin(theta1);
                Panel(a-back*.25f,c-back*.25f,Soil(front,cross1),Soil(front,cross0),back,slate);
                Tri(Arch(50.9f,theta0,2.52f),Arch(50.9f,theta1,2.52f),b.Place(50.9f,0)+up*2,inkStone,back);
            }
            foreach(int side in new[]{-1,1}){
                Vector3 a=b.Place(s,5.46f*side),c=b.Place(s,6*side);
                Panel(a-up*.32f,c-up*.32f,c+up*3.25f,a+up*3.25f,-b.Along(s),lime);
                var z=b.Place(51f,5.46f*side);
                Panel(a-up*.25f,z-up*.25f,z+up*3.25f,a+up*3.25f,-b.Across(s)*side,dark);
                Rail(a+up*.238f-b.Along(s)*.033f,a+up*1.12f-b.Along(s)*.033f,b.Along(s),.087f,.087f,Dye(0xD8B06A,9));
                for(int j=0;j<6;j++){
                    float u=side*(6+j*1.15f);
                    var p=Soil(front,u);var q=Soil(front,u+side*1.15f);
                    Panel(p,q,q-up*10,p-up*10,-b.Along(s),shell);
                }
            }
            Panel(b.Place(50.9f,-5.5f)-up*.25f,b.Place(50.9f,5.5f)-up*.25f,b.Place(50.9f,5.5f)+up*3.3f,b.Place(50.9f,-5.5f)+up*3.3f,-b.Along(s),inkStone);
        }
        readonly Color32 inkStone=Dye(0x0B0C0F,11);

        const int Reach=128;
        Vector3 Waypoint(float station,float displacement){
            float bend=Abs(station)-87.5f;
            var turn=station<0?westPass:eastPass;
            if(bend>=0)return turn.Place(bend,displacement);
            // Parametrise by road station, then offset across its crown. The
            // reference does not skew on the join between the new and old mesh.
            var centre=V(station,0,28.6f+2.15f*Sin(.044f*station));
            Vector3 normal=V(-.0946f*Cos(.044f*station),0,1).normalized;
            normal=Vector3.Lerp(Vector3.forward,normal,SmoothStep(0,1,InverseLerp(26,62,Abs(station)))).normalized;
            var p=centre+displacement*normal;
            var endpoint=turn.Place(0,displacement);
            Vector3 tail=endpoint+turn.Along(0)*bend;
            return Vector3.Lerp(p,tail,SmoothStep(0,1,InverseLerp(-1.8f,0,bend)));
        }
        float Wheel(Vector3 v){
            float y=mainRoad.Height(v.x,v.z,-22);
            if(Abs(v.x)>86)y=continuation.Height(v.x,v.z,y);
            if(y< -2.21f||y>7.3f)throw new Exception("Missing road at "+v+" y="+y);
            return y;
        }
        void Track(bool bus,JejuTimeWeatherController wx){
            int count=Reach*2+1;
            var path=new Vector3[count];var tilt=new Quaternion[count];
            float offset=bus?1.65f:-1.6f;
            float back=bus?-2.49f:-1.198f*1.225f;
            float front=bus?2.86f:1.198f*1.225f;
            float tread=bus?1.098f:.731f*1.121f;
            float lowest=bus?.016f:.00218f;
            float worst=0,roll=0,least=1000,maxSpeed=0;
            for(int j=0;j<count;j++){
                float station=j-Reach;
                var p=Waypoint(station,offset);p.y=0;
                var forward=Waypoint(station+.27f,offset)-Waypoint(station-.27f,offset);
                forward.y=0;forward=forward.normalized*(bus?-1:1);
                Vector3 right=Vector3.Cross(up,forward);
                float tyre(float u,float v)=>Wheel(p+right*u+forward*v);
                float a=tyre(-tread,back),b=tyre(tread,back),c=tyre(-tread,front),d=tyre(tread,front);
                float rise=((c+d)-(a+b))*.5f/(front-back);
                float camber=((d+b)-(a+c))*.25f/tread;
                var axis=forward+up*rise;
                var normal=Vector3.Cross(axis,right+up*camber);
                var rotation=Quaternion.LookRotation(axis,normal);
                p.y=(a+b)*.5f-rise*back-lowest;
                path[j]=p;tilt[j]=rotation;
                foreach(float u in new[]{-tread,tread})foreach(float v in new[]{back,front}){
                    Vector3 at=p+rotation*V(u,lowest,v);
                    worst=Max(worst,Abs(Wheel(at)-at.y));
                    roll=Max(roll,Abs(camber));
                }
                if(j>0){float change=Vector3.Distance(path[j-1],p);least=Min(least,change);maxSpeed=Max(maxSpeed,change);}
            }
            Debug.Log("BACK LANE "+(bus?"coach":"car")+" contact="+worst+" crossfall="+roll+" steps="+least+".."+maxSpeed);
            if(least<.81f||maxSpeed>1.27f||worst>.126f)throw new Exception("Back lane suspension "+worst);
            if(bus){wx.coachRoute=path;wx.coachRoll=tilt;}
            else {wx.villageRoute=path;wx.villageRoll=tilt;}
        }
        void Passes(JejuTimeWeatherController wx){
            var mark=T("CrossVillageRoad");
            var v=mark.GetComponent<MeshFilter>().sharedMesh.vertices.Select(mark.TransformPoint).ToArray();
            westPass=new Bend(-1,v[1],v[0]);
            eastPass=new Bend(1,v[399],v[398]);
            CutRoad("Inland_Hallasan","Northern switchbacks");
            CutRoad("Jeju_Hillside_Terrain","East cutting along the ridge");
            CutRoad("WesternHamlets","Windward fold");
            CutRoad("EasternHamlets","Low pass over the cove");
            north=new Headlands.TopPatch(T("Inland_Hallasan"));
            western=new Headlands.TopPatch(T("WesternHamlets"));
            eastern=new Headlands.TopPatch(T("EasternHamlets"));
            fields=new Headlands.TopPatch(T("Jeju_Hillside_Terrain"));
            int thinned=0;
            foreach(string name in new[]{"Western pine glens","Eastern camellia glens"}){
                thinned+=Retire(name,(b,k)=>{
                    Vector3 p=b.center;
                    if(Abs(p.x)<81||Abs(p.x)>124||p.z<12||p.z>78)return false;
                    float span=Abs(Pass(p).Project(p,out float d));
                    return d> -3&&d<55&&span<Max(8.7f+.26f*Max(b.size.x,b.size.z),d>31?13.86f:0);
                });
            }
            Begin();Lay(westPass);Lay(eastPass);Save("Basalt road cuttings",false);
            var mat=T("Seolchon lanes").GetComponent<MeshRenderer>().sharedMaterial;
            var paving=new Material(mat){name="Shaded curve paving"};
            if(!paving.HasProperty("_Cutting"))throw new Exception("Pass shadow shader");
            paving.SetFloat("_Cutting",1);
            var shaded=IslandDrive.Save(paving,F+paving.name+".mat");
            wx.outdoorWeatherMaterials=wx.outdoorWeatherMaterials.Append(shaded).Distinct().ToArray();
            wx.villageSurfaces=wx.villageSurfaces.Append(shaded).Distinct().ToArray();
            var road=asphalt.Build("Hillside turning lanes",F,parent,shaded,streetLamps.lamps);
            var deck=road.GetComponent<MeshFilter>().sharedMesh;
            var roadVerts=deck.vertices;var tint=deck.colors;
            for(int i=0;i<tint.Length;i++){
                var turn=Pass(roadVerts[i]);
                turn.Project(roadVerts[i],out float metres);
                tint[i].a=Lerp(1f,.007f,SmoothStep(0,1,InverseLerp(turn.passage-1.83f,turn.passage+6.72f,metres)));
            }
            deck.colors=tint;Record(deck);UnityEditor.AssetDatabase.SaveAssetIfDirty(deck);
            var lamps=streetLamps.Build("Last lights before the pass",F,parent,mat,streetLamps.lamps);
            road.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            lamps.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            mainRoad=new Headlands.TopPatch(T("Seolchon lanes"));continuation=new Headlands.TopPatch(road);
            Track(true,wx);Track(false,wx);Sync(wx);
            Debug.Log("TURNING PASSES clear foliage="+thinned+" lit turns="+streetLamps.lamps.Count);
            var seeds=new List<Vector4>();
            foreach(var b in new[]{westPass,eastPass}){
                for(int j=0;j<172;j++){
                    float d=R(-3f,33.7f);float w=R(6.4f,13.4f)*(j%3==1?-1:1);
                    var p=b.Place(d,w);float h=Terrain(p);
                    if(h< -1.55f||p.z<19||Abs(p.x)<82||p.z>64)continue;
                    float cross=Abs(b.Project(p,out float travel));
                    if(cross<6.31f||travel< -5||travel>33.5f)continue;
                    float height=Min(R(1.85f,5.95f),1.58f*(cross-5.73f));
                    seeds.Add(new Vector4(p.x,h,p.z,height));
                }
            }
            new Headlands().Screens(seeds,parent,wx.islandWoodland);
        }
    }
    sealed partial class Headlands
    {
        public void Screens(List<Vector4> sites,Transform under,Material mat){
            foreach(var p in sites)Plant(p.x,p.z,p.w,p.w*R(.821f,1.14f),R(-1.51f,1.55f),p.w>3.2f&&R(0,1)<.53f,p.w>2.8f,p.y);
            var m=new Mesh{name="Near the road bend"};
            m.SetVertices(leaves);m.SetUVs(0,sheet);m.SetUVs(1,windAxis);
            m.SetColors(tints);m.SetTriangles(fans,0);
            var b=m.bounds;b.Expand(.36f);m.bounds=b;
            var model=IslandDrive.Model(m.name,under,IslandDrive.Save(m,F+m.name+".asset"),mat);
            model.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        }
    }
 }
}
