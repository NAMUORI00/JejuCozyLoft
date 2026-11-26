using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UdonSharpEditor;
using VRC.SDKBase;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        const float CampGrade=-.14f;

        // The same grid builds the tent fly and spun fire bowl. Reverse faces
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
            bool changed = false;
            if (!root.Find("CampGravel"))
            {
                LayCampGravel();
                changed = true;
            }
            var fire = root.Find("CourtyardFireBowl");
            if (!fire)
            {
                CreateFireBowl(V(6.86f,CampGrade,5.61f));
                fire = root.Find("CourtyardFireBowl");
                changed = true;
            }
            var obsolete = new[] { "CampChairWest", "CampChairEast", "CourtTunnelTent" }
                .Select(n => root.Find(n)).Where(t => t).ToArray();
            if (obsolete.Length > 0)
            {
                var descriptor = root.gameObject.scene.GetRootGameObjects()
                    .SelectMany(o => o.GetComponentsInChildren<VRC_SceneDescriptor>(true)).Single();
                descriptor.NetworkIDCollection.RemoveAll(pair => pair.gameObject &&
                    obsolete.Any(t => pair.gameObject.transform.IsChildOf(t)));
                Record(descriptor);
                foreach (var item in obsolete) UnityEngine.Object.DestroyImmediate(item.gameObject);
                changed = true;
            }
            if (!root.Find("CourtCanvasShelter"))
            {
                CreateCampShelter();
                changed = true;
            }
            if (!root.Find("CourtyardLookingGlass"))
            {
                PlaceCampMirror();
                changed = true;
            }
            if (!fire.GetComponentInChildren<VRC.SDK3.Components.VRCSpatialAudioSource>())
            {
                TuneCampAudio(fire);
                changed = true;
            }
            return changed;
        }

        static void LayCampGravel()
        {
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

        }

        static void CreateCampShelter()
        {
            var tent = New("CourtCanvasShelter", V(6.89f, CampGrade, 3.22f));
            var canvas = Surface("CampOatCanvas",new Color(.71f,.63f,.48f),.15f,0,null,"LinenWeave");
            var fly = Surface("CampJuniperCanvas",new Color(.33f,.40f,.29f),.13f,0,null,"LinenWeave");
            var edging = Surface("CampBoundEdges",new Color(.196f,.219f,.17f),.16f);
            var alloy = M("SpringSatinAlloy");
            var timber = M("SpringTimber");
            float sill = T("KitchenCourtInteriorSill").GetComponent<Renderer>().bounds.min.y;
            float ridge = Mathf.Min(1.24f, sill - CampGrade - .14f);
            const float halfWidth = 1.30f, halfDepth = 1.09f, eave = .92f;
            var shell = new List<CombineInstance>();

            // The rear and side walls share the eaves with the fly. Leave the complete front bay open.
            void CanvasPanel(string label, int u, int v, Func<float,float,Vector3> surface, Material material)
            {
                CampPart(tent, label, CampSurface(u, v, surface, true), material);
                shell.Add(new CombineInstance { mesh = CampSurface(u, v, surface), transform = Matrix4x4.identity });
            }
            for (int side = -1; side <= 1; side += 2)
            {
                int sign = side;
                Vector3 Roof(float u, float v)
                {
                    float sag = .022f * Mathf.Sin(Mathf.PI * u) * Mathf.Sin(Mathf.PI * v);
                    return V(sign * u * (halfWidth + .057f), Mathf.Lerp(ridge, eave - .015f, u) - sag,
                        Mathf.Lerp(-halfDepth - .058f, halfDepth + .058f, v));
                }
                CanvasPanel("Tensioned fly", 9, 10, Roof, fly);
                Vector3 Wall(float u, float v)
                {
                    return V(sign * (Mathf.Lerp(halfWidth, halfWidth - .015f, v) - .017f * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI)),
                        Mathf.Lerp(.035f, eave, v), Mathf.Lerp(-halfDepth, halfDepth, u));
                }
                void WallPatch(float u0,float u1,float v0,float v1)
                {
                    CanvasPanel("Side wall",5,3,(u,v)=>Wall(Mathf.Lerp(u0,u1,u),Mathf.Lerp(v0,v1,v)),canvas);
                }
                WallPatch(0,1,0,.52f);
                WallPatch(0,1,.80f,1);
                WallPatch(0,.21f,.52f,.80f);
                WallPatch(.65f,1,.52f,.80f);
                foreach (float u in new[]{ .21f,.65f })
                    CampTube(tent,Wall(u,.52f),Wall(u,.80f),.007f,edging);
                CampTube(tent,Wall(.21f,.52f),Wall(.65f,.52f),.007f,edging);
                Vector3 roll=V(sign*.026f,0,0);
                CampTube(tent,Wall(.20f,.81f)+roll,Wall(.66f,.81f)+roll,.032f,fly);
                foreach(float u in new[]{.27f,.585f})
                    CampTube(tent,Wall(u,.81f)+roll,Wall(u+.013f,.81f)+roll,.035f,edging);
                for (int j = 0; j < 5; j++)
                {
                    float u = j / 5f, next = (j + 1) / 5f;
                    CampTube(tent, Roof(u,1), Roof(next,1), .009f, edging);
                    CampTube(tent, Roof(u,0), Roof(next,0), .009f, edging);
                    CampTube(tent, Roof(u,.50f) + Vector3.up * .003f, Roof(next,.50f) + Vector3.up * .003f, .005f, edging);
                }
                CampTube(tent, Roof(1,0), Roof(1,1), .011f, edging);
                // Four corner uprights, plus the ridge, carry the roof without a centre post in the living area.
                foreach (int end in new[] { -1, 1 })
                {
                    var shoe = V(sign * (halfWidth - .035f), .018f, end * (halfDepth - .025f));
                    var shoulder = V(shoe.x, eave - .013f, shoe.z);
                    CampTube(tent, shoe, shoulder, .014f, alloy);
                    CampTube(tent, shoulder, V(0,ridge - .020f,shoe.z), .014f, alloy);
                    var anchor = V(sign * (halfWidth + .18f), .024f, end * (halfDepth + .12f));
                    var tie = V(sign * halfWidth, .27f, end * halfDepth);
                    CampTube(tent,tie,anchor,.004f,edging);
                    CampTube(tent,anchor,anchor + V(-sign*.012f,.061f,-end*.01f),.006f,alloy);
                }
                // A tied-back half-door at each jamb leaves an uninterrupted opening.
                float x = sign * (halfWidth - .071f);
                CampTube(tent,V(x,.075f,halfDepth),V(x,eave-.075f,halfDepth),.043f,canvas);
                foreach (float y in new[] { .29f, .64f })
                    CampTube(tent,V(x,y,halfDepth),V(x,y+.019f,halfDepth),.046f,edging);
            }
            CanvasPanel("Closed rear canvas", 12, 5, (u,v) =>
            {
                float x = Mathf.Lerp(-halfWidth,halfWidth,u);
                float top = Mathf.Lerp(ridge-.006f,eave,Mathf.Abs(x)/halfWidth);
                return V(x,Mathf.Lerp(.032f,top,v),-halfDepth+.008f*Mathf.Sin(u*Mathf.PI)*Mathf.Sin(v*Mathf.PI));
            }, canvas);
            CampTube(tent,V(0,ridge-.019f,-halfDepth),V(0,ridge-.019f,halfDepth),.017f,timber);

            Detail(tent,"Bound groundsheet",V(0,.015f,0),V(2.60f,.028f,2.18f),edging);
            Detail(tent,"Woven floor rug",V(0,.037f,-.016f),V(2.39f,.018f,2.00f),M("RidgeFlatweave"));
            void FloorCushion(string name, Vector3 centre, float w, float d, float h, Material cloth)
            {
                // Rounded rectangle plan, a tucked waist seam and gently domed faces.
                Vector3 Skin(float u,float v)
                {
                    float angle = 2*Mathf.PI*u;
                    float cx = Mathf.Cos(angle), cz = Mathf.Sin(angle);
                    float x = Mathf.Sign(cx)*Mathf.Pow(Mathf.Abs(cx),.34f)*w*.5f;
                    float z = Mathf.Sign(cz)*Mathf.Pow(Mathf.Abs(cz),.34f)*d*.5f;
                    float lat = Mathf.Lerp(-Mathf.PI*.5f,Mathf.PI*.5f,v);
                    float radius = Mathf.Pow(Mathf.Max(0,Mathf.Cos(lat)),.33f);
                    return centre+V(x*radius,Mathf.Sign(lat)*Mathf.Pow(Mathf.Abs(Mathf.Sin(lat)),.8f)*h*.5f,z*radius);
                }
                CampPart(tent,name,CampSurface(36,12,Skin),cloth);
                for(int i=0;i<32;i++)
                    CampTube(tent,Skin(i/32f,.53f),Skin((i+1)/32f,.53f),.0035f,edging);
            }
            foreach (int side in new[] { -1, 1 })
            {
                FloorCushion("Box-stitched floor cushion",V(side*.61f,.095f,-.36f),.95f,1.17f,.10f,side<0 ? fly : canvas);
                FloorCushion("Linen pillow",V(side*.62f,.196f,-.77f),.57f,.32f,.114f,M("Ivory"));
            }
            BakeDetailGroup(tent);
            var colliderMesh = new Mesh();
            colliderMesh.CombineMeshes(shell.ToArray(),true,false);
            foreach (var piece in shell) UnityEngine.Object.DestroyImmediate(piece.mesh);
            // Faces must block walking from either direction, including under the pitched roof.
            var triangles = colliderMesh.triangles;
            colliderMesh.triangles = triangles.Concat(triangles.Reverse()).ToArray();
            tent.gameObject.AddComponent<MeshCollider>().sharedMesh = SaveBlockMesh(colliderMesh,"CourtCanvasShelterCollision");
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

        static void PlaceCampMirror()
        {
            var stand = New("CourtyardLookingGlass", V(8.10f,CampGrade,4.76f));
            stand.rotation = Quaternion.LookRotation(V(.86f,0,.51f));
            var wood = M("SpringTimber");
            var binding = M("CampBoundEdges");
            const float width = .72f, bottom = .12f, top = 1.13f;
            float mid = (top + bottom) * .5f;

            Detail(stand,"Silver backing",V(0,mid,.008f),V(width,.999f,.029f),M("SpringSatinAlloy"));
            foreach (int sign in new[] { -1, 1 })
            {
                float x = sign * (width*.5f+.014f);
                Detail(stand,"Oak stile",V(x,top*.5f,0),V(.030f,top,.043f),wood);
                CampTube(stand,V(x,.025f,.23f),V(x,.83f,.025f),.012f,binding);
                CampTube(stand,V(x,.24f,.158f),V(x,.24f,.007f),.008f,binding);
            }
            foreach (float y in new[] { bottom-.011f, top+.012f })
                Detail(stand,"Oak rail",V(0,y,0),V(width+.055f,.027f,.044f),wood);
            BakeDetailGroup(stand);
            var hit = stand.gameObject.AddComponent<BoxCollider>();
            hit.center = V(0,top*.50f,.052f);
            hit.size = V(width+.06f,top,.16f);

            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Packages/com.vrchat.worlds/Samples/UdonExampleScene/Prefabs/VRCMirror.prefab");
            var view = UnityEngine.Object.Instantiate(source,stand);
            view.name = "Campsite reflection";
            view.transform.localPosition = V(0,mid,-.012f);
            view.transform.localRotation = Quaternion.identity;
            var size = view.GetComponent<MeshFilter>().sharedMesh.bounds.size;
            view.transform.localScale = V(width/size.x,(top-bottom)/size.y,1);
            foreach (var col in view.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(col);
            MirrorMode(view,false,512,null);
            var mirror = view.GetComponent<VRC.SDKBase.VRC_MirrorReflection>();
            mirror.m_DisablePixelLights = true;
            mirror.m_ReflectLayers = LayerMask.GetMask("Default","Environment","Interactive","Pickup","PickupNoEnvironment","Player","MirrorReflection","Walkthrough");
            Record(mirror);
            view.SetActive(false);
            var area = New("CampMirrorRange",V(6.72f,CampGrade+1.52f,4.39f));
            var zone = area.gameObject.AddComponent<BoxCollider>();
            zone.isTrigger = true;
            zone.size = V(3.58f,3.14f,4.92f);
            var gate = area.gameObject.AddUdonSharpComponent<JejuCampMirror>();
            gate.reflection = view;
            Sync(gate);
        }

        static void TuneCampAudio(Transform fire)
        {
            var sound = fire.GetComponentInChildren<AudioSource>();
            sound.volume = .52f;
            sound.minDistance = .8f;
            sound.maxDistance = 4.35f;
            sound.spatialBlend = 1;
            sound.spatialize = true;
            sound.rolloffMode = AudioRolloffMode.Custom;
            sound.SetCustomCurve(AudioSourceCurveType.CustomRolloff,AnimationCurve.EaseInOut(0,1,1,0));
            var spatial = sound.GetComponent<VRC.SDK3.Components.VRCSpatialAudioSource>();
            if (!spatial) spatial = sound.gameObject.AddComponent<VRC.SDK3.Components.VRCSpatialAudioSource>();
            spatial.EnableSpatialization = true;
            spatial.UseAudioSourceVolumeCurve = true;
            spatial.Near = sound.minDistance;
            spatial.Far = sound.maxDistance;
            spatial.Gain = 0;
            spatial.VolumetricRadius = .21f;
            Record(sound);
            Record(spatial);
        }
    }
}
