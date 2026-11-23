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
    /// <summary>
    /// World-matched Entryway Guest Roster & Automatic Avatar Face Portrait System.
    /// Automatically captures each player's current avatar face on join, avatar swap, height change,
    /// and quiet background round-robin using VRChat's MirrorReflection (Layer 18 for local head)
    /// and Player (Layer 9 for remote avatars) culling masks so walls/furniture never block the face.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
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

        private VRCPlayerApi[] _players = new VRCPlayerApi[82];
        private int _playerCount = 0;
        private int _selectedIndex = 0;
        private int _page = 0;
        private int _rowCaptureCursor = 0;
        private float _refreshAccum = 0f;
        private float _autoCaptureAccum = 0f;
        private float _selectedCaptureAccum = 0f;
        private float _settleTimerA = -1f;
        private float _settleTimerB = -1f;
        private int[] _joinTimesSec = new int[82];

        private void Start()
        {
            if (profileSnapshotCamera != null)
            {
                profileSnapshotCamera.enabled = false;
                profileSnapshotCamera.clearFlags = CameraClearFlags.SolidColor;
                profileSnapshotCamera.backgroundColor = new Color(0.16f, 0.14f, 0.12f, 1f);
                profileSnapshotCamera.fieldOfView = 27f;
                if (portraitRenderTexture != null)
                    profileSnapshotCamera.targetTexture = portraitRenderTexture;
            }
            if (profileFillLight != null)
            {
                profileFillLight.enabled = false;
            }
            PublishLocalPlatformKeys();
            RefreshRoster();
            SelectLocalPlayerDefault();
            ScheduleAvatarSettleCaptures();
        }

        private void ScheduleAvatarSettleCaptures()
        {
            // Immediate + delayed captures to catch avatar download/scale settle automatically
            _settleTimerA = 1.2f;
            _settleTimerB = 3.8f;
            CaptureSelectedPortrait();
        }

        private void SelectLocalPlayerDefault()
        {
            VRCPlayerApi local = Networking.LocalPlayer;
            if (!Utilities.IsValid(local)) return;
            for (int i = 0; i < _playerCount; i++)
            {
                if (Utilities.IsValid(_players[i]) && _players[i].playerId == local.playerId)
                {
                    _selectedIndex = i;
                    _page = i / 6;
                    UpdateRowHighlights();
                    UpdateSelectedProfileText();
                    return;
                }
            }
        }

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
            RefreshRoster();
            ScheduleAvatarSettleCaptures();
        }

        public override void OnPlayerDataUpdated(VRCPlayerApi player, PlayerData.Info[] infos)
        {
            RefreshRoster();
        }
