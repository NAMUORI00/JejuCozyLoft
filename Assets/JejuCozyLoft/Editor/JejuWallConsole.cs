using System.Linq;
using UdonSharpEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEditor;

namespace JejuCozyLoft.Editor
{
public static partial class JejuGuestLayout
{
    static bool SeparateWindowLining()
    {
        if(root.Find("LoftWindowRail"))return false;
        var surround=root.Find("LoftBlackoutRail").GetComponent<JejuDoorController>();
        var lining=New("LoftWindowRail",Vector3.zero).gameObject.AddUdonSharpComponent<JejuDoorController>();
        lining.isSlidingDoor=true;lining.startOpen=surround.startOpen;
        var window=Enumerable.Range(0,surround.additionalPanels.Length).Where(i=>surround.additionalPanels[i].name.StartsWith("LoftWindowLining")).ToArray();
        var rest=Enumerable.Range(0,surround.additionalPanels.Length).Except(window).ToArray();
        if(window.Length!=2)throw new System.InvalidOperationException("Expected a pair of loft window curtains.");
        void Wire(JejuDoorController d,int[] indices){
            var p=indices.Select(i=>surround.additionalPanels[i]).ToArray();
            var op=indices.Select(i=>surround.additionalOpenPosition[i]).ToArray();
            var cp=indices.Select(i=>surround.additionalClosedPosition[i]).ToArray();
            var os=indices.Select(i=>surround.additionalOpenScale[i]).ToArray();
            var cs=indices.Select(i=>surround.additionalClosedScale[i]).ToArray();
            d.additionalPanels=p;d.additionalOpenPosition=op;d.additionalClosedPosition=cp;
            d.additionalOpenScale=os;d.additionalClosedScale=cs;Sync(d);
        }
        Wire(lining,window);Wire(surround,rest);
        foreach(var grip in root.GetComponentsInChildren<JejuRailGrip>(true).Where(g=>g.name.StartsWith("LoftWindowGrip"))){grip.rail=lining;Sync(grip);}
        return true;
    }

    static bool FitWallConsole(Scene scene)
    {
        var all=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).ToArray();
        var panel=T("Spawn_ControlPanel_Canvas").GetComponent<RectTransform>();
        if(panel.Find("Btn_ToggleWorldEffects"))return false;
        var comfort=all.Select(t=>t.GetComponent<JejuComfortPanelController>()).First(c=>c);
        var mirror=all.Select(t=>t.GetComponent<JejuMirrorController>()).First(c=>c && c.televisionFeed);
        var player=T("VideoPlayer_Projector");
        var movie=player.Find("Screen").GetComponent<MeshRenderer>();
        var tvMat=new Material(Shader.Find("Jeju/ClearVideoScreen"));
        tvMat.name="ClearVideo";var tvPath=F+"ClearVideo.mat";var saved=AssetDatabase.LoadAssetAtPath<Material>(tvPath);
        if(!saved){AssetDatabase.CreateAsset(tvMat,tvPath);saved=tvMat;}else Object.DestroyImmediate(tvMat);
        movie.sharedMaterial=saved;Record(movie);
        mirror.videoSurface=movie;mirror.videoControls=player.Find("ScreenUI").gameObject;
        mirror.televisionScreen.transform.position=movie.bounds.center+Vector3.back*.008f;Record(mirror.televisionScreen.transform);
        var mini=T("Mirror_SidePanel_Canvas").GetComponent<RectTransform>();
        var face=mirror.mirrorHQ.transform.position;
        mini.anchoredPosition3D=V(face.x+.180f,face.y-.36f,face.z-.014f);Record(mini);
        var b=T("Entry_Partition_Base").GetComponent<Renderer>().bounds;
        var center=V(b.min.x,b.center.y+.123f,b.center.z);
        foreach(var n in new[]{"SpawnPanel_Frame","SpawnPanel_Backplate"})Hide(T(n));
        var mount=Shape("MenuWalnutBacking",center+Vector3.left*.011f,V(.028f,.658f,1.165f),M("Mat_WoodDeck"));
        panel.anchoredPosition3D=V(mount.GetComponent<Renderer>().bounds.min.x-.003f,center.y,center.z);
        panel.rotation=Quaternion.LookRotation(Vector3.right,Vector3.up);panel.localScale=Vector3.one*.00102f;
        panel.sizeDelta=new Vector2(1100,620);var box=panel.GetComponent<BoxCollider>();
        if(box){box.size=V(1100,620,1);box.isTrigger=true;Record(box);}Record(panel);
        var font=panel.GetComponentInChildren<Text>().font;
        var pill=panel.Find("Btn_SetGlobalTime").GetComponent<Image>().sprite;
        var color=new Color(.24f,.39f,.36f);
        comfort.effectsLabel=JejuWorldBuilder.MakeUdonButton(panel,font,"효과음 켜짐",new Vector2(-382,-240),new Vector2(219,55),color,comfort,"ToggleWorldEffects",pill);
        comfort.musicLabel=JejuWorldBuilder.MakeUdonButton(panel,font,"BGM 켜짐",new Vector2(-148,-240),new Vector2(205,55),color,comfort,"ToggleWorldMusic",pill);
        comfort.movieQuietLabel=JejuWorldBuilder.MakeLabel(panel,font,"MovieQuietNotice","영상 로딩·재생 중에는 BGM만 음소거",new Vector2(122,-240),new Vector2(307,55),18,FontStyle.Normal,Color.white);
        JejuWorldBuilder.MakeUdonButton(panel,font,"TV 영상 보기",new Vector2(401,-240),new Vector2(223,55),color,mirror,"ShowVideo",pill);
        comfort.defaultGrade=T("PP_ArchViz_Default").gameObject;
        comfort.videoPlayer=player.GetComponentInChildren<Yamadev.YamaStream.Controller>(true);
        comfort.livingMirror=mirror;
        comfort.worldEffects=all.SelectMany(t=>t.GetComponents<AudioSource>()).Where(src=>src!=comfort.bgmSource && !src.mute && !src.transform.IsChildOf(player)).ToArray();
        Sync(mirror);Sync(comfort);
        var weather=comfort.timeWeatherController;
        foreach(var ps in new[]{weather.coastalSurfMistParticles,weather.breakwaterSprayParticles}){
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            bool surf=ps==weather.coastalSurfMistParticles;
            var main=ps.main;main.playOnAwake=false;main.prewarm=false;main.startSize=new ParticleSystem.MinMaxCurve(.12f,surf?.39f:.54f);
            main.startLifetime=new ParticleSystem.MinMaxCurve(.28f,.81f);main.startSpeed=new ParticleSystem.MinMaxCurve(.14f,.53f);
            main.startColor=new Color(.75f,.83f,.84f,.36f);main.maxParticles=surf?14:9;
            var shape=ps.shape;shape.rotation=Vector3.zero;shape.scale=surf?V(25,.10f,1.25f):V(6,.12f,1.1f);
            ps.transform.position=surf?V(-.95f,-6.70f,-40.2f):V(-9.7f,-6.55f,-56.9f);
            var em=ps.emission;em.rateOverTime=surf?7f:4f;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=weather.rainSplashParticles.GetComponent<ParticleSystemRenderer>().sharedMaterial;
            Record(ps);Record(ps.transform);Record(ps.GetComponent<ParticleSystemRenderer>());
        }
        return true;
    }
}
}

