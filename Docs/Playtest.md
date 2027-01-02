# 웹 플레이 시험 (클라우드가 대신 해 보기)

## 보스 모션 (`bossmotion`, 2026-12-27)

`Docs/BossMotion.md`의 열아홉 보스를 웹에서 본다. `node DevTools/WebPlaytest/sweep.js --only bossmotion`. 열아홉을 한 번에 돌리면 길다: `MOTIONS=<보스>,<보스>`로 몇만 고르고 `--profile pc`·`phone`·`phone-wide`와 `--out`을 나눠 나란히 돌린다. 보스마다:

- 등장, 걷기, 예고, 휘두름, 되돌아옴, 쓰러짐을 사진으로 남긴다(`bossmotion-<보스>-enter|walk|tell|strike|recover|fall-1..3`)
- 상태의 `bossMotion`(몸마다 `보스:상태:그림 번호`)으로 걷는 동안 넷 이상, 예고에서 넷 이상, 휘두름·되돌아옴에서 셋 이상 다른 그림이 지나가는지 본다. 한 장으로 서 있거나 미끄러지면 실패다
- 제 몸짓으로 쓰러지는 보스는 `bossFalls`가 0보다 큰지 본다

동작이 매끄러운지는 프레임이 낮은 헤드리스로는 알 수 없다. 그것은 PatternStage 영상(`Docs/BossMotion.md` 5절)과 실제 기기로 본다.

## 장마다의 곁이야기 (`sidequests`, 2026-12-27)

`Docs/Story.md` "quests.csv"의 바닥을 웹에서 본다. `node DevTools/WebPlaytest/sweep.js --only sidequests`(고친 장만 볼 때는 `--chapter 7,8`). 열한 부분이다. 먼저 실제 1장을 PC와 휴대폰 세로에서(사진 `sidequests-ch1-*`):

- "등불 밑의 눈금"을 촌장에게 받아 우물·동상·이정표를 차례로 [살펴보기] → 촌장에게 전하기 → 이정표 곁에 등불이 남는지(밤)
- "주인 없는 창"에서 "아무도 못 봤어"를 고르면 그 답의 말로 이어지는지
- 다른 이야기가 남기는 물건: 우물 곁의 솥과 의자, 왕도 동상 곁의 미나 그림

다음은 실제 2장을 같은 두 화면에서(사진 `sidequests-ch2-*`):

- "종에 찍힌 자국"을 도르에게 받아 갱도 입구 [살펴보기] → 둥지의 가르 → 도르에게 "망치를 내민 노인이 있었대"를 고르기 → 갱도 입구 곁에 꽃이 남는지
- "두 사람 몫의 뱃삯", "사라지는 이정표", "밤마다 도는 발소리", "두 문의 등불"의 답마다 남는 물건이 다르거나 없는지(밤)

그다음은 실제 3장을 같은 두 화면에서(사진 `sidequests-ch3-*`):

- "안에서 잠근 우리"를 우르에게 받아 둥지의 우리 [살펴보기] → 신전의 에일라 → 우르에게 "포로들이 아이들을 숨겼대"를 고르기 → 우리 곁에 토템이 남는지
- "보낼 곳 없는 답장", "물고기를 부르는 휘파람", "뿔이 떨어진 허수아비", "조약돌 값", "웃지 말걸 그랬다"의 답마다 남는 물건이 있거나 없는지

그다음은 실제 4장을 같은 두 화면에서(사진 `sidequests-ch4-*`):

- "안개 속의 명부"를 마렌에게 받아 배·상자·그물 걸이를 차례로 [살펴보기] → 마렌에게 "내가 우르에게 전할게"를 고르기 → 우르가 읽는지
- "두 번 깜박이는 불"을 마친 뒤 등불지기의 아들이 둥지에 서 있고 말을 거는지
- 답마다 남는 물건이 있거나 없는지("세 사람의 처방"만 어느 답도 물건을 남기지 않는다)

그다음은 실제 5장을 같은 두 화면에서(사진 `sidequests-ch5-*`):

- "되돌려 놓는 돌"을 도르에게 받아 광석 더미·갱도 입구를 [살펴보기] → 도르에게 "모두 제자리에 돌려놓자"를 고르기 → 갱도 입구 곁에 돌무더기가 남는지
- 답마다 남는 물건이 있거나 없는지("모닥불 두 개"와 "코 고는 소리를 지키는 법"은 어느 답도 물건을 남기지 않는다)

그다음은 실제 6장을 같은 두 화면에서(사진 `sidequests-ch6-*`):

- "쥐 소리라고 답하라"를 레온에게 받아 저녁에 왕궁·큰 분수를 [살펴보기] → 레온에게 "있는 그대로 말하자"를 고르기 → 여왕이 노인에게 분수를 맡기고 꽃밭이 남는지
- 답마다 남는 물건이 있거나 없는지

그다음은 실제 7장을 같은 두 화면에서(사진 `sidequests-ch7-*`):

- "고개를 숙이면"을 여왕에게 받아 둥지의 토템을 [살펴보기] → 가르 → 여왕에게 "숙이는 뜻을 알려 주자"를 고르기 → 토템 곁에 꽃밭이 남는지
- 네 번째 엔딩 뒤(`journey 65 9=1,54=4`)에 여왕의 평소 말이 그 엔딩의 것인지, "지도에 없는 이름"에서 레온이 "지웠다"고 말하는지
- 답마다 남는 물건이 있거나 없는지

그다음은 실제 남은 것들(본편을 마친 뒤, `journey 65 9=1,54=<엔딩>`)을 같은 두 화면에서(사진 `sidequests-ch8-*`):

- 앞의 곁이야기를 모두 미뤄 둔 에일라의 목록을 [다른 곁이야기]로 넘기기
- "버리라는 말은 없었다"를 에일라에게 받아 부러진 기둥을 [살펴보기] → 에일라에게 "도로 넣어 두자"를 고르기 → 기둥 곁에 꽃밭이 남는지
- "마지막 줄"을 첫 번째와 세 번째 엔딩에서, "마지막 토벌령"을 네 번째 엔딩에서 골라 끝내고, 말과 마친 뒤의 평소 말이 그 엔딩의 것인지
- 답마다 남는 물건이 있거나 없는지

그다음은 카일이 없는 엔딩(`journey 65 9=<1|2>,54=3`)을 같은 두 화면에서(사진 `sidequests-kyleless-*`, 이것만은 `--chapter 9`):

- 카일이 말할 차례가 남은 곁이야기 열 개를 그 단계에 세워 두고, 목표 목록이 대신 말하는 사람에게 보내는지, 그 사람의 말 끝에 `! <이름>`이 나오는지, 듣고 [알겠다]를 누르면 끝나는지("사라지는 이정표"만 레온에게 이어진다)
- 첫 번째 엔딩에서는 카일이 그대로 듣고 고를 말이 나오는지

그다음은 엔딩 뒤 옮겨 간 루를 같은 두 화면에서(사진 `sidequests-lu-*`, 이것만은 `--chapter 10`):

- 엔딩 전과 네 엔딩(셋째는 9단계의 답 둘 다)에서 "코 고는 소리를 지키는 법"의 루 단계를 세워 두고, 목표 목록과 큰 지도의 표시가 루가 지금 사는 곳을 가리키는지, 거기서 루에게 말하면 `! 코 고는 소리를 지키는 법`이 나오는지, 옛집의 루를 말하는 글이나 옛집의 표시가 없는지(지도는 둘레만 열리니 루의 집과 오두막에서 연다)

이어서 바닥을 시험용 표(`Client/Playtest.Quests.cs`, 셋)로 바꿔 끼우고 PC, 휴대폰 세로·가로, 작은 PC 창에서:

- 마렌 머리 위의 `!` → 말 끝에 곁이야기 둘 → 하나를 눌러 [알겠다]로 받기 → 목표 목록, [일지]의 쪽지, 큰 지도의 이름
- 반짝이는 자리로 가서 [살펴보기] → 찾은 글 → 마렌에게 전하고 고르기(하나는 까닭과 함께 잠김) → 끝난 배너와 보상
- 이다에게 슬라임 젤 셋 모아 주기, 정예 무리 세기(1/2)
- [일지] 이야기 쪽의 장마다 끝낸 수(2/3)와 다시 읽기(고르지 않은 답은 나오지 않는다)

Playtest 명령: `quests test|off`(타이틀에서만. 시험용 표로 바꾸거나 되돌린다), `quests`(지금 상태 JSON), `quest <id> none|done|<stage> [taken] [<센 수>] [answer <n>]`(지나간 고를 말은 모두 n째 답을 고른 것으로 치고 그 갈래만 따라간다), `goto questspot [on]`(살펴볼 자리 앞, `on`은 바로 위), `goto questkept`(이야기가 남긴 첫 물건 앞). 상태값은 `questsKept`(화면에 서 있는 남은 물건 수), `talkErrands`(말 끝의 목록), `questShown`(지금 보이는 단계), `quests`(예: `test_paper:ask*,test_bait:done`. `*`는 받은 것). 진짜 곁이야기를 만드는 세션은 `quests test` 없이 `quest <id> <stage>`로 원하는 곳부터 본다.

## 대화 창 (`talkbox`, 2026-12-27)

`Docs/Story.md`의 더 묻기·건너뛰기·다시 읽기를 웹에서 본다. `node DevTools/WebPlaytest/sweep.js --only talkbox`. PC, 휴대폰 세로·가로, 작은 PC 창에서 23단계를 받기 전 마렌 곁에 서서:

- 첫 줄의 [건너뛰기] → 할 일 줄과 물음 셋 → 하나를 묻고 답 뒤 그것만 흐려지는지 → [알겠다]로 단계를 받고 단서는 처음 그대로인지 → 다시 말을 걸어도 물음이 남는지
- [일지] → [이야기] → [다시 읽기]에 들은 말과 물은 말이 있고 안 물은 것은 없는지, [돌아가기]
- 물음이 긴 사람들의 물음 셋이 화면에 다 들어가는지, 답의 가장 긴 줄이 잘리지 않는지: 8단계(여왕·카일·루·우르), 53단계(여왕·에일라·카일), 엔딩 B 뒤 60단계(우르·루시엔)
- 상인 도라와 대장장이 강철에게 말을 걸면 엔딩 A 뒤에는 둥지 이야기가 나오고 5단계에서는 나오지 않는지(`npcs.csv`의 조건)
- PC와 휴대폰 세로: 항구 어부의 한마디가 왕관의 망령을 쓰러뜨리기 전과 뒤에 다른지(`clue crown_wraith felled`가 도감 기록만 넣는다)

상태값은 `talkAsks`(물은 것은 앞에 `*`), `talkSkip`, `townSays`, `rereading`. 주민의 말은 `goto townsfolk <종류> <장소>`(예: `goto townsfolk fisher mist_harbor`)로 지금 말하는 사람 곁에 가서 본다.

## 보스를 불러내는 단서 (`clues`, 2026-12-26)

`Docs/BossEncounters.md` 4.1을 웹에서 본다. `node DevTools/WebPlaytest/sweep.js --only clues`. PC, 휴대폰 세로·가로에서 23단계를 받은 채로:

- 할 일에 물어볼 사람 둘이 나오고 답은 없다. 이다와 에일라의 단추에 "!"가 붙고, 들은 말이 할 일과 [일지]에 남는다
- 보스 위에 글이 없고 물건 위에 숫자가 없다(2026-12-27). 켜진 촛대는 불꽃으로 안다. 건너뛰면 모두 꺼지고 연기가 난다
- 틀린 것만으로는 달라지지 않는다. 아레나에 머문 시간이 10분, 30분이 되는 순간 캐릭터 머리 위에 혼잣말이 5초 뜨고(이다, 마렌), 그 사람 머리 위에 "!"가 뜨며, 물으면 더 뚜렷하게 말한다. 마렌의 말 뒤에는 할 일에 순서가 남고, 차례로 켜면 깬다
- 화살표 모드에서는 묻지 않아도 할 일이 순서를 말한다

`cluesall`(2026-12-27, PC): 나머지 보스 스물. 그 단계를 받은 채 할 일에 물어볼 두 사람이 있고 방법이 없는지, 잠든 보스 위 글이 보이는 것만 말하는지 하나씩 본다. `cluesasked`(PC)는 걸음이 둘인 수정 거미 여왕과, 들어가면 바로 싸워서 부탁받은 때부터 시간을 재는 모르비스는 1~3단계 말과 혼잣말까지 듣는다.

Playtest 명령 `clue <보스> [minutes <n>] [forget]`: 막힌 시간(분, 아레나에 머문 시간이나 부탁받은 때부터)을 바꾸고 JSON으로 단계·들은 말·보스 위 글(`over`)·머리 위 혼잣말(`think`)·"!"가 뜬 사람(`marked`)·할 일(`goals`)을 준다.

## 안내 문구 처음 한 번 (`hints`, 2026-12-14)

`Docs/HintText.md` 안 B를 웹에서 본다. `node DevTools/WebPlaytest/sweep.js --only hints,npc,basics`. PC와 휴대폰 가로에서 새 캐릭터로:

- 처음 나온 목표(돌 10개)에 그 기기의 하는 법이 붙는다(PC "2로 곡괭이", 휴대폰 "공격 스틱"). "PC는·휴대폰은"이 섞이지 않는다(`hints-goal-*`)
- [특성]을 처음 열면 하는 법이 펼쳐져 있고(texts의 `hints`에 `passives`, `hints-window-first-*`), 닫고 다시 열면 접혀 [?](`도움말 passives`)만 있다(`hints-window-again-*`). [?]를 누르면 다시 펼쳐진다
- 일지의 도움말은 [도움말 보기 (n)]로 접혀 있다
- `hints forget`(메뉴의 [안내 다시 보기]) 뒤에는 다시 처음처럼 펼쳐진다
- 상황 알림의 꼬리말(`Hints.Tail`): 지도 조각을 읽으면 처음에만 "(지도에 표시)"가 붙고 다음부터는 앞말만, 모두·끄기·다시 보기도 따른다(`hints-alert-first-*`, `hints-alert-again-*`)
- `npc`: 따라가지 않는 상인의 부탁은 목표 상자에 없다(일지에서 본다)

Playtest 명령 `hints once|all|off|forget`.

## 알림과 월드 단추 (`alertroom`, 2026-12-27)

`node DevTools/WebPlaytest/sweep.js --only alertroom`. PC, 휴대폰 세로·가로에서 알림이 떠 있는 동안 자리를 거듭 재어, 가까운 것의 단추([○○와 말하기], [균열], [웨이포인트])가 알림 글(`alertroom-banner-*`)과 던전 이름 카드(`alertroom-dungeon-*`)를 가리지 않는지, 알림이 터치 조작 단추와 플레이어에 겹치지 않는지, 알림이 왔다 갔다 하지 않는지 본다. 상태의 `ui.worldButtons`(월드 단추 자리들), `ui.pressable`(누를 수 있는 것 전부), `ui.dungeonCard`.

## 상점 끌어 놓기 (`shopdrag`, 2026-12-04)

`Docs/UiRework.md`의 상점 끌어 놓기를 웹에서 본다. `node DevTools/WebPlaytest/sweep.js --only shopdrag`. PC와 휴대폰 세로에서 상인 노점 곁에 금화 30·별 수박 2·돌 5를 주고 상점 창을 열어:

- `상점 칸`과 `가방 칸`이 둘 다 보이고 겹치지 않는다
- 목록에 다 보이는 첫 살 수 있는 카드(휴대폰은 목록이 짧다)를 가방 칸으로 끌면 끄는 동안 `dragging`이 그 물건, `dragPrice`가 `-N`이고(`shopdrag-buying`) 놓으면 하나 사고 금화 N이 준다
- 호감으로 잠긴 줄을 가방에 놓으면 거절되고 "…에 열린다"가 보인다(`shopdrag-refused`, 목록에 보일 때만). `shop drop buy rift_shard`도 거절
- 별 수박 칸을 상점 칸으로 끌면 `dragPrice`가 `+N`이고(`shopdrag-selling`) 놓으면 하나 팔고 금화 N을 받는다
- 돌을 상점 칸에 놓으면 거절되고 "사지 않는다"가 보인다(`shopdrag-stone`)
- 휴대폰: 카드에서 곧장 위로 밀면 끌지 않고 사지도 않는다(`shopdrag-end`)

## 가방 칸과 끌어 놓기 (`bagdrag`, 2026-12-03)

`Docs/UiRework.md`의 가방 칸과 끌어 놓기를 웹에서 본다. `node DevTools/WebPlaytest/sweep.js --only bagdrag,bag`. PC와 휴대폰 세로에서 구리 반지·구리 검·회복 물약을 주고:

- 가방이 40칸 이상이고 빈 칸이 그려진다(`bagdrag-grid`)
- 반지를 빈 칸으로 끌면 끄는 동안 `dragging`이 반지이고(`bagdrag-moving`) 놓으면 그 칸으로 간다
- 반지를 `빈 반지`에 놓으면 끼고, 낀 반지를 빈 가방 칸에 놓으면 그 칸으로 벗는다
- 물약을 `빈 투구`에 놓으면 돌아가고 "장비만 낄 수 있다"가 보인다(`bagdrag-refused`)
- 물약을 `퀵슬롯 칸 3`에 놓으면 퀵슬롯에 들고, 검을 `버리기 칸`에 놓으면 버린다(`bagdrag-end`)
- 탭은 고르기(카드가 나온다), 휴대폰에서 곧장 위로 밀면 끌지 않는다

## 별이 떨어진 곳 (`starfall`, 2026-12-01)

`Docs/LevelCap60.md` LC2를 웹에서 본다. `node DevTools/WebPlaytest/sweep.js --only starfall`. PC와 휴대폰 세로에서, 스타더스트 검·갑옷을 입고:

1. `starfall`로 떨어지기 전(`fallen` false)과 자리(심연·얼음·버섯 하나씩, 방의 월드에만)를 본다
2. `scene starfall`(공허의 군주를 쓰러뜨린 것처럼 지금 별이 떨어진다): 알림이 한 번 뜨는지(`bannersShown` 1). 사진 `starfall-banner`
3. 자리마다 `monsters hold` 뒤 `goto starfall <n>`(그 방 가운데 빈 바닥. 6단계 정예에게 쓰러지지 않게 먼저 세운다): 가장 가까운 자리의 스타더스트 광맥(`veins`, 반지름 + 8칸 안, 12칸 이상), 무리가 별 몬스터(`packs`의 `place` starfall)이고 첫 무리를 정예가 이끄는지, 별 몬스터가 6단계(`band`)이고 그려지는지. 사진 `starfall-abyss`·`starfall-ice`·`starfall-mushroom`

큰 별(2026-12-29, LC7)도 같은 구역이 본다: `scene greatstar`(카일을 쓰러뜨린 것처럼)의 알림 한 번, `goto greatstar <n>`마다(모래·호수·용암) 오리하르콘 광맥 12칸 이상·무리의 place `greatstar`·정예·7단계 몬스터. PC에서는 광맥 다섯(미스릴~오리하르콘)을 한 단계 모자란 곡괭이로 쳐서 "○○ 곡괭이가 필요하다"가 맞는지, 스타더스트 곡괭이로 오리하르콘이 캐지는지도 본다. JSON 칸은 `greatFallen·inGreat·greatVeins·greatBanners·greatSites`

명령: `scene starfall`, `goto starfall [n]`, `starfall`(JSON: 떨어짐, 자리 안인지, 진행 레벨, 생물군계, 12칸 안의 광맥 수, 알림 수, 자리마다 생물군계·가운데·반지름·거리, 24칸 안 자리의 무리마다 id·place·자리 번호·정예, 24칸 안 몬스터마다 종·단계·정예·생명력·거리·그려졌는지). 사람에게는 별이 떨어질 때의 소리(천둥)만 묻는다

## 시험장 (`testground`, 2026-11-26)

`Docs/TestGround.md`를 웹에서 본다. `node DevTools/WebPlaytest/sweep.js --only testground,title`. PC와 휴대폰 세로에서, 새 캐릭터로:

1. 월드 목록 맨 위에 [시험장] 줄이 있고, 누르면 아래 단추가 [시험장 들어가기]가 되는지(`title.world` = `testground`). 눌러 들어가면 보고 `testground`가 참, "저장되지 않는다" 안내 줄, 미니맵 아래 맞은 기록 칸(`test`의 `overlay`·`overlayLines`). 사진 `testground-worlds`
2. 시험판이 PC는 화면의 "시험판 (키)"에 적힌 키(T가 다른 일에 쓰이면 F1), 휴대폰은 [메뉴] → [시험판]으로 열리는지(`window` = `시험판`). 모든 단추가 화면 안이고 휴대폰에서 44점인지. 사진 `testground-level`
3. [Lv 10] → [방어 빌드]로 레벨 10, [장비] → [철]·[희귀] → [철 세트 입기]로 `test`의 `worn`이 철 여섯 벌(희귀)이고 답 줄이 "철 세트…"인지. [생존] → [죽지 않기] 켬. 사진 `testground-gear`, `testground-survive`
4. [이동] → [동굴 수호자]로 시험판이 닫히고 답이 "동굴 수호자의 방"인지. 사진 `testground-travel`, `testground-arena`
5. [이동] → 흙 동굴의 들판(둘째 줄)에서 [몬스터] → [흙 동굴]·[우두머리] → M 종 하나로 우두머리를 부르고(답에 "우두머리"), 맞을 때까지 기다려 기록의 마지막 줄에 % 가 있는지, 기록의 방어가 입은 철 세트의 방어와 같은지, 화면의 칸에도 % 줄이 있는지. 사진 `testground-monsters`, `testground-hits`, `testground-log`(시험판의 맞은 기록 쪽)
6. 보스 22종의 [이동]과 [되살리기]가 모두 켜져 있는지, 진짜 단추로 하나씩 가서 그 보스가 잠든 채(생명력 가득, 1단계, 각성 0) 아홉 칸 안에 있는지. 사진 `testground-bosses`, `testground-go-<순서>-<id>`
7. 쓰러뜨린 문지기·카일·붉은 용·동굴 수호자가 [되살리기](그 굴에 선 채로, 잠든 채)와 [이동]으로 다시 있는지. 각성 3으로 싸워 바닥이 바뀐 문지기·옛 마왕·문 너머의 포식자의 굴이 다시 가면 처음 상태인지(사진 `testground-before-*`, `testground-shifted-*`, `testground-again-*`)
8. 굴에서 [시작 마을]로 돌아오는지, 죽지 않기를 끄고 굴에서 쓰러지면 굴 밖에서 일어나는지, 다시 굴로 갈 수 있는지. 사진 `testground-home`, `testground-fallen`
9. 나가기 물음이 [시험장 나가기]이고, 나간 뒤 캐릭터 목록이 비어 있는지(새 브라우저라, 저장했다면 그 캐릭터가 있다). 사진 `testground-leave`

명령(`Client/Playtest.TestGround.cs`, 시험장 밖에서는 거절): `test`(JSON: 켜짐, 죽지 않기, 일어나는 자리, 멈춤, 칸 보임, 쪽, 답, 레벨·방어·생명력, 입은 것 `base|rarity|+n|룬 수`, 기록 수, 칸의 자리와 줄, 기록마다 who·what·kind·amount·pct·raw·armored·armor·band·bandArmor·through·zone·saved·aim·line, `dead`, `inPocket`(굴·던전 안), `fromSpawn`, 가장 가까운 보스 `boss`의 id·name·state·health·maxHealth·phase·awakening·away·lair·shifted, 이동할 수 있는 보스 `canBring`), `test level <n> [points|attack|defense]`, `test classes <id,id>`, `test gear <단계 1~5> [sword|bow|staff] [Common|Uncommon|Rare|Epic] [Low|Middle|High] [강화]`, `test piece <바탕> …`, `test bare`, `test rune <id>`, `test runes clear`, `test eat <음식>`, `test heal`, `test undying on|off`, `test rising here|off`, `test hits show|hide|clear`, `test home`, `test boss <id>`, `test revive <id>`, `test dungeon <id>`, `test field <생물군계> <구역>`, `test mob <id> [normal|leader|champion|pack]`, `test clear`, `test hold on|off`, `test panel open|close|<쪽>`. 사람에게는 맞은 무게의 손맛만 묻는다

## 시작화면·캐릭터와 월드 고르기·로딩·허브 (`title`, 2026-11-25)

`Docs/TitleRework.md` T3를 웹에서 본다. `node DevTools/WebPlaytest/sweep.js --only title,menu`(시작 흐름이 바뀌었으니 `save`·`layout`·`time`도). PC, 휴대폰 세로, 휴대폰 가로에서:

1. 시작 화면의 다섯 글자 단추(게임 시작·함께 하기·저장 데이터·설정·의견 보내기)가 화면 안에 있고 휴대폰에서 줄마다 44점인지, 1.6초 사이 두 사진이 다르고 배경 창(`title.pan`)이 움직였는지, 처음 기기에서는 흙 동굴만(`title.backdrop` 1). 사진 `title`, PC는 마우스를 올린 `title-hover`와 화살표 `title-keys`, 그리고 화살표·Enter로 [게임 시작]
2. 빈 캐릭터 목록 → [새 캐릭터] → [주사위]와 [머리 모양 ▶]가 외형(`title.look`)을 바꾸는지, PC는 [이름 칸]에 이름을 적는다. 만들던 중 [뒤로]는 "버린다"를 묻는다(`title.ask` `discard`). 사진 `title-make`
3. [만들기] → 월드 목록 → [새 월드](PC는 [시드 칸]에 12345) → [만들기] → 그 월드가 골라진 채 목록. 사진 `title-newworld`, `title-worlds`
4. [혼자 하기]를 누르자마자 로딩: 도움말·단계·막대(`loadTip`, `loadStage`, `loadFraction`), 새 캐릭터라 흙 동굴에 몬스터 없음(`loadBiome`, `loadMonsters`), 누르면 다음 도움말. 사진 `title-loading`(웹이 빨라 로딩을 놓치면 그렇다고 적는다)
5. 게임(`title-game`), 허브(`title-hub`), [나가기] → 물음(`leaveAsked`, `title-hub-ask`) → [남기]면 남고, [저장하고 나가기]면 시작 화면
6. 캐릭터 목록에 그 캐릭터가 레벨·플레이 시간·"오늘"·만든 외형으로(`title.characters`의 줄 `이름|Lv n|시간 · 오늘|외형`), 월드 목록에 "1일째"·"오늘"(`title-characters`). 줄의 [지우기]는 물음 뒤에만 지운다([남기기]면 남는다, `title-ask`)
7. PC: 설정 [움직임: 줄이기]면 시작 화면의 두 사진이 같다(`title-still`)

명령: `title [main|characters|make|worlds|newworld|together|saves|settings|keys]`(그 쪽을 연다. `make`·`newworld`는 만들기 쪽을 처음부터). 보고: `title`(`page`, `flow`, `character`, `world`, `newCharacter`, `newWorld`, `ask`, `characters`·`worlds`의 줄, `look`, `backdrop`, `pan`, `motion`), `loadTip`, `loadBiome`, `loadMonsters`, `leaveAsked`. 칸은 `이름 칸`·`월드 이름 칸`·`시드 칸`·`코드 칸`·`호스트 주소`라는 이름으로 단추 목록에 나와 진짜로 눌러 적는다(`lib.js`의 `typeInto`). 메뉴로 시작하는 점검은 모두 `lib.js`의 `startThroughMenu`(게임 시작 → 캐릭터 고르거나 만들기 → 월드 고르거나 만들기 → 혼자 하기)와 `toWorldList`를 쓴다. `solo` 명령은 그대로다(기본 외형).

사람에게 남는 것: 흐르는 배경의 빠르기와 멀미, 글자 단추의 손맛(틱 소리, 커지는 정도), 진짜 휴대폰에서 이름 칸에 글을 적는 것(화면 글쇠판), 로딩 도움말을 읽을 시간.

## 습격이 닿는 시간과 화면 가장자리의 점 (`raids`, 2026-11-25)

`Docs/BiomeRework.md` B5c를 웹에서 본다. `node DevTools/WebPlaytest/sweep.js --only raids`(감독이 바뀌었으니 `pace`도). 장면은 처음부터 `monsters hold`로 세우고(잡아 둔 동안은 습격의 시계도 선다), 짧게 지나가는 것(울음소리, 점, 화면에 들어옴, 닿음)은 올 때까지 거듭 묻는다. 먼저 `xp 3000`과 흑요석 검·갑옷. PC와 휴대폰 세로에서:

1. `goto room plain any n`(0~5)마다 `director raid`가 될 때까지
2. 울음소리(`howlsHeard`)와 화면 가장자리의 붉은 점(`raidDots`, `raidDotsShown`). 휴대폰 세로에서는 18~26칸 밖의 습격이 언제나 화면 밖이라 점이 있어야 한다. PC는 점이거나 이미 화면 안(`raidsOnScreen`). 사진 `raids-dot`
3. `monsters go` 뒤 무리가 화면에 들어오면 점이 사라지는지(`raidsOnScreen`이 는다, 사진 `raids-coming`)
4. 울음소리에서 첫 닿음까지 4~6초인지(호스트의 시계 `raidReach`, 3.5~6.5초로 본다). 사진 `raids-reached`

명령: `director`(JSON에 B5c: `raidReaches` 닿은 습격 수, `raidReach` 마지막 습격의 울음소리 → 첫 닿음 초(없으면 −1), `raidMisses` 닿지 못한 습격, `raiding` 아직 달려오는 몬스터 수, 화면의 `raidDots` 지금 그린 습격 점, `raidDotsShown` 점으로 가리킨 습격 수, `raidsOnScreen` 화면에 들어와 점이 사라진 습격 수), `director raid`.

사람에게 남는 것: 진짜 휴대폰에서 붉은 점이 한눈에 읽히는지(정예 야영지의 붉은 깃발 점과 헷갈리지 않는지), 5초가 너무 빠르거나 늦지 않은지, 달려오는 무리의 손맛과 울음소리.

## 용암 지대·공허의 심연의 몬스터와 규칙, 던전 (`b4mobs`, 2026-11-25)

`Docs/BiomeRework.md` B4b를 웹에서 본다. `node DevTools/WebPlaytest/sweep.js --only b4mobs`(그리고 던전과 무리가 바뀌었으니 `dungeon`, `packs`). 새 월드(생성기 7판)여야 용암·심연의 굴, 들판의 김 뿜는 틈과 금 간 판이 있다(6판 월드는 그대로, 던전 안에는 어느 월드나 있다). b3mobs에서 배운 대로 장면은 그 생물군계의 무리 방에서 세우고, 장면 바로 뒤에 `monsters hold`, 줄의 먼 끝은 동쪽 12칸에서 다시 보고, 짧게 지나가는 상태는 올 때까지 거듭 묻는다. 먼저 `xp 6000`. PC와 휴대폰 세로에서:

1. `b4`: 용암 문은 `ember_forge`(주인 `forge_keeper`, 빛 `#FF7A30`), 심연 문은 `broken_gate`(주인 `gate_warden`, 빛 `#6A30C0`)인지. `b1c`의 굴 목록에 용암이나 심연이 있는지
2. 용암 지대의 무리 방(`goto room pack lava n`)에서 `scene b4monsters`(바닥을 비우고 작은·중간 몸은 한 줄, L·XL은 4칸 남쪽 둘째 줄): 공허 티끌(XS)·불도롱뇽·흑요석 딱정벌레·대장간 용암 슬라임·심연 추적자(새 그림)·공허의 눈·별빛 슬라임·그림자 추적자(M)·용암 투석꾼·분열체(L)·잿불 대장장이·공허의 문지기(XL)가 제 크기 폭으로 그려지는지. 사진 `b4mobs-lineup`
3. `scene vents`(북쪽 3칸에 틈 셋, 가운데가 곧바로 쉭): 예고가 보이는지(`ventsShown`, 사진 `b4mobs-vent-hiss`), 분출하는지(`ventsBurst`, 화면 `burstsShown`, 사진 `b4mobs-vent-burst`)
4. 심연의 무리 방에서 `scene platewalk; face off`(플레이어 한 칸 앞부터 동쪽 6칸 판, 휴대폰 스틱이 움직이기 시작하기 전에 발밑 판이 꺼지지 않게): 동쪽으로 걸어 건너면 꺼지지 않는지(`platesBroken` 0), 다시 `scene plates`로 서 있으면 판이 갈라지고(`cracksShown`, `stood`, 사진 `b4mobs-plate-crack`) 꺼져 떨어지는지(`plateFalls`, `fallsShown`, `holes`, 밑이 판이 아니고 생명력이 줄었는지, 사진 `b4mobs-plate-fall`). 심연에서 빛이 줄었는지(`abyssLightsDimmed`)
5. `scene splitter; attack on 1 0`(동쪽 2칸 생명력 20의 분열체): 공허 조각으로 갈라지는지. 사진 `b4mobs-splitter`
6. `goto gate ember_forge`, `goto gate broken_gate`마다: 문 방 사진(`b4mobs-<id>-gate`), [잿불 대장간 들어가기]·[깨진 문 너머 들어가기]를 진짜 클릭·탭으로, `goto droom C`에서 큰 몸(L)과 김 뿜는 틈·금 간 판이 있는지(사진 `b4mobs-<id>-pack`), `goto droom B`의 주인이 잿불 대장장이·공허의 문지기 그 자신인지(사진 `b4mobs-<id>-master`)

명령: `scene b4monsters|vents|plates|platewalk|splitter`, `b4`(JSON: 24칸 안의 몬스터마다 종·크기·생명력·상태·잠듦·정예·그려진 폭, 밑의 칸과 생명력, 9칸 안의 틈·판·구멍 수, 호스트의 분출·화상·꺼진 판·떨어짐, 밑의 판에 선 초, 화면의 예고·분출·꺼짐·떨어짐·판 돌아옴·갈라짐 수, 심연에서 줄인 빛 수, 생성기 판, 용암·심연 문의 던전).

사람에게 남는 것: 김 뿜는 틈의 쉭 소리와 박자가 읽히는지(휴대폰 세로에서 붉은 테가 보이는지), 판 위에서 1초가 억울하지 않은지, 떨어질 때의 손맛, 심연이 너무 어둡지 않은지, 대장간·깨진 문 너머 한 판의 길이.

## 수정 동굴·지하 호수의 몬스터와 규칙, 던전 (`b3mobs`, 2026-11-25)

`Docs/BiomeRework.md` B3b를 웹에서 본다. `node DevTools/WebPlaytest/sweep.js --only b3mobs`(그리고 던전과 무리가 바뀌었으니 `dungeon`, `packs`). 새 월드(생성기 6판)여야 수정·호수의 굴과 얕은 물이 있다(5판 월드는 그대로). b2mobs에서 배운 대로 장면은 그 생물군계의 무리 방에서 세우고, 줄의 먼 끝은 가운데에서 다시 보고, 짧게 지나가는 상태는 올 때까지 거듭 묻는다. 먼저 `xp 3000`. PC와 휴대폰 세로에서:

1. `b3`: 수정 동굴 문은 `geode_heart`(주인 `geode_golem`, 빛 `#FF8AD8`), 지하 호수 문은 `sunken_aqueduct`(주인 `moss_turtle`, 빛 `#70E6D8`)인지. `b1c`의 굴 목록에 수정이나 호수가 있는지
2. 수정 동굴의 무리 방(`goto room pack crystal n`)에서 `scene b3monsters`: 수정 가시 버섯(S)·프리즘 정령(S)·물살 정령 무리장(S)·결정 흉내쟁이(M)·촉수(M)·진흙 슬라임(M)·수정 거북(L)·큰 게(L)·정동 골렘(XL)·이끼등 거북(XL)이 제 크기 폭으로 그려지는지. 안 그려진 종은 동쪽 11칸에서 다시 본다. 사진 `b3mobs-lineup`
3. `scene glance; equip copper_bow; attack on 1 0`(동쪽 4칸 수정 첨탑 기둥): 5초까지 화살이 튕겼는지(`shotsGlanced`, 화면 `glancesShown`). 사진 `b3mobs-glance`
4. `scene reflect; attack on 1 0`(동쪽 5칸 수정 거북이 플레이어를 보고 멈춤): 등껍질이 화살을 되돌렸는지(`shotsReflected`, 화면 `reflectsShown`). 사진 `b3mobs-reflect`
5. `scene prism`(북쪽 3칸 첨탑 줄, 6칸 프리즘 정령이 곧바로 쏜다): 4초까지 빛이 셋으로 갈라졌는지(`refractsShown`). 사진 `b3mobs-prism`
6. `scene mimics`(동쪽 4칸 수정 박쥐, 7칸 흉내쟁이 둘, 한 무리, 풀어 둠): 박쥐가 쫓아와도 흉내쟁이 둘이 `dormant`인지(사진 `b3mobs-mimics`), `goto 6 0`으로 다가가면 둘 다 깨는지(4초까지, 사진 `b3mobs-mimics-awake`)
7. 지하 호수의 무리 방(넷까지)에서 `scene tentacles`(동쪽 5칸 물길, 양옆 얕은 물, 가까운 얕은 물에 촉수, 풀어 둠): 촉수가 `underWater`이고 화면이 물결을 그리는지(`ripplesShown`, 사진 `b3mobs-tentacle`), 2.5초 뒤에도 물가(`byWater`)인지(사진 `b3mobs-tentacle-up`)
8. `scene shallows; face off`(플레이어 칸부터 동쪽 8칸 얕은 물): 밑이 `ShallowWater`이고 `groundSpeed` 0.7인지, 동쪽으로 걸으면(PC `d`, 휴대폰 왼쪽 스틱 끌기) 물보라가 나는지(`splashesShown`). 사진 `b3mobs-shallows`
9. `goto gate geode_heart`, `goto gate sunken_aqueduct`마다: 문 방 사진(`b3mobs-<id>-gate`), [정동 속 들어가기]·[잠긴 수로 들어가기]를 진짜 클릭·탭으로, `goto droom C`에 큰 몸(L)이 있는지(사진 `b3mobs-<id>-pack`), `goto droom B`의 주인이 "정동 골렘"·"이끼등 거북"(사진 `b3mobs-<id>-master`), [던전 나가기]

명령: `scene b3monsters|glance|reflect|prism|mimics|tentacles|shallows`, `b3`(JSON: 24칸 안의 몬스터마다 종·크기·생명력·상태·땅속인지·물속인지(`underWater`)·물가인지(`byWater`)·잠들었는지(`dormant`, 흉내쟁이 포함)·정예·그린 픽셀, 선 곳의 생물군계·칸·걷는 빠르기, 호스트에서 튕긴·되돌린 탄 수, 화면의 튕김·되돌림·갈라짐·물결·물보라 수, 생성기 판, 수정·호수 문이 가는 던전과 주인·빛 색).

사람에게 남는 것: 화살이 첨탑에서 돌아오는 손맛, 수정 거북을 옆으로 돌아 치는 맛, 흉내쟁이가 깨는 순간이 억울하지 않은지(받침의 희미한 두 눈이 휴대폰에서 보이는지), 촉수의 물결이 "물속에 무언가"로 읽히는지, 얕은 물을 걷는 느낌과 물소리, 정동 속·잠긴 수로 한 판의 길이.

## 얼음 동굴·모래 동굴의 몬스터와 규칙, 던전 (`b2mobs`, 2026-11-24)

`Docs/BiomeRework.md` B2b를 웹에서 본다. `node DevTools/WebPlaytest/sweep.js --only b2mobs`(그리고 던전과 무리가 바뀌었으니 `dungeon`, `packs`). 새 월드(생성기 5판)여야 얼음·모래의 굴이 있다(4판 월드는 그대로). 감독이 레벨 5 아래를 건드리지 않으므로 먼저 `xp 3000`. PC와 휴대폰 세로에서:

1. `b2`: 얼음 동굴 문은 `frozen_crypt`(주인 `frost_mammoth`, 빛 `#A8DCFF`), 모래 동굴 문은 `buried_temple`(주인 `temple_guardian`, 빛 `#FFD28A`)인지. `b1c`의 굴 목록에 얼음이나 모래가 있는지
2. 가까운 무리 방에서 `scene b2monsters`: 자폭 풍뎅이(S)·서리 정령 군주(S)·서리 늑대(M)·서리 딱정벌레(M)·사암 딱정벌레(M)·전갈 여왕(M)·눈 거인(L)·큰 모래 지렁이(L)·서리 매머드(XL)·신전 수호 석상(XL)이 제 크기 폭으로 그려지는지(`b2`의 `pixels`). 줄의 끝(동쪽 20칸쯤)은 호스트가 보내는 거리(22칸) 밖일 수 있어, 아직 안 그려진 종은 동쪽 11칸에서 다시 본다. 사진 `b2mobs-lineup`
3. `goto biome ice` → `scene iceslide`(서쪽 4칸 벽까지 얼음, 동쪽 3칸 서리 늑대가 바로 달려든다): 곧바로 4초까지 물어 늑대가 `Stagger`가 되는지(지나온 상태를 함께 적는다. 휴대폰은 사진이 느려 그 뒤에 물으면 비틀거림이 끝나 있었다). 사진 `b2mobs-iceslide`
4. `scene icicles`(플레이어 위와 동쪽 1.5칸에 고드름): 0.35초에 그늘 둘(`icicles`, 화면 `iciclesShown`), 사진 `b2mobs-icicles`. 0.9초 뒤 떨어졌는지(`iciclesFallen`), 사진 `b2mobs-icicles-fall`
5. 모래 동굴의 무리 방(`goto room pack sand n`, 선 곳이 모래 동굴일 때까지 넷) → `scene sandfall; monsters hold`(동쪽 5칸 전갈, 8칸 큰 모래 지렁이): 묻힌 것 위에 모래가 흐르는지(`underSand`, 화면 `sandFallsShown`, 4초까지 기다림). `goto biome sand`는 모래 동굴의 시작 지점 쪽 가장자리라 동쪽 몬스터가 다른 생물군계 바닥에 섰다(2026-11-24). 사진 `b2mobs-sandfall`
6. 가까운 무리 방(둘이 다 설 때까지 여섯 곳)에서 `scene dormant`(동쪽 7칸 신전 수호 석상, 서쪽 7칸 서리 매머드, 풀어 둠): 둘 다 `dormant`인지. 사진 `b2mobs-dormant`
7. `goto gate frozen_crypt`, `goto gate buried_temple`마다: 문 방 사진(`b2mobs-<id>-gate`), [얼어붙은 묘 들어가기]·[묻힌 신전 들어가기]를 진짜 클릭·탭으로, `goto droom C`에 큰 몸(L)이 있는지(사진 `b2mobs-<id>-pack`), `goto droom B`의 주인이 "서리 매머드"·"신전 수호 석상"(대장이 붙지 않는다, 사진 `b2mobs-<id>-master`), [던전 나가기]

명령: `scene b2monsters|iceslide|icicles|sandfall|dormant`, `b2`(JSON: 24칸 안의 몬스터마다 종·크기·생명력·상태·땅속인지(`buried`)·모래가 흐르는지(`underSand`)·잠들었는지(`dormant`)·그린 픽셀, 둘레의 고드름(자리·반지름·남은 초), 선 곳의 생물군계, 고드름이 떨어질 자리인지(`underIcicles`), 떨어진 고드름 수, 화면의 모래 줄기·고드름 수, 얼음·모래 문이 가는 던전과 주인·빛 색).

사람에게 남는 것: 늑대가 얼음에서 미끄러져 벽에 박히는 손맛, 고드름 그늘이 휴대폰에서 읽히고 억울하지 않은지, 모래 줄기가 "묻힌 것"으로 읽히는지, 석상·얼음 속 매머드가 깨는 순간, 묘·신전 한 판의 길이.

## 지하실·갱도·굴·부수기 (`b1c`, 2026-11-24)

`Docs/BiomeRework.md` B1c를 웹에서 본다. `node DevTools/WebPlaytest/sweep.js --only b1c`(그리고 던전이 바뀌었으니 `dungeon`, 함정 방의 창살이 바뀌었으니 `pace`). 새 월드(생성기 4판)여야 뚜껑 문과 굴이 있다(3판 월드는 그대로). PC와 휴대폰 세로에서:

1. `b1c`: 흙 동굴 문은 `abandoned_mine`(주인 `slime_mother`, 빛 `#FFB060`), 버섯 숲 문은 `spore_depths`(주인 `mycelium_mother`, 빛 `#A8F06A`)인지, 뚜껑 문(`cellars`)과 굴(`lairs`)이 있는지
2. `scene cellar`(가장 가까운 뚜껑 문 남쪽, 몬스터 멈춤): 호스트와 화면의 칸이 `Trapdoor`이고 문 위 단추가 "잠긴 뚜껑 문 · …"인지. 사진 `b1c-trapdoor`
3. `monsters go` → `b1c fell`(그 야영지의 정예를 쓰러뜨림): 4초 안에 호스트와 화면의 칸이 `OpenTrapdoor`인지. 사진 `b1c-trapdoor-open`. [○○의 지하실 들어가기]를 진짜 클릭·탭으로 누르고, 들어와서 던전이 `cellar`이고 이름 띠에 "지하실"이 있는지. 사진 `b1c-cellar`. [던전 나가기]
4. `goto gate abandoned_mine`: 갱도의 문 방(호박색 불). 사진 `b1c-mine-gate`. [버려진 갱도 들어가기]를 누르고 그래프(`K`, `M`)를 본다. `goto droom C`: 무리 다섯 이상과 큰 몸(L) 하나(`b1`의 `size`). 사진 `b1c-mine-pack`. `goto droom B`: 주인이 "어미 슬라임"(대장이 붙지 않는다). 사진 `b1c-mine-master`
5. `goto lair 0`: 굴의 중간 보스가 깨어 제 이름으로 서 있는지. 사진 `b1c-lair`
6. 흙 동굴 무리 방에서 `scene smash`(동쪽 3칸 석순, 6칸 큰 딱정벌레가 바로 들이받는다): 부술 수 있는 소품 수(`smashable`)가 줄었는지. 사진 `b1c-smash`

명령: `b1c`(JSON: 가장 가까운 뚜껑 문의 번호·호스트와 화면의 칸·열렸는지·지하실 이름·야영지에 남은 정예, 문 곁(`gateNear`·`clientGateNear`), 굴마다 생물군계·중간 보스·깨었는지·이름·생명력, 문마다 가는 던전·주인·빛 색, 둘레의 석순·갱목 버팀목 수 `smashable`), `b1c fell`, `goto trapdoor [n]`, `goto lair [n]`, `goto gate <던전 id>`(그 던전으로 가는 가장 가까운 문), `scene cellar|smash`. `goto gate [n]`·`scene dungeon`·`dungeon open`은 뚜껑 문을 빼고 고른다.

사람에게 남는 것: 지하실·갱도의 한 판 길이와 손맛, 어미 슬라임·균사 어미와 싸우는 손맛, 문 방의 호박색·연두 불이 읽히는지, 굴의 중간 보스가 들판에서 너무 세지 않은지, 석순이 부서지는 소리와 흔들림.

사람이 로컬에서 직접 해 보며 보던 확인을 클라우드 세션이 먼저 한다(사용자 요청, 2026-11-04: "내가 테스트 요청하면 원래 로컬에서 내가 확인해야 하는 부분을 최대한 너가 테스트"). 클라우드 컨테이너의 헤드리스 Chromium으로 GitHub Pages의 웹 데모를 띄우고, 실제 키보드·마우스와 터치로 조작하고, 화면을 찍어 클라우드가 본다. Unity가 없어도 된다. WebGL은 SwiftShader(소프트웨어)로 그려서 초당 20프레임쯤 나온다.

## 돌리는 법

```
# 배포된 웹 데모로 지금 바로
node DevTools/WebPlaytest/playtest.js

# 방금 푸시한 것이 배포될 때까지(웹 데모 빌드는 15분쯤) 기다렸다가
node DevTools/WebPlaytest/playtest.js --wait

# 화면 하나만: pc, phone(휴대폰 세로 390×844), phone-wide(가로 844×390)
node DevTools/WebPlaytest/playtest.js --profiles phone

# 전체 점검: LOCAL_TASKS.md의 사람 확인을 차례로(30~40분)
node DevTools/WebPlaytest/sweep.js --wait

# 전체 점검의 일부만
node DevTools/WebPlaytest/sweep.js --only menu,npc,touch
```

**언제 무엇을 돌리나**(사용자 결정, 2026-11-09): 전체 점검은 사람이 요청할 때만. 평소 배포 뒤에는 그 커밋이 넣거나 바꾼 기능의 구역만 `--only`로 돌리고, 그 구역의 실패와 사진만 본다. 새 기능에 맞는 구역이 없으면 구역을 더한다.

