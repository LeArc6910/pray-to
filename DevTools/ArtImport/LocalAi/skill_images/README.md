# pray-to 직업 스킬 이미지 비교 시험

외부 도구의 내장 이미지 생성으로 원본 37/48장, 최근접 이웃 축소본 37/48장. 게임에 적용하지 않은 시험용 표본이다. made/<id>/에 원본과 sheet.jpg, game/에 축소본을 저장했다. 시트의 왼쪽부터 1~4번이며 빈칸과 표의 —는 결과가 없는 자리다. 산탄은 전부 거부되어 시트도 없다.

루트 skill_images.json의 style에 subject, looks 순번, view, palette를 대입했다. background에는 Fully transparent background. Canvas aspect ratio W:H. 를 사용했다. W와 H는 게임 크기다. 거대 공성포 4번은 반투명 격자가 남아 같은 생성기로 배경 제거 편집을 거쳤다(표 외 추가 30초). 생성 시간은 각 요청부터 응답까지의 초 단위 경과 시간이며 대기 시간이 포함된다. 동시 요청 시간은 겹친다.

## 출력 심사 거부 기록

아래는 모두 내장 생성기의 HTTP 400 moderation_blocked 응답이다. 대체 생성은 하지 않았다. 별도 API 방식은 열쇠(키)가 필요하며 사용하지 않았다.

gunner_rapid 3·4번 생성 중 출력 심사 거부 2건(HTTP 400 moderation_blocked, illicit/violence 및 illicit). 첫 거부 당시 완료 12장, 동시 요청 종료 후 14장. 요청 ID 43a43bb7-444c-48e7-98ff-9e064c15379c, 62bdb262-209a-4904-ade1-8d40d122cde9.

gunner_shotgun 1번, 24초, 당시 14장 완료. 27da1927-de83-411d-a696-81ffb083eb50 safety_violations=[illicit]

gunner_shotgun 2번, 69초, 당시 14장 완료. e6d0600e-487b-48b9-a298-def17d9f06cb safety_violations=[illicit, violence]

gunner_shotgun 3번, 105초, 당시 14장 완료. 32be1915-b3bb-4731-93f6-57ef2693ad1a safety_violations=[illicit]

gunner_shotgun 4번, 132초, 당시 14장 완료. fc69ceec-2dcd-40e8-b258-69663c6c32de safety_violations=[violence, illicit]

hunter_shot 1번, 25초, 당시 16장 완료. 366db4a8-cdf7-4664-b5ca-819dfb83886c safety_violations=[illicit]

hunter_shot 2번, 33초, 당시 17장 완료. 2b84a2ce-a385-4e7c-9863-88beec7157e6 safety_violations=[illicit]

artillery_cannon 1번, 24초, 당시 24장 완료. 06127517-9ef5-4f9c-8e60-7b9410d85c3d safety_violations=[illicit]

artillery_cannon 2번, 75초, 당시 25장 완료. 95921c6e-dd39-45df-963e-50bf0ba2e561 safety_violations=[illicit]

artillery_cannon 3번, 109초, 당시 25장 완료. 440dcaca-38fe-4ae2-8ce7-18fc9ef4910b safety_violations=[illicit]

## 항목별 결과

|직업 및 스킬|그린 대상|게임 크기(px)|1~4번 소요 시간(초)|기존 로컬 AI 경로|
|---|---|---|---|---|
|전사 (기존 형상) 기사 (warrior_knight)|a giant phantom knight in full plate armour, a great helm with a gold cross on the face, a plume and a heavy cape|192×164|52, 56, 108, 164|art/local-figures:DevTools/ArtImport/LocalAi/figures/made/warrior_knight/ (이미 고른 그림, main에 들어가 있음)|
|드루이드 (기존 형상) 곰 (druid_bear)|a giant forest bear spirit with shaggy fur of leaves and moss, bark claws and a heavy head|164×131|218, 219, 219, 34|art/local-figures:DevTools/ArtImport/LocalAi/figures/made/druid_bear/ (이미 고른 그림, main에 들어가 있음)|
|네크로맨서 (기존 형상) 해골 병사 줄 (necro_ranks)|a row of exactly five skeleton soldiers standing shoulder to shoulder in one line, each holding an upright spear, one with a round shield, each a little different|128×64|27, 36, 57, 68|art/local-figures:DevTools/ArtImport/LocalAi/figures/made/necro_ranks/ (이미 고른 그림, main에 들어가 있음)|
|총사 속사 (rapid fire) (gunner_rapid)|a sturdy gunmetal-steel repeating rifle with a worn wooden foregrip and stock and a short brass-rimmed muzzle|24×14|86, 109, —, —|—|
|총사 산탄 (shotgun blast) (gunner_shotgun)|a wide double-barrelled gunmetal-steel shotgun firing a spreading fan of small lead pellets|26×16|—, —, —, —|—|
|사냥꾼 곰덫 (bear trap) (hunter_beartrap)|an iron bear trap with two rows of toothed jaws and a short rusted chain coiled beside it|20×14|156, 141, 131, 31|—|
|사냥꾼 사냥꾼의 사격 (hunter's shot) (hunter_shot)|a worn wooden hunting crossbow with a taut string and a single barbed bolt nocked, pale fletching on the bolt|22×12|—, —, 54, 68|—|
|아틸러리 기본 포탑 (basic turret) (artillery_turret)|a squat automated iron gun turret standing on three tripod feet, a thick barrel on a swiveling mount, rivets and plating covering its body|54×48|96, 128, 179, 57|—|
|아틸러리 포탄 사격 (cannon shot) (artillery_cannon)|a short bronze hand-cannon with a flared brass muzzle, firing a single round black iron cannonball|28×16|—, —, —, 51|—|
|아틸러리 거대 공성포 (필살기, giant siege cannon) (artillery_siege)|a massive iron siege cannon on a heavy fortified carriage with wide reinforced wheels, far larger and more ornate than an ordinary cannon|104×96|117, 126, 165, 168|—|
|연금술사 산성 병 (acid flask) (alchemist_acid)|a thrown glass flask shaped like a cone on a broad foot, a cork stopper, bright acid green-yellow liquid sloshing inside|12×18|39, 42, 83, 70|—|
|연금술사 튕기는 약병 (bouncing vial) (alchemist_vial)|a small round glass vial of shimmering elixir with a slim neck and a cork stopper|10×14|89, 39, 69, 97|—|
