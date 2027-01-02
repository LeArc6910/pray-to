# 명령 모음

클라우드·로컬 세션이 쓰는 명령 전부(2026-11-26, `CLAUDE.md`에서 옮김: 매 작업마다 읽는 `CLAUDE.md`를 짧게 두어 토큰을 아끼려고. 사람 결정). 자주 쓰는 몇 줄만 `CLAUDE.md`에 남겼다. 새 명령은 여기에 더한다.

```
dotnet test DevTools/Game.Core.Tests
dotnet run --project DevTools/CoreSandbox -- --loot 25 10000
dotnet run --project DevTools/CoreSandbox -- --progression
dotnet run --project DevTools/CoreSandbox -- --item 25 7
dotnet run --project DevTools/CoreSandbox -- --fight 120 42
dotnet run --project DevTools/CoreSandbox -- --boss 300 42 --players 2
# 보스의 아레나만 떼어 둥글게(round) 또는 모양대로(form) 싸워 시간 비교(Docs/BossArenas.md A2)
dotnet run --project DevTools/CoreSandbox -- --boss 400 1 --boss-id cave_warden --arena form
dotnet run --project DevTools/CoreSandbox -- --boss 300 42 --classes warrior,fire_mage
# 무기 두 벌(Docs/Weapons.md): --gear에 무기를 둘 적으면 둘째가 보조 무기
dotnet run --project DevTools/CoreSandbox -- --boss 300 1 --boss-id antlion --gear iron_bow,iron_sword,iron_armor,iron_helmet --classes warrior,archer --level 10 --build
# 같은 싸움에서 봇이 손에 든 무기의 고유 기술도 쓴다(--arts, Docs/Weapons.md 묶음 C 밸런스)
dotnet run --project DevTools/CoreSandbox -- --boss 300 1 --boss-id antlion --gear iron_hammer,iron_armor,iron_helmet --classes warrior,archer --level 10 --build --arts
dotnet run --project DevTools/CoreSandbox -- --boss 400 1 --boss-id crystal_queen --gear iron_sword,iron_armor --reaction 0.5
# 그 레벨의 캐릭터처럼: 스킬 포인트, 숙련 특성, 결정을 다 쓴 봇 (Docs/Bosses.md 성장 곡선)
dotnet run --project DevTools/CoreSandbox -- --boss 600 1 --boss-id void_lord --gear obsidian_sword,obsidian_armor,obsidian_helmet,obsidian_boots,obsidian_ring,obsidian_amulet --classes warrior,fire_mage --level 34 --build
# 장비에 핵심을 넣고 싸우려면 베이스 뒤에 +핵심을 붙인다(Docs/CraftingCombos.md 7.3)
dotnet run --project DevTools/CoreSandbox -- --boss 600 1 --boss-id old_demon_king --arena form --gear stardust_sword,stardust_armor+core_hero_kyle,stardust_helmet,stardust_boots,stardust_ring,stardust_amulet --classes warrior,fire_mage --reaction 0.5 --level 57 --build
# 쌍둥이 보스(EB1). 그림 미리보기는 --only gate_twins, 웹 점검 구역은 twins
dotnet run --project DevTools/CoreSandbox -- --boss 600 1 --boss-id gate_twins --arena form --gear stardust_sword,stardust_armor,stardust_helmet,stardust_boots,stardust_ring,stardust_amulet --classes warrior,fire_mage --reaction 0.5 --level 53 --build
# 왕국 거신(EB3). 그림·모션 GIF·소리는 out/anim/royal_colossus/(lair.png, beats.png 멎은 바늘·숫자·톱니, motion/*.gif, sound/*.wav), 웹 점검 구역은 dial
dotnet run --project DevTools/CoreSandbox -- --boss 600 1 --boss-id royal_colossus --arena form --gear void_sword,void_armor,void_helmet,void_boots,void_ring,void_amulet --classes warrior,fire_mage --reaction 0.5 --level 50 --build
dotnet run --project DevTools/ArtPreview -- --only royal_colossus
# 용사 카일(EB2). 그림·모션 GIF·소리는 out/anim/hero_kyle/(kyle_*.png, motion/*.gif, sounds/*.wav), quick이면 GIF와 음악은 뺀다. 웹 점검 구역은 echo
dotnet run --project DevTools/CoreSandbox -- --boss 600 1 --boss-id hero_kyle --arena form --gear stardust_sword,stardust_armor,stardust_helmet,stardust_boots,stardust_ring,stardust_amulet --classes warrior,fire_mage --reaction 0.5 --level 56 --build
dotnet run --project DevTools/ArtPreview -- --only hero_kyle [quick]
# 역병 군단장(EB4, 레벨 45)의 그림·모션 GIF·소리는 out/anim/plague_marshal/. quick이면 멈춘 그림만. 웹 점검 구역은 swarm
dotnet run --project DevTools/ArtPreview -- --only plague_marshal [quick]
# 공허의 포식자(EB6, 레벨 60). --awaken N은 각성 N단계로 싸운다(다른 엔드게임 보스도)
dotnet run --project DevTools/CoreSandbox -- --boss 600 1 --boss-id void_devourer --arena form --gear stardust_sword,stardust_armor,stardust_helmet,stardust_boots,stardust_ring,stardust_amulet --classes warrior,fire_mage --reaction 0.5 --level 60 --build --awaken 5
# 그 그림·모션 GIF·소리는 out/anim/void_devourer/. 종류를 하나만: sketch, sheet(모션마다 여덟 순간), gif, fx(공허·뱃속·숨·부위 없는 모습·각성), sound, clips(전후 비교용 25fps 그림과 구간 표. WHALE_ROWS=tail_lash,stun처럼 고르면 그 동작만). gif와 clips는 게임과 같은 이어 주기로 그린다. 웹 점검 구역은 devourer
dotnet run --project DevTools/ArtPreview -- --only void_devourer fx
# 붉은 별의 용(EB8). 종류를 하나만: enter, idle, walk, turn, roar, stun, fall 또는 공격 id. clips는 전후 비교용 30fps 그림과 박자 표(csv) 19개(모션 17개와 공격 중에 기절하는 장면 2개. DRAGON_ROWS=dragon_claw,stun처럼 고르면 그 동작만). 모두 게임과 같은 이어 주기로 그린다. 웹 점검 구역은 dragon
dotnet run --project DevTools/ArtPreview -- --only red_dragon [clips|enter|roar|stun|fall|idle|walk|turn|dragon_claw …]
# 검은 히드라의 방(싸울 때·맑아진 뒤, 빛 있고 없이)과 전리품 아이콘: out/anim/black_hydra/lair_*.png
dotnet run --project DevTools/ArtPreview -- --only black_hydra lair
# 검은 히드라의 필살기 두 장소와 이름 글자, 박자마다의 이펙트
dotnet run --project DevTools/ArtPreview -- --only black_hydra places
dotnet run --project DevTools/ArtPreview -- --only bossfx black_hydra
dotnet run --project DevTools/CoreSandbox -- --boss 600 1 --boss-id red_dragon --arena form --gear stardust_sword,stardust_armor,stardust_helmet,stardust_boots,stardust_ring,stardust_amulet --classes warrior,fire_mage --reaction 0.5 --level 60 --build
# 검은 히드라(EB9). 공격은 네 방향, 나머지 동작은 두 방향에서 본 strip과 GIF를 out/anim/black_hydra/에 뽑고, 물기가 자리에서 벗어난 칸 수와 머리가 가장 빨리 움직인 때를 적는다. 종류를 하나만. 웹 점검 구역은 hydra
dotnet run --project DevTools/ArtPreview -- --only black_hydra [look|riser|idle|sleep|enter|walk|turn|roar|stun|cut|regrow|fall|hydra_bite …]
DevTools/CoreSandbox/boss-seeds.sh black_hydra 8
# 외형 비교 그림: 지금 판과 새 판 저장소의 그림 코드로 같은 장면을 뽑아 비교 페이지 파일로 묶는다(Docs/BossLook.md 3절). 장면은 DevTools/LookPage/Looks.<이름>.cs
DevTools/LookPage/run.sh apostle <지금 판 저장소> <새 판 저장소> <나갈 폴더>
# 큰 보스 넷의 모든 그림을 한 줄에 하나씩 합으로 적고 한 장 그리는 시간을 잰다. LOOK_PLAIN=1이면 옛 그림(스위치 끔), 두 저장소의 결과를 cmp로 견준다
dotnet DevTools/LookPage/bin/<now|new>/LookPage.dll giantcheck <결과 파일>
# 큰 보스의 새 칸을 다시 굽는다(numpy, Pillow). 그림 파일을 적으면 미리보기도 남긴다. grid.py는 옛 칸을 자와 함께 크게 보여 준다
python3 DevTools/ArtImport/Giants/lava_titan.py [미리보기.png]
python3 DevTools/ArtImport/Giants/vein_eater.py [미리보기.png]
python3 DevTools/ArtImport/Giants/tide_serpent.py [미리보기.png]
python3 DevTools/ArtImport/Giants/royal_colossus.py [미리보기.png]
python3 DevTools/ArtImport/Giants/grid.py LavaTitanArt.Rows <그림.png>
# 검은 날개의 사도(EB10, 레벨 60). 그림·모션 GIF는 out/anim/fallen_apostle/. 종류를 하나만: look, sheet, turn, lair, gif. 웹 점검 구역은 apostle
dotnet run --project DevTools/CoreSandbox -- --boss 600 1 --boss-id fallen_apostle --arena form --gear stardust_sword,stardust_armor,stardust_helmet,stardust_boots,stardust_ring,stardust_amulet --classes warrior,fire_mage --reaction 0.5 --level 60 --build
dotnet run --project DevTools/ArtPreview -- --only fallen_apostle sheet
# 엔딩 넷(EB7)의 장면 그림 다섯·옛 마왕의 사람 모습·음악 넷은 out/endings/. 웹 점검 구역은 endings
dotnet run --project DevTools/ArtPreview -- --only endings
# 옛 마왕(EB5, 레벨 57)의 그림·모션 GIF·소리는 out/anim/old_demon_king/. quick이면 멈춘 그림만. 웹 점검 구역은 shadow
dotnet run --project DevTools/ArtPreview -- --only old_demon_king [quick]
dotnet run --project DevTools/CoreSandbox -- --boss 600 1 --boss-id old_demon_king --arena form --gear stardust_sword,stardust_armor,stardust_helmet,stardust_boots,stardust_ring,stardust_amulet --classes warrior,fire_mage --reaction 0.5 --level 57 --build
# 쌍둥이의 표식·색 바닥·문·솟는 조각은 out/anim/gate_twins/gate_twins_marks.png
dotnet run --project DevTools/ArtPreview -- --only gate_twins
dotnet run --project DevTools/CoreSandbox -- --farm 120 mushroom
dotnet run --project DevTools/CoreSandbox -- --economy
dotnet run --project DevTools/CoreSandbox -- --factory 30
# 지도를 숫자로: 막힌 칸, 벽 덩어리, 열린 바닥, 생물군계마다, 방·통로, 걷는 걸음, 생성 시간(Docs/WorldRework.md). --gen 1|2|3|4|5|6|7로 생성기 판 하나만(--flow와 --hour에도. 3판부터 생물군계 소품과 꾸밈의 밀도도, 4판은 랜드마크 수도, 5판은 얼음·모래 동굴의 소품과 랜드마크, 중간 보스의 굴도, 6판은 수정 동굴·지하 호수의 소품과 랜드마크, 물 위의 섬, 굴과 얕은 물도, 7판은 용암 지대·공허의 심연의 소품과 랜드마크, 용암 속 바위, 김 뿜는 틈·금 간 판과 굴도. 새 월드는 7판, Docs/BiomeRework.md B1a·B1c·B2a·B2b·B3a·B3b·B4a·B4b)
dotnet run --project DevTools/CoreSandbox -- --mapstats 1,2,3
# 어느 시스템이 어느 시스템에 재료를 주는지, 고립된 재료(Docs/Systems.md)
dotnet run --project DevTools/CoreSandbox -- --supply
dotnet run --project DevTools/CoreSandbox -- --defense 6 42 --gear iron_sword,iron_helmet,iron_armor,iron_boots --classes warrior --turrets 3
# 균열 방어(Docs/RiftDefense.md): 봇이 레벨 50의 1~3단계를 차례로 막는다. 칸: 막음·걸린 시간·물결·남은 탑·사망·받은 피해·속성
dotnet run --project DevTools/CoreSandbox -- --rift 50 3 42 --players 2 --gear void_sword,void_helmet,void_armor,void_boots --classes warrior,fire_mage
# 같은 줄에 --turrets N(탄을 채운 포탑 N개)·--level L --build(레벨 L 균열을 열고 설치물을 놓음). 물결별은 RIFT_TRACE=1
dotnet run --project DevTools/CoreSandbox -- --rift 10 1 42 --players 2 --turrets 8 --level 10 --build --gear iron_sword,iron_helmet,iron_armor,iron_boots --classes warrior,fire_mage
# 기계 세트 봇(D5): --kit은 단계마다 등급 포탑·박격포·테슬라·발전기·수리 기둥을 놓고 채운다. --maze N은 돌벽 미로 N개까지. 단계마다 틱 시간과 시간당 기대값 줄
dotnet run --project DevTools/CoreSandbox -- --rift 50 10 42 --players 2 --kit --gear void_sword,void_helmet,void_armor,void_boots --classes warrior,fire_mage
dotnet run --project DevTools/CoreSandbox -- --rift 50 6 43 --players 2 --kit --maze 40 --gear void_sword,void_helmet,void_armor,void_boots --classes warrior,fire_mage
# D6: 세트는 두 사람마다 한 벌. --guard R(탑 R칸 안만 상대, 없으면 탑 곁으로), --better 1~3(무기 말고 좋은 장비), RIFT_FROM=s(s단계부터만). 결과 표는 Docs/RiftDefense.md 12절 D6
RIFT_FROM=5 dotnet run --project DevTools/CoreSandbox -- --rift 50 10 42 --players 4 --kit --guard 10 --better 3 --turrets 16 --gear void_sword,void_helmet,void_armor,void_boots --classes warrior,fire_mage
# D7: --rebuild(물결 사이마다 부서진 설치물을 같은 자리에 다시 놓기. D8부터 판의 몫 rebuilds × 인원까지, RIFT_SPARES=k면 처음 놓은 것의 k벌로 더 적게), --choke(기계를 몬스터 길에서 2칸 넘게 떼어 놓기), RIFT_SHEET=<csv>(시험 단계 표). 씨앗 여럿은 rift-seeds.sh(빌드 먼저). 결과 표는 Docs/RiftDefense.md 12절 D7
dotnet build DevTools/CoreSandbox -c Release
RIFT_SPARES=2 DevTools/CoreSandbox/rift-seeds.sh 50 7 10 "--players 4 --kit --guard 10 --better 3 --rebuild --gear void_sword,void_helmet,void_armor,void_boots --classes warrior,fire_mage" 42 43 44 45 46 47 48 49
# 한 방이 최대 생명력에서 가져가는 몫: 모든 몬스터·정예·보스 공격을 맨몸 / 앞 단계 장비 / 제 단계 장비로, 목표와 견준 ✓·✗(Docs/Difficulty.md, 시험 DifficultyTests가 같은 표를 잡는다). 단계 하나만은 --hits iron처럼
dotnet run --project DevTools/CoreSandbox -- --hits
# 직업·무기·성장 요소의 밸런스(Docs/BalanceCheck.md): 직업마다 봇이 장비·접사·룬·특성·쓰는 순서를 스스로 찾아 한 대상·무리·순간 피해를 잰다. 칸: 직업(all, 쉼표로 여럿, pairs = 두 직업 190쌍)·단계(초반,중반,후반,최종 또는 all)·찾는 정성(0은 돌아가는지만, 보통 1)·결과 파일(덧붙인다)·찾기 씨앗. 한 단계 16직업이 4코어로 5분쯤. 찾기가 작은 언덕에 걸리므로 씨앗을 둘 이상 돌려 함께 표로 만든다
dotnet build DevTools/CoreSandbox -c Release
dotnet run --project DevTools/CoreSandbox -c Release --no-build -- --balance all 최종 1 balance.jsonl 1
dotnet run --project DevTools/CoreSandbox -c Release --no-build -- --balance warrior,archer all 1 balance.jsonl 2
# --from 파일,파일: 저장된 결과에서 이어 찾는다(같은 직업·단계 줄의 장비·특성·쓰는 순서를 다듬어 출발). 처음부터 찾은 씨앗 여럿을 모은 뒤 한두 번 이어 찾는 것이 가장 높은 값을 낸다. 고칠 안(--edit)을 잴 때도 이것으로 시작해야 찾기 운과 고친 몫이 섞이지 않는다. 두 직업(pairs)은 그 파일에 있는 두 직업의 혼자 결과에서 이어 찾는다. pairs는 오래 걸려서(190쌍), 결과 파일에 이미 있는 짝은 건너뛰고 나머지만 잰다
dotnet run --project DevTools/CoreSandbox -c Release --no-build -- --balance all all 1 better.jsonl 5 --from balance.jsonl,other.jsonl
# 위 결과 파일들을 근거리 가운데 값 1의 비율 표로(단계별 직업, 무기 종류, 성장 요소, 두 직업)
dotnet run --project DevTools/CoreSandbox -c Release --no-build -- --balance-table balance.jsonl
# 성장 요소 표의 "1초 걸러 움직임"은 1초씩 번갈아 걷고 설 때의 배율이다(제자리 화력인 총사를 잰다)
# 찾은 빌드에서 무기만 얻는 곳(광석·사냥 세트·정예·균열·보스)마다 바꿔 끼워 견준다. 칸: 직업·단계·적을 파일·쓰는 순서를 다시 찾는 횟수
dotnet run --project DevTools/CoreSandbox -c Release --no-build -- --balance-sources all all sources.jsonl 30 --from better.jsonl
# 찾은 빌드의 장비를 파밍 수준 다섯(막 옴·보통·거의 끝·끝·끝+최대 굴림)으로 바꿔 끼워 다시 싸운다. 수준마다의 기준은 Docs/BalanceCheck.md 17절. 칸: 직업·단계·적을 파일·쓰는 순서를 다시 찾는 횟수. 스무 직업 네 단계가 4코어로 40분쯤
dotnet run --project DevTools/CoreSandbox -c Release --no-build -- --balance-farm all all farm.jsonl 20 --from better.jsonl
# 찾은 빌드로 게임의 진짜 보스(생명력·국면·장치 그대로)를 몇 초에 쓰러뜨리나. 보스에게 안 맞고 피하지도 않으니 가장 빠른 값이다
dotnet run --project DevTools/CoreSandbox -c Release --no-build -- --balance-kill all all --from better.jsonl
# 셋째 칸에 best를 주면 보스마다 여섯 속성 인첸트와 맨 무기를 다 써 보고 가장 빠른 것을(속성 하나만은 fire처럼), 비우면 맨 무기로 잰다
dotnet run --project DevTools/CoreSandbox -c Release --no-build -- --balance-kill all 최종 best --from better.jsonl
# 칸: 직업·단계·인첸트·장비 수준·가장 긴 초·보스. 장비 수준은 found(찾은 그대로)·맨장비·막옴·보통·거의끝·끝, 뒤에 +평범을 붙이면 핵심 특성을 안 찾고 결정·갈래도 없는 빌드다. 각성 단계 하나만 재려면 보스 뒤에 @단계(red_dragon@5), 체력을 바꿔 재려면 --edit bosses.<보스>.health=*배수(Docs/BossHealthPlan.md)
dotnet run --project DevTools/CoreSandbox -c Release --no-build -- --balance-kill all 최종 none 보통+평범 600 fallen_apostle,red_dragon --from better.jsonl --edit bosses.red_dragon.health=*2
# 찾은 빌드가 제 속성을 막는 상대에게 얼마나 잃고 인첸트로 얼마나 되찾나(Docs/ElementRework.md 4.4, Docs/BalanceCheck.md 19절). 칸: 직업·단계
dotnet run --project DevTools/CoreSandbox -c Release --no-build -- --balance-enchant all 최종 --from better.jsonl
# 찾은 빌드에 핵심을 하나씩, 그리고 가장 좋은 셋을 넣어 다시 싸운다(Docs/CraftingCombos.md 7.3). 상대가 때리지 않아 낮은 생명력·구르기·맞은 뒤의 효과는 안 보인다. 칸: 직업·단계
dotnet run --project DevTools/CoreSandbox -c Release --no-build -- --balance-cores all 중반,최종 --from better.jsonl
# 규칙이나 시트를 바꾼 뒤, 전에 찾아 둔 빌드를 그대로 다시 때려 전과 견준다(빌드 찾기의 흔들림이 안 섞인다). 적힌 값이 1.00. 칸: 직업·단계
dotnet run --project DevTools/CoreSandbox -c Release --no-build -- --balance-again all 최종 after.jsonl --from before.jsonl
# 같은 직업을 종이로(시트 계수·대기·장치). 셋째 칸이 0이면 종이만(몇 초), 60쯤이면 같은 빌드로 싸워 본 값과 견준다
dotnet run --project DevTools/CoreSandbox -c Release --no-build -- --balance-theory all 최종 0
# 고칠 안 시험: --edit 시트.아이디.칸=값(또는 *배)은 시트 파일을 고치지 않고 이번 실행에서만 바꿔 읽는다. 여러 번 쓸 수 있고 @직업은 그 직업의 줄 모두.
dotnet run --project DevTools/CoreSandbox -c Release --no-build -- --balance chronomancer 최종 1 try.jsonl 1 --edit skills.time_bolt.damage=60 --edit "skills.@berserker.damage=*0.8"
# 보스 무기 특성의 몫 재기(Docs/WeaponTable.md 4절). --write면 DevTools/WeaponTable/trait_gain.csv를 다시 쓴다
dotnet run --project DevTools/CoreSandbox -c Release -- --traits
# 얻는 곳끼리(사냥·정예·균열·보스) 같은 종류의 피해를 견준다(12초, 5절)
dotnet run --project DevTools/CoreSandbox -c Release -- --traits compare
# 장비 보호막이 보스 한 대를 얼마나 막나: 구간마다 그 구간 보스 장비를 갖춘 사람이 보통 공격/필살기에 잃는 최대 생명력의 몫(Docs/CraftingCombos.md 7.1절)
dotnet run --project DevTools/CoreSandbox -c Release -- --wards
# 무기 표 다시 쓰기: item_bases.csv와 recipes.csv의 "weapon table" 사이. 이름·색·기능·배수는 이 파일의 표에서 고친다
python3 DevTools/WeaponTable/make_weapons.py
# 보스 패턴의 난이도를 네 요소(위험 범위·해야 하는 행동·속도·겹침)로 재서 쉬움/보통/어려움을 매긴다(점수표는 Docs/BossRework.md 2절). new = 엔드게임 일곱. --md는 문서에 붙일 표(시드를 꼭 적는다)
dotnet run --project DevTools/CoreSandbox -- --patterns old_demon_king 1
dotnet run --project DevTools/CoreSandbox -- --patterns new 1 --md
# 보스전의 호흡(Docs/BossPace.md): 처치 시간, 예고 간격, 일반·필살기 뒤 빈 시간, 필살기 간격·횟수, 표시 겹침을 보스마다 한 줄로. 먼저 `dotnet build DevTools/CoreSandbox -c Release`. 뒤는 시드 수와 보스들(비우면 모두, 시드 4개에 몇 분). DLL=은 따로 둔 옛 빌드, OUT=은 판마다의 출력 폴더, EXTRA="--players 2"처럼 더할 것
DevTools/CoreSandbox/boss-pace.sh 4 cave_warden antlion
# 그로기의 지친 자세(보스마다, 보스를 비우면 모두): out/anim/tired/. 붉은 용과 히드라는 제 몸으로 `--only red_dragon tired`, `--only black_hydra tired`
dotnet run --project DevTools/ArtPreview -- --only tired [보스]
# 그로기 웹 점검: PC에서 22종, 휴대폰에서 셋. 지친 자세와 그 뒤 사진 groggy-*. TIRED=cave_warden,antlion으로 보스를, --profile로 화면을 좁힌다
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only groggy
# 보스를 때릴 틈과 필살기 시간(2026-12-27, Docs/BossRework.md 2절 "때릴 틈"·Docs/BossFinishers.md 8절): 걸어서 붙어 있는 사람이 닿는 시간의 몫, 공격 뒤 쉼, 필살기 첫 발·사이·종류별 횟수를 페이즈마다. 뒤 숫자는 시드 수와 페이즈마다 볼 초. all은 오래 걸리니 보스를 나눠 함께 돌린다. 짝 보스는 봇이 노리는 몸과 "어느 몸이든" 둘 다 적는다. --paths는 공격마다 옮긴 거리와, 그 공격을 하는 동안·쉬는 동안 닿는 시간의 몫도
dotnet run --project DevTools/CoreSandbox -c Release -- --openings shrine_samurai 3 90
# 엔드게임 보스 봇 20판씩(늘 구름·20% 놓침·40% 놓침), 기준 장비로. 난이도 판정이 아니라 참고 지표다(Docs/BossRework.md 2절)
dotnet build DevTools/CoreSandbox -c Release
DevTools/CoreSandbox/boss-seeds.sh old_demon_king 20
dotnet run --project DevTools/CoreSandbox -- --skills 60 --gear iron_sword
dotnet run --project DevTools/CoreSandbox -- --supports 60 --gear iron_sword
# 새 캐릭터의 첫 한 시간을 안내대로(상태와 길찾기로 움직이는 봇, Docs/Playtest.md). 시드마다 지표 표와 막힘 보고서
dotnet run --project DevTools/CoreSandbox -- --hour 60 1,2,3,4,5,6,7,8
# 같은 첫 한 시간과 한 방 표를 보통·어려움 월드로(Docs/Difficulty.md 난이도 고르기). --difficulty는 --hour·--hits에 붙는다. 한 방 표의 목표는 쉬움의 것 그대로라 보통·어려움은 ✗가 나온다
dotnet run --project DevTools/CoreSandbox -- --hour 60 1,2,3,4,5,6,7,8 --difficulty hard
dotnet run --project DevTools/CoreSandbox -- --hits --difficulty normal
# 보스 도착 레벨(Docs/LevelCurve.md XP1·XP2): 같은 봇이 모르그까지(수호자·개미귀신·여왕·모르그) 가며 보스 목표가 왔을 때·쓰러뜨렸을 때 레벨. 한 시드 1분쯤. --no-gates로 관문(상한·봉인) 끄기
dotnet run --project DevTools/CoreSandbox -- --journey 300 1,2,3,4
# 디버그 빌드(dotnet run)는 한 시드에 10분 넘게 걸린다. Release로 빌드해 시드마다 따로 돌리면 한 시드 40초쯤. JOURNEY_TRACE=<목표 id>면 그 목표 동안 30초마다 레벨·경험치·쓰러짐·하는 일·건너뛴 목표를 찍는다(XP3a)
dotnet build -c Release DevTools/CoreSandbox -o /tmp/sb && for s in 1 2 3 4; do dotnet /tmp/sb/CoreSandbox.dll --journey 300 $s > /tmp/j$s.txt 2>&1 & done; wait
# 완급 감독의 긴장 곡선(쌓기·절정·풀기·쉬기, 보낸 것, 싸움 사이 시간. Docs/WorldRework.md 묶음 4b). --no-director로 감독 끄기
dotnet run --project DevTools/CoreSandbox -- --pace 30 1,2,3
# 인스턴스 던전 한 판(입구에서 주인과 끝 상자까지 봇이 돈다: 완주 시간, 분당 경험치·금화값, 쓰러짐. Docs/WorldRework.md 묶음 5b)
dotnet run --project DevTools/CoreSandbox -- --dungeon abandoned_mine 1,2,3 --gear copper_sword,copper_armor --classes warrior --level 5
dotnet run --project DevTools/CoreSandbox -- --dungeon spore_depths 1,2,3 --gear iron_sword,iron_armor --classes warrior --level 8
dotnet run --project DevTools/CoreSandbox -- --dungeon frozen_crypt 1,2,3 --gear iron_sword,iron_armor,iron_helmet,iron_boots --classes warrior --level 10
dotnet run --project DevTools/CoreSandbox -- --dungeon buried_temple 1,2,3 --gear iron_sword,iron_armor,iron_helmet,iron_boots --classes warrior --level 10
dotnet run --project DevTools/CoreSandbox -- --dungeon geode_heart 1,2,3 --gear iron_sword,iron_armor,iron_helmet,iron_boots --classes warrior --level 16
dotnet run --project DevTools/CoreSandbox -- --dungeon sunken_aqueduct 1,2,3 --gear mithril_sword,mithril_armor,mithril_helmet,mithril_boots --classes warrior --level 20
dotnet run --project DevTools/CoreSandbox -- --dungeon ember_forge 1,2,3 --gear mithril_sword,mithril_armor,mithril_helmet,mithril_boots --classes warrior --level 25
dotnet run --project DevTools/CoreSandbox -- --dungeon broken_gate 1,2,3 --gear obsidian_sword,obsidian_armor,obsidian_helmet,obsidian_boots --classes warrior --level 32
# 구르기 세 칸(2027-01-01): 봇은 걸어서 먼저 나가고 4틱 안에 맞을 때만 구르며 칸을 있는 대로 쓴다. --roll-save 0.25를 더하면 마지막 한 칸은 센 공격 앞에서만 쓴다(최대 체력의 25%보다 세거나 힘을 모으는 보스이거나 쓰러질 때). 구르기 규칙을 바꾸면 --boss를 전후로 견준다
# 웹 점검 구역 roll(PC·작은 PC 창·휴대폰 세로·가로): 세 번 이어 구르기, 넷째 거절, 한 칸씩 차기. 키 바꾸기와 옛 키 옮기기는 구역 menu
# 둘이서(--players 2, 봇마다 같은 장비·클래스, 줄 끝에 사람마다 분당 경험치)와 사람처럼 늦게 피하기(--reaction 0.5, --roll-miss 0.3). 들판은 --fight 300 <시드> --rooms <생물군계>(--players 2도). Docs/BiomeRework.md B5a
dotnet run --project DevTools/CoreSandbox -- --dungeon abandoned_mine 1,2,3 --gear copper_sword,copper_armor --classes warrior --level 5 --players 2
dotnet run --project DevTools/CoreSandbox -- --dungeon abandoned_mine 1,2,3 --gear copper_sword,copper_armor --classes warrior --level 5 --reaction 0.5
dotnet run --project DevTools/CoreSandbox -- --fight 300 1 --rooms cave --gear copper_sword,copper_armor --classes warrior --level 5 --players 2
# 함정 방마다 창살이 몇 칸 떨어지나(거리로 자른 것과 가장 좁은 곳, 2·3판 월드. Docs/BiomeRework.md B1c)
dotnet run --project DevTools/CoreSandbox -- --traps 1,2,3

# 도트 그림과 효과음·음악을 DevTools/ArtPreview/out/에 PNG와 WAV로 쓴다(sheet.png, player.png, bosses.png, anim/*.gif, cave.png, cave_unlit.png, arena.png, effects.png, sounds/, music/)
dotnet run --project DevTools/ArtPreview
# 보스 하나의 움직임만 다시(anim/의 GIF, 프레임표, 연속성 보고서. general, warden, antlion, serpent, titan, voidlord, wraith, crystal_queen, spider, knight, samurai, vein_eater. serpent·wraith는 전체 패턴 serpent_patterns.gif·crown_wraith_patterns.gif도. voidlord는 공허의 군주, 전체 패턴 void_lord_patterns.gif도). hero는 주인공의 무기별 모션(hero_*), entrances는 여섯 보스의 입장만, arenas는 아레나 그림만(arenas.png, arenas_unlit.png, arenas_world.png, arenas/), skillfx는 스킬 이펙트만(skillfx/의 클래스별 프레임표·GIF, Docs/SkillEffects.md), monsterfx는 일반 몬스터의 예고와 이펙트만(monsterfx/의 종별 프레임표·GIF, Docs/Combat.md 몬스터의 공격 시트)
dotnet run --project DevTools/ArtPreview -- --only spider
# 음악만 WAV로 쓰고 이음매를 점검(이름 앞부분을 적으면 그 곡만, out/music/)
dotnet run --project DevTools/ArtPreview -- --only music boss_shrine_samurai
# 모르그의 유령 병사만(out/ghosts/sheet.png: 여덟 방향 × 자세, 아래 두 줄은 말 탄 유령, small.png: 게임 크기). 뒤로돌아·발 구르기 몸짓은 --only general, 이펙트는 --only bossfx mad_general
dotnet run --project DevTools/ArtPreview -- --only ghosts
# 보스 평타의 전조 세기: 쉬는 자세와 전조의 실루엣 변화(out/anim/tells.txt, Docs/BossRedesign.md 9절)
dotnet run --project DevTools/ArtPreview -- --only tells
# 몸의 틈 점검: 모든 보스·몬스터의 모든 프레임에서 몸 안에 생긴 투명한 틈(anim/gaps.txt, gaps_<이름>.png, Docs/Bosses.md 몸의 틈)
dotnet run --project DevTools/ArtPreview -- --only gaps
# 몇 프레임만 틈을 빨갛게 나란히(anim/gaps_frames.png, 고치기 전후 보기)
dotnet run --project DevTools/ArtPreview -- --only gapframes cave_warden:Side:Raise:15 black_knight:FrontSide:Sweep:4
# 생성된 지도 그림만(out/map/: 생성기 1판·2판, 시드 1~3의 온 지도와 시작 지점, 시드 1의 생물군계마다와 방 그래프, 역할마다의 방(v2_seed1_roles.png, rooms_art.png, rooms_art_lit.png), 새 칸(room_tiles.png), 길과 샛길(v2_seed1~3_roads.png))
dotnet run --project DevTools/ArtPreview -- --only map
# UI 개편 시안(out/uimock/: 양식 A·B·C와 추천 조합의 가방·대화·상점·성장 화면, 휴대폰 세로 가방·대화, compare_abc.png. Docs/UiRework.md 4-4)
dotnet run --project DevTools/ArtPreview -- --only uimock
# 이펙트 개편 시안(out/fxmock/: 이펙트 15개의 지금·개선안 프레임표와 GIF, all.png. Docs/EffectsRework.md)
dotnet run --project DevTools/ArtPreview -- --only fxmock
# 보스 예고 도형과 공용 착지(out/hazard/: warn.png 차오름·깜빡임, blast.png 타격·바닥 흔적, 각각 흑백 _gray, pieces.png, grain_<모양>.png 보스별 무늬를 원래 예고와 나란히. 대형 보스 세 재료, 히드라의 초록 자리, 용암 거인과 공허의 군주의 결도 본다. 무늬가 커지는 선보다 앞서 나오거나 그 선이 원래 예고와 다른 자리면 종료 1(사람이 승인한 다른 방향 `WarnWay`와 `WarnReadArt.Turned`는 저마다의 규칙으로 본다. 뒤의 것은 turned.png). Docs/EffectsRework.md 6절)
dotnet run --project DevTools/ArtPreview -- --only hazard
# 스킬 이펙트(E3 공용 폭발·층 조각, E4 스킬 30종): out/skillfx/<클래스>.png·_gray·report.txt(조각 수), pieces.png. 웹 점검은 sweep.js --only blast(폭발), layers(범위 스킬 여섯 나란히·유성 낙하), skillfx(서른 가지 하나씩)
dotnet run --project DevTools/ArtPreview -- --only skillfx
# 한 클래스만(전체는 프레임을 모두 들고 있어 메모리를 몇 GB 쓴다): 클래스 id를 뒤에 적는다
dotnet run --project DevTools/ArtPreview -- --only skillfx rogue
# F2: monsterfx의 pieces.png에 띠 장판 네 줄과 도형 착지 열한 줄, bossfx의 muzzle.png(쏘는 순간의 섬광), shot의 맨 아래 줄에 조준선 두 안(전·지금)
# 일반 몬스터의 예고·탄·장판(E5): out/monsterfx/<종>.png·_gray, pieces.png(장판 다섯, 예고, 탄 열 줄, 돌진, 원소 터짐). 한 이펙트 24조각·빛 3개를 넘으면 실패. 웹 점검은 sweep.js --only mobwarn
dotnet run --project DevTools/ArtPreview -- --only monsterfx
# 적의 탄(out/shot/: shots.png 원소 열넷(보스 아홉 + 몬스터 다섯)의 맥동·각도·큰 것·멈춘 것·소멸 5프레임과 옛 공·플레이어 탄·조준선, 흑백 _gray, report.txt. Docs/EffectsRework.md 7절)
dotnet run --project DevTools/ArtPreview -- --only shot
# W1 성장 남은 그림 한 장: out/w1/sheet.png(방패 원반, 방패 든 기사, 겁먹음·느려짐 표시, 얼음 거인, 정령 군세 아이콘, 덫·샘)
dotnet run --project DevTools/ArtPreview -- --only w1
# W2 클래스 그림(도적·사무라이·네크로맨서·드루이드): out/w2/icons.png(클래스마다 아이콘 열셋, 6배)·icons_1x.png, 생활 스킬 아홉과 패시브 45: life.png·life_1x.png(스킬마다 한 줄), 해골·시체: necromancer.png, 드루이드 형태 몸(늑대·곰·나무 정령·용): druid_forms.png
dotnet run --project DevTools/ArtPreview -- --only w2
# 스킬 아이콘만(out/skills.png): 그림이 없거나 쌍둥이면 실패. W2b(무도가·결계술사·음유시인·시간술사) 아이콘을 고칠 때 쓴다
dotnet run --project DevTools/ArtPreview -- --only skills
# 보스 열아홉의 몸짓(Docs/BossMotion.md): 등장·걷기·예고·휘두름·쓰러짐 사진과 지나간 그림 수. 나눠 돌릴 때는 --profile과 --out도 따로
MOTIONS=void_lord,antlion node DevTools/WebPlaytest/sweep.js --only bossmotion --profile pc
# 보스 고유 이펙트(E6): out/bossfx/<보스>.png·_gray(줄마다 이펙트 하나, 밑에 타격 도형), report.txt(조각·빛 수). 한 이펙트 72조각·빛 3개를 넘으면 실패. 웹 점검은 sweep.js --only bossfx
dotnet run --project DevTools/ArtPreview -- --only bossfx
# 보스 하나만(박자의 공통 이펙트 층 네 줄 포함, Docs/BossRework.md 3절)
dotnet run --project DevTools/ArtPreview -- --only bossfx old_demon_king
# R1b 그림 한 장(out/r1b/sheet.png·_gray): 시구레 납도 자세 여덟 방향과 벚꽃 표지, 발두인 투구 벗은 다섯 방향·자세와 떨어진 투구, 붉은·푸른 색 표지
dotnet run --project DevTools/ArtPreview -- --only r1b
# 보스의 땅 그림 한 장(out/ground/sheet.png·_gray, R2a): 용암 원·띠, 식은 바위, 얕은 물, 균열 띠·원, 용암 가장자리와 섬, 분출구 각 4장, 함께 놓은 장면. 소리 lavabubble.wav·overheat.wav도 같은 폴더에
dotnet run --project DevTools/ArtPreview -- --only ground
# R3 그림 한 장(out/forces/sheet.png·_gray): 모래 구덩이(반지름 3·2·1.5·1.1칸), 얕은 물 가장자리, 물 벽 토막·끝, V자 물결, 실, 알갱이. 소리 sanddrag·waverush·threadcut·threadsnap·tunnel.wav도 같은 폴더에
dotnet run --project DevTools/ArtPreview -- --only forces
# R4a 그림 한 장(out/r4a/sheet.png·_gray): 수정 기둥(빛 0·⅓·⅔·1), 수정 알(금 0·1·2), 빛 고리, 군기, 호령 표적, 환영 창병 대열 토막·끝, 함께 놓은 장면. 소리 crystalchime·crystalshatter·eggcrack·egghatch·bannerplant·bannerfall·warhorn·arrowrain.wav도 같은 폴더에
dotnet run --project DevTools/ArtPreview -- --only r4a
# R4b 그림 한 장(out/r4b/sheet.png·_gray, three_small.png): 왕관의 망령 진짜(금 왕관)와 분신(회색 왕관) 나란히, 넋 안개, 익사자의 손 6장, 공간 문, 떨어지는 별, 모래시계 6장, 함께 놓은 장면. 소리 clonesplit·clonebreak·puddlezap·handgrab·rewind·gatewarp·starfall·gravityflip.wav도 같은 폴더에
dotnet run --project DevTools/ArtPreview -- --only r4b
# 보스 필살기 이름 띠(out/finisher/sheet.png·band.png, F1): 회색 원본, 보스 색 셋으로 물들인 모습, 막대 밑 크기(1·¾·½배). 공용 소리 finishergather·finisherrelease.wav와 길이·최대 크기·4등분 크기도
dotnet run --project DevTools/ArtPreview -- --only finisher
# 타격 이펙트(E7): out/hitfx/hits.png·hits_gray.png(줄마다 원소의 보통·강한 타격, 왼쪽에서 맞음), report.txt. 12조각·빛 1개·0.4초를 넘으면 실패. 웹 점검은 sweep.js --only hits
dotnet run --project DevTools/ArtPreview -- --only hitfx
# 게임의 UI 스킨만(out/ui/: skin.png 조각 전부, windows.png 지금 화면에 입힌 모습, pixels.png 정수 배 틀, encounters.png·encounters_phone.png 상점·상자·작업대·모루·대화 창, growth.png·growth_phone.png 스킬·특성 트리·캐릭터 창, records.png·records_phone.png 일지·지도, bag_hud.png·bag_hud_phone.png 가방·HUD·쓰러짐 카드·메뉴. Docs/UiRework.md U1~U7)
dotnet run --project DevTools/ArtPreview -- --only ui
# 사냥 세트·정예 고유·보스 세트 아이콘과 사냥 재료(out/gear.png, Docs/Gear.md), 무기 표 전부(out/weapon_table.png, Docs/WeaponTable.md)
dotnet run --project DevTools/ArtPreview -- --only gear
# 생물군계 개편 시안(out/biomemock/: 이어지는 울타리 fences.png, 입체 규칙 depth.png, 생물군계마다 biome_<id>.png, 색 비교 compare_palettes.png, 크기 sizes.png, 한눈 비교 overview.png. Docs/BiomeRework.md)
dotnet run --project DevTools/ArtPreview -- --only biomemock
# 서 있는 층·이어지는 울타리만(out/depth/: joined.png 다섯 종류 16모양과 문, pen.png·pen_nofade.png 방목장과 흐려짐, place_*.png 장소의 정렬·흐려짐, biomes.png 생물군계 꾸밈. Docs/BiomeRework.md B0)
dotnet run --project DevTools/ArtPreview -- --only depth
# 생물군계의 모습만(out/biomes/: 생물군계마다(cave, mushroom, ice, sand, crystal, lake, lava, abyss) 소품·꾸밈·작은 생물 표 props_<id>.png, 새 월드(생성기 7판)의 방 하나 room_<id>_unlit.png·room_<id>.png(빛 켠 것), 흙 동굴 마을 place_dawn_village.png, 오두막 울타리 place_hero_hut.png, 장소의 건물·꾸밈을 생물군계마다 place_props.png·place_props_ice_sand.png·place_props_crystal_lake.png·place_props_lava_abyss.png·place_<장소>_<cave|mushroom|ice|sand|crystal|lake|lava|abyss>[_lit].png, 랜드마크 landmarks.png·landmarks_ice_sand.png·landmarks_crystal_lake.png·landmarks_lava_abyss.png(_lit도)·landmark_<종류>[_lit].png. Docs/BiomeRework.md B1a·B1c·B2a·B3a·B4a)
dotnet run --project DevTools/ArtPreview -- --only biomes
# 몬스터 크기 등급만(out/sizes/: lineup.png 사람 옆 S·M·L·XL, poses.png 큰 몸의 자세, leaders.png 정예 금빛 테, clearance.png 여유 지도와 길 너비, icesand.png 얼음·모래 동굴의 새 종(자세·뒷모습·잠든 모습), crystallake.png 수정 동굴·지하 호수의 종(흉내쟁이의 결정 모습 포함), lavavoid.png 용암 지대·공허의 심연의 종(잠든 대장장이·문지기 포함), report.txt 종마다 그림 폭. Docs/BiomeRework.md B0b·B2b·B3b·B4b)
dotnet run --project DevTools/ArtPreview -- --only sizes
# 칸 그림 점검(out/flat/: objects.png 물건 층에 그리는 칸 전부를 지금 그리는 대로, 서 있는지(STANDS)·이웃에 맞추는지(JOINED)·벨트(BELT)·납작한지(FLAT), objects.txt 목록, 게임이 그리는 대로의 장면 scene_factory·scene_home·scene_farm·scene_rooms.png, 변형 표 laid_variants.png·stood_variants.png, rails.png·rail_variants.png 이어지는 철도. Docs/BiomeRework.md 납작한 칸 점검)
dotnet run --project DevTools/ArtPreview -- --only flat
# 인스턴스 던전의 깔린 모습만(out/dungeons.png, out/dungeons/, 문 방의 불 색과 야영지의 뚜껑 문 out/dungeons/gates.png)
dotnet run --project DevTools/ArtPreview -- --only dungeons
# 대화 초상만(out/portraits/: 인물마다 여섯 표정의 sheet.png, 4배 close_*.png, 대화 상자 시안 dialogue.png. Docs/UiRework.md 4-2)
dotnet run --project DevTools/ArtPreview -- --only portraits
# 마을 사람 도트만(out/people/: 모습마다 주인공과 나란히 앞·옆·뒤 views.png, 네 방향으로 걷는 walk.gif. Docs/NpcSprites.md)
dotnet run --project DevTools/ArtPreview -- --only people
# 시작화면 개편의 그림만(out/title/: looks.png 주인공 외형(머리 모양·색·피부·눈·옷, 기본 외형과 옛 그림 비교), looks_moves.png 무작위 외형의 모션, logo.png·logo_glint.png 로고와 반짝임, buttons.png 글자 단추·판·목록 줄, biome_icons.png, loading_<생물군계>.png 로딩 장면, T3 화면 시안 screens_pc.png·screens_phone.png·screens_phonewide.png와 화면마다 screen_<크기>_<title|characters|make|worlds|loading|hub>.png. Docs/TitleRework.md T2·T3)
dotnet run --project DevTools/ArtPreview -- --only title
# 아이템 그림 몇 개만 나란히(장비·재료·룬·소모품의 id, out/items.png)
dotnet run --project DevTools/ArtPreview -- --only items fire_tonic cold_tonic rainbow_stew
# 무기 종류를 주인공이 든 모습(out/weapons_held.png), 종류마다 연타 1·2·3단 다섯 장씩(out/weapons_combo.png, 시간도 출력), 종류마다 탄(out/weapons_shots.png), 총·대포·석궁의 쏘기·장전 크게(out/weapons_ranged.png). Docs/Weapons.md 묶음 B. 아이콘 줄은 --only gear의 out/weapons.png
dotnet run --project DevTools/ArtPreview -- --only weapons
# 무기 점검: 무기마다 연타 1~3단의 호·탄 그림, 휘두르기·맞힘 소리, 손에 든 그림, 종류의 동작·느낌(out/weapon_audit.md, 빠지면 실패). Docs/WeaponAudit.md
dotnet run --project DevTools/ArtPreview -- --only weaponaudit
# 보스 무기 특성 21개와 정예 핵심 특성 넷, 잿불의 홑 그림자, 구른 자리의 실, 생명력 1로 버티기의 이펙트(out/weapon_traits.png). Docs/WeaponTable.md 4절
dotnet run --project DevTools/ArtPreview -- --only weapontraits
# 필살기 이름 글자: 지금 시트의 필살기 이름마다 세 글씨체로 한 줄·두 줄(out/letters.png). 뒤에 이름을 적으면 그 이름만
dotnet run --project DevTools/ArtPreview -- --only letters '연화 삼섬' '오의 천섬'
# 무기 고유 기술: 종류마다 실제 이펙트 프로그램 네 순간과 총·대포의 평타(총구·탄피·폭발), 기술 아이콘(out/weapon_arts.png). Docs/Weapons.md 묶음 C
dotnet run --project DevTools/ArtPreview -- --only weaponarts
# 그림 린트만(몇 초): 외딴 픽셀·색 수·흔들림·쌍둥이를 세고 out/lint.md에 적는다. 기준(lint-baseline.txt)보다 늘면 실패
dotnet run --project DevTools/ArtPreview -- --only lint

# Unity 쪽 코드 컴파일 확인. fetch는 세션마다 한 번(몇 분, 에디터와 웹 플레이어의 엔진 DLL만 .unity/에 받는다)
DevTools/UnityCompileCheck/fetch-unity.sh
dotnet build DevTools/UnityCompileCheck
# 웹 빌드처럼: 웹 플레이어의 DLL로 게임 어셈블리만. 에디터에만 있는 API를 쓰면 여기서 걸린다
dotnet build DevTools/UnityCompileCheck/Assemblies/Game.Client -p:DefineConstants=UNITY_WEBGL -p:UnityAssemblies=$PWD/DevTools/UnityCompileCheck/.unity/WebGL -o /tmp/webgl-check
# 정적 필드의 초기화 순서(2026-12-28): 파일 순서를 바꿔 두 번 컴파일하고 정적 초기화를 돌려, 아직 안 만들어진 값을 읽은 필드를 찾는다(40초쯤, fetch-unity.sh 먼저). 있으면 실패
dotnet run -c Release --project DevTools/InitOrder
# 일부러 틀리게 만든 클래스를 잡는지, Unity가 있어야만 초기화되는 클래스가 무엇인지
dotnet run -c Release --project DevTools/InitOrder -- --self-test
dotnet run -c Release --project DevTools/InitOrder -- --list

# 설치판 실행 시험(Docs/Playtest.md). 보통은 Actions의 Run test가 돌린다. 받은 결과만 다시 요약하기
python3 -I DevTools/SmokeTest/summarize.py <smoketest-windows를 푼 폴더>
gh api -X POST repos/LeArc6910/pray-to/actions/workflows/run-test.yml/dispatches -f ref=main -f 'inputs[platform]=windows' -f 'inputs[patched]=false'
# 웹 데모를 헤드리스 Chromium으로 플레이해 보기(사진과 report.md가 DevTools/WebPlaytest/out/에). --wait면 배포를 기다린다
node DevTools/WebPlaytest/playtest.js --wait
# LOCAL_TASKS.md의 사람 확인을 차례로 해 보는 전체 점검(30~40분, 결과는 out/sweep/). --only로 일부만
node DevTools/WebPlaytest/sweep.js --wait
# 엔딩 넷(EB7). --profile pc|phone|phone-wide로 화면 하나만(셋을 나란히 돌릴 때는 --out을 따로)
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only endings --profile phone
# 엔딩 뒤 이야기 63·64단계와 사도의 문, 갈래 대사(32·42·46·59)
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only apostlestory
# 필살기 칸(W0b): 전사가 시험용 필살기를 배워 T·큰 단추로 쓰고 컷신·대기를 본다(PC, 휴대폰 세로·가로 작은 화면). Playtest 명령 `ultimate`, `ultimate ready`, 장면 `scene ultimate`
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only ultimate
# 내·동료 이펙트 투명도(Docs/SkillEffects.md 투명도 설정): 보스 예고 위의 스킬 투명도 0·70·100%, 100%에 남는 것, 설정 단추, 새로 고침 뒤 유지. 가로는 --profile phone-wide
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only fxink
# 월드 난이도(Docs/Difficulty.md 난이도 고르기): 새 월드 만들기의 난이도 단추 셋(쉬움 처음 켜짐, 어려움·보통을 누르면 배수 설명이 바뀜), 만든 월드가 어려움, 호스트·클라이언트 난이도, 게임 안 [설정]의 "난이도: 어려움 — …"을 PC·휴대폰·작은 가로 휴대폰에서. 사진 difficulty-make·list·settings-*
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only difficulty
# 보스 무기 특성 21개와 작업대의 [종류] 고르기(Docs/WeaponTable.md, PC·휴대폰)
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only bossweapons,weaponkinds
# 생활 스킬 아홉(2026-12-02, Docs/LifeSkills.md): [생활]의 아홉 줄과 [자세히], 패시브, 20레벨 알림(PC, 휴대폰 세로·가로 작은 화면). Playtest 명령 `lifexp <스킬> <경험치>`(알림 없이), `lifegain <스킬> <경험치>`(그 일을 한 것처럼), JSON `lifeLevels`·`lifeSpeed`
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only lifeskills
# 별이 떨어진 곳(LC2): 알림, 광맥, 별 몬스터 무리. Playtest 장면 `scene starfall`, `goto starfall [n]`, JSON `starfall`
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only starfall
# 화염술사(W1): 지옥불로 화상 층 점·발밑 불꽃, 점화, 불타는 땅, 유성우, 불기둥·연소·화염 방패, 불사조 강림(PC, 휴대폰 작은 화면). Playtest 장면 `scene pyro`, 필살기 바꾸기 `unlearn <id>`
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only pyromancer
# 빙결술사(W1): 서리 고리로 냉기 층 점, 동결로 얼림, 서리 폭발로 깨기, 얼음벽, 절대영도(PC, 휴대폰 작은 화면). Playtest 장면 `scene cryo`
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only cryomancer
# 전격술사(W1): 연쇄 번개로 감전·전하 점, 전류 사슬로 마비, 과부하, 피뢰침, 뇌신 강림, 초기화 뒤 천둥 폭풍(PC, 휴대폰 작은 화면). Playtest 장면 `scene electro`
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only electromancer
# 레인저(W1): 사냥꾼의 표식 다섯 겹과 붉은 고리·점, 추적 화살, 연발 사격, 달리며 쏘기, 화살 폭풍(PC, 휴대폰 작은 화면). Playtest 장면 `scene ranger`
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only ranger
# 프리스트(W1): 치유와 신앙 점, 보호막, 치유의 샘(금빛 고리), 신앙의 오라 켜고 끄기, 천상의 은총(PC, 휴대폰 작은 화면). Playtest 장면 `scene priest`
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only priest
# 버서커(W1): 피의 베기 생명력 비용과 붉은 분노 막대, 회오리(칸에 "켬"), 사슬 끌기, 도약 강타, 피의 광란(PC, 휴대폰 작은 화면). Playtest 장면 `scene berserker`
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only berserker
# 보스 제어(W1 R4 뒤): 광기의 함성에 겁먹은 슬라임(보라 깜박임), 절대영도로 느려진 동굴 수호자(파랑), 울부짖음에 끌려가 마수를 치는 슬라임(PC, 휴대폰 작은 화면). Playtest 장면 `scene bosscontrol`
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only bosscontrol
# 기사(W1, 클래스 id warrior): 방패 밀치기로 결의 채우기, 도발(둘레 셋), 방패 칸의 방패, 막기 자세, 회전베기, 결의 10의 금빛 테두리, 성벽(PC, 휴대폰 작은 화면). 방패 칸(가방에서 [장착], 두 무기는 그대로, 캐릭터 창, 기사를 그만두면 가방으로, "기사만" 단추)은 작은 PC 창과 휴대폰 가로에서도. Playtest 장면 `scene knight`. 구역 이름 `knight`는 흑기사 보스가 쓴다
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only knightclass
# 도적(W2, Docs/ClassW2/rogue.md): 은신(반투명 보라·보라 막대)·숨은 동안 못 알아챔·급소 찌르기로 풀림·연막탄·그림자 걸음·암습·그림자 처형
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only rogue
# 사무라이(W2, Docs/ClassW2/samurai.md): 납도 벚꽃 점·발도·납도 자세·삼단 발도·무념·일섬·천본앵
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only samuraiclass
# 가방 칸과 끌어 놓기(2026-12-03): PC·휴대폰에서 칸 옮기기, 반지 끼고 벗기, 물약을 투구 칸에(거절), 퀵슬롯 칸·버리기 칸, 탭은 고르기, 휴대폰 위아래 밀기는 스크롤
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only bagdrag,bag
# 상점 끌어 놓기(사기·팔기, 값 표시, 거절): Docs/UiRework.md 상점 끌어 놓기
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only shopdrag
# 네크로맨서(W2, Docs/ClassW2/necromancer.md): 생명 흡수로 시체·영혼, 해골 일으키기·저주·시체 폭발·망자의 군단·영혼 수확
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only necromancer
# 드루이드(W2, Docs/ClassW2/druid.md): 늑대 변신이 칸을 늑대 칸으로 바꿈·같은 스킬로 돌아옴·곰 칸·고대 나무 정령·용의 각성, 형태마다 몸 빛깔
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only druid
# 무도가(W2b, Docs/ClassW2/monk.md): 건틀릿 질풍 연타·연환권으로 기 채움·기 점·받아넘기기·붕권이 기를 씀·백열권·무영보
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only monk
# 결계술사(W2b, Docs/ClassW2/warden.md): 내구 막대·방벽·보호의 인·벽이 슬라임과 포자를 막음·봉인진·반사막·성역·천라지망(구역 이름 wardenclass, warden은 동굴 수호자)
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only wardenclass
# 음유시인(W2b, Docs/ClassW2/bard.md): 류트 공명·박자 점·전쟁의 노래·불협화음·자장가·메아리·대합창·진혼곡
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only bardclass
# 시간술사(W2b, Docs/ClassW2/chronomancer.md): 모래 막대·감속장·정지·노화·가속·시간 정지·회귀
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only chronoclass
# 총사(W3, Docs/ClassW3/gunner.md): 조준 점(서면 차고 걸으면 빠짐), 엄폐물·저격·화약통과 나머지 기술을 총·대포·석궁으로, 일제 사격·결정적 한 발. Playtest 장면 `scene gunner`
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only gunner
# 사냥꾼(W3, Docs/ClassW3/hunter.md): 덫 주머니 점, 덫이 놓이고 걸리는 모습, 그물·울타리·미끼·구르기·덫 뿌리기, 사냥터·몰이. Playtest 장면 `scene hunter`
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only hunter
# 아틸러리(W3, Docs/ClassW3/artillery.md): 탄약 점, 포탑 셋과 옮기기·집중 포화·보급 상자·방호막·폭파·포격 요청, 거대 공성포·포대 전개. Playtest 장면 `scene artillery`
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only artillery
# 연금술사(W3, Docs/ClassW3/alchemist.md): 병이 날아가 장판이 되는 모습, 조합 점과 터짐, 버프 표시, 현자의 영약·대연성 장판. Playtest 장면 `scene alchemist`
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only alchemist
dotnet test DevTools/Game.Core.Tests --filter KnightTests
# 소환사(W1): 정령·마수·환수가 스스로 적을 찾아감, 공명 점 셋, 스킬창의 필살기 판, 환수왕(PC, 휴대폰 작은 화면). Playtest 장면 `scene summoner`
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only summoner
# 5단계 갈림길: 스킬 창에서 화염구 ㄴ을 고르고, 다시 못 바꾸고, 초기화로 풀린다(PC, 휴대폰 세로·가로). Playtest 명령 `fork <스킬> <1|2>`
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only forks
# 보스 필살기 하나를 실제 속도 GIF로(시계를 1/8로 느리게 찍고 프레임 간격을 게임 시간에 맞춤, PC 가로 640). --still이면 휴대폰 세로 정지 사진도
node DevTools/WebPlaytest/clip.js --boss lava_titan --attack fire_rain --name after --out /tmp/clip --still [--wait <커밋>]
# 여러 필살기를 한꺼번에(보스:공격:페이즈:초, 이름은 <boss>-p<페이즈>-<attack>.gif). 페이즈 2·3은 체력을 깎아 맞추고 울부짖음·막간을 넘긴 뒤 찍는다
node DevTools/WebPlaytest/clip.js --list lava_titan:fire_rain:3:5,black_knight:leap:2:5.5 --width 800 --fps 12 --colors 96 --dither none --out Docs/Screenshots/finisher-gif
# 두 GIF를 나란히("원래" | "시안" 글자)
node DevTools/WebPlaytest/clip.js --side before.gif after.gif compare.gif
# 보스의 공격마다 실제 속도 GIF(경고 → 터짐 → 피하는 자리, 플레이어 위에 "나" 표시: 빨강 위험·초록 안전, 아래에 피하는 법 한 줄). 보스마다 들어가는 법과 공격 목록은 파일 위의 Bosses에 더한다
node DevTools/WebPlaytest/patterns.js --boss hero_kyle [--only thrust,flash] [--wait <커밋>] --out /tmp/patterns
# 왕실 거신: 늘 도는 바늘 때문에 플레이어가 바닥 위험을 앞서 보고 걷는다(move: plan, 상태의 floor). hands·held·ring·second_hand는 공격 없이 바닥 장치만
node DevTools/WebPlaytest/patterns.js --boss royal_colossus [--only hands,noon_bell] --out /tmp/patterns
# 같은 일을 브라우저와 배포 없이(보스 id만 바꾼다. 실제 Core 월드와 게임의 화면 코드를 Unity 없이 그린다. 흰 고리 = 플레이어, 초록 점선 고리 = 피할 자리). out/patterns/<보스>/<공격>.gif. 공격을 안 적으면 전부, "먼저>찍을 것"은 앞 공격을 안 보이게 먼저 쓴다. --list 공격 목록, --sheet 프레임표 PNG, --phase n, --dark, --out 폴더. 시계 바닥 보스(royal_colossus)는 바닥 장치 hands, ring, held, second_hand도 이름으로 찍는다. 플레이어가 맞은 공격이 있으면 끝 코드 2
dotnet run --project DevTools/ArtPreview/PatternStage -- gate_twins ['ice_lance,ice_shard>frost_mirror'] --sheet
# 보스 모션을 동작 하나씩 찍는다(짝 가운데 하나만 고르려면 --body gate_twins_ember): clip_(게임 화면)·body_(몸만) mp4와 장마다의 csv. enter idle walk turn roar stun reel sleep hurt fall 또는 공격 id. 별 고래는 belly(삼켜져 뱃속에서 두드리는 화면, 공격이 아니라 상태. 전후를 견줄 때는 혼자 찍는다)도 된다. --eyes 플레이어를 화면 가운데에 두고, --portrait 휴대폰, --phase 2, --face side|front|back(Docs/BossMotion.md 5절). --game 게임 카메라가 움직이는 그대로 1280x720(--portrait면 1080x2340 화면을 절반 크기)으로도 찍는다(clip_<이름>_game.mp4. 화면 밖으로 나가는 것을 볼 때)
dotnet run -c Release --project DevTools/ArtPreview/PatternStage -- <보스> --clip enter,walk,<공격>,fall --out <폴더>
# 싸움을 통째로 찍고 보는 쪽·자세·자리를 프레임마다 csv로
dotnet run -c Release --project DevTools/ArtPreview/PatternStage -- <보스> --motion 48 --fps 30 --reel --out <폴더>
# 위 --clip의 clip_<공격>.mp4(실제 게임 화면)를 외부 이펙트 검토용 격자 시트로(ffmpeg 10fps 추출, 최대 28칸, 칸마다 "경과초/전체초" 라벨). Docs/EffectReview/INDEX.md 방식
python3 DevTools/ArtPreview/PatternStage/sheet.py <폴더>/clip_<공격>.mp4 Docs/EffectReview/sheets/<보스>/pattern_<공격>.jpg
# 보스 모션 비교 페이지의 영상과 문서: 찍기 → 판정이 그대로인지 → mp4 → 문서(순서와 인자는 Docs/BossMotion.md 5절)
python3 DevTools/ArtPreview/PatternStage/motion_page.py film|same|movies|doc ...
# 시구레의 장을 모두 꺼낸다 / 다른 그림(로컬 영상 모델의 장)을 끼워 찍는다
dotnet run -c Release --project DevTools/ArtPreview/PatternStage -- shrine_samurai --dump <폴더>
dotnet run -c Release --project DevTools/ArtPreview/PatternStage -- shrine_samurai --clip getsuei --frames <장 폴더> --out <폴더>
# --dump와 --frames는 별 고래·붉은 별의 용·검은 히드라에서도 된다(장 이름은 장면과 시각, Docs/BossMotion.md 5절). 높이 나는 동작의 몸 영상은 --feet 24로 발을 내린다
# 별 고래·붉은 별의 용·검은 히드라의 보스전을 등장부터 쓰러짐까지 이어 찍으며 몸에 장을 깐다(가로·세로 나란히, 4~8분쯤. Docs/BossMotion.md 5절)
dotnet run -c Release --project DevTools/ArtPreview/PatternStage -- void_devourer|red_dragon|black_hydra --fight --fps 50 --frames <장 폴더> [--portrait] --out <폴더>
# 큰 보스 셋의 영상을 시안 원본에서 만든다: 받기, 만들기, 점검, 다시 만들기(LOCAL_TASKS.md 2026-12-27). FAKE=1이면 모델 없이 도구만 돌려 본다
python3 DevTools/ArtImport/LocalAi/boss_video.py source|run|state <보스>
python3 DevTools/ArtImport/LocalAi/boss_video.py accept|reject <보스> <동작> ["까닭"]
# 로컬 영상 모델이 만든 장을 시구레의 게임 장 크기로 맞추고 숫자로 점검한다(LOCAL_TASKS.md 2026-12-26 시구레)
python3 -I DevTools/ArtImport/LocalAi/wan_put.py DevTools/ArtImport/LocalAi/shrine_samurai_video/motions.json <동작> <번호> <px 폴더> --top <장> --strike <장>
# 격자로 그린 보스의 그림을 다듬어 새 격자로 굽는다(Docs/BossLook.md 3절). --look은 옛 그림과 나란히 크게 그린 look_<보스>.png를 폴더에 남긴다
python3 -I DevTools/ArtImport/Detail/make.py [forge_keeper ...] [--look <폴더>]
# 비교 페이지에 올릴 영상과 자료(순서는 Docs/BossPersonality.md 4절). --wide는 모든 공격을 같은 넓은 화면으로, movies는 gif를 mp4로(ffmpeg), version은 판정과 영상 주소를 문서 하나로
dotnet run -c Release --project DevTools/ArtPreview/PatternStage -- <보스> --wide --out /tmp/persona
python3 DevTools/ArtPreview/PatternStage/compare.py movies /tmp/persona /tmp/persona-mp4
python3 DevTools/ArtPreview/PatternStage/compare.py version <보스> --root $PWD --notes 메모.json --table 판정.md --movies /tmp/persona-mp4 --assets 목록.json --out <보스>.json
# 페이지에 남은 용량이 적으면 movies 끝에 --small(크기 3분의 2쯤, 오래 걸림). 필살기의 휴대폰 세로 영상도 넣으려면 version에 --phone-movies <폴더>
python3 DevTools/ArtPreview/PatternStage/compare.py movies /tmp/persona /tmp/persona-mp4 --small
# 필살기를 이름이 뜨는 1초부터(--announce), 휴대폰 세로 화면으로(--portrait)
dotnet run --project DevTools/ArtPreview/PatternStage -- shrine_samurai ougi --phase 3 --announce --portrait --sheet
# 플레이어 직업 기술의 모션·이펙트를 게임 화면 그대로 찍기(브라우저와 배포 없이, Docs/PlayerMotion.md 7절). 기술마다 mp4, walk는 서기·걷기·방향 전환·평타·구르기
dotnet run -c Release --project DevTools/ArtPreview/SkillStage -- samurai [iaido,issen|walk] [--portrait] [--out 폴더]
# 장면을 나란히(몇 장마다, 몇 초부터 몇 초까지, 사람 둘레 몇 픽셀)
dotnet run -c Release --project DevTools/ArtPreview/SkillStage -- samurai iaido --sheet --every 2 --from 0.5 --to 1.2 --box 40 --zoom 2
# 직업 동작만 다섯 방향 × 장마다, 그리고 직업 목록·타격 시각·조각 수 검사
dotnet run -c Release --project DevTools/ArtPreview/SkillStage -- samurai --clips [iaido]
# 드루이드는 변신한 몸도: wolf, bear, treant, dragon
dotnet run -c Release --project DevTools/ArtPreview/SkillStage -- druid wolf,bear --clips
dotnet run -c Release --project DevTools/ArtPreview/SkillStage -- --check
# 모든 스킬·필살기의 이펙트를 처음부터 끝까지 몇 천분의 1초마다 그려 본다(10초쯤). 어느 순간이든 오류가 나면 실패한다
dotnet run -c Release --project DevTools/ArtPreview/SkillStage -- --moments
# 화려함과 무게 재기(바뀐 넓이, 밝은 넓이, 덧칠, 그림 메모리, 기준 미달), 큰 형상 하나만 보기, 어두운 던전(가지 motion/fx-common, Docs/PlayerMotion.md 4절)
dotnet run -c Release --project DevTools/ArtPreview/SkillStage -- warrior [bulwark] --measure
dotnet run -c Release --project DevTools/ArtPreview/SkillStage -- --piece 'OfWarrior:Steel:256:0,1' --out pieces.png
dotnet run -c Release --project DevTools/ArtPreview/SkillStage -- warrior bulwark --sheet --dark
# 원거리 직업(archer·gunner·hunter·artillery·alchemist)이 손에 든 무기를 바꿔 본다: bow crossbow gun cannon
dotnet run -c Release --project DevTools/ArtPreview/SkillStage -- gunner snipe --weapon cannon
# 갈림길을 고르고(--fork 1|2) 처음 쓴 뒤를 더 길게(--hold 초): 미끼가 끝나며 터지는 장면
dotnet run -c Release --project DevTools/ArtPreview/SkillStage -- hunter decoy --fork 1 --hold 9 --sheet
# 고유 장치(aim·trap_bag·ammo·mixing), 새 원거리 직업의 패시브(gun_instinct·trapper·gunnery·concentration), 무기의 평타(strike)와 무기 스킬(art)
dotnet run -c Release --project DevTools/ArtPreview/SkillStage -- gunner aim,gun_instinct
dotnet run -c Release --project DevTools/ArtPreview/SkillStage -- archer strike,art --weapon gun
# 총사·사냥꾼이 땅에 놓는 것(엄폐물·화약통·덫·울타리·미끼)과 걸림 표시만
dotnet run --project DevTools/ArtPreview -- --only w3
# 일반 스킬 이펙트를 낮춘 판(가지 fx-tone/<직업>, Docs/PlayerMotion.md 11절). battle은 여러 기술이 겹친 실전, --loud는 낮추지 않은 판, --tone은 낮추는 세기
dotnet run -c Release --project DevTools/ArtPreview/SkillStage -- druid battle [--loud | --tone 1.5] [--measure] [--out 폴더]
# 비교 페이지용: 찍은 장면을 직업마다 한 영상으로 잇기, 페이지 문서 만들기(Docs/PlayerMotion.md 9절)
python3 DevTools/ArtPreview/SkillStage/reel.py join samurai code <찍은 폴더> <모으는 폴더>
python3 DevTools/ArtPreview/SkillStage/reel.py doc samurai <모으는 폴더> <새 문서.json> --into <지금 문서.json> --status ready --summary "한 줄" --notes 메모.json --url code_w=/_blob/<id> --url code_p=/_blob/<id>
# 직업 기술의 몸 그림을 띠로 꺼내기 / 로컬 영상 모델의 그림으로 바꿔 찍기(가지 motion/samurai, Docs/PlayerMotion.md 10절)
dotnet run -c Release --project DevTools/ArtPreview/SkillStage -- samurai --strips --out DevTools/ArtImport/LocalAi/samurai_video/code
dotnet run -c Release --project DevTools/ArtPreview/SkillStage -- samurai --ai DevTools/ArtImport/LocalAi/samurai_video/video --out <폴더>
# 로컬 영상 모델로 직업 기술 모션을 통과할 때까지(최대 10번) 만들기(로컬 전용, 파이썬과 COMFY는 Docs/MotionVideo.md 3·4절)
$PY DevTools/ArtImport/LocalAi/hero_video.py run DevTools/ArtImport/LocalAi/samurai_video DevTools/ArtImport/LocalAi/samurai_video/tries all Side
# 직업 이펙트의 큰 형상 후보를 로컬 그림 모델로 뽑기 / 하나 빼기 / 어디까지 됐나(로컬 전용, 가지 art/local-figures, Docs/FigureArt.md)
DevTools/Local/figures.sh [run <id> ...]
DevTools/Local/figures.sh edits [<id> ...]
DevTools/Local/figures.sh reject <id> <번호> "<이유>"
DevTools/Local/figures.sh status
# 고른 큰 형상을 게임 파일(Resources/Figures/*.bytes)로 굽기. 조리법은 figures/bake/<이름>.json, --look은 부분을 나란히 본 판(Docs/FigureArt.md 7절)
python3 -I DevTools/ArtImport/LocalAi/figure_bake.py <figures/made 폴더> Assets/_Project/Resources/Figures [<이름>,<이름>] --look <폴더>
# 로컬 스크립트 시험을 한 갈래만(sh, ps1, figures. 안 적으면 셋을 함께)
bash DevTools/Local/test/run.sh figures
# 움직임 줄이기를 켠 화면(--still)
dotnet run --project DevTools/ArtPreview/PatternStage -- shrine_samurai renka,ougi --phase 3 --announce --still --sheet
# 한두 틱짜리 대시를 볼 때는 초당 장수를 올린다(--fps 10~50, 기본 20. 기본으로는 대시 하나에 한 장도 안 찍힐 수 있다)
dotnet run --project DevTools/ArtPreview/PatternStage -- shrine_samurai ougi,renka --phase 3 --fps 50 --sheet
# 쓰러지는 모습도 찍기: 공격 자리에 fall(fall.gif)
dotnet run --project DevTools/ArtPreview/PatternStage -- void_devourer fall --sheet
# 역병 군단장: 박자 시트를 미리 읽고 다음 자리까지 셈해 피한다. 맞은 수에 썩은 바닥 피해는 넣지 않는다
dotnet run --project DevTools/ArtPreview/PatternStage -- plague_marshal [swarm,rat_flood] --sheet
dotnet run --project DevTools/ArtPreview/PatternStage -- old_demon_king [my_shade,dawn] --sheet
# 왕국 거신: 멎은 표시의 차례를 읽는다. 거꾸로 감기는 앞 공격 없이 찍으면 고리만 오니 앞 공격을 먼저 쓴다
dotnet run --project DevTools/ArtPreview/PatternStage -- royal_colossus 'arm_slam>wind_back,time_stop' --sheet
# 필살기를 이름이 뜨는 1초부터(--announce), 휴대폰 세로 화면으로(--portrait)
dotnet run --project DevTools/ArtPreview/PatternStage -- black_knight leap,judgement --phase 3 --announce --portrait --sheet
# 움직임 줄이기를 켠 화면(--still), 초당 장수(--fps 10~50, 기본 20)
dotnet run --project DevTools/ArtPreview/PatternStage -- black_knight leap,judgement --phase 3 --announce --still --fps 30 --sheet
# 음악만 WAV로 쓰고 이음매를 점검(이름 앞부분을 적으면 그 곡만, out/music/)
dotnet run --project DevTools/ArtPreview -- --only music boss_black_knight
# 필살기 이름 글자: 지금 시트의 필살기 이름마다 세 글씨체로(out/letters.png). 뒤에 이름을 적으면 그 이름만
dotnet run --project DevTools/ArtPreview -- --only letters '도약 내려찍기' '심판의 일격'
# 용사 카일: 버릇(구른 쪽)이 칼끝에 보이고 그쪽을 벤다
dotnet run --project DevTools/ArtPreview/PatternStage -- hero_kyle thrust,last_day --sheet
# 그룸은 먹은 광석(iron, crystal, coal)마다 박자가 달라 하나씩 찍는다. 철은 1페이즈, 수정과 석탄은 광맥이 서는 2페이즈부터 나온다
dotnet run --project DevTools/ArtPreview/PatternStage -- vein_eater --wide --sheet --ore coal
# 그룸의 땅속 습격은 먼저 깬 광맥이 뒤를 정한다. --crack은 그 광맥(iron, crystal, coal)을 깬 것으로 찍고(없으면 셋 다 온다), --take N은 여러 피하는 길 가운데 N째(0부터) 하나만 찍는다
dotnet run --project DevTools/ArtPreview/PatternStage -- vein_eater burrow --phase 3 --announce --wide --crack iron --take 4
# 공허의 포식자: 공격마다 설 섬이 다르다(setup의 goto isle). 박자 시트를 미리 읽고 다음 자리까지 셈해 피한다. belly는 일부러 삼켜져 공격 연타로 나오는 모습
node DevTools/WebPlaytest/patterns.js --boss void_devourer [--only star_breath,belly] --out /tmp/patterns

# Windows·Android 앱을 GitHub Actions에서 빌드하기(받는 곳과 태그는 Docs/Updates.md). platform은 all, windows, android
gh api -X POST repos/learc6910/pray-to/actions/workflows/native-build.yml/dispatches -f ref=main -f 'inputs[platform]=all'
# 안드로이드 서명 키 만들어 비밀 값에 넣기(사람, 한 번): DevTools/Local/android-key.ps1 또는 android-key.sh
# 나눠 줄 버전마다 저장본 표본 하나 더하기(Docs/Updates.md)
dotnet test DevTools/Game.Core.Tests --filter WriteTodaysSample -- NUnit.ExplicitMode=None
# 로컬 Unity에서 앱 빌드(모듈과 명령은 Docs/NativeBuild.md): -executeMethod Game.Client.Editor.NativeBuild.RunBatchWindows / RunBatchAndroid

# 로컬 명령 한 줄 스크립트 확인 (pwsh가 있으면 PowerShell 쪽도)
bash DevTools/Local/test/run.sh
```

