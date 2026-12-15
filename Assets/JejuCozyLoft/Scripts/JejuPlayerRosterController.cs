using System;
using VRC.SDK3.Rendering;
using VRC.Udon.Common.Interfaces;
using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;
using VRC.Udon;
#if VRC_ENABLE_PLAYER_PERSISTENCE
using VRC.SDK3.Persistence;
#endif

namespace JejuCozyLoft
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class JejuPlayerRosterController : UdonSharpBehaviour
    {
        [Header("Header & Count")]
        public Text countHeaderLabel;

        [Header("Selected Avatar Profile Card (256x256 Auto Face Portrait)")]
        public RawImage profilePortraitImage;
        public Texture fallbackPortraitTexture;
        public RenderTexture portraitRenderTexture;
        public Camera profileSnapshotCamera;
        public Light profileFillLight;
        public Text profileNicknameLabel;
        public Text profileBadgesLabel;
        public Text profilePlatformLabel;
        public Text profileAvatarSpecLabel;

        [Header("Roster Rows (up to 6 visible per page with 128x128 Auto Face Thumbnails)")]
        public Text[] rowTextSlots;
        public Image[] rowBackgrounds;
        public RawImage[] rowPortraitImages;
        public RenderTexture[] rowPortraitRTs;
        public Text pageIndicatorLabel;

        private const int LAYER_REMOTE_PLAYER = 1 << 9;
        private const int LAYER_LOCAL_MIRROR = 1 << 18;


        // The owner keeps the visit ledger. Each client keeps its full portraits locally.
        // A small RGB565 contact sheet also makes departed guests visible to late joiners.
        private const int Limit = 256;
        private const int Thumb = 20;
        private const int TileBytes = Thumb*Thumb*2;
        [UdonSynced] private string[] names = new string[0];
        [UdonSynced] private string[] platforms = new string[0];
        [UdonSynced] private string[] badges = new string[0];
        [UdonSynced] private int[] ids = new int[0];
        [UdonSynced] private int[] joined = new int[0];
        [UdonSynced] private int[] lastLeft = new int[0];
        [UdonSynced] private int[] stayed = new int[0];
        [UdonSynced] private int[] eyeCm = new int[0];
        [UdonSynced] private int[] thumbnailRevision = new int[0];
        [UdonSynced] private byte[] archive = new byte[0];

        private VRCPlayerApi[] livePlayers = new VRCPlayerApi[100];
        private Texture2D[] photos = new Texture2D[Limit];
        private Texture2D[] archivePhotos = new Texture2D[Limit];
        private int[] revisionSeen = new int[Limit];
        private string[] knownName = new string[Limit];
        private int[] lastSession = new int[Limit];
        private float[] nextPhoto = new float[Limit];
        private float nextScan, nextCamera, nextSend;
        private bool dirty, selectSelf = true;
        private int selected, page, cursor, pending = -1, pendingSession;
        private string pendingName;
        private Color32[] pixels;
        private int Now(){return (int)((Networking.GetNetworkDateTime().Ticks - 621355968000000000L)/10000000L);}
        public override void OnPostSerialization(VRC.Udon.Common.SerializationResult result){if(!result.success)dirty=true;}
        private bool IsWriter(){return Networking.IsOwner(gameObject);}
        private void Start(){
            ko = IsKorean(VRCPlayerApi.GetCurrentLanguage());
            if(profileSnapshotCamera!=null)profileSnapshotCamera.enabled=false;
            if(profileFillLight!=null)profileFillLight.enabled=false;
            RefreshRoster();
        }

        // Korean when the player's VRChat display language is Korean, English otherwise.
        private bool ko;
        private bool IsKorean(string language) { return language != null && language.StartsWith("ko"); }

        public override void OnLanguageChanged(string language)
        {
            ko = IsKorean(language);
            // Same redraw as OnDeserialization; it only reads the synced arrays and scene labels.
            RefreshRoster();
        }

        // Roles and platforms are synced from the owner as fixed keys (Reconcile, ResolvePlatformLabel).
        // They stay unchanged in the synced data and are translated here, only when drawn.
        private string RoleText(string role)
        {
            if (ko || role == null) return role;
            if (role == "INSTANCE MASTER · 방장") return "Instance master";
            if (role == "INSTANCE OWNER") return "Instance owner";
            if (role == "VRC+ SUPPORTER") return "VRC+ supporter";
            if (role == "방문객") return "Guest";
            return role;
        }
        private string PlatformText(string platform)
        {
            if (ko || platform == null || !platform.StartsWith("미확인")) return platform;
            return "Unknown" + platform.Substring(3);
        }
        private int FindName(string nickname){return Array.IndexOf(names,nickname);}
        private int[] Grow(int[] array,int size){var a=new int[size];Array.Copy(array,a,array.Length);return a;}
        private string[] GrowNames(string[] array,int size){var a=new string[size];Array.Copy(array,a,array.Length);return a;}
        private int Register(string nickname){
            int i=names.Length;
            if(i<Limit){
                int size=i+1;names=GrowNames(names,size);platforms=GrowNames(platforms,size);badges=GrowNames(badges,size);
                ids=Grow(ids,size);joined=Grow(joined,size);stayed=Grow(stayed,size);lastLeft=Grow(lastLeft,size);
                eyeCm=Grow(eyeCm,size);thumbnailRevision=Grow(thumbnailRevision,size);
                var larger=new byte[size*TileBytes];Array.Copy(archive,larger,archive.Length);archive=larger;
            }else{
                i=-1;
                for(int k=0;k<names.Length;k++)if(ids[k]==0 && (i<0||lastLeft[k]<lastLeft[i]))i=k;
                if(i<0)return -1;
                stayed[i]=0;lastLeft[i]=0;thumbnailRevision[i]=0;
                Array.Clear(archive,i*TileBytes,TileBytes);
            }
            names[i]=nickname;return i;
        }
        private void CloseVisit(int i,int now){
            stayed[i]+=Mathf.Max(0,now-joined[i]);ids[i]=0;lastLeft[i]=now;dirty=true;
        }
        private void Reconcile(){
            if(!IsWriter())return;
            int now=Now(), count=VRCPlayerApi.GetPlayerCount();
            if(count>livePlayers.Length)livePlayers=new VRCPlayerApi[count];
            VRCPlayerApi.GetPlayers(livePlayers);
            for(int k=0;k<names.Length;k++)if(ids[k]>0){
                var member=VRCPlayerApi.GetPlayerById(ids[k]-1);
                if(!Utilities.IsValid(member)||member.displayName!=names[k])CloseVisit(k,now);
            }
            for(int n=0;n<count;n++){
                var person=livePlayers[n];if(!Utilities.IsValid(person))continue;
                int i=FindName(person.displayName);if(i<0)i=Register(person.displayName);if(i<0)continue;
                if(ids[i]!=person.playerId+1){if(ids[i]>0)CloseVisit(i,now);ids[i]=person.playerId+1;joined[i]=now;dirty=true;}
                string role=person.isMaster?"INSTANCE MASTER · 방장":person.isInstanceOwner?"INSTANCE OWNER":person.isVRCPlus?"VRC+ SUPPORTER":"방문객";
                string platform=ResolvePlatformLabel(person);int height=Mathf.RoundToInt(100*person.GetAvatarEyeHeightAsMeters());
                if(platforms[i]!=platform||badges[i]!=role||Mathf.Abs(eyeCm[i]-height)>1){
                    platforms[i]=platform;badges[i]=role;eyeCm[i]=height;dirty=true;
                }
            }
        }
        public override void OnPlayerJoined(VRCPlayerApi player){nextScan=0;}
        public override void OnPlayerLeft(VRCPlayerApi player){
            if(IsWriter() && player!=null){int i=FindName(player.displayName);if(i>=0 && ids[i]==player.playerId+1)CloseVisit(i,Now());}
            nextScan=0;
        }
        public override void OnDeserialization(){RefreshRoster();}
        public override void OnOwnershipTransferred(VRCPlayerApi player){nextScan=0;}
        public override void OnAvatarChanged(VRCPlayerApi player){nextScan=0;}
        public override void OnAvatarEyeHeightChanged(VRCPlayerApi player,float previous){nextScan=0;}
        private void Update(){
            float now=Time.unscaledTime;
            if(now>=nextScan){nextScan=now+2;Reconcile();RefreshRoster();}
            if(dirty && IsWriter() && now>=nextSend && !Networking.IsClogged){dirty=false;nextSend=now+6;RequestSerialization();}
            if(pending<0 && now>=nextCamera && names.Length>0){
                nextCamera=now+.18f;
                for(int n=0;n<names.Length;n++){
                    int i=cursor++%names.Length;
                    if(ids[i]<=0||now<nextPhoto[i])continue;
                    var member=VRCPlayerApi.GetPlayerById(ids[i]-1);
                    if(!Utilities.IsValid(member)||member.displayName!=names[i]||profileSnapshotCamera==null||portraitRenderTexture==null)continue;
                    if (!CapturePlayerFaceToTarget(member,portraitRenderTexture)) {nextPhoto[i]=now+3f;continue;}
                    pending=i;pendingName=names[i];pendingSession=ids[i];
                    VRCAsyncGPUReadback.Request(portraitRenderTexture,0,TextureFormat.RGBA32,(IUdonEventReceiver)this);
                    nextPhoto[i]=now+300f;break;
                }
            }
        }
        public override void OnAsyncGpuReadbackComplete(VRCAsyncGPUReadbackRequest request){
            int i=pending;pending=-1;
            if(i<0 || i>=names.Length || names[i]!=pendingName || (ids[i]!=0 && ids[i]!=pendingSession))return;
            if(request.hasError){nextPhoto[i]=Time.unscaledTime+15;return;}
            int width=portraitRenderTexture.width,height=portraitRenderTexture.height;
            if(pixels==null || pixels.Length!=width*height)pixels=new Color32[width*height];
            if(!request.TryGetData(pixels)){nextPhoto[i]=Time.unscaledTime+15;return;}
            const int size=128;
            if(photos[i]==null)photos[i]=new Texture2D(size,size,TextureFormat.RGB24,false);
            var image=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)image[y*size+x]=pixels[(y*height/size)*width+x*width/size];
            photos[i].SetPixels32(image);photos[i].Apply(false,false);
            if(IsWriter()){
                for(int y=0;y<Thumb;y++)for(int x=0;x<Thumb;x++){
                    Color32 p=pixels[((2*y+1)*height/(2*Thumb))*width+(2*x+1)*width/(2*Thumb)];
                    int rgb=(p.r>>3)<<11 | (p.g>>2)<<5 | (p.b>>3);
                    int k=i*TileBytes+2*(y*Thumb+x);archive[k]=(byte)(rgb>>8);archive[k+1]=(byte)(rgb&255);
                }
                thumbnailRevision[i]++;dirty=true;
            }
            RefreshRoster();
        }
        private Texture Portrait(int i){
            if(photos[i]!=null)return photos[i];
            if(thumbnailRevision[i]<=0)return fallbackPortraitTexture;
            if(archivePhotos[i]==null || revisionSeen[i]!=thumbnailRevision[i]){
                if(archivePhotos[i]==null)archivePhotos[i]=new Texture2D(Thumb,Thumb,TextureFormat.RGB24,false);
                var small=new Color32[Thumb*Thumb];
                for(int k=0;k<small.Length;k++){
                    int j=i*TileBytes+2*k,rgb=archive[j]*256+archive[j+1];
                    small[k]=new Color32((byte)(((rgb>>11)&31)*255/31),(byte)(((rgb>>5)&63)*255/63),(byte)((rgb&31)*255/31),255);
                }
                archivePhotos[i].SetPixels32(small);archivePhotos[i].Apply(false,false);revisionSeen[i]=thumbnailRevision[i];
            }
            return archivePhotos[i];
        }
        public void RefreshRoster(){
            int online=0;
            for(int i=0;i<names.Length;i++){
                if(ids[i]>0)online++;
                if(knownName[i]!=names[i]){
                    knownName[i]=names[i];if(photos[i]!=null)Destroy(photos[i]);if(archivePhotos[i]!=null)Destroy(archivePhotos[i]);
                    photos[i]=null;archivePhotos[i]=null;revisionSeen[i]=0;lastSession[i]=0;
                }
                if(ids[i]!=lastSession[i]){
                    lastSession[i]=ids[i];if(ids[i]>0)nextPhoto[i]=Time.unscaledTime+3f;
                }
            }
            var local=Networking.LocalPlayer;
            if(selectSelf && Utilities.IsValid(local)){int i=FindName(local.displayName);if(i>=0){selected=i;page=i/6;selectSelf=false;}}
            if(countHeaderLabel)countHeaderLabel.text=(ko?"접속 중 ":"Online ")+online+(ko?"명  ·  방문 기록 ":"  ·  Visitors ")+names.Length+(ko?"명":"");
            if(pageIndicatorLabel)pageIndicatorLabel.text=(page+1)+" / "+Mathf.Max(1,(names.Length+5)/6);
            for(int r=0;r<rowTextSlots.Length;r++){
                int i=page*6+r;bool has=i<names.Length,away=has && ids[i]==0;
                var tint=away?new Color(.60f,.60f,.60f,1):Color.white;
                if(rowTextSlots[r]){rowTextSlots[r].text=has?names[i]+(away?(ko?"  ·  퇴실":"  ·  Left"):""):"";rowTextSlots[r].color=tint;}
                if(rowPortraitImages[r]){rowPortraitImages[r].enabled=has;rowPortraitImages[r].texture=has?Portrait(i):fallbackPortraitTexture;rowPortraitImages[r].color=tint;}
                if(rowBackgrounds[r])rowBackgrounds[r].color=!has?new Color(.16f,.14f,.12f,.3f):i==selected?new Color(.36f,.29f,.20f,.85f):new Color(.22f,.19f,.16f,.65f);
            }
            if(selected>=names.Length)return;
            int s=selected;bool active=ids[s]>0;
            profileNicknameLabel.text=names[s];
            profilePlatformLabel.text=(ko?"플랫폼 · ":"Platform · ")+PlatformText(platforms[s]);
            profileBadgesLabel.text=(active?"":(ko?"퇴실  ·  ":"Left  ·  "))+RoleText(badges[s])+(Utilities.IsValid(local)&&local.displayName==names[s]?"  ·  ME":"");
            int seconds=stayed[s]+(active?Mathf.Max(0,Now()-joined[s]):0);
            profileAvatarSpecLabel.text=(ko?"아바타 ":"Avatar ")+(eyeCm[s]*.01f).ToString("F2")+(ko?"m  ·  누적 체류 ":"m  ·  Total stay ")+(seconds/60)+(ko?"분":" min");
            profilePortraitImage.texture=Portrait(s);profilePortraitImage.color=active?Color.white:new Color(.65f,.65f,.65f,1);
        }
        private void SelectRowOnPage(int row){int i=page*6+row;if(i<names.Length){selectSelf=false;selected=i;RefreshRoster();}}
        public void SelectRow0(){SelectRowOnPage(0);} public void SelectRow1(){SelectRowOnPage(1);}
        public void SelectRow2(){SelectRowOnPage(2);} public void SelectRow3(){SelectRowOnPage(3);}
        public void SelectRow4(){SelectRowOnPage(4);} public void SelectRow5(){SelectRowOnPage(5);}
        public void SelectMyProfile(){selectSelf=true;RefreshRoster();}
        public void NextPlayerProfile(){if(names.Length>0){selectSelf=false;selected=(selected+1)%names.Length;page=selected/6;RefreshRoster();}}
        public void NextPage(){selectSelf=false;page=(page+1)%Mathf.Max(1,(names.Length+5)/6);RefreshRoster();}
        public void RefreshProfileNow(){SelectMyProfile();}
        public void CaptureSelectedPortrait(){RefreshRoster();}
        private string GetLocalPlatformTag()
        {
#if UNITY_ANDROID
            return "QUEST";
#elif UNITY_IOS
            return "iOS";
#else
            return "PC";
#endif
        }

        private string DetectTrackingMode(VRCPlayerApi p)
        {
            if (!Utilities.IsValid(p)) return "DESK";
            if (!p.IsUserInVR()) return "DESK";
            Vector3 lFoot = p.GetBonePosition(HumanBodyBones.LeftFoot);
            Vector3 rFoot = p.GetBonePosition(HumanBodyBones.RightFoot);
            if ((lFoot - p.GetPosition()).sqrMagnitude > 0.002f && (rFoot - p.GetPosition()).sqrMagnitude > 0.002f)
            {
                return "VR·FBT";
            }
            return "VR";
        }

        private void PublishLocalPlatformKeys()
        {
#if VRC_ENABLE_PLAYER_PERSISTENCE
            VRCPlayerApi local = Networking.LocalPlayer;
            if (Utilities.IsValid(local))
            {
                PlayerData.SetString("jeju_plat", GetLocalPlatformTag());
            }
#endif
        }

