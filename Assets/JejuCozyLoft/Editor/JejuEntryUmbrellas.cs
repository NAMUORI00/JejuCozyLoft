using UnityEngine;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FitEntryUmbrellas()
        {
            var stand=T("ThreeEntryUmbrellas");var filter=stand.GetComponent<MeshFilter>();
            if(filter.sharedMesh.name.EndsWith("FoldedEntryUmbrellas"))return false;
            var old=filter.sharedMesh;var materials=stand.GetComponent<Renderer>().sharedMaterials;
            var assembly=New("FoldedEntryUmbrellas",Vector3.zero);
            // Keep the stand and the three continuous metal shafts in their original coordinates.
            for(int sub=0;sub<2;sub++)
            {
                var piece=new Mesh();
                piece.CombineMeshes(new[]{new CombineInstance{mesh=old,subMeshIndex=sub}},true,false);
                CampPart(assembly,"Basket and shafts",piece,materials[sub]);
            }
            var origins=new[]{V(-.043f,.021f,.035f),V(.048f,.021f,.026f),V(-.001f,.021f,-.052f)};
            var heights=new[]{.77f,.716f,.635f};
            var tilts=new[]{-.067f,.072f,.027f};
            var cloth=new[]{M("UmbrellaCharcoal"),M("PercaleSage"),M("Spring_LinenBlue")};
            for(int i=0;i<3;i++)
            {
                float h=heights[i],phase=i*2.0944f;
                var axis=V(tilts[i],1,i==2?-.029f:.022f);
                Vector3 At(float y)=>origins[i]+axis*y;
                // The pleats gather back to the runner above the tied bundle. Cap both ends.
                var profile=new[]{new Vector2(.0026f,.054f),new Vector2(.008f,.092f),new Vector2(.024f,h*.51f),
                    new Vector2(.032f,h*.68f),new Vector2(.030f,h*.73f),new Vector2(.042f,h-.112f),
                    new Vector2(.035f,h-.101f),new Vector2(.016f,h-.082f),new Vector2(.0028f,h-.074f)};
                Vector3 Skin(float u,float v)
                {
                    float row=v*(profile.Length-1);
                    int a=Mathf.Min((int)row,profile.Length-2);
                    var p=Vector2.Lerp(profile[a],profile[a+1],row-a);
                    float phi=2*Mathf.PI*u,fold=Mathf.Cos(phi*8);
                    float r=p.x*(.80f+.20f*fold);
                    float angle=phi+phase+v*.78f;
                    return At(p.y)+V(r*Mathf.Cos(angle),-.003f*(1-fold)*Mathf.Sin(Mathf.PI*v),r*Mathf.Sin(angle));
                }
                // CampSurface's winding here points outwards (height crossed with azimuth).
                CampPart(assembly,"Folded canopy",CampSurface(48,profile.Length-1,Skin),cloth[i]);
                foreach(float end in new[]{0f,1f})
                    CampPart(assembly,"Sewn collar",CampSurface(48,1,(u,v)=>Vector3.Lerp(Skin(u,end),At(end==0?.054f:h-.074f),v),true),cloth[i]);
                CampPart(assembly,"Fastening strap",CampSurface(48,1,(u,v)=>{
                    var pt=Skin(u,.495f+.035f*v);var normal=V(Mathf.Cos(2*Mathf.PI*u+phase+.40f),0,Mathf.Sin(2*Mathf.PI*u+phase+.40f));
                    return pt+normal*.0025f;
                }),cloth[i]);
                var grip=i==2?M("Mat_MetalDark"):M("SpringTimber");
                // Sweep one continuous rounded hook, including the straight shank and return.
                Vector3 Hook(float t)
                {
                    if(t<.23f)return At(h+.009f)+Vector3.up*Mathf.Lerp(-.041f,0f,t/.23f);
                    if(t>.79f)return At(h+.009f)+V(.055f,-(t-.79f)/.21f*.045f,0);
                    float a=(t-.23f)/.56f*Mathf.PI;
                    return At(h+.009f)+V(.0275f*(1-Mathf.Cos(a)),.0275f*Mathf.Sin(a),0);
                }
                Vector3 Handle(float u,float t)
                {
                    var tangent=(Hook(Mathf.Min(1,t+.0005f))-Hook(Mathf.Max(0,t-.0005f))).normalized;
                    var normal=Vector3.Cross(tangent,Vector3.forward);
                    float a=u*Mathf.PI*2;
                    return Hook(t)+.009f*(Mathf.Cos(a)*normal-Mathf.Sin(a)*Vector3.forward);
                }
                CampPart(assembly,"Hook grip",CampSurface(16,54,Handle,true),grip);
                foreach(float end in new[]{0f,1f})
                    CampPart(assembly,"Handle end",CampSurface(16,1,(u,v)=>Vector3.Lerp(Handle(u,end),Hook(end),v),true),grip);
            }
            BakeDetailGroup(assembly);
            filter.sharedMesh=assembly.GetComponent<MeshFilter>().sharedMesh;
            var renderer=stand.GetComponent<MeshRenderer>();
            renderer.sharedMaterials=assembly.GetComponent<Renderer>().sharedMaterials;
            Record(filter);Record(renderer);
            Object.DestroyImmediate(assembly.gameObject);
            return true;
        }
    }
}
