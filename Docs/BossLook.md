# 보스 외형 점검: "AI 티"

사람 요청(2026-12-30): "다른 보스들도 전반적으로 한번 점검해서 ai 티가 많이 나는 보스의 경우 붉은 용처럼 후처리 작업해줘. 특히 히드라의 경우 대형 보스이기도 하고 ai 티가 많이 나서 히드라는 작업 대상에 무조건 포함해".

"AI 티"는 코드로 만든 듯한, 도형을 오려 붙인 듯한 느낌이다. 모두 시험판이고 가지 `look/bosses`에만 있다. 사람이 고르기 전에는 main에 그림 코드를 넣지 않는다.

## 1. 본 방법

보스 시트(`bosses.csv`) 22종과 던전 보스(`dungeons.csv`) 8종을 전부 그려 열어 봤다. 다섯 방향의 선 자세와 예비 동작·타격·포효를 봤고, 던전 보스는 옆·뒤 두 면의 선 자세만 봤다. 처음 훑을 때는 모든 모션을 보지 않았다. 모든 모션은 작업하는 보스에서만 확인한다.

- 지하실(`cellar`)은 정해진 보스 없이 정예 몬스터가 나와서 뺐다. 균열(`rift_stages.csv`)은 따로 쓰는 보스가 없다. '월드 보스'라는 별도 시트는 없다
- `CreatureArt.Boss`가 주는 그림을 믿으면 안 된다. 왕관의 망령은 옛 대역 그림(세모난 유령)이 나오고, 포식자·역병 군단장·옛 마왕은 반으로 줄인 그림이 나온다. 아래 판정은 게임 화면이 실제로 부르는 함수로 다시 그려 한 것이다

## 2. 판정

"코드"는 뼈대·도형을 코드로 계산해 칠한 그림, "그림"은 그림 원본을 도트로 옮겨 코드로 부위만 움직이는 그림이다. 코드 쪽이 AI 티가 심하다.

| 보스 | 정도 | 그리는 방식 | 원인 |
|---|---|---|---|
| 검은 히드라 `black_hydra` | **심함** | 코드, `BlackHydraArt*.cs`(`BoneCanvas`) | 매끈한 원통 목·다리, 마디 경계가 그대로 보임, 오려 붙인 네모난 노란 눈, 거의 평평한 검정, 네모 무늬, 크기가 같은 가시, 자로 그은 배 띠 |
| 문 너머의 포식자 `void_devourer` | **심함** | 코드, `VoidDevourerArt.cs` | 위에서 보면 타원 하나, 등은 두 색의 평평한 띠, 지느러미·꼬리는 칼날 모양을 붙인 듯하고 이음매가 없음, 목의 비늘이 자로 찍은 점 |
| 검은 날개의 사도 `fallen_apostle` | **심함** | 코드, `FallenApostleArt.Body.cs` | 흰 옷이 볼링 핀 같은 원통(뒤에서 특히), 소매가 공, 천의 주름이 없음. 펼친 날개는 괜찮고 접은 날개는 같은 줄이 반복됨 |
| 서리 매머드 `frost_mammoth` | **심함** | 코드, `CreatureArt.IceSand.cs` | 같은 간격의 세로줄 털, 네모난 다리, 단색 면. 뒤에서 봐도 옆모습 |
| 이끼등 거북 `moss_turtle` | **심함** | 코드, `CreatureArt.CrystalLake.cs` | 벽돌 격자 등딱지, 네모난 다리, 단색 면. 뒤에서 봐도 옆모습 |
| 붉은 별의 용 `red_dragon` | 심함 | 코드, `RedDragonArt*.cs` | 다른 세션이 맡아 새 외형이 main에 들어감(2026-12-31) |
| 어미 슬라임 `slime_mother` | 보통 | 코드, `CreatureArt.Biomes.cs` `Blob` | 반원 하나에 네모난 그늘. 다른 슬라임 전부와 같은 그림체라 혼자 바꾸면 어긋남 |
| 실 잣는 어미 `silk_mother` | 보통 | 그림(몸) + 코드(다리), `SpiderArt.cs` | 배가 매끈한 공, 다리가 같은 굵기의 막대 |
| 동굴 수호자 `cave_warden` | 보통 | 그림, `WardenArt.cs` | 선 자세는 좋음. 팔을 들거나 휘두를 때 팔 조각의 끝이 반듯하게 잘려 보임 |
| 왕관의 망령 `crown_wraith` | 보통 | 그림, `CrownWraithArt.cs` | 선 자세는 좋음. 팔이 떠난 자리를 메운 망토에 규칙적인 빗금이 보임 |
| 잿불 대장장이 `forge_keeper` | 보통 | 그림, `MonsterPictureArt` | 뒷모습 아래쪽이 검은 덩어리로 뭉침 |
| 공허의 문지기 `gate_warden` | 보통 | 그림, `MonsterPictureArt.GateWarden.cs` | 앞은 좋음. 뒷모습이 평평한 판 |
| 역병 군단장 `plague_marshal` | 적음 | 코드, `PlagueMarshalArt.Body.cs` | 갑옷 덩이가 조금 뭉침 |
| 용사 카일 `hero_kyle` | 적음 | 코드(머리만 그림), `HeroKyleArt.Body.cs` | 머리가 조금 둥근 덩어리 |
| 옛 마왕 `old_demon_king` | 적음 | 코드, `OldDemonKingArt.Body.cs` | - |
| 왕국 거신 `royal_colossus` | 적음 | 그림 + 코드, `ColossusArt*.cs` | 시계 바늘 팔만 조금 도형 느낌 |
| 개미귀신 `antlion` | 적음 | 그림, `AntlionArt.cs` | 배의 줄무늬가 고른 편 |
| 벚꽃 검귀 `shrine_samurai` | 적음 | 그림, `SamuraiArt.cs` | - |
| 수정 거미 여왕 `crystal_queen` | 적음 | 그림, `CrystalQueenArt.cs` | - |
| 용암 거인 `lava_titan` | 적음 | 그림, `LavaTitanArt.cs` | - |
| 공허의 군주 `void_lord` | 적음 | 그림, `VoidLordArt.cs` | - |
| 파도 뱀 `tide_serpent` | 적음 | 그림, `SerpentArt.cs` | - |
| 미쳐 버린 장군 `mad_general` | 적음 | 그림, `GeneralArt.cs` | - |
| 광맥 포식자 `vein_eater` | 적음 | 그림, `VeinEaterArt.cs` | - |
| 흑철 기사 `black_knight` | 적음 | 그림, `KnightArt.cs` | - |
| 검은 성 문지기 `gate_twins`, `gate_twins_ember` | 적음 | 그림, `GateTwinsArt.cs` | - |
| 균사 어미 `mycelium_mother` | 적음 | 그림, `MonsterPictureArt` | - |
| 신전 수호 석상 `temple_guardian` | 적음 | 그림, `MonsterPictureArt` | - |
| 수정 골렘 `geode_golem` | 적음 | 그림, `MonsterPictureArt` | - |

