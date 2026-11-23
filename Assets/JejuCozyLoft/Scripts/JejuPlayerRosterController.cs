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
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class JejuPlayerRosterController : UdonSharpBehaviour
    {
        [Header("Header & Count")]
        public Text countHeaderLabel;

        [Header("Selected Avatar Profile Card")]
        public RawImage profilePortraitImage;
        public Texture fallbackPortraitTexture;
        public RenderTexture portraitRenderTexture;
        public Camera profileSnapshotCamera;
        public Text profileNicknameLabel;
        public Text profileBadgesLabel;
        public Text profilePlatformLabel;
        public Text profileAvatarSpecLabel;

        [Header("Roster Rows (up to 6 visible per page)")]
        public Text[] rowTextSlots;
        public Image[] rowBackgrounds;
        public Text pageIndicatorLabel;

        private VRCPlayerApi[] _players = new VRCPlayerApi[82];
        private int _playerCount = 0;
        private int _selectedIndex = 0;
        private int _page = 0;
        private float _refreshAccum = 0f;
        private float _camAccum = 0f;
        private int[] _joinTimesSec = new int[82];

        private void Start()
        {
            if (profileSnapshotCamera != null)
            {
                profileSnapshotCamera.enabled = false;
                if (portraitRenderTexture != null)
                    profileSnapshotCamera.targetTexture = portraitRenderTexture;
            }
            PublishLocalPlatformKeys();
            RefreshRoster();
            CaptureSelectedPortrait();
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
            CaptureSelectedPortrait();
        }

        public override void OnPlayerLeft(VRCPlayerApi player)
        {
            RefreshRoster();
            CaptureSelectedPortrait();
        }

        private void Update()
        {
            _refreshAccum += Time.deltaTime;
            if (_refreshAccum >= 2.0f)
            {
                _refreshAccum = 0f;
                RefreshRoster();
            }

            _camAccum += Time.deltaTime;
            if (_camAccum >= 2.8f)
            {
                _camAccum = 0f;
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

        public void NextPlayerProfile()
        {
            if (_playerCount <= 0) return;
            _selectedIndex = (_selectedIndex + 1) % _playerCount;
            _page = _selectedIndex / 6;
            RefreshRoster();
            CaptureSelectedPortrait();
        }

        public void NextPage()
        {
            int totalPages = Mathf.Max(1, (_playerCount + 5) / 6);
            _page = (_page + 1) % totalPages;
            RefreshRoster();
        }

        public void RefreshProfileNow()
        {
            PublishLocalPlatformKeys();
            RefreshRoster();
            CaptureSelectedPortrait();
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
                // Offline Editor Preview Guard
                if (countHeaderLabel != null) countHeaderLabel.text = "접속자  0 / 16   ·   입실 대기";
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
                countHeaderLabel.text = "접속 중인 사용자  " + _playerCount + "명   ·   입실 환영";
            if (pageIndicatorLabel != null)
                pageIndicatorLabel.text = (_page + 1) + " / " + totalPages;

            if (rowTextSlots != null)
            {
                for (int r = 0; r < rowTextSlots.Length; r++)
                {
                    if (rowTextSlots[r] == null) continue;
                    int idx = _page * 6 + r;
                    if (idx < _playerCount && Utilities.IsValid(_players[idx]))
                    {
                        VRCPlayerApi p = _players[idx];
                        string platStr = ResolvePlatformLabel(p);
                        float h = p.GetAvatarEyeHeightAsMeters();
                        string role = p.isMaster ? "★방장" : (p.isLocal ? "본인" : (p.isVRCPlus ? "VRC+" : "게스트"));
                        rowTextSlots[r].text = "[" + (idx + 1) + "] [" + platStr + "]  " + p.displayName + "   ·   " + h.ToString("F2") + "m · " + role;
                    }
                    else
                    {
                        rowTextSlots[r].text = "";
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
                profileAvatarSpecLabel.text = "아바타 신장 " + eyeH.ToString("F2") + "m  ·  체류 " + stayMin + "분";
        }

        public void CaptureSelectedPortrait()
        {
            if (_selectedIndex < 0 || _selectedIndex >= _playerCount) return;
            VRCPlayerApi p = _players[_selectedIndex];
            if (!Utilities.IsValid(p) || profileSnapshotCamera == null || portraitRenderTexture == null) return;

            VRCPlayerApi.TrackingData head = p.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
            Vector3 headPos = head.position;
            Vector3 headFwd = head.rotation * Vector3.forward;
            headFwd.y = 0f;
            if (headFwd.sqrMagnitude < 0.001f) headFwd = Vector3.forward;
            headFwd.Normalize();

            Vector3 camPos = headPos + headFwd * 0.68f + Vector3.down * 0.04f;
            profileSnapshotCamera.transform.position = camPos;
            profileSnapshotCamera.transform.LookAt(headPos + Vector3.down * 0.06f, Vector3.up);
            profileSnapshotCamera.targetTexture = portraitRenderTexture;
            profileSnapshotCamera.Render();

            if (profilePortraitImage != null)
            {
                profilePortraitImage.texture = portraitRenderTexture;
            }
        }
    }
}
