# 용어 다듬기 후보 (2026-12-07)

AI가 대충 정한 어색한 한국어 용어를 모은 후보 목록이다(예: 던전을 '굴'로 부름). 사람이 바꿀 것과 대체어를 고르면 클라우드가 한꺼번에 바꾼다. 아직 아무 용어도 바꾸지 않았다.

## 고르는 곳

- 선택 화면: https://claude.ai/artifact/4w1q98AyeUnfhwu4VnZYTU (주인만 열 수 있다)
- 저장: 화면의 db, 컬렉션 `picks`. 문서 id는 아래 표의 id. 필드 `change`(바꿀지), `choice`(고른 대체어, 직접 입력이면 `__custom`), `custom`(직접 입력한 말), `memo`, `term`, `at`
- 다 고르면 화면의 "선택을 마쳤어요" 버튼이 `meta/status`에 `{done:true, picked}`를 적는다
- 클라우드는 ArtifactData의 `list`(collection `picks`)로 읽는다

## 바꿀 때 지킬 것

- 화면에 보이는 글만 바꾼다. 데이터 시트의 키·id 열, 코드 식별자, 저장 파일에 들어가는 값은 바꾸지 않는다(저장 호환).
- 문서(`Docs/`)의 용어는 화면과 맞추되, 옛 이름은 한 번 괄호로 적어 grep으로 찾을 수 있게 한다.
- 바꾼 뒤 `dotnet test DevTools/Game.Core.Tests`, Unity 쪽 컴파일 확인, 바뀐 화면 구역만 웹 점검(`sweep.js --only`).

## 조사 방법

`Assets/_Project/Data`의 CSV와 `Assets/_Project/Scripts`의 `.cs`(주석 줄 빼고)에서 정규식으로 센 개수다. 곳 수는 대략이다. 코어키퍼 한국어판과 흔한 한국 게임 용어를 기준으로 어색함이 큰 순서로 놓았다. 분류: 어색, 불일치(같은 것을 여러 이름으로), 음차(영어 음역), 일본어투, 모호, 직역, 문체.

## 후보 54개