## 3. 작업

**사용자 결정(2026-12-31)**: 히드라와 포식자의 새 판이 마음에 들어 채택했다. 나머지 보스도 **전부** 디테일을 더한다. "적음"은 지금의 느낌(인상·실루엣·색·자세)을 그대로 두고 디테일만 다듬는다. 일반 몬스터는 AI 티가 **심한** 것만 작업한다(점검 표는 5절).

새 판은 가지에 시험판으로 올리고, 사람이 비교 페이지에서 고르면 main으로 옮긴다. 하위 세션은 한 번에 둘까지, 비슷한 보스를 묶어 맡긴다.

| 묶음 | 보스 | 상태 |
|---|---|---|
| - | 검은 히드라, 문 너머의 포식자 | **채택, main에 들어감**(2026-12-31). 히드라의 눈은 사용자 요청으로 작고 가는 어두운 호박색 틈 |
| - | 붉은 별의 용 | **채택, main에 들어감**(2026-12-31, 가지 `look/red-dragon`에서 외형만). 눈은 날카로운 붉은 주황 틈. 움직임도 사람이 골라 가지 `motion/alt-red_dragon`의 판이 main에 들어감(`Docs/BossMotion.md`) |
| 1 | 검은 날개의 사도 | 새 판 나옴(가지 `look/fallen-apostle`, 앞머리가 눈을 덮고 입은 작게, 옆에서 다리가 곧음), 사람이 고르는 중 |
| 2 | 서리 매머드, 이끼등 거북 | 새 판 나옴(가지 `look/mammoth-turtle`), 사람이 고르는 중 |
| 3 | 용사 카일, 옛 마왕, 역병 군단장 | 새 판 나옴(가지 `look/kyle-demon-marshal`), 사람이 고르는 중 |
| 4 | 잿불 대장장이, 공허의 문지기, 균사 어미, 신전 수호 석상, 수정 골렘 | 새 판 나옴(가지 `look/forge-gate-stone`), 사람이 고르는 중 |
| 5 | 실 잣는 어미, 수정 거미 여왕, 개미귀신 | 새 판 나옴(가지 `look/silk-crystal-antlion`), 사람이 고르는 중 |
| 6 | 동굴 수호자, 왕관의 망령, 공허의 군주 | 새 판 나옴(가지 `look/warden-wraith-lord`, 그림을 부위로 움직임), 사람이 고르는 중 |
| 7 | 벚꽃 검귀, 미쳐 버린 장군, 흑철 기사, 검은 성 문지기 둘 | 새 판 나옴(가지 `look/armored`), 사람이 고르는 중 |
| 8 | 용암 거인, 왕국 거신, 파도 뱀, 광맥 포식자 | 새 판 나옴(가지 `look/giants`), 사람이 고르는 중 |
| 9 | 어미 슬라임과 큰 슬라임·슬라임 왕·공허 분열체 | 새 판 나옴(가지 `look/slimes`), 사람이 고르는 중 |
| 10 | 일반 몬스터의 심한 것 열넷 | 앞 일곱(다리 많은 것: 거미 둘, 전갈·게 무리와 `crystal_mimic`)은 새 판 나옴(가지 `look/crawlers`), 사람이 고르는 중, 뒤 일곱(늑대·쥐·`abyss_stalker`·`shadow_stalker`·`void_eye`·`tide_chief`)은 새 판 나옴(가지 `look/prowlers`), 사람이 고르는 중. 까닭은 5절 |

