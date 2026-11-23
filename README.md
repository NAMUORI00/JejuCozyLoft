# JejuCozyLoft — 하이디테일 퓨전 복층 원룸 VRChat 월드 (PC)

넓고 여유로운 동선(`8.22m` 와이드 평면)의 현대 한국·제주 퓨전 복층 원룸에 실제 한국식 이중 현관·입실자 프로필 현황판, 카페형 개방식 통유리 테라스 창문과 풍경 거울, 메이커 작업실(커스텀 Quest 3 + V자 Quest Pro 컨트롤러 충전 독 + Bambu Lab X1C 3D 프린터 + 미개봉 택배 박스), 1.7m 성인용 욕조·해바라기 샤워기 욕실, 그리고 글로벌 동기화 24시간 하늘·비·눈 날씨 시스템을 결합한 **PC 전용 고디테일 VRChat 월드**입니다.

---

## 주요 특징

### 1. 한국식 이중 현관 스폰 & 입실자 현황/프로필 보드
- **스폰 위치**: 신발장 앞 현관 단차 전실(`Floor_Entryway_Tile`)
- **이중 현관문 인터랙션 (`JejuDoorController`)**:
  - **1차 외부 방화문**: 스마트 도어락·도어클로저·외시경·말굽 포함, 클릭 시 개폐 및 효과음
  - **2차 3연동 슬라이딩 중문**: 3패널 연동 슬라이드 개폐 + 콜라이더 연동 + 슬라이딩 효과음
  - **띄움 시공 신발장**: 간접 LED, 실외 신발/실내 슬리퍼, 매립형 스모크 월넛/한지 `MENU` 패널
- **BOOTH 스타일 월드 맞춤 입실자 보드 (`JejuPlayerRosterController`)**:
  - 수동 프로필 촬영 버튼 없이 접속(`Start`/`OnPlayerJoined`), 아바타 변경(`OnAvatarChanged`), 신장 변경(`OnAvatarEyeHeightChanged`) 및 백그라운드 라운드로빈 시 **사용 중인 아바타의 얼굴 사진을 자동 캡처**하여 좌측 대형 카드(`256×256`)와 우측 6행 미니 썸네일(`128×128`)에 표시
  - 로컬 플레이어 헤드(`MirrorReflection` 레이어 18) / 원격 플레이어(`Player` 레이어 9) 분리 컬링 + 1프레임 스튜디오 필 라이트로 벽/가구 간섭 없는 선명한 아바타 얼굴 프로필 제공
  - 닉네임(`displayName`), 플랫폼(`PC / QUEST / iOS` — `PlayerData` 동기화 + `VR·FBT / VR / DESK`), 역할(`방장 / VRC+ / 본인`), 아바타 신장(`m`) 및 체류 시간 표시

### 2. 넓은 동선의 1F 리빙·주방·메이커 작업실 & 2F 복층 벙커 침대
- **거실 카펫 전용 개방형 공간**: 넓은 우븐 카펫(`Lounge_WovenRug`)으로 FBT·바닥 휴식 동선 극대화, 75" 스마트 TV(`YamaPlayer`), `QvPen`, 실내 전신 거울 + 전용 `MIRROR` 카드, 인버터 벽걸이 에어컨(`23°C AUTO` LED)
- **주방 & 아일랜드 식탁 + LG 오브제 워시타워 (`JejuWashTowerController`)**:
  - 조리 통로 `1.05m` + 거실 중앙 주동선 `1.50m` 확보, 아일랜드 식탁 바 스툴 2석(`VRCStation`) 및 찻주전자·찻잔·감귤 픽업 소품
  - 상하 결합형 워시타워: 클릭 시 하단 세탁 드럼·세탁물 교차 회전 + 세탁 루프음·종료 차임
- **PC/VR & 메이커 작업대**:
  - 매트 블랙 메시 인체공학 의자(Smooth 64-seg 프레임 + 안티모아레 펠리클 메시 + Y-스파인·헤드레스트)
  - 언더데스크 강화유리 **RTX 4090 / RM1000x / AIO LCD** 커스텀 PC + 4단 툴박스 서랍장
  - **커스텀 Meta Quest 3 + 공식 Project Babble 3D 출력물 페이셜 트래커 & 케이블타이 보조배터리**: 공식 `Project-Babble/BabbleHardware` 3D 출력물 Quest 3 마운트 어댑터(`Quest_3.3MF`) 및 FDM 케이스(`Case FDM.3MF`)를 하단에 장착하고, 후면 헤일로 스트랩에 보조배터리를 검정 케이블타이 2개(래칫 헤드·꼬리 디테일)로 결속 + 곡선 USB-C 케이블 연결
  - **공식 Meta Quest Touch Pro 컴팩트 충전 독**: 기존 작업대 요소를 건드리지 않고 좌측 빈 공간에 둥근 퍽 형태 독 + 수평 바 LED(주황 충전/초록 완충) + WebXR 공식 Touch Pro 컨트롤러를 V자 거치
  - DIY SlimeVR 트래커·인두기·평면 멀티미터(Catmull-Rom 곡선 리드선)·**Bambu Lab X1C + 4스풀 AMS** 및 작업대 하단 **미개봉 쿠팡/아마존 스타일 택배 박스 4개**