전체 점검(`sweep.js`)의 부분: `elements`(2027-01-02, `Docs/ElementRework.md` 4.3절: 모르는 약점의 물음표, 맞힌 뒤의 ▲▼ 숫자와 약점 아이콘, 보스 막대의 속성 카드를 모를 때와 쓰러뜨린 뒤. 명령 `element <속성> <피해> [boss]`. 사진 `elements-*`), `bosswords`(2026-12-29, 말하는 보스 열하나의 모든 대사가 목표·미니맵 줄·체력 막대·이름 카드·모든 단추에 가리지 않고 큰 글자로 다 드는지. 휴대폰 세로·가로 크기 둘씩과 작은 PC 창), `wordsclear`(2026-12-29, 내 필살기 이름·보스 필살기 이름 글자·뱃속 안내·주민의 한마디·혼잣말도 가리지 않는지. 휴대폰 가로 둘), `bosscard`(2026-12-29, 모든 보스의 이름 카드가 체력 막대·목표·미니맵 줄·시각과 장소 글·배너·보스의 말·단추 어디에도 가리지 않는지와, 막대의 글이 "페이즈"·"권장 Lv 27" 가운데서 나뉘지 않는지. 휴대폰 세로·가로와 작은 PC 창), `classfx`(2026-12-27, 열여섯 직업의 새 모션·이펙트: 모든 기술을 실제로 쓰고, 이펙트를 켰을 때와 껐을 때의 프레임을 견주고, 필살기 넷을 겹치고, 보스 예고 위에 필살기를 놓아 예고가 몇 % 남는지 잰다. `CLASSFX=직업,직업`, `CLASSFXPARTS=cast,party,warn`), `finishersongs`(2026-12-27, 모든 보스의 모든 필살기에서 이름부터 마지막 착지까지 보스 곡이 바뀌거나 다시 시작하거나 작아지지 않는지. 사진 없음, `FINISHERS=boss,boss`. 상태의 `music`·`musicClip`·`musicTurns`(클립이 바뀐 횟수)·`musicPlace`·`musicLength`(반복 안의 자리와 길이, 초)·`musicVolume`(지금 실제 크기), 명령 `sounds made|recorded`), `sidequests`(2026-12-27, 맨 위 "장마다의 곁이야기"), `talkbox`(2026-12-27, "대화 창"), `cluesall`·`cluesasked`(2026-12-27, 나머지 보스 스물의 단서), `clues`(2026-12-26, 아래 "보스를 불러내는 단서"), `apostlestory`(2026-12-26, 이야기 63·64단계: 에일라의 말을 듣기 전 사도의 문이 닫혀 있고 들은 뒤 열리는지, 할 일과 [일지], 석등 여섯, 처치 뒤 64단계와 이야기의 끝. PC와 휴대폰. PC에서는 32·42·46·59단계의 갈래 대사도), `hydra`(2026-12-26, 검은 히드라: 등장·공격마다 예고와 터짐·머리 막대와 남은 시간·머리를 베어 하나씩 다시 나는지·필살기 둘), `dragon`(2026-12-26, 붉은 별의 용: 등장·공격마다 예고와 터짐·부위 막대·부위를 부숴 2·3페이즈로·필살기 둘. 상태의 `dragon`(`drawn`·`does`·`parts`·`breaks`·`bars`·`awakening`), 명령 `boss <id> breakpart <0~8>`), `fxink`(2026-12-26, 내·동료 이펙트 투명도 `Docs/SkillEffects.md`: 보스 예고 위에 큰 스킬을 겹쳐 내 것·동료 것을 투명도 0·70·100%로 찍고, 플레이어 조각은 옅어지고 보스 조각은 그대로인지, 투명도 100%에서 결계·샘·소환수가 남는지, 게임 안 [설정]의 두 단추와 새로 고침 뒤 유지. PC와 휴대폰 세로, 가로는 `--profile phone-wide`), `endings`(2026-12-23, 엔딩 넷: 답 넷과 닫힌 답의 까닭·장면이 저절로 나와 그림이 차례로 바뀜·대사·마무리 글·59단계로·되풀이 없음·균열의 기억에서 다시 고르기·건너뛰기. PC와 휴대폰 세로·가로. 상태의 `ending`(예: `55:gate`)·`endingsSeen`·`endingNow`, 명령 `journey <단계> 9=1,25=3`·`answer <n>`·`memory`·`skiptalk`), `shadow`(2026-12-22, 옛 마왕: 기억 셋 만지기·등장·공격마다 예고와 터짐·페이즈마다 바뀌는 홀·루의 모습을 때려 회복시키기·늦게 따라오는 그림자·지난 걸음의 불·밤과 등불·쓰러짐. PC와 휴대폰 세로·가로. 상태의 `shadow`, 명령 `boss <id> strike [피해]`), `apostle`(2026-12-22, 검은 날개의 사도: 잠든 석상·석등 여섯 차례대로·등장·공격마다 예고와 터짐·날개 막기 되치기·깃의 벽·석등 꺼짐·쓰러짐·각성 골라 부르기. PC와 휴대폰 세로·가로. 상태의 `apostle`, 명령은 `goto boss <id>`·`boss <id> strike`), `swarm`(2026-12-22, 역병 군단장: 누운 갑옷·쥐가 모여 일어서는 등장·공격마다 예고와 터짐·썩는 바닥과 더미 깨서 낫게 하기·쥐 떼 셋(가짜 투구)·하나 부수기와 모두 부수기·깃발 셋과 하나 부수기·갓 위의 물결 틈·쓰러짐. PC와 휴대폰 세로·가로. 상태의 `swarm`, 명령 `boss <id> breakrats [n]`·`breaknests [n]`·`breakbanner`), `devourer`(2026-12-22, 2026-12-23 다시 만듦, 공허의 포식자: 잠긴 모습·등불 다섯·등장·부위 넷·바닥의 구멍과 배의 빛·빛을 끄면 구멍이 메워지는지·공격마다 예고와 터짐과 고유 그림·삼켜진 화면과 두드려 나오기·섬 무너짐·빛 셋을 끄면 드러눕는지·쓰러짐·각성 단계 골라 부르기. PC와 휴대폰 세로·가로. 상태의 `whale`(`holes`·`lights`·`filled`·`spewed`), 명령 `goto isle <n>`·`goto whale`·`boss <id> breaklights [n]`, `boss void_devourer far`(플레이어 반대편 공허로 옮긴다: 멀어도 몸과 막대가 남는지)), `echo`(2026-12-22, 용사 카일: 낮과 새벽·허수아비 넷 베기·등장·공격마다 예고와 터짐·메아리 이름·검은 잔상·허수아비 두 동강·붉은 하늘·무릎 꿇기·버릇 빛이 구른 쪽으로 도는지·버릇 자리를 베는지·되받아 베기. PC와 휴대폰 세로·가로. 상태의 `echo`(`habit` 1 카일 쪽·2 뒤·3 왼쪽·4 오른쪽), 명령 `boss <id> echoes`), `dial`(2026-12-22, 왕국 거신: 잠든 모습·사슬 끊기·등장·바늘 둘과 셋·숫자 판으로 멈추기·도는 고리·공격마다 예고와 터짐·페이즈·쓰러짐. PC와 휴대폰 세로·가로. 상태의 `dial`, 명령 `goto holdplate <n>`·`goto ring`), `twins`(2026-12-22, 쌍둥이 보스: 잠든 모습·등장·체력 막대 둘·페이즈·벽 깨짐·공격마다 예고와 터짐·줄·쓰러짐과 되살리기·함께 쓰러짐. PC와 휴대폰 세로·가로. 보고의 `ui.twinBars`·`twins`), `bossplain`(2026-12-03, 보스 평타 경고: 열두 보스의 필살기가 아닌 공격을 하나씩 시켜 예고 중 `bossTell`(화면의 전조 빛)이 켜지고, 예전에 표시가 없던 평타(수호자 휩쓸기 등 여덟)는 바닥 표시도 뜨는지. 휴대폰은 동굴 수호자. 공격마다 `boss <id> join`으로 밀려났던 플레이어를 다시 싸움 명단에 넣는다. 보고의 `bossPlain`·`bossTell`), `ultimate`(2026-11-30, 필살기 칸 W0b: 전사가 대지 가르기를 배워 PC는 T, 휴대폰은 스킬 위 큰 단추로 쓰고, 컷신 단계 in·hold·out과 이름, 1초쯤에 끝나고 시야가 돌아오는지, 긴 대기, 대기 중 다시 못 씀. 상태 보고의 `ultimate`·`ultimateTicks`·`guarded`·`cutIn`·`cutIns`·`zoom`), `menu`(메뉴 단추, 설정, 메뉴에는 클래스 단추가 없고 "게임 안에서 고른다", 키 바꾸기, 온라인, 진짜 클릭으로 시작한 뒤 첫 Tab), `time`(메뉴의 [하루 길이], 40분 월드의 시계 빠르기), `basics`(첫 화면, 퀵슬롯, 지도, 캐기, 목표, 놓기, 제작과 [만들 수 있는 것만], 상자, [상자에 넣기]와 잠금, 횃불), `bag`(드랍, 가방 격자에서 칸 고르기, 레벨 제한, 장착, [정렬], 룬, 버리기, 회복, 쓰러짐), `combat`(슬라임, 몬스터 열세 종류, 활·지팡이, 스킬 넷, 원소), `bosses`(보스 여덟의 등장·페이즈·처치·드랍, 아레나를 떠나면 되돌아감), `samurai`(2026-11-12, 벚꽃 검귀 시구레의 발도 아홉 가지: 거합 자세 동안 바닥 표시가 보이는지, 오의에만 경고 표지, 전조와 발도 순간 사진, 2페이즈), `knight`(2026-11-12, 흑철 기사 발두인의 공격 아홉 가지: 긴 전조 동안 바닥 표시가 보이는지, 도약 내려찍기와 심판의 일격에만 경고 표지, 전조와 내려친 순간 사진, 2페이즈), `general`(2026-11-27, 미쳐 버린 장군 모르그: 무릎 꿇은 입장, 여덟 공격의 전조와 떨어진 순간, 경고는 불화살 일제 사격만, 2·3페이즈), `warden`(2026-11-26, 동굴 수호자: 잠든 바위 더미의 입장과 이름 카드, 공격 열 가지(돌 파편 빼고) 전조 동안 바닥 표시가 보이는지, 천장 붕괴에만 경고 표지, 전조와 떨어진 순간 사진, 2·3페이즈), `spider`(2026-11-13, 실 잣는 어미 아라네의 공격 열 가지: 독니만 바닥 표시가 없는지, 실 타고 내려찍기·여덟 다리·그물 폭발에만 경고 표지, 그물 폭발은 거미줄을 먼저 깔고 지우지 않은 채 불러 거미줄마다 표시가 뜨고 터진 뒤 사라지는지, 전조와 터진 순간 사진, 거미줄·독 웅덩이가 바닥에 남는지와 거미줄에 서면 묶이는지(`goto pool`, 상태 보고의 `pools`·`poolsShown`·`snared`), 2·3페이즈, 쓰러지는 모습), `arenas`(2026-11-17, 보스 열둘의 아레나를 보스를 재워 둔 채 한 장씩 찍고 종류와 꾸밈 칸을 확인, 그룸·아라네·시구레·발두인의 입장을 잠든 모습·처음·중간·절정·끝에서 찍고 걸린 시간과 입장 중 공격 없음과 이름 카드를 확인, 다시 볼 때의 짧은 입장, 공통 연출, 휴대폰 세로·가로와 작은 창에서 긴 이름의 카드가 너비에 들어가는지. 명령 `bosses hold|wake`, `goto arena <보스>`, `boss <id> sleep|enter [again]`, 보고의 `arena`·`arenaDressing`·`entrance`·`entranceFits`), `veineater`(2026-11-12, 광맥 포식자 그룸의 공격 열 가지를 하나씩: 전조와 터진 뒤 사진, 경고 없는 공격은 바닥 표시·경고 표지가 보이지 않고 강한 공격은 둘 다 보이는지, 2·3페이즈. 상태 보고의 `marksShown`·`warningSign`), `world`(생물군계, 용암, 곡괭이 단계, 시간대의 빛), `farm`(심기, 물, 밭, 비료, 생물군계 작물, 스프링클러, 거두기), `life`(낚시 게이지, 술통, 닭장, 통발, 침대와 잠, 귀환), `npc`(상인의 사기·팔기·하루 한도·선물·부탁, 목표 목록의 부탁, [이야기] 1단계, [일지]·[캐릭터] 탭, 연금술사, 대장장이, 어부), `factory`(채굴기에서 상자까지, 전력, 기계 끄기, 거름망, 전기로, 조립기, 생산 통계), `gear`(모루, 특성, [스킬] 탭의 배우기·올리기·레벨 제한·되돌리기·[변형](결정 끼우고 빼기), 칸 순서, 클래스 바꾸기), `skills`(궁수·소환사·폭풍술사의 스킬 여섯을 하나씩 쓰고 사진, 스킬 아이콘), `skillfx`(2026-11-21, `Docs/SkillEffects.md`: 다섯 클래스의 스킬 서른 가지를 야생에서 슬라임에게 하나씩 쓰고 모으기·터짐·흩어짐을 `fxhold`로 멈춰 한 장씩, 투사체는 `speed 0`으로 날아가는 중을 한 장, 버프는 도는 동안의 표시 한 장, 클래스 첫 스킬은 `feel skillfx off`의 전 모습도 한 장. 이펙트가 그려지는지(`skillFx`·`skillFxPieces`), 날아가는 투사체가 스킬의 모습으로 그려지는지(`skillShots`), 닿은 곳의 이펙트, 끝난 뒤 남지 않는지를 확인한다. 헤드리스 브라우저는 녹화 중 화면이 호스트보다 1초까지 늦으므로 정해진 시간만큼 기다리지 않고 상태를 50ms마다 물어 기다린다(버프 표시는 1초 동안의 최대 조각 수). 휴대폰 세로에서 전사·화염 마법사·폭풍술사의 가장 넓은 스킬과 첫 스킬. 명령 `fxhold <초>|off`), `hazards`(보스 예고 도형 여섯을 20%·60%·깜빡임에서, 같은 모양의 착지·파편·바닥 흔적, 남은 예고를 먼지가 가리지 않는지, 조각 72·흔적 24 한도, 휴대폰 세로. 명령 `warn <circle|share|ring|cone|line|path> <dx> <dy> <크기> <너비> <각도> <찬 정도>`, `warn land [n]`, `warn clear`), `mobwarn`(2026-11-27, E5: 결정 사수의 부채·포자 주머니·매머드의 짓밟기 돌진·주술사의 불 벽을 플레이어 둘레에서 한꺼번에 예고시켜 도형 그림 `mobWarnsShown`·조준선 `aimDots`·조각 한도를 보고, 탄이 원소 그림으로 나는지, 돌진의 먼지 `mobRushes`, 남은 웅덩이·불 벽 `mobPoolsShown`과 바닥 빛 12개 이하. 사진 `mobwarn-together`·`-shots`·`-rush`·`-pools`·`-phone`), `layers`(2026-11-27, E4: 명령 `castfx <스킬> <dx> <dy> <반지름> [각도]`로 서리 고리·천둥·화염 고리·회전베기·대지 강타·정령 폭발을 나란히 놓고 `fxhold` 0.06·0.2·0.45·0.75초에서 한 장씩, 화면 조각 420과 바닥 빛 12 이하인지, 진짜 유성이 그림자 위로 내려오고 화염구가 혜성으로 날며 바닥을 밝히는지, 휴대폰 세로 한 장), `blast`(2026-11-27, E3: 명령 `blast <스킬> <dx> <dy> <반지름>`으로 화염구·유성의 착지를 나란히 놓고 `fxhold` 0.03·0.12·0.26·0.5·1.0초에서 한 장씩, 조각 한도와 바닥 빛 `skillFxLights`가 폭발당 3·화면 12 이하인지, 진짜 화염구가 새 폭발로 터지는지, 휴대폰 세로 한 장), `shots`(2026-11-27, E2: 적의 탄 원소 아홉을 예고 위에 걸어 놓고 플레이어 구슬과 나란히 한 장, 사라진 자리의 고리·파편을 `fxhold 0.07`로 한 장, 조준선 두 묶음, 동굴 수호자·용암 거인·공허의 군주의 실제 사격이 원소 그림으로 나는지(`enemyShots`)와 사라질 때의 고리(`shotEnds`), 그룸의 바위 던지기 예고의 조준선(`aimDots`)과 바위가 제 그림 그대로인지, 휴대폰 세로. 명령 `shots <원소 0..8|-1 플레이어> <dx> <dy> <각도> <수> <펼침> [반지름]`, `shots aim <dx> <dy> <각도> <수> <펼침> <찬 정도>`, `shots clear`), `monsterfx`(2026-11-21, 2b-2에서 2026-11-22에 넓힘, `Docs/Combat.md` 몬스터의 공격 시트: 일반 몬스터 열아홉 종의 공격 서른여덟 가지를 야생에서 하나씩. `monsters hold`로 스스로는 공격하지 않게 하고 `mob <id> use <공격>`으로 시킨다. 예고는 `speed 0`으로 호스트를 멈춰 한 장, 터지는 순간은 `fxhold 0.06`, 흩어짐은 `fxhold 0.3`으로 한 장씩. 예고가 시작되는지, 호스트에 장판이 있고 화면에 표시와 조각이 그려지는지(`mobHazards`·`mobMarksShown`·`mobFxPieces`. 몬스터에게서 시작하는 공격의 표시는 화면이 상태로 만든다), 터지고 사라지는지, 끝난 뒤 남지 않는지, 서리 고리에 묶이는지, 구슬이 그 몬스터의 모습으로 그려지고 돌아가 사라지는지(`mobShots`), 점멸로 자리가 바뀌는지를 본다. 2b-2에 더한 것: 터짐은 한 번 읽지 않고 지금까지 보인 터짐 수(`mobBlows`, 줄지 않는 수)가 늘었는지를 3초 동안 본다(녹화 중 화면이 1초까지 늦어 슬라임 깨물기의 터짐을 한 번 읽기로 놓쳤다). 바닥에 남는 것(포자·얼음·불·모래)이 그려지고 시간이 지나면 사라지는지(`mobPools`·`mobPoolsShown`), 땅속에 있을 때 흙무더기로 보이는지(`mobBuried`·`mobMounds`, 사진 하나 더), 이어지는 공격(그림자 걸음 → 어둠 베기, 집게 잡기 → 꼬리 독침)이 쉬지 않고 이어지는지, 독침에 독이 걸리는지(`poisoned`), 서 있으면 맞는지, 불 박쥐의 자폭이 터지고 사라지는지(`explosions`, `mob fire_bat low 0.2`로 생명력을 낮춰서), 치유와 북돋기가 이루어지는지(동료를 하나 놓고 다치게 해서). 끈 모습(`feel monsterfx off`) 한 장, 구역 2 슬라임의 갈라짐(`mob slime kill 2`), 딱정벌레 등딱지에 막힌 순간과 그 숫자가 회색인지(`guardedNumbers`. 멈춰 둔 몬스터는 만들어진 쪽을 보므로 `mob <id> face`로 플레이어를 보게 한 뒤), 얼음 슬라임의 파편과 화염으로 녹으면 파편이 없는지(`mob ice_slime melt`), 붙어 선 마족 병사 사이의 이음줄(`mobLinks`), 휴대폰 세로에서 서리 고리·중력 우물·어둠 베기·룬 덫), `map`(2026-11-21, `Docs/WorldRework.md` 1단계: PC와 휴대폰 세로에서 새 월드가 생성기 2판인지, 역할마다 방이 있고 조각 낀 방이 300개 넘는지(`rooms`), 시작 지점에서 가장 가까운 무리 방으로 게임의 길찾기(`nav at`)를 따라 진짜 키보드·스틱으로 걸어 닿거나 20칸 넘게 다가가는지, 전체 지도 사진, 역할 열여섯 방마다 시작 지점에서 걸어서 닿는 걸음 수(`room <역할> <생물군계>`의 `steps`)와 조각, 숨은 방·자물쇠 방의 안쪽이 닫혀 있는지(`shut`), `goto room`으로 가서 한 장씩, 생물군계 여덟 곳 한 장씩, 얼음 장면(`scene ice`)에서 손을 뗀 뒤에도 미끄러지다 서는지(상태 보고의 `slide`·`underfoot`, 그리고 손을 뗀 뒤 게임이 잰 거리 `coast`. `ground`는 발소리의 바닥 종류다), 모래늪 장면에서 같은 시간에 바닥의 80% 아래로 가는지), `packs`(2026-11-22, `Docs/WorldRework.md` 묶음 2-1: PC와 휴대폰 세로에서 가까운 무리 방·버섯 숲·얼음 동굴·모래 동굴의 무리 방에 가서 무리가 넷 넘게 방 안에(작은 미로 방은 그 둘레 4칸까지, `World.InPackRoom`) 서는지와 몬스터 수가 상한 안인지(`packs`), 가장 가까운 무리의 바깥쪽에 서서(`goto pack`) `monsters go`로 놓아 주면 무리가 함께 쫓아오는지(제 시야 밖의 몬스터 수 `unseen`)와 머리 위 느낌표(`alertsShown`), 알아차린 순간과 싸우는 중 사진. 묶음 2-2에서 더함: 가까운 정예 야영지에 정예가 서는지와 그 이름표가 화면 너비 안인지(`elites`의 `tagsShown`·`tagWidest`·`screenWidth`, 사진 `packs-elite-camp`), 정예 장면(`scene elite`)의 우두머리 이름·접사 줄·이름표 넷·수호 이음줄(`guardLinks`, 사진 `packs-elite-tags`), 우두머리의 큰 공격(`mob myconid use spore_smash`)에 경고 표지(`warningSign`, 사진 `packs-elite-warning`)), `pois`(2026-11-22, `Docs/WorldRework.md` 묶음 3a·3b: PC와 휴대폰 세로에서 볼거리가 놓였는지(`pois`의 종류마다 수), 밤에 12칸 밖에서 본 야영지의 연기·제단의 빛기둥·보물 상자의 반짝임(`goto poi <종류> 0 12`, 사진 `pois-far-*`), 야영지·제단·보물 상자·수레·자물쇠 방 곁에서 한 장씩, 상자 위의 [열기] 단추를 진짜 클릭·탭으로 눌러 열고 다시 열리지 않는지(`opened`, 화면이 아는 `clientOpened`, 사진 `pois-chest-open`), 제단의 축복과 같은 날 두 번은 안 되는지(`blessing`·`clientBlessing`, 사진 `pois-shrine-blessed`), 야영지에서 쉬었는지(`restedSeconds`·`lastCamp`), 바위 속 숨은 방의 금 간 벽 앞(먼지)과 칼로 깬 뒤(`goto crack`, 사진 `pois-crack`·`pois-crack-broken`), 철 곡괭이로 흑요석 벽을 친 모습(`goto lock`, 사진 `pois-lock-refused`), 정예 야영지의 붉은 깃발을 멀리서(사진 `pois-elite-flag`). 북소리·바람 소리·종소리는 사람에게. 2026-11-22에 고침: 밤으로 돌리는 `clock 1 22`·`clock 1 9`의 답을 보고, 자물쇠 벽 앞에 섰는지와 철 곡괭이로 친 뒤 "더 좋은 곡괭이" 글이 떴는지(`texts`의 `floating`)를 본다), `travel`(2026-11-22, 묶음 3c: PC와 휴대폰 세로에서 광차 줄·길잡이 돌·떠돌이 상인이 있는지, 끊긴 역의 [선로 고치기 0/5]가 눌리지 않는지(사진 `travel-station-broken`), 철 주괴 5개로 진짜 클릭·탭으로 고치고 [광차 타기]로 타서 호스트와 화면이 함께 타는지(사진 `travel-riding`·`travel-riding-later`), 반대쪽 역에 내렸는지(`travel-arrived`), 길잡이 돌을 만지면 열리고(`travel-waystone`) 그 위 [길잡이 돌] 단추로 목록을 열어(`travel-waypoints`) 다른 돌로 가는지, 떠돌이 상인의 노점(`travel-wanderer`)과 [사기]에 지도 조각이 있는지(`travel-wanderer-shop`, 휴대폰 세로 사진), 사서 읽으면 알림이 뜨는지(`travel-map-scrap`). 광차의 덜컹 소리와 타는 손맛은 사람에게. 2026-11-22(4c와 함께)에 더함: 목록의 줄이 미니맵·[가방]·[나가기]에 가리지 않는지. 휴대폰 세로에서 가운데 놓인 목록의 윗줄을 미니맵 칸이 가렸고 돌 줄을 탭해도 옮겨지지 않았다(0칸): 목록을 미니맵 칸 옆이나 아래에 두고(`StoryScreen.ListArea`, PlayMode `LayoutTests`), 목록이 열린 동안 그 밑의 단추를 그리지 않고, 손가락 끌기가 다른 곳의 탭 자리에서 한 번에 튄 것을 끌기로 치지 않게 했다), `guide`(2026-11-22, `Docs/WorldRework.md` 묶음 4c: PC와 휴대폰 세로에서 [설정]의 [길 안내: 소문]·[쉴 때 회복: 느림]이 기본인지와 누르면 바뀌는지(사진 `guide-settings`), 아이 미나와 말하면 소문 줄이 나오고 지도에 남는지(사진 `guide-rumor`), 첫 장 뒤(`journey 5 taken`)의 목표 목록이 거리 없이 방향·생물군계만 말하는지(사진 `guide-tracker`)와 지도의 옅은 원(사진 `guide-map`), `guidance arrow`로 다시 거리가 나오는지(사진 `guide-arrow`), 느린 회복이 8초 뒤 조금씩이고 `quickrest on`이면 더 빠른지. 소문으로 찾아가는 맛은 사람에게), `pace`(2026-11-22, 묶음 4b: PC와 휴대폰 세로에서 함정 상자 곁으로 가서(`goto poi trap`) [열기] 단추를 진짜 클릭·탭으로 누르면 창살이 내려와 방이 닫히는지(`traps`의 호스트 `grates`와 화면 `clientGrates`, 갇힘 `inside`, 알림 줄 `bannersShown`, 사진 `pace-trap-shut`), 첫 무리와 마지막 무리(`pace-trap-wave1`·`pace-trap-wave2`, `clear`로 잡는다), 이기면 창살이 올라가고 상자가 열려 장비 둘을 주는지(`pace-trap-won`), 좁은 길(`goto narrow`)에서 `director ambush`로 앞뒤 벽에서 먼지가 떨어지는지(`dustShown`, 사진 `pace-ambush-dust`)와 무리가 나와 쫓는지(`pace-ambush`), 빈 방에서 `director raid`로 멀리서 울음소리 글이 뜨고(`howlsHeard`, `pace-raid-howl`) 무리가 달려오는지(`pace-raid`), `director rest`로 쉬기가 이어지고 아무것도 보내지 않는지. 창살 떨어지는 소리·울음소리·긴 플레이의 완급은 사람에게), `raids`(2026-11-25, B5c: 습격의 울음소리와 화면 가장자리의 붉은 점, 화면에 들어오면 사라지는지, 울음소리에서 첫 닿음까지 4~6초, PC·휴대폰 세로), `dungeon`(2026-11-22, `Docs/WorldRework.md` 묶음 5a: PC와 휴대폰 세로에서 던전 문이 여섯 넘게 있고 주머니가 칸 넷·160줄인지(`dungeon`), 가까운 문 위(`goto gate`)의 [○○의 던전 들어가기] 단추를 진짜 클릭·탭으로 눌러 모으기 막대가 차는지(사진 `dungeon-gate`·`dungeon-entering`), 호스트와 화면이 함께 던전 입구에 들어왔고 화면이 깐 주머니가 호스트와 같은지(`pocketSame`), 던전 이름 띠가 뜨는지(`cards`·`cardName`, 사진 `dungeon-inside`), 던전 안의 전체 지도에 그 던전만 보이는지(`dungeon-map`), 첫 방의 한 판 싸움(`dungeon-fight`), 끝 방에서 쓰러지면(`goto far`, `dungeon die`) 입구에서 일어나는지(`dungeon-rose`), [던전 나가기]로 문 앞에 나오는지(`dungeon-out`), 다시 들어가면 서 있는 같은 던전이고 입구 방의 나가는 문(`goto exit`, `dungeon-door`) 위 단추로 나오는지, 아무도 없는 던전이 바위로 돌아가는지(`dungeon close`). 어두워졌다 밝아지는 맛과 소리는 사람에게. 묶음 5b에서 더함: 들어간 던전이 `dungeons.csv`의 줄이고 방 글자가 `E…BX`인지(`run.letters`), 던전 안의 목표 줄이 주머니 자리가 아니라 문 자리에서 잰 길인지(`run.goalWay`), 무리 방(`goto droom C`)에 무리가 호스트와 화면에 넷 넘게 서 있는지(사진 `dungeon-pack`), 던전 안의 지도에 남은 무리·주인·상자·모닥불 표시(`dungeon-run-map`), 무리 방마다 `dungeon kill`로 비우고 열쇠를 얻는지, 보스 방(`goto droom B`)의 주인 이름(`…대장`)과 막대(`dungeon-boss`), 쓰러뜨리면 화면도 끝 방이 열린 것을 알고 "주인을 쓰러뜨렸다" 띠가 뜨는지, 끝 상자 곁(`goto chest`)의 [보상 상자 열기]를 진짜 클릭·탭으로 눌러 완주 띠와 열린 상자와 늘어난 장비(`dungeon-chest`·`dungeon-clear`), 끝 방의 나가는 문으로 나오는지. 한 판의 손맛과 길이는 사람에게), `base`(돌·벽돌·빛 바닥, 탁자, 깃발, 문 달린 벽을 지나가기), `save`(나갔다 들어오기, 새로 고침, 내보내기와 다른 브라우저로 가져오기), `deploysave`(돌릴 때마다 남겨 두는 브라우저 프로필 `out/profile-deploy`에 캐릭터를 남기고, 다음 배포에서 돌리면 그 레벨과 가방이 그대로인지 본다), `layout`(800×600, 375×812, 740×360의 메뉴·게임·가방·보스·지도), `touch`(휴대폰 세로·가로에서 탭으로 지도, 퀵슬롯, 물약, 가방, 기계 끄기, 스킬, 손가락으로 목록 끌기), `ui`(2026-11-22, `Docs/UiRework.md` U0·U1: PC, 휴대폰 세로, 작은 가로 휴대폰, 화소비 2.625인 휴대폰에서 새 틀을 입힌 설정·게임 시작·가방(가죽 머리 띠, 금화, 아이콘 탭, 희귀도 칸, 고른 장비의 안쪽 칸, [스킬]·[특성]의 밤하늘 머리, [일지]의 양피지 머리)·대화(인물 색 머리 띠)·웨이포인트 목록·전체 지도·보스전을 찍는다. 상태 보고의 `ui`로 틀의 픽셀이 기기 픽셀의 정수 배인지(`dots`), 획득 줄이 가방(`bag`)과 목표 목록 아래(`leftBottom`)를 덮지 않는지(`acquired`), 머리의 [창 닫기]로 가방이 닫히는지, 기계와 사람이 함께 있을 때 [끄기]와 [○○와 말하기]가 겹치지 않고 휴대폰에서 40점인지, 웨이포인트 목록 바깥을 누르면 닫히는지, 보스 막대(`bossBar`)가 플레이어(`player`) 머리 위를 덮지 않고 세로 휴대폰에서 목표 목록이 접히는지(`folded`). PC는 구르기 칸 설명 카드가 퀵슬롯 위에 오는 사진도. 열기·닫기 움직임과 UI 소리는 사람에게), `screens`(2026-11-22, `Docs/UiRework.md` U2 화면 관리자: PC 1280×720에서 Tab·K·P·U·J·M이 가방·스킬·특성·캐릭터·일지·지도를 하나씩 열고 같은 키로 닫는지(상태 보고의 `window`), 한 번에 하나만 열리는지(`map`·`bag`), 성장·기록이 전체 화면 창(`ui.window`)이고 머리에 닫기 단추·묶음의 탭·키(`(K)`)가 있는지, 스킬 칸·퀵슬롯이 그려지지 않는지, [스킬]이 열린 채 Tab이면 가방으로 바뀌는지, [일지]↔[지도] 탭, 전체 화면 동안 D를 눌러도 걷지 않는지, Esc가 화면을 닫고 게임은 그대로인지. 사람 곁에서 G가 말하기인지(`meet` = `Person`, 말하기 단추의 `(G)`, `talking`)와 Esc가 대화를 닫는지, 작업대 곁에서 G가 가방 [재료·제작](`bagPage`)을, 모루 곁에서 [장비]를 여는지, 기계를 마주 보면 G가 먼저 기계를 끄고 [끄기 (G)]가 그대로인지. 작은 세로 휴대폰 375×812와 작은 가로 휴대폰 740×360에서 미니맵 아래 [가방][메뉴]([나가기]는 허브 안), [메뉴] 허브의 일곱 단추(40점 이상, 화면 안), 허브의 단추마다 화면이 전체 시트로 열리고 허브가 닫히는지, 머리의 닫기 단추로 닫히는지, 옆으로 넘치는 단추가 없는지, [스킬]의 [특성] 탭. 사진 `screens-pc-*`, `screens-hub`, `screens-<화면>`, `screens-passives-tab`. 열고 닫는 손맛과 G의 우선순위가 자연스러운지는 사람에게. U3부터 작업대 곁의 G는 작업대 창(`window` = `작업대`, 작업대 위에 [작업대 열기 (G)]), 모루 곁의 G는 모루 창(`모루`)을 여는지 본다), `encounter`(2026-11-22, `Docs/UiRework.md` U3 만남 화면: PC 1280×720에서 촌장 곁의 G로 대화가 열리고 대화 상자에 그의 초상(`portrait` = `chief:…`), 상자가 화면 안(`ui.talk`), 대화 동안 스킬 칸·퀵슬롯을 그리지 않는지, 시험에서는 대사가 바로 다 나오는지(`talkTyping`), Space·Enter·대사 누르기([대화 넘기기])가 다음 줄로 넘기는지(`talkLine`), [다음]·[알겠다]로 단계를 받는지, 여왕의 물음(`journey 9`)에서 초상과 답, 상인 곁의 [상인 도라와 말하기 (G)]와 G로 상인과 말하고 그의 초상과 고를 것([거래][부탁][선물][이야기][말 걸기][닫기]), [거래]로 상점 창의 [사기]가 열리고 대화가 닫히는지(`window` = `상점`, `shopTab`), 상점 창이 미니맵 칸 왼쪽인지, 카드의 [사기]로 회복 물약을 사고 [팔기]로 구리 광석을 팔고 [선물]로 호감이 오르는지, [부탁], 머리의 [창 닫기], 들판에 놓은 상자·작업대·모루 위의 [○○ 열기] 단추, 상자 창의 [넣기]·[꺼내기], 작업대 창의 [만들기]로 구리 검이 만들어지는지, 모루 창에서 철 검을 골라 [강화 +1], 모루 곁을 떠나면 창이 닫히는지. 작은 세로 휴대폰 375×812와 작은 가로 휴대폰 740×360에서 대화 상자가 화면 안이고 미니맵·[가방]·[메뉴]를 덮지 않고, 대화 동안 퀵슬롯·스킬 칸을 그리지 않는지(U1 점검에서 세로 휴대폰의 대화 상자가 퀵슬롯 위에 깔렸다), [다음]과 상인의 고를 것이 40점인지, 대사를 탭하면 넘어가는지, 상점이 화면 전체 시트이고 그 아래 [가방]·[메뉴]를 그리지 않는지, 옆으로 넘치는 단추가 없는지, 탭으로 팔기, 작업대 시트의 [만들기]가 40점인지, 상자 시트에 넣기. 사진 `encounter-*`. 타자 효과의 빠르기, 초상의 표정이 대사에 맞는지, 상점에서 사고파는 손맛은 사람에게), `lifeskills`(2026-12-02, `Docs/LifeSkills.md`: PC, 작은 세로·가로 휴대폰에서 `lifexp`로 채굴 40·요리 12·탐험 100·대장장이 19를 놓고 [생활]을 연다. 상태 보고의 `lifeLevels`(스킬 차례대로 레벨)와 `lifeSpeed`(탐험의 걸음 %), 아홉 줄의 [자세히](단추 이름 "자세히 채굴"처럼, 휴대폰 40점 이상, 화면 너비 안), 채굴 40의 "패시브 2/5", [자세히 채굴]의 패시브 다섯과 지금 받는 효과, `lifegain smithing 10`으로 20레벨을 넘겨 알림에 열린 패시브 [싼 강화]), `growth`(2026-11-22, `Docs/UiRework.md` U4 성장 화면: PC 1280×720, 작은 세로 휴대폰 375×812, 작은 가로 휴대폰 740×360에서 가방의 [부화]로 펫을 깨운 뒤 [스킬]·[특성]·[캐릭터]를 차례로 연다. [스킬]: 칸 줄과 카드(휴대폰은 줄)의 사진, 화면 밖으로 넘치는 단추가 없고 휴대폰에서 [배우기]·[올리기]·[변형]·[바꾸기]·[칸에 넣기]·[끼우기]·[빼기]·[되돌리기]가 40점인지, 전투 함성의 [배우기]·[올리기], 회전베기 카드를 누르면 고른 스킬 판에 나오는지(보고의 `growth.skill`, 세로 휴대폰은 목록 위 시트 `growth.sheet`와 [목록으로]), [변형] → [확산의 결정 끼우기] → [빼기], [스킬 칸 1] → [칸에 넣기](`growth.placing`) → [스킬 칸 2]로 두 칸이 바뀌는지, 배운 스킬이 칸보다 많을 때 [바꾸기] → [N번 칸에: …], [되돌리기 (금화 N)]. [특성]: 별하늘 트리 사진, 하늘이 넓은지(`growth.sky`), "지금 배울 수 있는 점" 서랍(`growth.drawer`)에 점이 있는지, 하늘의 별을 진짜 클릭·탭으로 눌러 카드에 나오고(`growth.passive`) [배우기]로 배우는지, 서랍의 점을 눌러 [배우기], 하늘을 끌면 옮겨지는지(`growth.panX`·`panY`. PC는 마우스, 휴대폰은 손가락), PC는 휠, 휴대폰은 두 손가락 벌리기로 확대되는지(`growth.zoom`), [-]·[+]·[◇](`축소`·`확대`·`가운데로`), 서랍 머리로 접기, [모두 되돌리기 (금화 N)]. [캐릭터]: 사진, 능력치 묶음("생명력 N", "초당 공격")과 생활 기술, 펫의 [추천]·[이름 짓기], 채굴 5레벨 혜택 [고르기]. 사진 `growth-<화면 크기>-*`. 별을 누르고 끄는 손맛, 확대·이동의 부드러움, 카드의 글이 읽기 좋은지는 사람에게), `records`(2026-11-22, `Docs/UiRework.md` U5 기록 화면: PC 1280×720, 작은 세로 휴대폰 375×812, 작은 가로 휴대폰 740×360에서 아이 미나에게 소문을 하나 듣고(`goto person mina`), `hearts merchant 1`로 오늘의 부탁을 받은 뒤 [일지](PC는 J, 휴대폰은 [메뉴] 허브)를 연다. 목표 쪽으로 열리는지(보고의 `records.section`), 목차에 목표·이야기·소문·도감·업적(줄 `일지`), 목표 안내 쪽지("목표 안내 n/m", "지금: …"), 화면 밖으로 넘치는 단추가 없고 휴대폰에서 목차·[지도에서 보기]·[추적]·범례가 40점인지, 쪽지의 [추적]으로 목표 목록이 따르는지(`records.tracked` = `request:…` 등), [이야기]에 "큰 이야기", [소문]의 [지도에서 보기]로 지도가 그 소문 쪽으로 열리고(`window` = `지도`, `records.focus`) 지도의 [일지] 탭으로 보던 쪽에 돌아오는지, [도감](2027-01-02에 바뀜)의 몬스터·보스·아이템 묶음(줄 `도감 묶음`), 얼음 슬라임의 속성 칸이 잡기 전 "?"였다가 맞힌 속성만, 잡은 뒤 모두 열리는지, 드랍 줄에서 아이템 쪽으로 갔다가 몬스터로 건너오고 [뒤로]로 돌아오는지, 이름과 첫소리로 찾기, 종류·등급 거르기(사진 `records-*-codex-*`), [업적]의 "업적 n/m". 그다음 지도(PC는 M, 휴대폰은 미니맵): 넓은지(`records.view`·`zoom`), 끌면 옮겨지는지(`records.cx`·`cy`), PC는 휠, 휴대폰은 두 손가락으로 확대되는지, [-]·[+]·[◇](`축소`·`확대`·`가운데로`, 줄 `지도`), 범례 [장소](줄 `범례`)를 끄고 켜기(`records.hidden`), 표시(줄 `지도 표시`)를 눌러 카드가 뜨는지(`records.mark`), [여기로 길 안내]로 `records.tracked` = `pin`이 되고 지도를 닫으면 목표 목록에 "길 안내: …". 사진 `records-<화면 크기>-*`. 양피지와 인장이 거슬리지 않는지, 끌기·확대의 손맛, 표시가 알아보기 쉬운지는 사람에게), `hud`(2026-11-22, `Docs/UiRework.md` U6·U7 가방과 HUD: PC 1280×720, 작은 세로 휴대폰 375×812, 작은 가로 휴대폰 740×360에서 철 검·돌·슬라임 젤·포자를 받은 뒤 가방(Tab 또는 [가방])을 연다. [장비] 탭의 [전체] 칩으로 열리는지(보고의 `bagPage`·`bagFilter`), 칩 다섯(줄 `분류`, 이름 `분류: 전체` 등)과 [정렬], 착용 칸(줄 `착용`)의 구리 검, 한 격자(줄 `소지품 …`)에 장비·재료·물약이 함께 있는지, 칩마다([장비]·[재료]·[먹을것]·[놓을것]) 그 종류만 남는지, 철 검 칸을 누르면 카드(`card`)가 뜨고 [장착](또는 `LvN`)·[버리기]가 스크롤 없이 보이는지(낮은 화면의 주요 단추), 카드가 지금 낀 구리 검과 견주는지("지금 낀 구리 검보다"), 카드의 [퀵슬롯 3]으로 퀵슬롯 3에 들어가고 다시 누르면 내려오는지(보고의 `quick`), 돌 카드의 [놓기]로 앞에 돌벽, [재료·제작]에 손 제작(작업대)만 있고 작업대의 조합법(구리 검)은 없는지. 문(`build Door 1 0`)을 마주 보면 문 위에 [문 잠그기](PC는 "(G)")가 뜨고 G 또는 탭으로 잠그고 [잠금 풀기]로 푸는지. 버섯 수프를 가방에 넣고 먹으면(`potion mushroom_soup 1; drink mushroom_soup`) HUD 상자 안의 버프 줄(`ui.buffs`, 이름 `buffs`)에 뜨고 HUD 글 줄에도 "버섯 수프 m:ss"가 남는지, 생명력을 15%로 낮추면 붉은 가장자리(`ui.lowHealth` > 0)가 켜지고 회복하면 꺼지는지, 레벨이 오른 순간 [메뉴](PC는 Esc의 메뉴)를 열어도 레벨 배너(`ui.banner`)가 메뉴 판(`ui.hub`)에 가리지 않고 화면 안인지, 메뉴에 [설정]·[나가기]가 있고 [설정]으로 게임 안 설정이 열리고([움직임: …]) Esc로 닫히는지, 목표 목록: 세로 휴대폰은 접힌 줄의 [일지 열기]로 일지 목표 쪽이 열리는지, PC와 가로 휴대폰은 [목표 접기]로 한 줄로 접히고(`ui.folded`, `ui.foldedByHand`) 글 줄에는 목표가 남고 [목표 펴기]로 펼쳐지는지. 끝으로 창(PC는 [일지] 전체 화면, 휴대폰은 [가방])을 연 채 쓰러지면 쓰러짐 카드(`ui.death`)가 그 창 위에 있고, 휴대폰([가방] 곁)은 HUD 글 줄에 "쓰러졌습니다"가, PC([일지] 전체 화면, HUD 없음)는 카드에 "잠시 후 … 일어난다"가 있는지, 카드 밑의 단추가 보고에서 보이지 않음인지(`Ui.ProbeCover`), 카드 안의 단추가 40점이고 [집에서 일어나기]가 눌리며, 누르면 5초를 기다리지 않고 바로 일어나고 창은 그대로인지. 모든 단계에서 화면 밖으로 넘치는 단추가 없고 휴대폰에서 칩·카드 단추·퀵슬롯·접기·일어나기가 40점인지. 사진 `hud-<화면 크기>-*`. 버프 아이콘이 읽히는지, 붉은 가장자리의 박동이 거슬리지 않는지, 쓰러짐 카드의 무게감은 사람에게), `bossfx`(2026-11-27, `Docs/EffectsRework.md` 11절, E6: 여왕·모르그·돌 보스·개미귀신·원소 넷의 타격을 `warn … <보스> <공격>`으로 곁에 놓고 0.14초·0.5초에 멈춰 찍는다. 타격마다 고유 이펙트가 놓이는지(`bossFx`), 한 이펙트 72조각(`bossFxPieces`)·빛 12개 안인지, 먼지 옆의 예고가 남는지, 휴대폰 세로. 사진 `bossfx-*`), `hits`(2026-11-27, `Docs/EffectsRework.md` 12절, E7: 원소 열 가지의 타격을 `hit <원소> <dx> <dy> [각도] [양] [strong|added|mine]`으로 곁에 놓고 0.08초·0.2초에 멈춰 찍는다. 타격 하나 12조각 안인지(`hitFxPieces`), 한 몸의 숫자 다섯이 벌려 서는지(`numberSlots`), 마흔 대가 한꺼번에 들어가도 화면 420조각 안인지(`hitFxAll`), 진짜 슬라임을 칠 때와 `feel impact|numbers off`, 휴대폰 세로. 사진 `hits-*`), `sizes`(2026-11-24, `Docs/BiomeRework.md` B0b, 아래 "크기 등급"), `biomes`(2026-11-24, `Docs/BiomeRework.md` B1a, 아래 "생물군계의 모습": 흙 동굴과 버섯 숲의 소품·빛 색·환경음·입자·작은 생물, 등잔 불 붙이기, 포자 주머니, 거대 갓 흐려짐, 스치면 흔들림), `places`(2026-11-24, `Docs/BiomeRework.md` B1c, 아래 "장소의 생물군계 모습과 랜드마크": 장소의 건물·꾸밈 여덟이 흙 동굴·버섯 숲의 그림으로 서는지, 지붕 흐려짐, 랜드마크 셋, 고리의 갓을 지나감), `b1c`(2026-11-24, `Docs/BiomeRework.md` B1c, 아래 "지하실·갱도·굴·부수기": 정예 야영지의 뚜껑 문, 지하실, 버려진 갱도와 그 주인, 중간 보스의 굴, 큰 딱정벌레의 부수기). 결과는 `DevTools/WebPlaytest/out/sweep/`.

