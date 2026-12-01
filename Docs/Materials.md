# 하위 세션 자료 모음 (총괄이 관리, 2026-12-01)

이전 세션이 만든 아티팩트(사람 검토 페이지)와 기획 문서는 "무엇이 끝났고 무엇을 고쳐야 하는지"를 사람과 세션이 주고받는 자료다. 세션을 새로 만들어도 이 자료는 새 세션이 이어받는다. 저장소가 모아 두는 곳이고, 현황판 문서 탭도 이 표를 보여 준다.

## 규칙

- 세션이 아티팩트를 새로 만들거나 고치면 이 표에 한 줄을 더하고 푸시한다(제목, 주소, 무엇을 검토하는 페이지인지, 사람이 답한 것을 어느 문서에 반영했는지).
- 세션은 시작할 때 `git pull` 후 자기 구역의 줄을 읽고, 아티팩트의 답·의견을 `Artifact`의 `read`나 `ArtifactData`로 읽어 아직 문서에 반영되지 않은 것이 있는지 본다.
- 세션 둘이 같은 자료를 고칠 일이 생기면 총괄에 알린다. 총괄은 점검 때 이 표와 현황판 문서 탭(`docIndex`)을 맞춘다.
- 옛 세션이 보관돼도 아티팩트는 지우지 않는다.

## 자료

| 구역 | 자료 | 주소·경로 | 내용 | 이어받은 세션 |
|---|---|---|---|---|
| 성장 | 성장 개편 고르기 | https://claude.ai/artifact/Tp68hUUvaasyV3rHhGtDbY | 성장 개편 방향 고르기(반영됨, `ProgressionReview.md`·`ClassOverhaul.md` 9절) | `session_01SfAJxhS7K1z7b2xTNtsaHs` |
| 성장 | 클래스 개편 검토 | https://claude.ai/artifact/YW48crJqX8L1gvzcuJVEzA | 전투 18·생활 6 클래스 검토 | 위와 같음 |
| 성장 | 룬·결정·유물 검토 | https://claude.ai/artifact/MGEP5gkTw7EWPneEsRuAtq | 룬·결정·유물 검토 | 위와 같음 |
| 성장 | 키스톤 검토 | https://claude.ai/artifact/VAgowRxhPF8zDGQAmrazsy | 키스톤 검토 | 위와 같음 |
| 성장 | W1 클래스 스킬 검토 | https://claude.ai/artifact/WASrRgrgMTQ5ujcdRagFZz | W1 스킬 문서 여덟 검토, 사람 답 7문항 대기(`Docs/ClassW1/README.md`) | 위와 같음 |
| 보스 패턴·필살기 | 필살기 점검표 | https://claude.ai/artifact/FdzpUJ6sY4oeLThXWB7XNE | 필살기별 사람 의견(`Docs/FinisherReview.md`~`4`) | `session_01SfAJxhwkX62aaUywr9zHbG` |
| 보스 아레나 | 보스 아레나 검토 | https://claude.ai/artifact/PaqRLggivTfTFnGNiueZFX | 아레나 모양·A1~A5 검토(`Docs/BossArenaGuide.md`) | 엔드게임 세션 `session_01SfAJxhVtX2x9Q4KyUagESH`(A 묶음과 EB0이 이어짐) |
| 엔드게임 보스 | 엔드게임 보스 검토 | https://claude.ai/artifact/VwW6srpmcDWw39RqkzEBtn | 엔드게임 보스 6종 검토(`Docs/EndgameBosses.md`, `RedDragon.md`) | 위와 같음 |
| 보스 조우 | 보스 조우 기믹 검토 | https://claude.ai/artifact/CX8df6TJPCcceFfd1TWbDh | 보스 기믹 등장·단서 퀘스트·균열 부름 아이템 고를 것 1~7과 보스별 의견(`Docs/BossEncounters.md`) | 위와 같음 |
| 현황판 | pray-to 현황판 | https://claude.ai/artifact/9LdoMz1sXVaFYFqzTncgBH | 세션 카드, 문서 보기, 답 적기(`Docs/Dashboard.md`) | 총괄 |

기획 문서(`Docs/`의 기획안·점검표)는 `Docs/INDEX.md`가 목록이다. 이 표는 아티팩트와, 세션 사이에 오가는 자료를 모은 것이다.

## 아직 비어 있는 것

- 시나리오·균열 디펜스 기획·이펙트 점검·마을 배치 옛 세션이 만든 아티팩트는 현황판 db에 기록이 없다. 새 세션이 시작할 때 옛 세션의 `external_metadata.artifacts`(목록은 총괄이 `get_session`으로 확인)를 찾으면 이 표에 더한다.
