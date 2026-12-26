# 엔드게임 보스 나란히 만들기: 인계

보스 하나를 맡은 새 세션이 읽고 바로 시작하는 문서다. 무엇을 만드는지는 `Docs/EndgameBosses.md`(EB1~EB7)와 `Docs/PostEndingBosses.md`(EB8~EB10), 이름과 외형은 `Docs/EndgameBossConcepts.md`에 있다. 여기에는 나누는 법만 적는다.

**2026-12-23부터 보스 일곱을 다시 만든다.** 새 기준·공통 도구·보스마다 새 패턴·고칠 파일·순서는 `Docs/BossRework.md`가 먼저다. 이 문서는 확인 페이지(6절)와 마치는 순서(7절)를 볼 때 읽는다.

## 1. 사람이 정한 것 (2026-12-22)

- 로컬에서 받은 시안이 있는 보스를 전부 엔진에 넣는다. 이전 보스들과 같은 과정: 모션(입장·대기·공격·피격·사망), 공격 패턴, 이펙트·소리, 데이터 시트, 테스트, Playtest 장면
- 모든 공격에 경고 표시가 있어야 한다. `warn=none` 금지
- 어려움(보스 체력 ×2.5, 공격 ×1.3)에서도 필살기가 가득 찬 체력을 한 방에 죽이지 않는다. 난이도 배수로 95%를 넘지 않게 이미 막혀 있다(레벨 45 이상은 모든 난이도, 그 아래 보스는 어려움만. `DamageBands.Spares`·`SparedShare`). `--hits --difficulty hard`로 확인한다
- EB8(붉은 별의 용)·EB9(검은 물의 어미 히드라)는 시안이 왔다(2026-12-26, 사람 결정: "히드라 B, 용 C"). `boss-concepts-draft` 2cad2fcf의 `black_hydra_*`·`red_dragon_*`. 결정(2026-12-26, 로컬 시안 세션이 전한 사람 말): 히드라는 "머리 3개로 시작해서 머리 3개를 동시에 없애야하는 방식으로 … (쌍둥이 보스처럼)", 용은 "지금 시안 그대로". 따라서 히드라의 머리 늘기(N27)는 빼고 쌍둥이의 되살리기 창(N1b)처럼 만들며, 용에는 운석 장식·날개 찢김·비늘 빛을 더하지 않는다(부위 파괴 중 그 장식에 기댄 것은 모양만 바꾼다). 둘 다 시안 가지에 만들었다(2026-12-26, 2절)
- 동시에 작업할 수 있는 보스는 동시에 한다. 세션은 총괄이 만든다(`model: opus`, `effort: high`)
- 보스 하나가 끝나면 푸시하고(`CLOUD_LOG.md` 요청 대조 포함) 확인 페이지를 갱신한다(6절)
- 웹 점검은 바뀐 구역만(`sweep.js --only`). 컨텍스트가 15만을 넘으면 이 문서 8절에 남은 일을 적고 총괄에 알린다

## 2. 묶음