전체 점검(`sweep.js`)의 부분: `resists`(2027-01-02, `Docs/ElementRework.md` 4.2절: 저항 물약을 마신 버프 아이콘, [캐릭터]의 속성 저항 묶음, 쓰러진 카드의 "냉기 공격 · 내 냉기 저항 15%". 상태의 `deathElement`)

전체 점검(`sweep.js`)의 부분: `enchant`(2027-01-02, `Docs/ElementRework.md` 4.4절: 마을 대장장이 강철의 [인첸트] 탭과 모루의 [다듬기]에서 속성 붙이기·바꾸기·지우기, 장비 카드의 줄과 무기의 빛, 맞은 숫자의 색, 여섯 속성의 무기. 장면 `scene enchant`, 명령 `enchant <fire|cold|lightning|poison|dark|holy|none>`과 시험장의 `test enchant <속성|none>`, 상태의 `enchant`·`shownEnchant`. 사진 `enchant-*`)

전체 점검(`sweep.js`)의 부분: `balance`(2027-01-02, `Docs/BalanceCheck.md` 20절: 활·지팡이 설명의 "평타는 피해의 75%/60%" 줄과 검에는 그 줄이 없는 것, 도적과 버서커의 레벨 성장 글이 서로 다른 것)

전체 점검(`sweep.js`)의 부분: `bossgear`(2027-01-02, `Docs/Crafting.md`의 "보스 장비": 작업대의 [보스 장비] 탭에서 잡기 전의 안내, 잡은 보스와 조각 고르기, 만들기와 줄어든 재료, [만들 수 있는 것만], 모루의 분해로 돌려받는 재료. PC와 휴대폰 세로·가로. 장면 `scene bossgear`(작업대·모루와 두 벌의 재료), `scene bossbeaten`(장비가 있는 보스를 모두 잡은 기록). 사진 `bossgear-*`)

전체 점검(`sweep.js`)의 부분: `combine`(2027-01-02, `Docs/Crafting.md`의 "조합": 바닥에 떨어진 핵심의 빛, 작업대의 [조합] 탭에서 핵심 목록과 핵심 바꾸기, 새로 만들며 넣기, 가진 장비에 넣기와 이미 든 핵심을 바꿀 때의 물음, 가방의 설명. 0.225.0부터 핵심 30칸, 쌍둥이 문지기 잿불의 핵심 교환, 구른 자리의 실, 홀로 남은 그림자, 보스 앞에서만 생명력 1로 버티기도 본다. PC와 휴대폰 세로·가로. 장면 `scene combine`, 핵심이 든 장비를 바로 입는 명령 `core <베이스> <핵심>`. 사진 `combine-*`)

결과는 `DevTools/WebPlaytest/out/`에 사진(`<화면>-<장면>.png`)과 `report.md`(확인 항목마다 통과·실패, 브라우저가 본 에러)로 남는다(커밋하지 않는다). 클라우드는 사진을 열어 보고, 사람에게는 사진과 숫자로 알 수 없는 것만 맡긴다.

## 무엇을 해 보는지

- **PC 1280×720, 키보드·마우스**: 메뉴, 혼자 하기, D로 걷기, Q 스킬과 마나, 마나 물약, 슬라임에 마우스를 누르고 있기(연타 사진 넷), Tab 가방, 세트를 입은 가방, K 스킬 화면, 상자 곁의 G로 상자 창과 작업대 창(U3), 새 기계, 빛 구멍과 채광창(아침·저녁·보름달 밤), 장날, 폭풍·안개·비, 기지 방어, 공허 균열
- **휴대폰 세로·가로, 터치**: 탭하면 터치 화면이 되는지, 왼쪽 스틱을 끌어 걷기, 스킬 단추, 공격 스틱, 미니맵 아래 [가방] 단추, 기계 장면
- 확인마다 게임의 상태(위치, 마나, 맞은 몬스터 수, 기계의 전력, 날씨·행사, 방어·균열)를 읽어 통과·실패를 적는다. 브라우저 콘솔의 에러와 예외는 모두 모은다

