# 클래스 개편 W0(틀)과 특성 트리 P1 구현 계획 (2026-11-29)

`Docs/ClassOverhaul.md`(1·4·5·7·9절)와 `Docs/ProgressionReview.md`(6·8절)를 코드로 옮기는 순서다. **지금 다섯 클래스는 새 틀 위에서 그대로 플레이된다.** 새 클래스 18종의 스킬 내용(W1~)은 넣지 않고, 틀과 데이터 칸만 만든다. 묶음마다 `dotnet test`, Unity 쪽 컴파일(WebGL 포함), 필요한 시뮬, Playtest 장면·`sweep.js` 구역, 문서를 갖추고 커밋한다.

손대지 않는 곳: 보스 코드(`World.Boss*.cs`, 보스 시트, R4), 마을 생성기. 보스 고유 무기 가운데 숨긴 종류는 드랍 고르는 곳(`LootGenerator.DropsOf`)에서 뺀다.

## W0a 클래스 최대 둘 · Lv 25 · 12칸 데이터 · 저장 옮기기 · 무기 숨기기

| 할 일 | 고칠 곳 |
|---|---|
| 클래스 최대 2(`ClassRules.DefaultMaxClasses`), 칸 Lv 1·25(`SlotLevels`), 패시브 온전히 2(`PassiveClasses`) | `ClassSheet.cs` |
| 스킬 12칸: 클래스마다 12줄까지(`MaxSkillsPerClass`). 새 열 `slot`(1~12, 비우면 적힌 순서), `ultimate`(yes면 필살기, slot 12, 클래스마다 둘까지, 1~3단계), `fork_a`·`fork_b`(5단계 갈림길, 능력치 목록. W0에서는 읽고 검사만, 효과는 W1~) | `ClassSheet.cs`, `skills.csv`, `SkillRules.MaxRankOf` |
| 필살기는 일반 칸 순서(`AllSkillsFor`)에 들지 않는다. 필살기 둘 중 하나만 배운다 | `ClassRules`, `World.Skills.cs` |
| `classes.csv` 새 열 `role`(tank·damage·control·support), `mechanic`(고유 장치 이름, W0c에서 검사), `old`(이 클래스로 옮겨 올 옛 클래스 id, W1에서 채운다) | `ClassSheet.cs`, `classes.csv` |
| 캐릭터 저장 형식 22: 옛 저장본은 클래스 둘까지(`old` 표대로 옮김), 배운 스킬·결정·칸 순서를 비우고(포인트 모두 돌려줌, 결정은 가방으로), 특성을 모두 돌려준다(한 번 공짜). 경고 한 줄로 알린다 | `CharacterSave.cs` |
| 기기의 칸 순서 키 `skillorder3` → `skillorder4` | `GameRoot.cs`, `SaveList.cs`, `TestSaves.cs` |
| `weapon_kinds.csv`에 `hidden` 열(창·망치·석궁·부메랑). 드랍(`LootGenerator.BasesAt`), 제작(제작 목록·호스트 제작 명령), 상점에서 뺀다. 시트·코드·가진 것은 그대로 | `WeaponKinds.cs`, `LootGenerator.cs`, `World.Mining.cs`(제작), 제작 화면 |
| 안내 목표: 셋째 클래스 빼기, 둘째는 Lv 25 | `goals.csv`, `Docs/Guide.md` |
| 화면: "클래스 N/2", 제목 화면 문구, 클래스 고르기 카드 위 역할 띠(전체·탱·딜·제어·지원, 18장 카드의 틀) | `InventoryWindow.Skills.cs`, `GameRoot.Title.cs`, `strings.csv` |
| 시험: 칸 레벨, 최대 둘, 12줄·필살기 검사, 갈림길 열, 저장 22 옮기기(셋째 빠짐, 포인트·특성·결정 돌려받음), 숨긴 무기가 드랍·제작에 안 나옴 | `ClassTests.cs`, `SaveTests.cs`, `LootTests.cs` |
| 시뮬: `--boss` 개미귀신·물살 뱀을 클래스 하나로(둘째가 Lv 25로 늦어짐), `--hour` | `CoreSandbox` |

## W0b 필살기 칸 · 재사용 대기 · 무적 · 연출 틀

