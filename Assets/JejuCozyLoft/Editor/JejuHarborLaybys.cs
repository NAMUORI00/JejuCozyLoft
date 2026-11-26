using System;
using System.Linq;
using UnityEngine;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FitHarborLaybys()
        {
            if (root.Find("HarborLaybys")) return false;
            var roadObject = T("Jeju_Olle_CobbleLane");
            var road = new GroundPatch(roadObject);
            var terrain = T("Jeju_Hillside_Terrain");
            var terrainFilter = terrain.GetComponent<MeshFilter>();
            var terrainMesh = UnityEngine.Object.Instantiate(terrainFilter.sharedMesh);
            var vertices = terrainMesh.vertices;
            // Cut the bank behind the uphill berth. The outside verge below follows this cut.
            for (int i = 0; i < vertices.Length; i++)
            {
                var p = terrain.TransformPoint(vertices[i]);
                float cut = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(4.8f, 7.3f, Mathf.Abs(p.x + 4.2f)))
                    * Mathf.SmoothStep(1, 0, Mathf.InverseLerp(1.8f, 3.5f, Mathf.Abs(p.z - (-29.5f + .085f*p.x))));
                p.y -= cut * .66f;
                vertices[i] = terrain.InverseTransformPoint(p);
            }
            terrainMesh.vertices = vertices;
            terrainMesh.RecalculateNormals();
            terrainMesh.RecalculateBounds();
            terrainFilter.sharedMesh = SaveBlockMesh(terrainMesh, "HarborRoadCut");
            Record(terrainFilter);
            var terrainCollider = terrain.GetComponent<MeshCollider>();
            if (terrainCollider) { terrainCollider.sharedMesh=terrainFilter.sharedMesh; Record(terrainCollider); }
            var land = new GroundPatch(terrain);
            var pavement = roadObject.GetComponent<Renderer>().sharedMaterial;
            var shoulders = M("ScannedShoulder");
            var group = New("HarborLaybys",Vector3.zero);
            foreach (bool small in new[]{true,false})
            {
                float center = small ? -.85f : -4.35f;
                float half = small ? 3.95f : 4.85f;
                float side = small ? -1f : 1f;
                Vector3 Edge(float x)
                {
                    float guess = small ? -21.5f+.598f*x-.022f*x*x : -30.70f+.085f*x;
                    float inside = guess-side*.75f, outside = guess+side*.75f;
                    for(int j=0;j<17;j++)
                    {
                        float mid=(inside+outside)*.5f;
                        if (road.Height(x,mid,-100)>-90) inside=mid; else outside=mid;
                    }
                    return V(x,road.Height(x,inside,-100),inside);
                }
                var middle = Edge(center);
                var tangent = (Edge(center+.5f)-Edge(center-.5f));
                float width = small ? 3.20f : 2.75f;
                float slopeZ=.024f;
                float slopeX=tangent.y-tangent.z*slopeZ;
                float PadY(float x,float z) => middle.y + slopeX*(x-center) + slopeZ*(z-middle.z);
                Vector3 Row(float u,float v,bool gravel)
                {
                    float x = center+(u*2-1)*half;
                    var edge=Edge(x);
                    float taper=Mathf.SmoothStep(0,1,(half-Mathf.Abs(x-center))/(small?1.8f:2.05f));
                    float offset=width*taper*(gravel?1:v);
                    float z=edge.z+side*offset;
                    float y=Mathf.Lerp(edge.y,PadY(x,z),Mathf.SmoothStep(0,1,offset/.48f));
                    if(gravel)
                    {
                        z+=side*v*(small?.95f:1.15f)*taper;
                        y=Mathf.Lerp(y,land.Height(x,z,-100)-.012f,v);
                    }
                    return V(x,y,z);
                }
                void SurfaceStrip(bool gravel)
                {
                    var mesh=CampSurface(48,5,(u,v)=>Row(u,v,gravel));
                    if (side<0) ArrayReverseTriangles(mesh);
                    mesh.uv=mesh.vertices.Select(p=>new Vector2(p.x,p.z)*.70f).ToArray();
                    mesh.RecalculateNormals();mesh.RecalculateTangents();
                    CampPart(group,gravel?"Compacted verge":"Road widening",mesh,gravel?shoulders:pavement);
                }
                SurfaceStrip(false);SurfaceStrip(true);
                var car=T(small?"CoastCasper":"CoastalParkedSportage");
                var normal=V(-slopeX,1,-slopeZ).normalized;
                var heading=V(1,slopeX+tangent.z*slopeZ,tangent.z)*(small?-1:1);
                car.rotation=Quaternion.LookRotation(heading,normal);
                float parkedX = center + (small ? .47f : -.83f);
                float cz=Edge(parkedX).z+side*width*.54f;
                car.position=V(parkedX,PadY(parkedX,cz),cz);
                // Seat the model's actual tyre vertices, including the Casper's small moulding offset.
                var f=car.GetComponentInChildren<MeshFilter>();
                float clearance=f.sharedMesh.vertices.Min(v=>Vector3.Dot(f.transform.TransformPoint(v)-car.position,normal));
                car.position-=normal*clearance; Record(car);
                var oldDrive = root.Find(car.name+"Driveway");
                if(oldDrive)Hide(oldDrive);
            }
            BakeDetailGroup(group);
            var parking = new GroundPatch(group);
            foreach(var grass in original.Where(t=>t && t.gameObject.activeInHierarchy &&
                        (t.name.StartsWith("CC0_EdgeGrass_") || t.name.StartsWith("CC0_PhotoGrass_"))))
            {
                var f=grass.GetComponent<MeshFilter>();
                if(f && f.sharedMesh.vertices.Any(v=>{var p=grass.TransformPoint(v);return parking.Height(p.x,p.z,-100)>-90;})) Hide(grass);
            }
            // Preserve the third bay and its connection to the shop path.
            var oldAprons = T("CoastalParkingAprons");
            RemoveDetailFaces(oldAprons,"RemainingShopApron",(a,b,c)=>(a.x+b.x+c.x)/3f > -9f);
            var oldCollider = oldAprons.GetComponent<MeshCollider>();
            if(oldCollider){oldCollider.sharedMesh=oldAprons.GetComponent<MeshFilter>().sharedMesh;Record(oldCollider);}
            group.gameObject.AddComponent<MeshCollider>().sharedMesh=group.GetComponent<MeshFilter>().sharedMesh;
            return true;
        }
    }
}