`sweep.js --only roll`(2026-11-21, 구르기): PC(보통 창·작은 창)는 왼쪽 Shift(2026-12-03~2027-01-01에는 Z), 휴대폰 세로·가로는 구르기 단추 탭으로 구른다. 2027-01-01부터 세 번 이어 구르고 넷째는 안 되는지, 칸이 2초마다 하나씩 차는지 본다(사진 `roll-charges-2·1·0`). 단추가 화면 안에 있고 다른 단추와 겹치지 않는지(휴대폰은 48점인지), 바라보는 쪽으로 3.2칸쯤 가는지, 0.5초 안의 둘째 누름이 안 먹는지, 벽 앞에서 서는지, 구르기 3틱째의 타격은 지나가고("회피") 12틱째의 타격은 맞는지를 상태 보고로 확인한다. 2026-12-28부터 구르기와 이동 스킬 여덟(방패 돌진, 질풍 걸음, 번개 도약, 그림자 걸음, 물러나 베기, 질풍참, 잔영 걸음, 철산고) 뒤에 몸이 멎고도 화면이 0.15초 넘게 더 움직이지 않는지(`viewLate`) 본다. 사진: 단추와 스킬 단추(`roll-button`, 세로·가로), 구르는 중, 벽 앞, PC에서는 검·활·지팡이의 모습. 손맛과 단추가 엄지에 닿는지는 사람에게.
키(2027-01-01): 상태 보고의 `rollsReady`·`rollRecharge`(호스트)·`rollsReadyClient`(화면)·`keys`("구르기,B줄,무기 기술"). 명령 `keys saved Roll=Z SkillRow=LeftShift`는 그렇게 저장해 둔 사람의 첫 실행처럼 읽고, `keys default`는 처음 키로 되돌린다. 구역 `menu`가 키 바꾸기에서 오른쪽 단추를 고르고 되돌리는 것과 옛 키 옮기기 네 경우를 본다.

`sweep.js --only skillrows`(2026-12-03, 스킬 칸 여덟): PC·작은 휴대폰 세로·가로. 글쇠가 Q E R F 우Q 우E 우R 우F인지, 처음은 A줄, PC는 마우스 오른쪽 단추를 누르는 동안 B줄(누른 채 B줄 스킬이 나가고 무기 기술과 브라우저 메뉴는 안 나온다)·떼면 A줄·휠로 B줄, 휴대폰은 [A→B] 탭. [스킬] 창에서 정령 소환을 칸 1에 넣고 [자동 켜기]·[세트 저장 1], 자동을 끈 뒤 [세트 불러오기 1]로 자동이 돌아오는지, 소환술사 장면에서 자동으로 정령이 둘 이상 나오는지, 싸우는 중 세트 불러오기가 거절되는지.


## 처음 10분과 처음 한 시간 (2026-11-09)

`sweep.js --only first`: 새 캐릭터가 목표 안내만 보고 목표 1~6을 해 본다. 돌 모으기, 작업대, 횃불, 돌 바닥, 구리 광석, 구리 장비 하나다. 손은 봇 자신의 것이다(키, 가방 단추, 벽 쪽으로 공격). `give`·`build`는 쓰지 않는다. 화면이 자리를 알려 주지 않는 곳(다음 구리 광맥, 작업대로 돌아가기)만 `goto`로 옮기고 보고에 적는다. 봇은 둘레 벽을 파 작은 방을 만들고, 놓을 수 없으면 다른 빈 쪽으로 다시 해 본다. 목표마다 걸린 시간과 막힌 곳이 `report.md`에 남는다.

`sweep.js --only firstphone`(2026-11-09): 같은 봇을 휴대폰 세로(390×844) 터치로 돌린다. 걷기는 화면 왼쪽 절반을 끌고(이동 스틱), 캐기는 오른쪽 절반을 벽 쪽으로 끌고 있고(공격 스틱), 퀵슬롯·가방·[놓기]는 탭한다.

`sweep.js --only weapons`(2026-11-27, 무기 종류와 두 벌, `Docs/Weapons.md`): PC(X 키)·휴대폰 세로·가로(단추)에서 전사+궁수로 철 검을 들고 철 활을 보조로 끼운다. 무기 칸(`swap`)이 화면 안에 있고 다른 단추와 겹치지 않는지, 바꾸면 활을 들고 검이 보조가 되는지, 가방의 착용 칸에 보조 무기가 보이는지, PC에서는 새 8종(단검·대검·창·망치·석궁·부메랑·완드·오브)의 기본 공격이 슬라임에 닿는지를 본다. 사진: `weapons-hud-*`, `weapons-swapped-*`, `weapons-bag-*`, `weapons-<종류>`. 2026-12-30부터 총·대포의 기본 공격과 탄 모양, 총구 불꽃·착탄 수(`muzzles`·`roundsEnded`), 그리고 세 화면 모두에서 탄창(`rounds`·`roundsShown`·`magazine`·`reloading`·`reloads`): 여섯 발을 쏘면 장전하고 다시 여섯이 되는지. 사진 `weapons-rounds-*`, `weapons-reload-*`. 손맛(속도·사거리의 느낌)은 사람에게.

`sweep.js --only bossweapons`(2026-12-29, 보스 무기 특성, `Docs/WeaponTable.md`): 보스마다 그 보스의 무기를 들고 허수아비를 쳐서 특성이 일어나는지(`traits` 수) 보고 사진을 찍는다. 작업대에서 세트 무기의 [종류]를 바꿔 다른 종류가 나오는지도 PC와 휴대폰 화면에서 본다. 2026-12-30부터 보스의 총·대포 열두 자루도 본다(사진 `trait-<특성>-gun`·`-cannon`)

`sweep.js --only arts`(2026-11-28, 무기 고유 기술, `Docs/Weapons.md` 묶음 C): PC(V·칸 클릭)·휴대폰 세로·가로(단추)에서 철 검과 보조 철 단검. 기술 칸(`art`)이 화면 안에, 다른 단추와 안 겹치고 휴대폰에서는 무기 칸 바로 위인지, 쓰면 호스트와 화면에서 대기가 시작되는지, 바꾸면 단검 기술은 준비됐는지, PC에서는 칸 클릭(오른쪽 클릭은 기술을 쓰지 않아야 한다)과 총·대포까지 모든 종류의 기술이 슬라임에 닿는지(대검은 V를 누르고 모은 뒤 뗀다)를 본다. 사진: `arts-hud-*`, `arts-cooling-*`, `arts-<종류>`, `arts-greatsword-charge`. 손맛·소리는 사람에게.

`sweep.js --only hero`(2026-11-19): 주인공의 무기별 모션을 찍는다. 검·활·지팡이·곡괭이·맨손과 새 종류(총·대포까지)마다 `hero <무기> 1 0`으로 슬라임 셋을 두고 공격을 누른 채 0.17초 간격으로 여섯 장(연타 세 단계의 서로 다른 프레임), PC에서는 위·왼쪽·아래로도 두 장씩, 끝에 서 있기와 맞는 순간. PC(1280×720)와 휴대폰 세로(390×844) 둘 다. 무기마다 자기 공격의 소리와 베는 호가 나는지 상태 보고(`ownAttackSounds`, `ownArcs`)로 확인하고, PC에는 공허 검 줄도 있다(2026-11-28, `Docs/WeaponAudit.md`). 사진으로 볼 것: 무기가 공격 방향을 향하는지, 손이 자루를 쥐는지, 주인공이 화면에서 너무 크거나 작지 않은지.

`sweep.js --only hour`(2026-11-09): 처음 10분 뒤로 목표 7~15를 이어서 한다. 버섯 심기, 호미로 밭 갈기, 낚싯대로 낚시, 상인에게 팔기, 화로, 채굴 기술 2, 동굴 수호자, 침대, 레벨 5. 싸움은 가장 가까운 몬스터·보스 쪽으로 걷다가 붙으면 그쪽으로 공격하고, 생명력이 40% 아래면 물약을 마시고, 떨어진 것을 밟아 줍는다. 보스에게 세 번 쓰러지면 그만둔다. 상태 보고의 `foe`, `bossAt`, `lootAt`(가장 가까운 몬스터·깨어난 보스·떨어진 것이 플레이어에게서 얼마나 떨어졌는지)을 쓴다. 상태 보고의 `music`은 지금 곡(`tune_sand_battle`, `boss_antlion_2` 따위)이다. `veinAt`은 미니맵이 가리키는 가장 가까운 구리 광맥(16칸 안)이고, 봇은 다음 광맥으로 옮겨지는 대신 그쪽으로 파 들어간다. 처음 한 시간 봇은 2026-11-09부터 목표 16(레벨 5)까지 간다(동굴 수호자 앞에 "레벨 3 되기").

### 상태로 움직이는 봇 (2026-11-11)

조사 보고서(`Docs/Research2026-11.md`)의 후보 1·2·3. 봇이 화면을 둘러보며 길을 찾지 않고, 호스트 Core의 상태(칸 지도, 몬스터·보스·떨어진 것의 위치)로 움직인다. 두뇌는 엔진 없는 C#(`Scripts/Core/Bot/`) 하나이고, 헤드리스 시뮬레이션과 웹 시험이 같은 것을 쓴다.

- **길찾기**(`BotNav`): 걷는 칸은 한 걸음의 틱, 캘 수 있는 바위(벽·광맥)는 곡괭이로 깨는 틱(단단함 ÷ 캐는 힘 × 휘두르는 틱)을 비용으로 둔 다익스트라/A*. 물·용암·맵 가장자리·놓은 것·장소의 벽은 지나가지 않는다. 같은 지도는 같은 길(결정적)
- **먼 길은 방으로**(2026-11-22, `BotNav.Toward`): 방으로 된 지도(생성기 2판, `BotNav.Rooms`)에서 64칸 넘게 먼 곳은 칸 단위 A* 한 번으로 찾지 않는다(방 지도에서는 25만 칸을 뒤졌다). 봇에게 가장 가까운 방에서 목표에 가장 가까운 방까지 방 그래프로 길을 정하고(캘 수 없는 금 간 벽과 다른 아레나는 빼고), 그 길에서 48칸 안의 가장 먼 방까지만 A*로 간다. 목표가 같은 동안 방의 길과 지금 가는 방을 지키고 그 방에 닿아야 다음 방을 고른다(가장 가까운 방이 바뀔 때마다 길을 다시 고르면 두 길 사이를 오갔다). 길이 없는 방은 그 목표 동안 뺀다. 진척은 남은 방 길까지 더해서 잰다(`BotNav.LastRest`). `--hour`와 웹의 봇 둘 다
- **기억**(`BotMemory`): 선 자리에서 열린 바닥을 따라 9칸(휴대폰 화면 절반쯤) 안을 "본 칸"으로 적는다. 본 칸과 안 본 칸의 경계가 탐험 경계이고, 목표가 없으면 가장 가까운 경계로 간다. 4×4칸마다 처음 닿은 때를 적고(Go-Explore식), 마지막으로 진척한 칸을 기억한다
- **멈춤 감지**(`BotPilot`): 새로 본 칸, 새 4×4칸, 가방·경험치·생활 경험치·처치, 목표 달성, 목표까지 남은 걸음이 20초 동안 하나도 나아지지 않으면 멈춤. 고를 것이 여럿인 목표(벽, 광맥, 몬스터, 탐험, 줍기)는 그 하나를, 한 곳으로 가는 목표는 다음 걸음을 2분 동안 막고, 마지막으로 진척한 칸으로 돌아가 다시 해 본다. 같은 목표에서 세 번째면 그만두고 **막힘 보고서**(위치, 목표, 최근 행동 20개, 31×17 작은 지도: `@` 봇, `#` 바위, `c` 구리, `~` 물, `+` 놓은 것·장식, `m` 몬스터, `B` 보스 자리, `x` 막은 칸, `*` 길)를 남긴다. 곁의 몬스터와 싸울 때는 그 몬스터의 체력이 그때까지의 가장 낮은 값보다 더 내려가는지가 진척이다(2026-11-24: 땅속에 숨어 회복하는 모래 지렁이를 낚시터에서 8분 쳤다). 안 주는 몬스터(벽 모서리 너머, 맞은 만큼 회복하는 것)는 1분 동안 놓아 둔다
- **물러나 쉬기**(2026-11-24, `BotPilot.Retreats`, 헤드리스의 `FirstHourBot`만 켠다. 웹 봇은 그대로): 체력이 35% 아래이고 6칸 안에 몬스터가 있으면 열린 바닥만 밟아(캐지 않고) 깨어 있는 몬스터 모두에게서 12칸 떨어진 곳까지 물러나고, 거기서 체력 75%까지 쉰다. 보스전과 함정 방 안에서는 물러나지 않고, 물러날 길이 없으면(몰리면) 싸운다. 생성기 3판의 첫 한 시간에서 봇이 모래 동굴 무리 곁에 침대를 두고 몰려온 떼와 끝까지 싸우다 쓰러지고, 침대에서 일어나 같은 떼로 다시 걸어가 15번 쓰러진 판이 있었다(`Docs/BiomeRework.md` B1a). 바닥 예고를 피하는 것이 먼저이고, 물러나는 길이 예고 안으로 들어가면 예고 가장자리에서 기다린다(예고를 뚫고 물러나게 해 보았더니 24시드 쓰러짐이 17·27 → 49·55로 늘었다)
- **몬스터의 공격 앞에서**(2b, `BotPilot`): 몬스터의 바닥 표시 안에 서 있으면 먼저 빠져나오고, 방금 빠져나온 표시로 되돌아가지 않는다. 멀리서 던진 표시는 던진 몬스터 쪽으로 빠져나온다. 땅속의 몬스터(흙무더기)는 치지 않는다. 2b-2(2026-11-22)에 더한 것: 돕는 적(`role` `support`, 물살 정령·마족 주술사)을 가장 가까운 적보다 먼저 치고(`BotPilot.First`), 앞을 막는 적(`guard`)의 앞에서는 치면서 옆으로 돈다(`BotPilot.Flank`: 느리게 도는 호수 게는 등 뒤까지, 바로 돌아서는 딱정벌레·마족 병사는 예고하는 동안만). 몬스터가 남긴 포자·얼음·모래 웅덩이는 위험으로 치지 않고 지나간다(뿌리내린 가시 버섯이 거듭 던지는 구름에 막혀 부탁을 포기했다). 샌드박스의 `--fight` 봇도 같은 `First`·`Flank`를 쓴다
- 몬스터와 광맥은 28칸(화면 한 장 반) 안에서 찾는다. 사람보다 잘 찾는 "치트"가 되지 않게 본 것 + 미니맵이 알려 주는 정도로 잡았다. 그래도 사람보다 낙관적일 수 있어서 사람 기록과 대조해 읽는다

**헤드리스 실행**(`FirstHourBot`, `BotRun`): 게임처럼 호스트를 만들고 새 캐릭터로 들어가, 안내 목표를 차례로 조건대로 한다(클래스, 캐기, 만들기·놓기, 심기, 밭 갈기, 낚시, 상인에게 팔기, 사냥, 보스). 놓을 때는 놓은 뒤에도 걸어서 40칸 넘게 닿는 자리에만 놓는다(봇이 자기 작업대·횃불에 갇힌 일, 2026-11-11). 보스는 권장 레벨 + 2까지 사냥한 뒤 간다. 못 하는 목표나 8분(레벨·보스는 15분) 안에 못 이룬 목표는 이유와 함께 건너뛰고 다음으로 간다. 게임 한 시간이 몇 초에 돈다.

```
dotnet run --project DevTools/CoreSandbox -- --hour 60 1,2,3,4,5,6,7,8
```

`Game.Core.Tests`의 `BotTests`가 길찾기·기억·멈춤을 작은 지도로 보고, 시드 1·3·5에서 첫 처치·작업대·첫 보스 아레나까지 가는지 본다.

**웹**(`Client/PlaytestBot.cs`, `DevTools/WebPlaytest/bot.js`): 점검 명령 `nav <목표>`가 같은 길잡이의 다음 행동(걷기, 캐기, 싸우기, 도착, 막힘)을 주면 `bot.js`가 진짜 키·마우스(PC)나 스틱(휴대폰)으로 한다. `sweep.js --only hour`(그리고 `first`, `firstphone`)는 캐기·광맥·사냥·작업대/물/상인/수호자로 가기를 이것으로 하고(옮기기 `goto`는 길이 없을 때만, 보고서에 적는다), 끝에 `botreport`의 지표 표를 `report.md`에 넣는다. `playtest.js`의 PC 화면은 혼자 하기 처음에 가장 가까운 몬스터를 길잡이로 찾아가 잡고 벽을 캐 본다. 막히면 사진(`stuck-N`)과 작은 지도가 보고서에 남는다. 명령은 `probe on`이 켜진 혼자 하기에서만 듣는다(시험이 아니면 아무것도 계산하거나 찍지 않는다).

**지표**(실행마다, `BotReport`): 시간, 레벨, 탐색률(시작 지점 40칸 안의 본 칸 비율), 본 칸, 방문한 생물군계, 처치한 몬스터 종류와 수, 첫 처치·첫 제작(작업대)·첫 보스 입구(동굴 수호자 아레나 둘레)·첫 보스 전조(수호자의 첫 바닥 예고)·첫 보스 처치까지의 시간, 쓰러짐, 멈춤, 막힘. 그리고 안내 목표마다 처음 이룬 시간(순서와 상관없이 조건이 처음 맞은 때)과 건너뛴 이유. `--hour`의 "쓰러진 곳"(`DevTools/CoreSandbox/FallWatch.cs`)은 쓰러질 때마다 시각, 칸과 생물군계, 하던 목표, 8칸 안의 몬스터 종류와 수, 4칸 안의 생물군계 소품 수를 적고, 물러나 쉰 횟수를 센다(지도 탓인지 싸움 탓인지 가르려고).

**시드 여덟 개는 흔들린다**(2026-11-24): 같은 봇·같은 지도라도 월드 난수가 한 번만 달라지면 그 뒤 몬스터가 나오는 자리와 때가 모두 바뀐다. 생성기 3판의 소품은 빈 바닥 몇 칸을 막을 뿐이지만, 떠돌이가 나올 자리를 고르는 시도 수가 달라져 모래·얼음 동굴의 싸움까지 다른 판이 된다. 월드 난수를 한 번 더 뽑게 한 대조에서 2판 시드 1~8의 쓰러짐 합이 2 → 12·10, 3판이 28 → 5·8로 움직였다. 판을 견줄 때는 시드 24개쯤과 "쓰러진 곳"을 같이 본다.

**기준선**(헤드리스, 시드 1~8, 커밋 시점의 게임 데이터):

| 시드 | 첫 처치 | 첫 제작 | 첫 보스 입구 | 첫 보스 전조 | 수호자 처치 | 레벨 5 | 탐색률 | 생물군계 | 처치 종류 | 쓰러짐 | 막힘 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 0:23 | 0:10 | 6:21 | 6:23 | 8:02 | 5:54 | 88% | 5 | 3 | 0 | 0 |
| 2 | 4:01 | 0:10 | 5:52 | 5:55 | 못 함(6번 쓰러짐) | 5:44 | 80% | 8 | 6 | 7 | 3 |
| 3 | 0:12 | 0:12 | 6:35 | 6:36 | 7:49 | 6:18 | 80% | 5 | 5 | 0 | 0 |
| 4 | 0:25 | 0:10 | 7:07 | 7:08 | 8:57 | 7:06 | 73% | 6 | 5 | 0 | 0 |
| 5 | 0:16 | 0:10 | 5:29 | 5:30 | 6:28 | 5:20 | 81% | 5 | 6 | 0 | 0 |
| 6 | 2:15 | 0:10 | 4:36 | 4:43 | 못 함(6번 쓰러짐) | 7:18 | 85% | 6 | 6 | 6 | 1 |
| 7 | 0:11 | 0:12 | 7:15 | 7:17 | 9:33 | 6:58 | 93% | 8 | 6 | 5 | 1 |
| 8 | 3:17 | 0:10 | 7:19 | 7:22 | 11:18 | 7:42 | 69% | 6 | 6 | 3 | 0 |

여덟 시드 모두 첫 처치·첫 제작·첫 보스 입구까지 막힘 없이 갔다. **첫 보스 전조까지 4분 40초~7분 20초**(게임 시간, 봇은 사람보다 빠르다). 안내 목표는 상인(1~3분), 화로, 채굴 기술 2, 레벨 3·5까지 모두 이뤘다. 시드 2·6은 수호자에게 여섯 번 쓰러져 그만뒀다(봇은 바닥 예고만 피한다).

**웹 첫 실행**(cdbdfdc, `sweep.js --only hour`, PC, 29분): 목표 1~15를 안내만 보고 이뤘다(전에는 사냥 0마리, 돌 10개에서 막히던 판이 있었다). 7종 49마리를 잡았고 막힘 0번, 멈춤 2번. 첫 제작 0:48, 첫 처치 8:33, 첫 보스 입구 9:57, **첫 보스 전조 10:01**, 수호자 처치 15:43(레벨 5에서 들어가 한 번 쓰러짐). 탐색률 90%, 생물군계 8곳. 실패는 침대 하나였다: 사냥이 아무 몬스터나 잡아 슬라임 젤이 2개뿐이었다. 젤은 슬라임만 떨어뜨리므로 `nav monster slime`으로 고쳤다(헤드리스 봇은 처음부터 떨어뜨리는 몬스터를 골랐다). 웹 봇은 가방 단추로 만들고 놓아서 첫 제작이 헤드리스(0:10)보다 늦다. 웹 첫 처치가 늦은 것은 레벨 3까지 사냥하기 전에 목표 보상 경험치로 레벨 3이 됐기 때문이다.

**웹 두 번째 실행**(배포 ac377ec, 슬라임 사냥으로 고친 뒤, PC, 16분): **26개 모두 통과, 막힘 0, 멈춤 0**. 목표 1~17(침대, 레벨 5까지). 5종 23마리, 첫 제작 0:51, 첫 처치 2:09, 첫 보스 입구 7:48, **첫 보스 전조 7:55**, 수호자는 쓰러짐 없이 잡았다. 표의 "첫 보스 처치" 칸이 비었던 것은 웹 쪽이 첫 보스를 보고할 때 골라서였다(쓰러진 수호자는 잠시 목록에서 빠진다). 실행을 시작할 때 고르게 고쳤다.

**새 안내 순서에서 웹 실행**(배포 36506c6, 2026-11-11, PC, 38분): 화로·레벨 3까지 통과하고 첫 보스 전조는 8:55(옛 순서 웹 7:55~10:01)였지만, 수호자에게 레벨 4로 들어가 10분 동안 7번 쓰러져 못 잡았다(가장 낮은 수호자 체력 123/650). 안내가 차례라 그 뒤 목표 7개가 모두 실패로 나왔다(통과 18, 실패 8, 막힘 0). 옛 순서의 두 웹 실행도 레벨 4로 들어갔지만 한 번은 한 번 쓰러지고, 한 번은 쓰러짐 없이 이겼다. 헤드리스 8시드도 새 순서에서는 수호자를 5시드만 잡는다(옛 순서 6, 옮겨진 목표의 경험치를 못 받고 일찍 오기 때문). 수호자 전 사냥이 300초에 끝나 레벨 5(권장 + 2)에 못 닿았으므로 480초로 늘렸다. 지표 표의 쓰러짐이 1로 나왔던 것(웹 봇은 쓰러져 있는 동안 길잡이를 부르지 않아 못 셈)은 플레이어의 쓰러짐 횟수(`Player.Falls`)로 세게 고쳤다.

**물약 4개로 바꾼 뒤 웹 실행**(배포 bc90087, PC, 35분): 수호자 전 사냥을 늘려 레벨 5로 들어갔지만 340초 동안 8번 쓰러져 못 잡았다(가장 낮은 수호자 체력 197/650, 쓰러질 때마다 수호자가 다시 차서 처음부터). 통과 18, 실패 8(수호자 뒤 목표가 차례 때문에 모두 실패), 막힘 0, 첫 보스 전조 9:57. 지표 표의 쓰러짐이 10으로 바르게 나온다(`Player.Falls`). 웹 수호자전은 옛 순서 2번 이김, 새 순서 2번 짐으로 판이 적어 순서 탓인지 운인지 가를 수 없다. 숫자 판단은 헤드리스 여러 시드로 한다(문서 세션의 24시드: 옛 순서 19번, 새 순서 17번, 물약 4개 뒤 18번 처치). 웹 봇은 바닥 예고 말고는 피하지 않고 체력 50% 아래에서 물약만 마셔서 사람보다 수호자에게 약하다.

