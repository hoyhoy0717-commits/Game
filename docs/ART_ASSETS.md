# 이미지 에셋 목록

파일을 아래 폴더에 **정해진 이름**으로 넣고 `Tools > MagicalGirl > Import All` 을 실행하면 자동으로 게임에 연결됩니다.
(`Assets/_Project/Art/` 아래 이미지는 자동으로 Sprite로 임포트됨)

형식: **PNG**, 캐릭터 SD·아이콘·적은 **투명 배경**.

## 우선순위

| 순위 | 항목 | 수량 | 없으면 |
|---|---|---|---|
| 1 | 캐릭터 SD (필드) | 47 | 계열 색 원 |
| 1 | 캐릭터 카드 일러스트 (상점/정보창) | 47 | 이름 텍스트 |
| 2 | 필드 배경 | 1~4 | 단색 |
| 2 | 잡몹 | 3 | 회색 원 |
| 3 | 보스 | 10 | 보라색 원 |
| 3 | 시너지 아이콘 | 15 + 인연 공용 1 | 텍스트만 |
| 4 | UI (코인, 별, 로고, 앱 아이콘) | 4 | 텍스트/기본 |
| 4 | 폰트 | 1 | 기본 폰트 |

## 1. 캐릭터 — `Art/Characters/`

| 종류 | 파일명 | 크기 | 설명 |
|---|---|---|---|
| 카드 | `{id}_card.png` | 600×800 (3:4) | 상반신~전신 일러스트. 배경 있어도 됨. 상점 카드·유닛 정보창·대기석 |
| SD | `{id}_sd.png` | 256×256 정사각, 투명 | 2~3등신 전신, 캐릭터가 이미지 중앙. 필드 유닛 (크기는 코드가 칸에 맞춰 자동 조절) |
| 모션 시트 (선택) | `{id}_sheet.png` | 1024×768 (256 칸 4열×3줄), 투명 | 있으면 SD 대신 사용. 1줄 대기 / 2줄 공격 / 3줄 스킬. 아래 "모션 시트" 참고 |

### 모션 시트

- 흰 배경 4열×3줄 원본을 그대로 넣지 말고 변환 도구로 정리:
  ```
  python3 Tools/normalize_sheets.py 원본.png hoshino_yui
  ```
  → 흰 배경 제거, 캐릭터 키를 모두 같게, 발끝을 칸 아래쪽 같은 위치에 고정, `Art/Characters/{id}_sheet.png` 저장
- 원본 규칙: 칸이 정사각형인 4×3 격자, 1줄 대기(숨쉬기) / 2줄 공격(준비→발사→잔상→복귀) / 3줄 스킬(모으기→시전→폭발→여운)
- 원본은 **왼쪽을 보고 공격**하게 그리기 (적이 오른쪽이면 게임이 좌우 반전)
- 시트가 없으면 SD 한 장 + 코드 모션(숨쉬기, 찌르기, 스킬 점프)으로 대체
- 카드 일러스트가 없으면 SD → 시트 첫 프레임 얼굴을 대기석·상점·정보창에 사용

### SD 한 장 정리

- 흰 배경 전신 한 장 → `python3 Tools/normalize_sd.py 원본.png 캐릭터id` → `{id}_sd.png` (256×256, 모션 시트와 같은 키·발끝 기준)

**모션 시트 완료 (19명)**: 유이, 아오이, 히요리, 아야, 호무라, 시온, 리에, 아카네, 사쿠야, 린카, 유키, 에리, 아자미, 하루카, 테마리, 쇼코, 세이카, 카에데, 린도
**SD 완료 (28명)**: 히비키, 카야, 마코토, 리사, 루리, 카오루, 히나타, 토우카, 슌, 마요이, 에나, 하루, 유메, 리코, 클로에, 미즈호, 시호, 유우, 아메, 유라, 리츠, 마츠리, 미라이, 시오네, 루시, 아야노, 세이라, 아리사 → **47명 전원 완료**
**세이라 공명 모습 (11종)**: `ayase_seira_{pink|blue|red|green|star|boundary|jasper|yellow|black|gray|purple}_sd.png` (화이트 공명은 gray 그림 공유)