| 할 일 | 고칠 곳 |
|---|---|
| 필살기 칸 하나(`Player.Ultimate`): 배운 필살기가 들어간다. 명령 `UseUltimate`, 대기는 시트 `cooldown`(90초쯤), 쓰러져도 돈다 | `Player`, `World.Skills.cs`, `Protocol.cs`(판 올림) |
| 잠깐 무적: 새 열 `guard`(초, 0.8~1.5). 호스트가 정한다 | `World.Skills.cs` |
| 사건 `UltimateUsed`: 쓰는 사람 화면에만 컷신(확대, 클래스 색 띠, 이름), 다른 사람은 흔들림만. 보스 필살기 연출(`Docs/BossFinishers.md`)을 참고해 클라이언트 쪽 새 파일로(보스 파일은 고치지 않는다) | 새 `Client/UltimateCutscene.cs`, `WorldView` |
| 단추: PC 키(V), 휴대폰은 스킬 2×2 위 큰 단추. 대기가 끝나면 테두리가 빛난다. `Ui.Button`으로 | `Hud`, `Controls` |
| 시험 데이터: 시험용 시트에 필살기 한 줄. 진짜 필살기 36개는 W1~ | `ClassTests.cs`, Playtest 장면 `ultimate` |

## W0c 고유 장치 틀

| 할 일 | 고칠 곳 |
|---|---|
| `ClassMechanic`: 이름 있는 규칙(결의·분노·영혼…)의 등록표와 상태 바이트 하나(`Player.MechanicValue`, 0~최대). 맞기·때리기·처치·스킬 쓰기 때 부르는 갈고리 | 새 `Core/Simulation/ClassMechanics.cs`, `World.Combat` 갈고리 |
| 통신: 내 상태에 바이트 하나 | `Protocol.cs` |
| 화면: 생명력·마나 막대 아래 작은 막대(장치가 있을 때만) | `Hud` |
| W0에서는 빈 규칙 하나(`none`)와 시험용 규칙 하나(`test_charge`: 맞으면 +1)만. 18개는 W1~ | 시험 |

## W0d 생활 클래스 틀

| 할 일 | 고칠 곳 |
|---|---|
| 새 시트 `life_classes.csv`(6줄, 자라는 행동 이름)·`life_skills.csv`(36줄 칸, 1·2·4·6·8·10레벨) | `Data/Classes`, `GameSheets`, `SceneSetup` |
| 생활 클래스 둘(언제든, 바꾸면 금화), 행동 경험치 1~10 | `Player`, 새 `World.LifeClasses.cs`, 저장 23, 프로토콜 |
| 화면: [생활] 창 틀 | 클라이언트 |

## P1 특성 트리 재편

| 할 일 | 고칠 곳 |
|---|---|
| 갈래 여섯(힘·민첩·지능·소환·수호·탐험), 120~140점, 키스톤 많이(규칙을 뒤집는 큰 점) | `passives.csv` |
| 키스톤 규칙: `passives.csv` 새 열 `effects`(장비 효과 문법 `kill_heal:3` 그대로) + 키스톤용 새 효과 몇 개 | `GearEffects.cs`, `Equipment.cs`(특성 효과 더하기) |
| 클래스마다 추천 길(새 열 `path` 또는 `classes.csv`의 `path`) | 시트, 별하늘 화면 표시 |
| 계단 은혜 없음 | |
| 시험·시뮬: 트리 검사(점 수, 모두 이어짐, 키스톤 수), `--hour`, `--boss ... --build` | `ClassTests.cs` |

## 진행

