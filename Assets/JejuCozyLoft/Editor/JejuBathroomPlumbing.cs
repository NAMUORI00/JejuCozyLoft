using System.Collections.Generic;
using UnityEditor;
using UdonSharpEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        const int BowlSegments = 96;
        // Ring sections store the X and Z radii and the height above the fixture base.
        static Mesh VesselMesh(Vector3[] sections, float exponent, bool closeFloor)
        {
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            foreach (var section in sections)
            {
                for (int i=0;i<BowlSegments;i++)
                {
                    float angle=2*Mathf.PI*i/BowlSegments;
                    float x=Mathf.Cos(angle), z=Mathf.Sin(angle);
                    var point=V(Mathf.Sign(x)*Mathf.Pow(Mathf.Abs(x),exponent)*section.x,section.y,
                        Mathf.Sign(z)*Mathf.Pow(Mathf.Abs(z),exponent)*section.z);
                    vertices.Add(point);
                    uv.Add(new Vector2(point.x,point.z));
                }
            }
            for(int row=1;row<sections.Length;row++)
                for(int j=0;j<BowlSegments;j++)
                {
                    int a=(row-1)*BowlSegments+j, b=(row-1)*BowlSegments+(j+1)%BowlSegments;
                    triangles.AddRange(new[]{a,a+BowlSegments,b,b,a+BowlSegments,b+BowlSegments});
                }
            if(closeFloor)
            {
                int center=vertices.Count, start=center-BowlSegments;
                vertices.Add(Vector3.up*sections[sections.Length-1].y);uv.Add(Vector2.zero);
                for(int j=0;j<BowlSegments;j++)triangles.AddRange(new[]{center,start+(j+1)%BowlSegments,start+j});
            }
            var mesh=new Mesh();
            mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            return mesh;
        }

        static Transform PlumbingPart(Transform group,string name,Vector3 position,Mesh mesh,Material mat,bool solid=false)
        {
            var t=New(name,position,group);
            var asset=SaveBlockMesh(mesh,"Plumbing"+name);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=asset;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
            if(solid)t.gameObject.AddComponent<MeshCollider>().sharedMesh=asset;
            return t;
        }

        static void MoveFixture(string name,Vector3 delta)
        {
            var t=T(name);t.position+=delta;Record(t);
        }

        static void Plug(Transform group,string name,Vector3 position,float radius)
        {
            var dark=M("Mat_MetalDark");
            var chrome=M("Chrome");
            PlumbingPart(group,name+"Flange",position,VesselMesh(new[]{V(radius,0,radius),V(radius,.0015f,radius),V(radius*.75f,.002f,radius*.75f),V(radius*.68f,-.001f,radius*.68f)},1,false),chrome);
            PlumbingPart(group,name+"Waste",position+Vector3.up*.0008f,VesselMesh(new[]{V(radius*.76f,0,radius*.76f)},1,true),dark);
            PlumbingPart(group,name+"Stopper",position,VesselMesh(new[]{V(radius*.58f,.0015f,radius*.58f),V(radius*.64f,.0032f,radius*.64f),V(radius*.58f,.005f,radius*.58f),V(radius*.15f,.006f,radius*.15f)},1,true),chrome);
        }

        static Material MovingWater(string name,Color color,bool stream)
        {
            var mat=M(name);
            if(!mat){mat=new Material(Shader.Find("Jeju/Fixture Water"));AssetDatabase.CreateAsset(mat,F+name+".mat");}
            mat.color=color;mat.SetFloat("_Jet",stream?1:0);Record(mat);return mat;
        }

        static Mesh SpoutMesh()
        {
            var v=new List<Vector3>();var idx=new List<int>();var uv=new List<Vector2>();
            // Rise out of the mixer column, arch over the bowl, turn the aerator down.
            Vector3 a=V(0,.143f,0), b=V(0,.290f,-.003f), c=V(0,.285f,.120f), d=V(0,.189f,.158f);
            const int sides=28, slices=36;
            for(int i=0;i<=slices;i++){
                float t=(float)i/slices,u=1-t;
                var center=u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d;
                var along=(u*u*(b-a)+2*u*t*(c-b)+t*t*(d-c)).normalized;
                var tangent=Vector3.Cross(along,Vector3.right);
                for(int j=0;j<sides;j++){
                    float angle=2*Mathf.PI*j/sides, rad=Mathf.Lerp(.0165f,.0127f,t);
                    v.Add(center+rad*(Mathf.Cos(angle)*Vector3.right+Mathf.Sin(angle)*tangent));uv.Add(new Vector2((float)j/sides,t));
                    if(i==0)continue;
                    int x=(i-1)*sides+j,y=(i-1)*sides+(j+1)%sides;
                    idx.AddRange(new[]{x,y,x+sides,y,y+sides,x+sides});
                }
            }
            var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(idx,0);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return m;
        }

        static Mesh JetMesh(bool shower)
        {
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
            int count=shower?37:1;
            for(int j=0;j<count;j++)
            {
                float theta=j*2.399963f, d=shower?.115f*Mathf.Sqrt((j+.5f)/count):0;
                var offset=V(d*Mathf.Cos(theta),0,d*Mathf.Sin(theta));
                float length=shower?.57f+.46f*Mathf.Repeat(j*.618f,1):1;
                int start=vertices.Count, sides=shower?5:16;
                for(int row=0;row<=12;row++)
                    for(int k=0;k<sides;k++)
                    {
                        float a=k*2*Mathf.PI/sides, h=row/12f;
                        float radius=shower?Mathf.Lerp(.0018f,.00055f,h):Mathf.Lerp(.0102f,.0067f,Mathf.Sqrt(h));
                        Vector3 p=offset*(1+h*.47f)+V(Mathf.Cos(a)*radius,-length*h,Mathf.Sin(a)*radius);
                        if(!shower)p.x+=.0012f*Mathf.Sin(h*13)*h;
                        vertices.Add(p);uv.Add(new Vector2((float)k/sides,h));
                        if(row==0)continue;
                        int b=start+(row-1)*sides+(k+1)%sides, v=start+(row-1)*sides+k;
                        tri.AddRange(new[]{v,b,v+sides,b,b+sides,v+sides});
                    }
            }
            var mesh=new Mesh();mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
        }

        static void Droplets(ParticleSystem ps,Vector3 source,bool shower,bool impacts,Transform floor)
        {
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.transform.SetPositionAndRotation(source,Quaternion.Euler(impacts?-90:90,0,0));
            var main=ps.main;main.playOnAwake=false;main.loop=true;main.maxParticles=shower?400:80;
            main.startColor=new Color(.79f,.89f,.91f,impacts?.45f:.61f);
            main.startSize=new ParticleSystem.MinMaxCurve(impacts?.003f:.0026f,impacts?.010f:.0062f);
            main.startSpeed=new ParticleSystem.MinMaxCurve(impacts?.37f:2.18f,impacts?.84f:2.65f);
            main.gravityModifier=1;main.startLifetime=impacts?.22f:.54f;main.simulationSpace=ParticleSystemSimulationSpace.World;
            var sh=ps.shape;sh.enabled=true;sh.shapeType=ParticleSystemShapeType.Cone;sh.angle=impacts?41:2.4f;
            sh.radius=impacts?(shower?.15f:.020f):(shower?.114f:.006f);sh.length=0;sh.rotation=Vector3.zero;sh.scale=Vector3.one;
            var em=ps.emission;em.rateOverTime=impacts?(shower?157:53):(shower?600:80);
            var col=ps.collision;col.enabled=floor!=null;
            if(floor){col.type=ParticleSystemCollisionType.Planes;col.SetPlane(0,floor);col.lifetimeLoss=1;col.maxKillSpeed=100;}
            var drops=M("PlumbingDropletSurface");
            if(!drops){
                drops=new Material(Shader.Find("Legacy Shaders/Particles/Alpha Blended"));
                drops.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(F+"PlumbingDroplet.png");
                drops.SetColor("_TintColor",new Color(.62f,.72f,.74f,.84f));AssetDatabase.CreateAsset(drops,F+"PlumbingDropletSurface.mat");
            }
            var r=ps.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=drops;
            r.renderMode=impacts?ParticleSystemRenderMode.Billboard:ParticleSystemRenderMode.Stretch;
            r.velocityScale=impacts?0:.007f;r.lengthScale=impacts?1:2;r.minParticleSize=0;r.maxParticleSize=.035f;
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            Record(ps.transform);Record(ps);Record(r);
        }

        static void FitRunningWater(Transform group,JejuBathFixtureController ctl,Vector3 outlet,float landing,Material jet)
        {
            bool shower=ctl.fixtureMode==0;
            var impact=New(shower?"ShowerTileImpact":"TubSurfaceImpact",V(outlet.x,landing,outlet.z),group);
            Droplets(ctl.primaryWaterParticles,outlet,shower,false,impact);
            Droplets(ctl.secondaryMistOrSteamParticles,impact.position+Vector3.up*.006f,shower,true,null);
            var flow=PlumbingPart(group,shower?"ShowerJets":"SpoutJet",outlet,JetMesh(shower),jet);
            flow.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;flow.gameObject.SetActive(false);
            ctl.flowVisual=flow;ctl.impactPlane=impact;
            var audio=ctl.waterAudio;
            audio.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(F+(shower?"PlumbingShowerTile.wav":"PlumbingTubPour.wav"));
            audio.spatialBlend=1;audio.rolloffMode=AudioRolloffMode.Logarithmic;audio.minDistance=shower?.83f:.64f;audio.maxDistance=5.5f;
            audio.dopplerLevel=0;audio.spread=shower?39:15;audio.playOnAwake=false;audio.loop=true;
            audio.transform.position=Vector3.Lerp(outlet,impact.position,shower?.65f:.8f);
            Record(audio);Record(audio.transform);Sync(ctl);
        }

        static bool FitBathroomPlumbing()
        {
            if(root.Find("ResidentialBathPlumbing"))return false;
            var group=New("ResidentialBathPlumbing",Vector3.zero);
            var porcelain=Surface("PlumbingPorcelain",new Color(.90f,.928f,.921f),.72f);
            var sink=T("Bath_Vanity_Top").GetComponent<Renderer>().bounds;
            var center=V(sink.center.x,sink.max.y-.002f,sink.center.z+.034f);
            Hide(T("Bath_Vanity_Basin"));
            PlumbingPart(group,"OvalVessel",center,VesselMesh(new[]{
                V(.115f,0,.088f),V(.137f,.005f,.102f),V(.169f,.027f,.119f),V(.201f,.069f,.144f),
                V(.221f,.108f,.157f),V(.226f,.128f,.160f),V(.225f,.134f,.159f),V(.222f,.1365f,.156f),
                V(.217f,.136f,.151f),V(.214f,.132f,.148f),V(.206f,.115f,.142f),V(.190f,.092f,.129f),
                V(.167f,.071f,.111f),V(.139f,.052f,.090f),V(.105f,.037f,.068f),V(.069f,.028f,.045f),
                V(.035f,.023f,.030f),V(.021f,.022f,.021f),V(.017f,.018f,.017f)},1,false),porcelain,true);
            Plug(group,"VanityDrain",center+Vector3.up*.0228f,.025f);
            Hide(T("Bath_Vanity_Faucet"));
            var tapBase=center+V(0,.002f,-.196f);
            var chrome=M("Chrome");
            PlumbingPart(group,"VanityMixerFoot",tapBase,VesselMesh(new[]{V(.030f,0,.030f),V(.030f,.004f,.030f),V(.026f,.008f,.026f),V(.023f,.010f,.023f)},1,true),chrome);
            PlumbingPart(group,"VanityMonobloc",tapBase,VesselMesh(new[]{V(.023f,.007f,.023f),V(.023f,.136f,.023f),V(.021f,.146f,.021f),V(.016f,.149f,.016f)},1,true),chrome);
            PlumbingPart(group,"VanityCurvedSpout",tapBase,SpoutMesh(),chrome);
            var aerator=PlumbingPart(group,"VanityAerator",tapBase+V(0,.189f,.158f),VesselMesh(new[]{V(.013f,0,.013f),V(.013f,.009f,.013f),V(.011f,.010f,.011f)},1,true),chrome);
            aerator.rotation=Quaternion.Euler(153,0,0);
            var disk=PlumbingPart(group,"VanityAeratorScreen",aerator.position+aerator.up*.0105f,VesselMesh(new[]{V(.009f,0,.009f)},1,true),M("Mat_MetalDark"));disk.rotation=aerator.rotation;
            var lever=Shape("VanitySideLever",tapBase+V(.040f,.119f,.012f),V(.055f,.010f,.019f),chrome);
            lever.transform.SetParent(group,true);lever.transform.rotation=Quaternion.Euler(0,-24,16);
            var overflow=PlumbingPart(group,"VanityOverflow",center+V(0,.110f,-.139f),VesselMesh(new[]{V(.018f,0,.007f),V(.018f,.0018f,.007f),V(.014f,.0022f,.0042f),V(.0135f,-.001f,.0035f)},1,false),M("Chrome"));
            overflow.rotation=Quaternion.FromToRotation(Vector3.up,V(0,.48f,.88f));
            var dark=PlumbingPart(group,"VanityOverflowThroat",overflow.position,VesselMesh(new[]{V(.0145f,.0009f,.0045f)},1,true),M("Mat_MetalDark"));dark.rotation=overflow.rotation;

            var tubCenter=V(-6.305f,0,2.20f);
            Hide(T("Enamel_Basin"));
            PlumbingPart(group,"SoakingBath",tubCenter,VesselMesh(new[]{
                V(.500f,.005f,.853f),V(.508f,.015f,.863f),V(.512f,.036f,.868f),V(.512f,.430f,.868f),
                V(.510f,.460f,.867f),V(.503f,.478f,.860f),V(.491f,.484f,.848f),V(.454f,.484f,.817f),
                V(.443f,.480f,.806f),V(.438f,.470f,.802f),V(.431f,.428f,.790f),
                V(.402f,.232f,.728f),V(.379f,.127f,.678f),V(.365f,.093f,.641f),V(.351f,.087f,.605f)},.35f,true),porcelain,true);
            Skin(T("Wing_Bath_WetStrip"),M("Mat_BathTile"));
            MoveFixture("ServiceHatch",V(.275f,0,-.32f));FitCasePart(T("TubStep"),V(-5.59f,-.01f,1.58f),V(-5.36f,.162f,2.13f));
            PlumbingPart(group,"TiledUpperTread",V(-5.696f,-.011f,1.855f),
                VesselMesh(new[]{V(.112f,0,.28f),V(.112f,.320f,.28f),V(.110f,.329f,.276f),V(.101f,.334f,.267f)},.13f,true),M("Mat_BathTile"),true);
            PlumbingPart(group,"MouldedBathSeat",V(-6.305f,0,1.687f),
                VesselMesh(new[]{V(.41f,.080f,.245f),V(.411f,.244f,.251f),V(.406f,.252f,.246f),V(.395f,.259f,.236f),V(.372f,.261f,.21f)},.44f,true),porcelain,true);
            Hide(T("Waste"));Plug(group,"BathDrain",V(-6.445f,.0874f,2.71f),.033f);
            MoveFixture("Overflow",V(0,.032f,.042f));
            var bath=T("Bathtub_Faucet_Interact").GetComponent<JejuBathFixtureController>();
            var waterMat=MovingWater("PlumbingPool",new Color(.34f,.58f,.59f,.41f),false);
            Hide(bath.waterSurfaceTransform);
            var water=PlumbingPart(group,"BathWaterline",tubCenter+Vector3.up*.091f,VesselMesh(new[]{V(.434f,0,.805f)},.35f,true),waterMat);
            water.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            bath.waterSurfaceTransform=water;bath.waterSurfaceRenderer=water.GetComponent<MeshRenderer>();
            bath.waterSurfaceRenderer.enabled=false;bath.waterEmptyLocalY=.091f;bath.waterFullLocalY=.421f;
            var jet=MovingWater("PlumbingFlow",new Color(.68f,.82f,.85f,.55f),true);
            var outlet=T("Aerator").GetComponent<Renderer>().bounds;
            FitRunningWater(group,bath,V(outlet.center.x,outlet.min.y,outlet.center.z),bath.waterEmptyLocalY,jet);
            var plug=group.Find("BathDrainStopper");
            var handle=plug.gameObject.AddComponent<BoxCollider>();handle.isTrigger=true;handle.size=V(.13f,.06f,.13f);
            var drain=plug.gameObject.AddUdonSharpComponent<JejuBathFixtureController>();
            drain.fixtureMode=2;drain.bathMixer=bath;drain.InteractionText="욕조 배수 마개 여닫기";Sync(drain);
            var shower=T("Shower_Mixer_Interact").GetComponent<JejuBathFixtureController>();
            var head=T("Bath_Shower_RainHead").GetComponent<Renderer>().bounds;var floor=T("Bath_Floor_Tile").GetComponent<Renderer>().bounds;
            FitRunningWater(group,shower,V(head.center.x,head.min.y-.001f,head.center.z),floor.max.y+.002f,jet);
            return true;
        }
    }
}