| # | 이름 | 마법소녀명 | 등급 | 카드 | SD |
|---|---|---|---|---|---|
| 1 | 호시노 유이 | Innocent Heart | Common | `hoshino_yui_card.png` | `hoshino_yui_sd.png` |
| 2 | 이치노세 아오이 | Splash Sapphire | Uncommon | `ichinose_aoi_card.png` | `ichinose_aoi_sd.png` |
| 3 | 이시카와 히요리 | Radiant Lightning | Uncommon | `ishikawa_hiyori_card.png` | `ishikawa_hiyori_sd.png` |
| 4 | 후지노 아야 | Luminant Lapis | Uncommon | `fujino_aya_card.png` | `fujino_aya_sd.png` |
| 5 | 타케미 호무라 | Blazing Scarlet | Epic | `takemi_homura_card.png` | `takemi_homura_sd.png` |
| 6 | 후지사키 리에 | Alchemic Platinum | Rare | `fujisaki_rie_card.png` | `fujisaki_rie_sd.png` |
| 7 | 요시무라 시온 | Spiral Fluorite | Rare | `yoshimura_shion_card.png` | `yoshimura_shion_sd.png` |
| 8 | 쿠로세 아카네 | Masquerade Amethyst | Rare | `kurose_akane_card.png` | `kurose_akane_sd.png` |
| 9 | 아다치 유키 | Electric Amber | Common | `adachi_yuki_card.png` | `adachi_yuki_sd.png` |
| 10 | 이치노미야 에리 | Shining Emerald | Rare | `ichinomiya_eri_card.png` | `ichinomiya_eri_sd.png` |
| 11 | 모리모토 린카 | Vanquish Topaz | Rare | `morimoto_rinka_card.png` | `morimoto_rinka_sd.png` |
| 12 | 나루세 사쿠야 | Flowering Alexandrite | Uncommon | `naruse_sakuya_card.png` | `naruse_sakuya_sd.png` |
| 13 | 마에하라 하루카 | Astral Starlight | Uncommon | `maehara_haruka_card.png` | `maehara_haruka_sd.png` |
| 14 | 코니시 아자미 | Chasing Comet | Uncommon | `konishi_azami_card.png` | `konishi_azami_sd.png` |
| 15 | 쿠로바 히비키 | Corrupted Lapis | Rare | `kuroba_hibiki_card.png` | `kuroba_hibiki_sd.png` |
| 16 | 타카마키 카에데 | Tearing Electrum | Uncommon | `takamaki_kaede_card.png` | `takamaki_kaede_sd.png` |
| 17 | 엔도 테마리 | Infernal Ruby | Rare | `endo_temari_card.png` | `endo_temari_sd.png` |
| 18 | 요시무라 쇼코 | Tainted Fluorite | Uncommon | `yoshimura_shoko_card.png` | `yoshimura_shoko_sd.png` |
| 19 | 쿠로사카 카야 | Darkness Sapphire | Epic | `kurosaka_kaya_card.png` | `kurosaka_kaya_sd.png` |
| 20 | 아카기 리사 | Darkness Garnet | Epic | `akagi_risa_card.png` | `akagi_risa_sd.png` |
| 21 | 시라카와 루리 | Abyssal Diamond | Epic | `shirakawa_ruri_card.png` | `shirakawa_ruri_sd.png` |
| 22 | 우에무라 린도 | Slaughtering Sparkle | Epic | `uemura_rindo_card.png` | `uemura_rindo_sd.png` |
| 23 | 요자키 마코토 | Fanatic Aquamarine | Common | `yozaki_makoto_card.png` | `yozaki_makoto_sd.png` |
| 24 | 토야마 카오루 | Fractured Midnight | Legend | `toyama_kaoru_card.png` | `toyama_kaoru_sd.png` |
| 25 | 코토부키 히나타 | Putrid Spirit | Uncommon | `kotobuki_hinata_card.png` | `kotobuki_hinata_sd.png` |
| 26 | 스오우 세이카 | Onslaught Heliodor | Epic | `suou_seika_card.png` | `suou_seika_sd.png` |
| 27 | 타카츠키 토우카 | Vanishing Phantom | Epic | `takatsuki_touka_card.png` | `takatsuki_touka_sd.png` |
| 28 | 쿠죠 미즈호 | Eclipse Violet | Rare | `kujo_mizuho_card.png` | `kujo_mizuho_sd.png` |
| 29 | 타치바나 시호 | Corrupted Heart | Legend | `tachibana_shiho_card.png` | `tachibana_shiho_sd.png` |
| 30 | 유우 | Fatal Black | Legend | `yuugure_yuu_card.png` | `yuugure_yuu_sd.png` |
| 31 | 오토와 클로에 | Defiant Quartz | Legend | `otowa_chloe_card.png` | `otowa_chloe_sd.png` |
| 32 | 아마미야 리코 | Lamented Morganite | Uncommon | `amamiya_riko_card.png` | `amamiya_riko_sd.png` |
| 33 | 니시미야 유메 | Ravenous Turquoise | Common | `nishimiya_yume_card.png` | `nishimiya_yume_sd.png` |
| 34 | 아사히나 하루 | Savage Blade | Rare | `asahina_haru_card.png` | `asahina_haru_sd.png` |
| 35 | 카가미야 에나 | Smoldering Pyrostilpnite | Rare | `kagamiya_ena_card.png` | `kagamiya_ena_sd.png` |
| 36 | 미카게 마츠리 | Clashing Tanzanite | Common | `mikage_matsuri_card.png` | `mikage_matsuri_sd.png` |
| 37 | 츠키우라 아메 | Scattering Indigo | Uncommon | `tsukiura_ame_card.png` | `tsukiura_ame_sd.png` |
| 38 | 카나모리 리츠 | Tempering Hematite | Common | `kanamori_ritsu_card.png` | `kanamori_ritsu_sd.png` |
| 39 | 츠키시로 루시 | Unknown Moonstone | Legend | `tsukishiro_luci_card.png` | `tsukishiro_luci_sd.png` |
| 40 | 모리노 슌 | Strangling Jasper | Uncommon | `morino_shun_card.png` | `morino_shun_sd.png` |
| 41 | 쿠모 아야노 | Miracle Rainbow | Legend | `kumo_ayano_card.png` | `kumo_ayano_sd.png` |
| 42 | 호시미 미라이 | Unyielding Bloodstone | Epic | `hoshimi_mirai_card.png` | `hoshimi_mirai_sd.png` |
| 43 | 아야세 세이라 | Spectral Opal | Common | `ayase_seira_card.png` | `ayase_seira_sd.png` |
| 44 | 하테루마 시오네 | Nereid Larimar | Common | `hateruma_shione_card.png` | `hateruma_shione_sd.png` |
| 45 | 하자마 마요이 | Invading Iolite | Common | `hazama_mayoi_card.png` | `hazama_mayoi_sd.png` |
| 46 | 나츠유키 유라 | Cleansing Azurite | Common | `natsuyuki_yura_card.png` | `natsuyuki_yura_sd.png` |
| 47 | 후유츠키 아리사 | Dinashi Peridot | Common | `fuyutsuki_arisa_card.png` | `fuyutsuki_arisa_sd.png` |

