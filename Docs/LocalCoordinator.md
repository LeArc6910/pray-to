# 로컬 작업 총괄 관리 인수인계 (2026-12-02)

사람 결정(2026-12-02): "하위 세션 만들어서 거기서 내용 정리하고 질문해줘. 관리세션에서는 별도의 작업을 하지 않을거야"에 이어, 클라우드의 총괄 관리 방식(`Docs/Coordinator.md`, `Docs/Workflow.md`)을 로컬 쪽에도 그대로 적용하기로 했다. 이 문서는 로컬 쪽(이 컴퓨터, `K:\게임 개발`)의 인수인계 문서다. 클라우드 쪽 `Docs/Coordinator.md`와는 별개 — 세션 id 체계(`local_…` vs `session_…`)와 작업 종류(로컬 AI 그림·Unity 에디터)가 다르다.

## 로컬 총괄 세션이 하는 일

`Docs/Workflow.md`를 그대로 따른다. 특히:

- 사람 요청을 받아 하위 세션을 만들어 맡기고(`mcp__ccd_session__start_session`), 보고를 받아 짧게 한국어로 전한다. 총괄 세션은 직접 코드·그림 작업을 하지 않는다(문서 한두 줄 고침은 직접 해도 된다)
- 모델: 코딩·설계는 Opus, 도트 그림·사운드는 Fable(`claude-fable-5-2`), 아주 간단한 일은 Sonnet
- **세션당 컨텍스트 15만 토큰 넘으면 인수인계 문서를 쓰고 새 세션으로 바꾼다**(2026-12-01 20만에서 낮춤, `CLAUDE.md`·`Docs/Coordinator.md` 규칙 a — 클라우드 세션의 자동 압축선이 18만 4천이라 그보다 먼저 넘기려는 것). 열어 둔 큰 세션은 15만 넘으면 다시 깨우지 않는다. `mcp__ccd_session_mgmt__get_usage`로 확인
  - **주의**: 이 숫자는 클라우드 세션(약 20만 창)을 기준으로 정했다. 이 컴퓨터의 Claude Code 데스크톱 세션은 `get_usage`의 `context.contextWindow`가 100만, `autoCompactsAtPercent`가 97(=97만 토큰)로 훨씬 크게 나온다(모델·환경마다 다를 수 있으니 세션마다 `get_usage`로 실제 창 크기를 본다). "15만 토큰"을 그대로 가져다 쓰면 이 세션은 창의 15%만 써도 인수인계하게 되어 자동 압축(97%)과 전혀 안 맞는다. 로컬에서는 **토큰 숫자가 아니라 `percentUsed`를 자동 압축 기준(`autoCompactsAtPercent`)에 견줘서** 본다 — 예컨대 그 기준의 80% 안팎(100만 창이면 약 78만 토큰)에 이르면 인수인계. 이 글을 쓴 총괄 세션은 34%(33만 토큰)였는데, 자동 압축 기준(97%)에는 한참 못 미쳐 실은 아직 급하지 않았다 — 다만 "관리 세션은 직접 작업하지 않는다"는 이미 정해진 역할이라 하위 세션에 맡기는 것 자체는 그대로 한다
- 끝난 세션(푸시 안 한 작업 없음)은 `archive_session`으로 닫는다. **단, 사람 응답(고르기 페이지 등)을 기다리며 커밋 안 된 작업 폴더(worktree)를 쥐고 있는 세션은 archive하지 않는다** — archive가 worktree를 지울 수 있다. 먼저 WIP 커밋을 시키고, 사람이 응답하면 새 세션이 이어받은 뒤에 닫는다
- 로컬 사용량(`get_usage`의 `plan.windows`)이 5시간 80%·주간 90% 넘으면 새 작업을 멈추고 사람에게 알린다(`CLAUDE.md`)
- 하위 세션을 찾을 땐 `ListAgents`로 정확한 이름(중복 시 `[ref]` 포함)을 확인하고 `SendMessage`로 보낸다

## 2026-12-02 인수인계 당시 상태

