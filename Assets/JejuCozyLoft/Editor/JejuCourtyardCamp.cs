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
            var obsolete = new[] { "CampChairWest", "CampChairEast", "CourtTunnelTent", "CourtCanvasShelter" }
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
            if (!root.Find("CourtTouringDome"))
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

        // Dimensions and construction are based on the Coleman Touring Dome/LX (2000038142).
        // Its open vestibule is shortened to keep the courtyard path clear.
        static void CreateCampShelter()
        {
            // Retain the original baked mesh asset IDs for existing scenes.
            var tent = New("CourtCanvasShelter", V(6.89f, CampGrade, 3.12f));
            var fly = Surface("TouringOliveFly", new Color(.50f,.54f,.35f), .27f, 0, "TouringRipstop");
            fly.mainTextureScale = new Vector2(11, 8);
            var lining = Surface("TouringIvoryLiner", new Color(.84f,.80f,.67f), .18f, 0, "TouringRipstop");
            lining.mainTextureScale = new Vector2(10, 8);
            var net = Surface("TouringInsectMesh", Color.white, .09f, 0, "TouringDoorMesh");
            net.mainTextureScale = new Vector2(17, 8);
            net.SetOverrideTag("RenderType","Transparent");
            net.SetFloat("_Mode", 2);
            net.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);
            net.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
            net.SetInt("_ZWrite",0);
            net.EnableKeyword("_ALPHABLEND_ON");
            net.renderQueue = (int)RenderQueue.Transparent;
            var binding = Surface("CampBoundEdges",new Color(.196f,.219f,.17f),.16f);
            var seatOlive = Surface("CampJuniperCanvas",new Color(.33f,.40f,.29f),.13f,0,null,"LinenWeave");
            var seatOchre = Surface("CampOatCanvas",new Color(.71f,.63f,.48f),.15f,0,null,"LinenWeave");
            var loadPatch = Surface("TouringLoadPatch",new Color(.36f,.39f,.26f),.22f,0,"TouringRipstop");
            var hardware = M("SpringSatinAlloy");
            var webbing = Surface("TouringOchreWebbing",new Color(.71f,.47f,.19f),.20f);
            float sill = T("KitchenCourtInteriorSill").GetComponent<Renderer>().bounds.min.y;
            float height = Mathf.Min(1.19f, sill - CampGrade - .17f);
            var collision = new List<CombineInstance>();

            void Panel(string name, int nx, int nz, Func<float,float,Vector3> map, Material material)
            {
                CampPart(tent, name, CampSurface(nx, nz, map, true), material);
            }
            void Hull(int nx, int nz, Func<float,float,Vector3> map)
            {
                collision.Add(new CombineInstance { mesh = CampSurface(nx,nz,map,true), transform = Matrix4x4.identity });
            }
            // Sweep a continuous cross-section so curved poles, seams and hems turn smoothly.
            void Cord(string name, Func<float,Vector3> path, int steps, float radius, Material material)
            {
                Vector3 axis = (path(1) - path(0)).normalized;
                Vector3 guide = Mathf.Abs(axis.z) < .7f ? Vector3.forward : Vector3.right;
                Vector3 Section(float u,float v)
                {
                    Vector3 tangent = (path(Mathf.Min(1,v+.002f))-path(Mathf.Max(0,v-.002f))).normalized;
                    Vector3 cross = Vector3.Cross(tangent,guide);
                    if(cross.sqrMagnitude < .0001f) cross = Vector3.Cross(tangent,Vector3.up);
                    cross.Normalize();
                    float angle = u * Mathf.PI * 2;
                    return path(v) + radius * (Mathf.Cos(angle)*cross - Mathf.Sin(angle)*Vector3.Cross(tangent,cross));
                }
                CampPart(tent, name, CampSurface(6,steps,Section), material);
            }
            Vector3 Fly(float u,float v)
            {
                float a = (u - .5f)*Mathf.PI;
                float s = Mathf.Sin(a), c = Mathf.Max(0,Mathf.Cos(a));
                // Four corner loads crease the side gores along the two diagonal pole arcs.
                float along = 2*v-1, shoulder = Mathf.Abs(s);
                float diagonal = shoulder - Mathf.Abs(along)*1.26f;
                float crease = .024f*Mathf.Exp(-diagonal*diagonal*125)*shoulder*c;
                float rear = Mathf.Max(0,(.42f-v)/.42f);
                float front = Mathf.Max(0,(v-.49f)/.51f);
                float width = 1.25f - .17f*rear*rear - .055f*front;
                float top = height - .30f*rear*rear - .17f*front*front;
                float hem = .041f + .047f*Mathf.Pow(Mathf.Sin(v*2*Mathf.PI),2);
                float z = Mathf.Lerp(-1.08f,.92f,v) + shoulder*shoulder*Mathf.Lerp(-.32f,.42f,v);
                // Peg the mirror-side wing wider and farther back to expose the sightline from the floor mats.
                float sweep=Mathf.SmoothStep(0,1,Mathf.Max(0,s));
                z -= .37f*sweep*front*front;
                width += .11f*sweep*front*front;
                // Fabric is drawn towards each stake. Long diagonal folds fade out towards the dome.
                float pitch=(SideStation(v) + (s<0?.035f:-.018f)) / (.06f+.27f*c);
                float folds=.025f*Mathf.Sin(pitch*4.8f)*Mathf.Exp(-pitch*pitch*1.4f)
                    *Mathf.Sin(Mathf.PI*Mathf.Pow(c,.82f));
                float facet=Mathf.Clamp01((shoulder-.34f)/.66f);
                float brow=1-.035f*Mathf.Pow(Mathf.Clamp01(shoulder/.34f),2)-.965f*Mathf.Pow(facet,1.15f);
                float profile=Mathf.Lerp(Mathf.Pow(c,1.42f),brow,Mathf.SmoothStep(0,1,front)*(1-.72f*sweep));
                return V(s*(width+crease+folds), Mathf.Lerp(hem,top,profile)+crease+folds*.38f, z);
            }
            float SideStation(float v)
            {
                if(v<.25f) return v;
                return v<.76f?v-.50f:v-1f;
            }
            // Keep the same UV coordinates across cut pieces and leave two real openings under the hoods.
            void FlyPiece(float u0,float u1,float v0,float v1)
            {
                int nx=Mathf.Max(3,Mathf.CeilToInt((u1-u0)*48));
                int nz=Mathf.Max(3,Mathf.CeilToInt((v1-v0)*32));
                var mesh=CampSurface(nx,nz,(u,v)=>Fly(Mathf.Lerp(u0,u1,u),Mathf.Lerp(v0,v1,v)),true);
                var uv=mesh.uv;
                for(int i=0;i<uv.Length;i++) uv[i]=new Vector2(Mathf.Lerp(u0,u1,uv[i].x),Mathf.Lerp(v0,v1,uv[i].y));
                mesh.uv=uv;
                CampPart(tent,"Cut fly panel",mesh,fly);
            }
            float[] gores={0,.17f,.30f,.70f,.83f,1};
            for(int g=0;g<gores.Length-1;g++)
            {
                FlyPiece(gores[g],gores[g+1],0,.33f);
                if(g!=1 && g!=3) FlyPiece(gores[g],gores[g+1],.33f,.59f);
                FlyPiece(gores[g],gores[g+1],.59f,1);
            }
            Hull(24,14,Fly);
            Panel("Tail vestibule",22,2,(u,v)=>{
                Vector3 arch = Fly(u,0);
                return V(arch.x,Mathf.Lerp(.038f,arch.y,v),arch.z-(1-v)*.30f*Mathf.Sin(Mathf.PI*u));
            },fly);
            Hull(16,2,(u,v)=>{
                Vector3 arch = Fly(u,0);
                return V(arch.x,Mathf.Lerp(.038f,arch.y,v),arch.z-(1-v)*.30f*Mathf.Sin(Mathf.PI*u));
            });
            Cord("Front pole sleeve",u=>Fly(u,1),56,.011f,binding);
            Cord("Tail seam",u=>Fly(u,0),40,.006f,binding);
            for (int side=-1;side<=1;side+=2)
            {
                int sign=side;
                Cord("Scalloped bound hem",v=>Fly(sign<0?0:1,v),48,.007f,binding);
                Cord("Diagonal panel seam",v=>Fly(.5f + sign*(v-.5f),Mathf.Lerp(.16f,.84f,v))+Vector3.up*.002f,46,.004f,fly);
                foreach(float station in new[]{0f,.49f,1f})
                {
                    float rim=sign<0?0:1;
                    float lo=Mathf.Max(0,station-.053f),hi=Mathf.Min(1,station+.053f);
                    Panel("Reinforced stake point",5,3,(u,v)=>{
                        float along=Mathf.Lerp(Mathf.Lerp(lo,hi,u),station,v);
                        return Fly(rim-sign*.036f*v,along)+V(sign*.003f,.001f,0);
                    },loadPatch);
                    Vector3 foot=Fly(rim,station);
                    Vector3 peg=foot+V(sign*.13f,-foot.y+.013f,(station-.5f)*.16f);
                    CampTube(tent,foot,peg,.008f,webbing);
                    CampTube(tent,peg,peg+V(-.013f*sign,.044f,-.011f),.006f,hardware);
                }
                // Short side guyouts stay outside the doorway.
                Vector3 tie=Fly(sign<0?.11f:.89f,.53f);
                Vector3 stake=V(sign*1.46f,.022f,tie.z+.22f);
                Cord("Braided guyline",t=>Vector3.Lerp(tie,stake,t)-Vector3.up*(.013f*Mathf.Sin(t*Mathf.PI)),12,.0028f,webbing);
                CampTube(tent,stake,stake+V(-sign*.02f,.056f,-.014f),.006f,hardware);
                CampTube(tent,Vector3.Lerp(tie,stake,.72f),Vector3.Lerp(tie,stake,.78f),.0075f,binding);
            }

            // Rain hood stands off the fly on a short stiffener. Its shadow and dark mouth read at courtyard scale.
            foreach(int side in new[]{-1,1})
            {
                int sign=side;
                Vector3 Hood(float u,float v)
                {
                    float t=Mathf.Lerp(.20f,.33f,v);
                    float envelope=Mathf.Sin(Mathf.PI*u);
                    var p=Fly(.5f+sign*t,Mathf.Lerp(.33f,.59f,u));
                    return p+V(sign*.125f, .076f,0)*v*envelope;
                }
                Panel("Scalloped vent hood",14,4,Hood,fly);
                Panel("Vent screen",18,3,(u,v)=>Vector3.Lerp(
                    Fly(.5f+sign*.33f,Mathf.Lerp(.33f,.59f,u)),Hood(u,1),v),net);
                Cord("Hood lip",u=>Hood(u,1),20,.0045f,binding);
            }
            // The bundled outer door follows the forward arch, held clear by two short toggles.
            Vector3 Roll(float t) { return Fly(Mathf.Lerp(.385f,.615f,t),1)+V(0,-.014f,.020f); }
            Vector3 Bundle(float angle,float t)
            {
                float phi=angle*Mathf.PI*2;
                float r=.030f+.004f*Mathf.Cos(3*phi+9*t)+.002f*Mathf.Sin(31*t+phi);
                Vector3 tangent=(Roll(Mathf.Min(1,t+.003f))-Roll(Mathf.Max(0,t-.003f))).normalized;
                Vector3 up=Vector3.Cross(Vector3.forward,tangent).normalized;
                return Roll(t)+r*(Mathf.Cos(phi)*up+Mathf.Sin(phi)*Vector3.forward);
            }
            Panel("Gathered fly door",14,32,Bundle,fly);
            foreach(int end in new[]{0,1})
                Panel("Folded door end",14,2,(u,v)=>Vector3.Lerp(Roll(end),Bundle(u,end),v),loadPatch);
            foreach(float t in new[]{.13f,.85f})
            {
                Panel("Door keeper",16,2,(u,v)=>Bundle(u,t+v*.031f)+.0015f*
                    (Bundle(u,t)-Roll(t)).normalized,webbing);
                var knot=Bundle(.25f,t);
                CampTube(tent,knot-V(.014f,0,0),knot+V(.014f,0,0),.005f,binding);
            }

            const float halfFloor=1.08f, frontZ=.69f;
            Vector3 Inner(float u,float v)
            {
                float a=(u-.5f)*Mathf.PI, s=Mathf.Sin(a), c=Mathf.Max(0,Mathf.Cos(a));
                float end=2*v-1;
                float top=height-.097f-.145f*end*end;
                return V(s*halfFloor, Mathf.Lerp(.042f,top,Mathf.Pow(c,1.30f)),
                    Mathf.Lerp(-.89f,frontZ,v) + end*.080f*s*s);
            }
            Panel("Suspended inner canopy",32,12,Inner,lining);
            // The open front door and the screened rear door use the same sewn D-shaped pattern.
            foreach (int end in new[]{0,1})
            {
                int edge=end;
                Vector3 Door(float s)
                {
                    float a=Mathf.Asin(.97f*s/halfFloor);
                    var p=Inner(.5f+a/Mathf.PI,edge);
                    float crown = .826f*Mathf.Sqrt(Mathf.Max(0,1-s*s));
                    return V(.97f*s, .090f+crown, p.z);
                }
                for(int side=-1;side<=1;side+=2)
                {
                    int sign=side;
                    Vector3 Jamb(float u,float v)
                    {
                        float angle=u*Mathf.PI*.5f;
                        Vector3 upper=Inner(.5f+sign*u*.5f,edge);
                        float x=halfFloor*Mathf.Sin(angle);
                        float bottom=.090f;
                        if(x<.97f)bottom=Door(x/.97f).y;
                        else bottom=Mathf.Lerp(.090f,.042f,(x-.97f)/(halfFloor-.97f));
                        return V(upper.x,Mathf.Lerp(bottom,upper.y,v),upper.z);
                    }
                    Panel("Inner door surround",24,3,Jamb,lining);
                    if(edge==1) Hull(26,3,Jamb);
                }
                Cord("Door zip tape",u=>Door(Mathf.Sin((u-.5f)*Mathf.PI)),48,.009f,binding);
                if(edge==0)
                {
                    Panel("Zipped rear insect screen",26,4,(u,v)=>{
                        var p=Door(Mathf.Sin((u-.5f)*Mathf.PI));
                        return V(p.x,Mathf.Lerp(.09f,p.y,v),p.z);
                    },net);
                }
                else
                {
                    for(int side=-1;side<=1;side+=2)
                    {
                        int sign=side;
                        Vector3 Tieback(float t){return Door(sign*Mathf.Lerp(.993f,.63f,t))+V(.017f*sign,0,.013f);}
                        Cord("Folded inner door",Tieback,24,.024f,lining);
                        Cord("Elastic keeper",t=>Tieback(.55f+.067f*t),4,.026f,webbing);
                        var zip=Door(sign*.99f);
                        CampTube(tent,zip,zip+V(-sign*.01f,-.043f,.008f),.0038f,hardware);
                    }
                }
                Panel("Bathtub end wall",32,1,(u,v)=>{
                    Vector3 p=Inner(u,edge); float x=Mathf.Abs(p.x);
                    float h=Mathf.Lerp(.09f,.042f,Mathf.Clamp01((x-.97f)/(halfFloor-.97f)));
                    return V(p.x,Mathf.Lerp(.024f,h,v),p.z);
                },binding);
            }
            // The crossing poles carry the inner on clips, inside the weather fly.
            foreach(int side in new[]{-1,1})
            {
                int sign=side;
                Vector3 Pole(float t)
                {
                    float u=sign<0?t:1-t;
                    var p=Inner(u,t);
                    float lift=.035f*Mathf.Sin(t*Mathf.PI);
                    return p+V(sign*.015f*(1-2*t),lift,0);
                }
                Cord("Segmented arch pole",Pole,48,.006f,hardware);
                foreach(float t in new[]{.14f,.31f,.68f,.86f})
                {
                    var p=Pole(t);
                    CampTube(tent,p,p-Vector3.up*.033f,.005f,binding);
                    Cord("Pole ferrule",u=>Pole(t+.012f*u),3,.0073f,binding);
                }
            }
            for(int side=-1;side<=1;side+=2)
            {
                int sign=side;
                Vector3 Pocket(float u,float v)
                {
                    var p=Inner(.5f+sign*Mathf.Lerp(.459f,.369f,v),Mathf.Lerp(.29f,.58f,u));
                    return p+V(-sign*(.007f+.039f*v*Mathf.Sin(Mathf.PI*u)),0,0);
                }
                Panel("Inner stash pocket",12,4,Pocket,net);
                Cord("Elasticated pocket mouth",u=>Pocket(u,1),16,.005f,binding);
            }
            Detail(tent,"Bound groundsheet",V(0,.022f,-.098f),V(2.16f,.024f,1.74f),binding);
            Detail(tent,"Woven floor rug",V(0,.042f,-.11f),V(1.96f,.014f,1.54f),M("RidgeFlatweave"));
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
                CampPart(tent,name,CampSurface(28,8,Skin),cloth);
                Cord("Welt seam", u=>Skin(u,.53f),32,.0035f,binding);
            }
            foreach (int side in new[] { -1, 1 })
            {
                // Bias the mats toward the open approach so both seats have a view of the side mirror.
                float seatX=side<0?-.54f:.26f;
                FloorCushion("Box-stitched floor cushion",V(seatX,.094f,.065f),.76f,1.10f,.09f,side<0 ? seatOlive : seatOchre);
                FloorCushion("Linen pillow",V(seatX,.194f,-.35f),.49f,.27f,.11f,M("Ivory"));
            }
            BakeDetailGroup(tent);
            var colliderMesh = new Mesh();
            colliderMesh.CombineMeshes(collision.ToArray(),true,false);
            foreach (var piece in collision) UnityEngine.Object.DestroyImmediate(piece.mesh);
            tent.gameObject.AddComponent<MeshCollider>().sharedMesh = SaveBlockMesh(colliderMesh,"CourtCanvasShelterCollision");
            tent.name = "CourtTouringDome";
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