| 묶음 | 보스(id) | 웹 구역 | 만들 새 기능 | 시작 조건 |
|---|---|---|---|---|
| EB1 | 문지기 쌍둥이(`gate_twins`) | `twins` | N1·N1b·N2·N5·`Split` | 끝남 |
| **EB2** | 용사 카일(`hero_kyle`) | `echo` | N6 메아리, N10 새벽 깨어남, N11 구르기 끝 노리기 | 끝남 |
| **EB3** | 왕실 거신(`royal_colossus`) | `dial` | N8 컨베이어, `Dial` 아레나 (N4·N7은 됨) | 끝남 |
| **EB4** | 역병 군단장(`plague_marshal`) | `swarm` | N3 나뉘고 합치기, N12 포자 웅덩이, N13 물체 앞 파도 틈 | 끝남 |
| **EB5** | 옛 마왕(`old_demon_king`) | `shadow` | N14 움직임 기록 그림자, N15 모은 열쇠, 페이즈 모양 | 끝남(웹 점검 `shadow` 통과 141, 실패 0, `d3848c4`). |
| **EB6** | 공허의 포식자(`void_devourer`) | `devourer` | N16 큰 몸, N17 삼키기, N18 섬, N19 각성 | 끝남 |
| **EB10** | 검은 날개의 사도(`fallen_apostle`) | `apostle` | N31~N34 | 끝남 |
| **EB7** | 엔딩 넷(보스 없음) | `endings` | N20·N21 | 끝남. `Docs/Story.md` "엔딩 넷". 웹 점검 PC·휴대폰 세로·가로 138개 통과(`8bfc424`), 확인 페이지 채움(파일 510/512) |
| EB8 | 붉은 별의 용(`red_dragon`) | `dragon` | 부위(`PropKind.Limb`), 부위로 넘어가는 페이즈, 길을 막는 몸 | **시안 가지 `red-dragon-draft`에 만듦**(2026-12-26). 모션 비교 페이지에서 사람이 고르면 main에 넣고 웹 점검 `dragon`을 돌린다 |
| EB9 | 검은 히드라(`black_hydra`) | `hydra` | 머리 셋의 체력과 되살리기 창(머리는 늘지 않음), 머리마다 제 박자, 잠수 | **시안 가지 `black-hydra-draft`에 만듦**(2026-12-26, `red-dragon-draft` 위). 비교 페이지에서 사람이 고르면 용 다음에 main에 넣고 웹 점검 `hydra`를 돌린다 |

- **동시에 가능**: EB2, EB3, EB4, EB5, EB6, EB10
- **순서가 필요**: EB6 → EB7, EB6·EB7 → EB8 → EB9
- EB8 → EB9 → EB10은 **이야기 순서**다. EB10은 싸움을 먼저 만들되, 이야기에서는 앞 단계가 `needs`로 막혀 기다린다. 그 순서를 풀지 않는다
- EB10의 등불은 `StoodOn(prop, reach)`를 쓴다. 각성(EB6의 N19)은 이어져 있다(3·6·9단계). 이야기 63·64단계는 EB8·EB9와 함께 넣는다
- EB5의 열쇠·칼집은 EB1·EB2의 이야기 단계가 준다. EB2가 아직이면 열쇠 아이템 id만 `Docs/EndgameBosses.md`대로 읽고, 없을 때의 동작(효과 없음)을 시험한다

한꺼번에 여섯이 부담이면 이 순서로 켠다: 먼저 EB2·EB3·EB6(EB6이 가장 길고 EB7·EB10이 기다린다), 다음 EB4·EB5·EB10.

## 3. 이미 있는 바탕

- **N4 도는 줄, N7 밟는 판**: `Docs/Bosses.md` "도는 줄과 판". EB3은 넓은 띠 대신 제 시곗바늘 그림과 숫자 판, 밟는 소리를 붙인다. EB6 「별의 숨」도 `sweep`이다
- **열림 조건**(`needs`), 열쇠, 잠긴 문 문구: EB0에서 됐다
- **EB1이 만든 것**: 3.1절
- 장판은 한 스냅숏에 16까지다. 바늘·줄·웅덩이를 함께 쓰는 페이즈는 이 수를 먼저 센다

### 3.1 여러 몸(N1)과 나뉜 아레나

쓰는 법과 보스 하나를 더할 때 고치는 파일 표는 `Docs/Bosses.md` "다음 보스를 만들 때 (EB1에서 실제로 고친 자리)"에 있다. **먼저 읽는다.**

- 몸이 둘인 보스는 시트의 `twin` 열과 `World.BossTwin.cs`로 된다. 나뉜 방은 `ArenaKind.Gate`
- **쌍은 둘까지다.** 공격을 스스로 고르는 온전한 몸이 셋 이상이면 `Boss.Twin`을 목록으로 바꿔야 한다. 그런데 EB4의 조각과 EB6의 부위(지느러미·눈·꼬리)는 그럴 필요가 없어 보인다. 둘 다 "체력이 따로 있고 때릴 수 있는 것"이고, 이미 있는 `BossProp`(`World.BossProps.cs`)이 체력(`PropHealthFor`, 보스 체력의 몫), 맞기(`StrikeProp`), 스냅숏, 움직임(거울상처럼 `Position`을 틱마다 옮김)을 갖췄다. 새 `PropKind`를 하나씩 더하고, 부서질 때 보스 체력을 깎거나 공격을 약하게 하는 것만 붙인다. 코드를 읽고 고른 길이며 만들어 보지는 않았다
- 이 길로 가면 EB4와 EB6은 서로 기다리지 않는다. `Twin`을 목록으로 바꿔야겠다고 판단한 세션은 고치기 전에 총괄에 알린다(다른 쪽과 겹친다)

