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

### 2. 현대 모던 가구 + 원목 조화의 1F 리빙·주방·메이커 작업실 & 실거주 2F 복층
- **모던 인테리어 & 원목 조화 팔레트 (바닥 텍스처 통일감 해소)**:
  - 붙박이장·계단 하부 서랍장·복층 파시아는 **매트 캐시미어 크림(`Mat_CabinetCashmere`)** + 샴페인 브래스 손잡이
  - TV 거실장·PC 데스크·메이커 작업대·페그보드는 **스모크 다크 월넛 비니어(`Mat_WalnutVeneer`)** + **크림 테라조 석재 상판(`Mat_TerrazzoStone`)**
  - 주방 아일랜드는 **매트 세이지 그레이지(`Mat_CabinetSage`)** + **테라조 상판** + Poly Haven CC0 **실사 모던 바 스툴(`bar_chair_round_01`)** (LG 오브제 워시타워와 컬러 조화)
  - 거실 바닥 우븐 카펫 개방 공간, 천장 목재 보·한지 등·복층 원목 책장 등 기존 원목 요소와 현대식 가구(현관 월패드·일괄소등 스위치·오크 코트걸이·미디어 트레이)가 자연스럽게 어우러진 실거주 구성
- **오른손잡이 PC/VR 데스크 & 현실 배선/전기 툴 메이커 작업대**:
  - **오른손잡이 기준 PC 세팅**: 대형 장패드 위 좌측 중앙 75% 알루미늄 키보드 + 우측에 **로지텍 POWERPLAY 무선 충전 패드**(상단 컨트롤 모듈·시안 G LED)를 겹쳐 올리고 그 위에 화이트 **로지텍 G PRO X Superlight** 마우스 배치
  - 매립형 **책상 전선홀 캡(그로밋) 3개** + 밀착 교정된 LG UltraGear V자 모니터 스탠드 + 벽면 **220V 접지 2구 콘센트 3개** + 빨간 개별 스위치 **6구/4구 멀티탭** 및 바닥·상판 관통 없는 실제 전원선 라우팅
  - **커스텀 Meta Quest 3 + 공식 Project Babble 3D 출력물**: `Project-Babble/BabbleHardware` 공식 `Quest_3.3MF` 어댑터 & `Case FDM.3MF` 장착 + 후면 보조배터리 케이블타이 2개 결속
  - **벽걸이 Touch Pro 컨트롤러 & LG 그램 16 작업대**: 스모크 월넛 페그보드에 Touch Pro 컨트롤러를 툴처럼 벽걸이 거치(충전 LED·배선 정리), 작업대 좌측에 펄화이트 **LG 그램 16 노트북**(16:10 슬라이서/SlimeVR 펌웨어 UI) + **57° 로지텍 MX Vertical 인체공학 마우스** + 노트북·작업대 사이로 배치된 **SlimeVR 트래커 3구 독**
  - 전기 작업 툴 풀세트(벤치탑 DC 가변 전원공급기·디지털 인두기·평면 멀티미터·와이어 스트리퍼·니퍼·파란 납흡입기·디지털 캘리퍼스·열수축 튜브 통·절연 테이프 3롤·Bambu Lab X1C/AMS·쿠팡/아마존 미개봉 택배 박스 4개)
- **실거주 현대식 2F 복층**:
  - `1.03m` 강화유리+스틸 슈+오크 캡 안전 난간, 화이트 라이저+오크 논슬립+간접 스텝 LED+스틸 스트링거 계단 및 동측 벽부 손잡이, 커튼박스 매립 레일, 복층 하부 코브 간접등/다운라이트 트림/화재감지기
  - **템바보드 오크 헤드보드**, 퀼팅 이불+드레이프 니트 스로우+베개 3종, **플로팅 협탁**(무선 충전기·스마트폰·물병/컵·티슈·벽등·침대 콘센트/디머), 빨래바구니·실내화, `1.2m × 0.7m` 투명 픽처 창문

