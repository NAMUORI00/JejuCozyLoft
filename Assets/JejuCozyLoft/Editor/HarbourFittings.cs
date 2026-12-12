using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UdonSharp;
using UdonSharpEditor;
using VRC.SDK3.Components;
using static UnityEngine.Mathf;
using O=UnityEngine.Object;
using Board=JejuCozyLoft.JejuComfortPanelController;

// In metres. Each socket is measured against the existing furniture. The
// housing is baked per room. Only the cap and a stationary hit target are live.
public static class HarbourFittings
{
    const string A="Assets/JejuCozyLoft/";
    const string Folder=A+"Switchgear/";
    static readonly Vector3 X=Vector3.right, Y=Vector3.up, Z=Vector3.forward;
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static Transform Child(Transform parent,string name) {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);
        return t;
    }
    static void Dirty(O item) {
        EditorUtility.SetDirty(item);
        if(PrefabUtility.IsPartOfPrefabInstance(item)) PrefabUtility.RecordPrefabInstancePropertyModifications(item);
    }
    static void CopyUdon(UdonSharpBehaviour obj) {
        UdonSharpEditorUtility.CopyProxyToUdon(obj);
        Dirty(obj);
        Dirty(UdonSharpEditorUtility.GetBackingUdonBehaviour(obj));
    }
    static MeshRenderer Renderer(Transform t,Mesh mesh,Material m) {
        var f=t.GetComponent<MeshFilter>();if(!f)f=t.gameObject.AddComponent<MeshFilter>();
        f.sharedMesh=mesh;Dirty(f);
        var a=t.GetComponent<MeshRenderer>();if(!a)a=t.gameObject.AddComponent<MeshRenderer>();
        a.sharedMaterial=m;
        a.shadowCastingMode=ShadowCastingMode.Off;
        a.lightProbeUsage=LightProbeUsage.BlendProbes;
        a.reflectionProbeUsage=ReflectionProbeUsage.Simple;
        a.allowOcclusionWhenDynamic=false;Dirty(a);
        return a;
    }
    static Material Surface(string name,float pilot) {
        var source=AssetDatabase.LoadAssetAtPath<Shader>(A+"Shaders/JoineryControls.shader");
        if(!source || ShaderUtil.ShaderHasError(source))throw new Exception("Enamel shader");
        var path=Folder+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat){mat=new Material(source);AssetDatabase.CreateAsset(mat,path);}
        mat.shader=source;
        mat.SetFloat("_Pilot",pilot);
        Dirty(mat);return mat;
    }
    static Color32 Finish(int rgb,byte type=0) {
        Color32 c=new Color(((rgb>>16)&255)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f).linear;
        c.a=type;return c;
    }
    static readonly Color32
        shadow=Finish(0x312922), bakelite=Finish(0x383335),
        gasket=Finish(0x51483c), amber=Finish(0x965323,3), brass=Finish(0xbc8d55,2),
        gold=Finish(0xd6b077,2), fluted=Finish(0x956740,2), groove=Finish(0x674f3b,2),
        ash=Finish(0xa6754f,1), walnut=Finish(0x734934,1), rosewood=Finish(0x563628,1),
        porcelain=Finish(0xf3e7cf), edge=Finish(0xc5b89f), enamel=Finish(0x48605b),
        ink=Finish(0x69513a,5), flax=Finish(0xc4a67f,4), chalk=Finish(0xece1c4,5);

    sealed class Parts
    {
        readonly List<Vector3> p=new List<Vector3>(), n=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<Color32> c=new List<Color32>();
        readonly List<int> tri=new List<int>();
        public Quaternion rot=Quaternion.identity;
        public Vector3 org;
        public float scale=1;
        int Pt(Vector3 a,Vector3 normal,Color32 tint){
            p.Add(org+rot*(a*scale));
            uv.Add(new Vector2(a.x+a.z*.39f,a.y+a.z*.52f)*scale);
            n.Add(rot*normal);c.Add(tint);return p.Count-1;
        }
        void Tri(int i,int j,int k){tri.Add(i);tri.Add(j);tri.Add(k);}
        void Quad(int i,int j,int k,int l){Tri(i,j,k);Tri(k,l,i);}
        // Round-over in plan, two tangencies on the front edge. Positive local Z
        // points out of the wall. For the viewer, right is therefore minus X.
        public void Slab(float x,float y,float z,float w,float h,float depth,float r,float bevel,Color32 tint,int arc=3,float angle=0) {
            r=Min(Min(w,h)*.5f,r);
            bevel=Clamp(bevel,0,Min(r*.96f,depth*.75f));
            Vector3 center=V(x,y,z);var spin=Quaternion.AngleAxis(angle,Z);
            bool round=Abs(w-h)<.000001f && Abs(w*.5f-r)<.000001f;
            int m=round?arc:arc+1, count=4*m;
            int top=Pt(center+Z*depth,Z,tint),bottom=Pt(center,-Z,tint);
            int stride=bevel>0?5:4;
            int first=p.Count;
            for(int i=0;i<count;i++){
                int quadrant=i/m;
                float a=(quadrant+(i%m)/(float)arc)*PI*.5f;
                Vector3 dir=spin*V(Cos(a),Sin(a),0);
                var turn=spin*V((quadrant==0||quadrant==3?1:-1)*(w*.5f-r),(quadrant<2?1:-1)*(h*.5f-r),0);
                var rim=center+turn+dir*r;
                Pt(rim,-Z,tint);
                Pt(rim,dir,tint);
                Pt(rim+Z*(depth-bevel),dir,tint);
                if(bevel>0)Pt(rim+Z*(depth-bevel*.293f)-dir*(bevel*.293f),(Z+dir).normalized,tint);
                Pt(rim+Z*depth-dir*bevel,Z,tint);
            }
            for(int i=0;i<count;i++){
                int l=first+i*stride,b=first+((i+1)%count)*stride;
                Tri(bottom,b,l);
                for(int k=1;k<(bevel>0?4:2);k++)Quad(l+k,b+k,b+k+1,l+k+1);
                Tri(top,l+stride-1,b+stride-1);
            }
        }
        public void Disc(float x,float y,float z,float r,float d,Color32 mat,int pieces=5,float bevel=.0008f){
            Slab(x,y,z,2*r,2*r,d,r,bevel,mat,pieces);
        }
        // The legends are geometry in the cap. No canvas, glyph font or projector.
        public void Stroke(float x1,float y1,float x2,float y2,float z,float width,Color32 col){
            Vector3 a=V(x1,y1,z),b=V(x2,y2,z);
            var d=Vector3.Cross(Z,(b-a).normalized)*(width*.5f);
            Quad(Pt(a-d,Z,col),Pt(b-d,Z,col),Pt(b+d,Z,col),Pt(a+d,Z,col));
        }
        public void Arc(float x,float y,float r,float a0,float a1,float z,float width,Color32 col,int seg=18){
            for(int i=0;i<seg;i++){
                float a=Lerp(a0,a1,i/(float)seg)*Deg2Rad,b=Lerp(a0,a1,(i+1f)/seg)*Deg2Rad;
                Stroke(x+r*Cos(a),y+r*Sin(a),x+r*Cos(b),y+r*Sin(b),z,width,col);
            }
        }
        public Mesh Bake(string name){
            var path=Folder+name+".asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool fresh=!mesh;
            if(fresh)mesh=new Mesh(){name=name};
            else mesh.Clear(false);
            mesh.indexFormat=p.Count>65534?IndexFormat.UInt32:IndexFormat.UInt16;
            mesh.SetVertices(p);mesh.SetNormals(n);mesh.SetColors(c);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);
            mesh.RecalculateBounds();
            if(fresh)AssetDatabase.CreateAsset(mesh,path);
            Dirty(mesh);return mesh;
        }
    }
    sealed class Shop
    {
        public readonly Transform root;
        public readonly Board board;
        readonly Material on,off;
        readonly List<HarbourSwitch> pieces=new List<HarbourSwitch>();
        readonly HarbourSwitch[] reuse;
        readonly Dictionary<string,Mesh> caps=new Dictionary<string,Mesh>();
        readonly Dictionary<string,Parts> frames=new Dictionary<string,Parts>();
        string section;
        public Shop(Board control) {
            board=control;
            var placed=GameObject.Find("Hand fitted switches");
            root=placed?placed.transform:Child(null,"Hand fitted switches");
            reuse=placed?board.fittings:null;
            if(placed&&(!board||reuse==null||reuse.Length==0||reuse.Any(k=>!k||k.transform.parent!=root||k.room!=board)))
                throw new Exception("Existing joinery is incomplete");
            on=Surface("Lit pilot",1);
            off=Surface("Resting pilot",0);
        }
        public void Room(string room){section=room;if(!frames.ContainsKey(room))frames[room]=new Parts();}
        Parts At(Vector3 point,Quaternion face,float size=1) {
            var f=frames[section];
            f.org=point;f.rot=face;f.scale=size;
            return f;
        }
        static Quaternion Frame(Vector3 dir,Vector3 top){
            return Quaternion.LookRotation(dir,top==Vector3.zero ? (Abs(dir.y)>.85f ? Z : Y) : top);
        }
        static void Screw(Parts f,float x,float y,float z,int turn=1){
            f.Disc(x,y,z,.00395f,.00075f,groove,3);
            f.Disc(x,y,z+.00065f,.00344f,.00123f,gold,3);
            f.Stroke(x-.0024f,y-.0011f*turn,x+.0024f,y+.0011f*turn,z+.0020f,.00086f,shadow);
        }
        public void FinishRoom(){
            if(reuse!=null&&reuse.Any(item=>!pieces.Contains(item)))throw new Exception("Unclaimed rocker");
            foreach(var f in frames){
                var name=f.Key+" switch plates";var trim=root.Find(name);
                Renderer(trim?trim:Child(root,name),f.Value.Bake(f.Key+" joinery"),off);
            }
            board.fittings=pieces.ToArray();
            var src=board.switchClick;
            if(!src || !board.worldEffects.Contains(src))throw new Exception("Click channel");
            src.spatialBlend=1;src.spatialize=true;src.dopplerLevel=0;
            src.rolloffMode=AudioRolloffMode.Linear;
            src.minDistance=1.35f;src.maxDistance=4.3f;
            var space=src.GetComponent<VRCSpatialAudioSource>();
            if(!space)space=src.gameObject.AddComponent<VRCSpatialAudioSource>();
            space.EnableSpatialization=true;space.UseAudioSourceVolumeCurve=true;space.Gain=0;
            space.Near=src.minDistance;space.Far=src.maxDistance;
            Dirty(src);Dirty(space);
            CopyUdon(board);
            foreach(var sw in pieces)CopyUdon(sw);
            Debug.Log("HARDWARE SAVED "+pieces.Count+" keys, "+frames.Count+" groups, "+caps.Count+" cap patterns");
        }

        enum Kind { Ceramic,Toffee,Timer,Stair,Reading,Dial,Power,Dim,Leaf,Star,Ceiling,Landing,Wall,Mirror,Vanity,FootRight,FootLeft,Down,Porch,All,Task }
        Mesh Cap(Kind kind){
            string name="Key "+kind;
            if(caps.TryGetValue(name,out var old))return old;
            var f=new Parts();
            if(kind==Kind.Dial || kind==Kind.Dim){
                f.Disc(0,0,-.003f,.028f,.010f,groove,8);
                f.Disc(0,0,.004f,.0265f,.025f,brass,8,.002f);
                for(int i=0;i<28;i++){
                    float a=(i/28f)*PI*2;
                    f.Disc(.0262f*Cos(a),.0262f*Sin(a),.005f,.00118f,.019f,fluted,1,.00032f);
                }
                f.Disc(0,0,.0284f,.0235f,.002f,gold,8);
                f.Disc(0,0,.0301f,.0199f,.002f,kind==Kind.Dim ? porcelain:enamel,7);
                f.Slab(0,.0133f,.032f,.0037f,.011f,.00055f,.0012f,.00022f,kind==Kind.Dim?ink:chalk);
                f.Disc(0,.0218f,.03035f,.00161f,.0006f,amber,3);
            }
            else {
                bool rounded=kind==Kind.Power||kind==Kind.Task;
                bool small=kind==Kind.Toffee;
                bool muted=kind==Kind.All || kind==Kind.Timer || kind==Kind.Leaf || kind==Kind.Star || kind==Kind.Down || kind==Kind.Mirror;
                float w=rounded?.055f:.062f,h=rounded?.055f:.078f,r=rounded?w*.5f:.008f;
                f.Slab(0,0,-.0063f,w,h,.0094f,r,.0016f,rounded?groove:edge,rounded?7:3);
                f.Slab(0,0,.0022f,w-.002f,h-.002f,.0077f,r-.001f,.003f,rounded||small ? gold : muted?enamel:porcelain,rounded?7:3);
                float z=.01012f;
                Color32 label=muted ? chalk:ink;
                if(kind==Kind.Task){
                    f.Stroke(-.01f,.009f,.010f,.009f,z,.0024f,label);
                    f.Stroke(-.01f,.009f,-.014f,-.002f,z,.0024f,label);
                    f.Stroke(.01f,.009f,.014f,-.002f,z,.0024f,label);
                    f.Stroke(-.014f,-.002f,.014f,-.002f,z,.0024f,label);
                    for(int j=-1;j<=1;j++)f.Stroke(.0055f*j,-.006f,.008f*j,-.011f,z,.0023f,label);
                } else if(rounded){
                    f.Arc(0,0,.0102f,119,421,z,.0022f,label);
                    f.Stroke(0,.014f,0,.001f,z,.00245f,label);
                } else if(kind==Kind.All){
                    // Three lamps under one roof. Independent lamps retain
                    // their own pictograms even when under the same cover.
                    f.Stroke(-.017f,.001f,0,.0125f,z,.0026f,label);
                    f.Stroke(0,.0125f,.017f,.001f,z,.0026f,label);
                    for(int j=-1;j<=1;j++){
                        f.Stroke(j*.0104f,.003f,j*.0104f,-.005f,z,.0018f,label);
                        f.Disc(j*.0104f,-.008f,z,.0036f,.00053f,label,4,.00012f);
                    }
                    f.Stroke(-.014f,-.0154f,.014f,-.0154f,z,.002f,label);
                } else if(kind==Kind.Stair){
                    for(int i=0;i<3;i++){
                        float x=.014f-i*.009f,y=-.012f+i*.007f;
                        f.Stroke(x,y,x-.010f,y,z,.0023f,label);
                        f.Stroke(x-.009f,y-.001f,x-.009f,y+.008f,z,.0023f,label);
                    }
                } else if(kind==Kind.Timer){
                    f.Arc(.009f,-.002f,.005f,0,360,z,.0018f,label,12);
                    for(int i=0;i<8;i++){
                        float a=i*PI*.25f;
                        f.Stroke(.009f+.0073f*Cos(a),-.002f+.0073f*Sin(a),.009f+.0102f*Cos(a),-.002f+.0102f*Sin(a),z,.00176f,label);
                    }
                    f.Arc(-.010f,-.002f,.009f,46,314,z,.002f,label);
                    f.Arc(-.0045f,-.002f,.0064f,94,266,z,.0017f,label,12);
                } else if(kind==Kind.FootLeft||kind==Kind.FootRight){
                    // The ticks are the two pools of light beneath the shoe cabinet.
                    bool left=kind==Kind.FootLeft;
                    f.Stroke(-.013f,.008f,.013f,.008f,z,.0022f,label);
                    f.Stroke(0,.008f,0,-.004f,z,.0016f,label);
                    foreach(float j in new[]{-.013f,.013f}){
                        f.Stroke(j,.008f,j,-.004f,z,.0021f,label);
                        f.Stroke(j,-.004f,0,-.004f,z,.002f,label);
                    }
                    float spot=left?.0066f:-.0066f;
                    for(int k=-1;k<2;k++)f.Stroke(spot+.0022f*k,-.007f,spot+.0048f*k,-.012f,z,.0018f,label);
                } else if(kind==Kind.Wall || kind==Kind.Landing){
                    f.Stroke(.012f,.013f,.012f,-.014f,z,.0021f,label);
                    f.Stroke(.012f,-.002f,.005f,-.002f,z,.003f,label);
                    f.Slab(-.001f,-.002f,z-.00005f,.011f,.017f,.00029f,.002f,.00008f,label);
                    if(kind==Kind.Landing)f.Stroke(-.014f,-.014f,.01f,-.014f,z,.002f,label);
                    else f.Stroke(-.013f,-.006f,-.009f,-.003f,z,.0019f,label);
                } else if(kind==Kind.Mirror || kind==Kind.Vanity){
                    float top=kind==Kind.Vanity?.006f:.012f;
                    foreach(int j in new[]{-1,1}){
                        f.Stroke(j*.008f,-.013f,j*.008f,top,z,.002f,label);
                        f.Stroke(-.008f,j<0?-.013f:top,.008f,j<0?-.013f:top,z,.002f,label);
                    }
                    f.Stroke(-.003f,-.001f,.002f,.004f,z,.0016f,label);
                    f.Stroke(-.002f,-.006f,.004f,0,z,.0016f,label);
                    if(kind==Kind.Vanity)f.Stroke(-.012f,.0115f,.012f,.0115f,z,.0028f,label);
                    else foreach(int j in new[]{-1,1})f.Stroke(.012f*j,-.008f,.012f*j,.008f,z,.0014f,label);
                } else if(kind==Kind.Down){
                    f.Stroke(-.014f,.008f,.014f,.008f,z,.0023f,label);
                    f.Stroke(-.01f,.004f,.010f,.004f,z,.002f,label);
                    for(int j=-1;j<=1;j++)f.Stroke(.006f*j,0,.011f*j,-.010f,z,.0021f,label);
                } else if(kind==Kind.Porch){
                    f.Stroke(-.014f,.003f,0,.013f,z,.0022f,label);
                    f.Stroke(0,.013f,.014f,.003f,z,.0022f,label);
                    f.Stroke(0,.012f,0,.002f,z,.002f,label);
                    f.Arc(0,-.005f,.0065f,0,360,z,.0021f,label,14);
                } else if(kind==Kind.Ceiling || kind==Kind.Reading){
                    f.Stroke(0,.011f,0,.003f,z,.002f,label);
                    f.Arc(0,-.006f,.0107f,0,180,z,.002f,label,12);
                    f.Stroke(-.011f,-.006f,.011f,-.006f,z,.002f,label);
                    f.Arc(0,-.006f,.0043f,185,355,z,.002f,label,10);
                } else if(kind==Kind.Star){
                    f.Stroke(0,.009f,0,-.015f,z,.002f,label);
                    f.Stroke(-.012f,-.003f,.012f,-.003f,z,.002f,label);
                    f.Stroke(-.007f,.004f,.007f,-.01f,z,.0018f,label);
                    f.Stroke(-.007f,-.01f,.007f,.004f,z,.0018f,label);
                } else {
                    f.Arc(0,-.006f,.0058f,0,360,z,.0018f,label,13);
                    f.Stroke(0,.0045f,0,.0126f,z,.0022f,label);
                }
                float hLed=rounded?.018f:.0245f;
                f.Slab(0,hLed,z,.016f,.0048f,.00063f,.0021f,.00022f,gasket,2);
                f.Slab(0,hLed,z+.00051f,.012f,.0029f,.00053f,.00125f,.0002f,amber,2);
            }
            return caps[name]=f.Bake(name);
        }
        void Key(int id,string label,Vector3 point,Quaternion face,float size,Kind style,float sx=.128f,float sy=.151f){
            string name="Contact "+id+" "+label;
            var old=reuse==null?null:reuse.Where(item=>item.circuit==id&&!pieces.Contains(item))
                .OrderBy(item=>(item.transform.position-point).sqrMagnitude).FirstOrDefault();
            if(old && old.circuit!=id)throw new Exception("Circuit order "+id);
            var t=old?old.transform:Child(root,name);
            t.name=name;
            t.SetPositionAndRotation(point,face);
            var take=old?t.GetComponent<BoxCollider>():t.gameObject.AddComponent<BoxCollider>();
            take.isTrigger=true;
            // Thin stationary hit faces prevent neighbouring contacts winning
            // a diagonal ray along a staircase. Each front follows its cap.
            float front=(style==Kind.Dial||style==Kind.Dim?.036f:.014f)*size;
            take.size=V(sx,sy,front+.005f);
            take.center=V(0,0,(front-.005f)*.5f);
            var sw=old?old:t.gameObject.AddUdonSharpComponent<HarbourSwitch>();
            sw.room=board;
            sw.circuit=id;
            sw.rotary=style==Kind.Dim||style==Kind.Dial;
            sw.live=on;sw.idle=off;
            sw.isOn=true;
            if(!old)sw.cap=Child(t,sw.rotary ? "Brass spindle":"Rocker");
            sw.cap.localScale=Vector3.one*size;
            sw.travel=sw.rotary ? 49 : style==Kind.Power ? -10.5f:-8;
            sw.enamel=Renderer(sw.cap,Cap(style),on);
            sw.cap.localRotation=id==19 ? Quaternion.identity :
                sw.rotary ? Quaternion.Euler(0,0,sw.travel) : Quaternion.Euler(sw.travel,0,0);
            var b=UdonSharpEditorUtility.GetBackingUdonBehaviour(sw);
            b.DisableInteractive=false;b.proximity=2.65f;
            b.InteractionText=label;
            Dirty(b);Dirty(t);Dirty(t.gameObject);Dirty(sw.cap);Dirty(take);
            pieces.Add(sw);
        }
        // The cast frame is separate from the rocker. The pivot sits halfway up
        // the switch. The trim and indicator follow the wall, not the player.
        public void Rock(int id,string label,Vector3 p,Vector3 dir,float size=1f,string pattern="Ceramic",Vector3 top=default,float width=.130f,float height=.159f){
            var face=Frame(dir,top);
            var f=At(p,face,size);
            var style=(Kind)Enum.Parse(typeof(Kind),pattern);
            f.Slab(0,0,-.001f,.102f,.141f,.007f,.012f,.002f,shadow);
            f.Slab(0,0,.004f,.101f,.139f,.007f,.011f,.002f,style==Kind.Timer?ash:walnut);
            f.Slab(0,0,.0105f,.093f,.131f,.0025f,.009f,.001f,brass);
            f.Slab(0,0,.0126f,.090f,.128f,.004f,.008f,.0016f,style==Kind.Toffee?enamel:edge);
            f.Slab(0,0,.0164f,.070f,.087f,.0022f,.010f,.00078f,gasket);
            f.Slab(0,0,.0183f,.065f,.082f,.0013f,.009f,.00044f,shadow);
            Screw(f,0,.053f,.01655f);Screw(f,0,-.053f,.01655f,-1);
            Key(id,label,p+dir*(.0228f*size),face,size,style,width,height);
        }
        public void Button(int id,string label,Vector3 p,Vector3 dir,float size,Vector3 top=default,bool taskLight=false){
            var face=Frame(dir,top);
            var f=At(p,face,size);
            f.Disc(0,0,-.001f,.038f,.006f,shadow,6);
            f.Disc(0,0,.004f,.0366f,.004f,gold,6,.0015f);
            f.Disc(0,0,.007f,.0329f,.0032f,bakelite,6);
            f.Disc(0,0,.0098f,.0291f,.0012f,shadow,6);
            Key(id,label,p+dir*(.0126f*size),face,size,taskLight?Kind.Task:Kind.Power,Clamp(.117f*size,.075f,.118f),Clamp(.117f*size,.075f,.118f));
        }
        public void Dimmer(Vector3 p,Vector3 dir,float k=1){
            var face=Frame(dir,Y);var f=At(p,face,k);
            f.Slab(0,0,-.001f,.108f,.141f,.008f,.012f,.002f,shadow);
            f.Slab(0,0,.006f,.108f,.141f,.006f,.012f,.002f,walnut);
            f.Slab(0,0,.011f,.100f,.132f,.005f,.008f,.0016f,brass);
            f.Slab(0,0,.0155f,.095f,.127f,.002f,.007f,.0007f,enamel);
            f.Disc(0,0,.017f,.0315f,.003f,groove,8);
            for(int i=-3;i<=3;i++){
                float a=i*38*Deg2Rad;
                f.Stroke(-Sin(a)*.034f,Cos(a)*.034f,-Sin(a)*.041f,Cos(a)*.041f,.0178f,i==0?.0042f:.002f,chalk);
            }
            f.Arc(-.021f,-.033f,.0055f,0,360,.0177f,.0021f,chalk,12);
            f.Arc(.021f,-.033f,.0024f,0,360,.0177f,.0018f,chalk,10);
            Screw(f,0,.053f,.0175f);Screw(f,0,-.053f,.0175f,-1);
            Key(19,"실내등 밝기",p+dir*(.0224f*k),face,k,Kind.Dim,.128f,.153f);
        }
        public void Support(Vector3 p,Vector3 normal,float w,float h,float depth){
            var f=At(p,Frame(normal,Y));
            f.Slab(0,0,-.001f,w,h,depth+.001f,.012f,.0025f,walnut);
            f.Slab(0,0,depth-.001f,w-.008f,h-.008f,.002f,.009f,.0008f,rosewood);
        }
        // A single cover sits flat against the substrate. The operating area
        // of each rocker stays inside its own cell, including next to a dial.
        Vector3 gang;Quaternion axes;
        float gx,gy;
        readonly List<Vector4> cells=new List<Vector4>();
        public void Gang(Vector3 p,Vector3 outward,float width,float height){
            gang=p;axes=Frame(outward,Y);gx=width*.5f;gy=height*.5f;
            cells.Clear();
            var f=At(gang,axes);
            f.Slab(0,0,-.001f,width,height,.008f,.011f,.002f,shadow);
            f.Slab(0,0,.0055f,width-.001f,height-.001f,.006f,.011f,.002f,walnut);
            f.Slab(0,0,.011f,width-.007f,height-.007f,.003f,.009f,.001f,brass);
            f.Slab(0,0,.0135f,width-.010f,height-.010f,.0038f,.008f,.00125f,edge);
            foreach(int s in new[]{-1,1})
                Screw(f,s*(gx-.0115f),s*(gy-.0115f),.0173f,s);
        }
        public void Leaf(int id,string label,float x,float y,string mark="All",float size=.86f){
            var style=(Kind)Enum.Parse(typeof(Kind),mark);
            bool dial=style==Kind.Dim;
            float halfX=(dial?.043f:.035f)*size;
            float halfY=(dial?.043f:.044f)*size;
            if(Abs(x)+halfX>gx-.006f||Abs(y)+halfY>gy-.006f)
                throw new Exception("Cap wider than its plate "+label);
            foreach(var other in cells){
                if(Abs(x-other.x)<other.z+halfX+.004f&&Abs(y-other.y)<other.w+halfY+.004f)
                    throw new Exception("Touch faces overlap "+label);
            }
            cells.Add(new Vector4(x,y,halfX,halfY));
            var basePoint=gang+axes*V(x,y,.01685f);
            var f=At(basePoint,axes,size);
            if(dial){
                f.Disc(0,0,0,.033f,.0038f,bakelite,7);
                for(int i=-3;i<=3;i++){
                    float a=i*38*Deg2Rad;
                    f.Stroke(-Sin(a)*.034f,Cos(a)*.034f,-Sin(a)*.041f,Cos(a)*.041f,.0017f,i==0?.0038f:.002f,ink);
                }
                f.Arc(-.021f,-.033f,.005f,0,360,.0017f,.0019f,ink,11);
                f.Arc(.021f,-.033f,.0024f,0,360,.0017f,.0018f,ink,10);
            }else{
                f.Slab(0,0,0,.070f,.088f,.0031f,.011f,.0008f,gasket);
                f.Slab(0,0,.0028f,.064f,.082f,.0012f,.009f,.0004f,shadow);
            }
            // The relief is scaled with its shell, not the room's transform.
            Key(id,label,basePoint+axes*V(0,0,.00625f)*size,axes,size,style,
                Min(.085f,2*halfX+.011f),Min(.095f,2*halfY+.008f));
        }
        public void StairSet(Vector3 p,Vector3 n){
            Gang(p,n,.258f,.119f);
            Leaf(24,"계단 조명 전체",0,0);
            Leaf(6,"계단 벽등",.082f,0,"Stair");
            Leaf(7,"층계참 벽등",-.082f,0,"Landing");
        }
        public void Slim(int id,string label,Vector3 p,Vector3 n){
            var face=Frame(n,Y);var f=At(p,face);
            f.Slab(0,0,-.0005f,.043f,.088f,.0092f,.006f,.0014f,walnut);
            f.Slab(0,0,.008f,.041f,.084f,.002f,.005f,.0004f,brass);
            f.Slab(0,0,.0095f,.040f,.082f,.0024f,.004f,.0006f,enamel);
            f.Slab(0,0,.011f,.035f,.045f,.001f,.004f,.0004f,gasket);
            Screw(f,0,.031f,.012f);Screw(f,0,-.031f,.012f,-1);
            Key(id,label,p+n*.0145f,face,.494f,Kind.All,.067f,.102f);
        }

        // Supple braid on the reading lamp and at the clipped inline switch.
        // Build it into the stationary faceplate mesh, outside the collider.
        void Flex(float diameter,params Vector3[] path){
            for(int i=1;i<path.Length;i++){
                Vector3 length=path[i]-path[i-1];
                var f=At(path[i-1]-length.normalized*.00075f,Quaternion.LookRotation(length));
                f.Disc(0,0,0,diameter*.5f,length.magnitude+.0015f,bakelite,2,0);
            }
        }
        public void ReadingFlex(){
            Flex(.0045f,V(2.340f,5.807f,-1.107f),V(2.333f,5.804f,-1.078f),
                V(2.324f,5.8025f,-1.038f),V(2.309f,5.8025f,-1.011f),
                V(2.289f,5.8025f,-.996f),V(2.251f,5.803f,-.981f),V(2.198f,5.8027f,-.974f),
                V(2.142f,5.8027f,-.976f),V(2.089f,5.803f,-.985f),V(2.066f,5.804f,-.988f));
        }
        public void TentClip(){
            var p=V(7.681f,.538f,3.952f);
            var along=V(-.717f,.697f,0).normalized;
            var f=At(p,Frame(Z,along));
            f.Slab(0,0,-.015f,.041f,.126f,.033f,.012f,.005f,bakelite);
            for(int i=-1;i<=1;i+=2){
                f.Slab(0,i*.043f,-.018f,.053f,.024f,.042f,.005f,.003f,Finish(0xbb803d,4));
                f.Slab(0,i*.043f,.020f,.057f,.012f,.009f,.003f,.0018f,fluted);
                f.Stroke(-.018f,i*.043f,.018f,i*.043f,.0292f,.002f,groove);
            }
            var n=(Z+Y*.52f-X*.24f).normalized;
            var face=p+Z*.024f;
            f=At(face,Frame(n,Y));
            f.Disc(0,0,-.016f,.039f,.023f,bakelite,7,.003f);
            // Strap across the bound arch. The short tail disappears into the
            // reinforced sleeve along the tent seam, outside the doorway.
            Button(9,"랜턴 유선 스위치",face+n*.0065f,n,.778f);
            Flex(.0054f,V(7.706f,.518f,3.972f),V(7.763f,.470f,3.971f),V(7.818f,.419f,3.973f),
                V(7.864f,.373f,3.976f),V(7.904f,.332f,3.986f),V(7.948f,.292f,3.998f),
                V(7.976f,.254f,4.007f),V(8.003f,.225f,4.004f));
            foreach(var q in new[]{V(7.815f,.422f,3.970f),V(7.945f,.293f,3.997f)}){
                var band=At(q,Frame(Z,along));
                band.Slab(0,0,-.013f,.033f,.012f,.019f,.002f,.0007f,fluted);
            }
        }
        public void EntryBox(Vector3 p){
            // Two rows on the fixed entry return. Upper-right is the separate
            // garden photocell. Lower keys correspond to the two shoe bays.
            Gang(p,-Z,.260f,.204f);
            Leaf(24,"현관 전체 조명", .042f,.047f);
            Leaf(21,"마당 자동등",-.042f,.047f,"Porch");
            Leaf(13,"신발장 왼쪽 발밑등",.080f,-.046f,"FootLeft");
            Leaf(11,"현관 천장등",0,-.046f,"Ceiling");
            Leaf(12,"신발장 오른쪽 발밑등",-.080f,-.046f,"FootRight");
        }
        public void Nook(){
            // The 220 mm stile retains at least 11 mm of exposed wood on each
            // side of a single four-control plate. The screen opens to its left.
            Gang(V(-1.4635f,6.216f,1.03f),X,.196f,.221f);
            Leaf(26,"옥탑 전체 조명",.045f,.051f);
            Leaf(7,"옥탑 독서등",-.045f,.051f,"Reading");
            Leaf(16,"낮밤 조명 자동 조절",.045f,-.049f,"Timer");
            Leaf(19,"실내등 밝기",-.045f,-.049f,"Dim",.87f);
        }
        public void Headboard(){
            // This rocker belongs to the original switch/socket combination.
            // Its two unmodified sockets remain clear of the hit area.
            Vector3 p=V(.106f,2.831f,-2.768f);
            var f=At(p,Frame(Z,Y));
            f.Slab(0,0,-.0046f,.062f,.081f,.0081f,.007f,.0014f,walnut);
            f.Slab(0,0,.0031f,.057f,.074f,.0021f,.006f,.0006f,gasket);
            Key(6,"다락 줄전구",p+Z*.009f,Frame(Z,Y),.82f,Kind.Star,.086f,.112f);
        }
        public void ShelfRadio(Vector3 p,Vector3 dir,float k,bool ledge=false){
            // Felt feet transfer the weight to a board, never to the dial shafts.
            var face=Frame(dir,Y);
            var f=At(p,face,k);
            f.Slab(0,-.1055f,-.025f,.421f,.017f,.152f,.006f,.001f,walnut);
            f.Slab(0,-.104f,.126f,.420f,.013f,.003f,.004f,.0007f,ash);
            for(int j=-1;j<=1;j+=2){
                foreach(float at in new[]{.017f,.058f}){
                    f.Slab(.151f*j,-.087f,at-.009f,.039f,.0204f,.018f,.004f,.0009f,gasket);
                }
                if(ledge)continue;
                f.Slab(j*.134f,-.141f,-.022f,.024f,.095f,.026f,.004f,.001f,rosewood);
                f.Slab(j*.134f,-.1138f,-.007f,.022f,.0166f,.093f,.002f,.001f,gold);
                f.Slab(j*.134f,-.143f,.001f,.022f,.071f,.004f,.003f,.0009f,brass);
                Screw(f,j*.134f,-.161f,.0051f,j);
            }
            Radio(p,dir,k);
        }
        public void Radio(Vector3 p,Vector3 dir,float size=1) {
            var face=Frame(dir,Y);var f=At(p,face,size);
            // A shallow two-channel receiver with a louvred linen grille. Two
            // detented audio knobs light independently, even when the TV ducks.
            f.Slab(0,0,-.002f,.372f,.139f,.038f,.017f,.005f,rosewood);
            f.Slab(0,0,.009f,.386f,.154f,.064f,.020f,.006f,walnut);
            f.Slab(0,0,.0726f,.368f,.139f,.0027f,.015f,.0012f,brass);
            f.Slab(0,0,.0749f,.361f,.132f,.0028f,.012f,.0012f,bakelite);
            f.Slab(.081f,0,.0773f,.187f,.119f,.002f,.011f,.0007f,flax);
            for(int i=0;i<12;i++){
                f.Slab(.162f-.0149f*i,0,.0785f,.0065f,.119f,.0056f,.0028f,.0013f,i%3==0?walnut:ash,2);
            }
            f.Slab(-.096f,0,.0773f,.160f,.120f,.003f,.009f,.001f,enamel);
            f.Slab(-.096f,.037f,.0801f,.147f,.025f,.0018f,.004f,.00075f,groove);
            f.Slab(-.096f,.037f,.0818f,.142f,.021f,.001f,.003f,.00045f,shadow);
            for(int i=0;i<=30;i++){
                float x=-.031f-i*.00434f;
                f.Stroke(x,.041f,x,i%5==0?.031f:.0365f,.0831f,i%5==0?.0016f:.00075f,i%5==0?chalk:brass);
            }
            f.Stroke(-.086f,.028f,-.086f,.046f,.08324f,.0021f,Finish(0xd9784e));
            for(int i=0;i<2;i++){
                float x=i==0?-.057f:-.135f,y=-.014f,z=.08055f;
                f.Disc(x,y,.08016f,.031f,.0028f,groove,7);
                f.Disc(x,y,.08286f,.0294f,.0017f,gold,7);
                for(int j=-1;j<=1;j+=2)
                    f.Stroke(x+j*.024f,y+.021f,x+j*.027f,y+.024f,z,.0018f,j<0?gold:chalk);
                if(i==0){
                    f.Disc(x+.0026f,-.051f,z,.0031f,.0004f,chalk,3);
                    f.Stroke(x,-.051f,x,-.041f,z,.0021f,chalk);
                    f.Stroke(x,-.042f,x-.005f,-.044f,z,.0022f,chalk);
                } else {
                    for(int bar=-2;bar<=2;bar++){
                        float h=bar==0?.0051f:(Abs(bar)==2?.00185f:.0035f);
                        f.Stroke(x+.0036f*bar,-.049f-h,x+.0036f*bar,-.049f+h,z,.0018f,chalk);
                    }
                }
                Key(17+i,i==0?"라디오 음악":"주변 소리와 효과음",p+face*V(x,y,.085f)*size,face,.84f*size,Kind.Dial,.076f*size,.125f*size);
            }
        }
    }
    static void Remove(Transform t) {
        if(!t) return;
        if(t.GetComponentsInChildren<VRC.Udon.UdonBehaviour>(true).Length!=0)
            throw new InvalidOperationException("Unexpected behaviour on "+t.name);
        O.DestroyImmediate(t.gameObject);
    }

    public static void Fit(){
        var s=SceneManager.GetActiveScene();
        if(!s.path.StartsWith(A+"Scenes/")||GameObject.Find("Hand fitted switches"))throw new Exception("Unexpected joinery");
        if(!AssetDatabase.IsValidFolder(A+"Switchgear"))AssetDatabase.CreateFolder(A.TrimEnd('/'),"Switchgear");
        var b=O.FindObjectOfType<Board>();
        var w=new Shop(b);
        var lower=GameObject.Find("Spawn_ControlPanel_Canvas").transform;
        var upper=GameObject.Find("RidgeHouseMenu").transform;
        foreach(var panel in new[]{lower,upper}) {
            foreach(var key in new[]{"LocalLighting","Btn_ShowRoomLights","Btn_ToggleAutomaticLighting",
                "RoomBrightness","BrightnessMark0","BrightnessMark1","BrightnessMark2","Sec2","Sec3",
                "ComfortStatus","Btn_ToggleWorldEffects","Btn_ToggleWorldMusic","MovieQuietNotice","Btn_CycleAudioLevel"})
                Remove(panel.Find(key));
            void Place(string name,int x,int y,int width,int height,int font=25){
                var rt=(RectTransform)panel.Find(name);
                rt.anchoredPosition=new Vector2(x,y);
                rt.sizeDelta=new Vector2(width,height);
                Dirty(rt);
                var label=rt.GetComponentInChildren<Text>(true);
                if(!label)return;
                if(name=="Title")label.text="시간과 날씨";
                if(name=="Sec1")label.text="공간";
                label.fontSize=font;label.resizeTextForBestFit=false;
                if(label.transform!=rt){
                    var q=label.rectTransform;
                    q.anchorMin=Vector2.zero;q.anchorMax=Vector2.one;
                    q.offsetMin=new Vector2(4,2);q.offsetMax=new Vector2(-4,-2);
                    Dirty(q);
                }
                label.alignment=TextAnchor.MiddleCenter;
                Dirty(label);
            }
            Place("Title",0,241,880,50,33);
            Place("Clock",-247,170,466,48,27);
            Place("WeatherStatus",230,170,544,48,25);
            int i=0;
            foreach(string name in new[]{"SetGlobalTime","SetPresetDay","SetPresetSunset","SetPresetNight"})
                Place("Btn_"+name,-372+(i++)*248,79,225,76,28);
            Place("Btn_CycleWeatherMode",0,-22,969,76,28);
            Place("Sec1",0,-120,560,43,28);
            Place("Btn_ResetPickups",-248,-206,472,78,26);
            Place("Btn_ShowVideo",248,-206,472,78,26);
        }
        b.downstairsReadouts=lower.GetComponentsInChildren<Text>(true);
        b.upstairsReadouts=b.downstairsReadouts.Select(item=>upper.Find(AnimationUtility.CalculateTransformPath(item.transform,lower)).GetComponent<Text>()).ToArray();
        b.comfortStatusLabel=b.audioButtonLabel=b.effectsLabel=b.musicLabel=b.movieQuietLabel=b.lampsButtonLabel=null;
        b.brightnessSlider=b.upstairsBrightness=null;
        b.lightingPages=new GameObject[0];b.lightReadouts=b.automaticReadouts=new Text[0];b.lightTiles=new Image[0];

        LoftLampSeats.Fit(b);
        b.roomCircuits=new[]{
            (1<<0)|(1<<4)|(1<<14)|(1<<15),
            (1<<2)|(1<<10),
            (1<<11)|(1<<12)|(1<<13),
            (1<<1)|(1<<6),
            (1<<7)|(1<<8)
        };
        w.Room("Lounge");
        w.Button(0,"한지 스탠드",V(-1.704f,.670f,-.515f),Y,.862f,-X);
        // Front post is just 130 mm wide. One vertically stacked cover,
        // rather than several over-wide, floating individual faceplates.
        w.Gang(V(.750f,1.074f,-.695f),Z,.097f,.282f);
        w.Leaf(22,"거실 전체 조명",0,.089f);
        w.Leaf(4,"거실 펜던트",0,0,"Ceiling");
        w.Leaf(15,"다락 아래 간접등",0,-.089f,"Down");
        w.Rock(20,"테라스 자동등",V(1f,1.086f,-2.79f),Z,.851f,"Porch");
        w.Rock(14,"전신거울 조명",V(2.051f,1.111f,2.781f),-Z,.821f,"Mirror",default,.098f,.134f);
        w.Rock(3,"주방 조명",V(4.858f,1.092f,.871f),X,.909f,"Ceiling");
        w.ShelfRadio(V(-2.056f,1.174f,2.769f),-Z,.95f);
        w.Room("Vestibule");
        w.EntryBox(V(3.089f,1.037f,2.781f));
        w.Rock(16,"낮밤 조명 자동 조절",V(4.681f,1.076f,1.174f),-X,.922f,"Timer");
        w.Dimmer(V(4.681f,1.076f,.994f),-X,.918f);
        w.Room("Washroom");
        w.Gang(V(-3.381f,1.076f,1.240f),X,.103f,.202f);
        w.Leaf(23,"욕실 전체 조명",0,.046f);
        w.Leaf(2,"욕실 천장등",0,-.046f,"Ceiling");
        // Extend only the ceiling edge of the existing automatic mirror volume.
        // Taller eyes can point down over the basin without crossing its top.
        var approach=GameObject.Find("VanityApproach").GetComponent<BoxCollider>();
        float lift=Max(0,2.675f-approach.bounds.max.y);
        approach.center+=Y*(.5f*lift);
        approach.size+=Y*lift;
        Dirty(approach);
        w.Rock(10,"세면대 거울등",V(-3.847f,1.105f,.48f),Z,.893f,"Vanity");
        w.Room("Mezzanine");
        w.Rock(5,"계단 발밑등",V(-3.381f,1.076f,1.066f),X,.935f,"Stair");
        w.Rock(5,"계단 발밑등",V(-3.381f,3.316f,-1.230f),X,.928f,"Stair");
        w.Gang(V(-3.381f,3.316f,-1.414f),X,.102f,.202f);
        w.Leaf(25,"다락 전체 조명",0,.046f);
        w.Leaf(6,"다락 줄전구",0,-.046f,"Star");
        w.Headboard();
        w.Button(1,"침대 협탁등",V(-.377f,2.572f,-1.079f),Y,.693f,X);
        w.Room("Window seat");
        w.Nook();
        w.Button(8,"옥탑 테이블등",V(2.046f,5.8f,-.988f),Y,.844f,X);
        w.ReadingFlex();
        w.ShelfRadio(V(-1.452f,6.186f,.655f),X,.912f);
        w.Room("Tent");
        w.Button(9,"캠핑 랜턴",V(7.715f,.093f,3.193f),Y,.461f,X);
        w.TentClip();
        var env=b.timeWeatherController;
        var pair=O.FindObjectsOfType<HarbourSwitch>().Where(q=>q.circuit==9).OrderBy(q=>q.transform.position.y).ToArray();
        if(!env.courtyardShelter||pair.Length!=2)throw new Exception("Lantern fittings");
        env.lanternCap=pair[0].GetComponent<BoxCollider>();
        env.lanternClip=pair[1].GetComponent<BoxCollider>();
        CopyUdon(env);
        w.FinishRoom();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(s);
    }
}