**요리·부탁 단계를 넣은 웹 실행**(2026-11-12, 배포 7a52584, PC, 512칸 지도): 목표 1~17 가운데 동굴 수호자만 실패했다(레벨 6으로 2번 쓰러지고 11분 안에 못 잡음, 실패로 적고 `guide bed`로 안내를 넘겨 이어서 봄). 돌 바닥은 곁에 맨바닥이 없으면 길잡이로 맨바닥에 가서 깐다(작업대가 마을 길 위에 서는 일). 낚시는 흙 동굴 물에서 15번 낚아채 송사리 14, 화로에서 생선 구이, 상인에게 판 뒤 그날의 부탁(버섯 포자 10)을 상인의 [부탁] 쪽 "필요한 것:"에서 읽어 [사기]로 사고 [건네기]. 그날의 부탁은 목표 목록에 늘 나오지는 않아서 상인의 쪽에서 읽는다. 다른 부탁(딸기 주스 등)은 봇이 모을 줄 모르고 보고서에 적는다.

**봇이 찾은 게임 쪽 문제**:

1. **"돌 바닥 깔기"와 "밭 갈기"가 시작하자마자 이뤄진다**: `place:` 조건이 월드 어디에든 그 칸이 있으면 맞는데(`GuideFacts.HasTile`), 이야기의 장소가 처음부터 그 칸을 깔아 둔다(오두막·항구·신전의 바닥이 돌 바닥, `places.csv`의 floor 열, 오두막 텃밭이 흙). 여덟 시드 모두 0:00에 맞았다. 안내가 그 목표에 오면 아무것도 안 해도 넘어간다. 플레이어가 놓은 칸만 세야 한다(안내 쪽 일, 다른 세션에 넘김)
2. **수호자를 권장 레벨(3) + 2로도 여섯 번 쓰러지는 판이 있다**: 옛 순서 시드 2·6, 새 순서(수호자가 낚시·상인·채굴 기술보다 앞) 시드 1·6·8과 웹 한 번. 봇의 회피가 약한 탓이 크지만, 레벨 5~6의 구리 장비로는 수호자가 판에 따라 벅차다는 신호일 수 있다. 사람 기록과 대조할 것

**남은 문제**:

- 휴대폰(`firstphone`)은 새 봇으로 아직 돌리지 않았다
- 침대 재료(슬라임 젤)를 사냥으로 모으다 슬라임을 못 찾고 막히는 판이 있다(시드 2·7, 막힘 보고서에 남음)
- 보스전은 바닥 예고 피하기와 곁에서 휘두르기, 스킬 쓰기뿐이다(돌진·투사체 피하기 없음). 웹에서 수호자를 못 잡으면 안내가 차례라 그 뒤 목표가 모두 실패로 나온다. 다음에 볼 것: 돌진 피하기(체력이 낮으면 물러나 쉬기는 2026-11-24에 헤드리스 봇에 넣었다. 웹 봇은 아직)

### 첫 1시간 봇: 멈춘 자리와 남은 문제 (2026-11-10)

2026-11-11: 아래 1~4는 위의 "상태로 움직이는 봇"으로 바꾸며 풀었다(몬스터를 상태로 찾고, 바위·광맥을 길찾기로 찾고, 보스 전 레벨 +2, 젤은 사냥으로). 기록으로 남긴다.

### 첫 1시간 봇: 멈춘 자리와 남은 문제 (2026-11-10)

사람 결정(2026-11-10): 봇을 고치고 다시 돌리는 일이 토큰을 많이 써서, 여기서 멈추고 요청이 있으면 별도 세션에서 이어 간다. 월드가 판마다 달라 막히는 곳도 판마다 다르다. 다섯 판의 결과(`node DevTools/WebPlaytest/sweep.js --only hour`):

- 가장 멀리 간 판: 목표 1~15(동굴 수호자 79초, 쓰러짐 0번, 레벨 6)까지 이뤘고 목표 16 침대에서 멈췄다(슬라임 젤 부족)
- 고친 것: 채굴 기술 단계에서 마을 광장 밖으로 걸어 나가기(벽 0번 → 237번), 화로·침대 재료를 모자라면 더 모으기, 놓기 전에 쓰러졌으면 일어나기, 사냥 중 길·부두·선로 걷기, 40초 동안 몬스터가 안 보이면 `goto monster`(점검 장면에 더한 명령), 수호자 전 레벨 5까지 사냥
- 남은 문제(다음 세션에서 볼 것):
  1. **사냥에서 몬스터를 거의 못 만난다**: 판마다 "사냥 0마리". 마지막 판(66b9100)에서도 0마리였고 보고서에 `goto monster`로 옮겨졌다는 줄이 없다. `hunt()`가 그 가지에 닿지 않는 까닭부터 본다(`sweep.js`의 `const hunt`). 시험으로 재 보면 시작 지점 20칸 안의 몬스터는 장소가 있든 없든 평균 0~1마리, 35칸 안은 5~6마리다
  2. **첫 돌 10개**: 마지막 판은 131초 안에 돌 10개를 못 모아 목표 2부터 멈췄다(마을 광장에서 바위를 못 찾은 듯). `mine()`의 광장 밖으로 걸어 나가기가 첫 단계에서도 듣는지 본다
  3. **수호자를 낮은 레벨로**: 레벨 3~4에서는 5~8번 쓰러지고, 레벨 6 이상이면 잡는다. 1번이 풀려야 레벨을 올리고 간다
  4. **침대 젤**: 슬라임 젤 3이 드는데 사냥이 안 되면 모이지 않는다(1번과 같은 뿌리)
- 목표는 차례로 이뤄야 해서, 하나가 막히면 그 뒤 목표가 모두 실패로 나온다. 보고서의 "N초 목표 … 못 이룸 → 지금 목표 M"에서 처음 막힌 곳을 찾는다

`sweep.js --only depth`(2026-11-24, `Docs/BiomeRework.md` 묶음 B0, 서 있는 것의 깊이): PC와 휴대폰 세로에서 `scene depth`의 방목장(서쪽 7×7 울타리, 남쪽 줄의 가로 문, 동쪽 줄의 세로 문, 북동의 버섯 나무, 남동의 집)을 깔고, 상태(`depth`)로 모서리(6·12)·T자(14·7)·십자(15)·곧은 줄(10·5)·문으로 이어진 모서리(3)·가로 문(1)·세로 문(0)의 모양을 읽는다. 서 있는 것이 다 그려졌는지(뺀 것 0, 상한 PC 400·휴대폰 250 안), 그림이 아틀라스 한두 장에 모였는지, 버섯 나무 뒤에서 갓이 흐려지고 옆에서는 그대로인지, 집 뒤에서 지붕이 흐려지는지, 메뉴 → [설정] → [물체 뒤 흐리게]를 진짜로 눌러 끄면 지붕이 그대로인지, 울타리 바로 뒤에서는 울타리가 앞(정렬 순서가 큼)이고 바로 앞에서는 사람이 앞인지, 세로 문 안에 서면 열리는지(모양 2)를 확인한다. 사진: `depth-pen`, `depth-tree`, `depth-house`, `depth-setting`, `depth-house-off`, `depth-behind`, `depth-gate`. 흐려짐의 손맛은 사람에게.

## 실행 시험: 설치판이 스스로 해 보기 (2026-12-28)

웹 데모에서는 안 나고 설치판에서만 나는 오류를 잡는다(화염구를 쓰면 Windows에서 화면이 멈추던 오류가 시작). 빌드한 게임이 켜지자마자 혼자 논다: 시작 화면 9쪽, 시험장에서 16직업의 모든 스킬·필살기, 무기 기술, 창(마우스 크기와 휴대폰 세로 크기), 보스마다 등장·모든 패턴·국면·쓰러짐, 스킬 갈림 ㄱ·ㄴ, 마지막으로 게임의 모든 형식을 한 번씩 준비시킨다. 오류가 나도 멈추지 않고 어느 단계에서 났는지 적고 다음으로 간다.

**돌리는 법**

- 저절로: Actions의 **Native build**가 끝날 때마다 **Run test**(`.github/workflows/run-test.yml`)가 이어 돈다. Windows는 그 빌드 파일 그대로, 안드로이드는 같은 커밋으로 시험용 APK를 새로 만들어 에뮬레이터에서. 다른 워크플로라서 실패해도 릴리즈 초안은 그대로 올라간다.
- 손으로: Actions > **Run test** > **Run workflow**. 고른 브랜치를 직접 빌드해 시험한다. `patched`를 켜면 `DevTools/SmokeTest/known-faults/*.patch`를 그 빌드에만 입힌다(알려진 고장 뒤에 가려진 오류를 찾으려고. 고장을 진짜로 고치면 그 패치를 지운다. 2026-12-28에 모두 고쳐 지금은 패치가 하나도 없다. 새로 생기면 그 폴더를 만들어 넣는다).
- 내 PC에서: `pray-to.exe -smoketest C:\빈폴더`(`-smoketest-minutes 분`, 기본 40). 저장과 설정은 그 폴더의 `play/`에만 쓰고 내 저장은 읽지도 쓰지도 않는다. 다만 Unity가 창 크기를 레지스트리에 남길 수 있다.

**결과 읽기**: 실행 페이지의 요약에 오류 목록(메시지, 횟수, 난 단계, 스택)과 해 본 수·못 해 본 것이 나온다. 사진과 로그는 Artifacts의 `smoketest-windows`·`smoketest-android`(2주). `test/progress.txt`의 마지막 줄이 멎은 곳이다. 안드로이드(IL2CPP)에서는 정적 초기화 오류가 `Couldn't extract exception string ... TypeInitializationException`으로만 나오고 스택이 비어, 어느 클래스인지는 같은 커밋의 Windows 결과로 본다. 요약은 `DevTools/SmokeTest/summarize.py`가 만들고, 오류가 하나라도 있거나 끝까지 못 돌면 실패다.

**조건**: 시험 컴퓨터에 그래픽 카드가 없어 Windows는 WARP(프로세서로 그리는 Direct3D 11), 안드로이드 에뮬레이터는 SwiftShader로 그린다(에뮬레이터 기본은 OpenGL ES 3.0까지라 3.1이 필요한 Unity가 시작하지 못한다. `-feature GuestAngle`로 켜야 된다). ARM 번역기는 Unity 엔진의 잠금 대기 명령(`sevl`)을 몰라 두 스레드가 겹치는 순간 게임이 꺼진다(로그의 `Undefined instruction 0xd50320bf`). 그래서 `play.py`가 에뮬레이터에 설치된 시험용 앱의 `libunity.so`에서만 그 대기를 뺀다. 진짜 휴대폰에서는 나지 않는 일이고, 그 밖의 엔진과 게임 코드는 그대로다. 또 에뮬레이터는 켜졌다고 한 뒤에도 설정을 바꾸며 화면을 다시 만들 때가 있고, 그러면 Unity가 게임을 끝낸다. 그래서 설정이 가라앉은 뒤에 켜고, 시작 3분 안에 그렇게 끝나면 두 번까지 다시 켠다(보고에 적힌다). 그리는 코드는 진짜로 돌지만 그래픽 카드·드라이버마다 다른 문제와 성능은 알 수 없다. Unity 6.5부터 x86_64 안드로이드 빌드가 없어져 시험용 APK도 ARM64이고, 에뮬레이터의 Google APIs 이미지가 ARM을 옮겨 돌린다. 시험용 APK는 앱 아이디가 다르고(`com.prayto.smoketest`) `SMOKE_TEST`를 정의한 것이라, 배포하는 APK에는 시험이 켜지는 길이 없다.

**걸리는 시간**(빌드 빼고): Windows 24분(0.191.0, 사진 569장, 오류 0). 안드로이드 73분(0.191.0, 사진 569장, 오류 0; 빌드까지 1시간 40분쯤, 실행마다 다르다). 처음에는 40분에서 끊겨 보스 14~17종과 갈림의 절반 넘게를 못 했고(0.190.0), 2026-12-29에 110분(`SmokeTest.AndroidMinutes`)으로 늘렸다. 시간이 모자라 못 한 것은 요약의 "못 해 본 것"에 나온다.

**하지 않는 것**: 몬스터 종류 전부, 던전·생물군계 돌기, 보통 세계 만들기·저장·이어 하기, 온라인 협동, 쓰는 순간이 없는 패시브 스킬 7개.

코드는 `Client/SmokeTest.cs`(켜기·기록)와 `SmokeTest.Steps.cs`(할 일). 직업·스킬·보스는 시트에서 읽으므로 늘어도 저절로 들어간다. 새 창은 `OpenWindows`에 더한다.

## 게임 쪽 원격 조종 (`Client/Playtest.cs`)

페이지가 `unityInstance.SendMessage("Game", "Playtest", "<명령; 명령>")`을 부르면 혼자 하기에서만 듣는다(다른 사람이 있는 게임에서는 듣지 않는다). 명령마다 콘솔에 `[playtest] ...`로 답한다.