- **2F 복층 벙커 침대 + 투명 픽처 창문**: 캐노피 기둥·헤드보드 선반·독서 LED·시어 커튼·페어리 라이트 + 높은 층고를 살린 `1.2m × 0.7m` 투명 유리창으로 침대에서도 하늘·노을·별·날씨 감상 가능

### 3. 확장 스파형 욕실 (`JejuBathFixtureController`)
- 여닫이 욕실 문(`Bath_Door_Pivot`) + **비개폐 고정식 상단 픽스창**(`Bath_Clerestory_*`, 자연 채광 & 프라이버시 유지)
- **1.70m 성인용 독립식 욕조**: 클릭 시 수전 물줄기 + 수면 상승(`Bath_Water_Surface`) + 온수 김 파티클 + 물 채우는 효과음
- **피아노 건반 해바라기 레인 샤워기**: 클릭 시 레인 샤워 물줄기·안개 파티클 + 샤워 루프 효과음

### 4. 현대 제주 해안 로드뷰·메밀밭·오션뷰 + 원거리 파도 효과/사운드 + 글로벌 동기화 날씨
- **카페형 3패널 통유리 슬라이딩 창문 & 인터랙티브 주름 커튼 (`JejuDoorController`)**: 창문을 닫아도 바깥 돌담·메밀밭·등대·바다가 100% 선명하게 보이며, 창문과 커튼 모두 클릭으로 부드럽게 개폐 가능
- **베란다 풍경 거울 (`TerraceMirror_*`)**: 바깥 메밀밭·등대·바다 풍경과 내 모습을 한 화면에 담을 수 있는 각도형 전신 거울 + 전용 `MIRROR` 미니 카드(기본 `OFF`로 유휴 GPU 부하 0)
- **현대 제주 로드뷰 해안 풍경 + 메밀밭 + 탁 트인 베란다 오션뷰**:
  - 4가지 건축 양식(모던 화이트 빌라/카페, 2층 유리 발코니 해안 펜션, 현무암 제주 돌집, 제주 농가+감귤 비닐하우스)의 현대 제주 마을 10채를 좌·우 해안 언덕에 여유롭게 배치하여 **정면 바다 수평선 시야를 탁 트이게 확보**
  - 연속 엇갈림 현무암 밭담, 3개 구역의 하얀 **제주 메밀밭(`Jeju_Buckwheat_*`)**, 340개 아치형 **풀밭(`Jeju_MeadowGrass_*`)**, 구불구불한 현무암 올레길, 해안 방파제와 빨간·하얀 등대, 어선 2척, 좌우 오름, 현대 제주 해안 맞춤형 노을/비오는 블루아워 스카이박스
- **시네마틱 파도 셰이더(`JejuCinemaSea.shader`), 해안 물보라 파티클 & 원거리 공간음향**:
  - 유기적 FBM 수평 파도결 + 시간대별 동적 스카이 반사 + 해안선·방파제 다중 파도 거품선
  - 해안선(`Coastal_WaveSurf_Mist`) 및 방파제(`Coastal_Breakwater_Spray`) 파도 물보라·해무 파티클 2종(시간대별 자동 색조 연동)
  - 다단 로우패스 공기 흡음으로 합성한 **원거리 파도 사운드(`ambient_ocean_waves_distant.wav`)**를 해안 방향 원거리 3D 공간음향(`spatialBlend 0.88`, 로그 감쇠, `spread 120°`)으로 배치하여, 실내에서는 은은하게 들리고 베란다로 나가면 탁 트인 바닷바람·파도 소리가 자연스럽게 펼쳐짐
- **Rust 스타일 글로벌 시간·비균일 날씨 (`JejuTimeWeatherController`)**:
  - `Networking.GetServerTimeInSeconds()` 기반 30분 = 24시간 글로벌 동기화(낮/노을/밤 수동 전환 및 자동/맑음/비/눈 전환)
  - 커스텀 HLSL `JejuProceduralSky.shader` + 야외 표면 젖음/적설 관성 `JejuOutdoorWeather.shader`
  - **실내 파티클 완전 제거**: `Interior_ParticleKillBox` 트리거로 비·눈·꽃잎·반딧불이가 오직 실외에만 표시되도록 물리 차단
  - 눈 편안함 기본값(`lilToon _LightMaxLimit = 0.88`) + 4단계 포스트프로세스 필터(`OFF / 필름 / 몽환 / 블루아워`)

---

