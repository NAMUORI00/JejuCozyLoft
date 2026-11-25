using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static Transform BuildCasper()
        {
            var car=New("CoastCasper",Vector3.zero);var paint=Surface("CasperMoss",new Color(.44f,.52f,.42f),.62f,.35f);
            var glass=M("SmokedResidentialGlass");var rubber=M("Mat_MetalDark");var alloy=M("SpringSatinAlloy");
            var lens=M("LaneOpal");var tail=M("Mat_CamelliaRed");
            // Rounded rectangular sections give the compact car its short bonnet, square cabin and upright tailgate.
            void Shell(string id,Material mat,params Vector4[] levels){
                var rings=new List<Vector3[]>();
                foreach(var s in levels){
                    var ring=new Vector3[32];
                    for(int i=0;i<32;i++){
                        float a=i*Mathf.PI/16,x=Mathf.Cos(a),z=Mathf.Sin(a);
                        ring[i]=V(s.y*Mathf.Sign(x)*Mathf.Pow(Mathf.Abs(x),.28f),s.x,
                            (s.z+s.w)*.5f+(.5f*(s.w-s.z))*Mathf.Sign(z)*Mathf.Pow(Mathf.Abs(z),.28f));
                    }
                    rings.Add(ring);
                }
                var p=New(id,Vector3.zero,car);p.gameObject.AddComponent<MeshFilter>().sharedMesh=RingSurface(rings);p.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
            }
            Shell("LowerCladding",rubber,new Vector4(.22f,.708f,-1.70f,1.70f),new Vector4(.33f,.798f,-1.79f,1.79f),new Vector4(.57f,.792f,-1.78f,1.78f));
            Shell("StampedPanels",paint,new Vector4(.46f,.795f,-1.765f,1.76f),new Vector4(.70f,.801f,-1.79f,1.785f),new Vector4(.933f,.773f,-1.743f,1.70f),new Vector4(1.015f,.75f,-1.70f,.93f));
            Shell("WraparoundGlass",glass,new Vector4(.984f,.752f,-1.70f,.955f),new Vector4(1.46f,.705f,-1.55f,.594f),new Vector4(1.526f,.663f,-1.49f,.525f));
            Shell("Roof",paint,new Vector4(1.49f,.706f,-1.55f,.559f),new Vector4(1.559f,.644f,-1.466f,.49f));
            for(int s=-1;s<=1;s+=2){
                for(int axle=-1;axle<=1;axle+=2){
                    float z=axle*1.198f;
                    var tire=Detail(car,"Tire",V(.744f*s,.292f,z),V(.593f,.114f,.593f),rubber,PrimitiveType.Cylinder);
                    tire.localRotation=Quaternion.Euler(0,0,90);
                    var hub=Detail(car,"Alloy",V(.853f*s,.292f,z),V(.361f,.010f,.361f),alloy,PrimitiveType.Cylinder);hub.localRotation=tire.localRotation;
                    for(int j=0;j<5;j++){
                        float a=j*2*Mathf.PI/5;var p=Detail(car,"Inset",V(.865f*s,.292f+.114f*Mathf.Cos(a),z+.114f*Mathf.Sin(a)),V(.009f,.083f,.048f),rubber);
                        p.localRotation=Quaternion.Euler(j*72,0,0);
                    }
                }
                foreach(float z in new[]{-1.31f,-.39f,.66f}){
                    Beam(car,V(.754f*s,1.004f,z),V(.683f*s,1.5f,z-(z>0?.194f:-.045f)),.047f,.047f,paint);
                }
                Detail(car,"Sill",V(.795f*s,.448f,-.02f),V(.035f,.078f,1.72f),rubber);
                Detail(car,"Rack",V(.54f*s,1.603f,-.49f),V(.058f,.055f,1.45f),alloy);
                foreach(float z in new[]{-.98f,.075f})Detail(car,"Foot",V(.54f*s,1.574f,z),V(.072f,.067f,.13f),rubber);
                Detail(car,"Pull",V(.786f*s,.90f,-.27f),V(.035f,.037f,.116f),alloy);
                Detail(car,"RearPull",V(.738f*s,1.192f,-1.22f),V(.035f,.085f,.046f),rubber);
                Detail(car,"Mirror",V(.821f*s,1.008f,.664f),V(.19f,.107f,.132f),paint,PrimitiveType.Sphere);
                Detail(car,"RearLens",V(.49f*s,.909f,-1.722f),V(.395f,.062f,.041f),tail);
                Detail(car,"Brow",V(.51f*s,.878f,1.711f),V(.317f,.054f,.061f),lens);
                var drl=Detail(car,"RingDRL",V(.582f*s,.637f,1.755f),V(.221f,.028f,.221f),lens,PrimitiveType.Cylinder);
                drl.localRotation=Quaternion.Euler(90,0,0);
                var inner=Detail(car,"Projector",V(.582f*s,.637f,1.786f),V(.168f,.013f,.168f),rubber,PrimitiveType.Cylinder);inner.localRotation=drl.localRotation;
                Detail(car,"Optic",V(.582f*s,.638f,1.802f),V(.076f,.076f,.016f),glass,PrimitiveType.Sphere);
            }
            Detail(car,"Grille",V(0,.621f,1.787f),V(.84f,.285f,.039f),rubber);
            for(int i=-4;i<=4;i++)Detail(car,"GrilleSlot",V(.081f*i,.627f,1.810f),V(.019f,.203f,.01f),alloy);
            Detail(car,"Registration",V(0,.428f,1.799f),V(.37f,.091f,.018f),lens);
            BakeDetailGroup(car);return car;
        }

        static void FinishKitchenWall()
        {
            var lining=T("WingGableLinings");
            RemoveDetailFaces(lining,"WestWingLining",(a,b,c)=>a.x>8 && b.x>8 && c.x>8);
            var p=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();
            foreach(float z in new[]{-2.63f,-.58f,1.422f}){
                float top=4.38f-Mathf.Abs(z+.58f)*(.74f/2.23f)-.101f;
                foreach(float y in new[]{-.012f,top}){
                    p.Add(V(8.354f,y,z));uv.Add(new Vector2(z*.52f,y*.52f));
                }
            }
            ix.AddRange(new[]{0,2,1,2,3,1,2,4,3,4,5,3});
            var mesh=new Mesh();mesh.SetVertices(p);mesh.SetUVs(0,uv);mesh.SetTriangles(ix,0);mesh.RecalculateNormals();mesh.RecalculateTangents();
            var wall=New("ContinuousRangeWall",Vector3.zero);wall.gameObject.AddComponent<MeshFilter>().sharedMesh=SaveBlockMesh(mesh,"KitchenGableFace");wall.gameObject.AddComponent<MeshRenderer>().sharedMaterial=M("Mat_PlasterWall");
            var tile=T("Kitchen_Backsplash");var bounds=tile.GetComponent<Renderer>().bounds;
            // Move the tile front to the back edge of the counter and trim its hidden bottom to the work surface.
            var f=tile.GetComponent<MeshFilter>();var m=Object.Instantiate(f.sharedMesh);var v=m.vertices;
            for(int i=0;i<v.Length;i++){
                var q=tile.TransformPoint(v[i]);q.x+=8.339f-bounds.min.x;
                if(q.y<.8955f)q.y=.8955f;
                q.z=Mathf.Clamp(q.z,-.609f,1.391f);v[i]=tile.InverseTransformPoint(q);
            }
            m.vertices=v;m.RecalculateBounds();f.sharedMesh=SaveBlockMesh(m,"CounterTileReturn");Record(f);
            var seal=Surface("CounterSilicone",new Color(.61f,.576f,.506f),.24f);
            Shape("WorktopJoint",V(8.3355f,.897f,.391f),V(.008f,.006f,2f),seal);
        }

        static bool FinishCoastParking()
        {
            if(root.Find("CoastCasper"))return false;
            var weather=original.Select(t=>t.GetComponent<JejuTimeWeatherController>()).First(c=>c);
            var apron=new GroundPatch(T("CoastalParkingAprons"));var street=new GroundPatch(T("Jeju_Olle_CobbleLane"));
            var land=new GroundPatch(T("Jeju_Hillside_Terrain"));
            var casper=BuildCasper();
            string[] autoMats={"CarPaintSage","CarPaintGraphite","BambuAluminum","CamelliaRed","CeramicWhite","ChromeMirror","FishingLampCool","FishingLampWarm","GlassClear","LensGloss","MetalDark","MultimeterYellow","ObsidianBlack","OrangeAccent","StainlessSteel","SteelAnthracite"};
            var garages=new List<Bounds>();
            foreach(bool small in new[]{true,false}){
                var old=original.First(t=>t.parent && t.parent.name=="BodyPanels" && t.name.Contains(small?"KiaMorning_Sage_Body":"Palisade_Graphite_Body"));
                var b=old.GetComponent<Renderer>().bounds;Hide(old);
                var padded=b;padded.Expand(V(.42f,1.10f,.42f));garages.Add(padded);
                var vehicle=small?casper:Object.Instantiate(weather.passingCar.gameObject,root).transform;
                vehicle.name=small?"CoastCasper":"CoastalParkedSportage";vehicle.gameObject.SetActive(true);
                float x=b.center.x,z=b.center.z;
                float Base(float xx,float zz)=>apron.Height(xx,zz,land.Height(xx,zz,-10));
                float y=Base(x,z);
                var slope=V(-(Base(x+.48f,z)-Base(x-.48f,z))/.96f,1,-(Base(x,z+.42f)-Base(x,z-.42f))/.84f).normalized;
                var rotation=Quaternion.Euler(0,small?-62f:-96f,0);
                vehicle.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(rotation*Vector3.forward,slope),slope);
                vehicle.position=V(x,y+.006f,z);Record(vehicle);
                // Find the nearest edge of the existing lane, then feather a driveway into the parking apron.
                Vector3 dest=Vector3.zero;float best=float.MaxValue;
                for(int j=0;j<36;j++)for(int k=1;k<=20;k++){
                    var d=Quaternion.Euler(0,j*10,0)*Vector3.forward*(.5f*k);float xx=x+d.x,zz=z+d.z;
                    float h=street.Height(xx,zz,-100);if(h< -80 || apron.Height(xx,zz,-100)>-80)continue;
                    if(d.sqrMagnitude<best){best=d.sqrMagnitude;dest=V(xx,h,zz);}break;
                }
                if(best<float.MaxValue){
                    var heading=dest-V(x,y,z);heading.y=0;heading.Normalize();
                    var side=Vector3.Cross(Vector3.up,heading);var pts=new List<Vector3>();var idx=new List<int>();var uv=new List<Vector2>();
                    for(int k=0;k<=6;k++){
                        var c=Vector3.Lerp(V(x,y,z),dest+heading*.15f,k/6f);
                        foreach(int sign in new[]{-1,1}){
                            var q=c+side*(sign*1.06f);q.y=Mathf.Max(apron.Height(q.x,q.z,-100),street.Height(q.x,q.z,-100),land.Height(q.x,q.z,-10)+.06f)+.008f;
                            pts.Add(q);uv.Add(new Vector2(sign,k/2f));
                        }
                        if(k>0){int a=2*k-2;idx.AddRange(new[]{a,a+2,a+1,a+1,a+2,a+3});}
                    }
                    var drive=new Mesh();drive.SetVertices(pts);drive.SetUVs(0,uv);drive.SetTriangles(idx,0);drive.RecalculateNormals();drive.RecalculateTangents();
                    var obj=New(vehicle.name+"Driveway",Vector3.zero);obj.gameObject.AddComponent<MeshFilter>().sharedMesh=SaveBlockMesh(drive,obj.name);
                    obj.gameObject.AddComponent<MeshRenderer>().sharedMaterial=M("ResidentialConcrete");
                }
            }
            foreach(var part in original.Where(t=>t.name.StartsWith("Vista_Kit_") && autoMats.Contains(t.name.Substring(10)))){
                var box=part.GetComponent<Renderer>().bounds;if(!garages.Any(b=>b.Intersects(box)))continue;
                RemoveDetailFaces(part,"ParkedDetail_"+part.name,(a,b,c)=>garages.Any(zone=>zone.Contains(a)&&zone.Contains(b)&&zone.Contains(c)));
            }
            FinishKitchenWall();
            foreach(var p in root.GetComponentsInChildren<Transform>(true).Where(p=>new[]{"CrossWestbound","CrossEastbound","WalkNorth","WalkSouth","ControlledCrossingLenses"}.Any(prefix=>p.name.StartsWith(prefix))).ToArray())Object.DestroyImmediate(p.gameObject);
            var rd=new GroundPatch(T("CrossVillageRoad"));PlaceStreetSignals(weather,(x,z)=>rd.Height(x,z,land.Height(x,z,-.4f))+.005f);Sync(weather);
            return true;
        }
    }
}