## 4. 시안

- 브랜치 `boss-concepts-draft`의 `art-drafts/bosses/`(Git LFS). 보스마다 front, frontside, side, backside, back 다섯 장
- 꺼내기: `git fetch origin boss-concepts-draft && git show origin/boss-concepts-draft:art-drafts/bosses/<id>_front.png | git lfs smudge > 받을자리.png`. 시안을 main에 넣지 않는다
- 시안은 참고다. 게임 안 그림은 `Art/`의 코드(`<보스>Art*.cs`)로 그린다. 그대로 본뜰 때 고칠 것:
  - `void_devourer`: back이 왼쪽을 본다. 몸의 굽이가 장마다 다르다
  - `hero_kyle`: 칼 자세가 장마다 다르다. 하나로 맞춘다
  - 바닥 그림자가 그림에 박힌 장이 있다. 그림자는 게임이 그리므로 뺀다
- `fallen_apostle`은 시험 삼아 만든 브랜치 `claude/elastic-payne-9b6a39`가 있다(시트, `FallenApostleArt.cs`·`.Rows.cs`, `ArtPreview/FallenApostleMotions.cs`). Unity 쪽 컴파일과 플레이를 거치지 않았고 N31~N34를 있던 모양으로 대신했다. EB10은 그 브랜치를 먼저 읽고 가져올 것만 옮긴다. 브랜치째 합치지 않는다

## 5. 파일이 부딪히지 않게

**자기 파일에**: 규칙 `World.<보스>.cs`, 화면 `WorldView.<보스>.cs`, 그림 `Art/<보스>Art*.cs`, 시험 `<보스>Tests.cs`, 미리보기 `ArtPreview/<보스>Motions.cs`.

**여럿이 고치는 파일에는 줄만 더한다**(정리·재정렬·이름 바꾸기 금지):

| 갈래 | 파일 |
|---|---|
| 시트 | `Data/Bosses/bosses.csv`, `boss_attacks.csv`, `arenas.csv`, `Loot/item_bases.csv`, `Story/story.csv`, `Guide/goals.csv` |
| Core | `BossSheet.cs`, `Entities.cs`, `World.Boss.cs`, `World.Gates.cs`, `World.RiftDefense.cs`, `DamageBands.cs`, `LairGenerator.cs`, `Net/Protocol.cs`, `WorldHost.cs`, `WorldClient.cs`, `BotPilot.cs` |
| Client | `WorldView.cs`, `WorldView.Bosses.cs`, `.Finisher.cs`, `.Shots.cs`, `.FogWall.cs`, `.Cues.cs`, `.Forces.cs`, `GameRoot.cs`, `Playtest.cs`, `Art/CreatureArt.cs`, `ItemArt.cs`, `MusicArt.cs`, `ShotArt.cs`, `GroundArt.Gimmick.cs` |
| 도구 | `ArtPreview/Program.cs`, `TellsCheck.cs`, `GapCheck.cs`, `BossFxPreview.cs`, `CoreSandbox/BossSim.cs`, `WebPlaytest/sweep.js` |
| 시험의 보스 목록 | `BossLairTests`, `BossWakeTests`, `BossFinisherRuleTests`, `VeinEaterTests`, `ArenaTests` |
| 번호 | `MusicArt.cs`의 `Seed`는 미리 나눈다: EB2 39~40, EB3 41~42, EB4 43~44, EB5 45~46, EB6 47~49, EB10 50~52 |
| 문서 | `CLOUD_LOG.md`, `Docs/Bosses.md`, `Docs/Commands.md`, `Docs/Playtest.md` |

규칙:

1. 새 기능(N)은 먼저 시험과 함께 작게 푸시하고, 그다음 보스를 올린다. 늦게 큰 덩어리로 올릴수록 많이 부딪힌다
2. 푸시 전마다 `git fetch origin main && git rebase origin/main`. 충돌은 **양쪽을 다 남긴다**. 리베이스한 뒤 전체 `dotnet test`와 `UnityCompileCheck`를 다시 돌린다. 강제 푸시는 하지 않는다
3. `Protocol.Version`: 통신 형식을 바꾼 푸시마다 가운데 수를 하나 올린다. 부딪히면 main의 값 + 1. enum 값(`AttackShape`, `HazardShape`, `PropKind` 등)은 끝에 더한다. 두 세션이 같은 자리에 더했으면 먼저 들어간 쪽이 앞이다
4. `CLOUD_LOG.md`는 맨 위에 자기 항목 하나. 부딪히면 둘 다 남긴다
5. 다른 보스의 줄과 그림은 고치지 않는다. 버그를 찾으면 총괄에 알린다
6. 커밋과 브랜치에 도구 이름을 남기지 않는다(`CLAUDE.md` 규칙). main에 바로 푸시한다

## 6. 확인 페이지

주소: https://claude.ai/artifact/ENReaqeJStM1PBjFwGucvn ("엔드게임 보스 확인", 비공개). 사람이 보스마다 사진을 보고 체크하고 메모한다. 새 페이지를 만들지 말고 이 주소를 갱신한다.

1. Artifact 도구 `action: "read"`, `url`로 지금 판을 받는다. 늘 받은 파일 위에서 고친다
2. `<script id="bosses" type="application/json">` 안에서 **자기 보스 항목만** 고친다. 모양은 `{id, title, state, note, items: [{id, label, desc, img, audio}]}`, `id`는 `eb2`처럼. 끝났으면 `state`는 `"완료"`. JSON 안의 `<`는 `\u003c`로 적는다
3. 사진·영상 프레임은 `files`에 `img/<묶음>/<이름>.png` 꼴로 넣고 항목의 `img`가 그 경로를 가리킨다. 모션마다 하나, 공격 패턴마다 하나(경고가 보이는 순간과 터지는 순간). 모션은 움직이는 그림이 좋다: `ArtPreview/GateTwinsMotions.cs`의 `TwinMotions`처럼 모션마다 GIF를 `out/anim/<보스>/motion/`에 내보낸다. 소리는 `audio`에 `snd/<묶음>/<이름>.wav`를 적으면 재생 단추가 붙는다
4. 같은 `url`로 발행한다. `capabilities`는 넘기지 않는다(그대로 남는다). 그 사이 다른 세션이 올려 거절되면, 돌려받은 새 판에 자기 항목만 다시 넣어 올린다. `force`는 쓰지 않는다
5. 체크와 메모는 db의 `checks`에 `<보스>__<항목>` 문서로 남는다. 한 번 올린 항목의 `id`는 바꾸지 않는다. 사람의 메모는 `ArtifactData`의 `list`(`collection: checks`)로 읽고, 고칠 것이 있으면 고친 뒤 그 항목 설명에 적는다
6. **패턴마다 GIF**(사용자 결정, 2026-12-22: "각 패턴도 gif로 첨부해서 어떤 패턴인지 알 수 있게 해줘"). 공격 패턴 항목마다 GIF 한 장을 `img`의 맨 앞에 넣는다. 한 장에 경고 표시 → 터지거나 날아감 → 피할 자리와 거기로 가는 플레이어가 다 보여야 한다. 경로는 `img/<묶음>/pattern_<공격>.gif`, 설명은 한 줄에 무엇이 오는지와 피하는 법. 이미 올린 사진과 모션은 남긴다. 만드는 도구는 둘이다
   - `dotnet run --project DevTools/ArtPreview/PatternStage -- <보스 id> [공격,공격] --sheet`: 브라우저와 배포 없이 몇 초에 한 장. 실제 Core 월드의 그 보스 방에서 보스가 공격을 쓰고, 게임의 화면 코드(`WorldView`)가 그린다. 플레이어는 바닥 표시를 읽고 스스로 피하며, 맞으면 여섯 번까지 다시 찍고 그래도 맞으면 "맞음"이라고 알린다. `--list`로 공격 id를 보고, `--sheet`의 프레임표 PNG를 열어 확인한 뒤 올린다. 앞 공격이 남긴 것이 있어야 하는 패턴은 `'ice_shard>frost_mirror'`처럼 쓴다. EB1·EB2는 모든 공격이 된다. 벽이나 좁혀 오는 가장자리를 게임 화면이 그리지 않았으면 "주의" 줄이 나온다(게임 코드의 버그다). 화면 코드가 새 Unity API를 쓰면 빌드가 깨지니 `PatternStage/Unity/`에 그 API를 더한다(자동 시험은 이 도구를 빌드하지 않는다)
   - `node DevTools/WebPlaytest/patterns.js --boss <id>`: 배포된 웹 데모를 그대로 찍는다. HUD와 조명까지 보여야 할 때만 이쪽. 왕국 거신처럼 바닥이 늘 도는 보스도 위 도구로 찍는다(시계판 전체를 한 화면에 담고, 공격 말고 바닥 장치 `hands`·`ring`·`held`·`second_hand`도 함께 찍는다)