| 순 | id | 지금 말 | 분류 | 곳 수 | 쓰인 곳 | 왜 어색한가 | 대체 후보 |
|---|---|---|---|---|---|---|---|
| 1 | `gul_dungeon` | 굴 (던전 뜻: 굴 문, 포자 굴, 굴 방) | 불일치 | 12 | story.csv 4, WorldView.Dungeon.cs 4, dungeons.csv 1, strings.csv 1, goals.csv 1 외 1개 파일 | 같은 던전을 '던전'(40여 곳)과 '굴'로 섞어 부른다. '굴'은 짐승 굴·굴(해산물)로도 읽혀 가볍고, 던전 입구 안내 문구에서 특히 어색하다. | 던전 / 던전 문 / 포자 던전 / 소굴 |
| 2 | `gul_tunnel` | 굴 (통로 뜻: 굴을 따라가면) | 모호 | 6 | goals.csv 4, story.csv 2 | 보스 아레나 사이 길을 '굴'이라 해서 던전 뜻의 '굴'과 겹친다. | 통로 / 동굴길 / 길 |
| 3 | `berserker` | 버서커 (직업) / 광전사 (특성) | 불일치 | 4 | passives.csv 2, classes.csv 1, GearEffects.cs 1 | 직업 이름은 '버서커'인데 특성 나무에는 '광전사'·'광전사의 피'가 있어 같은 것을 두 이름으로 부른다. | 광전사 / 버서커로 통일(특성 이름을 바꿈) |
| 4 | `class_style` | 직업 이름 표기 섞임 (레인저·프리스트·네크로맨서 / 화염술사·빙결술사) | 불일치 | 4 | classes.csv 3, ItemText.cs 1 | 음차(레인저·프리스트·버서커·사무라이·네크로맨서)와 한자어(화염술사·빙결술사·결계술사·시간술사·소환사)가 한 화면에 섞인다. 아래 직업별 항목을 고르기 전에 방향을 정하는 항목이다. | 모두 한국어 이름으로 / 모두 음차로 / 지금처럼 섞어 두기 |
| 5 | `ranger` | 레인저 (직업) | 음차 | 2 | classes.csv 1, ItemText.cs 1 | 다른 직업 다수가 '~술사'인데 활 직업만 영어 음차다. | 궁수 / 사냥꾼 / 명사수 |
| 6 | `priest` | 프리스트 (직업) | 음차 | 1 | classes.csv 1 | 한국 게임에서 굳은 말이지만 다른 술사 계열과 표기가 다르다. 개발 문서에서는 이미 '사제'로 부른다. | 사제 / 성직자 |
| 7 | `necromancer` | 네크로맨서 (직업) | 음차 | 1 | classes.csv 1 | 긴 음차라 휴대폰 화면에서 잘리기 쉽고, 다른 술사 계열과 어울리지 않는다. | 강령술사 / 사령술사 |
| 8 | `samurai` | 사무라이 (직업) | 음차 | 1 | classes.csv 1 | 일본어 음차. 세계관(무너진 왕국의 지하)과 거리가 있다. | 검객 / 무사 / 검사 |
| 9 | `stardust` | 스타더스트 / 별가루 / 별먼지 | 불일치 | 34 | item_bases.csv 21, materials.csv 8, tiles.csv 2, monsters.csv 1, MonsterSheet.cs 1 외 1개 파일 | 같은 마지막 단계 재료를 '스타더스트 광석·주괴'(장비·포탑 30여 곳), '별가루 슬라임', '별먼지의 부름' 세 이름으로 부른다. | 별가루 / 별먼지 / 스타더스트로 통일 |
| 10 | `dulle` | 둘레 (주변 뜻) | 어색 | 163 | skills.csv 93, SkillForks.cs 40, weapon_kinds.csv 6, materials.csv 6, goals.csv 5 외 8개 파일 | '둘레'는 둘레 길이·가장자리를 뜻한다. '둘레 4칸의 적', '둘레 동료'처럼 '주변'의 뜻으로 160여 번 쓰여 번역투처럼 읽힌다. | 주변 / 근처 / 곁 |
| 11 | `gyeonun` | 겨눈 쪽 / 겨눈 곳 / 겨눈 적 | 어색 | 54 | skills.csv 51, SkillForks.cs 3 | 스킬 설명 50여 곳. 문법은 맞지만 낯설고 딱딱하다. 게임 스킬 설명은 보통 '조준한'·'바라보는'을 쓴다. | 조준한 방향 / 지점 / 대상 / 바라보는 방향 / 마우스(손가락)가 가리킨 곳 |
| 12 | `cooldown` | 대기 (재사용 대기 뜻: 대기가 돈다) | 모호 | 17 | skills.csv 10, classes.csv 1, materials.csv 1, goals.csv 1, Playtest.TestGround.cs 1 외 3개 파일 | '대기가 돈다', '동료의 대기를 줄인다'는 '기다림'으로도 읽힌다. 다른 곳은 '재사용 대기'라고 써서 섞인다. | 재사용 대기시간 / 쿨타임 / 재사용 시간 |
| 13 | `waypoint` | 웨이포인트 / 길잡이 돌 | 불일치 | 13 | MapView.Full.cs 4, story.csv 3, StoryScreen.cs 2, characters.csv 1, goals.csv 1 외 2개 파일 | 빠른 이동 지점을 마을에서는 '웨이포인트', 바깥에서는 '길잡이 돌'로 부른다. 영어 음차와 우리말이 한 창(일지) 안에 같이 나온다. | 길잡이 돌로 통일 / 이동 지점 / 순간이동석 |
| 14 | `savefile` | 저장본 | 어색 | 37 | SaveMenu.cs 9, strings.csv 7, GameRoot.Title.cs 4, GameRoot.cs 4, CloudSaves.cs 3 외 4개 파일 | 사전에 있지만 게임에서 거의 쓰지 않는 말이다. 설정·내보내기 안내 30여 곳. | 저장 파일 / 세이브 / 저장 데이터 |
| 15 | `biome` | 생물군계 | 어색 | 12 | strings.csv 2, goals.csv 2, TestPanel.cs 2, LootSheets.cs 2, Tips.cs 1 외 3개 파일 | 생물학 용어라 소문·지도 안내에서 딱딱하다. | 지역 / 지대 / 바이옴 |
| 16 | `geode` | 정동 (정동 속, 정동 골렘, 금 간 정동) | 어색 | 4 | tiles.csv 2, monsters.csv 1, dungeons.csv 1 | '정동(晶洞)'은 대부분의 사람이 모르는 말이다. 던전 이름 '정동 속'은 뜻을 알기 어렵다. | 수정 동굴 / 수정 골렘 / 지오드 / 수정 알 |
| 17 | `void_abyss` | 공허 / 심연 (같은 세계를 두 이름으로) | 불일치 | 28 | materials.csv 8, story.csv 5, requests.csv 4, goals.csv 3, npcs.csv 1 외 7개 파일 | 생물군계 이름은 '공허의 심연'인데 몬스터는 '공허 정령'과 '심연 추적자', 룬은 '심연 룬', 요리는 '심연 요리'다. 어느 쪽이 그 세계 이름인지 흐리다. | 공허로 통일 / 심연으로 통일 / 지금대로(공허=물질, 심연=장소) |
| 18 | `warden` | 동굴 수호자 / 파수꾼 (같은 보스) | 불일치 | 9 | story.csv 3, materials.csv 3, characters.csv 1, arenas.csv 1, goals.csv 1 | 첫 보스 이름은 '동굴 수호자'인데 등장 칭호는 '무너진 신전의 파수꾼', 부름 재료는 '파수꾼 문양석'이다. '수호자'는 신전 수호 석상·특성 이름에도 쓰여 겹친다. | 수호자로 통일 / 파수꾼으로 통일 |
| 19 | `ganadori` | 천본앵 (사무라이 스킬) | 일본어투 | 1 | skills.csv 1 | '千本桜(센본자쿠라)'의 한자를 한국어로 읽은 말이라 뜻이 안 들어온다. | 천 송이 벚꽃 / 벚꽃 폭풍 / 꽃보라 |
| 20 | `ougi` | 오의 (오의 천섬) | 일본어투 | 2 | boss_attacks.csv 2 | '奥義(오기)'를 한국어로 읽은 말. 한국 게임은 보통 '비기'·'오의' 대신 '절기'를 쓴다. | 비기 / 절기 / 궁극 |
| 21 | `iai` | 거합 베기 / 순보 일섬 | 일본어투 | 3 | boss_attacks.csv 2, skills.csv 1 | '居合(이아이)'·'瞬步'를 한국어로 읽은 말. '발도'가 이미 같은 뜻으로 쓰인다. | 발도 베기 / 순간 걸음 일섬 / 단숨 베기 / 질풍 일섬 |
| 22 | `tide` | 물살 (물살 뱀, 물살 정령, 물살의 목걸이) | 어색 | 17 | materials.csv 4, goals.csv 3, story.csv 2, monsters.csv 2, item_bases.csv 2 외 4개 파일 | '물살'은 흐르는 물의 세기라 이름 앞에 붙으면 어색하다(물살 뱀). 영어 tide를 옮긴 말로 보인다. | 파도 / 물결 / 조류 |
| 23 | `mussel_boss` | 물살 정령 무리장 | 어색 | 1 | monsters.csv 1 | '무리장'은 사전에 없는 말이다. | 물살 정령 우두머리 / 물살 정령 대장 |
| 24 | `mimic` | 결정 흉내쟁이 | 어색 | 1 | monsters.csv 1 | 상자인 척하는 몬스터를 '흉내쟁이'로 직역했다. 게임에서는 '미믹'이 굳은 말이다. | 수정 미믹 / 결정 미믹 / 가짜 결정 |
| 25 | `capgiant` | 갓 거인 | 어색 | 1 | monsters.csv 1 | '갓'이 모자(갓)나 '갓 나온'으로 읽힌다. 버섯갓을 뜻한다. | 버섯갓 거인 / 버섯 거인 |
| 26 | `life_smith` | 생활 스킬 '대장장이' | 불일치 | 2 | npcs.csv 1, life_skills.csv 1 | 다른 생활 스킬은 농사·낚시·요리처럼 '하는 일' 이름인데 이것만 '사람' 이름이다. NPC '대장장이 강철'과도 겹친다. | 대장일 / 제작 / 단조 |
| 27 | `puppetry` | 생활 스킬 '인형술' / 인형 (소환수·펫) | 어색 | 5 | life_passives.csv 3, life_skills.csv 1, World.Life.cs 1 | 소환수와 펫을 키우는 스킬인데 '인형'이라 부른다. 특성도 '단단한 인형·큰 인형·인형 군단'이다. | 조련 / 소환술 / 교감 |
| 28 | `champion` | 챔피언 (챔피언의 가시 장화) | 불일치 | 7 | TestPanel.cs 2, item_bases.csv 1, Playtest.TestGround.cs 1, DamageBands.cs 1, World.TestGround.cs 1 외 1개 파일 | 강한 몬스터를 '정예'·'우두머리'로 부르는데 아이템 이름만 '챔피언'이다. | 정예 / 우두머리 / 투사 |
| 29 | `orb` | 오브 (무기) | 음차 | 9 | item_bases.csv 7, weapon_kinds.csv 1, TestPanel.cs 1 | 같은 줄의 다른 무기는 검·활·지팡이처럼 우리말인데 '오브'만 음차다. | 보주 / 마법 구슬 / 수정구 |
| 30 | `wand` | 완드 (무기) | 음차 | 11 | item_bases.csv 7, weapon_kinds.csv 2, skills.csv 1, TestPanel.cs 1 | '지팡이'가 따로 있어서 '완드'와의 차이가 이름으로 안 드러난다. | 마법봉 / 짧은 지팡이 / 요술봉 |
| 31 | `gauntlet` | 건틀릿 (무기) | 음차 | 9 | item_bases.csv 7, weapon_kinds.csv 1, TestPanel.cs 1 | 게임에서 흔한 말이지만 다른 무기 이름과 표기 방식이 다르다. | 권갑 / 너클 / 건틀릿 유지 |
| 32 | `smelter` | 제련기 / 대형 제련로 | 불일치 | 8 | materials.csv 5, tiles.csv 2, goals.csv 1 | 작은 것은 '제련기', 큰 것은 '대형 제련로'라 다른 기계처럼 보인다. | 제련기 / 대형 제련기 / 제련로 / 대형 제련로 |
| 33 | `egg` | 달걀 / 계란 (계란 프라이) | 불일치 | 2 | materials.csv 1, consumables.csv 1 | 재료는 '달걀'인데 요리는 '계란 프라이'다. | 달걀 프라이 / 계란으로 통일 |
| 34 | `drop` | 떨군다 / 떨어뜨린다 | 불일치 | 17 | materials.csv 14, strings.csv 1, item_bases.csv 1, Tips.cs 1 | 몬스터가 아이템을 남기는 것을 두 말로 쓴다(떨어뜨린다 30여 곳, 떨군다 17곳). '떨군다'는 고개·눈물에 쓰는 말이다. | 떨어뜨린다 / 남긴다 / 드롭한다 |
| 35 | `glasscannon` | 유리 대포 (특성) | 직역 | 1 | passives.csv 1 | 영어 'glass cannon'을 그대로 옮겼다. 영어 게임 용어를 모르면 뜻이 안 통한다. | 배수진 / 모 아니면 도 / 일격필살 |
| 36 | `gravitywell` | 중력 우물 | 직역 | 2 | monster_attacks.csv 2 | 'gravity well'의 직역. | 중력장 / 중력 소용돌이 |
| 37 | `blackhole` | 검은 구멍 | 직역 | 1 | boss_attacks.csv 1 | 'black hole'의 직역. 한국어에서는 '블랙홀'이 굳은 말이다. | 블랙홀 / 암흑 구멍 |
| 38 | `heavenarrow` | 천공의 일시 (레인저 필살기) | 어색 | 1 | skills.csv 1 | '일시(一矢)'는 '한때(一時)'로 먼저 읽힌다. | 천공의 화살 / 하늘을 꿰는 한 발 / 천공의 일격 |
| 39 | `charge` | 전하 (전격술사 스킬·자원) | 모호 | 7 | skills.csv 3, SkillForks.cs 2, classes.csv 1, ClassMechanics.cs 1 | '전하'가 '殿下(임금)'와 소리가 같아, 왕국 이야기 속에서 헷갈린다. | 충전 / 전기 충전 / 전류 |
| 40 | `naedo` | 내구 (결계 내구) | 어색 | 15 | skills.csv 9, SkillForks.cs 4, classes.csv 1, ClassMechanics.cs 1 | 명사로 홀로 쓰여 끊긴 느낌이다. | 내구도 / 체력 |
| 41 | `hp` | 생명력 / 체력 | 불일치 | 14 | skills.csv 3, strings.csv 2, life_passives.csv 2, DifficultyText.cs 2, SkillForks.cs 2 외 3개 파일 | 플레이어는 '생명력'(110여 곳), 난이도·소환수·결계는 '체력'(17곳)으로 쓴다. | 생명력으로 통일 / 체력으로 통일 |
| 42 | `button` | 단추 (UI 버튼) | 어색 | 8 | goals.csv 3, strings.csv 1, GameRoot.Title.cs 1, InventoryWindow.Skills.cs 1, SkillBar.cs 1 외 1개 파일 | 옷 단추로 먼저 읽힌다. 게임 UI는 '버튼'이 굳은 말이다. | 버튼 / 단추 유지 |
| 43 | `write` | 적는다 (이름을 적는다, 다른 이름을 적는다) | 어색 | 10 | GameRoot.Title.cs 5, strings.csv 4, weapon_kinds.csv 1 | 입력칸 안내가 '~을 적는다' 평서문이라 명령인지 설명인지 애매하다. | 입력하세요 / 적어 주세요 / 입력 |
| 44 | `gos` | 곳 (지도에서 곳을 골라) | 어색 | 2 | strings.csv 1, Tips.cs 1 | '곳'이 홀로 목적어가 되면 어색하다. | 지점 / 위치 / 장소 |
| 45 | `clothes` | 윗옷 / 아랫옷 (캐릭터 만들기) | 어색 | 4 | strings.csv 2, GameRoot.Title.cs 2 | 캐릭터 꾸미기 메뉴는 보통 '상의/하의'를 쓴다. '아랫옷'은 일상에서 드물다. | 상의 / 하의 / 옷 / 바지 |
| 46 | `smooth` | 매끈 (글꼴 종류) | 어색 | 2 | strings.csv 1, GameRoot.Title.cs 1 | '도트'의 반대로 '매끈'만 쓰여 형용사가 잘린 느낌이다. | 부드러운 글꼴 / 일반 / 매끈한 글꼴 |
| 47 | `quit` | 끝내기 (시작 화면) | 어색 | 2 | strings.csv 1, GameRoot.Title.cs 1 | 다른 메뉴는 명사형인데 이것만 동사형이고 무엇을 끝내는지 흐리다. | 게임 종료 / 나가기 |
| 48 | `ore_trader` | 광석상 마그 (NPC) | 어색 | 2 | npcs.csv 2 | '광석상'이 광석으로 만든 상(像)으로 읽힌다. 다른 NPC는 '상인 도라', '왕실 상인 엘라'처럼 '상인'을 쓴다. | 광석 상인 마그 / 광석장수 마그 |
| 49 | `solar` | 태양광 판 | 어색 | 4 | tiles.csv 1, materials.csv 1, goals.csv 1, InventoryWindow.cs 1 | '태양광 패널'·'태양 전지판'이 굳은 말이다. | 태양광 패널 / 태양 전지판 |
| 50 | `elixir` | 엘릭서 (특성) | 음차 | 1 | life_passives.csv 1 | 다른 곳은 모두 '물약'인데 이 특성만 '엘릭서'다. | 영약 / 비약 / 만능 물약 |
| 51 | `refill` | 되찬다 (버서커 설명) | 어색 | 1 | classes.csv 1 | 사전에 없는 활용이다. | 되채운다 / 회복한다 |
| 52 | `kekkai` | 결계 / 결계술사 | 일본어투 | 26 | skills.csv 16, SkillForks.cs 4, classes.csv 3, passives.csv 2, ClassMechanics.cs 1 | '結界(겟카이)'는 일본 작품에서 들어온 말이다. 다만 국내 게임·웹툰에서도 널리 쓰여 바꾸지 않아도 된다. | 결계 유지 / 방벽 / 방벽술사 / 수호진 / 수호술사 |
| 53 | `native_numbers` | 수를 고유어로 뒤에 붙이기 (주괴 다섯, 적 둘, 칸 넷) | 문체 | 20 | requests.csv 8, materials.csv 8, npcs.csv 1, story.csv 1, monster_attacks.csv 1 외 1개 파일 | 안내·스킬 설명에서 수를 '주괴 다섯'·'칸 넷'처럼 쓴다. 바르지만 게임 설명은 보통 숫자(4칸, 방 3개)로 써서 한눈에 읽힌다. | 숫자로 (방 3개, 4칸) / 지금대로 |
| 54 | `misc_odd` | 끝자락 반지 / 갱목 버팀목 / 심연 요리 | 어색 | 3 | tiles.csv 1, consumables.csv 1, item_bases.csv 1 | 뜻이 흐리거나(끝자락 반지, 심연 요리) 같은 말이 겹친다(갱목=버팀목). | 세계 끝 반지 / 갱목 / 공허 만찬 / 이름마다 직접 입력 |
