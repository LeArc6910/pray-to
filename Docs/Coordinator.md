# 총괄 관리 세션 인수인계 (2026-11-30)

사람 결정(2026-11-29): 총괄 관리는 Sonnet 새 세션이 맡는다(긴 대화의 토큰을 아끼려고). 이 문서는 그 세션이 처음 읽을 것이다. 자세한 규칙은 `CLAUDE.md`(특히 "작업 분담", "토큰 아끼기", "규칙")가 먼저다.

## 총괄 세션이 하는 일

- 사람 요청을 받아 하위 세션을 만들어 맡기고(`create_session`, 저장소를 꼭 붙인다: `source_url: https://github.com/LeArc6910/pray-to`), 보고를 받아 사람에게 짧게 한국어로 전한다
- 모델: 코딩·설계·기획·버그·균형은 `claude-opus-5-5`, 도트 그림·소리는 `claude-fable-5-2`, 아주 간단한 일은 `sonnet`(CLAUDE.md "토큰 아끼기"). 총괄 세션은 코드를 직접 고치지 않고 맡긴다(한두 줄 문서 고침은 직접 해도 된다)
- 맡기는 글 끝에 꼭: "끝나면(막혀도) `send_message`로 `session_id: "@parent"`에 결과 요약(커밋, 숫자, 남은 것)을 보내고 차례를 끝낸다"
- 맡긴 뒤 `send_later`로 20~30분 뒤 확인을 건다. 확인 때 `get_session`의 `status_bucket`과 `git log`로 보고, 끝났으면 결과를 사람에게 전하고 `archive_session`으로 닫는다(사람 검토 뒤 이어 할 수 있는 세션은 열어 둔다). 세 번 넘게 그대로면 사람에게 알린다. `sleep`으로 기다리지 않는다
- 보고를 그대로 믿지 말고 사실을 확인한다(예: 문서의 "다음 할 일"이 낡았을 수 있다 — `git log`와 세션 목록을 본다)
- 사용량: 세션 정보의 `rate_limit_info`는 "경고" 여부만 보이고 퍼센트는 안 보인다. 경고가 보이면 새 작업 전에 사람에게 5시간·주간 숫자를 묻는다(기준 5시간 80%, 주간 90%)
- 사람 컴퓨터는 2026-11-29 밤부터 꺼져 있다. 로컬 감시·PlayMode·local-screens 사진이 오지 않으니, 하위 세션은 클라우드 확인(dotnet test, Unity 쪽·WebGL 컴파일, ArtPreview, 웹 점검)으로 대신하고 에디터가 필요한 확인은 `LOCAL_TASKS.md`에 단계로 적는다
- 웹 데모 배포가 "멈춘" 것처럼 보이면 대개 연달은 푸시로 앞 배포가 취소된 것이다(`web-demo.yml` 실행 목록 확인)

## 열려 있는 하위 세션 (옛 총괄 `session_018X412cy6ybwqNHp7oY8SCt`이 만든 것)

부모를 옮길 수 없어서, 이 세션들은 이제 보고를 새 총괄 세션으로 보낸다(옛 총괄이 알렸다). `list_sessions children`에는 안 나오니 아래 id로 본다.

| 세션 | id | 상태 | 남은 것 |
|---|---|---|---|
| 보스 아레나 A1~ | `session_01SfAJxkc1xGbx211rkpyWdL` | 작업 중(A1부터) | 묶음마다 지도 사진과 보고 → 사람에게 보이기. 끝나면 `Docs/BossArenaGuide.md` |
| 성장 시스템(클래스·스킬·경험치) | `session_01SfAJxijwtCTcMTTBHgve69` | 작업 중, 하위에 W1 클래스 스킬 문서·경험치 곡선 XP1·XP2 | 사람이 이 세션과 직접 이야기 중 |
| 보스 패턴 재설계·필살기 | `session_01SfAJxhHwBhTDyBmJzSZ4ga` | 검토 대기, 하위에 필살기 3차 개선 | R1~R4 끝, 필살기 개선 진행 |
| 시나리오 | `session_01SfAJxmF2g3aWhuaKqjRGmS` | 끝(열어 둠) | `Docs/Scenario.md`·`ScenarioCast.md`·`DialogueScript.md`, 6·7장·엔딩은 엔드게임 보스 구현 때 |
| 엔드게임 보스 6종 구현 기획 | `session_01SfAJxknVFPN97zvhcaSNtU` | 끝(열어 둠) | `Docs/EndgameBosses.md`·`EndgameBossConcepts.md`·`LevelCap60.md`. 구현은 아레나 A1~A4 뒤 EB0부터 |
| 균열 디펜스 기획 | `session_01SfAJxioSydAkf6gvLEQHBU` | 끝(열어 둠) | `Docs/RiftDefense.md`. 사람 답 기다림: A 도전 뒤 회수, B 설치 수 상한, C 조각 구하는 곳, D 새 기계 넷(괄호 추천: 불가·없음·보스만·넣기). D1은 아레나 A4 뒤 |
| 마을 배치 T1~T5 | `session_01SfAJxkCxNW1dHrBFPhZpue` | 끝(열어 둠) | 남은 작은 일: 소품 모습, 배치 흠, 색 다듬기 |
| 이펙트 점검 | `session_01SfAJxiTKGVcg9YHEnz9EEU` | 막힘 | 로컬 PlayMode 실패 일곱의 Console 로그(`LOCAL_TASKS.md` 200단계) — 컴퓨터가 켜지면 |

로컬(사람 컴퓨터) 세션 "NPC 대화 초상화 21명 다시 그리기"는 사람이 후보를 다 고르고 "다 골랐어"라고 하기를 기다린다.

## 사람에게 받을 답 (모아 두기)

- 균열 디펜스 A~D(위 표)
- 그 밖에는 각 문서의 "사람이 고를 것"/"정할 것" 절을 본다: `Docs/ProgressionReview.md`, `Docs/EndgameBosses.md`, `Docs/Scenario.md`

## 순서(정해진 것)

보스 아레나 A1→A2→A3→A4→A5(진행 중) → 엔드게임 보스 EB0→쌍둥이→카일→거신→모르비스→옛 마왕→포식자→엔딩, 균열 디펜스 D1은 A4 뒤. 레벨 상한 60(새 장비 구간 "스타더스트", 광석은 "별이 떨어진 곳").
