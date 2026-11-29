# 마을 사람 도트: 시점과 디테일 (2026-11-29)

사람 요청(2026-11-29): 마을·이야기 NPC의 월드 도트를 낫게, 걷는 방향에 맞는 시점으로. 처음에는 로컬 AI 그림으로 바꾸려 했으나(`Docs/NpcArtDrafts.md`) 주인공 크기로 줄이면 얼굴이 뭉개져서, 사람이 **지금 그림을 코드로 다듬고 옆·뒤 시점을 손으로 더하기**로 정했다.

## 로컬 AI 그림을 쓰지 않은 까닭

- 크기는 주인공과 같게(외곽선 포함 키 18px, 사람 결정 2026-11-29). 시안에서 고른 24px는 주인공보다 1.3배 컸다
- 1024px 시안 속 도트는 인물 키가 60~90 "도트"쯤이라, 18px로 줄이면 4~5칸이 한 픽셀로 평균 난다. 1~3칸짜리 눈·입·버클·하이라이트는 주변 색에 섞여 사라지고, 두건·머리카락 같은 큰 덩어리만 남는다. 색을 자동으로 16색으로 줄이면 비슷한 어두운 색이 합쳐져 대비도 낮아진다. 칸마다 가장 많은 색을 고르는 또렷한 줄이기와 외곽선을 더해도 눈은 돌아오지 않았다(`F:/Comfy-Desktop/pray-to-drafts/2026-11-29/sheets/size_compare.png`)
- 주인공은 18px 크기에서 한 픽셀씩 손으로 찍었다(`Docs/ArtPipeline.md`: RD 원본을 3분의 2 크기로 손으로 다시 그림): 두 픽셀 높이의 눈, 머리카락 두 톤의 결, 턱 그늘, 버클처럼 작은 크기에서 읽히도록 과장한 픽셀이다. 줄이기는 과장하지 못한다
- AI 시안 81장과 세 시점(촌장·미나·대장장이)은 저장소 밖 `F:/Comfy-Desktop/pray-to-drafts/2026-11-29/`(`all/s_*`, `angles/`, `people_18px/`, `sheets/`)에 남겼다. 프롬프트는 `DevTools/ArtImport/LocalAi/drafts_2026-11-29/s_*.txt`, 줄이기 도구는 `people_fit.py`(키를 맞춰 `to_sprite.py`를 돌린다, `SHADOW=1`은 발밑 그림자를 지운다)와 `people_sheet.py`(고르기 시트)

## 코드

- `Client/Art/PeopleArt.Views.cs`: 모습(`PeopleArt.Looks`)마다 옆(오른쪽을 본다)·뒤 그림(`SideLooks`·`BackLooks`, 앞모습과 같은 격자·글자, 옷은 `T`·`t`·`U`로 사람 색). 없는 시점은 앞모습. `ViewOf`: 위아래로 더 많이 가면 앞·뒤, 옆으로 더 많이 가면 옆, 서 있으면 앞
- `PeopleArt.Look(look, color, frame, view)`: 눈 깜박임은 `e`가 있는 첫 줄(뒤에서는 없다), 숨쉬기는 맨 아래 줄만 빼고 한 픽셀 올라간다(예전과 같다)
- 걸음(사람 요청 "걸음도 더해서"): `WalkLegs`에 모습·시점마다 두 걸음의 다리 줄(그림의 마지막 몇 줄을 대신한다). 걷는 동안 몸이 통통 튀는 한 번마다 걸음1·2가 번갈아(`WalkStep`, 튀는 박자 `|sin(phase)|`와 같은 phase), 걷는 동안은 숨쉬기를 멈춘다
- 앞모습은 주인공처럼 다시 그렸다(머리 폭 10·8줄, 머리카락 두 톤, 두 픽셀 높이 눈, 이마·턱 그늘, 옷 세 면). 크기는 예전과 같은 14×17 격자(외곽선 포함 16×19), 맨 아래 줄을 발로 써 주인공과 발·머리 높이가 같다. 노점 상인 넷도 같은 디테일로, 동작(동전·망치·찌·거품)은 그대로
- `WorldView.DrawStoryPeople`·`DrawTownsfolk`: 걷는 방향의 시점, 옆 그림이 있는 모습은 왼쪽으로 갈 때만 뒤집고(앞·뒤는 뒤집지 않는다), 옆 그림이 없으면 예전처럼 걷는 쪽으로 뒤집는다. 걸을 때 통통 튀는 것은 그대로. 노점 상인(`DrawPeople`)은 앞모습과 제 동작 그대로

## 확인

- 그림 미리보기 `dotnet run --project DevTools/ArtPreview -- --only people`(`out/people/views.png`: 모습마다 주인공(크기 비교)·앞·옆·옆 뒤집기·뒤·걸음 앞1·2·옆1·2·뒤1·2, 아직 없는 시점은 빨간 점, 노점 상인; `walk.gif`: 네 방향으로 걷기)
- PlayMode 사진 `FeatureTests.TheTownsPeopleFaceTheWayTheyWalk`(`town-people-village`, `town-people-city`, 옆·뒤로 보이는 마을 사람이 있어야 한다), 웹 점검 `town` 질문의 `turned`
