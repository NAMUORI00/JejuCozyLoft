using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using JejuCozyLoft;
using UdonSharpEditor;
using O=UnityEngine.Object;

// Match the light sources and the physical diffusers. A door-entry status LED
// must never go out when someone switches off the ceiling lamp next to it.
public static class LoftLampSeats {
    const string Kit="Assets/JejuCozyLoft/GuestFixtures/";
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
    static void Record(O q){
        EditorUtility.SetDirty(q);
        if(PrefabUtility.IsPartOfPrefabInstance(q))PrefabUtility.RecordPrefabInstancePropertyModifications(q);
    }
    static MeshRenderer Lens(string name){
        var o=GameObject.Find(name);
        if(!o || !o.GetComponent<MeshRenderer>()) throw new Exception("Lens "+name);
        return o.GetComponent<MeshRenderer>();
    }
    static void Skin(string name,Material material){
        var r=Lens(name);r.sharedMaterial=material;Record(r);
    }
    static void ShadeBox(Transform parent,string name,Vector3 center,Vector3 size,Material material){
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
        O.DestroyImmediate(o.GetComponent<BoxCollider>());
        o.transform.SetParent(parent,false);
        o.name=name;o.transform.position=center;o.transform.localScale=size;
        var r=o.GetComponent<MeshRenderer>();r.sharedMaterial=material;
        r.allowOcclusionWhenDynamic=false;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    static Material Separate(Material source,string id){
        var m=new Material(source){name=id};
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor",new Color(.48f,.38f,.268f));
        return IslandDrive.Save(m,Kit+id+".mat");
    }
    // Thin, diffuse transmitting glass. Its supply is read in a single base
    // pass, independent of Unity's material keyword stripping in the bundle.
    static void Shade(Material mat,float level,bool paper){
        if(!mat)throw new Exception("Missing opal");
        var opal=Shader.Find("Coast/Opal and paper");
        if(!opal||ShaderUtil.ShaderHasError(opal))throw new Exception("Diffuser variant");
        var texture=mat.mainTexture;var scale=mat.mainTextureScale;
        var color=mat.GetColor("_EmissionColor");
        mat.shader=opal;mat.shaderKeywords=Array.Empty<string>();
        mat.mainTexture=texture;mat.mainTextureScale=scale;
        mat.SetFloat("_Fibre",paper&&texture ? .87f:0f);
        mat.SetFloat("_Output",level);
        mat.SetColor("_Color",paper ? new Color(.958f,.905f,.776f):new Color(.852f,.832f,.775f));
        mat.SetColor("_EmissionColor",color);
        mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
        Record(mat);
    }
    static Light Pool(Transform parent,string name,Vector3 location,Vector3 aim,float distance,Color tint){
        var o=new GameObject(name);o.transform.SetParent(parent,false);
        o.transform.position=location;
        o.transform.rotation=Quaternion.LookRotation(aim,Mathf.Abs(aim.y)>.95f?Vector3.forward:Vector3.up);
        var lamp=o.AddComponent<Light>();
        lamp.type=LightType.Spot;lamp.spotAngle=102f;lamp.innerSpotAngle=53f;
        lamp.range=distance;lamp.color=tint;lamp.shadows=LightShadows.None;
        lamp.renderMode=LightRenderMode.Auto;
        lamp.lightmapBakeType=LightmapBakeType.Realtime;
        return lamp;
    }
    // This is a fixed, standing lantern. Rest its bail at the rear so a hand
    // can press the lid switch. Only move the wire, not the rest of the kit.
    static void TuckBail(){
        var pack=O.FindObjectsOfType<MeshFilter>().Single(f=>f.name=="FourSeasonKit"&&
            f.GetComponent<Renderer>().sharedMaterials.Any(m=>m&&m.name=="SpringSatinAlloy"));
        var mesh=O.Instantiate(pack.sharedMesh);
        mesh.name="Folded lantern bail";
        var t=pack.transform;
        var pivot=P(7.715f,.0925f,3.193f);
        var turn=Quaternion.AngleAxis(-81f,Vector3.right);
        var local=Quaternion.Inverse(t.rotation)*turn*t.rotation;
        var vertices=mesh.vertices;var normals=mesh.normals;var tangents=mesh.tangents;
        var move=new bool[vertices.Length];
        var slots=pack.GetComponent<Renderer>().sharedMaterials;
        int selected=0;
        for(int s=0;s<slots.Length;++s){
            if(!slots[s]||slots[s].name!="SpringSatinAlloy")continue;
            var indices=mesh.GetTriangles(s);
            for(int j=0;j<indices.Length;j+=3){
                int got=0;
                for(int c=0;c<3;c++){
                    var coord=t.TransformPoint(vertices[indices[j+c]])-pivot;
                    if(Mathf.Abs(coord.x)<.039f && Mathf.Abs(coord.z)<.004f && coord.y>-.004f && coord.y<.054f)got++;
                }
                if(got==0) continue;
                if(got!=3)throw new Exception("Lantern hinge shares a face with another fitting");
                selected+=3;
                for(int c=0;c<3;c++)move[indices[j+c]]=true;
            }
        }
        if(selected!=2880)throw new Exception("Check lantern bail geometry "+selected);
        for(int i=0;i<vertices.Length;i++){
            if(!move[i])continue;
            vertices[i]=t.InverseTransformPoint(pivot+turn*(t.TransformPoint(vertices[i])-pivot));
            if(normals.Length>i)normals[i]=local*normals[i];
            if(tangents.Length>i){
                var tan=tangents[i];var aim=local*(Vector3)tan;
                tangents[i]=new Vector4(aim.x,aim.y,aim.z,tan.w);
            }
        }
        mesh.vertices=vertices;
        if(normals.Length>0)mesh.normals=normals;
        if(tangents.Length>0)mesh.tangents=tangents;
        mesh.RecalculateBounds();
        pack.sharedMesh=IslandDrive.Save(mesh,Kit+"Folded lantern bail.asset");Record(pack);
    }
    public static void Fit(JejuComfortPanelController panel){
        TuckBail();
        if(!panel||GameObject.Find("Wired lamp lenses"))throw new Exception("Lamp registration");
        var wx=panel.timeWeatherController;
        var lamps=wx.interiorLights;
        if(lamps.Length!=14||wx.fixtureShades.Length!=16||wx.duskFixtures.Length<5||
           lamps[12].transform.position.z>=lamps[13].transform.position.z||
           wx.duskFixtures[0].name!="Lamp_VerandaLantern"||wx.duskFixtures[3].name!="DeckHanjiGlow"||
           wx.duskFixtures[4].name!="AnnexHanjiGlow")throw new Exception("Light order");
        foreach(string id in new[]{"Home_EntryMasterSw","Home_TerraceSw","Loft_StairTopSw"})
            foreach(string suffix in new[]{"_Plate","_Rocker"}){
                var blank=Lens(id+suffix);blank.enabled=false;Record(blank);
            }
        // Leave the curtain, window reveal and mattress intact. The complete
        // socket/rocker assembly has its own unobstructed part of the wall.
        var drift=P(.368f,.151f,0f);
        foreach(string id in new[]{"Fittings 0 BedsideSwitchIvory","Fittings 1 BedsideSwitchRocker"}){
            var plate=Lens(id).transform;plate.position+=drift;Record(plate);
        }
        var inset=Lens("Fittings 20 Mat_ObsidianBlack").GetComponent<MeshFilter>();
        var insert=O.Instantiate(inset.sharedMesh);
        var v=insert.vertices;var move=new bool[v.Length];int moved=0;
        for(int i=0;i<v.Length;i++){
            var q=inset.transform.TransformPoint(v[i])-P(-.22f,2.68f,-2.77f);
            if(Mathf.Abs(q.x)>.073f||Mathf.Abs(q.y)>.039f||Mathf.Abs(q.z)>.006f)continue;
            v[i]+=inset.transform.InverseTransformVector(drift);move[i]=true;moved++;
        }
        var indices=insert.triangles;
        for(int i=0;i<indices.Length;i+=3)if(move[indices[i]]!=move[indices[i+1]]||move[indices[i]]!=move[indices[i+2]])
            throw new Exception("Socket inset cuts across triangle");
        if(moved<16)throw new Exception("Plate recess missing");
        insert.vertices=v;insert.RecalculateBounds();insert.name="Bedside socket recess";
        inset.sharedMesh=IslandDrive.Save(insert,Kit+"Bedside socket recess.asset");Record(inset);
        var bath=Lens("Bath_Switch_Plate");bath.enabled=false;Record(bath);
        var root=new GameObject("Wired lamp lenses").transform;
        root.SetParent(GameObject.Find("GuestHouseFixtures").transform,false);
        var opal=Lens("EntryCeilingDiffuser").sharedMaterial;
        var shades=wx.fixtureShades;
        for(int i=10;i<=13;i++)shades[i]=Separate(opal,"Switched opal "+i);
        Skin("EntryCeilingDiffuser",shades[11]);
        Skin("KitchenCeilingOpal",shades[3]);
        Skin("StairRecessLens",shades[5]);

        // The diffuser is a continuous bar behind two doors. Split its light
        // into two independent zones at the actual centre stile.
        var old=Lens("Entry_ShoeCabinet_UnderLED");
        var b=old.bounds;
        old.enabled=false;Record(old);
        for(int i=0;i<2;i++){
            var gap=Vector3.forward*(b.size.z*.25f*(i==0?-1f:1f));
            var size=b.size;size.z=size.z*.5f-.003f;
            var lamp=lamps[i+12];
            var center=b.center+gap;
            center.x=4.416f;center.y=.101f;
            // Put a narrow shield just behind the bottom stile so the two
            // floor washes are legible in a room with many point lights.
            ShadeBox(root,"Cabinet footlight "+(i+1),center,size,shades[i+12]);
            lamp.transform.position=P(4.39f,.093f,center.z);
            lamp.transform.rotation=Quaternion.LookRotation(P(-.78f,-.44f,0),Vector3.up);
            lamp.type=LightType.Spot;lamp.spotAngle=106f;lamp.innerSpotAngle=47f;
            lamp.range=.89f;lamp.shadows=LightShadows.None;
            lamp.renderMode=LightRenderMode.ForcePixel;
            wx.fixtureOutput[i+12]=.59f;Record(lamp.transform);Record(lamp);
        }

        // A warm shielded face light above the original mirror. The trim is
        // 30 mm above the frame, clear of the glass at all avatar heights.
        var brass=Lens("Mirror_Trim_L").sharedMaterial;
        var oak=Lens("Bath_Mirror_Frame").sharedMaterial;
        var bounds=Lens("Bath_Mirror_Frame").bounds;
        float x=bounds.center.x,y=bounds.max.y+.071f,z=.48f;
        ShadeBox(root,"Vanity timber back",P(x,y,z+.011f),P(.418f,.079f,.024f),oak);
        for(int s=-1;s<=1;s+=2){
            ShadeBox(root,"Vanity bracket",P(x+.166f*s,y,z+.061f),P(.032f,.023f,.099f),brass);
            ShadeBox(root,"Opal end ferrule",P(x+.314f*s,y,z+.122f),P(.018f,.051f,.052f),brass);
        }
        ShadeBox(root,"Brushed picture rail",P(x,y+.024f,z+.121f),P(.641f,.014f,.058f),brass);
        ShadeBox(root,"Vanity frosted lens",P(x,y-.004f,z+.121f),P(.609f,.043f,.049f),shades[10]);
        lamps[10].transform.position=P(x,2.171f,.931f);
        wx.fixtureOutput[10]=1.17f;
        Record(lamps[10].transform);
        wx.deckDiffuser=Separate(wx.duskDiffuser,"Deck lanterns");
        Skin("Eaves_Lantern_Body",wx.deckDiffuser);
        Skin("DeckHanjiPaper",wx.deckDiffuser);
        wx.fixtureShades=shades;
        float[] transmission={.916f,.89f,.84f,.94f,.96f,.83f,0f,.83f,.89f,.948f,.78f,.92f,.82f,.82f,.64f,.84f};
        for(int i=0;i<16;i++)if(i!=6)Shade(shades[i],transmission[i],i<9||i==15);
        Shade(wx.deckDiffuser,.953f,true);Shade(wx.duskDiffuser,.953f,true);
        // The old strip was behind the opaque mirror. Recess the lens in
        // the 16 mm brass trim, outside the existing reflective rectangle.
        foreach(string side in new[]{"L","R","Top","Bottom"}){
            var trim=Lens("Mirror_Trim_"+side).bounds;
            var strip=Lens("Mirror_HaloLED_"+side);
            var dims=strip.bounds.size;
            bool column=side=="L"||side=="R";
            var size=column ? P(.008f,2.368f,.0068f) :
                P(.957f,side=="Bottom"?.0027f:.008f,.0068f);
            var q=strip.transform;
            q.localScale=Vector3.Scale(q.localScale,P(size.x/dims.x,size.y/dims.y,size.z/dims.z));
            q.position+=P(trim.center.x,trim.center.y,trim.min.z-.0021f)-strip.bounds.center;
            if((strip.bounds.size-size).magnitude>.0005f)throw new Exception("Inset halo "+side);
            Record(q);
        }
        // Two short-range, shadow-free lights share the circuits of the
        // dressing mirror and the downlights below the sleeping loft.
        var mirror=Pool(root,"Dressing mirror spill",P(.99f,1.386f,2.691f),P(0,-.07f,-1f),
            1.89f,new Color(1f,.91f,.837f));
        var cove=Pool(root,"Mezzanine spill",P(-1.315f,2.074f,-1.765f),Vector3.down,
            2.58f,new Color(1f,.819f,.638f));
        wx.interiorLights=lamps.Concat(new[]{mirror,cove}).ToArray();
        wx.fixtureOutput=wx.fixtureOutput.Concat(new[]{.447f,.574f}).ToArray();
        if(wx.fixtureOutput.Length!=16||wx.fixtureShades.Count(m=>m)!=15||
            wx.fixtureShades.Where(m=>m).Distinct().Count()!=15)throw new Exception("Independent diffusers");
        panel.fixtureNames[5]="계단 발밑등";panel.fixtureNames[6]="다락 줄전구";
        panel.fixtureNames[10]="세면대 거울등";panel.fixtureNames[11]="현관 천장등";
        panel.fixtureNames[12]="신발장 오른쪽 발밑등";panel.fixtureNames[13]="신발장 왼쪽 발밑등";
        panel.fixtureNames[14]="전신거울 조명";panel.fixtureNames[15]="다락 아래 간접등";
        UdonSharpEditorUtility.CopyProxyToUdon(wx);
        Record(wx);Record(UdonSharpEditorUtility.GetBackingUdonBehaviour(wx));
        Debug.Log("SEPARATE LENSES "+shades.Count(m=>m!=null)+" plus festoon, deck and court");
    }
}
