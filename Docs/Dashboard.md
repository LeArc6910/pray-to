# 현황판 (2026-12-01)

URL: https://claude.ai/artifact/9LdoMz1sXVaFYFqzTncgBH (비공개, 주인만 열림. 다른 사람은 공유 메뉴로 열어 준다)

세션별 카드(상태, 컨텍스트·비용 막대, 진행 요약, 끝난 일, 답이 필요한 것), 문서 보기, 답 적기, "새 세션에서 이어하기" 요청을 한 페이지에 모았다. 데이터는 페이지의 db에 있고 총괄이 `ArtifactData`(url은 위 URL)로 갱신한다. 페이지 소스는 `DevTools/Dashboard/dashboard.html`, 고치면 Artifact 도구로 위 URL에 다시 올린다(`capabilities`는 생략하면 그대로 유지).

## 컬렉션

| 경로 | 누가 씀 | 내용 |
|---|---|---|
| `sessions/<session id>` | 총괄 | `name`, `status`("진행"·"답 필요"·"완료"), `ctxUsed`·`ctxMax`(get_session의 `external_metadata.context_usage`), `cost`(`usage.cost_usd`), `summary`, `done[]`, `needs[]`(답이 필요한 것, 한 줄씩), `artifacts[]`(`{title,url}`, `external_metadata.artifacts`), `order`(같은 상태 안 순서), `updated`(ISO 시각) |
| `meta/info` | 총괄 | `updatedAt`(마지막 갱신), `note`, `coordinator`(바로 보내기를 받을 총괄 session id) |
| `docIndex/list` | 총괄 | `items[]`: 문서 목록(`id`, `title`, `path`, `status`, `purpose`, `sizeKB`, `group`, `url`, `kind`("doc"·"artifact"), `pack`) |
| `docBodies/p0…` | 총괄 | `bodies{id: 본문 markdown}`, 한 문서 180KB 안쪽으로 묶음. 100KB 넘는 문서는 본문 없이 GitHub 링크만 |
| `answers/<자동 id>` | 보는 사람 | `sessionId`, `sessionName`, `item`(질문 줄 그대로), `text`, `by`, `at`, `read`(총괄이 읽으면 true) |
| `requests/<자동 id>` | 보는 사람 | `type`("continue"), `sessionId`, `sessionName`, `note`, `status`("new"→"done"), `by`, `at`, 처리 뒤 `newSessionId` |

권한: `answers`·`requests`는 기여자(interact) 이상이 쓰고, 나머지는 편집자(admin) 이상만 쓴다. 모두 보기(view) 권한으로 읽힌다.

## 총괄이 할 일

1. 점검 때 `get_session`으로 세션마다 숫자를 읽어 `sessions/<id>`를 `update`(if_version 필요)하고 `meta/info.updatedAt`을 바꾼다. 끝난 세션은 `status: "완료"`, 새 세션은 `set`으로 만든다.
2. `answers`를 `query`(`where read == false`)로 읽어 해당 세션에 `send_message`로 전하고 `read: true`로 바꾼다. 답이 다 오면 그 세션의 `needs`에서 줄을 뺀다.
3. `requests`를 `query`(`where status == "new"`)로 읽어 새 세션을 열고(`Docs/Workflow.md` 절차) `status: "done"`, `newSessionId`를 적는다.
4. 문서가 바뀌면 `python3 DevTools/Dashboard/make_docs.py /tmp/dash [세션 페이지 목록.json]`으로 파일을 만들고 `docIndex/list`와 `docBodies/p*`를 `batch`(file_path, 한 번에 1MiB 안쪽이라 5개씩)로 `set`한다. 묶음 수가 줄면 남는 `p*`는 지운다.

## 바로 보내기

페이지는 보는 사람의 "Claude Code Remote" 커넥터로 `send_message`를 직접 부를 수 있다(mcp 능력). 답·요청을 저장할 때 "총괄 세션에 바로 보내기"를 체크하면 `meta/info.coordinator` 세션에 바로 간다. 처음 한 번 허락 창이 뜨고, 거절·커넥터 없음·실패면 db 기록만 남는다(총괄은 2·3번으로 처리). 실제 호출은 아직 사람 화면에서 시험하지 않았다.


## 보관 요청 처리(2026-12-01)

현황판 "완료 처리 + 세션 보관"은 상태를 완료로 저장한 뒤 커넥터로 보관을 시도한다. 커넥터를 못 불러오면(사람 화면에 "이 커넥터를 불러올 수 없습니다") `requests`에 `type:"archive"`, `status:"new"` 문서가 남는다. 총괄은 확인 때 이 요청을 찾아 `archive_session`을 부르고 `status`를 `done`으로 바꾼다.
