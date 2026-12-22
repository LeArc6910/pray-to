# 총괄 관리 세션 인수인계 (2026-12-01)

현황판: https://claude.ai/artifact/9LdoMz1sXVaFYFqzTncgBH (갱신 방법 `Docs/Dashboard.md`). 이전 세션들의 아티팩트·문서 모음은 `Docs/Materials.md`(새 세션에 넘기는 기준)

현재 총괄 세션: `session_01SfAJxmuDaehJqcKrNeXqmU`(옛 총괄 `session_01SfAJxkWJ9vg2xXhTVgdmsv`은 보관). 주간 점검 예약 `trig_014Nf4ie8egs3PSR1wSSuzGA`(매주 화 17:00 KST)가 이 세션에 묶여 있다(옛 `trig_018WEua9Xr4HP5Zgpk8Wgmo3`은 꺼 둠, 삭제 권한 없음). 현황판 세션 `session_01SfAJxkTT17bLLY1pCLi6gA`(끝남).

사람 결정(2026-11-29): 총괄 관리는 Sonnet 새 세션이 맡는다(긴 대화의 토큰을 아끼려고). 이 문서는 그 세션이 처음 읽을 것이다. 자세한 규칙은 `CLAUDE.md`(특히 "작업 분담", "토큰 아끼기", "규칙")가 먼저다.

## 총괄 세션이 하는 일

- 사람 요청을 받아 하위 세션을 만들어 맡기고(`create_session`, 저장소를 꼭 붙인다: `source_url: https://github.com/LeArc6910/pray-to`), 보고를 받아 사람에게 짧게 한국어로 전한다
- 모델(사용자 결정, 2026-12-22): 모든 개발 작업은 Opus 5.6 `effort: high`(`model: opus`로 만든다). 도트 그림·소리도 Fable 없이 Opus. 옛 규칙: 코딩 `claude-opus-5-5`, 그림·소리 `claude-fable-5-2`. 아주 간단한 일은 `sonnet`(CLAUDE.md "토큰 아끼기"). 총괄 세션은 코드를 직접 고치지 않고 맡긴다(한두 줄 문서 고침은 직접 해도 된다)
- 맡기는 글 끝에 꼭: "끝나면(막혀도) `send_message`로 `session_id: "@parent"`에 결과 요약(커밋, 숫자, 남은 것)을 보내고 차례를 끝낸다"
- 맡긴 뒤 `send_later`로 20~30분 뒤 확인을 건다. 확인 때 `get_session`의 `status_bucket`과 `git log`로 보고, 끝났으면 결과를 사람에게 전하고 `archive_session`으로 닫는다(사람 검토 뒤 이어 할 수 있는 세션은 열어 둔다). 세 번 넘게 그대로면 사람에게 알린다. `sleep`으로 기다리지 않는다
- 보고를 그대로 믿지 말고 사실을 확인한다(예: 문서의 "다음 할 일"이 낡았을 수 있다 — `git log`와 세션 목록을 본다)
- 사용량: 경고(`rate_limit_info`)를 이유로 멈추지 않는다. 사람이 직접 확인하고 필요하면 직접 중지를 요청한다(사용자 결정, 2026-12-02. 옛 5시간 80%·주간 90% 멈춤 규칙은 폐기)
- 사람 컴퓨터는 2026-11-29 밤부터 꺼져 있다. 로컬 감시·PlayMode·local-screens 사진이 오지 않으니, 하위 세션은 클라우드 확인(dotnet test, Unity 쪽·WebGL 컴파일, ArtPreview, 웹 점검)으로 대신하고 에디터가 필요한 확인은 `LOCAL_TASKS.md`에 단계로 적는다
- 웹 데모 배포가 "멈춘" 것처럼 보이면 대개 연달은 푸시로 앞 배포가 취소된 것이다(`web-demo.yml` 실행 목록 확인)

## 하위 세션 (2026-12-01 인수인계 뒤)

세션은 일 하나에 하나이고 끝난 세션은 문서에 인계를 남기고 보관한다. 새 일은 사람이 "진행해"라고 한 묶음만 새 세션으로 시작한다(`Docs/NextTasks.md`).

