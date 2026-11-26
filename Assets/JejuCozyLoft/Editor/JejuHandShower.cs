using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static void RetainShowerMixer(Transform unit)
        {
            // The imported mixer, hand spray and hose share one mesh and several materials.
            // Keep complete connected shells of the mixer, escutcheons and unions.
            var filter=unit.GetComponent<MeshFilter>();
            var mesh=Object.Instantiate(filter.sharedMesh);
            var world=mesh.vertices.Select(unit.TransformPoint).ToArray();
            var parent=new int[world.Length];
            var seams=new Dictionary<Vector3Int,int>();
            int Root(int i){while(parent[i]!=i){parent[i]=parent[parent[i]];i=parent[i];}return i;}
            for(int i=0;i<world.Length;i++){
                var key=Vector3Int.RoundToInt(world[i]*10000);
                if(!seams.TryGetValue(key,out var first)){first=i;seams.Add(key,i);}
                parent[i]=first;
            }
            for(int sub=0;sub<mesh.subMeshCount;sub++){
                var ix=mesh.GetTriangles(sub);
                for(int i=0;i<ix.Length;i+=3){parent[Root(ix[i])]=Root(ix[i+1]);parent[Root(ix[i+2])]=Root(ix[i+1]);}
            }
            var shells=Enumerable.Range(0,world.Length).GroupBy(Root);
            var keep=new HashSet<int>(shells.Where(g=>g.Min(i=>world[i].y)>1.09f && g.Max(i=>world[i].y)<1.20f).Select(g=>g.Key));
            for(int sub=0;sub<mesh.subMeshCount;sub++){
                var ix=mesh.GetTriangles(sub);var output=new List<int>();
                for(int i=0;i<ix.Length;i+=3)if(keep.Contains(Root(ix[i]))){output.Add(ix[i]);output.Add(ix[i+1]);output.Add(ix[i+2]);}
                mesh.SetTriangles(output,sub,false);
            }
            filter.sharedMesh=SaveBlockMesh(mesh,"ShowerMixerShells");Record(filter);
        }

        static bool FitHandShowerCradle()
        {
            if(root.Find("RailMountedHandShower")) return false;
            RetainShowerMixer(T("CC0_Bath_SunflowerShower"));
            var unit=New("RailMountedHandShower",Vector3.zero);
            var chrome=M("Chrome");var satin=M("SpringSatinAlloy");var rubber=M("Mat_ESDMat");
            var rail=V(-6.72f,1.56f,.86f);
            var seat=rail+V(.009f,-.008f,.097f);
            var axis=V(.115f,.979f,.167f).normalized;
            var normal=V(.91f,-.41f,.073f).normalized;
            Vector2 P(float height,float radius)=>new Vector2(height,radius);
            void Turn(string id,Vector3 origin,Vector3 up,Material mat,Vector2[] stations,float gap=0,int segments=40)
            {
                var right=Vector3.ProjectOnPlane(Vector3.right,up).normalized;
                var across=Vector3.Cross(right,up);
                CampPart(unit,id,CampSurface(segments,stations.Length-1,(u,v)=>{
                    var profile=stations[Mathf.RoundToInt(v*(stations.Length-1))];
                    float a=Mathf.Lerp(gap,360-gap,u)*Mathf.Deg2Rad;
                    return origin+up*profile.x+(Mathf.Cos(a)*right+Mathf.Sin(a)*across)*profile.y;
                },gap>0),mat);
            }
            // A height collar on the existing riser carries a pivot and an open, tapered hose socket.
            Turn("Slide collar",rail,Vector3.up,satin,new[]{P(-.032f,.015f),P(-.030f,.021f),P(.027f,.021f),P(.030f,.015f)});
            CampTube(unit,rail,seat,.014f,satin);
            CampTube(unit,rail+Vector3.left*.014f,rail+Vector3.right*.025f,.010f,chrome);
            Turn("Slotted fork",seat,axis,chrome,new[]{P(-.019f,.013f),P(-.019f,.019f),P(.015f,.023f),P(.018f,.021f),P(.018f,.017f),P(-.019f,.013f)},35);
            Turn("Hose union",seat,axis,satin,new[]{P(-.043f,.007f),P(-.038f,.010f),P(-.026f,.012f),P(.008f,.015f),P(.025f,.018f),P(.031f,.016f)});
            var face=seat+axis*.207f+normal*.044f;
            var faceRight=Vector3.Cross(Vector3.up,normal).normalized;
            var faceUp=Vector3.Cross(normal,faceRight);
            Turn("Grip",seat,axis,chrome,new[]{P(.027f,.015f),P(.032f,.018f),P(.071f,.018f),P(.119f,.015f),P(.140f,.0155f)});

            // Sweep the neck into the rear shell, keeping the full spray disc clear.
            var start=seat+axis*.140f;
            var rear=face-normal*.020f-faceUp*.012f;
            var controlA=start+axis*.024f;
            var controlB=rear-normal*.018f;
            CampPart(unit,"Curved neck",CampSurface(32,12,(u,v)=>{
                float t=1-v;
                var center=t*t*t*start+3*t*t*v*controlA+3*t*v*v*controlB+v*v*v*rear;
                var tangent=(t*t*(controlA-start)+2*t*v*(controlB-controlA)+v*v*(rear-controlB)).normalized;
                var a=Vector3.ProjectOnPlane(faceRight,tangent).normalized;
                var b=Vector3.Cross(a,tangent);
                float angle=2*Mathf.PI*u;
                return center+(a*Mathf.Cos(angle)+b*Mathf.Sin(angle))*Mathf.Lerp(.0155f,.0205f,v*v);
            }),chrome);
            Turn("Chrome shell",face,normal,chrome,new[]{P(-.028f,0),P(-.026f,.019f),P(-.022f,.032f),
                P(-.014f,.044f),P(-.006f,.050f),P(.0007f,.0505f),P(.002f,.0495f),P(.002f,.047f)});
            var disc=M("RidgeGraphiteFinish");
            Turn("Recessed selector seam",face,normal,rubber,new[]{P(.0013f,.0488f),P(.0031f,.0488f),P(.0031f,.0471f)});
            Turn("Turning spray plate",face,normal,disc,new[]{P(.0028f,.0483f),P(.0046f,.0475f),
                P(.0056f,.043f),P(.0063f,.026f),P(.0067f,.009f),P(.0067f,0)});
            // A shallow scalloped thumb pad is part of the selector ring.
            CampPart(unit,"Spray selector grip",CampSurface(16,6,(u,v)=>{
                float angle=Mathf.Lerp(-.27f,.27f,v);
                var outward=faceRight*Mathf.Sin(angle)-faceUp*Mathf.Cos(angle);
                float halfWidth=.0028f*Mathf.Sin(v*Mathf.PI);
                float section=2*Mathf.PI*u;
                return face+normal*(.0033f+halfWidth*Mathf.Sin(section))
                    +outward*(.0481f+(2.4f*halfWidth)*Mathf.Cos(section));
            },true),disc);
            var silicone=M("CounterSilicone");
            for(int ring=1;ring<=4;ring++){
                int count=ring*5;
                float radius=.0098f*ring;
                float surfaceDepth=Mathf.Lerp(.0067f,.0056f,radius/.043f);
                for(int n=0;n<count;n++){
                    float angle=2*Mathf.PI*(n+.5f*(ring%2))/count;
                    var nozzle=face+normal*surfaceDepth+(Mathf.Cos(angle)*faceRight+Mathf.Sin(angle)*faceUp)*radius;
                    // The raised lip turns back into a recessed bore. The graphite face forms its dark bottom.
                    Turn("Silicone jet",nozzle,normal,silicone,new[]{P(-.0004f,.00205f),P(.00145f,.00175f),
                        P(.00185f,.00135f),P(.00185f,.00072f),P(-.00035f,.00062f)},0,10);
                }
            }
            Turn("Central outlet bezel",face,normal,satin,new[]{P(.0066f,.0054f),P(.0072f,.0052f),P(.0072f,.0039f),P(.0066f,.0038f)});
            var outlet=V(-6.759f,1.116f,.860f);
            Turn("Mixer hose nipple",outlet,Vector3.down,chrome,new[]{P(0,.013f),P(.010f,.015f),P(.025f,.012f),P(.045f,.007f)});
            var tile=T("Bath_Wall_East_N").GetComponent<Renderer>().bounds.max.x;
            CampTube(unit,V(tile+.004f,1.90f,.86f),V(rail.x,1.90f,.86f),.009f,chrome);
            CampTube(unit,V(tile-.001f,1.90f,.86f),V(tile+.009f,1.90f,.86f),.030f,chrome);
            CampTube(unit,V(-6.76f,1.151f,.86f),V(rail.x,1.151f,.86f),.012f,satin);
            var end=seat-axis*.043f;
            var knots=new[]{outlet+Vector3.down*.044f,V(-6.742f,.915f,.845f),V(-6.687f,.698f,.852f),
                V(-6.641f,.609f,.898f),V(-6.622f,.642f,.955f),V(-6.639f,.862f,1.005f),
                V(-6.679f,1.225f,.983f),end-axis*.061f,end};
            Vector3 Hose(float u){
                float span=Mathf.Clamp01(u)*(knots.Length-1);int i=Mathf.Min((int)span,knots.Length-2);float t=span-i;
                var a=knots[Mathf.Max(0,i-1)];var b=knots[i];var c=knots[i+1];var d=knots[Mathf.Min(i+2,knots.Length-1)];
                return .5f*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t);
            }
            CampPart(unit,"Flexible hose",CampSurface(10,240,(u,v)=>{
                var dir=(Hose(v+.001f)-Hose(v-.001f)).normalized;
                var a=Vector3.ProjectOnPlane(Vector3.right,dir).normalized;
                var b=Vector3.Cross(a,dir);
                float r=.0070f+.00045f*Mathf.Cos(2*Mathf.PI*(90*v+u));
                return Hose(v)+(a*Mathf.Cos(2*Mathf.PI*u)+b*Mathf.Sin(2*Mathf.PI*u))*r;
            }),satin);
            BakeDetailGroup(unit);
            return true;
        }
    }
}
