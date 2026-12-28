#!/usr/bin/env python3
"""Reads what play.py gathered and says in Korean how the run test went (Docs/Playtest.md, 실행 시험).

    summarize.py <out> [--title 이름]     prints Markdown; exits 1 when the game had an error or did not finish

The game counts its own errors (result.json). The log is read as well, for what came before the test was listening or
took the game down with it.
"""
import argparse
import json
import pathlib
import re
import sys

KINDS = [("title", "시작 화면"), ("ground", "시험장"), ("class", "직업 바꾸기"), ("skill", "스킬"), ("ultimate", "필살기"),
         ("fork", "갈림 ㄱ·ㄴ"), ("art", "무기 기술"), ("window", "창"), ("boss", "보스"), ("attack", "보스 패턴"), ("types", "모든 형식 준비")]
# Errors that are the test computer's and not the game's: (pattern, why). Kept short, each seen in a real run.
OF_THE_COMPUTER = [
    (r"ClassNotFoundException.*com\.google\.android\.play\.core\.assetpacks", "Unity가 Play 스토어의 추가 파일 기능이 있는지 물어본 것(쓰지 않음)"),
]
# "Name.Space.SomeException: ..." at the start of a line, once logcat's own words are off it.
EXCEPTION = re.compile(r"^(?:Uncaught |Rethrow as )?((?:[A-Za-z_][\w`]*\.)*[A-Za-z_]\w*Exception)\b(:.*|)$")
CRASH = re.compile(r"Crash!!!|=== Native Crash Reporting ===|Fatal signal \d+|Obtained \d+ stack frames|>>> com\.prayto\.smoketest <<<|ANR in com\.prayto\.smoketest")
LOGCAT = re.compile(r"^\d\d-\d\d [\d:.]+ [VDIWEF]/([^(]+)\(\s*\d+\): ?")


def read_json(path):
    try:
        return json.loads(path.read_text(encoding="utf-8"))
    except (OSError, ValueError):
        return None


def excused(text):
    return next((why for pattern, why in OF_THE_COMPUTER if re.search(pattern, text)), None)


def read_log(path):
    """The exceptions in the log by their first line, with how many times each came, and the lines of a crash."""
    exceptions, crashes = {}, []
    if not path.exists():
        return exceptions, crashes
    with open(path, encoding="utf-8", errors="replace") as log:
        for line in log:
            line = line.rstrip()
            tag = LOGCAT.match(line)
            if tag:
                line = line[tag.end():]
            if CRASH.search(line):
                crashes.append(line.strip())
            # Of a device's log only Unity's words are the game's.
            if tag and tag.group(1).strip() != "Unity":
                continue
            found = EXCEPTION.match(line)
            if found:
                exceptions[line] = exceptions.get(line, 0) + 1
    return exceptions, crashes


def title(error):
    """The error's first line, or for one thrown again what it was thrown again as: that names the type at fault."""
    again = re.search(r"^Rethrow as (.+)$", error["stack"], re.M)
    return f"{again.group(1).strip()} (안쪽: {error['message']})" if again else error["message"].strip() or "(메시지 없음)"