| 세션 | id | 상태 |
|---|---|---|
| 현황판 | `session_01SfAJxkTT17bLLY1pCLi6gA` | 끝남·보관(Artifact 현황판, `Docs/Dashboard.md`) |
| 시나리오 이어받기(6·7장·엔딩 문서) | `session_01SfAJxiLPYzKLHPk8e6jbpW` | 작업 중(문서만, 번호안은 Scenario.md) |
| 엔드게임 보스 6종 구현(옛 묶음) | `session_01SfAJxhVtX2x9Q4KyUagESH` | 2026-12-01 사람 결정으로 셋으로 나눔: 보스 조우 BE1·BE2를 끝내고 닫음. 이어 할 것은 아래 세 줄 |
| 레벨 상한 60 | `session_01SfAJxjJkM6g7MumTRa5Bmj` | LC1·LC2 끝·보관(2026-12-01). 남은 것은 `Docs/LevelCap60.md` 8절. 옛 설명: LC1부터(`Docs/LevelCap60.md` 6절), 다음 LC2. 사람 고를 것 둘(7절)은 추천안대로 |
| 보스 조우 기믹(BE3·BE4) | `session_01SfAJxji73EFeyzwyYt9Ks9` | 끝·보관(2026-12-01). 보스 열둘 기믹화, 웹 점검 gimmick 통과 |
| 보스 조우 BE6 | `session_01SfAJxmg8n8cHpof9VHFd9k` | BE6(단서, 시나리오 세션과 번호 맞추기). 남은 점검 실패(개미귀신 입장 등)도 살핌. 끝나면 보스 아레나 검토 아티팩트 갱신(사람 요청 2026-12-01). 다음 BE5(균열 D1 뒤) → BE7(Fable) |
| 보스 조우 BE5(대기) | `session_01SfAJxkbj5yTtrt5PAGUqZM` | 균열 디펜스 D1이 main에 들어오면 총괄이 깨워 시작. 부름 아이템 다섯·문양석 |
| 보스 조우 BE7(Fable) | `session_01SfAJxkvkaUmP5pyNDgAzo3` | 기믹 소품·꾸밈·안개벽·미끼 그림(코드 도트). 부름 아이템 그림은 BE5 뒤 |
| 엔드게임 보스 | `session_01SfAJxhjekCdo8wrdNye23f` | EB0 → 쌍둥이 → 카일 → 거신 → 모르비스 → 옛 마왕 → 포식자 → 엔딩(`Docs/EndgameBosses.md` 5절). 아레나·시트를 BE3·BE4와 함께 고치므로 BE3·BE4 뒤가 안전 |
| 균열 디펜스 구현 | `session_01SfAJxjwEps7bPEzEDNYjJR` | 작업 중(D1부터, LC1 뒤 레벨 파일 확인) |
| 성장 시스템 | 새 `session_01SfAJxhS7K1z7b2xTNtsaHs`(옛 `...ijwtCTcMTTBHgve69` 보관) | 새 세션이 이어받음(진행 대기). 이어 할 일은 `Docs/ClassOverhaul.md`·`ProgressionReview.md` |
| 보스 패턴·필살기 | 새 `session_01SfAJxhwkX62aaUywr9zHbG`(옛 `...hHwBhTDyBmJzSZ4ga` 보관) | 새 세션이 이어받음(요약만, 진행 대기). 필살기 개선 18건은 4차까지 끝남(`FinisherReview.md` 33행은 낡은 문구, 정정 대기). 남은 것은 사람 결정 둘: 왕관의 별자리 빈도((가) 별자리 선행 조건에서 감옥 사용 조건 풀기 / (나) 수정 여왕 3페이즈를 길게, `FinisherReview3.md` 69행), 필살기 점검표(아티팩트 FdzpUJ…) 새 의견 |
| 마을 배치 | 새 `session_01SfAJxmDWPaznCQaLigfF3w`(옛 `...kCxNW1dHrBFPhZpue` 보관) | 새 세션이 이어받음(진행 대기, 소품 답·사용량 퍼센트 대기) |
| 보관됨 | 보스 아레나(`...kc1xGbx211rkpyWdL`, 안내서 `Docs/BossArenaGuide.md`), 엔드게임 보스 기획, 균열 디펜스 기획, 시나리오, 이펙트 점검 | 이펙트 점검의 로컬 PlayMode 실패 일곱은 `LOCAL_TASKS.md` 200단계 |