#endif

        public override void OnPlayerJoined(VRCPlayerApi player)
        {
            if (Utilities.IsValid(player))
            {
                int slot = Mathf.Clamp(player.playerId % 82, 0, 81);
                _joinTimesSec[slot] = (int)Time.realtimeSinceStartup;
            }
            RefreshRoster();
            ScheduleAvatarSettleCaptures();
        }

        public override void OnPlayerLeft(VRCPlayerApi player)
        {
            RefreshRoster();
            CaptureSelectedPortrait();
        }

        public override void OnAvatarChanged(VRCPlayerApi player)
        {
            RefreshRoster();
            ScheduleAvatarSettleCaptures();
        }

        public override void OnAvatarEyeHeightChanged(VRCPlayerApi player, float prevEyeHeightAsMeters)
        {
            RefreshRoster();
            ScheduleAvatarSettleCaptures();
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_settleTimerA > 0f)
            {
                _settleTimerA -= dt;
                if (_settleTimerA <= 0f)
                {
                    CaptureSelectedPortrait();
                    CaptureAllVisibleRowsOnce();
                }
            }
            if (_settleTimerB > 0f)
            {
                _settleTimerB -= dt;
                if (_settleTimerB <= 0f)
                {
                    CaptureSelectedPortrait();
                    CaptureAllVisibleRowsOnce();
                }
            }

            _refreshAccum += dt;
            if (_refreshAccum >= 2.0f)
            {
                _refreshAccum = 0f;
                RefreshRoster();
            }

            // Quietly update 1 visible row face thumbnail every 0.85s (negligible GPU cost)
            _autoCaptureAccum += dt;
            if (_autoCaptureAccum >= 0.85f)
            {
                _autoCaptureAccum = 0f;
                CaptureNextVisibleRowPortrait();
            }

            // Quietly keep the featured left face portrait fresh every 2.2s
            _selectedCaptureAccum += dt;
            if (_selectedCaptureAccum >= 2.2f)
            {
                _selectedCaptureAccum = 0f;
                CaptureSelectedPortrait();
            }
        }

        public void SelectRow0() { SelectRowOnPage(0); }
        public void SelectRow1() { SelectRowOnPage(1); }
        public void SelectRow2() { SelectRowOnPage(2); }
        public void SelectRow3() { SelectRowOnPage(3); }
        public void SelectRow4() { SelectRowOnPage(4); }
        public void SelectRow5() { SelectRowOnPage(5); }

        private void SelectRowOnPage(int rowOffset)
        {
            int idx = _page * 6 + rowOffset;
            if (idx >= 0 && idx < _playerCount)
            {
                _selectedIndex = idx;
                UpdateSelectedProfileText();
                UpdateRowHighlights();
                CaptureSelectedPortrait();
            }
        }

        public void SelectMyProfile()
        {
            PublishLocalPlatformKeys();
            RefreshRoster();
            SelectLocalPlayerDefault();
            CaptureSelectedPortrait();
        }

        public void NextPlayerProfile()
        {
            if (_playerCount <= 0) return;
            _selectedIndex = (_selectedIndex + 1) % _playerCount;
            _page = _selectedIndex / 6;
            RefreshRoster();
            CaptureSelectedPortrait();
            CaptureAllVisibleRowsOnce();
        }

        public void NextPage()
        {
            int totalPages = Mathf.Max(1, (_playerCount + 5) / 6);
            _page = (_page + 1) % totalPages;
            RefreshRoster();
            CaptureAllVisibleRowsOnce();
        }

        public void RefreshProfileNow()
        {
            SelectMyProfile();
            CaptureAllVisibleRowsOnce();
        }

        private string ResolvePlatformLabel(VRCPlayerApi p)
        {
            string plat = "PC";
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

        public void RefreshRoster()
        {
            int rawCount = VRCPlayerApi.GetPlayerCount();
            if (rawCount <= 0)
            {
                if (countHeaderLabel != null) countHeaderLabel.text = "접속자  0명  ·  아바타 얼굴 자동 인식";
                if (pageIndicatorLabel != null) pageIndicatorLabel.text = "1 / 1";
                return;
            }

            VRCPlayerApi.GetPlayers(_players);
            _playerCount = 0;
            for (int i = 0; i < _players.Length; i++)
            {
                if (Utilities.IsValid(_players[i])) _playerCount++;
            }
            if (_selectedIndex >= _playerCount) _selectedIndex = Mathf.Max(0, _playerCount - 1);

            int totalPages = Mathf.Max(1, (_playerCount + 5) / 6);
            if (_page >= totalPages) _page = totalPages - 1;

            if (countHeaderLabel != null)
                countHeaderLabel.text = "접속 중 " + _playerCount + "명  ·  아바타 얼굴 자동 인식";
            if (pageIndicatorLabel != null)
                pageIndicatorLabel.text = (_page + 1) + " / " + totalPages;

            if (rowTextSlots != null)
            {
                for (int r = 0; r < rowTextSlots.Length; r++)
                {
                    int idx = _page * 6 + r;
                    bool occupied = idx < _playerCount && Utilities.IsValid(_players[idx]);
                    if (rowTextSlots[r] != null)
                    {
                        if (occupied)
                        {
                            VRCPlayerApi p = _players[idx];
                            string platStr = ResolvePlatformLabel(p);
                            float h = p.GetAvatarEyeHeightAsMeters();
                            string role = p.isMaster ? "★방장" : (p.isLocal ? "본인" : (p.isVRCPlus ? "VRC+" : "게스트"));
                            rowTextSlots[r].text = "[" + platStr + "]  " + p.displayName + "  ·  " + h.ToString("F2") + "m · " + role;
                        }
                        else
                        {
                            rowTextSlots[r].text = "";
                        }
                    }
                    if (rowPortraitImages != null && r < rowPortraitImages.Length && rowPortraitImages[r] != null)
                    {
                        rowPortraitImages[r].enabled = occupied;
                        if (!occupied && fallbackPortraitTexture != null)
                            rowPortraitImages[r].texture = fallbackPortraitTexture;
                    }
                }
            }
            UpdateRowHighlights();
            UpdateSelectedProfileText();
        }

        private void UpdateRowHighlights()
        {
            if (rowBackgrounds == null) return;
            for (int r = 0; r < rowBackgrounds.Length; r++)
            {
                if (rowBackgrounds[r] == null) continue;
                int idx = _page * 6 + r;
                if (idx >= _playerCount)
                    rowBackgrounds[r].color = new Color(0.16f, 0.14f, 0.12f, 0.30f);
                else if (idx == _selectedIndex)
                    rowBackgrounds[r].color = new Color(0.36f, 0.29f, 0.20f, 0.85f);
                else
                    rowBackgrounds[r].color = new Color(0.22f, 0.19f, 0.16f, 0.65f);
            }
        }

        private void UpdateSelectedProfileText()
        {
            if (_selectedIndex < 0 || _selectedIndex >= _playerCount) return;
            VRCPlayerApi p = _players[_selectedIndex];
            if (!Utilities.IsValid(p)) return;

            if (profileNicknameLabel != null) profileNicknameLabel.text = p.displayName;
            string roleTag = p.isMaster ? "INSTANCE MASTER · 방장" : (p.isInstanceOwner ? "INSTANCE OWNER" : (p.isVRCPlus ? "VRC+ SUPPORTER" : "VISITOR · 방문객"));
            if (p.isLocal) roleTag += " · ME";
            if (profileBadgesLabel != null) profileBadgesLabel.text = roleTag;
            if (profilePlatformLabel != null) profilePlatformLabel.text = "플랫폼: " + ResolvePlatformLabel(p);

            float eyeH = p.GetAvatarEyeHeightAsMeters();
            int stayMin = Mathf.Max(0, ((int)Time.realtimeSinceStartup - _joinTimesSec[Mathf.Clamp(p.playerId % 82, 0, 81)]) / 60);
            if (profileAvatarSpecLabel != null)
                profileAvatarSpecLabel.text = "아바타 " + eyeH.ToString("F2") + "m  ·  체류 " + stayMin + "분  ·  AUTO";
        }

        private void CaptureAllVisibleRowsOnce()
        {
            if (rowPortraitRTs == null || rowPortraitImages == null) return;
            for (int r = 0; r < rowPortraitRTs.Length; r++)
            {
                int idx = _page * 6 + r;
                if (idx >= 0 && idx < _playerCount && Utilities.IsValid(_players[idx]))
                {
                    CapturePlayerFaceToTarget(_players[idx], rowPortraitRTs[r], rowPortraitImages[r]);
                }
            }
        }

        private void CaptureNextVisibleRowPortrait()
        {
            if (_playerCount <= 0 || rowPortraitRTs == null || rowPortraitRTs.Length == 0) return;
            int rowsOnPage = Mathf.Min(rowPortraitRTs.Length, Mathf.Max(0, _playerCount - _page * 6));
            if (rowsOnPage <= 0) return;

            int r = _rowCaptureCursor % rowsOnPage;
            _rowCaptureCursor = (r + 1) % rowsOnPage;
            int idx = _page * 6 + r;
            if (idx >= 0 && idx < _playerCount && Utilities.IsValid(_players[idx]))
            {
                RawImage img = (rowPortraitImages != null && r < rowPortraitImages.Length) ? rowPortraitImages[r] : null;
                CapturePlayerFaceToTarget(_players[idx], rowPortraitRTs[r], img);
            }
        }

        public void CaptureSelectedPortrait()
        {
            if (_selectedIndex < 0 || _selectedIndex >= _playerCount) return;
            VRCPlayerApi p = _players[_selectedIndex];
            if (!Utilities.IsValid(p)) return;
            CapturePlayerFaceToTarget(p, portraitRenderTexture, profilePortraitImage);
        }

        private void CapturePlayerFaceToTarget(VRCPlayerApi p, RenderTexture targetRt, RawImage targetImage)
        {
            if (!Utilities.IsValid(p) || profileSnapshotCamera == null || targetRt == null) return;

            float eyeHeight = Mathf.Clamp(p.GetAvatarEyeHeightAsMeters(), 0.35f, 3.0f);
            float avatarScale = Mathf.Clamp(eyeHeight / 1.55f, 0.32f, 1.90f);

            // Prefer actual Humanoid Head bone position for exact face centering, fallback to TrackingData.Head
            VRCPlayerApi.TrackingData trackHead = p.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
            Vector3 boneHead = p.GetBonePosition(HumanBodyBones.Head);
            bool hasBoneHead = (boneHead - p.GetPosition()).sqrMagnitude > 0.02f;
            Vector3 faceCenter = hasBoneHead
                ? Vector3.Lerp(boneHead + Vector3.up * (0.045f * avatarScale), trackHead.position, 0.35f)
                : trackHead.position;

            // Horizontal forward direction of the avatar's head so face is photographed straight-on
            Vector3 faceFwd = trackHead.rotation * Vector3.forward;
            faceFwd.y = 0f;
            if (faceFwd.sqrMagnitude < 0.001f)
            {
                faceFwd = p.GetRotation() * Vector3.forward;
                faceFwd.y = 0f;
            }
            if (faceFwd.sqrMagnitude < 0.001f) faceFwd = Vector3.forward;
            faceFwd.Normalize();

            // Place camera right in front of avatar face scaled cleanly to avatar height
            float camDist = 0.54f * avatarScale;
            Vector3 camPos = faceCenter + faceFwd * camDist + Vector3.up * (0.015f * avatarScale);
            Vector3 lookTarget = faceCenter - Vector3.up * (0.025f * avatarScale);

            // Critical VRChat Layer Mask:
            // Local player's head mesh is hidden on PlayerLocal (Layer 10) and visible on MirrorReflection (Layer 18)!
            // Remote player's head mesh is rendered on Player (Layer 9) — zero walls/furniture ever obstruct!
            profileSnapshotCamera.cullingMask = p.isLocal ? LAYER_LOCAL_MIRROR : LAYER_REMOTE_PLAYER;
            profileSnapshotCamera.nearClipPlane = Mathf.Max(0.02f, 0.04f * avatarScale);
            profileSnapshotCamera.farClipPlane = Mathf.Max(1.0f, 1.45f * avatarScale);
            profileSnapshotCamera.transform.position = camPos;
            profileSnapshotCamera.transform.LookAt(lookTarget, Vector3.up);
            profileSnapshotCamera.targetTexture = targetRt;

            // Enable gentle studio portrait fill light strictly during the single Render() call
            if (profileFillLight != null)
            {
                profileFillLight.transform.position = camPos + Vector3.up * (0.18f * avatarScale);
                profileFillLight.transform.LookAt(lookTarget, Vector3.up);
                profileFillLight.cullingMask = profileSnapshotCamera.cullingMask;
                profileFillLight.enabled = true;
            }

            profileSnapshotCamera.Render();

            if (profileFillLight != null)
            {
                profileFillLight.enabled = false;
            }

            if (targetImage != null)
            {
                targetImage.texture = targetRt;
                targetImage.enabled = true;
            }
        }
    }
}
