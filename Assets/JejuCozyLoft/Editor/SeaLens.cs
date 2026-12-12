using System;
using UnityEditor;
using UnityEngine;
using JejuCozyLoft;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

// Small, repeating data field in linear space. Drawing the wave normals and
// the converging energy on the editor side keeps the live cost to texture taps.
public static class SeaLens
{
    static float Clamp(float u)=>Mathf.Clamp01(u);
    static Texture2D MakeField(string path)
    {
        const int n=512;
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(texture && texture.name=="Tidal slope and light" && texture.width==n)return texture;
        var east=new float[n*n];var north=new float[n*n];var height=new float[n*n];var ground=new float[n*n];
        var random=new System.Random(600189);
        float Roll()=>(float)random.NextDouble();
        // One spectrum travels toward the coast. Shorter capillary wavelets
        // spread farther across the wind. Frequencies are integral at the seam.
        for(int j=0;j<72;j++){
            float s=(j+.13f)/72;
            float k=2+Mathf.Pow(s,2.17f)*78f;
            float phi=.19f+(Roll()-.5f)*(.76f+s*2.35f);
            if(j%5==1)phi=phi*2.35f-.25f;
            int u=Mathf.RoundToInt(k*Mathf.Sin(phi)),v=Mathf.RoundToInt(k*Mathf.Cos(phi));
            float weight=(.69f+.31f*Roll())*(.49f+.51f*(1-s*s));
            float a=Roll()*Mathf.PI*2f;
            var co=new float[n];var si=new float[n];
            for(int z=0;z<n;z++){float phase=(z*6.2831853f/n)+a;co[z]=Mathf.Cos(phase)*weight;si[z]=Mathf.Sin(phase)*weight;}
            float gu=u/k,gv=v/k;
            float shade=Mathf.Sqrt(2f/k);
            int rockX=Mathf.RoundToInt(k*Mathf.Cos(a)),rockZ=Mathf.RoundToInt(k*Mathf.Sin(a));
            for(int y=0;y<n;y++){
                int tick=y*v,second=y*rockZ;
                for(int x=0;x<n;x++){
                    int i=y*n+x;
                    float c=co[tick&(n-1)];
                    height[i]+=si[tick&(n-1)]*shade;
                    east[i]+=c*gu; north[i]+=c*gv;
                    ground[i]+=co[second&(n-1)]*shade;
                    tick+=u;second+=rockX;
                }
            }
        }
        var flux=new float[n*n];
        // Splat refracted rays at two offsets. Narrow ridges retain a broad
        // penumbra after mip generation without a high-contrast grid.
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            int n0=y*n+x;
            for(int k=0;k<2;k++){
                float d=.73f+.18f*k;
                float a=x+d*east[n0],b=y+d*north[n0];
                int p=Mathf.FloorToInt(a),q=Mathf.FloorToInt(b);
                float dx=a-p,dy=b-q;
                int v=q&(n-1),t=(q+1)&(n-1),u=p&(n-1),s=(p+1)&(n-1);
                flux[v*n+u]+=(1-dx)*(1-dy);flux[t*n+u]+=(1-dx)*dy;
                flux[v*n+s]+=dx*(1-dy);flux[t*n+s]+=dx*dy;
            }
        }
        var pixels=new Color32[n*n];
        for(int i=0;i<pixels.Length;i++){
            float choppiness=Mathf.Lerp(.81f,1.15f,Clamp(.5f+.1f*height[i]));
            float r=Clamp(.5f+east[i]*.074f*choppiness),g=Clamp(.5f+north[i]*.045f*choppiness);
            float b=1-Mathf.Exp(-.252f*flux[i]);
            pixels[i]=new Color(r,g,b,Clamp(.5f+ground[i]*.087f));
        }
        if(!texture){
            texture=new Texture2D(n,n,TextureFormat.RGBA32,true,true);
            AssetDatabase.CreateAsset(texture,path);
        }
        texture.name="Tidal slope and light";
        texture.wrapMode=TextureWrapMode.Repeat;texture.filterMode=FilterMode.Trilinear;texture.anisoLevel=5;
        texture.SetPixels32(pixels);texture.Apply(true,false);
        EditorUtility.SetDirty(texture);
        return texture;
    }
    public static void Finish()
    {
        var scene=SceneManager.GetActiveScene();
        var tide=scene.path=="Assets/TideHouse/Scenes/JejuTideHouse.unity";
        if(!tide&&scene.path!="Assets/JejuCozyLoft/Scenes/JejuCozyLoft.unity")throw new Exception("Wrong bay");
        var mat=GameObject.Find(tide?"Sea surface":"Jeju_Sea_Far").GetComponent<MeshRenderer>().sharedMaterial;
        if(!mat||mat.shader.name!="JejuCozyLoft/JejuCinemaSea"||!mat.HasProperty("_SlopeField")||ShaderUtil.ShaderHasError(mat.shader))
            throw new Exception("Missing water shader");
        var path=(tide?"Assets/TideHouse/Materials/":"Assets/JejuCozyLoft/GuestFixtures/")+"Windward currents.asset";
        mat.SetTexture("_SlopeField",MakeField(path));
        EditorUtility.SetDirty(mat);
        Debug.Log("PEARL_SEA "+mat.name+" · "+path);
    }
}