GitHub Actions(`.github/workflows/core-tests.yml`)가 푸시마다 테스트, 도트 그림 그리기(결과는 실행의 `art-preview` 아티팩트), Unity 쪽 컴파일 확인, 로컬 스크립트 확인을 돌린다. Unity DLL은 Actions 캐시에 남겨 두고 저장소에는 넣지 않는다.

```
# 길만 걷는 봇의 분당 만남(7판·새 판)과 사냥터(생물군계마다 수, 서서 3분 싸우기). Docs/HuntingGrounds.md
dotnet run --project DevTools/CoreSandbox -- --roadwalk 10 1,2,3,4
# 웹 점검 구역 hunt: 새 월드의 사냥터, 몬스터 무리, 지도 표시
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only hunt
```


```
# 보스 필살기 연출 틀(F1, Docs/BossFinishers.md 3): 큰 이름 카드 → 막대 밑 띠, 보스 색 어둠, 카메라 물러서기, 보스 곡 그대로,
# 터짐 한 번, 여운 흔적, 움직임 줄이기(시험 명령 motion reduced|normal). 용암 거인·시구레·공허·발두인(2페이즈) PC, 앞 둘 휴대폰 세로. 사진 finisher-*
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only finishers
# 필살기 동안의 보스 곡: 모든 보스의 모든 필살기에서 곡이 바뀌거나 다시 시작하거나 작아지지 않는지(사진 없음, 합성 소리도 둘). FINISHERS=boss,boss로 나눠 함께 돌리면 빠르다
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only finishersongs
# F3 2페이즈 필살기 아홉만(2페이즈로 넘긴 뒤 use, 초록 없음, 남는 것 확인). FINISHERS=boss,boss로 보스를, boss:attack으로 필살기 하나를 좁힌다
FINISHERS_F3=1 node DevTools/WebPlaytest/sweep.js --wait <커밋> --only finishers
# 아레나와 입장 연출은 ENTRANCES=boss,boss로 보스를 좁힌다
ENTRANCES=black_knight node DevTools/WebPlaytest/sweep.js --wait <커밋> --only arenas
# 보스 이름 카드와 체력 막대의 글: 모든 보스(각성 포함)를 휴대폰 세로·가로와 작은 PC 창에서(세 화면이 동시에 돈다). BOSSES=id,id로 보스를, --profile phone으로 화면을 좁힌다
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only bosscard
# 속성의 약점·저항(2027-01-02): ▲▼ 숫자, 바라보는 몬스터의 약점 아이콘, 보스 막대의 속성 카드. PC·휴대폰 세로·가로
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only elements
# 속성 저항: 저항 물약의 아이콘, [캐릭터]의 저항 묶음, 쓰러진 까닭의 속성
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only resists
# 직업 균형: 평타 몫 줄과 직업별 레벨 성장 글
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only balance
# 보스의 말이 가리지 않는지: 말하는 보스의 모든 대사(등장, 공격 때, 쓰러질 때)를 휴대폰 세로 둘·가로 둘과 작은 PC 창에서. BOSSES=id,id로 보스를, --profile phone-wide로 화면을 좁힌다
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only bosswords
# 화면 위의 다른 글(내 필살기 이름, 보스 필살기 이름 글자, 뱃속 안내, 주민의 한마디, 혼잣말)이 가리지 않는지와, 필살기 이름이 뜬 동안 작은 이름표가 숨었다가 돌아오는지: 휴대폰 가로 둘(--profile phone, pc-small도). PART=cut,town,thought,names,belly로 글을, BOSSES=로 필살기 보스를 좁힌다
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only wordsclear
# 필살기가 시간으로 번갈아(Docs/BossFinishers.md 8절): 시구레를 내버려 두고 2·3페이즈의 첫 필살기·사이·번갈아 나옴과 일반 공격 뒤의 쉼(3~3.5초)을 시계로 본다. PC, 사진 finisherturns-*. 5분쯤
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only finisherturns
# 필살기 개선 B(Docs/BossFinishers.md 개선 B): 연화 삼섬 길 하나씩·표시 없는 돌진, 오의 천섬 두 겹, 전령 분신·차례 창, 번개 낙인 웅덩이. PC, 사진 reviewb-*. Playtest 명령 `boss <id> heralds [n]`
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only reviewb
# 필살기 나오는 횟수(Docs/BossFinishers.md 13): 보스 출력의 「필살기(마지막 도전)」 줄. 보스 12마리 × 시드 1~10은 boss-id·장비·레벨만 바꿔(위 보스별 줄) 모은다
dotnet run --project DevTools/CoreSandbox -- --boss 600 1 --boss-id crown_wraith --gear mithril_sword,mithril_armor,mithril_helmet,mithril_boots,mithril_ring,mithril_amulet --classes warrior,fire_mage --reaction 0.5 --level 24 --build | grep 필살기
# 필살기가 놓일 때 앞 공격이 남긴 것이 서 있었는지: 보스 출력의 「필살기가 놓일 때」 줄(선 것과 놓은 표시 수, 도전 모두)
dotnet run --project DevTools/CoreSandbox -- --boss 400 1 --boss-id crystal_queen --arena form --gear iron_sword,iron_armor --classes warrior,fire_mage --reaction 0.5 | grep "놓일 때"
# 필살기 2차 개선(Docs/FinisherReview2.md): 개미지옥 센 끌림, 웅덩이 번개, 감옥 솟음 터짐·별자리 수정 부수기, 발두인 2페이즈 두 번 도약, 아라네 거미줄 유지·폭발로 지움, 그룸 넓은 돌 비·3페이즈 일반 땅속 습격. PC, 사진 review2-*. Playtest 명령 `boss <id> breakcrystals [n]`·`boss <id> webs [n]`(GIF용 쌓인 거미줄), 상태 `cageMarks`·`webs`·`flooded`·`rainReach`
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only review2
# 필살기 3차 개선(Docs/FinisherReview3.md): 왕관의 망령 5초마다 웅덩이·최대 12, 번개 낙인 웅덩이 다섯 번개. PC, 사진 review3-*. Playtest 명령 `boss <id> puddles [n]`, 상태 `litPuddles`
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only review3
# 레벨 상한과 봉인 경험치(Docs/LevelCurve.md XP2): PC·작은 휴대폰, 사진 gates-*. Playtest `scene sealed`(첫 관문 상한에 봉인 3/5)·`scene unseal`(다음 관문 넘기), 인벤토리 JSON `levelCap`·`sealed`·`nextGate`·`sealShown`
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only gates
# 필살기·일반 공격 표시 겹침(Docs/FinisherReview3.md): 보스 출력의 「필살기·일반 공격 표시 겹침」 줄. --no-clear면 예전 규칙(겹침 허용)으로 견준다
dotnet run --project DevTools/CoreSandbox -- --boss 600 1 --boss-id vein_eater --gear mithril_sword,mithril_armor,mithril_helmet,mithril_boots,mithril_ring,mithril_amulet --classes warrior,fire_mage --reaction 0.5 --level 29 --build --no-clear | grep 겹침
# 필살기 뒤 쉼(Docs/FinisherReview4.md): 보스 출력의 「필살기 뒤 첫 일반 공격 예고까지」 줄. --no-breath면 예전 규칙(쉼 없음)으로 견준다. 「일반 공격 뒤 필살기 이름까지 / 예고까지」 줄은 --no-lead로 견준다. 웹 점검 review4(PC, 사진 review4-breath, Playtest 상태 breaths·lastBreath)
dotnet run --project DevTools/CoreSandbox -- --boss 600 1 --boss-id cave_warden --gear copper_sword,copper_armor,copper_helmet,copper_boots,copper_ring,copper_amulet --classes warrior,fire_mage --reaction 0.5 --level 5 --build --no-breath | grep 필살기
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only review4
# --wait: 다른 세션의 뒤 커밋이 먼저 배포되면 그 커밋을 받아 와(git fetch) 기다리던 커밋을 품었는지 본다
```


