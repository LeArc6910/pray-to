# 보스 필살기 실제 속도 GIF

2026-11-29, main `66f656d` 배포본(웹 데모)에서 `DevTools/WebPlaytest/clip.js --list`로 찍었다. `boss_attacks.csv`에서 `warn=strong`인 줄 전부, 2·3페이즈 둘 다 쓰는 줄은 페이즈마다 한 장(스물두 장). 사람이 보고 고칠 필살기를 고르는 용도.

- 규격: 실제 속도(시계를 1/8로 늦춰 찍고 프레임 간격을 게임 시간에 맞춤), 예고 시작부터 발동·여운까지 5~6초, PC 화면 가로 800, 초당 10장·64색, 각 4.3MB 이하(gifsicle lossy)
- 찍는 법: 보스방에 들어가 등장을 넘긴 뒤 체력을 깎아 그 페이즈로 넘기고(66|33, 울부짖음·막간을 기다림), 보스가 다음 공격을 고르기 전(Approach)에 `boss <id> use <attack>`으로 필살기를 시킨다. 매 프레임 `heal`로 체력을 채워 쓰러짐 창이 가리지 않게 했다. 같은 보스는 같은 자리·카메라
- 흠: 첫 프레임에 앞 공격의 남은 표시(잔불·장판)가 보이는 판이 있다. 여운 동안 보스가 스스로 다음 공격을 시작하는 판도 있다(수정 거미 여왕은 끝에 같은 필살기를 한 번 더). 체력바는 매 프레임 회복이라 줄었다 차는 것이 보인다
- 예전 GIF(`../finisher-f2/gif/`의 시구레·공허·아라네, `../finisher-f2-titan/`의 용암 거인)는 그대로 두었다. 같은 필살기를 이 규격으로 다시 찍은 것이 아래 표에 있다
- 2페이즈 새 필살기(F3) 아홉은 그 작업에서 따로 찍는다

| 보스 | 페이즈 | 필살기 | 파일 |
|---|---|---|---|
| 동굴 수호자 | 3 | 핵 폭주 | [cave_warden-p3-core_burst.gif](cave_warden-p3-core_burst.gif) |
| 수정 거미 여왕 | 3 | 왕관의 별자리 | [crystal_queen-p3-shard_hail.gif](crystal_queen-p3-shard_hail.gif) |
| 용암 거인 | 3 | 화산 폭발 | [lava_titan-p3-fire_rain.gif](lava_titan-p3-fire_rain.gif) |
| 공허의 군주 | 3 | 검은 구멍 | [void_lord-p3-black_holes.gif](void_lord-p3-black_holes.gif) |
| 물살 뱀 | 3 | 해일 | [tide_serpent-p3-tsunami.gif](tide_serpent-p3-tsunami.gif) |
| 개미귀신 | 3 | 개미지옥의 입 | [antlion-p3-maw.gif](antlion-p3-maw.gif) |
| 미쳐 버린 장군 모르그 | 3 | 불화살 일제 사격 | [mad_general-p3-meteors.gif](mad_general-p3-meteors.gif) |
| 왕관의 망령 | 3 | 번개 낙인 | [crown_wraith-p3-storm_brand.gif](crown_wraith-p3-storm_brand.gif) |
| 광맥 포식자 그룸 | 2 | 땅속 습격 | [vein_eater-p2-burrow.gif](vein_eater-p2-burrow.gif) |
| 광맥 포식자 그룸 | 3 | 땅속 습격 | [vein_eater-p3-burrow.gif](vein_eater-p3-burrow.gif) |
| 광맥 포식자 그룸 | 3 | 갱도 붕괴 | [vein_eater-p3-cave_in.gif](vein_eater-p3-cave_in.gif) |
| 광맥 포식자 그룸 | 3 | 대지 분쇄 | [vein_eater-p3-quake.gif](vein_eater-p3-quake.gif) |
| 벚꽃 검귀 시구레 | 3 | 오의 천섬 | [shrine_samurai-p3-ougi.gif](shrine_samurai-p3-ougi.gif) |
| 흑철 기사 발두인 | 2 | 도약 내려찍기 | [black_knight-p2-leap.gif](black_knight-p2-leap.gif) |
| 흑철 기사 발두인 | 3 | 도약 내려찍기 | [black_knight-p3-leap.gif](black_knight-p3-leap.gif) |
| 흑철 기사 발두인 | 3 | 심판의 일격 | [black_knight-p3-judgement.gif](black_knight-p3-judgement.gif) |
| 실 잣는 어미 아라네 | 2 | 실 타고 내려찍기 | [silk_mother-p2-thread_drop.gif](silk_mother-p2-thread_drop.gif) |
| 실 잣는 어미 아라네 | 3 | 실 타고 내려찍기 | [silk_mother-p3-thread_drop.gif](silk_mother-p3-thread_drop.gif) |
| 실 잣는 어미 아라네 | 3 | 여덟 다리 내려찍기 | [silk_mother-p3-eight_legs.gif](silk_mother-p3-eight_legs.gif) |
| 실 잣는 어미 아라네 | 3 | 그물 폭발 | [silk_mother-p3-web_burst.gif](silk_mother-p3-web_burst.gif) |
| 실 잣는 어미 아라네 | 2 | 떨리는 그물 | [silk_mother-p2-silk_net.gif](silk_mother-p2-silk_net.gif) |
| 실 잣는 어미 아라네 | 3 | 떨리는 그물 | [silk_mother-p3-silk_net.gif](silk_mother-p3-silk_net.gif) |
