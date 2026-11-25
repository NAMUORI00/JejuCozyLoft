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
        static bool FinishSmallSurfaces()
        {
            bool printer = FitPrinterCase();
            bool lid = SeatFilamentCover();
            bool frame = FitConsolePicture();
            bool deskPicture = FitDeskPicture();
            bool chargingStation = FitTrackerStation();
            bool saddle = FitKitchenSaddle();
            bool curtain = FitLoftCloth();
            bool headset = InstallDeskQuest();
            bool playlist = InstallDefaultTVPlaylist();
            bool plumbing = FitBathroomPlumbing();
            bool entrance = FitEntranceLockset();
            return printer || lid || frame || deskPicture || chargingStation || saddle || curtain || headset || playlist || plumbing || entrance;
        }

        static bool FitEntranceLockset()
        {
            var leaf=T("Entry_Door_Panel");
            var pivot=leaf.parent;
            if(pivot.Find("FrontEntryLockOutside"))return false;
            var panel=leaf.GetComponent<Renderer>().bounds;
            float height=T("Entry_Door_Handle").GetComponent<Renderer>().bounds.center.y;
            void Mount(string id,Vector3 pos,float yaw){
                var part=SpringPrefab(id,id,pos);
                part.SetParent(pivot,true);
                part.rotation=Quaternion.Euler(0,yaw,0);Record(part);
            }
            float spindle=panel.min.x+.098f;
            Mount("FrontEntryLockOutside",V(spindle,height,panel.max.z),0);
            Mount("FrontEntryLockInside",V(spindle,height,panel.min.z),0);
            Mount("FrontEntryLatch",V(panel.min.x,height,panel.center.z),-90);
            foreach(var name in new[]{"Entry_Door_Handle","Entry_Door_Lock","Entry_Door_LED"})Hide(T(name));
            return true;
        }

        static float AddFramedPrint(Transform assembly, string textureName, string materialName,
                                    float imageWidth, float border, float depth)
        {
            string assetPath=F+textureName+".png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(assetPath);
            if(importer.npotScale!=TextureImporterNPOTScale.None || importer.wrapMode!=TextureWrapMode.Clamp || importer.filterMode!=FilterMode.Trilinear){
                importer.npotScale=TextureImporterNPOTScale.None;importer.wrapMode=TextureWrapMode.Clamp;
                importer.filterMode=FilterMode.Trilinear;importer.SaveAndReimport();
            }
            var art=AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            float imageHeight=imageWidth*art.height/art.width;
            float width=imageWidth+2*border, height=imageHeight+2*border;
            var walnut=M("Mat_WalnutVeneer");
            var matting=Surface("FrameWindowIvory",new Color(.86f,.83f,.76f),.12f);
            var print=Surface(materialName,Color.white,.10f,0,textureName);
            void Part(string n,Vector3 pos,Vector3 size,Material m,PrimitiveType type=PrimitiveType.Cube){
                var part=assembly.parent.Find(n);
                if(!part)part=Shape(n,Vector3.zero,size,m,false,type).transform;
                part.SetParent(assembly,false);
                part.localPosition=pos;
                part.localRotation=Quaternion.identity;
                part.localScale=size;
                Record(part);
            }
            Part("WalnutFrameBack",V(0,height/2,0),V(width,height,depth),walnut);
            Part("PaperWindowMat",V(0,height/2,-depth/2-.0005f),V(width-border*.92f,height-border*.92f,.001f),matting);
            Part("OriginalIllustration",V(0,height/2,-depth/2-.0014f),V(imageWidth,imageHeight,1),print,PrimitiveType.Quad);
            return height;
        }

        static bool FitDeskPicture()
        {
            var benchPicture = root.Find("MakerBenchPicture");
            bool changed = benchPicture != null;
            if (benchPicture) UnityEngine.Object.DestroyImmediate(benchPicture.gameObject);

            var trolley = T("SnackTrolleyFrame").GetComponent<BoxCollider>().bounds;
            var position = V(trolley.min.x + .046f, trolley.max.y + .003f, trolley.center.z + .076f);
            return FitStandingPicture("ComputerDeskPicture", "StudioIllustration", "StudioArtPrint",
                position, Quaternion.Euler(0, 75, 0), .154f, .009f) || changed;
        }

        static bool FitKitchenPicture()
        {
            var top=T("DiningIsland").GetComponentInChildren<Renderer>().bounds;
            var position=V(top.max.x-.195f,top.max.y,top.max.z-.24f);
            var entrance=T("Wing_Jamb_Head").GetComponent<Renderer>().bounds.center;
            var inward=Vector3.ProjectOnPlane(position-entrance,Vector3.up);
            return FitStandingPicture("KitchenPictureFrame","KitchenIllustration","KitchenArtPrint",
                position,Quaternion.LookRotation(inward),.272f,.013f);
        }

        static bool FitConsolePicture()
        {
            var top=T("MediaConsole_Top").GetComponent<Renderer>().bounds;
            var tray=T("Home_ConsoleTray").GetComponent<Renderer>().bounds;
            var position=V(tray.min.x-.166f,top.max.y,top.max.z-.144f);
            return FitStandingPicture("ConsolePictureFrame","ConsoleIllustration","ConsoleArtPrint",
                position,Quaternion.Euler(0,-14,0),.216f,.012f);
        }

        static bool FitStandingPicture(string name,string textureName,string materialName,
                                       Vector3 position,Quaternion rotation,float width,float border)
        {
            var frame=root.Find(name);
            if(!frame)frame=New(name,position);
            bool moved=Vector3.Distance(frame.position,position)>.0001f || Quaternion.Angle(frame.rotation,rotation)>.02f;
            if(moved){frame.SetPositionAndRotation(position,rotation);Record(frame);}
            if(frame.Find("FoldingFrameStand"))return moved;
            var assembly=New("InclinedFrame",frame.position,frame);
            float height=AddFramedPrint(assembly,textureName,materialName,width,border,.012f);
            assembly.localRotation=Quaternion.Euler(9,0,0);
            assembly.localPosition=Vector3.up*.00094f;
            var foot=Shape("FoldingFrameStand",Vector3.zero,V(.046f,1,.006f),M("Mat_WalnutVeneer")).transform;
            foot.SetParent(frame,false);
            var hinge=assembly.localRotation*V(0,height*.68f,.007f)+assembly.localPosition;
            var heel=V(0,.0015f,height*.53f);
            foot.localPosition=(hinge+heel)*.5f;
            foot.localRotation=Quaternion.FromToRotation(Vector3.up,(hinge-heel).normalized);
            foot.localScale=V(.046f,Vector3.Distance(hinge,heel),.006f);
            return true;
        }

        static bool SeatFilamentCover()
        {
            if(root.Find("SeatedFilamentCover"))return false;
            var body=T("Bambu_AMS_Body").GetComponent<Renderer>().bounds;
            var old=T("Bambu_AMS_Lid").GetComponent<MeshRenderer>();
            float h=old.bounds.max.y-body.max.y;
            var cover=New("SeatedFilamentCover",V(body.center.x,body.max.y,body.center.z));
            var mesh=new Mesh();
            var vertices=new List<Vector3>();
            var glass=new List<int>();var gasket=new List<int>();
            const int count=32;
            int Ring(float inset,float y){
                float w=body.extents.x-inset,d=body.extents.z-inset,r=.014f;
                int start=vertices.Count;
                for(int corner=0;corner<4;corner++){
                    float cx=(corner==0||corner==3)?w-r:r-w;
                    float cz=corner<2?d-r:r-d;
                    for(int i=0;i<8;i++){
                        float angle=(corner+i/7f)*Mathf.PI*.5f;
                        vertices.Add(V(cx+Mathf.Cos(angle)*r,y,cz+Mathf.Sin(angle)*r));
                    }
                }
                return start;
            }
            void Join(int a,int b,List<int> triangles){
                for(int i=0;i<count;i++){
                    int j=(i+1)%count;
                    triangles.AddRange(new[]{a+i,b+i,b+j,a+i,b+j,a+j});
                }
            }
            int inner=Ring(.015f,-.013f), baseRim=Ring(.0025f,-.013f), lip=Ring(.0025f,.0022f);
            int seat=Ring(.004f,.0036f), skirt=Ring(.004f,.0018f);
            Join(inner,baseRim,gasket);Join(baseRim,lip,gasket);Join(lip,seat,gasket);
            Join(seat,Ring(.012f,.0036f),gasket);
            int upper=Ring(.005f,h-.014f), shoulder=Ring(.009f,h-.004f), roof=Ring(.016f,h);
            Join(skirt,upper,glass);Join(upper,shoulder,glass);Join(shoulder,roof,glass);
            int center=vertices.Count;vertices.Add(V(0,h,0));
            for(int i=0;i<count;i++)glass.AddRange(new[]{center,roof+(i+1)%count,roof+i});
            mesh.SetVertices(vertices);mesh.subMeshCount=2;mesh.SetTriangles(glass,0);mesh.SetTriangles(gasket,1);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            cover.gameObject.AddComponent<MeshFilter>().sharedMesh=SaveBlockMesh(mesh,"SeatedFilamentCover");
            cover.gameObject.AddComponent<MeshRenderer>().sharedMaterials=new[]{old.sharedMaterial,M("Mat_VRGear_Dark")};
            old.enabled=false;Record(old);
            return true;
        }

        // All imported chassis parts are orthogonal to the room. Keep their authored bevels,
        // mesh colliders and normals by fitting each complete part in its own local axes.
        static void FitCasePart(Transform part, Vector3 low, Vector3 high)
        {
            MeshRenderer renderer = part.GetComponent<MeshRenderer>();
            Bounds old = renderer.bounds;
            Vector3 scale = part.localScale;
            for (int j = 0; j < 3; j++)
            {
                Vector3 unit = Vector3.zero;
                unit[j] = 1;
                Vector3 dir = part.TransformDirection(unit);
                int k = Mathf.Abs(dir.x) > .999f ? 0 : Mathf.Abs(dir.y) > .999f ? 1 : 2;
                if (Mathf.Abs(dir[k]) < .999f) throw new InvalidOperationException(part.name + " is not axis-aligned");
                scale[j] *= (high[k] - low[k]) / old.size[k];
            }
            part.localScale = scale;
            part.position += (low + high) * .5f - renderer.bounds.center;
            Record(part);
        }

        static bool FitPrinterCase()
        {
            Transform first = T("Bambu_Side_L");
            if (first.GetComponent<Renderer>().sharedMaterial.name == "SpringPrinterSatin") return false;
            var finish = Surface("SpringPrinterSatin", new Color(.46f, .48f, .49f), .32f, .34f, "SpringPrinterGrain");
            var bottom = T("Bambu_Frame_Base").GetComponent<Renderer>().bounds;
            var top = T("Bambu_Frame_Top").GetComponent<Renderer>().bounds;
            var back = T("Bambu_Frame_Back");
            var post = T("Bambu_FrontPillar_0.18").GetComponent<Renderer>().bounds;
            foreach (string name in new[] { "Bambu_Frame_Back", "Bambu_FrontPillar_0.18", "Bambu_FrontPillar_-0.18", "Bambu_Side_L", "Bambu_Side_R" })
            {
                Transform part = T(name);
                Bounds b = part.GetComponent<Renderer>().bounds;
                Vector3 lo = b.min, hi = b.max;
                lo.y = bottom.max.y;
                hi.y = top.min.y;
                if (name.StartsWith("Bambu_Side"))
                {
                    lo.z = back.GetComponent<Renderer>().bounds.max.z;
                    hi.z = post.min.z;
                    float inset = b.center.x > top.center.x ? -.0014f : .0014f;
                    lo.x += inset;
                    hi.x += inset;
                }
                FitCasePart(part, lo, hi);
                if (name.StartsWith("Bambu_Side") || part == back) Skin(part, finish);
            }
            return true;
        }

        static void SetInteriorMesh(Transform t, Mesh mesh, string id)
        {
            MeshFilter filter = t.GetComponent<MeshFilter>();
            var saved = SaveBlockMesh(mesh, id);
            filter.sharedMesh = saved;
            Record(filter);
            var mc = t.GetComponent<MeshCollider>();
            if (mc) { mc.sharedMesh = saved; Record(mc); }
            var box = t.GetComponent<BoxCollider>();
            if (box) { box.center = saved.bounds.center; box.size = saved.bounds.size; Record(box); }
        }

        static bool FitKitchenSaddle()
        {
            Transform t = T("Wing_Threshold");
            if (AssetDatabase.GetAssetPath(t.GetComponent<MeshFilter>().sharedMesh) == F+"Village_KitchenOakSaddle.asset") return false;
            var front = T("Floor_1F_EntryBridge").GetComponent<Renderer>().bounds;
            var kitchen = T("Wing_Floor").GetComponent<Renderer>().bounds;
            var north = T("Wing_Jamb_North").GetComponent<Renderer>().bounds;
            var south = T("Wing_Jamb_South").GetComponent<Renderer>().bounds;
            float x = (front.max.x + kitchen.min.x) * .5f, y = Mathf.Max(front.max.y, kitchen.max.y);
            float[] xs = { -.046f, -.046f, -.034f, .034f, .046f, .046f };
            float[] ys = { -.006f, .0008f, .0035f, .0035f, .0008f, -.006f };
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var indices = new List<int>();
            float z0 = north.max.z, z1 = south.min.z;
            for (int i = 0; i < xs.Length; i++)
            {
                for (int j = 0; j < 2; j++)
                {
                    float z = j == 0 ? z0 : z1;
                    vertices.Add(t.InverseTransformPoint(V(x + xs[i], y + ys[i], z)));
                    uv.Add(new Vector2((z-z0)/1.70f, .32f + xs[i]/.44f));
                }
                if (i == 0) continue;
                int a = (i-1)*2;
                indices.AddRange(new[] { a, a+1, a+2, a+2, a+1, a+3 });
            }
            // Imported local axes may reverse handedness. Orient the top toward the room.
            var mesh = new Mesh();
            mesh.SetVertices(vertices); mesh.SetUVs(0,uv); mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            if (Vector3.Dot(t.localToWorldMatrix.inverse.transpose.MultiplyVector(mesh.normals[5]), Vector3.up) < 0)
            {
                for (int k = 0; k < indices.Count; k += 3) { int i = indices[k]; indices[k] = indices[k+1]; indices[k+1] = i; }
                mesh.SetTriangles(indices,0); mesh.RecalculateNormals();
            }
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            SetInteriorMesh(t, mesh, "KitchenOakSaddle");
            Material wood = Surface("SpringThresholdWalnut", new Color(.88f,.84f,.79f), .24f);
            wood.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(A+"Textures/furn_smoked_walnut.png");
            Record(wood); Skin(t, wood);
            return true;
        }

        static void ExtendClothOverlap(Transform leaf,float extension,ref Vector3 position,ref Vector3 scale)
        {
            float width=leaf.GetComponent<Renderer>().bounds.size.x * Mathf.Abs(scale.x/leaf.localScale.x);
            scale.x*=1+Mathf.Abs(extension)/width;
            position+=leaf.parent.InverseTransformVector(Vector3.right*extension*.5f);
        }

        static bool FitLoftCloth()
        {
            if (AssetDatabase.GetAssetPath(T("Loft_StarCurtain_FrontL").GetComponent<MeshFilter>().sharedMesh) == F+"Village_TailoredCloth0.asset") return false;
            var fabric = new Material(Shader.Find("Jeju/LoftWovenBlackout"));
            fabric.mainTexture = M("BlackoutLinen").mainTexture;
            string path = F + "SpringLoftWoven.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing) { EditorUtility.CopySerialized(fabric,existing); UnityEngine.Object.DestroyImmediate(fabric); fabric=existing; Record(fabric); }
            else AssetDatabase.CreateAsset(fabric,path);
            string[] names = { "Loft_StarCurtain_FrontL","Loft_StarCurtain_FrontR","Loft_StarCurtain_EastReturn","Loft_StarCurtain_WestFull","LoftWindowLining0","LoftWindowLining1" };
            int[] folds = {9,10,7,14,5,5};
            for (int n = 0; n < names.Length; n++)
            {
                Transform t = T(names[n]);
                bool side = n == 2 || n == 3;
                MeshRenderer r = t.GetComponent<MeshRenderer>();
                Bounds b = r.bounds;
                int segments = folds[n] * 12;
                const int rows = 6;
                var vertices = new List<Vector3>();
                var uv = new List<Vector2>();
                var indices = new List<int>();
                for (int h = 0; h <= rows; h++)
                    for (int j = 0; j <= segments; j++)
                    {
                        float u = (float)j / segments, v = (float)h / rows;
                        float wave = Mathf.Sin(u * folds[n] * 2 * Mathf.PI) * Mathf.Lerp(.013f,.009f,v);
                        float edge = Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Min(u,1-u)*18f));
                        Vector3 pt = b.center;
                        pt.y = Mathf.Lerp(b.min.y,b.max.y,v);
                        pt[side?2:0] = Mathf.Lerp(b.min[side?2:0],b.max[side?2:0],u);
                        pt[side?0:2] += wave*edge;
                        vertices.Add(t.InverseTransformPoint(pt));
                        uv.Add(new Vector2(u*(n>=4?.54f:1.12f),v*(n>=4?.65f:1.06f)));
                        if(h==0||j==0)continue;
                        int k = h*(segments+1)+j;
                        indices.AddRange(new[]{k-segments-2,k-1,k,k-segments-2,k,k-segments-1});
                    }
                var mesh = new Mesh();
                mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);
                mesh.RecalculateNormals();mesh.RecalculateBounds();SetInteriorMesh(t,mesh,"TailoredCloth"+n);
                // The baked visibility cells still refer to the imported renderer at its original
                // location. Register a new dynamic renderer for this animated mesh. The
                // rest of the house continues to use its existing baked visibility data.
                UnityEngine.Object.DestroyImmediate(r);
                r=t.gameObject.AddComponent<MeshRenderer>();
                r.sharedMaterial=fabric;r.allowOcclusionWhenDynamic=false;
                r.shadowCastingMode=ShadowCastingMode.TwoSided;
                r.lightmapIndex=-1;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject,0);
                Record(t.gameObject);Record(r);
            }
            var front = T("LoftBlackoutRail").GetComponent<JejuDoorController>();
            Vector3 offset = front.slideLeafLead.parent.InverseTransformVector(Vector3.back*.032f);
            front.leadClosedLocalPos += offset; front.leadOpenLocalPos += offset;
            front.slideLeafLead.localPosition+=offset;
            Record(front.slideLeafLead);
            ExtendClothOverlap(front.slideLeafMid, -.067f, ref front.midClosedLocalPos, ref front.midClosedLocalScale);
            ExtendClothOverlap(front.slideLeafLead, .067f, ref front.leadClosedLocalPos, ref front.leadClosedLocalScale);
            for (int i=0;i<2;i++){
                var grip=T("BlackoutGrip"+i).GetComponent<JejuRailGrip>();
                grip.closedPoint.x+=i==0?-.067f:.067f;Sync(grip);
            }
            Sync(front);
            var window=T("LoftWindowRail").GetComponent<JejuDoorController>();
            for(int i=0;i<window.additionalPanels.Length;i++)
            {
                var panel=window.additionalPanels[i];
                Vector3 delta=panel.parent.InverseTransformVector(Vector3.forward*(i==0?.018f:-.018f));
                window.additionalClosedPosition[i]+=delta;window.additionalOpenPosition[i]+=delta;
                panel.localPosition+=delta;Record(panel);
                float extension=i==0?-.062f:.062f;
                ExtendClothOverlap(panel,extension,ref window.additionalClosedPosition[i],ref window.additionalClosedScale[i]);
                var grip=T("LoftWindowGrip"+i).GetComponent<JejuRailGrip>();
                grip.closedPoint.x+=extension;Sync(grip);
            }
            Sync(window);
            return true;
        }
    }
}