| 명령 | 하는 일 |
|---|---|
| `solo` | "playtest"라는 새 월드와 캐릭터로 혼자 하기를 시작한다(기본 외형) |
| `title [쪽]` | (2026-11-25, T3) 시작화면의 쪽을 연다: `main`, `characters`, `make`(새 캐릭터), `worlds`, `newworld`, `together`, `saves`, `settings`, `keys`. 보고의 `title`·`loadTip`·`loadBiome`·`loadMonsters`·`leaveAsked` |
| `scene combo\|machines\|defense\|rift\|skylight\|set` | PlayMode 장면(`FeatureTests`)처럼 둘레를 꾸민다 |
| `clock <날> <시>`, `weather clear\|rain\|storm\|fog` | 시계를 옮긴다 |
| `give <재료> <개수>`, `potion <소모품> <개수>`, `drink <소모품>`, `mana <양>` | 가방과 마나 |
| `spawn <몬스터> <dx> <dy> [생명력]` | 곁에 몬스터를 둔다 |
| `hero <무기 id\|none> [dx dy]` | 그 무기를 들고(none은 맨손) 그 방향에 튼튼한 슬라임 셋을 두고 공격을 누르고 있는다(주인공 무기별 모션, `sweep.js --only hero`) |
| `spare <무기 id\|none>`, `swap` | 보조 무기 끼우기·빼기, 무기 바꾸기(X 키·단추와 같은 길). 상태 보고의 `weapon`·`spare`·`weaponKind`, 단추 목록의 `swap`. `sweep.js --only weapons` |
| `shield <방패 id>`, `shield <방패 id> bag`, `shield none` | 기사의 방패 칸에 끼우기, 가방에 넣기, 벗기. 기사가 아니면 끼우기는 거절한다. 상태 보고의 `shield`(방패 칸의 id)·`shieldHeld`. `sweep.js --only knightclass` |
| `art`, `art up`, `art ready` | 손에 든 무기의 기술(V·단추와 같은 길), 모은 것 떼기, 모든 종류의 대기 비우기. 상태의 `art`·`artTicks`·`artClientSeconds`·`artGoing`·`artsShown`·`lastArt`, 단추 목록의 `art`. `sweep.js --only arts` |
| `roll`, `rollhit <양> <틱>`, `scene roll` | 구르기(키나 단추를 누른 것처럼. 걷는 쪽, 없으면 바라보는 쪽), 다음 구르기의 그 틱째에 들어오는 타격(무적 안팎 확인), 동쪽으로 구를 바닥 줄과 8칸 앞의 벽. 상태 보고의 `rolls`·`dodges`(호스트가 받은 구르기, 흘린 타격), `rolling`·`dodging`, `rollsShown`·`dodgesShown`(화면이 보인 것). `sweep.js --only roll` |
| `skillrow a\|b`, `autoskill <id> on\|off`, `skillset save\|load <1-3>` | 스킬 칸 여덟(2026-12-03): 보이는 줄 바꾸기, 칸에 든 소환·강화 스킬의 자동 켜고 끄기, 세트 저장·불러오기(싸우는 중 불러오기는 `error skillset`). 상태 보고에 `skillRowB`, `skillKeys`, `autoSkills`, `clientAuto`, `skillSets`, `clientSkillSets`, `inCombat` |
| `attack on\|off [x y]`, `skill <칸>`, `touch on\|off`, `bag on\|off\|<탭 이름>` | 조작. `bag 재료·제작`처럼 옛 가방 탭 이름을 주면 그 탭이 지금 있는 곳을 연다(장비·재료·제작·상자·상인은 가방, 스킬·특성·캐릭터·일지·지도는 제 화면, U2). `bag off`는 그 가운데 열린 화면을 닫는다 |
| `screen <이름>\|off\|hub` | 화면을 이름으로 연다(가방, 스킬, 특성, 캐릭터, 일지, 지도. `skills`처럼 영어도. U5부터 일지의 쪽 이름 목표·이야기·소문·도감·업적은 일지를 그 쪽으로 연다), `off`는 닫기, `hub`는 터치 [메뉴] 허브. 상태 보고의 `window`(열린 화면 이름, 없으면 빈 글), `hub`, `meet`(G가 지금 할 일), `bagPage`, `talking`, `ui.window`(열린 화면의 자리) |
| `codex monsters\|bosses\|items`, `codex <종류>:<id>` | (2027-01-02) 도감을 그 묶음이나 그 쪽으로 연다: `monster:slime`, `boss:cave_warden`, `gear:copper_sword`, `material:stone`, `consumable:<id>`, `rune:<id>`. 지금 자리는 보고의 `records` |
| `screen 상점\|상자\|작업대\|모루`, `talk merchant`, `scene encounter` | (2026-11-22, `Docs/UiRework.md` U3) 만남 화면을 이름으로 연다(`shop`·`chest`·`station`·`anvil`도). 그 물건이 손 닿는 곳에 없으면 다음 프레임에 닫힌다. `bag 상인`·`bag 대장장이`처럼 상인 이름·역할은 상점, `bag 상자`는 상자 창이다. `talk merchant`는 손 닿는 상인과 말한다(단추나 G처럼). `scene encounter`는 둘레에 바닥을 깔고 서쪽에 상자, 동쪽에 작업대, 북쪽 두 칸에 모루를 놓고 돌·구리 광석·강화 정수·철 주괴를 준다. 상태 보고의 `talking`, `talkTyping`(대사가 아직 찍히는 중), `talkLine`("2/5"), `portrait`("merchant:Happy", 없으면 빈 글), `shopTab`(사기·팔기·선물·부탁·이야기), `shopkeeper`(손 닿는 상인 이름), `ui.talk`(대화 상자 자리). `report.bag`은 만남 화면도 참이다(가방이던 탭이라서), `bag off`는 그것도 닫는다 |
| 보고의 `growth` | (2026-11-22, `Docs/UiRework.md` U4) 성장 화면의 상태: `zoom`(특성 트리의 한 칸 점수), `panX`·`panY`(트리를 옮긴 만큼, 점), `sky`(하늘을 그린 자리, 점), `passive`(고른 점 이름), `skill`(고른 스킬 id), `sheet`(휴대폰 세로에서 고른 스킬 시트가 열렸나), `drawer`("지금 배울 수 있는 점" 서랍이 열렸나), `placing`([칸에 넣기]로 칸을 기다리는 스킬 id). 스킬 칸 단추는 `스킬 칸 1`~`4`(줄 `스킬 칸`), 트리의 별은 점 이름(줄 `특성 트리`), 서랍 줄은 "이름: 올리는 것"(줄 `지금 배울 수 있는 점`), 확대 단추는 `확대`·`축소`·`가운데로` |
| 보고의 `records` | (2026-11-22, `Docs/UiRework.md` U5) 기록 화면의 상태: `section`(일지의 쪽: 목표·이야기·소문·도감·업적), `group`(도감의 묶음: 몬스터·보스·아이템), `entry`(도감에서 펼친 쪽의 id, 목록이면 빈 글), `words`(찾는 글자), `listed`(목록에 나온 수), `tracked`(목표 목록이 따르는 것: `side:<곁이야기>`, `story:<상인>`, `request:<상인>`, 지도의 `pin`, 없으면 빈 글), `zoom`(지도의 한 칸 점수), `cx`·`cy`(지도 가운데 칸), `view`(지도를 그린 자리, 점), `hidden`(범례에서 끈 이름들), `mark`(카드가 뜬 표시 이름), `focus`([지도에서 보기]로 연 곳의 이름). 일지 목차는 줄 `일지`의 쪽 이름, 도감 묶음은 줄 `도감 묶음`, 찾기 칸은 `도감 찾기`(줄 `도감 찾기 줄`, [뒤로]·`찾기 지움`도), 그림 칸은 줄 `도감`의 이름, 종류는 줄 `도감 종류`, 더 거르기는 줄 `도감 거르기`·`도감 무기 종류`·`도감 부위`·`도감 단계`·`도감 등급`, 쪽의 속성 칸은 줄 `도감 속성`(`화염 ▲ 약점 25%`, 모르면 `화염 ?`), 누르는 줄은 줄 `도감 줄`의 이름, 쪽지의 단추([지도에서 보기], [추적], [추적 그만], [마친 목표 보기 (n)])는 그 쪽지 제목 줄, 지도 표시는 줄 `지도 표시`의 이름, 범례는 줄 `범례`, 확대 단추는 줄 `지도`의 `확대`·`축소`·`가운데로`, 카드의 [여기로 길 안내]·[길 안내 그만]·[이동]은 표시 이름 줄 |
| `bag move <칸> <칸>`, 보고의 `dragging`과 인벤토리의 `bagSlots`·`shownSlots` | (2026-12-03, `Docs/UiRework.md` 가방 칸과 끌어 놓기) 가방 칸(0부터)을 옮긴다. 빈 칸이면 옮기고 찬 칸이면 바꾼다(끌어 놓기와 같은 명령). `dragging`은 지금 끄는 것의 이름(없으면 빈 글), `bagSlots`(호스트)·`shownSlots`(클라이언트)는 칸마다 든 것의 id를 쉼표로(빈 칸은 빈 글). 단추 이름: 빈 칸 `빈 칸 N`(1부터), 빈 장비 칸 `빈 반지`·`빈 투구` 등, 끄는 동안의 줄 `끌기`에 `퀵슬롯 칸 1`~`6`·`버리기 칸`, 상자 창의 `상자 칸`·`가방 칸`. 시험의 끌기는 `lib.js`의 `h.dragTo`(PC 마우스, 휴대폰 터치: 0.4초 누르고 옆으로 먼저) |
| 보고의 `bagFilter`·`card`·`quick`·`buffs`·`deathCause`와 `ui`의 `hud`·`buffs`·`death`·`banner`·`hub`·`lowHealth`·`foldedByHand` | (2026-11-22, `Docs/UiRework.md` U6·U7) 가방의 칩(전체·장비·재료·먹을것·놓을것), 고른 것의 카드 제목(없으면 빈 글), 퀵슬롯마다 든 것의 이름(쉼표로, 빈 칸은 빈 글), HUD 버프 아이콘의 이름들, 쓰러뜨린 것의 이름(아는 때만). `ui`에는 HUD 상자, 버프 줄, 쓰러짐 카드, 배너 띠, 열린 메뉴 판의 자리(점)와 낮은 생명력의 붉은 가장자리 세기(0이면 없음), 목표 목록을 손으로 접었는지. 명령 `bag filter <칩>`, `tracker fold|unfold`, `screen 설정`. 단추 이름: 칩 `분류: 전체` 등(줄 `분류`), 카드의 [장착]·[버리기]·[벗기]·[놓기]·[심기]·[먹기]·[잠그기]·[퀵슬롯 1]~[6]은 카드 제목 줄, 버프 아이콘은 줄 `버프`의 이름, [목표 접기]·[목표 펴기]·[일지 열기], 쓰러짐 카드의 [집에서 일어나기]·[입구에서 일어나기], 문 위의 [문 잠그기]·[잠금 풀기]·[고치기 (…)](PC는 G가 할 것에 "(G)") |
| `hearts <사람> <호감>` | 그 사람(merchant, blacksmith, fisher)과 그만큼 호감 |
| `classes <id,id> [순서]` | 작업대와 레벨의 클래스 칸 없이 바로 그 클래스로(순서: 칸마다 클래스 스킬 목록의 몇 번째). 새 캐릭터는 클래스가 없어서(2026-11-09) `startSolo`가 안내 봇이 아니면 `classes warrior,fire_mage`를 보낸다 |
| `learn <스킬>`, `teach [단계]` | 포인트로 스킬 하나 배우기(단추와 같은 규칙), 클래스의 모든 스킬을 그 단계로 가르치기(포인트 없이) |
| `resetskills` | 스킬 초기화(모두 되돌리기와 같은 규칙, 드는 금화는 먼저 준다). 필살기 둘째를 배워 보려고 |
| `fork <스킬> <1\|2>` | 5단계 갈림길 ㄱ(1)·ㄴ(2) 고르기(단추와 같은 규칙, 고른 뒤엔 `refused`). 상태의 `forks`(호스트)·`clientForks`(클라이언트)에 `id:n` |
| `scene summoner` | 소환사(W1): 동쪽 4~6칸 튼튼한 슬라임 여섯(소환수가 떠도는 범위 밖). 상태의 `minions`(소환수 수)·`minionFar`(주인에게서 가장 먼 칸)·`minionsAtEnemy`(적 곁의 소환수)·`branches`(갈래 비트 1 정령·2 마수·4 환수) |
| `scene cryo` | 빙결술사(W1): 동쪽 1.5~2칸 튼튼한 슬라임 넷(서리 고리 안). 상태의 `frostStacks`(가장 많은 냉기 층)·`frozen`(언 적 수)·`shatters`(깬 수)·`ice`(얼음벽 칸) |
| `scene electro` | 전격술사(W1): 동쪽 2~7칸에 느슨한 줄로 튼튼한 슬라임 여섯(튀는 거리 안). 상태의 `shocked`(감전된 적 수)·`paralyzed`(마비된 적 수)·`storms`(피뢰침·장·낙뢰·필살기가 선 수) |
| `scene ranger` | 레인저(W1): 동쪽 3~6칸 튼튼한 슬라임 넷. 상태의 `markStacks`(가장 많은 표식 층)·`markedClient`(클라이언트에 표식이 보이는 적 수)·`springsClient`(클라이언트에 보이는 샘 수)·`toggleOn`(자세·오라가 켜졌는지) |
| `scene gunner` | 총사(W3): 동쪽 3~7칸 튼튼한 슬라임 여섯(한 줄에 앞뒤로 선 것 둘). 상태의 `aim`(호스트의 조준 단, 총사가 아니면 −1)·`coversShown`/`kegsShown`(화면에 선 엄폐물·화약통)·`aimingShown`(겨눔 선)·`loosedShown`·`skillRoundsShown`(스킬이 쏜 탄). `sweep.js --only gunner` |
| `scene hunter` | 사냥꾼(W3): 동쪽 4~6칸 튼튼한 슬라임 다섯이 걸어온다(`monsters go`). 상태의 `trapBag`(덫 주머니, 사냥꾼이 아니면 −1)·`snares`/`caught`(호스트의 덫·걸린 적 수)·`trapsShown`·`fencesShown`·`decoysShown`·`caughtShown`·`huntGroundsShown`·`sprungShown`(화면에 그려진 수). `sweep.js --only hunter` |
| `scene artillery` | 아틸러리(W3): 동쪽에 튼튼한 슬라임들. 상태의 `ammo`(탄약, 아틸러리가 아니면 −1)·`turrets`(호스트의 포탑 수)·`turretsShown`·`turretShotsShown`(포탑이 쏜 탄)·`shellsShown`(떨어지는 포탄)·`cratesShown`·`bunkersShown`·`missionsShown`·`focusedShown`(화면에 그려진 수). `sweep.js --only artillery` |
| `scene alchemist` | 연금술사(W3): 동쪽에 튼튼한 슬라임들. 상태의 `mixing`(이어진 조합 수, 연금술사가 아니면 −1)·`flaskPools`(호스트의 장판 수)·`flaskPoolsShown`·`flasksShown`(날아가는 병)·`mixesShown`(조합이 터지는 순간)·`soakedShown`(버프가 남은 동료 표시). `sweep.js --only alchemist` |
| `scene priest` | 프리스트(W1): 동쪽 4칸 튼튼한 슬라임 셋. 상태의 `mechanic`이 `faith`, `holyFields`(신성 장판 수)·`holyShield`(보호막 양)·`springsClient`·`toggleOn` |
| `scene berserker` | 버서커(W1): 바로 앞(동쪽 1.5칸) 튼튼한 슬라임 셋과 5칸 하나(사슬 끌기). 상태의 `mechanic`이 `rage`, `whirling`(회오리 도는 중)·`berserkPain`(고통 무시가 미룬 피해)·`buffsOn`(켜진 칸 수) |
| `scene bosscontrol` | 보스 제어(W1 R4 뒤): 동쪽 4칸에 동굴 수호자(생명 50만, 둘레 6칸 경기장), 바로 앞 튼튼한 슬라임 셋. 상태의 `feared`(겁먹은 몬스터)·`bossesSlowed`·`bossesHeld`(느려진·전조가 밀린 보스)·`dauntedClient`(화면이 아는 겁먹음·느려짐)·`struckMinions`(맞을 수 있는 소환수)·`minionHealth`(그중 가장 낮은 생명 몫) |
| `report` | 상태 한 줄(JSON) |
| `solo <이름> keep` | 저장본을 지우지 않고 이어서 시작한다 |
| `probe on`, `buttons` | 마지막 프레임에 그린 단추마다 글자, 줄(앞에 쓴 이름), 화면 위치(점), 눌리는지, 목록에서 보이는지(JSON). 스킬 칸·물약·구르기·퀵슬롯도 `skill N`, `potion`, `roll`, `quick N`으로 |
| `texts` | HUD 줄(경험치 막대 글자, 상태 상자의 줄, 미니맵 아래 글자, 목표 목록 "목표 1/44: 돌 10개 모으기 (0/10) 보상: …"), 왼쪽 아래 줄(획득·알림), 가운데 배너, 떠 있는 글, 메뉴의 알림 줄(JSON) |
| `goto spawn\|<dx> <dy>\|boss <id>\|biome <이름>\|tile <칸>\|near <칸>` | 옮긴다. `near`는 그 칸 곁에 서서 바라본다 |
| `goto room <역할> [생물군계\|any] [n]` | 그 역할의 방으로(생성기 2판). 시작 방에서 가까운 것부터 n번째. 방 가운데나, 조각이 가운데에 있으면 그 문 밖에 선다 |
| `goto road <n> [퍼센트]`, `goto byway <n>` | 방으로 된 지도의 n번째 길의 그만큼 간 곳(기본 50%), n번째 샛길의 금 간 벽 몇 걸음 앞(`GeneratedWorld.Roads`) |
| `rooms` | JSON: 생성기 판, 방 수, 역할마다 방 수, 조각 낀 방, 금 간 벽 지름길, 길 수(`roads`), 길이 지나는 방 수(`roadRooms`), 샛길 수(`byways`)와 금 간 벽이 있는 샛길(`bywayWalls`) |
| `room <역할> [생물군계\|any] [n]` | JSON: 그 방의 자리, 조각, 깊이, 시작 지점에서 걸어서 닿는 걸음 수(`steps`, 없으면 -1), 숨은 방·자물쇠 방의 안쪽이 닫혔는지(`shut`) |
| `scene ice\|quicksand` | 플레이어 동쪽으로 얼음(모래늪) 바닥 12칸과 끝의 벽 |
| `packs`, `goto pack`, `scene pack` | (2026-11-22, `Docs/WorldRework.md` 묶음 2-1) JSON: 80칸 안의 무리마다 방·역할·생물군계·종류·크기·선 수(`standing`)·방 안에 선 수(`inRoom`)·쫓는 수(`chasing`)와 그 가운데 제 시야 밖의 수(`unseen`)·알아차렸는지, 떠돌이 수, 들판 몬스터 수(`field`), 48칸 안의 수(`near`), 상한(`partyCap`·`hostCap`), 화면이 띄운 느낌표 수(`alertsShown`, 상태 보고에도). 가장 가까운 무리의 바깥쪽 3칸에 선다(무리 대부분이 시야 밖). 동쪽에 슬라임 다섯을 한 무리로 놓는다(방이 없는 월드에서도) |
| `pois`, `usepoi`, `goto poi <종류\|역할> [n] [칸]`, `goto crack [n]`, `goto lock [n]` | (2026-11-22, `Docs/WorldRework.md` 묶음 3a·3b) JSON: 볼거리 수(종류마다), 연 것(`opened`), 오늘 기도한 제단 수, 손 닿는 볼거리(`inReach`), 축복(`blessing`·`blessingSeconds`), 잘 쉼(`restedSeconds`), 마지막 야영지(`lastCamp`), 화면이 아는 연 것과 축복(`clientOpened`·`clientBlessing`), 가까운 여섯의 id·종류·자리·거리·아직 주는지·칸. `usepoi`는 [열기]·[기도하기] 단추와 같은 일을 한다. `goto poi`는 아직 주는 n번째로 가까운 것(`camp`·`shrine`·`chest`·`cart` 또는 방 역할 `treasure`·`hidden`·`locked`·`trap`)의 손 닿는 바닥에, 칸을 주면 시작 지점 쪽으로 그만큼 떨어져 선다. `goto crack`은 바위 속 숨은 방의 금 간 벽 앞, `goto lock`은 자물쇠 방의 흑요석·공허석 벽 앞에 그 벽을 보고 선다(2026-11-22부터 방에서 걸어 들어가 찾는다: 금고 조각의 자물쇠는 조각 문 안쪽에 있다, `RoomGraph.LockOf`) |
| `talk`, `rumors`, `guidance rumor\|arrow`, `quickrest on\|off` | (2026-11-22, `Docs/WorldRework.md` 묶음 4c) `talk`는 손 닿는 이야기 인물에게 단추처럼 말을 걸고 JSON으로 대화 줄과 소문 줄을 준다. `rumors`는 JSON: 메뉴의 두 선택(`rumors`, `quickRestChoice`)과 돌고 있는 월드의 회복(`quickRest`), 들은 소문(종류·번호·날), 첫 장인지, 이야기가 이끄는 곳과 그곳을 아는 정도(`Known`·`Path`·`Rumor`), 아레나마다 아는 정도, 목표 목록의 이야기 줄, 생명력. `guidance`는 메뉴의 [길 안내], `quickrest`는 메뉴의 [쉴 때 회복]과 돌고 있는 월드를 함께 바꾼다 |
| `scene depth`, `depth`, `depth at <tree\|house\|behind\|front\|inside\|gate\|beside>`, `depth fade on\|off` | (2026-11-24, `Docs/BiomeRework.md` 묶음 B0) `scene depth`는 플레이어 둘레를 바닥으로 깔고 서쪽에 방목장, 북동에 버섯 나무, 남동에 집을 놓고 몬스터를 세운다. `depth`: JSON으로 서 있는 층이 그린 소품 수(`props`)·꾸밈 수(`decor`)·흐린 잎과 지붕(`faded`)·상한에 걸려 뺀 것(`skipped`)·쓴 렌더러(`renderers`)·목록의 것(`listed`), 아틀라스 쪽 수와 그림 수, 설정(`fade`), 플레이어의 정렬 순서(`selfOrder`), 장면의 기준 칸(`ax`·`ay`), 기준에서 dx −8~7·dy −7~5 안의 서 있는 것마다 `dx`·`dy`·`kind`(Prop·Joined·Gate)·`shape`(이어진 쪽 N1 E2 S4 W8, 문은 가로 1 + 열림 2)·`order`·`alpha`(잎·지붕). `depth at`은 장면의 그 자리로 옮긴다. `depth fade`는 [물체 뒤 흐리게] |
| `viewlate` | (2026-12-28) 상태의 `viewLate`(내 몸이 멎은 뒤 화면이 더 움직인 가장 긴 시간, 초)를 0으로. 구르기나 이동 스킬을 쓰고 다시 읽는다. `sweep.js --only roll`이 0.15초 이하인지 본다 |
| `director [build\|peak\|relax\|rest [긴장도] \| ambush \| raid]`, `traps`, `goto narrow [n]` | (2026-11-22, `Docs/WorldRework.md` 묶음 4b) `director`: JSON으로 감독이 일하는지(`acts`), 상태·긴장도·그 상태로 지난 초·쉬기의 남은 초·다음 보내기와 매복·습격 시계, 빼는 곳인지(`leftAlone`), 정점·쉬기·보낸 떠돌이·매복·습격 수, 보낸 몬스터 수(`hunters`), 쫓아오는 수, 화면이 보인 먼지·울음소리 수, B5c(2026-11-25)의 습격이 닿은 초(`raidReach`·`raidReaches`·`raidMisses`·`raiding`)와 화면 가장자리의 습격 점(`raidDots`·`raidDotsShown`·`raidsOnScreen`). 상태를 주면 그 상태로 둔다. `ambush`는 지금 선 좁은 길에서 매복을, `raid`는 습격을 바로 부른다. `traps`: 가까운 함정 방의 단계·무리·물결, 창살이 내려간 칸(호스트·화면), 갇혔는지, 상자(열렸는지, 칸, 호스트와 화면에서 열 수 있는지), 가방의 장비 수, 화면이 보인 알림·창살 먼지 수. `goto narrow`는 너비 2칸 이하의 긴 통로 가운데에 길을 따라 보고 선다 |
| `dungeon [enter\|leave\|menu\|die\|close]`, `goto gate [n]`, `goto exit [n]`, `goto far`, `scene dungeon` | (2026-11-22, `Docs/WorldRework.md` 묶음 5a) `dungeon`: JSON으로 문 수, 주머니의 칸 수와 줄, 서 있는 던전마다 칸·문·순번·이름·레벨·생물군계·방 수·안의 사람(호스트·화면), 플레이어가 주머니에 있는지와 그 칸(호스트·화면), 곁의 문과 나가는 문, 입구에 섰는지, 모으는 중인지와 화면의 막대, 화면이 깐 주머니가 호스트와 같은지(`pocketSame`), 이름 띠. `enter`·`leave`는 문·나가는 문 위 단추와 같고 `menu`는 [던전 나가기], `die`는 그 자리에서 쓰러뜨리고 `close`는 아무도 없는 던전을 바로 바위로 돌린다. `goto gate`는 n번째로 가까운 문 위에, `goto exit`는 던전 안의 n번째 나가는 문(0은 입구 방) 위에, `goto far`는 끝 방 가운데에 선다. `scene dungeon`은 가까운 문 위에 몬스터를 세워 둔 채 선다 (2026-12-26) 숫자로 찾는 `goto gate`는 보스 굴과 이 사람에게 안 보이는 문(이야기 결말에 따라 옮겨 가는 문)을 건너뛴다 |
| `dungeon use\|kill\|open <id>`, `goto droom <글자> [n]`, `goto chest`, `goto stone` | (2026-11-22, `Docs/WorldRework.md` 묶음 5b) `dungeon`의 JSON에 `run`이 더해진다: 던전의 줄 id와 열쇠, 방 글자, 무리 방 수와 비운 수, 진행(`flags`, 화면의 `clientFlags`·`clientCleared`·`clientState`), 열쇠·주인·상자, 주인의 이름과 생명력, 선 방의 글자(호스트·화면)와 그 방의 몬스터 수(호스트·화면), 곁의 상자·제단(호스트·화면), 끝 상자의 칸(화면), 완주 초·쓰러짐, 완주 띠 수와 띠의 줄, 목표 줄의 길(`goalWay`), 가방의 장비 수. `use`는 상자·제단 위 단추, `kill`은 선 방(둘레 6칸)의 몬스터를 모두 쓰러뜨린다, `open <id>`는 가장 가까운 문의 다음 던전을 그 줄로. `goto droom C 1`은 두 번째 무리 방에 그 방으로 드는 쪽 안에, `goto chest`는 끝 상자 곁에, `goto stone`은 쉼터의 지름길 돌 곁에 선다 |
| `travel`, `mend <줄\|all>`, `stones all`, `waypoints`, `goto station [broken\|fixed] [n]`, `goto wanderer` | (2026-11-22, `Docs/WorldRework.md` 묶음 3c) JSON: 광차 줄마다 길이·고쳤는지·두 역·끊긴 끝·가까운 역까지 거리, 타는지(호스트 `riding`, 화면 `clientRiding`)와 탄 횟수, 위치, 길잡이 돌 수와 열린 수(호스트·화면), 곁의 돌, 떠돌이 상인의 자리·생물군계·오늘 파는 줄 수, 손 닿는 볼거리. `mend`는 그 줄(또는 모두)을 고친다. `stones all`은 모든 길잡이 돌을 연다. `waypoints`는 열린 웨이포인트나 돌 곁에서 목록을 연다. `goto station`은 가까운 역(또는 고치지 않은 줄의 끊긴 끝, 고친 줄의 역)의 광차 곁에, `goto wanderer`는 떠돌이 상인의 노점 아래에 선다. `clock`은 `clock <시>`만 주면 오늘 그 시각이다 |
| `elites`, `goto elite`, `scene elite` | (2026-11-22, `Docs/WorldRework.md` 묶음 2-2) JSON: 80칸 안의 정예마다 등급(`Leader`·`Champion`)·종·이름·접사 줄·생명력·상태·거리·무리 수, 선 야영지 수(`camps`), 화면이 그린 이름표 수(`tagsShown`)와 가장 넓은 이름표(`tagWidest`, 점)와 화면 너비(`screenWidth`), 수호 이음줄 수(`guardLinks`), 경고 표지(`warningSign`). 가장 가까운 정예에게서 플레이어 쪽으로 5칸에 선다. 동쪽 6칸에 불길·수호의 버섯 병정 대장과 슬라임 부하 셋, 서쪽 6칸에 사나운 동굴 딱정벌레 챔피언 셋을 놓는다 |
| `nav wall\|tile <칸>\|near <칸>\|monster [id]\|boss <id>\|fight <id>\|explore\|loot\|at <x> <y>` | 상태로 움직이는 봇의 다음 행동(JSON: `do` move·dig·fight·arrived·wait·noway, `x`·`y` 갈 쪽, `tile` 캘 칸, `goal`, `steps`, `stalled`, `why`). `probe on`일 때만 |
| `sense`, `botreport [이름]`, `botreset` | 봇의 지표(탐색률, 생물군계, 처치, 순간, 목표, 근처 몬스터, 작은 지도), 지표 표(Markdown), 새 실행 |
| `build <칸> <dx> <dy> [방향]`, `fill <dx> <dy> <재료> <개수>`, `look <dx> <dy>` | 칸을 짓고, 기계·상자에 넣고, 칸·기계·상자·작물을 읽는다 |
| `drop item <베이스> [등급] [소켓]\|rune\|potion <id>\|material <id>`, `inventory` | 발밑에 떨어뜨리고, 가방을 읽는다 |
| `speed <틱>` | 혼자 하기 월드를 한 걸음에 그만큼 돌린다(0은 멈춤, 최대 60). 2026-11-21까지 0이 1로 잘려 멈추지 않던 것을 고쳤다 |
| `mob <id> use <공격>`, `mob <id> kill [구역]`, `mob <id> hurt <비율>`, `mob <id> melt`, `mob <id> low <비율>`, `monsters hold\|go` | 가까운 그 종(없으면 바라보는 쪽 3칸 앞에 하나 놓는다)이 `monster_attacks.csv`의 그 공격을 지금 예고한다. 그 구역의 몬스터처럼 쓰러뜨린다(갈라짐은 구역 2부터). 다치게 한다. 화염으로 쓰러뜨린다(얼음 슬라임은 파편 없이 녹는다). 생명력을 그 비율로 둔다(불 박쥐는 0.3 아래면 자폭한다). 몬스터가 스스로는 알아차리지도 공격하지도 않게 한다. 상태 보고의 `mobBlows`(보인 터짐 수), `mobBuried`·`mobMounds`(땅속의 몬스터와 그린 흙무더기), `mobLinks`(대열 이음줄), `explosions`(자폭), `guardedNumbers`(회색 숫자), `poisoned` |
| `boss <id> groggy` | 그 보스를 바로 그로기(지친 자세 4초)로. JSON `bossTired`(지금 지친 자세로 그려지는 보스 수)·`bossBreaths`(헐떡임 수). 웹 점검 구역 `groggy` |
| `boss <id> echoes` | 그 보스의 메아리가 나온 보스들을 쓰러뜨린 것으로 친다. 용사 카일이 메아리를 쓰게 한다 |
| `boss <id> awaken <n>` | 서 있는 보스를 각성 n단계로 바꾸고 체력을 다시 채운다(각성이 있는 보스만). 이어서 `boss <id> fell`을 하면 그 단계를 깬 기록이 남아 다음 단계를 부를 수 있다 |
| `core <베이스> <핵심>` | 그 핵심이 든 장비를 바로 입는다(`core stardust_armor core_hero_kyle`) |
| `hurt <양>`, `boss <id> hurt <비율>`, `xp <양>`, `heal`, `clear`, `equip <베이스...>`, `face <x> <y>\|off` | 싸움과 같은 길로 다치고, 레벨을 올리고, 바라본다 |
| `scene biomes`, `biomes`, `biomes at <lamp\|sac\|cap\|grass\|crystal\|urn\|pillar\|ribs\|cluster\|clam\|leaning>` | (2026-11-24, `Docs/BiomeRework.md` 묶음 B1a) `scene biomes`는 플레이어가 선 생물군계의 소품 한 벌을 둘레에 세운다(북쪽 줄에 하나씩, 켜진 등잔 또는 거대 갓, 장소의 큰 나무). `biomes`는 JSON: `biome`, `generator`, `tint`(빛 색), `glow`, `ambience`(깔린 환경음), `kinds`(9칸 안 소품 종류마다 수), `lit`·`unlit`(등잔), `trees`, `clouds`(포자 구름), `litHere`(선 자리가 6칸 안 빛 안인가), `props`·`decor`·`skipped`·`renderers`(서 있는 층), `rustled`, `motes`/`moteCap`, `critters`/`critterCap`/`critterKinds`, `lamps`(화면 안 등잔·횃불), `cells`(소품마다 `dx`,`dy`,`type`,`kind`,`shape`,`order`,`alpha`). `biomes at lamp|sac`는 꺼진 등잔·포자 주머니 바로 남쪽에 북쪽을 보고, `cap`은 거대 갓 바로 뒤에, `grass`는 가장 가까운 흔들리는 꾸밈 위에 세운다 |
| `scene places`, `places`, `places at <behind\|cap\|under\|hut\|frame\|ring\|beast\|ruin\|temple\|skull\|geode\|arch\|boat\|wheel>` | (2026-11-24, `Docs/BiomeRework.md` 묶음 B1c) `scene places`는 플레이어 둘레를 바닥으로 깔고 북서에 집과 오두막, 북동에 우물·가로등·표지판·긴 의자·화단·상자 더미를 세운다. 남쪽에는 선 곳이 흙 동굴이면 옛 광부 오두막(울타리 마당)과 바위 아래 갱도 입구 틀, 아니면 요정 고리 큰 것과 작은 것. `places`는 JSON: `biome`, `generator`, `looks`·`marks`(둘레의 다시 그린 것·랜드마크 칸 수), `huts`·`frames`·`rings`(생성기가 이 월드에 놓은 수), `under`·`solidUnder`(발밑 칸과 막힘), `skipped`, `renderers`, `cells`(칸마다 `type`, `kind`, `shape`: 1 흙 동굴 그림·2 버섯 숲 그림·0 예전 그림, `alpha`: 지붕의 흐려짐). `places at behind`는 집 바로 뒤로, `at cap`은 고리의 갓 위로, `at hut\|frame\|ring`은 생성기가 놓은 가장 가까운 그 랜드마크 앞으로(없으면 `error … none`) |
| `mob <id> spawn [dx dy]`, `scene sizes`, `sizes` | (2026-11-24, `Docs/BiomeRework.md` B0b) `mob <id> spawn`: 그 종을 몸이 들어가는 자리(기본은 바라보는 쪽 3칸 앞, 6칸 안에서 가장 가까운 곳)에 생명력 5000으로 세운다. 바로 그 자리에 들어가면 그 자리에. 6칸 안에 자리가 없으면(좁은 길의 L·XL) `ok … none`. `scene sizes`: 빛 박쥐(S)·슬라임(M)·큰 슬라임(L)·슬라임 왕(XL)을 동쪽에 들어가는 자리마다, 몬스터는 멈춘 채. `sizes`: JSON으로 20칸 안의 몬스터마다 종·크기 등급(`size`)·반지름·자리·가운데까지 거리(`distance`)와 틈(`gap`)·그 칸의 여유(`room`)와 필요한 여유(`need`)·들어가는지(`fits`)·바위에 겹치는지(`inRock`)·생명력·상태·방 줄(`leash`, 없으면 -1), 화면이 그린 그림의 픽셀(`pixels`×`tall`)·체력 막대 너비(`bar`)·발(`feet`)·배율(`scale`), 그리고 플레이어 칸의 여유(`here`) |
| `mob <id> boss` | (2026-11-29, `Docs/MonsterWarnings.md`) 그 종을 보스가 부른 것처럼 둔다(`Enemy.FromBoss`): 범위 표시가 꺼진 공격도 전처럼 바닥 그림·조준선이 나와, 도형 그림 점검(`mobwarn`)에 쓴다. 상태의 `mobHiddenMarks`(호스트가 놓았지만 그리지 않는 일반 몬스터 장판), `mobWindBacks`(범위 없이 예고하며 뒤로 물러나는 몸, 지난 프레임) |
| `scene b2monsters`, `scene iceslide`, `scene icicles`, `scene sandfall`, `scene dormant`, `b2` | (2026-11-24, `Docs/BiomeRework.md` B2b) 얼음·모래 동굴의 새 종 열을 동쪽에 한 줄로(몬스터는 멈춘 채, 깨운 채), 얼음 길에서 서리 늑대 돌진, 플레이어 위와 곁에 고드름, 묻힌 전갈과 큰 지렁이, 잠든 석상과 매머드. `b2`는 위 `b2mobs`의 JSON |
| `scene b3monsters`, `scene glance`, `scene reflect`, `scene prism`, `scene mimics`, `scene tentacles`, `scene shallows`, `b3` | (2026-11-25, `Docs/BiomeRework.md` B3b) 수정·호수의 새 종 열을 동쪽에 한 줄로(멈춘 채, 깨운 채), 동쪽 4칸 수정 첨탑 기둥, 동쪽 5칸 플레이어를 보는 수정 거북, 북쪽 첨탑 줄 너머 곧바로 쏘는 프리즘 정령, 박쥐와 흉내쟁이 둘의 무리, 물길과 얕은 물의 촉수, 동쪽으로 얕은 물 띠. `b3`는 위 `b3mobs`의 JSON |
| `scene b1monsters`, `scene spores`, `scene torch`, `goto timber [n]`, `director timber`, `b1` | (2026-11-24, `Docs/BiomeRework.md` B1b) 첫 두 생물군계의 새 종 아홉을 동쪽에 한 줄로(몬스터는 멈춘 채), 다친 버섯 병정 곁에서 포자 주머니 터뜨리기, 횃불과 쥐 다섯, 흙 동굴의 너비 3칸 통로로 가서 갱목 매복을 지금. `b1`은 아래 `b1mobs`의 JSON |
| `fxmeter <on\|off>` | (2026-12-27) 이펙트의 무게를 잰다. 켜면 0부터 다시 센다. 상태 `fxMeter`: `frames`·`seconds`·`worstFrame`(가장 느린 프레임, ms)·`hitches`(1/15초를 넘은 프레임)·`lay`·`worstLay`(조각을 놓는 데 든 ms, 합과 최대)·`pieces`(한 프레임의 가장 많은 조각)·`alive`(함께 살아 있던 이펙트)·`drawn`·`draw`(새로 그린 그림 수와 든 ms) |
| `fxalpha <mine\|ally> <0..100>` | (2026-12-26, `Docs/SkillEffects.md` 투명도 설정) 내·동료 이펙트를 그리는 진하기를 바꾼다(화면의 투명도는 100에서 뺀 값). `castfx`·`blast`·`hit` 끝에 `ally`를 붙이면 동료의 것으로 그린다. 상태 `myFx`·`allyFx`(설정값), `playerFxPieces`(그린 플레이어 조각 수), `playerFxStrongest`·`bossFxStrongest`(가장 진한 조각의 진하기) |

