# JejuCozyLoft — 제주 감성 복층 원룸 VRChat 월드

아늑한 한국식 생활감 복층 원룸과 한·일 퓨전 우드 인테리어, 실제 VRChat 유저의 데스크/트래커 셋업, 그리고 제주 현무암 돌담 툇마루 테라스와 마을·오름 풍경이 어우러진 **PC + Quest 크로스플랫폼** VRChat 월드 프로젝트입니다.

## 주요 특징
- **4가지 시간대 & 날씨 모드 (실시간 KST 연동 + 수동 전환)**
  - `맑은 오후` / `해 질 녘 노을` / `별빛 맑은 밤` / `비 오는 밤`
  - 한국 표준시(KST) 기준 자동 전환 및 스폰 패널을 통한 수동 선택 지원
- **스폰 구역 눈편안함 & PC 최고사양 패널**
  - 기본 설정은 눈의 피로를 줄인 따뜻한 VR 환경(`HighSpec = OFF`)
  - 밝기 디머, `PC 최고사양·포토모드` (Post-Processing, 실시간 그림자, 빛 먼지 파티클), 실내등 스위치, 환경음 믹서, 착석 토글, 소품 리스폰
- **VRChat 인터랙션**
  - 전신 거울 (`OFF / LQ / HQ / 투명` 전환)
  - 1층 빔프로젝터 비디오 플레이어
  - `QvPen` 필기 펜
  - 좌식 방석·벤치·PC 의자·복층 다락 침대(`VRCStation`) 및 찻잔/감귤/랜턴 픽업(`VRCPickup`)
- **Git / GitHub 버전 관리 친화 구조**
  - `Packages/` 내 대용량 SDK 파일은 Git에서 제외하고 `Packages/vpm-manifest.json`으로 관리
  - `.fbx`, `.blend`, 텍스처, `.wav`, `.ttf` 등 바이너리 에셋은 **Git LFS**로 추적

---

## 폴더 구조
- `Assets/JejuCozyLoft/`: 월드 씬, 모델(`.fbx`), 1K 텍스처, Quest 호환 머티리얼, 커스텀 셰이더, 환경음, 한글 폰트, UdonSharp 스크립트, 에디터 자동 빌더
- `BlenderSource/`: Blender 5.2.2 LTS 원본(`.blend`) 및 절차적/모듈형 빌드 스크립트(`build_jeju_world.py`)
- `Packages/`: `manifest.json` 및 `vpm-manifest.json` (VCC/VPM 의존성)
- `Tools/`: 무료 에셋 수집, 오디오 생성, 포터블 `vrc-get` 유틸리티 스크립트

---

## 클론 후 복원 및 실행 방법

### 1. 저장소 클론 (Git LFS 포함)
```bash
git lfs install
git clone <YOUR_REPO_URL>
```

### 2. VPM 패키지 복원
**VRChat Creator Companion(VCC)**에서 프로젝트를 열면 `vpm-manifest.json`을 기준으로 패키지가 자동 복원됩니다.
또는 포터블 `vrc-get`을 `Tools/vrc-get.exe`에 두고 아래 명령으로 복원할 수 있습니다:
```powershell
.\Tools\vrc-get.exe resolve -p .
```

### 3. Unity에서 열기 및 테스트
- 권장 Unity 버전: **Unity 2022.3.22f1**
- 상단 메뉴 **`JejuCozyLoft -> Build Complete World Scene`** 실행 시 씬 재조립·라이트맵 베이크·오클루전 계산을 자동 실행할 수 있습니다.
- **Quest(Android) 업로드 시**: Unity Hub → Installs → `2022.3.22f1` → Add Modules에서 **Android Build Support**를 추가한 뒤 VRChat SDK Control Panel에서 Android 타겟 전환 후 빌드하세요.

### 4. Blender 3D 모델 수정/재생성
```powershell
& "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --python ".\BlenderSource\build_jeju_world.py"
```

---

## 오픈소스 & 무료 에셋 크레딧 & 사양 요약
- **모델링 총 폴리곤**: **12,662 Triangles** (`Architecture` 1,408 / `Furniture_1F` 1,328 / `Furniture_2F_Loft` 660 / `VRSetup_Desk` 1,320 / `Jeju_Terrace_Props` 5,224 / `Jeju_Neighborhood_Vista` 2,722 — Quest 크로스플랫폼 권장 한도 대비 매우 쾌적)
- **Textures (CC0)**: [Poly Haven](https://polyhaven.com/) (`laminate_floor_02`, `brown_planks_09`, `clay_plaster`, `coral_stone_wall`, `poly_wool_herringbone`, `clay_roof_tiles`)
- **Fonts (SIL OFL 1.1)**: `NanumGothic-Regular.ttf`, `NanumGothic-Bold.ttf` (`Google Fonts`)
- **VPM Packages**: `com.vrchat.worlds` (`3.10.6`), `com.vrchat.base` (`3.10.6`), `com.vrchat.clientsim` (`1.2.7`), `net.ureishi.qvpen` (`3.3.15`), `dev.architech.protv` (`3.0.0-beta.31`)
- **Ambient Audio**: Python 표준 라이브러리 합성 무료 무결점 루프 4종 (`ambient_rain.wav`, `ambient_night_crickets.wav`, `ambient_jeju_breeze.wav`, `bgm_cozy_lofi.wav`, 총 4.54 MB)
