using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static void ShapeHorizon(JejuTimeWeatherController weather)
        {
            var mountain=T("Inland_Hallasan");var filter=mountain.GetComponent<MeshFilter>();
            var m=Object.Instantiate(filter.sharedMesh);var v=m.vertices;
            for(int i=0;i<v.Length;i++){
                var p=mountain.TransformPoint(v[i]);float summit=Mathf.Max(0,p.y-34);
                p.y-=summit*summit*.0148f;v[i]=mountain.InverseTransformPoint(p);
            }
            m.vertices=v;m.RecalculateNormals();m.RecalculateBounds();filter.sharedMesh=SaveBlockMesh(m,"BroadSummitProfile");Record(filter);
            var hill=new GroundPatch(mountain);var village=New("FoothillSettlements",Vector3.zero);
            var wood=M("SpringTimber");var zinc=M("SpringZinc");var glass=M("DistrictQuietGlass");var basalt=M("SpringBasalt");
            int k=0;
            foreach(var site in new[]{new Vector2(-41,73),new Vector2(8,86),new Vector2(54,81),new Vector2(-68,91)}){
                for(int i=0;i<4;i++){
                    float x=site.x+(i%2)*8.6f,z=site.y+i/2*7.7f;
                    float y=hill.Height(x,z,-10);
                    float wh=2.09f+.25f*(k%3),w=4.1f+.32f*(i%2);
                    Detail(village,"TerraceFooting",V(x,y-.68f,z),V(w+.21f,2.48f,3.59f),basalt);
                    Detail(village,"Cottage",V(x,y+.54f+wh/2,z),V(w,wh,3.45f),M(k%3==1?"VillaClayBrick":"DistrictLimeRender"));
                    Detail(village,"Roof",V(x,y+.60f+wh,z),V(w+.36f,.21f,3.81f),k%2==0?zinc:M("Mat_RoofTile_Dark"));
                    foreach(float s in new[]{-.89f,.99f})Detail(village,"Casement",V(x+s,y+1.75f,z-1.735f),V(.90f,.73f,.044f),glass);
                    Detail(village,"Entrance",V(x+.04f,y+1.28f,z-1.743f),V(.62f,1.53f,.047f),wood);
                    k++;
                }
                for(int j=0;j<6;j++){
                    float x=site.x-3+j*2.8f,z=site.y-4.25f;
                    Detail(village,"TerraceBoundary",V(x,hill.Height(x,z,-10)+.19f,z),V(2.78f,.59f,.33f),basalt);
                }
            }
            BakeDetailGroup(village);
            var trail=New("SwitchbackTrailLights",Vector3.zero);
            var lamp=Surface("TrailGlass",new Color(.59f,.51f,.40f));lamp.EnableKeyword("_EMISSION");Record(lamp);weather.trailGlow=lamp;
            foreach(int side in new[]{-1,1}){
                var ground=new GroundPatch(T(side==1?"EasternHamlets":"WesternHamlets"));
                foreach(var apex in new[]{new Vector2(119,11),new Vector2(155,48),new Vector2(98,74)}){
                    for(int j=0;j<21;j++){
                        float u=j/20f;float x=side*(apex.x-30+u*29+3.5f*Mathf.Sin(u*16));
                        float z=apex.y-11+12*u+5.6f*Mathf.Sin(u*10.9f);
                        float y=ground.Height(x,z,-3);
                        Detail(trail,"Bollard",V(x,y+.43f,z),V(.14f,1.02f,.14f),wood);
                        Detail(trail,"Glass",V(x,y+.99f,z),V(.33f,.21f,.33f),lamp);
                        Detail(trail,"Hood",V(x,y+1.117f,z),V(.37f,.052f,.37f),zinc);
                    }
                }
            }
            BakeDetailGroup(trail);
            var island=new GroundPatch(T("Oreum_Left"));float lx=46,lz=-115;
            float baseY=island.Height(lx,lz,-6.7f);
            // Sightline grazes the front ridge; only the lantern and a short section of rail show above the trees.
            float ly=baseY+9;
            for(int i=15;i<100;i++){
                float u=i/100f;float crest=island.Height(lx*u,lz*u,-7);
                if(crest>0)ly=Mathf.Max(ly,1.5f+(crest+2.3f-1.5f)/u);
            }
            var station=New("OffshoreSectorBeacon",V(lx,baseY,lz));
            float h=ly-baseY;
            Detail(station,"WhiteTower",V(0,h/2,0),V(2.0f,h/2,2.0f),M("Ivory"),PrimitiveType.Cylinder);
            Detail(station,"Gallery",V(0,h,0),V(2.6f,.105f,2.6f),wood,PrimitiveType.Cylinder);
            var lens=Surface("OffshoreLanternLens",new Color(.49f,.44f,.34f));lens.EnableKeyword("_EMISSION");Record(lens);weather.marineLens=lens;
            Detail(station,"Fresnel",V(0,h+.56f,0),V(.79f,.50f,.79f),lens,PrimitiveType.Cylinder);
            for(int i=0;i<8;i++){float a=i*Mathf.PI/4;Detail(station,"Stanchion",V(.68f*Mathf.Cos(a),h+.60f,.68f*Mathf.Sin(a)),V(.068f,1.12f,.068f),zinc);}
            Detail(station,"LanternRoof",V(0,h+1.2f,0),V(1.81f,.115f,1.81f),M("Mat_CamelliaRed"),PrimitiveType.Cylinder);
            BakeDetailGroup(station);
            var beam=New("SeawardSectorLight",V(lx,ly+.59f,lz));
            var haze=M("SeawardHaze");if(!haze){haze=new Material(Shader.Find("Jeju/Marine Sector Beam"));AssetDatabase.CreateAsset(haze,F+"SeawardHaze.mat");}
            var pnt=new List<Vector3>();var tri=new List<int>();var uv=new List<Vector2>();
            for(int j=0;j<32;j++){float a=j*Mathf.PI/16;
                for(int end=0;end<2;end++){float r=end==0?.245f:3.58f;pnt.Add(V(Mathf.Cos(a)*r,Mathf.Sin(a)*r*.57f,end*51f));uv.Add(new Vector2(end,j/32f));}
                int a0=j*2,b=((j+1)%32)*2;tri.AddRange(new[]{a0,b,a0+1,a0+1,b,b+1});
            }
            var cone=new Mesh();cone.SetVertices(pnt);cone.SetTriangles(tri,0);cone.SetUVs(0,uv);cone.RecalculateBounds();
            beam.gameObject.AddComponent<MeshFilter>().sharedMesh=SaveBlockMesh(cone,"OffshoreBeam");
            var rr=beam.gameObject.AddComponent<MeshRenderer>();rr.sharedMaterial=haze;rr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;rr.receiveShadows=false;
            weather.marineHaze=haze;weather.marineBeam=beam;beam.gameObject.SetActive(false);
        }
    }
}