이 문서를 쓴 총괄 세션(`local_ca0c6573-3a88-43ea-a06b-8b4032b92e1d`, worktree `elegant-proskuriakova-8eb340`)은 컨텍스트 34%(33만 토큰, 위 "주의" 참고 — 이 창 기준으론 실은 급하지 않았다). worktree는 origin/main(`55473833` → 이후 `dfefd912`)에 맞춰 두었다(낡은 중복 `.meta` 넷은 지움).

| 하위 세션 | 상태 |
|---|---|
| NPC 대화 초상화 21명 (`local_57cc6613…`, worktree `boss-ai-sprites-f30e62`) | 컨텍스트 52%(51만 5천 토큰). **21명 × 표정 6개(126장) 전부 이미 main에 있다**(`bf38d9d7`, Anima aesthetic v1.1 — 처음 골랐던 도트 LoRA 넷이 아니라 사람이 그 뒤 이 화풍으로 바꿔 전부 다시 만든 것. 이 총괄 세션이 놓치고 있던 진행이었다). 지금은 **QA 단계**: 고르기 페이지(`http://127.0.0.1:8767`, 그 worktree의 `.claude/launch.json` "portrait-review" 또는 `python -I DevTools/ArtImport/LocalAi/review/portrait_review.py 8767`)에서 126장 중 어색한 것을 "다시"로 표시 + 메모, `picks.json`에 저절로 저장(2026-12-02 기준 0/126 — 아직 아무도 검토 안 함). 커밋 안 된 작업(표정 재생성 프롬프트 `v_*.txt`, `candidates.py`, 이 review 도구)은 WIP 커밋 `ff303466`(해당 브랜치, 푸시 안 함)에 들어 있다. **사람이 "다시" 표시한 것이 있으면**: ① GPU 잠금 잡고 헤드리스 ComfyUI(포트 8195) ② `candidates.py make`로 표시된 표정마다 후보 10장(neutral을 다시 찍으면 그 사람 다섯 표정도 새 얼굴로) ③ `candidates.py cut`으로 게임 크기로 줄여 같은 페이지에서 고르기 ④ 고른 것을 `unline.py`(주름·눈 밑 그림자, 젊은 사람만) → `portrait.py`로 `out/final` → `Resources/Portraits` 교체 → Unity 시험 → main 푸시. 1024px 원본(`out/an_faces`)과 `out/final`은 git 밖이라 `F:\Comfy-Desktop\pray-to-drafts\2026-11-29\portraits\`에도 복사해 둠(다른 worktree에서 이어받으면 그걸 `out/an_faces`로 가져와야 함). 자세한 절차는 `Docs/NpcPortraits.md`. **"다시" 표시가 없으면 할 일 없음 — QA만 끝내면 된다** |
| AI 그림 파이프라인 개선 (`local_163926b3…`, worktree `mystifying-franklin-7c5191`, Fable 요청했으나 `get_session`엔 opus로 보임 — 확인 필요) | 컨텍스트 13%(12만 8천 토큰). 커밋 없음(아직 조사만 함). 단색 배경 투명도 풀기·sprite-gen 도구·로컬 영상 모델·좌우 뒤집기 네 가지를 정리해 사람에게 "무엇부터 할지" 물어보고 **답을 기다리는 중**. 사람이 답하면 이 세션을 그대로 이어 쓸 수 있다 |

## 사람에게 받을 답 (모아 두기)

- NPC 초상화 126장 QA(위 표 — 급하지 않음, 어색한 것 있으면 고르기 페이지에서 "다시" 표시)
- AI 그림 파이프라인 개선 네 가지 중 무엇부터 할지(배경 지우기 / 로컬 영상 모델 / sprite-gen 도구 / 좌우 뒤집기 확인, 여럿 선택 가능)

## 참고

- `Docs/NpcArtDrafts.md`: NPC 초상화·마을 도트·몬스터 다시 그리기 전체 기록과 사람이 고른 것
- `LOCAL_TASKS.md`: 로컬 세션 결과 보고 전체
- `CLAUDE.md`, `Docs/Workflow.md`: 작업 분담·토큰 아끼기 전체 규칙
- 기억: `pray-to-coordinator-role`(관리 세션 역할), `pray-to-local-session`, `pray-to-record-local-work`, `pray-to-watch-off`
