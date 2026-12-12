using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using JejuCozyLoft;
using UdonSharpEditor;
using VRC.SDK3.Components;
using O=UnityEngine.Object;

// Refit the scene from the recorded and composed cues. Existing media players
// retain their gain and have no dependency on the local FX bus.
public static class InletSound
{
    const string Assets="Assets/JejuCozyLoft/Audio/";
    static AudioClip Cue(string name){
        var item=AssetDatabase.LoadAssetAtPath<AudioClip>(Assets+name+".wav");
        if(!item || item.length<=0)throw new Exception("Audio import "+name);
        return item;
    }
    static void Changed(O item){
        EditorUtility.SetDirty(item);
        if(PrefabUtility.IsPartOfPrefabInstance(item))PrefabUtility.RecordPrefabInstancePropertyModifications(item);
    }
    static void Bind(UdonSharp.UdonSharpBehaviour b){
        UdonSharpEditorUtility.CopyProxyToUdon(b);Changed(b);
        Changed(UdonSharpEditorUtility.GetBackingUdonBehaviour(b));
    }
    static AudioSource Source(Transform parent,string name,string item,float volume,bool looping,float reach=0){
        var obj=new GameObject(name);obj.transform.SetParent(parent,false);
        var src=obj.AddComponent<AudioSource>();src.playOnAwake=src.loop=looping;
        src.spatialBlend=reach>0?1:0;
        src.volume=volume;src.dopplerLevel=0;
        if(reach>0){
            src.minDistance=reach>=16?2.61f:.86f;src.maxDistance=reach;
            src.rolloffMode=AudioRolloffMode.Linear;
        }
        if(item!=null)src.clip=Cue(item);
        return src;
    }
    static void Localized(AudioSource s){
        var space=s.GetComponent<VRCSpatialAudioSource>();
        if(!space)space=s.gameObject.AddComponent<VRCSpatialAudioSource>();
        bool point=s.spatialBlend>=.995f;
        space.EnableSpatialization=point;
        s.spatialize=point;
        if(point){
            space.UseAudioSourceVolumeCurve=true;space.Gain=0;
            space.Near=s.minDistance;space.Far=s.maxDistance;
        }
        s.dopplerLevel=0;
        Changed(space);Changed(s);
    }
    public static void Fit(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!="Assets/JejuCozyLoft/Scenes/JejuCozyLoft.unity" || GameObject.Find("Littoral sound"))throw new InvalidOperationException("Scene for sound");
        var wx=O.FindObjectOfType<JejuTimeWeatherController>();
        var group=new GameObject("Littoral sound").transform;
        group.SetParent(wx.transform.parent,false);
        wx.closeWater=Source(group,"At the waterline","Breakers",0,true);
        wx.closeWater.priority=151;
        wx.breezeAudio.clip=Cue("PineWind");
        wx.drizzleDrops.clip=Cue("EaveDrops");
        wx.rainAudio.clip=Cue("GardenRain");
        wx.oceanWavesAudio.clip=Cue("OuterShoal");
        wx.offshoreRumble.clip=Cue("HeadlandRoll");
        wx.snowWhisper.clip=Cue("SoftFlurries");
        var click=Source(group,"Switch return","LampSwitch",.108f,false);
        foreach(var snack in O.FindObjectsOfType<JejuSnackPickup>(true)){
            snack.openClip=Cue(snack.drink?"PullTab":"TearFoil");
            snack.portionClips=(snack.drink?new[]{"LittleSip","CoolSip","LittleSip","CoolSip"}:new[]{"FinalBite","Snap","Crumb","Crisp"}).Select(Cue).ToArray();
            snack.useClip=snack.portionClips[3];
            snack.sound.volume=snack.drink?.296f:.358f;
            Bind(snack);
        }
        AudioSource music;
        var skip=new List<AudioSource>();
        foreach(var a in O.FindObjectsOfType<AudioSource>(true))if(a.name=="Audio Source")skip.Add(a);
        if(skip.Count!=1)throw new Exception("Video speakers changed "+skip.Count);
        var panel=O.FindObjectOfType<JejuComfortPanelController>();
        var cat=O.FindObjectsOfType<JejuBagCat>(true).Single(v=>v.score && v.concert && v.comfort==panel);
        var gate=O.FindObjectOfType<JejuOlleGate>();
        var room=O.FindObjectOfType<JejuRoomAcoustics>();
        if(!panel || !cat || !cat.score || !gate || !room)throw new Exception("Media and guest fixtures");
        skip.Add(cat.score);
        cat.score.volume=.152f;Changed(cat.score);
        music=panel.bgmSource;
        music.clip=Cue("OpenWindow");
        panel.switchClick=click;
        wx.cricketsAudio.clip=Cue("GrassSong");
        wx.thunderSource.clip=Cue("Squall");
        wx.breezeAudio.spatialBlend=.22f;
        wx.rainAudio.spatialBlend=.17f;
        wx.cricketsAudio.spatialBlend=.47f;
        wx.oceanWavesAudio.spatialBlend=.78f;
        // Use the sea lane as a local reference for the surf, including its curved ends.
        wx.coastLine=new float[111];
        var frontage=wx.eastTrace.Where(v=>v.z< -28).ToArray();
        for(int k=0;k<111;k++)
            wx.coastLine[k]=frontage.OrderBy(v=>Mathf.Abs(v.x-k+55)).Take(4).Average(v=>v.z);
        wx.eastTyres=Source(wx.eastCompact,"Quick silver","LaneTyres",0,true,21f);
        wx.westTyres=Source(wx.westCompact,"Evening return","LaneTyres",0,true,21f);
        wx.laneTyres=Source(wx.passingCar,"Lane motor","LaneTyres",0,true,18f);
        wx.coachIdle=Source(wx.routeBus,"Coach at rest","CoachIdle",0,true,22f);
        foreach(var wheel in new[]{wx.eastTyres,wx.westTyres,wx.laneTyres,wx.coachIdle}){
            wheel.priority=175;wheel.transform.localPosition=new Vector3(0,.412f,.25f);
        }
        foreach(var v in O.FindObjectsOfType<AudioSource>(true))switch(v.name){
            case "SFX_BathFill_Loop":v.clip=Cue("WarmBath");break;
            case "SFX_Shower_Loop":v.clip=Cue("TileSpray");break;
            case "SFX_WashTower_Loop":v.clip=Cue("Laundry");break;
            case "Local crackle":v.clip=Cue("Hearth");v.volume=.252f;break;
            case "FlushButton":v.clip=Cue("BowlSwirl");v.volume=.152f;break;
        }
        var machine=O.FindObjectOfType<JejuWashTowerController>();
        machine.startupClip=Cue("WashStart");machine.chimeClip=Cue("WashDone");
        machine.signalAudio.volume=.251f;Bind(machine);
        var lp=room.lowpass.ToList();var rv=room.gain.ToList();
        int count=0;
        foreach(var door in O.FindObjectsOfType<JejuDoorController>(true)){
            if(door.stayOwner)continue;
            var who=door.sfxSource?door.sfxSource.name:door.name;
            string type=who.Contains("SteelEntry")?"Porch":who.Contains("BathDoor")?"Bath":
                who.Contains("Curtain")||who.Contains("Blackout")?"Linen":who.Contains("Jungmun")?"Timber":"Glass";
            if(!door.sfxSource){
                var a=Source(door.transform,"Sound of "+who,null,.56f,false,6.67f);
                var treble=a.gameObject.AddComponent<AudioLowPassFilter>();treble.cutoffFrequency=18500;
                var occlusion=a.gameObject.AddComponent<AudioReverbFilter>();occlusion.reverbPreset=AudioReverbPreset.User;
                occlusion.room=-10000;occlusion.dryLevel=0;
                lp.Add(treble);rv.Add(occlusion);door.sfxSource=a;
            }
            door.sfxSource.volume=type=="Porch"?.279f:(type=="Linen"?.348f:.299f);
            door.sfxSource.spatialBlend=1;
            door.sfxSource.minDistance=.79f;door.sfxSource.maxDistance=7.25f;door.sfxSource.rolloffMode=AudioRolloffMode.Linear;
            door.openClip=Cue(type+"Open");door.closeClip=Cue(type+"Shut");
            door.pullClip=Cue(type=="Linen"?"SoftDrape":"SoftRail");door.stayClip=Cue("LampSwitch");
            Bind(door);count++;
        }
        // The score is a non-spatial listener bed. The shoreline still ducks it.
        // Keep portals and wall occlusion on point sounds and outdoor ambience only.
        for(int k=lp.Count-1;k>=0;k--){
            if(lp[k]&&lp[k].gameObject==music.gameObject){
                lp[k].enabled=false;rv[k].enabled=false;
                Changed(lp[k]);Changed(rv[k]);
                lp.RemoveAt(k);rv.RemoveAt(k);
            }
        }
        if(lp.Count!=rv.Count)throw new Exception("Interior sound pairs");
        room.lowpass=lp.ToArray();room.gain=rv.ToArray();Bind(room);
        gate.moveClip=Cue("GateSlide");gate.settleClip=Cue("GateSettle");
        gate.pressClip=Cue("Touch");gate.errorClip=Cue("Wrong");
        Bind(gate);
        Debug.Log("INLET INTERIOR "+count+" doors, curtains and frames, "+lp.Count+" distance filters");
        if(!music||!music.clip||music.clip.channels!=2||music.clip.length<200||music.clip.loadType!=AudioClipLoadType.CompressedInMemory)
            throw new Exception("Music import");
        music.volume=0;music.loop=music.playOnAwake=true;
        music.spatialBlend=0;music.priority=98;
        Localized(music);
        // Set only the starting level. The video player's own slider remains local.
        var receiver=O.FindObjectsOfType<Yamadev.YamaStream.Controller>(true).Single();
        var data=new SerializedObject(receiver);
        var initial=data.FindProperty("_volume");
        if(initial==null)throw new Exception("Media gain");
        initial.floatValue=Mathf.Min(initial.floatValue,.127f);
        data.ApplyModifiedPropertiesWithoutUndo();
        Bind(receiver);
        var speaker=skip.First(x=>x.name=="Audio Source");
        speaker.volume=Mathf.Min(speaker.volume,.127f);
        Changed(speaker);
        foreach(var bed in new[]{wx.closeWater,wx.breezeAudio,wx.rainAudio,wx.oceanWavesAudio,wx.drizzleDrops,wx.snowWhisper,wx.cricketsAudio,wx.offshoreRumble,wx.thunderSource})
            if(bed)bed.volume=0f;
        var effects=O.FindObjectsOfType<AudioSource>(true).Where(v=>v!=music&&!skip.Contains(v)).OrderBy(v=>v.name).ToArray();
        foreach(var a in effects){
            if(a.clip && !AssetDatabase.GetAssetPath(a.clip).StartsWith(Assets))throw new Exception("Audio routing "+a.name+" "+a.clip.name);
            if(!a.clip && a.playOnAwake)throw new Exception("Blank loop "+a.name);
            Localized(a);
        }
        panel.worldEffects=effects;Bind(panel);
        cat.worldSounds=O.FindObjectsOfType<AudioSource>(true).Where(q=>q!=cat.score).ToArray();Bind(cat);
        Bind(wx);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("INLET MUSIC "+music.clip.name+" seconds="+music.clip.length+" effects="+effects.Length+" separate="+skip.Count+" loops="+effects.Count(v=>v.loop));
    }
    
}