선택(나중에): 공격 모션 SD `{id}_sd_attack.png`, 3★ 전용 SD `{id}_sd3.png`

## 2. 적 — `Art/Enemies/` (투명, 256×256)

| 파일명 | 대상 |
|---|---|
| `darkshroud_1.png` ~ `darkshroud_3.png` | 잡몹 다크슈라우드 3종 (웨이브 구간별) |
| `kaijin.png` | 10웨이브 괴인 |
| `pathos.png` | 20웨이브 파토스 |
| `masked_girls.png` | 30웨이브 마스크드 걸즈 |
| `nemesis.png` | 40웨이브 네메시스 |
| `darkshroud_titan.png` | 50웨이브 다크슈라우드 타이탄 |
| `aporia.png` | 60웨이브 아포리아 |
| `masked_girls_elite.png` | 70웨이브 마스크드 걸즈 정예 |
| `thanatos.png` | 80웨이브 타나토스 |
| `darkshroud_legion.png` | 90웨이브 다크슈라우드 군단 |
| `tragoedia.png` | 100웨이브 마왕 트라고에디아 |

보스 배너 얼굴 `{bossId}_portrait.png` (256×256)

## 3. 배경 — `Art/Backgrounds/`

| 파일명 | 장소 |
|---|---|
| `city.png` | 도심 번화가 (기본) |
| `school.png` | 카스미가오카 고교 |
| `park.png` | 공원 / 옥상 |
| `barrier.png` | 마왕 결계 (보스전) |