def short(names, most=12):
    return ", ".join(names[:most]) + (f" 밖 {len(names) - most}개" if len(names) > most else "")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("out", type=pathlib.Path)
    parser.add_argument("--title", default="실행 시험")
    asked = parser.parse_args()
    out = asked.out

    say, wrong = [], []
    play = read_json(out / "play.json") or {}
    result = read_json(out / "test" / "result.json")
    progress = out / "test" / "progress.txt"
    lines = progress.read_text(encoding="utf-8", errors="replace").splitlines() if progress.exists() else []
    exceptions, crashes = read_log(out / "player.log")

    if result is None:
        wrong.append("게임이 결과를 남기지 못했습니다" + ("." if lines else "(시험이 시작되지도 않음).") )
        result = {}
    ending = play.get("ending")
    last = lines[-1].strip() if lines else "없음"
    if not result.get("finished"):
        how = {"still": "멎어서 끝냈습니다", "long": "제한 시간을 넘겨 끝냈습니다", "ended": "도중에 꺼졌습니다"}.get(ending, "끝까지 돌지 못했습니다")
        wrong.append(f"게임이 {how}. 마지막 단계: `{last}`")
    elif ending in ("still", "long"):
        wrong.append("시험은 끝났는데 게임이 꺼지지 않았습니다.")
    if crashes:
        wrong.append(f"크래시 기록이 있습니다: `{crashes[0][:200]}`")

    errors, passed = [], []
    for error in result.get("errors") or []:
        why = excused(error["message"] + "\n" + error["stack"])
        (passed if why else errors).append((error, why))
    known = [error["message"] + "\n" + error["stack"] for error, _ in errors + passed]
    unheard = {text: count for text, count in exceptions.items() if not excused(text) and not any(text in k or k.split("\n", 1)[0] in text for k in known)}
    if errors:
        wrong.append(f"오류 {len(errors)}가지, 모두 {sum(e['count'] for e, _ in errors)}번.")
    if unheard:
        wrong.append(f"게임의 보고에는 없고 로그에만 있는 예외 {len(unheard)}가지.")

    pictures = result.get("pictures") or []
    flat = [p["file"] for p in pictures if p["spread"] < 0.005]
    if result and not pictures:
        wrong.append("화면 사진이 한 장도 없습니다.")
    elif len(flat) * 2 > len(pictures):
        wrong.append(f"사진 {len(pictures)}장 가운데 {len(flat)}장이 한 가지 색입니다. 그려지지 않았을 수 있습니다.")

    say.append(f"## {asked.title}: {'실패' if wrong else '통과'}")
    say.append("")
    if result:
        say.append(f"버전 {result.get('version')}, {result.get('platform')}, 그래픽 {result.get('graphics')} ({result.get('graphicsType')}), "
                   f"{result.get('seconds', 0) / 60:.1f}분, 사진 {len(pictures)}장")
        say.append("")
    if play.get("restarts"):
        say += [f"기기가 설정을 바꾸며 화면을 다시 만들어 게임이 시작하자마자 끝났습니다. {play['restarts']}번 다시 켰습니다(그때의 로그는 `start-*.log`).", ""]
    say += [f"- {line}" for line in wrong]
    if wrong:
        say.append("")

    for error, _ in errors:
        say.append(f"### {title(error)[:300]}")
        say.append("")
        say.append(f"{error['count']}번. 처음 난 곳: {error['firstStep']}. 난 단계: {short(error['steps'])}")
        say += ["", "```", error["stack"][:3000], "```", ""]
    running = sum("멎지 않음" in (s["how"] or "") for s in result.get("steps") or [])
    if running:
        say += [f"단계 {running}개는 끝난 뒤에도 오류가 멎지 않았습니다. 그다음 단계의 오류는 앞에서 이어진 것일 수 있으니 처음 난 곳부터 봅니다.", ""]
    if unheard:
        say += ["### 로그에만 있는 예외", ""] + [f"- {count}번 `{text[:300]}`" for text, count in unheard.items()] + [""]

    steps = result.get("steps") or []
    if steps:
        say += ["| 무엇 | 해 봄 | 오류 | 못 해 봄 |", "| --- | --- | --- | --- |"]
        names = dict(KINDS)
        for kind in list(names) + sorted({s["kind"] for s in steps} - set(names)):
            of = [s for s in steps if s["kind"] == kind]
            if of:
                skipped = sum(s["outcome"] == "skipped" for s in of)
                say.append(f"| {names.get(kind, kind)} | {len(of) - skipped} | {sum(s['outcome'] == 'error' for s in of)} | {skipped} |")
        say.append("")
        by_why = {}
        for s in steps:
            if s["outcome"] == "skipped":
                by_why.setdefault(s["how"], []).append(f"{names.get(s['kind'], s['kind'])} {s['name']}")
        if by_why:
            say += ["못 해 본 것:", ""] + [f"- {why}: {short(which, 40)}" for why, which in by_why.items()] + [""]
        ways = {}
        for s in steps:
            if s["kind"] in ("skill", "ultimate", "fork", "art") and s["outcome"] != "skipped":
                how = s["how"].replace(" (오류가 멎지 않음)", "")
                ways[how] = ways.get(how, 0) + 1
        if ways:
            say += ["쓴 길: " + ", ".join(f"{how or '적지 않음'} {count}" for how, count in ways.items()), ""]
    if passed:
        say += ["시험 컴퓨터 탓이라 세지 않은 것:", ""] + [f"- {e['count']}번 `{e['message'][:200]}`: {why}" for e, why in passed] + [""]

    print("\n".join(say))
    return 1 if wrong else 0


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    sys.exit(main())
