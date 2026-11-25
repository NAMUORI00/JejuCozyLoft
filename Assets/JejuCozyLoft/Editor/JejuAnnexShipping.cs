using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
public static partial class JejuGuestLayout
{
    static bool ApplyAnnexAndShipping()
    {
        if(root.Find("CourtyardAnnex"))return false;
        var fixtures=root;
        var weather=original.Select(t=>t?t.GetComponent<JejuTimeWeatherController>():null).First(c=>c);
        var dry=fixtures.Find("PergolaDryVolume").GetComponent<BoxCollider>();
        var discarded=new[]{"CanopyPost","StandingSeamRoof","RoofSeam","CanopyRafter","TableSlat","TableLeg","BasaltPaver"};
        foreach(var part in fixtures.Cast<Transform>().Where(t=>discarded.Contains(t.name)).ToArray())Object.DestroyImmediate(part.gameObject);
        var annex=New("CourtyardAnnex",Vector3.zero,fixtures);
        var timber=M("Mat_WoodDeck");var frame=M("Mat_MetalDark");var slate=M("CourtyardSlate");
        Transform Piece(string name,Vector3 pos,Vector3 size,Material mat,bool solid=false){
            var t=Shape(name,pos,size,mat,solid).transform;t.SetParent(annex,true);return t;
        }
        const float near=2.904f,far=6.56f,middle=(near+far)/2,span=far-near;
        const float pitch=8f;float slope=Mathf.Tan(pitch*Mathf.Deg2Rad);
        float Height(float z)=>3.018f-(z-near)*slope;
        float length=span/Mathf.Cos(pitch*Mathf.Deg2Rad);
        // The high edge lands on the outer wall above the clerestory. The lower edge drains to the courtyard.
        var roof=Piece("AnnexRoof",V(.72f,Height(middle),middle),V(2.50f,.065f,length),frame,true);roof.rotation=Quaternion.Euler(pitch,0,0);
        Piece("WallLedger",V(.72f,2.92f,2.958f),V(2.48f,.15f,.122f),timber,true);
        Piece("ApronFlashing",V(.72f,3.076f,2.935f),V(2.54f,.134f,.030f),frame);
        for(int i=0;i<9;i++){
            var seam=Piece("Seam",V(-.453f+i*.294f,Height(middle)+.041f,middle),V(.018f,.019f,length-.02f),frame);
            seam.rotation=roof.rotation;
        }
        foreach(float x in new[]{-.435f,.14f,.72f,1.30f,1.875f}){
            var r=Piece("Rafter",V(x,Height(middle)-.062f,middle),V(.057f,.084f,length-.045f),timber);r.rotation=roof.rotation;
        }
        const float postZ=6.403f;
        float beamY=Height(postZ)-.144f;
        Piece("FrontHeader",V(.72f,beamY,postZ),V(2.43f,.131f,.092f),timber,true);
        foreach(float x in new[]{-.43f,1.87f}){
            float baseY=-.092f,top=beamY-.052f;
            Piece("FrontPost",V(x,(baseY+top)*.5f,postZ),V(.088f,top-baseY,.088f),frame,true);
            Piece("PostBase",V(x,-.075f,postZ),V(.15f,.053f,.15f),frame);
        }
        Piece("Gutter",V(.72f,Height(far)-.05f,far+.020f),V(2.54f,.093f,.075f),frame);
        Piece("Downpipe",V(-.45f,1.15f,far+.028f),V(.044f,2.37f,.044f),frame);
        for(int row=0;row<6;row++)for(int col=0;col<4;col++)
            Piece("Paver",V(-.215f+col*.625f,-.115f,3.250f+row*.595f),V(.621f,.046f,.590f),slate,true);
        // A long work table meets the wall on a ledger and takes support from two legs at its outer end.
        float tableStart=2.934f,tableEnd=4.81f;
        for(int i=0;i<7;i++)
            Piece("TableBoard",V(.434f+i*.103f,.66f,(tableStart+tableEnd)/2),V(.100f,.045f,tableEnd-tableStart),timber,true);
        Piece("TableWallLedger",V(.74f,.604f,2.963f),V(.753f,.087f,.113f),frame,true);
        foreach(float x in new[]{.455f,1.028f}){
            Piece("TableRail",V(x,.603f,3.879f),V(.045f,.074f,1.82f),frame);
            Piece("TableLeg",V(x,.253f,4.705f),V(.046f,.706f,.047f),frame,true);
            Piece("AnchorPlate",V(x,.549f,2.947f),V(.071f,.15f,.036f),frame);
        }
        Piece("TableApron",V(.74f,.61f,4.704f),V(.648f,.072f,.043f),frame);
        // Match the dry volume's top plane and slope to the underside of the new roof.
        float depth=3.12f;var rot=roof.rotation;dry.transform.rotation=rot;
        dry.transform.position=roof.position-rot*Vector3.up*(depth*.5f+.037f);
        dry.center=Vector3.zero;dry.size=V(2.50f,depth,length);Record(dry);Record(dry.transform);
        weather.cargoCoaster=CreateCargoCoaster(weather.cruiseLiner.parent);
        weather.cargoCoaster.gameObject.SetActive(false);Sync(weather);
        return true;
    }