로컬 세션 "NPC 대화 초상화 21명 다시 그리기"는 사람이 "다 골랐어"라고 하기를 기다린다.

## 사람에게 받을 답 (모아 두기)

균열 디펜스 A~D는 모두 ①로 정해졌고(`Docs/RiftDefense.md` 185행) 보스 아레나 7절도 추천대로 정해졌다. 남은 것:

- 붉은 별의 용(`Docs/RedDragon.md` 11절): 이름, 이어 하기, 초신성 끊기, 혼자 싸움(모두 추천안이 있음)
- 레벨 상한 60(`Docs/LevelCap60.md` 7절)의 고를 것 둘(광석이 나는 곳 등, 추천 "별이 떨어진 곳")
- 성장(`Docs/ProgressionReview.md` 7절): 방향(1번)·셋째 클래스(2번, 클래스 개편으로 필요 없어짐)·계단 은혜(5번)
- 왕관의 별자리 빈도 방안 선택, 필살기 점검표 재검토(`Docs/FinisherReview.md` 4번)
- 마을 소품 진행 여부(마을 배치 세션)
- 아라네 세 단 굴은 사람이 싸워 보고 정한다(`Docs/BossArenaGuide.md`)

## 순서(정해진 것)

보스 아레나 A1→A2→A3→A4→A5(진행 중) → 엔드게임 보스 EB0→쌍둥이→카일→거신→모르비스→옛 마왕→포식자→엔딩, 균열 디펜스 D1은 A4 뒤. 레벨 상한 60(새 장비 구간 "스타더스트", 광석은 "별이 떨어진 곳").

## 세션 비용 기준표 (2026-12-01)

한 주 뒤(2026-12-08쯤) 같은 표를 다시 뽑아 비교한다.

| 세션 | 비용 | 컨텍스트·메모 |
|---|---|---|
| 이펙트 점검 | $105 | 컨텍스트 61만, 쓰기 캐시 590만 |
| 보스 패턴·필살기 | $97 | 65만, 읽기 3억 1천만 |
| 마을 배치 | $50 | 27만 |
| 성장 시스템 | $40 | 16만(압축 뒤) |
| 보스 아레나 | $36 | 60만 |
| 시나리오 | $24 | |
| 엔드게임 보스 기획 | $20 | |
| 균열 디펜스 기획 | $5 | |
| 워닝 사인 줄이기 | $7 | 28만 |

한 주 비교(2026-12-08, 주간 점검): 총괄 $41.9(컨텍스트 10.9만, 15만 이하라 교체 안 함). 용어 점검 $3.7(12.2만), 안내 문구 조사 $5.3(12.8만). 이전 표의 큰 세션들은 모두 보관됨.

## 토큰 아끼기 새 규칙 한 줄 요약 (사람 결정, 2026-12-01, 자세한 것은 `Docs/Workflow.md`)

- a. 세션은 일 하나에 하나. 컨텍스트 15만 토큰 넘으면(사용자 결정, 2026-12-01: 자동 압축선 18.4만보다 먼저) 문서로 인수인계하고 새 세션
- b. 큰 세션은 다시 깨우지 않는다(15만 이하만 재사용)
- c. 끝난 세션은 푸시 안 한 작업이 없고 인수인계가 문서에 있으면 바로 `archive_session`. 사람 응답 기다리는 세션은 응답이 오면 새 세션이 이어받고 옛 세션을 닫는다
- d. 큰 파일은 통째로 읽지 않는다(`Docs/INDEX.md`, grep, 줄 범위)
- e. 명령 출력은 파일로 받고 `tail -n 30`이나 grep으로 읽는다
- f. 모델: 설계·기획·버그 원인 opus, 명세 분명한 시트·문서·테스트·점검 정리 sonnet, 그림·소리 fable
- g. 총괄 세션은 주 1회(화 17:00) 점검 때 이 문서를 갱신하고, 15만을 넘으면 새 세션으로 바꾼다. 보고는 새로 바뀐 것만 짧게, "사람이 답할 것" 목록은 이 문서 한곳에만 둔다