7. **한 판에 파일은 512개까지다.** 넘으면 422 `manifest exceeds 512 entries`로 거절된다. EB7까지 올려 510개, 쌍둥이를 다시 만들며 소리 하나를 더해 511개라 한 자리만 남았다. 다른 보스의 파일은 지우지 않는다. 그래서 EB5부터는 그림을 파일이 아니라 assets에 올린다(EB5 뒤의 보스도 모두 이 방법)
   - **그림(GIF·png·jpg)**: `upload_asset`에 `slug`와 `files: [{name, path}]`로 올린다(한 번에 25개, 64MiB까지). 돌려받은 `url`(`/_blob/<id>`)을 항목의 `img`에 그대로 적는다. 파일 자리를 쓰지 않는다. 결과에는 파일 이름이 없으니 `sha256`을 내 파일의 해시와 맞춰 짝을 찾는다
   - **소리**: assets는 소리를 받지 않는다(다른 형식으로 싸서 올리지도 않는다). 효과음 전부를 0.5초씩 띄워 wav 하나로 이어 붙여 `publish_files`로 올리고, `audio`에는 `snd/ebN/sounds.wav#t=시작,끝`(초)을 적는다. 음악까지 그 wav에 넣으면 보스 하나에 한 자리로 끝난다(EB5는 음악을 따로 두어 두 자리). 구간 재생은 서버가 부분 요청(Range)을 받아야 되므로, 안 될 때를 대비해 `desc` 끝에 `소리: 예고(13.5초), 불(14.9초)`처럼 이름과 시작 초를 적는다. 진짜 페이지에서 구간대로 나오는지는 아직 사람이 확인하지 않았다
   - 항목은 `edit_version`으로 자기 줄 하나만 바꾼다. assets 선언은 이미 되어 있으니 발행할 때 `capabilities`는 여전히 넘기지 않는다

## 7. 보스 하나를 마치는 순서

1. 새 기능 N과 시험 → 푸시
2. 시트 줄, 아레나, `World.<보스>.cs`, 시험. `CoreSandbox -- --hits`를 보통과 `--difficulty hard`로 재고, 난이도는 `--patterns <보스> 1 --md`의 네 요소 판정으로 `Docs/BossRework.md` 2절 기준에 맞춘다(사용자 결정, 2026-12-23: 시뮬레이션만으로 난이도를 정하지 않는다). 봇 전투는 참고로만 잰다
3. 그림: 시안 한 방향의 작은 그림 먼저 → 모션 → 이펙트·소리. `ArtPreview -- --only <종류>`로 확인
4. `Playtest.cs` 장면(`boss <id>`)과 `sweep.js` 구역
5. 전체 테스트, `UnityCompileCheck`, WebGL 컴파일, `ArtPreview -- --only sounds`와 `--only depth` → `CLOUD_LOG.md`와 함께 푸시. 푸시하면 자동 시험(Core tests)이 그림·소리·음악을 전부 그리며 검사하므로 결과를 끝까지 본다. EB1은 여기서 두 번 걸렸다
   - 효과음은 2초까지다. 등장처럼 화면의 긴 순간에 맞춘 소리만 `ArtPreview/Program.cs`의 `Longest`에 그 길이로 적는다
   - 서 있는 타일의 그림을 바꾸면 지붕 줄 수(`StandArt.CanopyRows`)도 본다. 지붕이 그림만큼 높으면 게임에서 그 프레임이 멈춘다