단추는 모두 `Ui.Button`·`Ui.LayoutButton`·`Ui.Toolbar`를 거친다(`Ui.cs`). 시험이 `probe on`을 켜 두면 그린 단추를 기억하고, 시험 도구(`lib.js`의 `press`)는 그 자리를 진짜 클릭이나 탭으로 누른다. 목록 밖으로 스크롤된 단추는 마우스 휠로 찾아간다. 새 단추를 만들 때도 이 셋을 쓴다.

웹 페이지(`Assets/WebGLTemplates/Fit/index.html`)는 `window.unityInstance`를 열어 두고, 웹 데모 워크플로는 배포에 `version.txt`(커밋)를 넣어 `--wait`가 기다릴 수 있게 한다.

## 생물군계의 모습 (`biomes`, 2026-11-24)

`Docs/BiomeRework.md` 묶음 B1a(흙 동굴, 버섯 숲)를 웹에서 본다. `node DevTools/WebPlaytest/sweep.js --only biomes`. PC와 휴대폰 세로에서, 생물군계마다:

1. 그 생물군계의 무리 방으로(`goto room pack cave 1`, `goto room pack mushroom 1`). 생성기가 만든 그대로 한 장(사진 `biomes-cave-room`, `biomes-mushroom-room`)
2. `scene biomes`: 플레이어 둘레 17×12칸을 바닥으로 깔고 북쪽 줄에 그 생물군계의 소품을 하나씩, 흙 동굴은 서쪽에 켜진 등잔, 버섯 숲은 남동에 거대 갓, 남서에 장소의 큰 나무. `biomes`의 답으로: 생물군계와 생성기 판(3 이상), 소품 종류가 모두 서 있는지, 모두 서 있는 물체(`Prop`)로 그려지는지, 서 있는 층이 상한(PC 400·휴대폰 250) 안에서 빼지 않고 다 그렸는지, 빛 색(흙 동굴 없음, 버섯 숲 `#A8F06A`), 환경음(`DirtCave`·`Spores`), 몇 초 안에 입자와 작은 생물이 생기고 상한(입자 80·40, 생물 8·5) 안인지, 그 생물군계의 생물뿐인지(사진 `biomes-cave`, `biomes-mushroom`)
3. 흙 동굴: `biomes at lamp`(꺼진 등잔 바로 남쪽, 북쪽을 봄) 뒤 `attack on 0 1`로 한 번 휘두르면 켜진 등잔이 하나 늘고 꺼진 것이 하나 주는지, 선 자리가 등잔 빛 안(`litHere`)인지(사진 `biomes-cave-lamp`)
4. 버섯 숲: `biomes at sac` 뒤 휘두르면 포자 주머니가 사라지고 구름(`clouds`)이 생기는지(사진 `biomes-mushroom-sac`), `biomes at cap`(거대 갓 바로 뒤)에서 갓이 흐려지는지(알파 0.5 아래, 사진 `biomes-mushroom-cap`)
5. `biomes at grass`(가장 가까운 흔들리는 꾸밈 위)에서 동쪽으로 한 걸음(PC는 D 키, 휴대폰은 왼쪽 스틱 끌기): 흔들린 수(`rustled`)가 느는지

사람에게 남는 것: 두 생물군계가 제 색·제 물건으로 달라 보이는지, 소품이 싸움과 걷기에 거슬리지 않는지, 환경음 둘의 느낌, 스치면 흔들리는 손맛, 휴대폰에서 작은 생물이 적과 헷갈리지 않는지.

## 장소의 생물군계 모습과 랜드마크 (`places`, 2026-11-24)

`Docs/BiomeRework.md` 묶음 B1c를 웹에서 본다. `node DevTools/WebPlaytest/sweep.js --only places`. PC와 휴대폰 세로에서, 흙 동굴과 버섯 숲마다:

1. 그 생물군계의 무리 방으로 가서(`goto room pack cave 1`, `goto room pack mushroom 1`) `scene places`. `places`의 답으로: 선 곳의 생물군계, 새 월드가 생성기 4판인지(`generator`, 랜드마크는 4판부터), 다시 그린 여덟 가지(집, 오두막, 우물, 가로등, 표지판, 긴 의자, 화단, 상자 더미)가 모두 있고 그 생물군계의 그림(`shape` 1 또는 2)으로 서 있는 물체(`kind` Prop)로 그려지는지, 랜드마크 칸(흙 동굴 `MinerHut`·`MineFrame`, 버섯 숲 `RingCap`)이 서 있는지, 서 있는 것을 상한 안에서 다 그리는지(사진 `places-cave`, `places-mushroom`)
2. `places at behind`: 집 뒤에 서면 지붕(갓)이 흐려지는지(알파 0.9 아래, 사진 `places-<id>-behind`)
3. 버섯 숲: `places at cap`으로 고리의 갓 위에 서는지(발밑이 `RingCap`이고 막히지 않음, 사진 `places-mushroom-cap`)
4. 생성기가 놓은 것: 이 월드에 있으면(`huts`·`frames`·`rings`가 0보다 크면) `places at hut|frame|ring`으로 가서 한 장(사진 `places-cave-hut`, `places-cave-frame`, `places-mushroom-ring`). 드문 것이라 없으면 보고서에 "없다"만 적는다

사람에게 남는 것: 광산 야영지와 버섯 집이 제 생물군계로 느껴지는지, 여명 마을이 낯설지 않은지, 싸우다 고리의 갓을 캐는 것이 거슬리는지, 휴대폰에서 오두막이 읽히는지.

### 얼음 동굴과 모래 동굴 (묶음 B2a, 2026-11-24)

`biomes`와 `places` 두 구역이 얼음 동굴과 모래 동굴도 돈다(`goto room pack ice 1`, `goto room pack sand 1`). 위와 같은 확인에 더해:

- `scene biomes`는 그 생물군계의 소품 여섯을 북쪽 줄에 세운다(얼음: 고드름 석순, 얼어붙은 덤불, 눈 더미, 얼음 결정 무리, 얼음 기둥, 바위 두 칸 아래의 얼어붙은 폭포 / 모래: 동굴 선인장, 짐승 해골, 깨진 항아리, 사암 기둥, 화석 갈비뼈, 묻힌 기둥). 켜진 등잔은 놓지 않는다
- 빛 색은 얼음 `#A8DCFF`, 모래 `#FFD28A`, 환경음은 `Frost`, `Dunes`, 작은 생물은 `SnowHare`·`IceMoth`, `Lizard`·`Scarab`
- `biomes at crystal`(얼음) / `biomes at urn`(모래) 뒤 휘두르면 그 소품이 하나 주는지(사진 `biomes-ice-hit`, `biomes-sand-hit`), `biomes at pillar` / `biomes at ribs`(바로 뒤)에서 위쪽이 흐려지는지(알파 0.9 아래, 사진 `biomes-ice-behind`, `biomes-sand-behind`)
- `scene places`는 여덟 가지를 그 생물군계의 그림으로(`shape` 3은 얼음, 4는 모래), 남쪽에 얼음은 얼음 속 짐승과 얼음 성 잔해 기둥 여섯, 모래는 거대 두개골과 갈비뼈, 바위 다섯 칸 아래의 묻힌 신전 정면을 놓는다. 새 월드가 생성기 5판인지도 본다
- 생성기가 놓은 것: `beasts`·`ruins`·`temples`·`skulls`가 0보다 크면 `places at beast|ruin|temple|skull`로 가서 한 장(사진 `places-ice-beast`, `places-ice-ruin`, `places-sand-temple`, `places-sand-skull`)

사람에게 남는 것: 얼음 동굴과 모래 동굴이 제 색·제 물건으로 달라 보이는지, 눈 덮인 집과 흙벽돌 집이 그 땅의 집으로 느껴지는지, 바람 휘파람·얼음 갈라지는 소리와 모래 사각임의 느낌, 흰 토끼·도마뱀이 휴대폰에서 적과 헷갈리지 않는지, 하늘빛·금빛 물이 과하지 않은지.

### 수정 동굴과 지하 호수 (묶음 B3a, 2026-11-25)

`biomes`와 `places` 두 구역이 수정 동굴과 지하 호수도 돈다(`goto room pack crystal 1`, `goto room pack lake 1`). 위와 같은 확인에 더해:

- `scene biomes`는 그 생물군계의 소품을 북쪽 줄에 세운다(수정: 결정 무리, 수정 첨탑, 공명 수정, 금 간 정동, 큰 결정 덩이, 기울어진 결정 기둥 / 호수: 이끼 낀 바위, 조개 무덤, 산호 덩이, 대왕 조개, 난파선 조각). 호수에서는 남동쪽에 물 4×3칸을 깔고 그 가운데에 버섯 섬을 세운다. 켜진 등잔은 놓지 않는다
- 빛 색은 수정 `#FF8AD8`(`tintOther`가 `#8AF0FF`), 호수 `#70E6D8`, 환경음은 `Chimes`, `Lakeside`, 작은 생물은 `CrystalSnail`·`GlitterMoth`, `Frog`·`MarshFly`·`FishShadow`
- 수정 동굴: `biomes`의 `tintNow`(지금 선 자리의 빛 색)를 0.9초 간격으로 여섯 번 읽어 셋 넘게 다르고, 분홍과 하늘 사이의 보라(빨강·파랑이 초록보다 훨씬 높은 색)가 없는지
- 호수: `pools`(아홉 칸 안의 물 칸)가 6 이상이고 `reeds` + `pads`(물가의 갈대, 물 위의 연잎)가 1 이상인지
- `biomes at cluster`(수정) / `biomes at clam`(호수) 뒤 휘두르면 그 소품이 하나 주는지(사진 `biomes-crystal-hit`, `biomes-lake-hit`), 수정은 `biomes at leaning`(기울어진 결정 기둥 바로 뒤)에서 위쪽이 흐려지는지(사진 `biomes-crystal-behind`). 호수는 바닥에 선 키 큰 소품이 없어 이 확인과 스치기 확인을 건너뛴다
- `scene places`는 여덟 가지를 그 생물군계의 그림으로(`shape` 5는 수정, 6은 호수), 남쪽에 수정은 거대 정동과 수정 아치(기둥 둘과 그 사이의 걸친 부분), 호수는 물 위의 가라앉은 배와 물가의 옛 물레방아를 놓는다. 새 월드가 생성기 6판인지도 본다
- 수정 동굴: `places at under`로 아치 아래 칸에 서는지(발밑이 `CrystalArch`이고 막히지 않음, 사진 `places-crystal-under`)
- 생성기가 놓은 것: `geodes`·`arches`·`boats`·`wheels`가 0보다 크면 `places at geode|arch|boat|wheel`로 가서 한 장(사진 `places-crystal-geode`, `places-crystal-arch`, `places-lake-boat`, `places-lake-wheel`)

사람에게 남는 것: 수정 동굴이 보라가 아니라 회청 돌에 분홍·하늘 결정으로 읽히는지, 숨 쉬는 빛이 어지럽지 않은지, 호수의 물가(얕은 가장자리, 갈대, 연잎)가 자연스러운지, 유리 종소리와 물결·개구리 소리, 점판암 마을과 기둥 위 오두막이 그 땅의 집으로 느껴지는지, 물고기 그림자와 개구리가 휴대폰에서 적과 헷갈리지 않는지.

### 용암 지대와 공허의 심연 (묶음 B4a, 2026-11-25)

`biomes`와 `places` 두 구역이 용암 지대와 공허의 심연도 돈다(`goto room pack lava 1`, `goto room pack abyss 1`). 위와 같은 확인에 더해:

- `scene biomes`는 그 생물군계의 소품을 북쪽 줄에 세운다(용암: 흑요석 가시, 불 피는 덤불, 쇳물 찌꺼기 더미, 식은 용암 바위, 현무암 기둥 무리 / 심연: 공허 결정, 뒤틀린 덩굴, 떠 있는 오벨리스크 조각, 끊긴 사슬 말뚝, 떠 있는 바위, 부서진 공허 기둥). 용암 지대에서는 남동쪽에 용암 4×3칸을 깔고 그 가운데에 용암 속 바위를 세운다. 켜진 등잔은 놓지 않는다
- 빛 색은 용암 `#FF7A30`, 심연 `#401D73`(보라 `#6A30C0`의 60%), 환경음은 `Forge`, `Abyss`, 작은 생물은 `FireNewt`·`EmberMoth`, `VoidJelly`·`ShadowMoth`
- `biomes`의 `tintNow`를 0.9초 간격으로 여섯 번 읽어, 모든 색이 제 빛 색을 어둡게 한 것(채널의 비율이 같다)인지. 용암은 읽은 값이 셋 넘게 다른지(느린 깜박임). 심연은 어둠의 물결이 지나갈 때만 바뀌어 같은 값이어도 된다
- 용암: `lava`(아홉 칸 안의 용암 칸)가 6 이상이고 `bubbles` + `rafts`(용암 가의 식은 용암 거품, 용암 위의 껍질 조각)가 1 이상인지
- 심연: `lightReach`가 0.7인지(심연에서는 모든 빛이 반지름의 70%만 닿는다, 화면만)
- `biomes at bush`(용암) / `biomes at vine`(심연) 뒤 휘두르면 그 소품이 하나 주는지(사진 `biomes-lava-hit`, `biomes-abyss-hit`), `biomes at columns` / `biomes at shattered`(현무암 기둥 무리 / 부서진 공허 기둥 바로 뒤)에서 위쪽이 흐려지는지(사진 `biomes-lava-behind`, `biomes-abyss-behind`). 용암 지대의 꾸밈은 흔들리는 것이 없어 스치기 확인을 건너뛴다(심연의 떠 있는 돌은 스치면 흔들린다)
- `scene places`는 여덟 가지를 그 생물군계의 그림으로(`shape` 7은 용암, 8은 심연), 남쪽에 용암은 쓰러진 대장간 굴뚝과 거대 모루, 심연은 깨진 문과 별 제단을 놓는다. 새 월드가 생성기 7판인지도 본다
- 생성기가 놓은 것: `chimneys`·`anvils`·`gates`·`altars`가 0보다 크면 `places at chimney|anvil|gate|altar`로 가서 한 장(사진 `places-lava-chimney`, `places-lava-anvil`, `places-abyss-gate`, `places-abyss-altar`)

사람에게 남는 것: 용암 지대가 검은 현무암에 빛나는 틈으로, 심연이 보랏빛 검은 판과 별빛으로 읽히는지, 용암 빛의 깜박임과 심연의 어둠 물결이 어지럽지 않은지, 심연에서 줄어든 빛이 답답하지 않은지, 대장간 소리(김, 먼 망치)와 심연의 웅웅·거꾸로 숨소리, 대장간 마을과 떠 있는 폐허 마을이 그 땅의 집으로 느껴지는지, 불도롱뇽·빛 해파리가 휴대폰에서 적과 헷갈리지 않는지.

## 크기 등급 (`sizes`, 2026-11-24)

`Docs/BiomeRework.md` B0b의 크기 틀을 웹에서 본다. `node DevTools/WebPlaytest/sweep.js --only sizes`. PC와 휴대폰 세로에서:

1. 가까운 무리 방(`goto room pack any n`, 넷이 다 설 때까지 여섯 곳)에서 `scene sizes`. 빛 박쥐(S)·슬라임(M)·큰 슬라임(L)·슬라임 왕(XL)이 몸이 들어가는 자리에 서고(`fits`, `inRock` 아님), 그림이 늘리지 않은 제 크기인지(`scale` 1, `pixels`가 등급의 폭 안: S 12~18, M 14~20, L 24~32, XL 40~56. S·M은 지금 그림이 외곽선까지 1~3px 넘어 넉넉히 잡았다), 큰 몸일수록 체력 막대가 넓은지(`bar`). 조금 다치게 해서 막대가 보이는 사진 `sizes-room`
2. `monsters go`로 풀어 2.5초. 아무도 바위에 겹치지 않고 큰 몸이 쫓아오는지(사진 `sizes-moving`)
3. 좁은 길(`goto narrow`, 너비 2칸 이하)에서 `mob slime|big_slime|slime_king spawn 0 0`. 큰 몸은 들어가는 자리(대개 곁의 방)에만 서거나 자리가 없다고 답하는지(사진 `sizes-narrow`)
4. 무리 방에서 큰 슬라임을 동쪽 2.05칸에(`mob big_slime spawn 2.05 0`): 가운데는 M 몸이면 칼이 닿지 않는 거리, 가장자리는 닿는 거리. `attack on 1 0`으로 베면 생명력이 주는지(사진 `sizes-edge`)

사람에게 남는 것: 큰 몸이 휴대폰에서 읽히는지(크기와 체력 막대), 큰 슬라임이 갈라질 때와 큰 몸을 칠 때의 손맛.

## 첫 두 생물군계의 몬스터 (`b1mobs`, 2026-11-24)

`Docs/BiomeRework.md` B1b의 새 몬스터와 규칙을 웹에서 본다. `node DevTools/WebPlaytest/sweep.js --only b1mobs`. 시작 마을은 몬스터를 둘레 밖으로 밀어내므로(`World.KeepOutOfPlaces`) 모두 바깥의 무리 방에서 하고, 감독은 레벨 5 아래를 건드리지 않으므로 먼저 `xp 3000`. PC와 휴대폰 세로에서:

1. 가까운 무리 방(`goto room pack any n`, 아홉이 다 설 때까지 여섯 곳)에서 `scene b1monsters`. 동굴 쥐(XS)·포자 주머니(S)·철갑 딱정벌레(M)·빛 가시 버섯(S)·버섯 지휘관(M)·큰 딱정벌레(L)·갓 거인(L)·어미 슬라임(XL)·균사 어미(XL)가 제 크기의 그림인지(`b1`의 `pixels`가 등급의 폭 안, `sizes`와 같은 폭). 사진 `b1mobs-lineup`
2. `scene spores`: 생명력 1/5의 버섯 병정 곁에서 포자 주머니가 터진다. 구름이 남는지(`clouds`), 1.5초 뒤 버섯 병정이 구름 안에서 찼는지(`inCloud`, `health`), 초록 숫자가 떴는지(`greenNumbers`), 구름 안의 플레이어 화면에 초록 안개가 있는지(`haze`). 사진 `b1mobs-cloud`, `b1mobs-heal`, `b1mobs-haze`
3. `scene torch`: 서쪽 1칸에 횃불, 동쪽 8.5칸(쥐가 알아보는 거리 안)에 쥐 다섯을 풀어 4.5초. 쥐가 빛 안에 없고(`lit`) 가장 가까운 쥐가 4칸 넘게 떨어져 있는지. 사진 `b1mobs-torch`
4. `goto timber n`(흙 동굴의 너비 3칸 통로, 빛 밖) → `director timber`. 먼지 사진 `b1mobs-timber-dust`, 1.1초 뒤 쥐 3~5마리가 나왔는지. 사진 `b1mobs-timber`

명령: `scene b1monsters|spores|torch`, `goto timber [n]`, `director timber`, `b1`(JSON: 24칸 안의 몬스터마다 종·크기·생명력·상태·구름 안인지(`inCloud`)·빛 안인지(`lit`)·빛을 무서워하는지·그린 픽셀, 구름들(자리·반지름·남은 초), 플레이어가 빛 안인지와 가장 가까운 빛까지 거리, 흙 동굴 통로 위인지(`timberWay`), 갱목 매복 수(`timbers`), 화면의 초록 안개(`haze`)와 지금까지 뜬 초록 숫자(`greenNumbers`)).

사람에게 남는 것: 쥐 떼·포자 주머니 터짐·큰 딱정벌레 돌진의 손맛, 초록 안개가 거슬리지 않는지, 포자 구름이 억울하지 않은지(몬스터를 끌어내는 것이 읽히는지), 휴대폰 세로에서 XS 쥐가 보이는지.

## 사진으로 알 수 없는 것

손맛(연타의 리듬, 히트 스톱이 거슬리지 않는지), 소리, 실제 휴대폰의 손가락 감각과 성능, 오래 해 보는 재미. 이것만 사람에게 묻는다. 로컬의 Unity 에디터 시험(명령 한 줄, 감시 스크립트)은 그대로 둔다: 에디터에서만 드러나는 문제(임포트, 에셋, `.meta`)를 잡는다.

## 손맛 비교 GIF (2026-11-11)

`node DevTools/WebPlaytest/feel.js --wait`는 배포된 웹 데모에서 슬라임을 때리는 장면을 손맛 조각(`Client/Feel.cs`)을 묶음마다 끄며 한 영상으로 찍고, ffmpeg로 잘라 `out/feel/`에 GIF로 남긴다(모두 켬, 흔들림·멈춤 끔, 별·번쩍임 끔, 밀림·내밀기 끔, 숫자 끔, 호 끔, 모두 끔, 켬과 끔을 나란히 한 `compare.gif`). 사람은 GIF로 조각마다 남길지 정한다(`Docs/Feel.md`).

미리 알려 주는 것(2026-11-27, `Docs/EffectsRework.md` 14절)의 상태: `roundAim`(사방 조준선이 그려지는 동안 시작 각도, 없으면 -1)·`roundAimLast`, `enemyShotWays`(지금 그려진 적 탄의 방향들), `targetAims`·`targetAimWay`(한 발짜리 탄의 대상 조준선), `landingMark`(스킬 투사체가 떨어질 자리, 없으면 "-")·`lastBurst`·`skillBursts`, `namedHits`·`lastHitElement`(호스트가 원소를 알린 타격). `sweep.js`의 `shots`(보스 셋의 사방 조준선이 쏘기 전에 나오고 탄이 첫 줄을 따라간다, 사진 `shots-cave_warden-round-aim`·`shots-void_lord-round-aim`), `mobwarn`(수정 정령·공허 정령의 한 줄, 사진 `mobwarn-single-aim`), `layers`(유성이 표시한 자리에서 터진다, 벽 앞에 멈춘다, 사진 `layers-meteor-flight`·`layers-meteor-wall`), `hits`(8칸 밖 슬라임이 화염구에 맞으면 불 타격, 사진 `hits-skill-shot`)가 확인한다.

그림만 더한 것(2026-11-27, 15절, F2)의 상태: `mobShapeBlows`(예고 모양으로 터진 일반 몬스터의 타격 수), `mobOwnShots`(종의 색으로 그린 탄), `poolBands`(띠로 그린 장판), `muzzleFlashes`·`muzzleShots`(쏘는 순간의 섬광 수와 마지막 섬광의 탄 수), `bitsThrown`(사각 점 대신 튄 조각), `explosions`, `whiteBlades`, `spiralAims`(나선 뒤 발사의 조준선). `sweep.js --only mobwarn`은 부채꼴 셋의 착지(사진 `mobwarn-shape-blows`)와 띠 장판을, `--only shots`는 섬광과 나선의 다음 줄(사진 `shots-spiral-next`)을 본다.
