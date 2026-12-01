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