6. 배포를 기다려 `sweep.js --wait <커밋> --only <구역>`. 사진을 직접 열어 본다. 보고서의 `에러` 칸이 비어 있어야 한다. 시험용 플레이어가 쓰러지면 보스가 1페이즈로 돌아가므로 시험장에서 `test undying on`으로 한다(`heal`만으로는 모자란다). 명령이 닿는 데 0.25초쯤 걸리니 예고 1초 미만의 표시는 일찍 잰다(둘 다 `twins` 구역 참고)
7. 확인 페이지 갱신, 이 문서 2절의 시작 조건 칸을 "끝남"으로
8. `send_message`로 `@parent`에 결과(페이지 주소, 못 한 것 포함)를 보내고 차례를 끝낸다

## 8. 남긴 일

- (세션이 넘길 때 여기에 적는다)
- **EB8 남은 일**: 사람이 고르면 ① main에 합치기 ② 배포 뒤 `sweep.js --only dragon`(부위 막대, 휴대폰 세로에서 몸이 화면에 들어오는지) ③ 로컬에서 새 `.cs`의 `.meta`. 손맛·소리는 사람이 본다
- **EB9 남은 일**: 사람이 고르면 ① 용을 먼저, 그 위에 히드라를 main에 합치기 ② 배포 뒤 `sweep.js --only hydra`(머리 막대와 남은 시간, 휴대폰 세로에서 세 머리가 화면에 들어오는지) ③ 로컬에서 새 `.cs`의 `.meta`. 혼자 12초가 알맞은지와 손맛·소리는 사람이 본다
- **EB9가 가져다 쓴 것**(`red-dragon-draft`에 있다)
  - 규칙: 부위 소품 `PropKind.Limb`와 부위로 나눈 체력(`DragonBody`: 히드라의 머리도 같은 방식이면 된다), 가장 가까운 성한 부위로 옮겨 맞기(`Meet`·`MeetLine`), 부위 수로 넘어가는 페이즈(`PhaseNow`), 길을 막는 긴 몸과 그 예측(`OutOfDragon`), 시험·점검에서 부위를 부수는 `World.ForcePart`
  - 화면: 뼈대 붓 `RedDragonArt.Canvas`(굵기가 있는 뼈를 3차원으로 놓고 그늘·비늘·배를 칠함), 자세 키 방식 `DragonMotion`, 박자에 맞춰 자세를 옮기는 `TrackDragonStrokes`, 부위 막대 `DrawDragonParts`
  - 찍는 도구: 화면만큼 긴 몸은 `Clip.cs`의 `wide`에 id를 더한다. 부위로 나뉜 체력은 한 방에 죽지 않아 `fall`이 죽을 때까지 때린다
  - 새 보스는 재료·부적·반지·무기 아이콘을 같이 그려야 lint의 `twins`가 0으로 남는다. 이야기는 61단계부터
- EB7 엔딩: 사람이 정할 것 넷. ① 59단계의 `?54=2` 대사는 루가 "루시엔 언니 편지"라고 하는데 엔딩 B에서는 루가 루시엔이다(시트의 지금 글은 "둥지의 루시엔이 네게 편지를 보냈구나"로 맞다. 2026-12-26 확인) ② 엔딩 C 뒤 포식자를 각성 단계로 더 잡으면 카일의 "한 줄이 바뀐다"고 했지만 문서에 줄이 하나뿐이라 하나만 넣었다 ③ 마무리 글과 균열의 기억 안내 글은 문서에 문장이 없어 `Docs/Scenario.md` 4.8의 결말을 간추려 썼다 ④ 엔딩 음악의 Seed는 문서에 없어 53~56을 썼다
- EB7에서 넣지 않은 것: 엔딩 C 뒤 "카일의 메아리"(꽂힌 칼), 루시엔·옛 마왕의 칠한 초상(도트 초상만 있다), 엔딩 D의 성벽 위(걸을 수 없어 성문 곁에 세웠다)