크기: 1024×1024 이상 정사각형 권장 (필드 패널이 거의 정사각형이라 가운데 기준으로 잘림). 격자가 위에 올라가므로 너무 복잡하지 않게.

## 4. 시너지 아이콘 — `Art/Synergies/` (투명, 128×128)

| 시너지 | 파일명 |
|---|---|
| 빛(핑크) | `lin_pink.png` |
| 물·얼음(블루) | `lin_blue.png` |
| 불(레드) | `lin_red.png` |
| 번개(옐로) | `lin_yellow.png` |
| 치유·바람(그린) | `lin_green.png` |
| 규칙(화이트) | `lin_white.png` |
| 저주(퍼플) | `lin_purple.png` |
| 경계(인디고) | `lin_boundary.png` |
| 별 | `lin_star.png` |
| 흑(소멸) | `lin_black.png` |
| 마법소녀 | `tag_magicalgirl.png` |
| 다크 컨소트 | `tag_darkconsort.png` |
| 2학년 A반 | `tag_class2a.png` |
| 1세대 | `tag_firstgen.png` |
| 신참 | `tag_rookie.png` |
| 인연 20종 공용 | `bond.png` (개별 아이콘 원하면 `bond_xxx.png`) |

## 5. UI — `Art/UI/`

| 파일명 | 크기 | 용도 |
|---|---|---|
| `coin.png` | 64×64 | 코인 |
| `reroll.png` | 64×64 | 리롤 주사위 |
| `role_singledps.png` `role_aoedps.png` `role_debuffer.png` `role_buffer.png` | 64×64 | 상점 카드 역할 배지 (선택) |
| `star.png` | 64×64 | 성급 별 |
| `logo.png` | 1024×512 | 타이틀 로고 |
| `app_icon.png` | 1024×1024 | 앱 아이콘 (투명 X) |

패널·버튼·카드 테두리는 코드로 파스텔 핑크 스타일을 그리므로 이미지 불필요.

## 6. 폰트 — `Art/Fonts/`

한글 지원 `.ttf`/`.otf` 1개 (상업적 무료 폰트 권장, 라이선스 확인). 예: Pretendard, 카페24 계열 등.

## 7. 공격 이펙트 — `Art/FX/` (선택, 투명 256×256, **흰색**으로)

코드가 계열색으로 물들여 모든 캐릭터가 공용으로 씀. 없으면 코드 도형으로 대체 (지금도 동작).

| 파일 | 용도 |
|---|---|
| `fx_glow.png` | 부드러운 빛 덩어리 — 투사체, 폭발 섬광 |
| `fx_spark.png` | 네 갈래 반짝임 — 타격 |
| `fx_ring.png` | 얇은 고리 — 폭발·둔화 파동 |
| `fx_circle.png` | 마법진 — 스킬 시전 발밑, 장판 |
| `fx_beam.png` | 가로로 긴 빛줄기 — 관통·연쇄 |

## 주의

- 스토어 출시 시 연령 등급 심의 대상: 노출이 심한 일러스트는 등급이 올라가거나 반려될 수 있음
- AI 생성/외부 이미지는 사용 권한 확인
