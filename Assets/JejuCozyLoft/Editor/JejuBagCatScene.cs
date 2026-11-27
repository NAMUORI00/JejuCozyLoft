using System.Collections.Generic;
using System.Linq;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using VRC.SDK3.Components;
using VRC.SDK3.Video.Components.AVPro;
using VRC.SDKBase;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static Mesh CatFootlightMesh()
        {
            var v=new List<Vector3>();var c=new List<Color32>();var t=new List<int>();
            var palette=new[]{new Color(.18f,.96f,.91f),new Color(1,.25f,.64f),new Color(1,.72f,.27f)};
            void Quad(Vector3 a,Vector3 b,Vector3 d,Vector3 e,Color start,Color end){
                int i=v.Count;v.AddRange(new[]{a,b,d,e});c.AddRange(new Color32[]{start,start,end,end});t.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
            }
            Vector3 Rad(float angle,float radius,float y)=>V(Mathf.Cos(angle)*radius,y,Mathf.Sin(angle)*radius);
            for(int band=0;band<3;band++)for(int j=0;j<84;j++){
                if((j+3*band)%28>19)continue;
                float a=j*2f*Mathf.PI/84,b=(j+1)*2f*Mathf.PI/84,r=.35f+band*.13f;
                var colour=palette[(j/28+band)%3];colour.a=.68f;
                Quad(Rad(a,r,.009f),Rad(b,r,.009f),Rad(b,r+.010f,.009f),Rad(a,r+.010f,.009f),colour,colour);
            }
            for(int j=0;j<9;j++){
                float a=j*2*Mathf.PI/9;
                var colour=palette[j%3];colour.a=.35f;var clear=colour;clear.a=0;
                Quad(Rad(a-.012f,.42f,.009f),Rad(a+.012f,.42f,.009f),Rad(a+.115f,.66f,.39f),Rad(a-.115f,.66f,.39f),colour,clear);
                Vector3 mid=Rad(a,.51f+.056f*(j%2),.25f+.06f*(j%3));
                Vector3 tangent=Rad(a+Mathf.PI/2,.033f,0);
                colour.a=.83f;
                for(int i=0;i<4;i++){
                    float th=i*Mathf.PI*.5f;
                    Vector3 Tip(float f,float r)=>mid+(tangent*Mathf.Cos(f)+Vector3.up*.042f*Mathf.Sin(f))*r;
                    Quad(mid,Tip(th-.785f,.19f),Tip(th,1),Tip(th+.785f,.19f),colour,colour);
                }
            }
            // Interlocking triangles and a ring of diamond ticks trace around the cat at the drop.
            for(int j=0;j<6;j++){
                float a=j*Mathf.PI/3f+.20f;
                var p=Rad(a,.69f,.012f);var q=Rad(a+Mathf.PI*2/3f,.69f,.012f);
                var normal=Vector3.Cross((q-p).normalized,Vector3.up)*.0045f;
                var col=palette[j%3];col.a=.8f;Quad(p-normal,p+normal,q+normal,q-normal,col,col);
            }
            for(int j=0;j<24;j++){
                float a=j*Mathf.PI/12f;var col=palette[j%3];col.a=.7f;
                Quad(Rad(a,.72f,.016f),Rad(a+.022f,.76f,.016f),Rad(a,.80f,.016f),Rad(a-.022f,.76f,.016f),col,col);
            }
            var uv = Enumerable.Repeat(Vector2.zero,v.Count).ToList();
            for (int j=0;j<48;j++)
            {
                float angle = j * Mathf.PI / 24f;
                Color col = Color.HSVToRGB((j % 16)/16f, .70f, 1f);
                col.a = .84f;
                Vector3 left=Rad(angle-.034f,.85f,.018f), right=Rad(angle+.034f,.85f,.018f);
                Quad(left,right,right+Vector3.up*.56f,left+Vector3.up*.56f,col,col);
                int band = j%16<8 ? j%16 : 15-j%16;
                uv.Add(new Vector2(band+1,0)); uv.Add(new Vector2(band+1,0));
                uv.Add(new Vector2(band+1,1)); uv.Add(new Vector2(band+1,1));
            }
            var mesh=new Mesh();mesh.SetVertices(v);mesh.SetColors(c);mesh.SetUVs(0,uv);
            mesh.SetTriangles(t,0);mesh.RecalculateBounds();mesh.bounds=new Bounds(Vector3.up*.45f,new Vector3(2.6f,1.25f,2.6f));return mesh;
        }
        // Cut through both the printed face and its cardboard backing, preserving the print UVs.
        static void CutCartonHandhold(MeshFilter filter, Vector3 center)
        {
            var mesh = Object.Instantiate(filter.sharedMesh);
            var vertices = mesh.vertices.ToList(); var normals = mesh.normals.ToList(); var uv = mesh.uv.ToList();
            Vector3 c = filter.transform.InverseTransformPoint(center);
            Vector2 half = new Vector2(.028f,.015f);
            var planes = new[] {Vector2.left,Vector2.right,Vector2.down,Vector2.up};
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                var result = new List<int>();var source = mesh.GetTriangles(sub);
                for (int k=0; k<source.Length; k+=3)
                {
                    var inside = new List<int> {source[k],source[k+1],source[k+2]};
                    if (inside.Any(j => Mathf.Abs(vertices[j].z-c.z)>.003f)) { result.AddRange(inside); continue; }
                    foreach (Vector2 plane in planes)
                    {
                        var keep = new List<int>(); var rest = new List<int>();
                        float limit = Mathf.Abs(plane.x)*half.x + Mathf.Abs(plane.y)*half.y;
                        for(int j=0;j<inside.Count;j++)
                        {
                            int a=inside[j],b=inside[(j+1)%inside.Count];
                            float d=Vector2.Dot(plane,(Vector2)(vertices[a]-c))-limit;
                            float e=Vector2.Dot(plane,(Vector2)(vertices[b]-c))-limit;
                            (d>0 ? keep : rest).Add(a);
                            if((d>0)==(e>0))continue;
                            float t=d/(d-e);int h=vertices.Count;
                            vertices.Add(Vector3.Lerp(vertices[a],vertices[b],t));
                            normals.Add(Vector3.Lerp(normals[a],normals[b],t));uv.Add(Vector2.Lerp(uv[a],uv[b],t));
                            keep.Add(h);rest.Add(h);
                        }
                        for(int j=2;j<keep.Count;j++) result.AddRange(new[]{keep[0],keep[j-1],keep[j]});
                        inside=rest;
                    }
                }
                // Add intersections before assigning indices outside the original vertex range.
                mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetTriangles(result,sub,false);
            }
            mesh.RecalculateBounds();mesh.RecalculateTangents();
            filter.sharedMesh=SaveBlockMesh(mesh,"CartonHandhold");Record(filter);
        }

        static void OpenCitrusRim(Transform rim)
        {
            var filter=rim.GetComponent<MeshFilter>();var b=filter.sharedMesh.bounds;
            var rings=new List<Vector3[]>();
            foreach(var section in new[]{new Vector2(.94f,-1),new Vector2(1,-.72f),new Vector2(1,.66f),
                new Vector2(.97f,1),new Vector2(.86f,1),new Vector2(.83f,.66f),new Vector2(.83f,-1)})
            {
                var ring=new Vector3[40];
                for(int j=0;j<ring.Length;j++){
                    float a=2f*Mathf.PI*j/ring.Length;
                    ring[j]=b.center+V(Mathf.Cos(a)*b.extents.x*section.x,b.extents.y*section.y,Mathf.Sin(a)*b.extents.z*section.x);
                }
                rings.Add(ring);
            }
            filter.sharedMesh=SaveBlockMesh(RingSurface(rings,false,false),"OpenCitrusPotRim");Record(filter);
        }

        static bool FitCatPockets(JejuBagCat show)
        {
            const float hitWidth = .045f;
            var cartonMesh=T("YukgaejangCase24").GetComponent<MeshFilter>();
            var fitted = AssetDatabase.LoadAssetAtPath<Mesh>(F+"Village_CartonHandhold.asset");
            if (fitted && cartonMesh.sharedMesh == fitted) return false;
            var bag = T("TiedHouseholdBag").GetComponentInChildren<MeshFilter>();
            var bagBounds = bag.GetComponent<Renderer>().bounds;
            var carton = T("YukgaejangCase24").GetComponent<Renderer>().bounds;
            var soil = T("TangerineTree_Soil").GetComponent<Renderer>().bounds;

            // Sample the actual plastic beside the knot, where the folds have different heights.
            var bagProbe = bag.gameObject.AddComponent<MeshCollider>();
            bagProbe.sharedMesh = bag.sharedMesh;
            Vector3 above = bagBounds.center + V(.050f, bagBounds.extents.y + .06f, .060f);
            Vector3 seam, normal;
            try
            {
                Physics.SyncTransforms();
                if (!bagProbe.Raycast(new Ray(above, Vector3.down), out var contact, bagBounds.size.y + .12f))
                    throw new System.InvalidOperationException("Could not locate the bag fold.");
                seam = contact.point;normal = contact.normal;
            }
            finally { Object.DestroyImmediate(bagProbe); }

            Vector3 handhold=V(carton.center.x-.102f,carton.max.y-.034f,carton.min.z);
            CutCartonHandhold(cartonMesh,handhold);
            OpenCitrusRim(T("TangerineTree_PotRim"));
            // Keep the soil above the pot body's cap, below the rolled rim.
            var soilTransform=T("TangerineTree_Soil");
            soilTransform.position+=Vector3.up*(T("TangerineTree_Pot").GetComponent<Renderer>().bounds.max.y+.006f-soil.max.y);
            Record(soilTransform);soil=soilTransform.GetComponent<Renderer>().bounds;
            var points = new[] { seam, handhold, V(soil.center.x+.114f, soil.max.y, soil.center.z+.117f) };
            for (int i = 0; i < points.Length; i++)
            {
                var site = show.sites[i];
                var hit = site.GetComponent<BoxCollider>();
                var pocket = show.clues[i].transform;
                pocket.position = points[i] + (i==1 ? Vector3.back*.003f : Vector3.up*.002f);
                pocket.rotation = i==0 ? Quaternion.FromToRotation(Vector3.up,normal)*Quaternion.Euler(0,155,0)
                    : Quaternion.Euler(0,i==1?180f:15f,0);
                hit.center = hit.transform.InverseTransformPoint(pocket.position);
                hit.size = V(hitWidth, .028f, hitWidth);
                hit.enabled = false;
                var udon = UdonSharpEditorUtility.GetBackingUdonBehaviour(site);
                udon.proximity = .30f;
                Record(udon); Record(hit); Record(pocket);
            }
            show.idleCat.localScale = Vector3.one * .085f;
            show.idleCat.position = show.clues[0].transform.position - show.clues[0].transform.up * .027f;
            show.idleCat.rotation=show.clues[0].transform.rotation;
            Record(show.idleCat);
            return true;
        }

        static bool FitBagCat()
        {
            var existing = root.Find("HouseholdBagSurprise");
            if (existing)
            {
                var current = existing.GetComponent<JejuBagCat>();
                return FitCatPockets(current) | FitConcert(current);
            }
            var bag=T("TiedHouseholdBag");
            var bounds=bag.GetComponentInChildren<Renderer>().bounds;
            var secret=New("HouseholdBagSurprise",bounds.center);
            var use=secret.gameObject.AddComponent<BoxCollider>();use.isTrigger=true;use.size=bounds.size+V(.014f,.012f,.014f);
            var rig=New("Tabby performance",bounds.center,secret);
            Material Mat(string name,string shader){
                var path=F+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!m){m=new Material(Shader.Find(shader));AssetDatabase.CreateAsset(m,path);}
                return m;
            }
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(A+"Models/OiiaCat/Oiiaioooooiai Cat.fbx");
            var sourceTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(A+"Models/OiiaCat/Muchkin2.png");
            var fur=Mat("OiiaOriginalCoat","Standard");
            fur.mainTexture=sourceTexture;fur.color=Color.white;fur.SetFloat("_Glossiness",.11f);
            // Exclude the cat from the blackout projector so the artwork catches the stage spots.
            fur.SetOverrideTag("IgnoreProjector","True");
            fur.EnableKeyword("_EMISSION");fur.SetTexture("_EmissionMap",sourceTexture);
            fur.SetColor("_EmissionColor",new Color(.17f,.17f,.17f));
            fur.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;Record(fur);
            Transform OriginalCat(Transform parent,out SkinnedMeshRenderer skin){
                var pivot=New("Oiiaioooooiai Cat - Zhuier",parent.position,parent);
                var body=Object.Instantiate(model,pivot).transform;
                body.localPosition=Vector3.zero;body.localRotation=Quaternion.Euler(180f,0,0);
                var animator=body.GetComponentInChildren<Animator>();if(animator)Object.DestroyImmediate(animator);
                skin=body.GetComponentInChildren<SkinnedMeshRenderer>(true);
                skin.sharedMaterial=fur;skin.updateWhenOffscreen=false;
                skin.gameObject.layer=LayerMask.NameToLayer("Interactive");
                var pose=new Mesh();skin.BakeMesh(pose);var skinned=skin.transform;
                float soles=pose.vertices.Min(v=>skinned.TransformPoint(v).y);Object.DestroyImmediate(pose);
                body.localPosition+=Vector3.up*(pivot.position.y-soles);
                return pivot;
            }
            var cat=OriginalCat(rig,out var skin);
            var rug=T("Lounge_WovenRug").GetComponent<Renderer>().bounds;
            var spot=V(rug.center.x+.32f,rug.max.y+.005f,rug.center.z+.09f);
            var ring=New("Rug footlights",spot,secret);
            ring.gameObject.AddComponent<MeshFilter>().sharedMesh=SaveBlockMesh(CatFootlightMesh(),"LoafFootlights");
            var render=ring.gameObject.AddComponent<MeshRenderer>();render.sharedMaterial=Mat("LoafFootlights","Jeju/Loaf Footlights");
            render.shadowCastingMode=ShadowCastingMode.Off;render.receiveShadows=false;
            var audio=rig.gameObject.AddComponent<AudioSource>();
            audio.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(A+"Audio/LoafShuffle.wav");
            audio.playOnAwake=false;audio.loop=false;audio.spatialBlend=1;audio.dopplerLevel=0;audio.volume=.51f;
            audio.minDistance=1.15f;audio.maxDistance=10f;audio.rolloffMode=AudioRolloffMode.Linear;
            var spatial=rig.gameObject.AddComponent<VRCSpatialAudioSource>();
            audio.spatialize=true;spatial.UseAudioSourceVolumeCurve=true;spatial.Gain=0;spatial.Near=1.15f;spatial.Far=10f;spatial.EnableSpatialization=true;
            var show=secret.gameObject.AddUdonSharpComponent<JejuBagCat>();
            show.actor=rig;show.tabby=cat;show.halo=ring;show.score=audio;
            show.entrySlider=T("Jungmun_InteractTrigger").GetComponent<JejuDoorController>();
            show.marks=new[]{V(bounds.center.x,bounds.max.y-.075f,bounds.center.z),V(2.73f,-.057f,1.92f),
                V(3.74f,-.057f,1.97f),V(4.17f,-.057f,1.89f),V(4.17f,.013f,.89f),V(3.32f,.013f,.44f),spot};
            show.skin=skin;
            show.terraceSlider=T("Terrace_CafeDoor_InteractTrigger").GetComponent<JejuDoorController>();
            var carton=T("YukgaejangCase24").GetComponent<Renderer>().bounds;
            var pot=T("TangerineTree_Pot").GetComponent<Renderer>().bounds;
            var sites=new JejuBagCat[3]{show,null,null};
            var boundsBySite=new[]{bounds,carton,pot};
            for(int i=1;i<sites.Length;i++){
                var b=boundsBySite[i];var t=New(i==1?"Noodle carton surprise":"Mandarin pot surprise",b.center,secret);
                var hit=t.gameObject.AddComponent<BoxCollider>();hit.isTrigger=true;hit.size=b.size+V(.018f,.012f,.018f);hit.enabled=false;
                var proxy=t.gameObject.AddUdonSharpComponent<JejuBagCat>();
                proxy.director=show;proxy.siteIndex=i;proxy.InteractionText="살펴보기";Sync(proxy);
                var ub=UdonSharpEditorUtility.GetBackingUdonBehaviour(proxy);ub.proximity=2f;Record(ub);sites[i]=proxy;
            }
            show.sites=sites;
            show.cartonMarks=new[]{V(carton.center.x,.13f,carton.min.z+.07f),V(5.75f,.008f,.61f),V(5.47f,.008f,.32f),
                V(5.06f,.008f,.14f),V(4.37f,.008f,.10f),V(3.02f,.008f,.31f),spot};
            show.terraceMarks=new[]{V(pot.center.x+.13f,pot.max.y-.07f,pot.center.z+.03f),V(.64f,.028f,-4.03f),
                V(-.38f,.028f,-3.67f),V(-1.24f,.028f,-3.37f),V(-1.24f,.024f,-2.28f),V(-1.05f,.024f,-1.42f),spot};
            show.clues=new[]{New("Bag hiding point",V(bounds.center.x+.045f,bounds.max.y-.16f,bounds.center.z),secret).gameObject,
                New("Carton hiding point",V(carton.center.x,.093f,carton.min.z+.078f),secret).gameObject,
                New("Pot hiding point",V(pot.center.x+.116f,pot.max.y-.15f,pot.center.z+.036f),secret).gameObject};
            show.idleCat=OriginalCat(secret,out var idleSkin);show.idleCat.localScale=Vector3.one*.44f;
            show.idleCat.position=show.clues[0].transform.position;
            // Project on world geometry only. Both avatar layers, UI and the performance remain clear.
            int scenery=LayerMask.GetMask("Default","Environment","Walkthrough");
            var projector=New("Living room blackout",V(spot.x,4.48f,spot.z),secret).gameObject.AddComponent<Projector>();
            projector.transform.rotation=Quaternion.Euler(90f,0,0);projector.orthographic=true;projector.orthographicSize=3.78f;
            projector.aspectRatio=1.32f;projector.nearClipPlane=.05f;projector.farClipPlane=4.80f;projector.ignoreLayers=~scenery;
            projector.material=Mat("LoafRoomDimmer","Jeju/Loaf Room Dimmer");projector.gameObject.SetActive(false);show.dimmer=projector.gameObject;show.projection=projector.material;
            var portraitLight=original.Select(t=>t?t.GetComponent<JejuPlayerRosterController>():null).First(r=>r && r.profileFillLight).profileFillLight;
            show.houseLights=original.Select(t=>t?t.GetComponent<Light>():null).Where(l=>l && l!=portraitLight && l.type!=LightType.Directional &&
                l.transform.position.x>=-3.55f && l.transform.position.x<4.8f && Mathf.Abs(l.transform.position.z)<2.86f &&
                l.transform.position.y>=0 && l.transform.position.y<5.30f).ToArray();
            show.danceLights=new Light[2];
            for(int i=0;i<2;i++){
                var lamp=New("Spinning colour wash",spot+V(i==0?-1.15f:1.15f,1.45f,i==0?.80f:-.80f),ring).gameObject.AddComponent<Light>();
                lamp.type=LightType.Spot;lamp.range=3.8f;lamp.spotAngle=49f;lamp.shadows=LightShadows.None;
                lamp.color=i==0?new Color(.24f,.95f,.97f):new Color(1f,.23f,.61f);lamp.cullingMask=scenery|LayerMask.GetMask("Interactive");
                lamp.transform.rotation=Quaternion.LookRotation(spot+Vector3.up*.16f-lamp.transform.position);
                show.danceLights[i]=lamp;
            }
            show.glyphs=render;
            show.credit=New("Artist credit",spot+Vector3.up*.61f,secret);
            var label=show.credit.gameObject.AddComponent<TextMesh>();label.text="Oiiaioooooiai Cat  /  Zhuier  /  CC BY 4.0";
            label.anchor=TextAnchor.MiddleCenter;label.fontSize=48;label.characterSize=.013f;
            label.color=new Color(.89f,.85f,.73f);show.credit.gameObject.SetActive(false);
            show.InteractionText="살펴보기";Sync(show);
            var backing=UdonSharpEditorUtility.GetBackingUdonBehaviour(show);backing.proximity=2f;Record(backing);
            rig.gameObject.SetActive(false);ring.gameObject.SetActive(false);
            FitCatPockets(show);
            FitConcert(show);
            return true;
        }

        static bool FitConcert(JejuBagCat show)
        {
            if (show.concert) return FitConcertAudioGates(show);
            var host=show.gameObject;
            show.concert=host.AddComponent<VRCAVProVideoPlayer>();
            var playerConfig=new SerializedObject(show.concert);
            playerConfig.FindProperty("maximumResolution").intValue=360;
            playerConfig.FindProperty("autoPlay").boolValue=false;playerConfig.FindProperty("loop").boolValue=false;
            playerConfig.ApplyModifiedPropertiesWithoutUndo();
            show.concert.EnableAutomaticResync=false;
            var spk=host.AddComponent<VRCAVProVideoSpeaker>();
            var speakerConfig=new SerializedObject(spk);
            speakerConfig.FindProperty("videoPlayer").objectReferenceValue=show.concert;
            speakerConfig.ApplyModifiedPropertiesWithoutUndo();
            var original=show.score;
            var spatial=original.GetComponent<VRCSpatialAudioSource>();
            if(spatial) Object.DestroyImmediate(spatial);
            Object.DestroyImmediate(original);
            show.score=host.GetComponent<AudioSource>();
            if(!show.score)show.score=host.AddComponent<AudioSource>();
            show.score.playOnAwake=false;show.score.spatialBlend=0;show.score.priority=0;show.score.volume=.72f;
            var localAudio=host.GetComponent<VRCSpatialAudioSource>();
            if(!localAudio)localAudio=host.AddComponent<VRCSpatialAudioSource>();
            localAudio.EnableSpatialization=false;
            show.musicVideo=new VRCUrl("https://www.youtube.com/watch?v=IxX_QHay02M");
            var objects=host.scene.GetRootGameObjects();
            show.worldSounds=objects.SelectMany(o=>o.GetComponentsInChildren<AudioSource>(true)).Where(a=>a!=show.score).ToArray();
            show.comfort=objects.SelectMany(o=>o.GetComponentsInChildren<JejuComfortPanelController>(true)).First(p=>p.videoPlayer);
            show.halo.GetComponent<MeshFilter>().sharedMesh=SaveBlockMesh(CatFootlightMesh(),"LoafFootlights");

            // Bake the spin silhouette once. The four unskinned performers share one mesh and material.
            var mesh=new Mesh();
            float originalWeight=show.skin.GetBlendShapeWeight(0);
            show.skin.SetBlendShapeWeight(0,100f);
            show.skin.BakeMesh(mesh);show.skin.SetBlendShapeWeight(0,originalWeight);
            Matrix4x4 toPivot=show.tabby.worldToLocalMatrix*show.skin.transform.localToWorldMatrix;
            var vertices=mesh.vertices;var normals=mesh.normals;
            for(int i=0;i<vertices.Length;i++){vertices[i]=toPivot.MultiplyPoint3x4(vertices[i]);normals[i]=toPivot.inverse.transpose.MultiplyVector(normals[i]).normalized;}
            mesh.vertices=vertices;mesh.normals=normals;mesh.RecalculateBounds();
            var shared=SaveBlockMesh(mesh,"ConcertCatDouble");
            var orbit=New("Cat chorus",show.halo.position,show.transform);
            show.doubles=new Transform[4];
            for(int j=0;j<show.doubles.Length;j++)
            {
                var copy=New("Orbit "+(j+1),orbit.position,orbit);show.doubles[j]=copy;
                copy.gameObject.layer=show.skin.gameObject.layer;
                copy.gameObject.AddComponent<MeshFilter>().sharedMesh=shared;
                var render=copy.gameObject.AddComponent<MeshRenderer>();render.sharedMaterial=show.skin.sharedMaterial;
                render.shadowCastingMode=ShadowCastingMode.Off;copy.gameObject.SetActive(false);
            }
            Record(show.score);Record(spk);Record(show.concert);Sync(show);
            FitConcertAudioGates(show);
            return true;
        }

        static bool FitConcertAudioGates(JejuBagCat show)
        {
            if (show.mediaSilencers != null && show.mediaSilencers.Length > 0) return false;
            // The shared television can change its AudioSource.mute mid-frame. Keep its transport
            // running behind a silent dry/wet mix while the finder listens to the private player.
            var sources = new HashSet<AudioSource>();
            var controller = new SerializedObject(show.comfort.videoPlayer);
            var outputs = controller.FindProperty("_audioSources");
            for (int i = 0; i < outputs.arraySize; i++)
            {
                var output = outputs.GetArrayElementAtIndex(i).objectReferenceValue as AudioSource;
                if (output) sources.Add(output);
            }
            foreach (var source in show.worldSounds)
                if (source && source.GetComponent<Yamadev.YamaStream.YamaPlayerAudioSource>()) sources.Add(source);
            if (sources.Count == 0) throw new System.InvalidOperationException("Missing television speakers");
            show.mediaSilencers = sources.OrderBy(source => source.name).Select(source =>
            {
                var gate = source.gameObject.AddComponent<AudioEchoFilter>();
                gate.delay = 10f;
                gate.decayRatio = 0f;
                gate.dryMix = 0f;
                gate.wetMix = 0f;
                gate.enabled = false;
                Record(gate);
                return gate;
            }).ToArray();
            foreach (var site in show.sites)
            {
                var backing = UdonSharpEditorUtility.GetBackingUdonBehaviour(site);
                backing.SyncMethod = VRC.SDKBase.Networking.SyncType.Manual;
                Record(backing);
            }
            Sync(show);
            return true;
        }
    }
}