비교 그림은 `DevTools/LookPage/run.sh <이름> <지금 판 저장소> <새 판 저장소> <나갈 폴더>`로 뽑는다. 뽑을 장면은 보스마다 `Looks.<이름>.cs`에 둔다.

**눈은 작고 매섭게** 한다. 크고 밝은 눈은 위협적이지 않다(사용자, 2026-12-31).

채택하면 가지의 그림 코드를 main으로 옮긴다. 공용 파일은 `FleshCanvas.cs`(살을 한 덩어리로 잇는 캔버스)와 `BoneCanvas.cs`다.

지킬 것: 규칙·판정·타이밍·모션 자세·통신은 그대로. 새 처리는 보스별로 켜고 끄며, 끄면 옛 그림과 점 하나까지 같다. 부위 파괴·흡수·국면 표시는 그대로 보인다.

- 히드라: `Docs/BlackHydra.md` 3절(검은 몸, 옅은 초록 무늬와 배 비늘, 어두운 호박색의 가는 눈)
- 포식자: 사람이 그린 그림(2026-12-22)의 납작한 검은 고래, 옆구리의 흰 점 줄, 초승달 눈, 줄진 목, 배 밑의 푸른 빛 줄은 남긴다

## 4. 점검하다 찾은 것

- (고침, 2026-12-31) 도감이 왕관의 망령을 옛 대역 그림으로 보여 주던 것. `CreatureArt.Boss`의 `crown_wraith` 줄이 이제 싸울 때와 같은 `CrownWraithArt`를 그린다. 옛 대역 함수 `VoidLord`는 지웠다

## 5. 일반 몬스터 점검 (2026-12-31)

보스가 아닌 65종을 옆모습·뒷모습·예고 자세로 그려 직접 봤다(`CreatureArt.Monster`). 작은 몬스터는 스무 점 안팎이라 대부분 도트 그림으로 읽힌다. **심한 것만 작업한다**(사용자 결정).

| 정도 | 몬스터 | 까닭 |
|---|---|---|
| 심함 | 새끼 거미 `silk_spiderling`, 새끼 수정 거미 `crystal_hatchling` | 다리가 바둑판 무늬로 뭉쳐 네모난 덩어리로 보인다 |
| 심함 | `frost_wolf`, `cave_rat`, `plague_rat` | 늑대·쥐로 읽히지 않는다. 다리가 빗살이거나 없다 |
| 심함 | `sand_scorpion`, `comet_stalker`, `scorpion_queen`, `great_crab`, `crystal_mimic` | 똑같은 다리를 촘촘히 세운 빗살, 몸은 매끈한 타원 |
| 심함 | `abyss_stalker`, `shadow_stalker`, `void_eye`, `tide_chief` | 네모난 몸, 결이 없는 점 무늬, 바둑판 촉수 |
| 심함 | `big_slime`, `slime_king`, `void_splitter` | 큰 몸이 단색이고 그늘이 세로로 잘린 띠다. 어미 슬라임과 같은 방식이라 함께 한다 |
| 보통 | `ice_slime`, `sand_worm`, `salamander`, `lake_crab`, `tide_wisp`, `frost_lord`, `frost_beetle`, `big_beetle`, `crystal_tortoise`, `crystal_shooter`, `forge_slime`, `void_shard`, `mud_slime`, `obsidian_beetle` | 읽히지만 부위가 도형이다. 손대지 않는다 |
| 적음 | 나머지 34종(슬라임·박쥐·버섯·도깨비불·딱정벌레, 악마 병사, 별 사자, 그림 원본이 있는 설인·큰 지렁이·버섯 거인·용암 던지는 이 등) | 그대로 둔다 |

작업은 두 묶음이다(3절 표): 9 어미 슬라임과 그 셋, 10 나머지 열넷. 크기·색·자세 수는 그대로 두고, 뒤·예고 자세까지 고친다.