### 3. 확장 스파형 욕실 (`JejuBathFixtureController`)
- 여닫이 욕실 문(`Bath_Door_Pivot`) + **비개폐 고정식 상단 픽스창**(`Bath_Clerestory_*`, 자연 채광 & 프라이버시 유지)
- **1.70m 성인용 독립식 욕조**: 클릭 시 수전 물줄기 + 수면 상승(`Bath_Water_Surface`) + 온수 김 파티클 + 물 채우는 효과음
- **피아노 건반 해바라기 레인 샤워기**: 클릭 시 레인 샤워 물줄기·안개 파티클 + 샤워 루프 효과음

### 4. 실사 포토그래메트리 제주 해안 디오라마 · 24시간 동적 갈치잡이 어선 · 원거리 파도 음향
- **카페형 3패널 통유리 슬라이딩 창문 & 매립 커튼박스 주름 커튼 (`JejuDoorController`)** + 각도형 **베란다 풍경 거울 (`TerraceMirror_*`, 기본 `OFF`)**
- **실사 포토그래메트리 자연물 + 현대 제주 해안 로드뷰 & 오션뷰**:
  - Poly Haven CC0 실사 포토그래메트리 4종(`grass_medium_01` 풀밭, `flower_heliophila` 야생화, `coast_rocks_01` 해안 현무암 바위, `pine_tree_01` 해안 소나무) GPU 인스턴싱 배치
  - 4가지 현대 제주 주택 10채(화이트 모던 빌라/카페+태양광/퍼걸러, 2층 유리 발코니 펜션+옥상 물탱크, 제주 돌집+전통 초가집+3구 홈 정주석 **정낭 대문**+장독대, 컬러 지붕 농가+스틸 리브 감귤 비닐하우스)를 좌·우 해안 언덕에 배치해 **베란다 정면 오션뷰 완전 개방**
  - 도로 주차 **화이트 EV SUV** + 감귤 콘티 10박스 실은 **파란 1톤 포터/봉고 트럭**, 도로 반사경, 올레길 이정표·리본, 정밀 조각 **돌하르방 1쌍**, 현무암 버스 정류장, 해녀 불턱·테왁, 주상절리, 감귤밭, L자형 포구·선착장·**해안 테트라포드 56개**·등대 난간/사다리/멀리언
- **24시간 동적 제주 갈치잡이 어선 (`Jeju_NightFleet_0..7` + `JejuBoatReflect.shader`)**:
  - 해질녘(`15:30~18:30`) 근해에서 먼 수평선(`148~202m`)으로 출항 → 밤(`18:30~04:45`)에는 선체가 밤바다에 녹아들고 **별빛 집어등 + 수면 수직 반짝임만 반짝이는 구조** → 아침/낮(`04:45~09:10`) 집어등을 끄고 바다 너머로 이동하며 서서히 사라짐(낮에는 탁 트인 깨끗한 바다)