## 폴더 구조
- `Assets/JejuCozyLoft/`: 씬(`JejuCozyLoft.unity`), 6개 모듈 FBX, 2K 텍스처, `lilToon 2.4.1` 및 커스텀 HLSL 셰이더 4종(`JejuProceduralSky`, `JejuOutdoorWeather`, `JejuWindowRain`, `JejuCinemaSea`), 환경음·원거리 파도음·폴리 SFX 12종, 나눔고딕 한글 폰트, UdonSharp 9종, 자동 빌더(`JejuWorldBuilder.cs`)
- `BlenderSource/`: Blender 5.2.2 LTS 소스(`.blend`), 공식 3D 출력물/CC0 원본 모델(`RawModels/`), 전체 절차적/에셋 통합 스크립트(`build_jeju_world.py`)
- `Packages/`: `manifest.json` 및 `vpm-manifest.json` (VCC/VPM 의존성)
- `Tools/`: 무료 에셋 수집(`fetch_cc0_hq_assets.py`), 텍스처/UI 생성(`generate_hw_textures.py`), 환경음·원거리 파도·폴리 오디오 생성(`generate_ambient_audio.py`)

---

## 클론 후 복원 및 빌드 방법

### 1. 저장소 클론 (Git LFS 포함)
```bash
git lfs install
git clone <YOUR_REPO_URL>
```

### 2. VPM 패키지 복원
**VRChat Creator Companion(VCC)**에서 프로젝트를 열면 `Packages/vpm-manifest.json` 기준으로 SDK 및 패키지가 자동 복원됩니다.

### 3. Unity 2022.3.22f1에서 빌드/재생성
- 1단계(임포트·U# 컴파일): `JejuCozyLoft -> Compile And Import Only`
- 2단계(전체 씬 조립·2K GPU 라이트맵 베이크·오클루전): `JejuCozyLoft -> Build Complete World Scene`

### 4. Blender 5.2.2 LTS 모델 재생성
```powershell
& "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --python ".\BlenderSource\build_jeju_world.py"
```

---

## 모델 사양 및 오픈소스·무료 에셋 크레딧
- **총 폴리곤 수**: **365,864 Triangles** (`Architecture` 28,381 / `Furniture_1F` 27,049 / `Furniture_2F_Loft` 12,364 / `VRSetup_Desk` 66,821 / `Jeju_Terrace_Props` 87,434 / `Jeju_Neighborhood_Vista` 143,815)
- **3D Models & Textures (CC0)**: [Poly Haven](https://polyhaven.com/) (`laminate_floor_02`, `brown_planks_09`, `clay_plaster`, `coral_stone_wall`, `poly_wool_herringbone`, `clay_roof_tiles`, `shrub_03`, `fern_02`, `boulder_01`, `exterior_aircon_unit`, `potted_plant_01`, `potted_plant_02`, `wall_clock`, `vintage_electric_kettle`, `chinese_tea_table`, `wooden_bowl_01`, `wooden_lantern_01`, `wooden_bookshelf_worn`, `alarm_clock_01`, `throw_pillows_01`, `book_encyclopedia_set_01`, `ceramic_vase_01`, `cassette_player`)
- **3D Models (CC-BY / LAL)**: [SweetHome3D Open Catalog](https://www.sweethome3d.com/freeModels.jsp) (`islandBath.obj`, `mixer-tap-for-bath-and-shower.obj`, `internal-unity-air-conditioning.obj`, `womanShoesSeparated.obj`)
- **3D Models (MIT / WebXR Input Profiles)**: [immersive-web/webxr-input-profiles](https://github.com/immersive-web/webxr-input-profiles) (`meta-quest-touch-pro` left/right `.glb`)
- **3D-Printed Facial Tracker Hardware (MIT / Open Source)**: [Project-Babble/BabbleHardware](https://github.com/Project-Babble/BabbleHardware) (`Official Hardware/Batch_1-2/Mounts/Quest_3/Quest_3.3MF`, `Case/Case FDM.3MF`)
- **Custom Sculpted in Blender**: 매트 블랙 메시 인체공학 의자, Meta Quest 3 본체 외형 + 케이블타이 보조배터리(메타 공식 Quest 3 HMD 공개 CAD 부재로 정밀 자체 모델링 후 공식 Babble 3D 출력 파츠 결합), Meta 컴팩트 퍽 충전 독, RTX 4090 PC 타워, LG 워시타워, Bambu Lab X1C/AMS, 한국식 이중 현관·3연동 중문·카페형 통유리 창문·복층 벙커 침대·현대 제주 4종 해안 주택·메밀밭·풀밭·현무암 밭담·등대/방파제/어선
- **Shaders & VPM Packages**: `lilToon 2.4.1`, `com.vrchat.worlds 3.10.6`, `net.ureishi.qvpen 3.3.15`, `net.kwxxw.yama-stream 1.5.9`
- **Fonts (SIL OFL 1.1)**: `NanumGothic-Regular.ttf`, `NanumGothic-Bold.ttf` (`Google Fonts`)
- **Audio**: Python 절차 합성 무결점 환경음 5종(`ambient_ocean_waves_distant`, `ambient_rain`, `ambient_night_crickets`, `ambient_jeju_breeze`, `bgm_cozy_lofi`) + 인터랙션 폴리 효과음 7종 (`sfx_door_open/close`, `sfx_sliding_door`, `sfx_shower_loop`, `sfx_bath_fill_loop`, `sfx_washer_loop`, `sfx_washer_chime`)
