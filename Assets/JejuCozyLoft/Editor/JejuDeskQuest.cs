using System;
using UnityEditor;
using UnityEngine;
using Yamadev.YamaStream;
using Yamadev.YamaStream.Script;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool InstallDeskQuest()
        {
            if(root.Find("DeskQuest3WithBabble")) return false;
            var t=New("DeskQuest3WithBabble", Vector3.zero);
            var stand=T("VR_Stand_Base").GetComponent<Renderer>().bounds.center;
            t.position=stand+Vector3.up*.173f;
            t.rotation=Quaternion.LookRotation(new Vector3(-.8660254f,0,.5f),Vector3.up);
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(F+"DeskQuest3Assembly.prefab");
            if(!model)throw new InvalidOperationException("Missing Quest 3 assembly");
            var mesh=(GameObject)PrefabUtility.InstantiatePrefab(model,t);
            mesh.transform.localPosition=Vector3.zero;mesh.transform.localRotation=Quaternion.identity;
            foreach(var old in original){
                if(!old)continue;
                string n=old.name;
                if(n.StartsWith("VR_Quest3_")||n.StartsWith("VR_Babble_")||n.StartsWith("VR_Strap_Arm_")||n=="VR_Top_Strap"||n=="VR_PaperTracker_OLED")Hide(old);
            }
            return true;
        }

        static bool InstallDefaultTVPlaylist()
        {
            var container=T("VideoPlayer_Projector").GetComponentInChildren<PlayListContainer>(true);
            if(!container)throw new InvalidOperationException("No Yama playlist container");
            const string title="로프트 플레이리스트";
            const string first="https://www.youtube.com/watch?v=l9skPNljD_I";
            const string firstTitle="인류 마지막 생존자인 당신의 장례식 - 포스트 아포칼립스 감성 앰비언트 11곡";
            var holder=container.transform.Find("JejuDefaultPlaylist");
            bool created=!holder;
            if(created){
                holder=new GameObject("JejuDefaultPlaylist").transform;
                holder.SetParent(container.transform,false);
                holder.SetSiblingIndex(1);  // Yama reserves child 0 for the template.
            }
            var list=created?holder.gameObject.AddComponent<PlayList>():holder.GetComponent<PlayList>();
            var so=new SerializedObject(list);
            so.FindProperty("playListName").stringValue=title;
            var tracks=so.FindProperty("tracks");
            void SetTrack(int i,string url,string label){
                var track=tracks.GetArrayElementAtIndex(i);
                track.FindPropertyRelative("Mode").enumValueIndex=(int)VideoPlayerType.AVProVideoPlayer;
                track.FindPropertyRelative("Title").stringValue=label;
                track.FindPropertyRelative("Url").stringValue=url;
            }
            if(created){
                tracks.arraySize=3;
                SetTrack(1,"https://www.youtube.com/watch?v=dB_3t3VT3ss","「I wish I could go back in time.」gumi sv");
                SetTrack(2,"https://www.youtube.com/watch?v=NNa06tLlfFQ","꒰ა sorrows seeping ໒꒱");
            }else{
                int previous=Array.FindIndex(list.Tracks??Array.Empty<PlaylistTrack>(),t=>t!=null&&t.Url==first);
                if(previous<0)tracks.InsertArrayElementAtIndex(0);
                else if(previous>0)tracks.MoveArrayElement(previous,0);
            }
            SetTrack(0,first,firstTitle);
            if(!so.ApplyModifiedPropertiesWithoutUndo()&&!created)return false;
            Record(list);
            return true;
        }
    }
}