- **고도화 PBR 날씨/파도 셰이더 & 원거리 파도 공간음향**:
  - `JejuOutdoorWeather.shader`: 눈 표면 마이크로 릴리프·푸른 음영·얼음 결정 반짝임, 젖은 표면 알베도 흡수·물웅덩이 동적 하늘 반사·3겹 빗방울 파문
  - `JejuCinemaSea.shader` + 해안 물보라 파티클 2종(`Coastal_WaveSurf_Mist`, `Coastal_Breakwater_Spray`) + 원거리 공기 흡음 파도 사운드(`ambient_ocean_waves_distant.wav`, `spatialBlend 0.88`, 로그 감쇠)
  - `Interior_ParticleKillBox` 실내 파티클 물리 차단 + `lilToon _LightMaxLimit = 0.88` + 4단계 포스트프로세스 필터(`OFF / 필름 / 몽환 / 블루아워`)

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
- **총 폴리곤 수**: **551,444 Triangles** (`Architecture` 30,105 / `Furniture_1F` 31,961 / `Furniture_2F_Loft` 18,636 / `VRSetup_Desk` 81,517 / `Jeju_Terrace_Props` 87,434 / `Jeju_Neighborhood_Vista` 301,791 — 실사 포토그래메트리 자연물·모던 바 스툴 GPU 인스턴싱 포함)
- **3D Models & Textures (CC0)**: [Poly Haven](https://polyhaven.com/) (`laminate_floor_02`, `brown_planks_09`, `clay_plaster`, `coral_stone_wall`, `poly_wool_herringbone`, `clay_roof_tiles`, `shrub_03`, `fern_02`, `boulder_01`, `grass_medium_01`, `flower_heliophila`, `coast_rocks_01`, `pine_tree_01`, `bar_chair_round_01`, `exterior_aircon_unit`, `potted_plant_01`, `potted_plant_02`, `wall_clock`, `vintage_electric_kettle`, `chinese_tea_table`, `wooden_bowl_01`, `wooden_lantern_01`, `wooden_bookshelf_worn`, `alarm_clock_01`, `throw_pillows_01`, `book_encyclopedia_set_01`, `ceramic_vase_01`, `cassette_player`)
- **3D Models (CC-BY / LAL)**: [SweetHome3D Open Catalog](https://www.sweethome3d.com/freeModels.jsp) (`islandBath.obj`, `mixer-tap-for-bath-and-shower.obj`, `internal-unity-air-conditioning.obj`, `womanShoesSeparated.obj`)
- **3D Models (MIT / WebXR Input Profiles)**: [immersive-web/webxr-input-profiles](https://github.com/immersive-web/webxr-input-profiles) (`meta-quest-touch-pro` left/right `.glb`)
- **3D-Printed Facial Tracker Hardware (MIT / Open Source)**: [Project-Babble/BabbleHardware](https://github.com/Project-Babble/BabbleHardware) (`Official Hardware/Batch_1-2/Mounts/Quest_3/Quest_3.3MF`, `Case/Case FDM.3MF`)
- **Custom Sculpted in Blender**: 매트 블랙 메시 인체공학 의자, Meta Quest 3 본체 + 케이블타이 보조배터리 + 공식 Babble 3D 출력 파츠, 벽걸이 Touch Pro 툴 거치대, 펄화이트 LG 그램 16 + 57° 로지텍 MX Vertical 마우스, 오른손잡이 75% 키보드 + 로지텍 POWERPLAY 무선충전 패드 + 화이트 G PRO X Superlight, 전선홀 캡/220V 콘센트/개별 스위치 멀티탭/전기 툴, RTX 4090 PC 타워, LG 워시타워, Bambu Lab X1C/AMS, 모던 캐시미어/월넛/세이지/테라조 가구·강화유리 복층·템바보드 침실·제주 4종 해안 주택·돌하르방·정낭·테트라포드·주차 차량(EV SUV & 1톤 감귤 트럭)·24시간 동적 갈치잡이 어선
- **Shaders & VPM Packages**: `lilToon 2.4.1`, `JejuProceduralSky`, `JejuOutdoorWeather`, `JejuWindowRain`, `JejuCinemaSea`, `JejuBoatReflect`, `com.vrchat.worlds 3.10.6`, `net.ureishi.qvpen 3.3.15`, `net.kwxxw.yama-stream 1.5.9`
- **Fonts (SIL OFL 1.1)**: `NanumGothic-Regular.ttf`, `NanumGothic-Bold.ttf` (`Google Fonts`)
- **Audio**: Python 절차 합성 무결점 환경음 5종(`ambient_ocean_waves_distant`, `ambient_rain`, `ambient_night_crickets`, `ambient_jeju_breeze`, `bgm_cozy_lofi`) + 인터랙션 폴리 효과음 7종 (`sfx_door_open/close`, `sfx_sliding_door`, `sfx_shower_loop`, `sfx_bath_fill_loop`, `sfx_washer_loop`, `sfx_washer_chime`)