    static Transform CreateCargoCoaster(Transform parent)
    {
        var vertices=new List<Vector3>();var tex=new List<Vector2>();var triangles=new List<List<int>>();
        var mats=new[]{M("LinerHull"),M("LinerDeck"),M("LinerCabinGlass"),M("LinerFunnel"),M("CourtyardSlate"),M("Sage")};
        foreach(var m in mats){if(!m)throw new InvalidOperationException("Missing ship material");triangles.Add(new List<int>());}
        void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int material){
            int first=vertices.Count;vertices.AddRange(new[]{a,b,c,d});tex.AddRange(new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right});
            foreach(int i in new[]{0,1,2,0,2,3})triangles[material].Add(first+i);
        }
        void Box(Vector3 c,Vector3 dims,int m){
            var e=dims*.5f;
            Vector3 P(int x,int y,int z)=>c+V(x*e.x,y*e.y,z*e.z);
            Face(P(-1,-1,-1),P(-1,1,-1),P(1,1,-1),P(1,-1,-1),m);
            Face(P(1,-1,1),P(1,1,1),P(-1,1,1),P(-1,-1,1),m);
            Face(P(-1,-1,1),P(-1,1,1),P(-1,1,-1),P(-1,-1,-1),m);
            Face(P(1,-1,-1),P(1,1,-1),P(1,1,1),P(1,-1,1),m);
            Face(P(-1,1,-1),P(-1,1,1),P(1,1,1),P(1,1,-1),m);
        }
        float[] xs={-15.3f,-13.3f,-10.7f,9.0f,12.6f,15.9f};float[] beam={1.69f,2.28f,2.54f,2.54f,1.66f,.06f};
        Vector3 Hull(int i,int side,bool upper)=>V(xs[i]*(upper?1:.94f),upper?1.20f+(i==5?.41f:0f):-.48f,side*beam[i]*(upper?1:.76f));
        for(int i=0;i<xs.Length-1;i++){
            Face(Hull(i,-1,true),Hull(i,1,true),Hull(i+1,1,true),Hull(i+1,-1,true),4);
            Face(Hull(i,-1,false),Hull(i,-1,true),Hull(i+1,-1,true),Hull(i+1,-1,false),0);
            Face(Hull(i+1,1,false),Hull(i+1,1,true),Hull(i,1,true),Hull(i,1,false),0);
        }
        Face(Hull(0,1,false),Hull(0,1,true),Hull(0,-1,true),Hull(0,-1,false),0);
        for(int row=0;row<2;row++)for(int i=0;i<5;i++){
            float x=-5.70f+i*3.48f,z=(row-.5f)*1.86f;int mat=(i+2*row)%3;int paint=mat==0?3:mat==1?5:4;
            Box(V(x,1.94f,z),V(3.39f,1.44f,1.78f),paint);
            if(i==1||i==2||i==3&&row==1)Box(V(x,3.38f,z),V(3.39f,1.40f,1.78f),paint==3?4:3);
        }
        Box(V(-10.7f,2.12f,0),V(3.9f,1.85f,3.83f),1);Box(V(-10.15f,3.52f,0),V(3.19f,1.0f,3.46f),1);
        Box(V(-10.10f,4.22f,0),V(3.24f,.40f,3.53f),2);Box(V(-10.1f,4.47f,0),V(3.38f,.16f,3.69f),1);
        Box(V(-12.2f,3.47f,.58f),V(.74f,2.20f,.79f),3);Box(V(-10.58f,5.08f,0),V(.115f,1.20f,.12f),0);
        var mesh=new Mesh{name="Coastal cargo ship"};mesh.SetVertices(vertices);mesh.SetUVs(0,tex);mesh.subMeshCount=mats.Length;
        for(int i=0;i<mats.Length;i++)mesh.SetTriangles(triangles[i],i);
        mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
        var path=F+"CoastalCargoShip.asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(saved){EditorUtility.CopySerialized(mesh,saved);Object.DestroyImmediate(mesh);Record(saved);}
        else{AssetDatabase.CreateAsset(mesh,path);saved=mesh;}
        var vessel=New("PassingCargoShip",V(149,-6.81f,-145),parent);vessel.rotation=Quaternion.Euler(0,180,0);
        vessel.gameObject.AddComponent<MeshFilter>().sharedMesh=saved;vessel.gameObject.AddComponent<MeshRenderer>().sharedMaterials=mats;
        return vessel;
    }
}
}