```
# 보스의 땅·물체·분노(R2a, Docs/Bosses.md 지형·물체·분노): 용암 거인 봇 전투(알맞음 조건, 시드를 바꿔 1~5)와 웹 점검 구역 ground(PC·휴대폰)
dotnet run --project DevTools/CoreSandbox -- --boss 600 1 --boss-id lava_titan --gear mithril_sword,mithril_armor,mithril_helmet,mithril_boots,mithril_ring,mithril_amulet --classes warrior,fire_mage --reaction 0.5 --level 25 --build
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only ground
# 기둥·광맥·결계(R2b, Docs/Bosses.md 기둥·광맥·벽 돌기): 동굴 수호자·그룸 봇 전투(알맞음, 위 명령의 boss-id·장비·레벨만 바꿈: cave_warden 구리 5, vein_eater 미스릴 29)와 웹 점검 구역 props(PC·휴대폰)
dotnet run --project DevTools/CoreSandbox -- --boss 600 1 --boss-id vein_eater --gear mithril_sword,mithril_armor,mithril_helmet,mithril_boots,mithril_ring,mithril_amulet --classes warrior,fire_mage --reaction 0.5 --level 29 --build
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only props
# 끌기·숨기·벽(R3, Docs/Bosses.md 끌기·숨기·벽): 개미귀신(철 12)·물살 뱀(미스릴 22)·아라네(공허 45) 봇 전투(알맞음, 위 명령의 boss-id·장비·레벨만 바꿈, --roll-miss 0.4로 놓치는 봇)와 웹 점검 구역 forces(PC·휴대폰)
dotnet run --project DevTools/CoreSandbox -- --boss 600 1 --boss-id antlion --gear iron_sword,iron_armor,iron_helmet,iron_boots,iron_ring,iron_amulet --classes warrior,fire_mage --reaction 0.5 --level 12 --build
# 순서·막간(R4a, Docs/Bosses.md 순서·막간): 수정 거미 여왕(철 14)·모르그(철 17), 위 명령의 boss-id·레벨만 바꿈(--roll-miss 0.4로 놓치는 봇). 끝에 쓰러진 페이즈(막간 포함)
dotnet run --project DevTools/CoreSandbox -- --boss 600 1 --boss-id mad_general --gear iron_sword,iron_armor,iron_helmet,iron_boots,iron_ring,iron_amulet --classes warrior,fire_mage --reaction 0.5 --level 17 --build
# 왕관의 망령의 떠난 왕관(도는 왕관·불붙은 왕관·바닥에 잠긴 왕관·내려앉은 큰 왕관)과 왕관을 쓴 몸·벗은 몸(crown/sheet.png, small.png)
dotnet run --project DevTools/ArtPreview -- --only crown

# BE7: 기믹 소품(문양 발판·등불·석등·촛대와 비친 왕관·공허 화로·종·수정 첨탑·쐐기), 안개벽, 미끼 그림만(gimmick/sheet.png, small.png)
dotnet run --project DevTools/ArtPreview -- --only gimmick
# 효과음만 WAV로(sounds/<이름>.wav와 기술 소리 sounds/skills/<id>.wav, 길이·세기·벨 울림 검사 포함: 공격 소리가 0.13초 넘게 한 음으로 울리면 실패, SoundRing.cs). 전체 그리기 없이 새 소리를 뽑아 볼 때
dotnet run --project DevTools/ArtPreview -- --only sounds
# 웹 점검 구역 gimmick(PC·휴대폰, BE2, Docs/BossEncounters.md 3절): 여왕에게 "light:2>plates:3:order"를 걸어 [켜기]로 등불 둘, 정해진 순서대로 발판 셋(PC는 틀린 순서도, 화면에는 숫자도 진행 글도 없음), 마지막에 깸. Playtest 명령 `boss <id> gimmick <걸음> [단서 단계]`·`goto gimmick <n>`, 상태 `gimmickStep`·`gimmickDone`·`gimmickThings`·`gimmickLit`·`floodNumbers`(물건 위 숫자의 수. 역병 군단장의 버섯에만 있다)·`lampNear`. BE7: 상태 `gimmickLooksShown`(보스 모습을 입은 소품 수)·`fogWallShown`(안개벽 조각 수)·`fogWallDx`·`fogWallDy`(가장 가까운 조각을 아레나 안에서 보는 자리), 명령 `goto arena <id> edge`(아레나 아래쪽 가장자리 안), 사진 `gimmick-*-fog`(여왕)·`gimmick-pc-fog-general`(장군 진영)
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only gimmick
# BE3·BE4: 열두 보스가 모두 기믹으로 깬다. Playtest `goto boss <id>`는 기믹 보스를 깨운다(`bosses hold`면 잠든 채, 기믹을 볼 때는 `goto arena`). 구역 arenas가 깨우기(기믹)와 단서 없는 굴 문(`journey 1` 뒤 [굴 들어가기]가 안 열림)을 본다
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only arenas
# 웹 점검 구역 bosscall(PC·휴대폰, BE5): 개미귀신·파수꾼을 쓰러뜨린 셈 치고(Playtest `boss <id> fell`) 빈자리에서 아이템 없이 [부르기] 거절, 문양석으로 파수꾼 부르기 3초 뒤 깸. `goto callspot <id>`, json `callSpots`·`callNear`
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only bosscall
# 웹 점검 구역 riftdef(PC·휴대폰): 마을 길잡이 돌 곁 [균열] 창, 레벨 50·1단계 [열기], 들어가서 [도전], 1번째 물결과 따라가기 줄
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only riftdef
# 웹 점검 구역 riftbuild(PC 마우스·휴대폰 터치, D2): Playtest 장면 `scene riftbuild`(균열 안 준비 중, 돌·포탑), [놓기: 돌]로 설치물 1, [도전] 뒤에도 남고 "끝나면 사라진다", 남은 몫 "더 놓기 n개"(D8). JSON `riftPlaced`·`riftPutsLeft`
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only riftbuild
# 웹 점검 구역 cornerbuttons(2026-12-27, 화면 여섯: 휴대폰 가로·세로 둘씩, 작은 PC 창, PC. --profile로 하나만): 미니맵 아래 구석의 단추([가방]·[메뉴]·[던전 나가기]·[준비]·[도전]·[놓기]·[시험판])와 스킬 단추가 서로, 시각·장소 줄과 겹치지 않고 화면 안인지. 들판, 던전, 균열(도전 앞뒤), 시험장(스킬 없음·가득·던전 안)
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only cornerbuttons --profile phone-wide
# 웹 점검 구역 riftmachines(PC·휴대폰, D4): 장면 `scene riftmachines`(레벨 50 균열 탑 둘레에 박격포·포탑 세 등급·수리 기둥·발전기, 도전), 포탄·탄환이 줄어드는지(`riftShells`·`riftAmmo`), 그리고 `scene riftcross|riftcanyon|riftislands|riftring` 모양 넷 사진(`riftShape`, 50레벨 `riftBiome` Crystal)
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only riftmachines
# 웹 점검 구역 skillrows(PC·휴대폰, 스킬 칸 여덟 2026-12-03): 여덟 칸 글쇠 Q E R F 우Q 우E 우R 우F, PC는 마우스 오른쪽 단추를 누르는 동안 B줄·휠로 바꿈, 휴대폰은 [A→B], [스킬] 창의 [자동 켜기]·세트 저장·불러오기, 소환술사 정령 자동 소환, 싸우는 중 세트 불러오기 거절. Playtest 명령 `skillrow a|b`, `autoskill <id> on|off`, `skillset save|load <1-3>`
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only skillrows
# 웹 점검 구역 sidequests: 장마다의 곁이야기(받기, 살펴보기, 고르기, 모아 주기, 세기, 일지, 지도)
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only sidequests
# 고친 장만, 화면을 나눠 동시에(1~8장, 8은 남은 것들, 9는 카일이 없는 엔딩의 열 개, 10은 엔딩 뒤 옮겨 간 루, 0은 시험용 표)
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only sidequests --chapter 7,8 --profile phone
# 웹 점검 구역 talkbox: 대화 창의 더 묻기·건너뛰기, 일지의 다시 읽기, 주민의 한마디
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only talkbox
# 웹 점검 구역 clues(왕관의 망령, 세 화면)·cluesall(나머지 보스 스물의 할 일과 보스 위 글, PC)·cluesasked(수정 거미 여왕·모르비스를 3단계까지 묻기, PC). Docs/BossEncounters.md 4절. 셋을 따로 띄우면 동시에 돈다
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only cluesall
# 웹 점검 구역 alertroom: 알림 글과 던전 이름 카드를 월드 단추가 가리지 않는다(PC, 휴대폰 세로·가로)
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only alertroom
# 웹 점검 구역 hints(PC·휴대폰 가로, 안내 문구 처음 한 번 2026-12-14, Docs/HintText.md 안 B): 목표 힌트가 처음 한 번 기기 말로, 창 설명이 처음 열 때만 펼쳐지고 그 뒤 [?], 일지 도움말 접힘, hints forget. Playtest 명령 `hints once|all|off|forget`
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only hints,npc,basics

# 웹 점검 구역 bosstalk(PC·휴대폰): 보스 대사(발두인이 깰 때 이름 카드 아래 말, 쓰러질 때 마지막 말, 짐승 보스는 말 없음)
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only bosstalk
# 웹 점검 구역 order(PC·휴대폰): 공명 순서·왕관의 빛·알 막간·별자리, 군기·호령 표적·환영 창진·군단 막간·일제 사격
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only order
# 분신·되감기·별 미로(R4b, Docs/Bosses.md 분신·되감기·별 미로): 왕관의 망령(미스릴 24)·공허의 군주(흑요석 34), 위 명령의 boss-id·장비·레벨만 바꿈(--roll-miss 0.4로 놓치는 봇)
dotnet run --project DevTools/CoreSandbox -- --boss 600 1 --boss-id crown_wraith --gear mithril_sword,mithril_armor,mithril_helmet,mithril_boots,mithril_ring,mithril_amulet --classes warrior,fire_mage --reaction 0.5 --level 24 --build
dotnet run --project DevTools/CoreSandbox -- --boss 600 1 --boss-id void_lord --gear obsidian_sword,obsidian_armor,obsidian_helmet,obsidian_boots,obsidian_ring,obsidian_amulet --classes warrior,fire_mage --reaction 0.5 --level 34 --build
# 웹 점검 구역 mirror(PC·휴대폰): 안개 막간·웅덩이·분신·따라 하기·가라앉은 손·때려서 흩기, 공간 문·되감기·별 미로·중력 반전 테두리. Playtest 명령 `boss <id> clones [n]`
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only mirror
# R3·R4 남은 패턴(Docs/BossLeftovers.md): 모래 분수, 물살 뱀 웅덩이·물줄기, 망령 교차 돌진·창 부채, 군주 되돌아오는 고리·휘는 별
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only leftover
# 바닥 표시 없는 평타를 사람처럼 늦게 읽는 봇(Docs/BossLeftovers.md 3): 표시 없는(warn none) 공격만 걸어 피하기 반응을 0.3초 늦게. 2026-12-03부터 보스 공격은 모두 표시가 있어 보스에는 걸리지 않는다
dotnet run --project DevTools/CoreSandbox -- --boss 600 1 --boss-id lava_titan --gear mithril_sword,mithril_armor,mithril_helmet,mithril_boots,mithril_ring,mithril_amulet --classes warrior,fire_mage --reaction 0.5 --level 25 --build --tell-delay 0.3
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only forces
# 보스 평타 경고(2026-12-03, Docs/Bosses.md 경고 단계): 열두 보스(휴대폰은 동굴 수호자)의 필살기가 아닌 공격마다 예고 중 경고(바닥 표시나 빛)가 보이는지. 예전에 표시가 없던 평타는 바닥 표시까지
node DevTools/WebPlaytest/sweep.js --wait <커밋> --only bossplain
```

```
# 새 월드의 새벽 마을·왕도를 글자로(Docs/Towns.md)
dotnet run --project DevTools/CoreSandbox -- --town 1
# 같은 시드의 10판(둥근 마을, 새 배치 전)
dotnet run --project DevTools/CoreSandbox -- --town 1 10
# 마을 큰 건물의 생물군계 모습 비교(out/townlooks/)
dotnet run --project DevTools/ArtPreview -- --only townlooks
# 특성 트리 시트를 다시 만든다(방사형 갈래 여섯·키스톤·다리 점·추천 길, Docs/PassiveTreeP1b.md·P1c.md). 둘째 인자를 주면 미리보기 PNG
python3 DevTools/PassiveTree/build.py Assets/_Project/Data/Classes/passives.csv /tmp/tree.png
# N점으로 모을 수 있는 키스톤 최대(정확히, scipy 필요: pip install scipy). Docs/PassiveTreeP1c.md
python3 DevTools/PassiveTree/keystones.py Assets/_Project/Data/Classes/passives.csv 49,59
# 현황판 문서 칸 데이터(docIndex/list, docBodies/p*)를 만든다. 올리는 법은 Docs/Dashboard.md
python3 DevTools/Dashboard/make_docs.py /tmp/dash
```
