using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UdonSharpEditor;
using VRC.Udon;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        const float CampGrade=-.14f;

        // The same grid builds the tent fly, sling seats and spun fire bowl. Reverse faces
        // have independent normals so the tent interior can use the world lighting.
        static Mesh CampSurface(int across,int along,Func<float,float,Vector3> point,bool twoSided=false)
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();
            for(int face=0;face<(twoSided?2:1);face++){
                int start=v.Count;
                for(int j=0;j<=along;j++)for(int i=0;i<=across;i++){
                    float u=i/(float)across,w=j/(float)along;v.Add(point(u,w));uv.Add(new Vector2(u,w));
                    if(i==across||j==along)continue;
                    int a=start+j*(across+1)+i,b=a+across+1;
                    if(face==0)ix.AddRange(new[]{a,b,b+1,a,b+1,a+1});
                    else ix.AddRange(new[]{a,b+1,b,a,a+1,b+1});
                }
            }
            var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(ix,0);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
            return m;
        }

        static Transform CampPart(Transform owner,string label,Mesh mesh,Material surface)
        {
            var child=New(label,owner.position,owner);
            child.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            child.gameObject.AddComponent<MeshRenderer>().sharedMaterial=surface;
            return child;
        }

        static void CampTube(Transform owner,Vector3 from,Vector3 to,float radius,Material surface)
        {
            var part=Detail(owner,"Tube",(from+to)*.5f,V(radius*2,(to-from).magnitude*.5f,radius*2),surface,PrimitiveType.Cylinder);
            part.localRotation=Quaternion.FromToRotation(Vector3.up,to-from);
        }

        static bool FitCourtyardCamp()
        {
            if(root.Find("CourtyardFireBowl"))return false;
            float x0=T("Court_Floor").GetComponent<Renderer>().bounds.max.x,x1=8.535f,z0=1.537f,z1=6.94f;
            var gravel=Shape("CampGravel",V((x0+x1)*.5f,CampGrade-.115f,(z0+z1)*.5f),V(x1-x0,.23f,z1-z0),M("ScannedShoulder"),true);
            gravel.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;

            Hide(T("CC0_GardenShrub_05"));
            foreach(var species in new[]{("CafeLaneSedges",5),("LaneCamelliaHedges",8),("SideMeadow1",7)}){
                var t=T(species.Item1);var f=t.GetComponent<MeshFilter>();var originalMesh=f.sharedMesh;
                var v=originalMesh.vertices.Select(t.TransformPoint).ToArray();int stride=species.Item2;
                if(v.Length%stride!=0)throw new InvalidOperationException(t.name+" vegetation topology");
                var taken=new bool[v.Length/stride];
                for(int n=0;n<v.Length;n++){
                    var p=v[n];if(p.x>=x0-.01f && p.x<=x1+.06f && p.z>=z0 && p.z<=z1)taken[n/stride]=true;
                }
                var mesh=UnityEngine.Object.Instantiate(originalMesh);
                for(int s=0;s<mesh.subMeshCount;s++){
                    var tri=originalMesh.GetTriangles(s);var keep=new List<int>();
                    for(int i=0;i<tri.Length;i+=3)if(!taken[tri[i]/stride]){keep.Add(tri[i]);keep.Add(tri[i+1]);keep.Add(tri[i+2]);}
                    mesh.SetTriangles(keep,s,false);
                }
                mesh.RecalculateBounds();f.sharedMesh=SaveBlockMesh(mesh,"CampClear"+t.name);Record(f);
            }

            var moss=Surface("CampJuniperCanvas",new Color(.33f,.40f,.29f),.13f,0,null,"LinenWeave");
            var sand=Surface("CampOatCanvas",new Color(.71f,.63f,.48f),.15f,0,null,"LinenWeave");
            var seam=Surface("CampBoundEdges",new Color(.196f,.219f,.17f),.16f);
            var pole=M("SpringSatinAlloy");
            CreateCampTent(moss,sand,seam,pole);

            var hearth=V(6.86f,CampGrade,5.61f);
            CreateFireBowl(hearth);
            CreateSlingChair("CampChairWest",V(5.32f,CampGrade,4.79f),hearth,sand,pole);
            CreateSlingChair("CampChairEast",V(8.01f,CampGrade,6.21f),hearth,moss,pole);
            return true;
        }

        static void CreateCampTent(Material fly,Material sand,Material seam,Material pole)
        {
            var tent=New("CourtTunnelTent",V(7.28f,CampGrade,3.32f));
            Vector3 Arch(float u,float v){
                float a=Mathf.PI*u,z=Mathf.Lerp(-1.04f,1.04f,v);
                float fullness=.91f+.09f*Mathf.Sin(Mathf.PI*v),s=Mathf.Sin(a);
                return V(-.95f*Mathf.Cos(a)*fullness,.055f+1.58f*Mathf.Pow(Mathf.Max(0,s),.83f)*fullness
                    -.032f*s*Mathf.Pow(Mathf.Sin(2*Mathf.PI*v),2),z);
            }
            for(int n=0;n<4;n++){
                float lo=n*.25f,hi=lo+.25f;
                CampPart(tent,"Rainfly panel",CampSurface(12,12,(u,v)=>Arch(Mathf.Lerp(lo,hi,u),v),true),n==1||n==2?fly:sand);
            }
            Vector3 FrontEdge(float u,float t){
                var outer=Arch(u,1);var inner=outer;inner.x*=.79f;inner.y=.051f+(outer.y-.055f)*.88f;inner.z+=.038f;
                return Vector3.Lerp(outer,inner,t);
            }
            CampPart(tent,"Door facing",CampSurface(40,1,FrontEdge,true),fly);
            CampPart(tent,"Rear wall",CampSurface(32,6,(u,t)=>{
                var p=Arch(u,0);p.y=Mathf.Lerp(.045f,p.y,t);p.z+=.025f*(1-t);return p;
            },true),sand);
            for(int j=0;j<3;j++){
                float v=j*.5f;
                for(int i=0;i<28;i++){
                    Vector3 End(int k){var p=Arch(k/28f,v);p.x*=1.008f;p.y+=.013f;return p;}
                    CampTube(tent,End(i),End(i+1),.010f,pole);
                }
            }
            // Corded seams and an open zip follow the fabric, including the visible threshold.
            for(int i=0;i<28;i++)CampTube(tent,FrontEdge(i/28f,1),FrontEdge((i+1)/28f,1),.008f,seam);
            foreach(float u in new[]{.25f,.75f})for(int i=0;i<10;i++)CampTube(tent,Arch(u,i/10f)+Vector3.up*.006f,Arch(u,(i+1)/10f)+Vector3.up*.006f,.005f,seam);
            var dark=M("Mat_MetalDark");
            foreach(int side in new[]{-1,1}){
                foreach(float z in new[]{-.97f,.91f}){
                    Vector3 eye=V(side*.84f,.094f,z),pin=V(side*.997f,.021f,z+Mathf.Sign(z)*.092f);
                    CampTube(tent,eye,pin,.006f,sand);CampTube(tent,pin,pin+V(.016f,.061f,-.012f),.007f,dark);
                }
                var lower=FrontEdge(side<0?.10f:.90f,1);
                var upper=FrontEdge(side<0?.24f:.76f,1);
                CampTube(tent,lower,upper,.052f,sand);
                for(int k=1;k<=2;k++){var p=Vector3.Lerp(lower,upper,k/3f);var d=(upper-lower).normalized*.011f;CampTube(tent,p-d,p+d,.054f,seam);}
            }
            Detail(tent,"Sewn groundsheet",V(0,.025f,0),V(1.65f,.046f,2.06f),seam);
            Detail(tent,"Woven sleeping mat",V(0,.063f,-.04f),V(1.38f,.048f,1.76f),M("RidgeFlatweave"));
            foreach(float x in new[]{-.34f,.34f}){
                var pillow=Detail(tent,"Bedroll",V(x,.134f,-.67f),V(.52f,.145f,.31f),sand,PrimitiveType.Sphere);
                pillow.localRotation=Quaternion.Euler(0,x*11,0);
            }
            BakeDetailGroup(tent);
            var shell=CampSurface(20,4,Arch,true);
            tent.gameObject.AddComponent<MeshCollider>().sharedMesh=SaveBlockMesh(shell,"CourtTentFlyCollision");
        }

        // A split face, broken bark facets and offset ends keep the wood legible up close.
        static void SplitFirewood(Transform fire,Vector3 start,Vector3 end,int index,Material bark,Material charred,Material wood)
        {
            Vector3 axis=(end-start).normalized;
            Vector3 side=Vector3.Cross(axis,Vector3.up).normalized;
            Vector3 up=Vector3.Cross(side,axis);
            var ring=new[]{new Vector2(-.055f,-.023f),new Vector2(.052f,-.021f),new Vector2(.056f,.012f),
                new Vector2(.036f,.041f),new Vector2(.009f,.052f),new Vector2(-.026f,.045f),new Vector2(-.052f,.023f)};
            Vector3 Edge(int k,bool far){
                float width=far?.87f:1f;
                var p=ring[k];float cut=.008f*Mathf.Sin(k*1.67f+index+(far?1:0));
                return (far?end:start)+(side*p.x+up*p.y)*width+axis*cut;
            }
            for(int k=0;k<ring.Length;k++){
                int next=(k+1)%ring.Length;var a=Edge(k,false);var b=Edge(next,false);var c=Edge(k,true);var d=Edge(next,true);
                CampPart(fire,"Split log",CampSurface(1,1,(u,v)=>Vector3.Lerp(Vector3.Lerp(a,b,u),Vector3.Lerp(c,d,u),v),true),
                    k==0?wood:(k+index)%3==0?bark:charred);
                foreach(bool far in new[]{false,true}){
                    var center=far?end:start;var l=Edge(k,far);var r=Edge(next,far);
                    CampPart(fire,"End grain",CampSurface(1,1,(u,v)=>Vector3.Lerp(center,Vector3.Lerp(l,r,u),v),true),wood);
                }
            }
        }

        static void CreateFireBowl(Vector3 position)
        {
            var fire=New("CourtyardFireBowl",position);
            var dark=Surface("CampBlackenedSteel",new Color(.14f,.145f,.147f),.39f,.64f);
            var basalt=M("ScannedPavement");var joint=M("SpringJoint");
            var coals=Surface("CampChar",new Color(.14f,.112f,.091f),.08f);
            var core=M("Mat_WoodDark");var bark=M("SpringTimber");
            Vector3 Polar(float a,float r,float y)=>V(r*Mathf.Cos(a),y,r*Mathf.Sin(a));
            const int stones=11;
            Detail(fire,"Stone bed",V(0,.008f,0),V(1.29f,.009f,1.29f),joint,PrimitiveType.Cylinder);
            for(int i=0;i<stones;i++){
                float a=(i+.016f)*2*Mathf.PI/stones,b=(i+.984f)*2*Mathf.PI/stones;
                CampPart(fire,"Cut basalt",CampSurface(3,1,(u,v)=>Polar(Mathf.Lerp(a,b,u),Mathf.Lerp(.645f,.265f,v),.024f)),basalt);
            }
            var profile=new[]{new Vector2(.079f,.262f),new Vector2(.165f,.275f),new Vector2(.294f,.348f),new Vector2(.359f,.438f),
                new Vector2(.363f,.454f),new Vector2(.351f,.460f),new Vector2(.343f,.446f),new Vector2(.279f,.366f),new Vector2(.159f,.299f),new Vector2(.011f,.295f)};
            for(int j=1;j<profile.Length;j++){
                var first=profile[j-1];var last=profile[j];
                CampPart(fire,"Spun steel",CampSurface(48,1,(u,t)=>{var p=Vector2.Lerp(first,last,t);return Polar(u*2*Mathf.PI,p.x,p.y);},true),dark);
            }
            for(int i=0;i<3;i++){
                float a=i*2*Mathf.PI/3+.21f;
                CampTube(fire,Polar(a,.22f,.025f),Polar(a,.147f,.282f),.017f,dark);
                CampTube(fire,Polar(a,.22f,.115f),Polar(a+2*Mathf.PI/3,.22f,.115f),.009f,dark);
            }
            for(int i=0;i<5;i++){
                float a=.4f+i*1.16f;
                var p=Polar(a,.20f,.373f+(i%2)*.032f);var q=Polar(a+2.71f,.218f,.425f+(i%3)*.019f);
                SplitFirewood(fire,p,q,i,bark,coals,core);
            }
            BakeDetailGroup(fire);
            var burning=New("HearthFlameAndGlow",position,fire);
            var shader=Shader.Find("Jeju/Courtyard Flame");
            var firelight=M("CampFlame");
            if(!firelight){firelight=new Material(shader);AssetDatabase.CreateAsset(firelight,F+"CampFlame.mat");}
            var ember=Surface("CampEmber",new Color(.48f,.118f,.015f),.16f);
            ember.EnableKeyword("_EMISSION");ember.SetColor("_EmissionColor",new Color(.86f,.12f,.018f));Record(ember);
            for(int i=0;i<18;i++){
                float a=i*2.4f,r=.18f*Mathf.Sqrt(i/18f);
                Detail(burning,"Ember",Polar(a,r,.366f+(i%4)*.006f),V(.059f,.03f,.050f),ember,PrimitiveType.Sphere);
            }
            BakeDetailGroup(burning);
            var tongues=new List<CombineInstance>();
            for(int i=0;i<14;i++){
                float phase=i*2.40f,r=.168f*Mathf.Sqrt(i/14f),height=.18f+.21f*(1-r/.22f)+.052f*Mathf.Sin(phase);
                var basePoint=Polar(phase,r,.375f);
                var mesh=CampSurface(12,8,(u,v)=>{
                    float rad=(.049f+.014f*Mathf.Cos(phase))*Mathf.Lerp(.7f,1,Mathf.Sin(v*Mathf.PI))*Mathf.Pow(1-v,.75f);
                    return basePoint+Polar(u*2*Mathf.PI,rad,v*height)+V(.035f*v*v*Mathf.Sin(phase),0,.04f*v*v*Mathf.Cos(phase));
                });
                mesh.colors=Enumerable.Repeat(new Color((i*.618f)%1,1,1,1),mesh.vertexCount).ToArray();
                tongues.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.identity});
            }
            var flames=new Mesh();flames.CombineMeshes(tongues.ToArray());var bounds=flames.bounds;bounds.Expand(.19f);flames.bounds=bounds;
            foreach(var part in tongues)UnityEngine.Object.DestroyImmediate(part.mesh);
            var flame=CampPart(burning,"Moving flames",SaveBlockMesh(flames,"CourtyardFlames"),firelight);
            flame.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            var lamp=New("Fire glow",position+Vector3.up*.59f,burning).gameObject.AddComponent<Light>();
            lamp.type=LightType.Point;lamp.range=3.1f;lamp.intensity=1.12f;lamp.color=new Color(1,.53f,.24f);lamp.shadows=LightShadows.None;
            lamp.cullingMask=~((1<<9)|(1<<10)|(1<<18));
            var sound=New("Local crackle",position+Vector3.up*.38f,fire).gameObject.AddComponent<AudioSource>();
            sound.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(F+"CourtFireCrackle.wav");sound.loop=true;sound.playOnAwake=false;
            sound.spatialBlend=1;sound.volume=.42f;sound.minDistance=.7f;sound.maxDistance=4.1f;sound.rolloffMode=AudioRolloffMode.Linear;sound.dopplerLevel=0;
            var col=fire.gameObject.AddComponent<CapsuleCollider>();col.radius=.35f;col.height=.71f;col.center=V(0,.36f,0);
            var toggle=fire.gameObject.AddUdonSharpComponent<JejuCourtyardFire>();toggle.burning=burning.gameObject;toggle.crackle=sound;toggle.InteractionText="장작불 끄기";Sync(toggle);
            var backing=UdonSharpEditorUtility.GetBackingUdonBehaviour(toggle);backing.proximity=2.1f;Record(backing);
        }

        static void CreateSlingChair(string id,Vector3 position,Vector3 hearth,Material fabric,Material poles)
        {
            var chair=New(id,position);
            chair.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(hearth-position,Vector3.up));
            const float w=.281f;
            Vector3 Sling(float u,float v){
                float x=(u*2-1)*w;
                float y=v<.55f?Mathf.Lerp(.37f,.32f,v/.55f):Mathf.Lerp(.32f,.755f,(v-.55f)/.45f);
                float z=v<.55f?Mathf.Lerp(.247f,-.15f,v/.55f):Mathf.Lerp(-.15f,-.288f,(v-.55f)/.45f);
                return V(x,y-.054f*Mathf.Sin(u*Mathf.PI)*Mathf.Sin(v*Mathf.PI),z);
            }
            CampPart(chair,"Canvas sling",CampSurface(12,16,Sling,true),fabric);
            foreach(int side in new[]{-1,1}){
                float x=w*side;
                CampTube(chair,V(x,.022f,.255f),V(x,.75f,-.284f),.012f,poles);
                CampTube(chair,V(x,.022f,-.275f),V(x,.369f,.245f),.013f,poles);
                CampTube(chair,V(x,.391f,.183f),V(x,.51f,.07f),.011f,poles);
                Beam(chair,V(x,.507f,.181f),V(x,.512f,-.217f),.045f,.024f,M("SpringTimber"));
                for(int i=0;i<8;i++)CampTube(chair,Sling(side<0?0:1,i/8f),Sling(side<0?0:1,(i+1)/8f),.009f,M("CampBoundEdges"));
                foreach(float z in new[]{-.275f,.255f})Detail(chair,"Foot",V(x,.017f,z),V(.052f,.032f,.053f),M("Mat_MetalDark"));
            }
            CampTube(chair,V(-w,.37f,.246f),V(w,.37f,.246f),.011f,poles);
            CampTube(chair,V(-w,.75f,-.285f),V(w,.75f,-.285f),.011f,poles);
            BakeDetailGroup(chair);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Packages/com.vrchat.worlds/Samples/UdonExampleScene/Prefabs/VRCChair/VRCChair3.prefab");
            var obj=UnityEngine.Object.Instantiate(prefab,chair);obj.name="Sit by the fire";
            obj.transform.localRotation=Quaternion.identity;obj.transform.localPosition=V(0,.333f,-.035f);
            obj.transform.Find("VRC_chair_udon").gameObject.SetActive(false);
            obj.transform.Find("Exit").localPosition=V(-.55f,-.322f,.04f);
            var hit=obj.GetComponent<BoxCollider>();hit.center=V(0,.075f,0);hit.size=V(.55f,.40f,.53f);
            var udon=obj.GetComponent<UdonBehaviour>();udon.InteractionText="불멍 의자에 앉기";udon.proximity=1.65f;Record(udon);
        }
    }
}
