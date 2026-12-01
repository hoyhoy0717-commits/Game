# 마법소녀 랜덤디펜스

Unity 6 · Android/iOS 세로 화면 · 오토배틀러 상점형 타워디펜스 (웨이브 100 클리어)

기획/구현 계획: [`docs/PLAN.md`](docs/PLAN.md)

## 실행 방법 (프로토타입)

1. Unity Hub → **Add project from disk** → 이 저장소 폴더 선택 (Unity 6 LTS)
   - 처음 열 때 Unity가 `ProjectSettings/`, `Packages/`를 자동 생성합니다. 생성된 파일은 커밋하세요.
2. 메뉴 **Tools > MagicalGirl > Import All**
   - `characters.csv`, `synergies.csv` → 데이터 에셋 생성
   - 웨이브 테이블(1–100), 상점 설정, `Resources/GameDatabase` 생성
3. Game 뷰 해상도를 **1080×1920 (세로)** 로 설정
4. 아무 씬에서나 **Play** → 게임이 자동 시작

## 조작

- 하단 상점에서 캐릭터 구매 → 대기석
- 유닛 탭(선택) → 필드 칸 또는 대기석 칸 탭(이동/교환), 같은 유닛 다시 탭 = 선택 해제
- 선택 중 **판매** 버튼
- 같은 캐릭터·같은 성급 3명이 모이면 자동 합성 (1★→2★→3★)
- 우측 상단 **x1/x2** 배속

## 데이터 수정

`Assets/_Project/Data/*.csv` 수정 후 **Import All** 다시 실행. 상점·경제 수치는 `Data/ShopConfig.asset` 인스펙터에서 조정.

## 휴대폰에서 실행 (Android)

준비 (처음 한 번):
- Unity Hub → Installs → Unity 6 옆 ⚙ → **Add modules** → **Android Build Support** (OpenJDK, Android SDK & NDK 포함) 체크 후 설치

방법 A — USB로 바로 설치:
1. 폰: 설정 → 휴대전화 정보 → 빌드번호 7번 탭 → 개발자 옵션 → **USB 디버깅** 켜기
2. 폰을 USB로 PC에 연결, "USB 디버깅 허용" 승인
3. Unity 메뉴 **Tools > MagicalGirl > Build And Run on Android**

방법 B — APK 파일로 설치:
1. Unity 메뉴 **Tools > MagicalGirl > Build Android APK** → `Builds/Android/MagicalGirlDefense.apk` 생성
2. APK를 폰으로 옮겨서(카카오톡 나에게 보내기, 구글 드라이브, USB 등) 실행 → "출처를 알 수 없는 앱" 허용 후 설치

첫 빌드는 IL2CPP 컴파일 때문에 10~20분 걸릴 수 있습니다.

iOS는 Mac + Xcode + Apple 개발자 계정이 필요합니다.
