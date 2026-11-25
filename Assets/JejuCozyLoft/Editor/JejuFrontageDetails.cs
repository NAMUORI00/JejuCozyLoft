using System;
using System.Linq;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JejuCozyLoft.Editor
{
    public static class JejuFrontageDetails
    {
        const string Root="Assets/JejuCozyLoft";

        static void FitCoastalCanopy(Transform original, Transform imported)
        {
            // Use the published coastal canopy's UVs, vertex colors and islands for all unaffected trees.
            var source = original.GetComponent<MeshFilter>().sharedMesh;
            var path = Root + "/Models/CoastalGardenCanopies.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = UnityEngine.Object.Instantiate(source);
                AssetDatabase.CreateAsset(mesh, path);
            }
            else EditorUtility.CopySerialized(source, mesh);
            mesh.name = "Coastal and garden canopies";
            var vertices = source.vertices;
            var owners = Enumerable.Range(0, vertices.Length).ToArray();
            int RootOf(int n) { while (owners[n] != n) { owners[n] = owners[owners[n]]; n = owners[n]; } return n; }
            var faces = source.triangles;
            for (int i = 0; i < faces.Length; i += 3)
            {
                int root = RootOf(faces[i]);
                owners[RootOf(faces[i + 1])] = root;
                owners[RootOf(faces[i + 2])] = root;
            }
            var centers = new Vector3[vertices.Length];
            var sizes = new int[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                int root = RootOf(i);
                centers[root] += original.TransformPoint(vertices[i]); sizes[root]++;
            }
            for (int i = 0; i < vertices.Length; i++)
            {
                int root = RootOf(i); var center = centers[root] / sizes[root];
                var pos = new Vector2(center.x, center.z);
                float a = (pos - new Vector2(6.5f, 4.8f)).sqrMagnitude;
                float b = (pos - new Vector2(.9f, 6.2f)).sqrMagnitude;
                if (center.z <= 2.15f || Mathf.Min(a, b) >= 4.25f * 4.25f) continue;
                vertices[i] += original.InverseTransformVector(a < b ? new Vector3(4.25f,0,.4f) : new Vector3(-3.65f,0,.25f));
            }
            mesh.vertices = vertices; mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
            var foliage = original.parent.Find("CoastalGardenCanopies");
            if (foliage == null)
            {
                foliage = new GameObject("CoastalGardenCanopies", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                foliage.SetParent(original.parent, false);
            }
            foliage.localPosition = original.localPosition; foliage.localRotation = original.localRotation; foliage.localScale = original.localScale;
            foliage.GetComponent<MeshFilter>().sharedMesh = mesh;
            foliage.GetComponent<MeshRenderer>().sharedMaterials = original.GetComponent<MeshRenderer>().sharedMaterials;
            var replaced = imported.GetComponent<MeshRenderer>();
            replaced.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(replaced);
        }

        static Material FitEvergreens(Transform world, Transform backdrop)
        {
            // Middle-distance garden planting. Keep the line from the courtyard gate to the summit open.
            var grove = world.Find("InlandGardenTrees");
            if (grove == null)
            {
                grove = new GameObject("InlandGardenTrees", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                grove.SetParent(world, false);
            }
            var vertices = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var triangles = new System.Collections.Generic.List<int>();
            var terrain = world.GetComponentsInChildren<MeshFilter>(true).First(f => f.name == "Inland_Hallasan");
            var terrainPoints = terrain.sharedMesh.vertices.Select(v => terrain.transform.TransformPoint(v)).ToArray();
            // The DEM has regular spacing. Interpolate its heights so the trees follow each slope.
            var xs = terrainPoints.Select(p => Mathf.RoundToInt(p.x * 1000)).Distinct().OrderBy(x => x).ToArray();
            var zs = terrainPoints.Select(p => Mathf.RoundToInt(p.z * 1000)).Distinct().OrderBy(z => z).ToArray();
            float GridX(float x) => Mathf.InverseLerp(xs[0], xs[xs.Length - 1], x * 1000) * (xs.Length - 1);
            float GridZ(float z) => Mathf.InverseLerp(zs[0], zs[zs.Length - 1], z * 1000) * (zs.Length - 1);
            var heights = new float[xs.Length, zs.Length];
            foreach (var p in terrainPoints)
                heights[Mathf.RoundToInt(GridX(p.x)), Mathf.RoundToInt(GridZ(p.z))] = p.y;
            float Surface(float x, float z, float fallback)
            {
                if (z * 1000 < zs[0]) return fallback;
                float u = GridX(x), v = GridZ(z);
                int i = Mathf.Min(Mathf.FloorToInt(u), xs.Length - 2);
                int j = Mathf.Min(Mathf.FloorToInt(v), zs.Length - 2);
                float near = Mathf.Lerp(heights[i,j], heights[i+1,j], u-i);
                float far = Mathf.Lerp(heights[i,j+1], heights[i+1,j+1], u-i);
                return Mathf.Lerp(near, far, v-j) - .055f;
            }
            void Plant(float x, float z, float height, bool pine, float angle, float ground = -.20f)
            {
                ground = Surface(x, z, ground);
                float width = height * (pine ? 1.04f : .91f);
                // Crossed cutouts keep their volume visible when the player walks across the courtyard.
                for (int face = 0; face < 2; face++)
                {
                    float yaw = (angle + 80f * face) * Mathf.Deg2Rad;
                    var right = new Vector3(Mathf.Cos(yaw), 0, Mathf.Sin(yaw)) * (width * .5f);
                    var foot = new Vector3(x, ground, z);
                    var top = foot + Vector3.up * height;
                    int start = vertices.Count;
                    vertices.Add(foot - right); vertices.Add(foot + right);
                    vertices.Add(top + right); vertices.Add(top - right);
                    float left = pine ? .002f : .502f;
                    float end = left + .496f;
                    uvs.Add(new Vector2(left, 0)); uvs.Add(new Vector2(end, 0));
                    uvs.Add(new Vector2(end, 1)); uvs.Add(new Vector2(left, 1));
                    triangles.AddRange(new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
                }
            }
            Plant(-.95f, 13.5f, 2.45f, false, -18);
            Plant(-3.2f, 15.7f, 3.65f, true, 12);
            Plant(7.35f, 13.4f, 2.4f, false, 4);
            Plant(-1.45f, 17, 3.0f, false, -6); Plant(-2.95f, 18.3f, 3.8f, true, 24);
            Plant(-4.82f, 20, 2.8f, false, -17); Plant(8.3f, 23.3f, 3.7f, true, -7);
            Plant(10.1f, 25.1f, 3.2f, false, 18); Plant(13, 29, 4.4f, true, -4);
            Plant(.70f, 27, 2.65f, false, -8); Plant(-3.6f, 33.1f, 3.5f, false, 19);
            Plant(-8, 34, 4.5f, true, -23); Plant(-13, 32, 3.8f, false, 4);
            Plant(17.1f, 27.4f, 4.7f, true, 17);
            for (int j = 0; j < 13; j++)
                Plant(-14f + j * 2.85f, 43f + 2f * Mathf.Sin(j * 2.3f), 2.3f + .6f * Mathf.Sin(j * 1.7f), j % 3 == 0, j * 29, -.08f);

            // Small stands break up the transition from orchard plots to the continuous mountain canopy.
            var planting = new System.Random(11963);
            float Range(float min, float max) => Mathf.Lerp(min, max, (float)planting.NextDouble());
            for (int stand = 0; stand < 92; stand++)
            {
                float x = Range(-93, 95), z = Range(53, 138);
                int count = planting.Next(6, 14);
                for (int k = 0; k < count; k++)
                {
                    float angle = Range(0, Mathf.PI * 2);
                    float radius = 4.4f * Mathf.Sqrt(Range(0, 1));
                    Plant(x + Mathf.Cos(angle)*radius, z + Mathf.Sin(angle)*radius,
                        Range(.40f, 1.03f), planting.Next(4) == 0, Range(-40, 40));
                }
            }

            string meshPath = Root + "/Models/InlandGardenTrees.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null) { mesh = new Mesh(); mesh.name = "Garden evergreens"; AssetDatabase.CreateAsset(mesh, meshPath); }
            mesh.Clear(); mesh.SetVertices(vertices); mesh.SetUVs(0, uvs); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
            string matPath = Root + "/Materials/Inland_Evergreens.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(Shader.Find("Jeju/InlandEvergreens")); AssetDatabase.CreateAsset(mat, matPath); }
            mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/jeju_evergreen_atlas.png");
            EditorUtility.SetDirty(mat);
            grove.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = grove.GetComponent<MeshRenderer>(); renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var item in backdrop.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!item.name.StartsWith("Inland_OrchardCrown_") && !item.name.StartsWith("Inland_OrchardTrunk_")) continue;
                item.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            }
            return mat;
        }


        public static void Apply(Scene scene)
        {
            var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
            var world=all.First(t=>t.name=="WorldRoot");
            var wing=world.Find("KitchenWing");
            if(wing==null)return;
            var backdrop=world.Find("InlandBackdrop");
            if(backdrop==null)
            {
                var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Models/InlandBackdrop.fbx");
                if(asset==null)throw new InvalidOperationException("Missing inland landscape model");
                backdrop=((GameObject)PrefabUtility.InstantiatePrefab(asset,world)).transform;
                backdrop.name="InlandBackdrop";
            }
            Material MaterialAt(string n)=>AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/"+n+".mat");
            foreach(var mr in backdrop.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats=mr.sharedMaterials;
                for(int i=0;i<mats.Length;i++){
                    if(mats[i]==null)continue;
                    var authored=MaterialAt(mats[i].name);
                    if(mats[i].name=="Mat_PlasterWall")authored=MaterialAt("Inland_MineralRender");
                    if(mr.name.StartsWith("Inland_OrchardWall"))authored=MaterialAt("Inland_Basalt");
                    if(authored!=null)mats[i]=authored;
                }
                mr.sharedMaterials=mats;
                // These distant props receive probe and directional lighting and need no lightmap allocation.
                GameObjectUtility.SetStaticEditorFlags(mr.gameObject,StaticEditorFlags.OccludeeStatic | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
                PrefabUtility.RecordPrefabInstancePropertyModifications(mr);
                PrefabUtility.RecordPrefabInstancePropertyModifications(mr.gameObject);
            }
            foreach(var mr in wing.GetComponentsInChildren<MeshRenderer>())
            {
                string source=mr.name=="Inland_CoastalPine" || mr.name=="Inland_GardenPine"?"JejuGardenTree_06":mr.name.StartsWith("Inland_Evergreen_")?"CC0_GardenShrub_06":null;
                if(source==null)continue;
                var reference=all.First(t=>t.name==source).GetComponent<MeshRenderer>();
                var filter=mr.GetComponent<MeshFilter>();
                filter.sharedMesh=reference.GetComponent<MeshFilter>().sharedMesh;
                mr.sharedMaterials=reference.sharedMaterials;
                PrefabUtility.RecordPrefabInstancePropertyModifications(mr);
                PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
            }
            var controller=all.Select(t=>t.GetComponent<JejuTimeWeatherController>()).First(t=>t!=null);
            var weatherMats=controller.outdoorWeatherMaterials.ToList();
            FitCoastalCanopy(all.First(t => t.name == "Jeju_DeciduousTree_Leaves"), wing.GetComponentsInChildren<Transform>(true).First(t => t.name == "Inland_RelocatedCanopies"));
            var basalt = MaterialAt("Inland_Basalt");
            basalt.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/jeju_basalt_diff.jpg");
            basalt.SetTexture("_StoneNormal", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/jeju_basalt_norm.jpg"));
            basalt.SetFloat("_LavaStone", 1);
            EditorUtility.SetDirty(basalt);
            var foliage=FitEvergreens(world, backdrop);
            if(!weatherMats.Contains(foliage))weatherMats.Add(foliage);
            var atlas=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Textures/inland_window_atlas.png");
            if(atlas==null)throw new InvalidOperationException("Window atlas is missing");
            void Glaze(string house,float center,float width,int firstPane)
            {
                var mr=wing.GetComponentsInChildren<MeshRenderer>().First(r=>r.name.StartsWith("Inland_"+house+"_") && r.name.EndsWith("VillageWindows"));
                string name="Inland_Glass"+house;
                var m=MaterialAt(name);
                if(m==null){m=new Material(Shader.Find("Jeju/InlandLandscape"));AssetDatabase.CreateAsset(m,Root+"/Materials/"+name+".mat");}
                m.mainTexture=atlas;m.SetFloat("_Glazing",1f);m.SetVector("_Pane",new Vector4(center,width,firstPane,0));
                mr.sharedMaterial=m;EditorUtility.SetDirty(m);PrefabUtility.RecordPrefabInstancePropertyModifications(mr);
                if(!weatherMats.Contains(m))weatherMats.Add(m);
            }
            Glaze("CourtyardHouse",-6.9f,6.7f,0);
            Glaze("GardenHouse",9.6f,7.6f,2);
            Glaze("Studio",-12.15f,5.21f,1);
            controller.outdoorWeatherMaterials=weatherMats.ToArray();
            UdonSharpEditorUtility.CopyProxyToUdon(controller);EditorUtility.SetDirty(controller);
            EditorSceneManager.MarkSceneDirty(scene);
        }
    }
}
