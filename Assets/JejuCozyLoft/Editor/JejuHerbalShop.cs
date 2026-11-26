using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool ClearHerbalShop()
        {
            if (root.Find("DongbaekShopfront")) return false;
            var plinth = T("JejuLocalMart_Plinth");
            var bounds = plinth.GetComponent<Renderer>().bounds;
            var ground = new GroundPatch(T("Jeju_Hillside_Terrain"));
            var from = bounds.center;
            var to = V(13.20f, from.y, -22.56f);
            to.y += ground.Height(to.x, to.z, -100) - ground.Height(from.x, from.z, -100);

            // Fit the shop between the existing eaves and garden wall without lowering its doorway.
            var oldHeading = plinth.rotation;
            var heading = Quaternion.Euler(0, -40, 0) * oldHeading;
            var fit = V(.80f, 1, .616f);
            // Keep the threshold above the uphill end of the display, and embed the plinth downhill.
            foreach (float side in new[]{-1.95f,1.95f}) {
                var corner = to + heading * V(side,0,1.86f);
                to.y = Mathf.Max(to.y, ground.Height(corner.x,corner.z,-100) + .02f - (.72f + .278f));
            }
            var placed = Matrix4x4.TRS(to, heading, fit);
            var layout = placed * Matrix4x4.TRS(from, oldHeading, Vector3.one).inverse;

            // Two shops share these FBX meshes. Start with the imported geometry on every bake,
            // so a scene made before the temporary relocation gets the same glass and fittings.
            var originalSite = V(12.4f, from.y, -21.8f);
            originalSite.y += ground.Height(originalSite.x, originalSite.z, -100) - ground.Height(from.x, from.z, -100);
            var kitLayout = placed * Matrix4x4.TRS(originalSite, oldHeading, Vector3.one).inverse;
            var selection = new Bounds(originalSite, bounds.size + V(.10f, 8, 1.1f));
            foreach (var t in original.Where(t => t && t.name.StartsWith("Vista_ShopKit_"))) {
                var f = t.GetComponent<MeshFilter>();
                var imported = PrefabUtility.GetCorrespondingObjectFromOriginalSource(f);
                var mesh = imported ? imported.sharedMesh : f.sharedMesh;
                var local = t.worldToLocalMatrix * (imported ? kitLayout : layout) * t.localToWorldMatrix;
                FitHerbMesh(f, mesh, local, "HerbalLot" + t.name.Substring("Vista_ShopKit_".Length), imported ? selection : new Bounds(from, selection.size));
            }

            foreach (var t in original.Where(t => t && t.name.StartsWith("JejuLocalMart_"))) {
                var before = t.localToWorldMatrix;
                bool aligned = Quaternion.Angle(t.rotation, oldHeading) < .01f;
                t.position = layout.MultiplyPoint3x4(t.position);
                t.rotation = heading * Quaternion.Inverse(oldHeading) * t.rotation;
                if (aligned) t.localScale = Vector3.Scale(t.localScale, fit);
                else {
                    // The FBX decals have off-centre pivots; the pitched awning also needs an exact fit.
                    var f = t.GetComponent<MeshFilter>();
                    FitHerbMesh(f, f.sharedMesh, t.worldToLocalMatrix * layout * before, t.name, null);
                }
                Record(t);
                ResetHerbLighting(t.GetComponent<Renderer>());
            }

            var front = New("DongbaekShopfront", to + Vector3.up * .72f);
            front.rotation = heading;
            DressHerbalFront(front);
            return true;
        }

        static void FitHerbMesh(MeshFilter f, Mesh source, Matrix4x4 map, string name, Bounds? selection)
        {
            var points = source.vertices;
            var shopGlass = name == "HerbalLotGlassClear" ? new bool[points.Length] : null;
            var normals = source.normals;
            var tangents = source.tangents;
            var normalMap = map.inverse.transpose;
            bool changed = false;
            for (int i = 0; i < points.Length; i++) {
                if (selection.HasValue && !selection.Value.Contains(f.transform.TransformPoint(points[i]))) continue;
                if (shopGlass != null) shopGlass[i] = true;
                points[i] = map.MultiplyPoint3x4(points[i]);
                if (normals.Length > 0) normals[i] = normalMap.MultiplyVector(normals[i]).normalized;
                if (tangents.Length > 0) {
                    var dir = map.MultiplyVector(tangents[i]).normalized;
                    tangents[i] = new Vector4(dir.x, dir.y, dir.z, tangents[i].w);
                }
                changed = true;
            }
            if (!changed) return;
            var mesh = Object.Instantiate(source);
            mesh.vertices = points;
            mesh.normals = normals;
            mesh.tangents = tangents;
            mesh.RecalculateBounds();
            if (shopGlass != null) {
                // Preserve the convenience-store panes in submesh zero.
                var clear = Surface("DongbaekWindow", new Color(.55f,.63f,.62f,.055f), .26f);
                clear.SetOverrideTag("RenderType", "Transparent");
                clear.SetFloat("_Mode", 2);
                clear.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                clear.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                clear.SetInt("_ZWrite", 0);
                clear.EnableKeyword("_ALPHABLEND_ON");
                clear.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                Record(clear);
                var other = new System.Collections.Generic.List<int>();
                var here = new System.Collections.Generic.List<int>();
                var tris = source.GetTriangles(0);
                for (int j=0; j<tris.Length; j+=3) {
                    var ids = shopGlass[tris[j]] ? here : other;
                    ids.Add(tris[j]); ids.Add(tris[j+1]); ids.Add(tris[j+2]);
                }
                mesh.subMeshCount = 2;
                mesh.SetTriangles(other,0);
                mesh.SetTriangles(here,1);
                var paneRenderer = f.GetComponent<Renderer>();
                paneRenderer.sharedMaterials = new[]{paneRenderer.sharedMaterial,clear};
                Record(paneRenderer);
            }
            f.sharedMesh = SaveBlockMesh(mesh, name);
            Record(f);
            var hit = f.GetComponent<MeshCollider>();
            if (hit) { hit.sharedMesh = f.sharedMesh; Record(hit); }
            ResetHerbLighting(f.GetComponent<Renderer>());
        }

        static void ResetHerbLighting(Renderer r)
        {
            r.lightmapIndex = -1;
            r.realtimeLightmapIndex = -1;
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, GameObjectUtility.GetStaticEditorFlags(r.gameObject)
                & ~(StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.ContributeGI));
            Record(r.gameObject);
            Record(r);
        }

        static void DressHerbalFront(Transform front)
        {
            var wood = M("Mat_WoodDark");
            var metal = M("Mat_MetalDark");
            Material ShopSign(string name, string texture, float fill, Color light) {
                var shader = Shader.Find("Jeju/VillageWindows");
                var mat = M(name);
                if (!mat) {
                    mat = new Material(shader);
                    AssetDatabase.CreateAsset(mat,F+name+".mat");
                }
                mat.shader = shader;
                mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(F+texture+".png");
                mat.color = Color.white;
                mat.SetFloat("_Shade",fill);
                mat.SetColor("_EmissionColor",light);
                Record(mat);
                return mat;
            }
            var fascia = ShopSign("DongbaekFascia","HerbalSign",.77f,new Color(.34f,.28f,.20f));
            var dispensary = ShopSign("DongbaekDispensary","HerbDrawers",.58f,new Color(.46f,.37f,.27f));
            var blade = ShopSign("DongbaekBlade","DongbaekBlade",.69f,new Color(.16f,.13f,.08f));
            Skin(T("JejuLocalMart_SignFront"),fascia);
            Skin(T("JejuLocalMart_InteriorBackdrop"),dispensary);
            var weather = original.Select(t=>t.GetComponent<JejuTimeWeatherController>()).First(c=>c);
            weather.villageSurfaces = weather.villageSurfaces.Concat(new[]{fascia,dispensary,blade}).Distinct().ToArray();
            Sync(weather);
            var trays = Surface("DongbaekHerbTrays", Color.white, .14f, 0, "DongbaekHerbTrays");
            var paper = M("Mat_ParcelKraft");
            Transform Part(string name, Vector3 pos, Vector3 size, Material material, PrimitiveType shape = PrimitiveType.Cube)
            {
                var t = Shape(name, Vector3.zero, size, material, false, shape).transform;
                t.SetParent(front, false);
                t.localPosition = pos;
                return t;
            }
            // The shop floor is .28 m above the original datum. Butt the landing against its front edge.
            const float landingTop = .278f;
            var slate = M("CourtyardSlate");
            Part("BasaltShopLanding", V(0,landingTop-.37f,1.546f), V(3.90f,.74f,.626f), slate);
            Part("BasaltDoorstep", V(0,.138f-.25f,2.015f), V(1.12f,.50f,.31f), slate);
            // Bracket on the corner pier. Each sign face reads from its own alley approach.
            Part("BladeBracket", V(-2.05f, 3.01f, 1.43f), V(.048f, .064f, .49f), metal);
            Part("BladeCase", V(-2.05f, 2.60f, 1.52f), V(.061f, .80f, .31f), wood);
            foreach (int side in new[]{-1, 1}) {
                var face = Part("BladeFace", V(-2.05f + side * .032f, 2.60f, 1.52f), V(.303f,.783f,1), blade, PrimitiveType.Quad);
                face.localRotation = Quaternion.Euler(0, -side * 90, 0);
            }
            // Reuse the original six stacked containers; all three upper faces carry dry herbs.
            var display = new Mesh { name = "DongbaekCounter" };
            var verts = new Vector3[12]; var uv = new Vector2[12]; var indices = new int[18];
            for (int i=0; i<3; i++) {
                var lower = T("JejuLocalMart_Crate_" + i);
                var upper = T("JejuLocalMart_Crate_" + (i+3));
                Skin(lower, paper); Skin(upper, wood);
                var baseBox = lower.GetComponent<Renderer>();
                lower.position += Vector3.up * (front.position.y + landingTop - baseBox.bounds.min.y);
                var bin = upper.GetComponent<Renderer>();
                upper.position += Vector3.up * (baseBox.bounds.max.y - bin.bounds.min.y);
                Record(lower); Record(upper);
                var b = bin.bounds;
                var c = front.InverseTransformPoint(V(b.center.x,b.max.y+.0015f,b.center.z));
                for (int j=0; j<4; j++) {
                    bool right = j >= 2, far = j == 1 || j == 2;
                    verts[4*i+j] = c + V(right?.211f:-.211f,0,far?-.131f:.131f);
                    uv[4*i+j] = new Vector2((i+(right?0f:1f))/3f,far?1:0);
                }
                int k=4*i, a=6*i;
                indices[a]=k;indices[a+1]=k+2;indices[a+2]=k+1;
                indices[a+3]=k;indices[a+4]=k+3;indices[a+5]=k+2;
            }
            display.vertices=verts;display.uv=uv;display.triangles=indices;display.RecalculateNormals();display.RecalculateBounds();
            var bins = New("OpenHerbMeasures", front.position, front);
            bins.gameObject.AddComponent<MeshFilter>().sharedMesh=SaveBlockMesh(display,"DongbaekCounter");
            bins.gameObject.AddComponent<MeshRenderer>().sharedMaterial=trays;
        }
    }
}
