# 총괄 관리 세션 인수인계 (2026-12-22)

현황판: https://claude.ai/artifact/9LdoMz1sXVaFYFqzTncgBH (갱신 방법 `Docs/Dashboard.md`). 이전 세션들의 아티팩트·문서 모음은 `Docs/Materials.md`(새 세션에 넘기는 기준)

현재 총괄 세션: `session_01SfAJxkKSJh5Y2wLf4kFsf1`(2026-12-22 17시부터. 옛 총괄 `session_01SfAJxmuDaehJqcKrNeXqmU`, `session_01SfAJxkWJ9vg2xXhTVgdmsv`은 보관). 주간 점검 예약 `trig_01Q1LwNSXPFMSZFzzKH1xPP2`(매주 화 17:00 KST)가 이 세션에 묶여 있다(옛 `trig_014Nf4ie8egs3PSR1wSSuzGA`, `trig_018WEua9Xr4HP5Zgpk8Wgmo3`은 꺼 둠). 현황판 세션 `session_01SfAJxkTT17bLLY1pCLi6gA`(끝남).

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

## 하위 세션 (2026-12-22 17시 기준)

세션은 일 하나에 하나이고 끝난 세션은 문서에 인계를 남기고 보관한다. 새 일은 사람이 "진행해"라고 한 묶음만 새 세션으로 시작한다. 옛 세션의 기록은 `git log -p Docs/Coordinator.md`와 `Docs/Materials.md`.

| 세션 | id | 상태 |
|---|---|---|
| 보스 EB2 용사 카일 | `session_01SfAJxhPdEsKxUgcLWrhsLU` | main에 올림. 카일 구역 웹 점검 → 확인 페이지 갱신을 기다림. 끝나면 보관(18만, 다시 깨우지 않음) |
| 보스 EB3 왕실 거신 | `session_01SfAJxjM4zwSanDCMEjgb3t` | 배포 뒤 톱니 공격 GIF·확인 페이지. 끝나면 보관 |
| 보스 EB6 공허의 포식자 | `session_01SfAJxkGr2iZMhDoyaCe2xJ` | main에 올림(cc11553, Core tests·Web demo 통과). 웹 점검 중 |
| 보스 패턴 GIF(EB1)·'재의 벽' 버그 | `session_01SfAJxiZ2ZAn8WEpMnQbUzY` | 쌍둥이 GIF 13개 완료. 보스 방의 물결 공격(재의 벽)이 게임 화면에 안 그려지는 버그를 고치는 중. 고치면 확인 페이지의 ※ 표시를 지움 |
| 안내 문구·툴팁 | `session_01SfAJxjmdNJiUdRz1QEVEiX` | 안 B 반영(c3cfa32). 남은 것: 배너 아래 문구, `goals.csv` 순서. 사람 답이 오면 새 세션이 이어받음 |
| 용어 점검 | `session_01SfAJxmoiSXjrsXTjzbmHU7` | 사람이 https://claude.ai/artifact/4w1q98AyeUnfhwu4VnZYTU 에서 고르기를 기다림(`Docs/TermReview.md`) |
| 시나리오 | `session_01SfAJxiLPYzKLHPk8e6jbpW` | 사람 결정으로 열어 둠. 진행 중 작업 없음 |

## 지금 하는 일: 엔드게임 보스

사람 요청: 로컬 보스 시안을 바탕으로 보스 전부 구현, 모션·공격 패턴을 만들고 확인 웹페이지로 보여 주기. 동시에 할 수 있는 보스는 동시에. 패턴마다 움직이는 GIF와 설명 한 줄(2026-12-22).

- 순서·충돌 피하기·확인 페이지 갱신법: `Docs/EndgameHandover.md`. 확인 페이지 https://claude.ai/artifact/ENReaqeJStM1PBjFwGucvn (의견은 `checks` 모음)
- 끝: EB1 문지기 쌍둥이(어렵기가 목표보다 쉬움, 3페이즈에 2페이즈 필살기를 가끔 씀, 가로 휴대폰 글자 겹침, 소리 미확인)
- 진행: EB2, EB3, EB6
- 첫 묶음이 끝나면 열 것: EB4 `plague_marshal`, EB5 `old_demon_king`, EB10 `fallen_apostle`(opus high, GIF는 `DevTools/ArtPreview/PatternStage`). EB7은 EB6 뒤. EB8·EB9는 시안이 없어 보류
- 어려움 필살기 상한은 끝남(61127c7, 가득 찬 체력의 95%까지)

## 사람에게 받을 답 (모아 두기)

- 발두인 '심판의 일격'을 어려움에서 한 방 공격(130%)으로 둘지, 상한을 걸지(2026-12-22에 물음)
- 보통의 필살기(98~99%)가 어려움(95%까지)보다 조금 아픔. 보통에도 상한을 걸지(알림, 답 없음)
- 용어 점검 선택, 안내 문구의 남은 것(위 표)
- 붉은 별의 용(`Docs/RedDragon.md` 11절): 이름, 이어 하기, 초신성 끊기, 혼자 싸움
- 왕관의 별자리 빈도 방안(`Docs/FinisherReview3.md`), 필살기 점검표 재검토
- 마을 소품 진행 여부, 아라네 세 단 굴(`Docs/BossArenaGuide.md`)

## 그 밖의 남은 일

vein_eater 난이도 균형, 현황판·`Docs/Materials.md` 갱신, 옛 예약 `trig_014Nf4ie8egs3PSR1wSSuzGA`·`trig_018WEua9Xr4HP5Zgpk8Wgmo3` 삭제(권한이 되면), 이야기 32·53행과 단서 37·39 낡은 문구, 마을·D7 남은 것, W3 무기. 사람의 로컬 확인: 새 `.meta` 커밋, 설정 명령 한 줄, 손맛(소리·경고 표시·휴대폰 끌기·상점 값).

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

한 주 비교(2026-12-22, 주간 점검): 총괄 $46.8(압축 직전 17.9만, 15만을 넘어 새 세션으로 교체). EB2 $41.7(18.2만), EB3 $36.9(13.8만), 안내 문구 조사 $13.1(12.1만), 시나리오 $7.8(18.8만), 용어 점검 $3.7(12.2만). EB6·EB1 GIF 세션은 작업 중이라 비용이 아직 안 나옴.

## 토큰 아끼기 새 규칙 한 줄 요약 (사람 결정, 2026-12-01, 자세한 것은 `Docs/Workflow.md`)

- a. 세션은 일 하나에 하나. 컨텍스트 15만 토큰 넘으면(사용자 결정, 2026-12-01: 자동 압축선 18.4만보다 먼저) 문서로 인수인계하고 새 세션
- b. 큰 세션은 다시 깨우지 않는다(15만 이하만 재사용)
- c. 끝난 세션은 푸시 안 한 작업이 없고 인수인계가 문서에 있으면 바로 `archive_session`. 사람 응답 기다리는 세션은 응답이 오면 새 세션이 이어받고 옛 세션을 닫는다
- d. 큰 파일은 통째로 읽지 않는다(`Docs/INDEX.md`, grep, 줄 범위)
- e. 명령 출력은 파일로 받고 `tail -n 30`이나 grep으로 읽는다
- f. 모델: 설계·기획·버그 원인 opus, 명세 분명한 시트·문서·테스트·점검 정리 sonnet, 그림·소리 fable
- g. 총괄 세션은 주 1회(화 17:00) 점검 때 이 문서를 갱신하고, 15만을 넘으면 새 세션으로 바꾼다. 보고는 새로 바뀐 것만 짧게, "사람이 답할 것" 목록은 이 문서 한곳에만 둔다
