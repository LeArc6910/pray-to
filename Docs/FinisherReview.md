# 필살기별 개선 사유 (사람, 2026-11-29)

사람이 필살기 GIF와 설명·파훼법(`Docs/Screenshots/finisher-gif/finishers-guide.json`)을 보고 남긴 사유 18건이다. 페이즈당 하나로 정리하는 일(`Docs/BossFinishers.md` 결정, 2026-11-29)이 먼저 끝났다. 이 사유들은 **아직 손대지 않았고**, 다음 작업에서 필살기마다 고친다. 아래는 사람 글 그대로다(id는 GIF 이름).

- antlion-p2-swallow 삼키기: 유저의 위치와 겹칠때까지 추적하도록 하고 추적속도도 엄청 빠르게. 유저는 겹치는 순간 굴러서 피한다.
- antlion-p3-maw 개미지옥의 입: 끌어들이는 시간과 강도를 늘리고(바깥으로 피하기만 하면 되어 쉬움). 보스 그림자가 너무 밑에 있어 공중에 뜬 듯함 → 수정. 모래에 숨을 때도 그림자 위치 기준으로 숨어야 하는데 너무 높아 UFO처럼 보임 → 수정.
- black_knight-p3-judgement 심판의 일격: 피하기 쉬운 만큼 피해를 일반 필살기보다 강하게, 제 단계 장비 기준 최대 생명력의 약 130%.
- black_knight-p3-leap: 2페이즈 필살기로 채택.
- crown_wraith-p2-procession 망령의 행렬: 직선이라 너무 쉬움. 보스가 계속 분신을 만들고(분신은 체력 낮고 제거 가능), 패턴 때 보스와 분신들이 플레이어 위치에 순차적으로 창을 던지게.
- crown_wraith-p3-storm_brand 번개 낙인: 컨셉 좋음. 물웅덩이를 많이 만들어 피할 곳이 한정되게.
- crystal_queen-p2-prison 수정 감옥: 너무 쉬움. 3페이즈 패턴 강화를 위해 수정을 넓게 퍼뜨리고 싶음.
- crystal_queen-p3-shard_hail 왕관의 별자리: 멀리 벗어나면 너무 쉬움. 수정 간 간격을 넓히고 폭발 반경을 크게 해서 터지는 순서를 알고 안으로 들어가게 유도. 수정이 있어야 하니 2페이즈 필살기가 선행된 뒤에만.
- lava_titan-p2-rift 대지 균열: 너무 쉬움. 범위를 넓히고 3번 내려치되 매번 각도를 살짝 바꿔 제자리에서 다 피하지 못하고 보고 피하게.
- mad_general-p3-meteors 불화살 일제 사격: 수평 한 번, 수직 한 번, 두 번 피하게.
- shrine_samurai-p2-renka 연화 삼섬: 범위를 대폭 늘리고, 세 번의 공격 범위를 순서대로 먼저 보여 주고(공격 없이), 그 뒤 엄청난 속도로 세 범위를 가로지르며 공격. 플레이어는 세 범위를 기억해 빈 공간으로 들어가 피한다.
- shrine_samurai-p3-ougi 오의 천섬: 범위를 늘리고, 붙기만 하면 되어 쉬우니 처음에 주변을 베고 그다음 안쪽이 빈 공격을 해서 바깥으로 피했다가 안으로 다시 들어가게.
- silk_mother-p2-thread_drop: 떨리는 그물과 연계한 것을 2페이즈 필살기로.
- silk_mother-p3-web_burst 그물 폭발: 컨셉 좋음. 바닥에 거미줄이 충분히 깔려 이동을 제약하고 필살기에 대비하게.
- vein_eater-p3-burrow 땅속 습격: 2페이즈 필살기로 채택. 여덟 방향 돌의 피해를 높여 솟는 것만이 아니라 후속타 방향까지 고려해 피하게.
- vein_eater-p3-cave_in 갱도 붕괴: 떨어지는 돌이 너무 적음. 한꺼번에가 아니라 수많은 돌이 순차적·무작위로 떨어져 움직이며 피하게.
- void_lord-p2-event_collapse 사건 붕괴: 밀어내는 힘이 너무 약함. 밀어내기만 하니 파훼가 너무 쉬움.
- void_lord-p3-black_holes 검은 구멍: 끌어당기는 힘이 너무 약함. 끌어당기기만 하니 파훼가 쉬움.

## 이미 된 것 (2026-11-29 정리 작업)

- black_knight-p3-leap, silk_mother-p2-thread_drop, vein_eater-p3-burrow의 "2페이즈 필살기로 채택"은 정리 작업에서 했다(세 보스 모두 2페이즈 필살기가 3페이즈에도 나온다)
- crystal_queen-p3-shard_hail의 "2페이즈 필살기가 선행된 뒤에만"은 `after` 열로 했다(수정 감옥 뒤, 수정이 남아 있을 때만)
- antlion-p2-swallow, antlion-p3-maw(끌림·그림자·숨는 위치), silk_mother-p3-web_burst, vein_eater-p3-burrow(p2·p3), vein_eater-p3-cave_in: 묶음 C에서 고침(`Docs/BossFinishers.md` 9절)

## 묶음 A (2026-11-29, `Docs/FinisherFixesA.md`)

- 고침: crystal_queen-p2-prison, crystal_queen-p3-shard_hail(간격·반경), lava_titan-p2-rift, void_lord-p2-event_collapse, void_lord-p3-black_holes, mad_general-p3-meteors
- 남은 것(묶음 A·C 뒤): black_knight-p3-judgement, crown_wraith 둘, shrine_samurai 둘
