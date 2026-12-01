# 로컬 토큰 절약 방안 — 보류 (2026-12-02)

사람 요청으로 클라우드의 토큰 절약 규칙(`Docs/Workflow.md`, `Docs/TokenSavingSummary.md`)을 로컬 쪽에도 적용할 수 있는지 살펴본 기록이다. 결론은 **보류** — 로컬 작업량이 많지 않아 지금은 손대지 않는다. 나중에 로컬 작업이 늘면 이 문서부터 읽는다.

## 알아낸 것

- 클라우드가 "인수인계 기준을 20만→15만 토큰으로 낮췄다"(`CLOUD_LOG.md`)는 건 **세션을 마무리하고 문서로 넘길지 정하는 정책 숫자**였다. 클라우드 세션의 자동 압축이 18.4만에서 걸리는 걸 고정값으로 보고 그보다 일찍 넘기려는 것이었다.
- 그런데 실제로는 **압축이 걸리는 진짜 지점 자체도 설정으로 바꿀 수 있다**(공식 문서 `code.claude.com/docs/en/env-vars.md`, `model-config.md` 확인, 2026-12-02):
  - 환경변수 `CLAUDE_CODE_AUTO_COMPACT_WINDOW` 또는 settings.json의 `"autoCompactWindow": <토큰 수>` — 어느 쪽이든 **모델이 실제로 가진 창 크기를 넘어서는 못 올린다**("Whichever way you set the window, Claude Code caps it at the model's context window"). 최소 10만, 최대 100만(1M)으로 맞춰진다. 환경변수가 settings.json 키보다 우선한다
  - 비율만 낮추는 `CLAUDE_AUTOCOMPACT_PCT_OVERRIDE`도 있다(기본보다 올리지는 못함)
  - 적용하려면 이 프로젝트의 `.claude/settings.local.json`(보통 git에 안 올라감)에 `autoCompactWindow`를 넣으면 될 걸로 보이지만, 새 세션에서 `get_usage`로 실제로 반영되는지 확인은 아직 안 했다
- 이 컴퓨터의 로컬 세션은 `get_usage`가 창 100만·자동 압축 97%(≈97만)로 보여 준다. 클라우드(20만 안팎)보다 훨씬 크다. 다만 이 숫자가 실제 압축 시점과 정확히 맞는지는 확인 전이다(1M이라면서 실제로는 훨씬 낮게 걸리는 경우가 있다는 보고도 있음 — "Why My Claude Code '1M Context' Model Only Had a 168K Window")

## 보류한 이유 (사람 결정, 2026-12-02)

로컬 작업(이 저장소의 Unity 에디터·로컬 AI 그림 세션들)이 많지 않아, `autoCompactWindow`를 손대는 수고가 지금은 득보다 품이 크다. 나중에 로컬 하위 세션이 늘거나 길어지면:

1. `.claude/settings.local.json`에 `"autoCompactWindow": <값>`을 넣고
2. 새 세션을 열어 `mcp__ccd_session_mgmt__get_usage`의 `context.contextWindow`·`autoCompactsAtPercent`가 바뀌는지 확인한 뒤
3. 바뀌는 게 확인되면 이 문서에 적고 적용한다

## 대신 쓰는 것: 인수인계는 비율로

실제 압축 지점 설정은 보류하지만, **"언제 인수인계할지"는 지금도 정해 둔다** — 토큰 숫자가 아니라 비율로. `Docs/LocalCoordinator.md`에 적용:

> `mcp__ccd_session_mgmt__get_usage`의 `context.percentUsed`가 `context.autoCompactsAtPercent`의 **약 80%**에 이르면(예: 자동 압축 97%면 percentUsed 약 78%) 인수인계 문서를 쓰고 새 세션으로 넘긴다.

클라우드의 15만/18.4만 ≈ 81.5%와 같은 비율이라, 창 크기가 다른 세션 종류 사이에서도 같은 여유를 둔다.