#if VRC_ENABLE_PLAYER_PERSISTENCE
        public override void OnPlayerRestored(VRCPlayerApi player)
        {
            if (Utilities.IsValid(player) && player.isLocal)
            {
                PublishLocalPlatformKeys();
            }
            nextScan=0;
        }
#endif
        private string ResolvePlatformLabel(VRCPlayerApi p)
        {
            string plat = "미확인";
            if (Utilities.IsValid(p))
            {
                if (p.isLocal)
                {
                    plat = GetLocalPlatformTag();
                }
#if VRC_ENABLE_PLAYER_PERSISTENCE
                else if (PlayerData.HasKey(p, "jeju_plat"))
                {
                    string synced = PlayerData.GetString(p, "jeju_plat");
                    if (!string.IsNullOrEmpty(synced)) plat = synced;
                }
#endif
            }
            string track = DetectTrackingMode(p);
            return plat + " · " + track;
        }

        private bool CapturePlayerFaceToTarget(VRCPlayerApi p, RenderTexture targetRt)
        {
            var head = p.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
            Vector3 forward = head.rotation * Vector3.forward;
            Vector3 up = head.rotation * Vector3.up;
            // Keep the cached portrait while the visitor looks into a tabletop, rolls over,
            // or before tracking is ready. A retry does not reset the regular five-minute interval.
            if (Mathf.Abs(forward.y) > .66f || up.y < .66f) return false;
            float eyeHeight = p.GetAvatarEyeHeightAsMeters();
            if (eyeHeight <= 0f) return false;
            float avatarScale = Mathf.Clamp(eyeHeight / 1.55f, .12f, 3.5f);
            Vector3 center = head.position;
            Vector3 left = p.GetBonePosition(HumanBodyBones.LeftEye);
            Vector3 right = p.GetBonePosition(HumanBodyBones.RightEye);
            float span = Vector3.Distance(left,right);
            if (left != Vector3.zero && right != Vector3.zero && span > .02f*avatarScale &&
                span < .18f*avatarScale && Vector3.Distance((left+right)*.5f,center) < .25f*avatarScale)
                center = (left+right)*.5f;
            else if (head.position == Vector3.zero && p.GetPosition().sqrMagnitude > .1f) return false;
            Vector3 lookTarget = center - up * (.053f * avatarScale);
            Vector3 camPos = lookTarget + forward * (.83f * avatarScale);
            profileSnapshotCamera.fieldOfView = 37f;
            profileSnapshotCamera.orthographic = false;
            profileSnapshotCamera.aspect = 1f;
            profileSnapshotCamera.cullingMask = p.isLocal ? LAYER_LOCAL_MIRROR : LAYER_REMOTE_PLAYER;
            profileSnapshotCamera.nearClipPlane = Mathf.Max(0.02f, 0.04f * avatarScale);
            profileSnapshotCamera.farClipPlane = Mathf.Max(1.0f, 1.45f * avatarScale);
            profileSnapshotCamera.transform.position = camPos;
            profileSnapshotCamera.transform.LookAt(lookTarget, up);
            profileSnapshotCamera.targetTexture = targetRt;

            // Enable gentle studio portrait fill light strictly during the single Render() call
            if (profileFillLight != null)
            {
                profileFillLight.transform.position = camPos + Vector3.up * (0.18f * avatarScale);
                profileFillLight.transform.LookAt(lookTarget, up);
                profileFillLight.cullingMask = profileSnapshotCamera.cullingMask;
                profileFillLight.enabled = true;
            }

            profileSnapshotCamera.Render();

            if (profileFillLight != null)
            {
                profileFillLight.enabled = false;
            }

            return true;
        }
    }
}