| 묶음 | 상태 |
|---|---|
| W0a | 끝(2026-11-29). 클래스 둘·Lv 25, 12칸 시트 열, 필살기 둘 중 하나, 갈림길 열, 역할·옛 id 열, 저장 22, `skillorder4`, 무기 숨기기, 안내 목표, 역할 띠 |
| P1 | 끝(2026-11-29). 130점·갈래 여섯·키스톤 18·추천 길(`path`)·키스톤 효과(`effects`), 별하늘 고리와 카드 글, 생성기 `DevTools/PassiveTree/build.py` |
| W0b | 끝(2026-11-30). 필살기 칸(`Player.Ultimate`, 첫 클래스의 것), 시트 `guard` 열, `World.UseUltimate`(대기는 시트 `cooldown`, 쓰러져도 돎), 잠깐 무적(구르기 회피 판정에 얹음), 사건 `UltimateUsed`, 통신 칸 252와 내 상태 대기·무적, `UltimateCutscene`(쓰는 사람 화면만 확대·클래스 색 붓 띠·이름 1초), 단추(PC 키 **T**: V는 무기 기술이라 바꿈, 휴대폰은 스킬 2×2 위 72점, 가로 낮은 화면은 무기 기술 왼쪽 60점), [스킬] 창은 필살기에 [칸에 넣기] 대신 안내. 시험용 필살기 하나: 전사 `earth_splitter` 대지 가르기(Lv 20, nova 900%, 둘레 4.5, 90초, 마나 40, 무적 1.2초). buff 필살기는 아직 받지 않는다 |
| W0c | 끝(2026-11-30). `ClassMechanics`(규칙 등록표: 이름·최대·갈고리마다 얻는 양·쉬면 줄어드는 초), `Player.MechanicValue` 바이트, 갈고리 맞기·때리기·처치·스킬(필살기 포함, 가시·연쇄는 빼고), `classes.csv mechanic`은 등록된 이름만(`none`·빈칸 허용), 내 상태에 바이트 하나, HUD 마나 아래 점 줄(점이 넘치면 가는 막대). 시험용 규칙 하나: 전사 `test_charge` 충전(시험) — 맞으면 +1, 최대 10, 4초 안 맞으면 1 줄어듦 |
| W0d | 끝(2026-11-30). 새 시트 `life_classes.csv`(6줄: 연금술사·인형술사·엔지니어·요리사·대장장이·탐험가, `actions`)·`life_skills.csv`(36줄, 1·2·4·6·8·10레벨, 효과는 W1~), `ClassData.Life`, 둘 고르기(빈 칸 공짜, 바꾸면 금화 200), 행동 경험치(`World.LifeAction`, 레벨 1~10, 2700점에 10), 갈고리: 화덕 요리 cook, 화덕 밖 소모품 제작 brew, 손으로 거두기 herb, 모루 일 anvil, 던전 깨기 dungeon. 인형 doll·기계 machine·새 땅 explore는 그 클래스와 함께(W1). 저장 23(고른 둘과 클래스마다 경험치), `LifeMessage`에 실어 보냄, 명령 `ChooseLifeClasses`, 사건 `LifeClassLevel`(스킬이 열리면 알림). 화면은 [캐릭터] 화면의 "생활 클래스 N/2" 절(고르기·빼기, 레벨 막대, 스킬 이름과 열리는 레벨). 지금 생활 기술(농사·낚시·채굴·요리)은 그대로 |

## 재 본 것 (W0a·P1 뒤, `--boss … --build`, 새 트리)

| 보스 | 클래스 | 결과 |
|---|---|---|
| 개미귀신 Lv 10, 철 | 전사 / 화염 마법사 / 궁수(활) 하나 | 80.5초 / 69.3초 / 74.1초, 쓰러짐 없음 |
| 물살 뱀 Lv 20, 미스릴 | 화염 마법사 / 소환사 하나 | 55.5초 / 39.5초 |
| 물살 뱀 Lv 20, 미스릴(반지·목걸이까지) | 전사 하나 시드 1·2 | 141초 / 못 잡음 |
| 같은 | 궁수 하나 시드 1·2, 폭풍술사 시드 2 | 못 잡음 |
| 같은(비교) | 전사+화염 마법사 시드 1·2 / 궁수+소환사 | 112초·250초(전멸 1·2번) / 못 잡음 |

둘째 클래스가 Lv 25로 늦어져 물살 뱀(Lv 20)을 클래스 하나로 맞는다. 클래스 둘이어도 지금 물살 뱀은 봇에게 어렵다(R3 뒤 패턴). 전사·궁수 하나는 더 어렵다. W1에서 클래스마다 스킬이 12개(Lv 12·15·18 스킬)가 되면 다시 잰다. 그 전에 보스를 손대지는 않았다(R4 세션 몫). 사람이 해 보고 정할 것.

## 남은 것과 열린 질문

- W1부터: 진짜 필살기 36개(시험용 `earth_splitter`와 `test_charge`는 그때 뺀다), buff 필살기(칸에 버프 시간), 클래스 둘이 모두 필살기를 배웠을 때 고르기(지금은 첫 클래스의 것), 생활 스킬 효과, 인형·기계·탐험 행동 갈고리, 필살기 대기를 저장할지(지금은 다시 들어오면 준비됨)
- 생활 클래스 화면을 따로 [생활] 탭으로 뺄지(지금은 [캐릭터] 안의 절)
- 보스 고유 무기 가운데 숨긴 종류(수호자의 바위망치, 게 껍데기 망치, 여왕의 독니 등)는 보스·정예·균열 드랍에서도 뺀다(사람 결정 2026-11-29, `LootGenerator.DropsOf`). 시트와 가진 것은 그대로
- 무기 칸 `weapon`을 종류 id 목록으로 바꾸기(결계술사 지팡이·부적 같은)는 W1에서 새 클래스와 함께
- 클래스 18장 카드의 그림(무기를 든 주인공)은 새 클래스마다 W1~(Fable)

