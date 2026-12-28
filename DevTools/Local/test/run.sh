#!/usr/bin/env bash
# Runs setup.sh and setup.ps1, and watch.sh and watch.ps1, against fake-unity in a throwaway clone with its own
# remote, so the scripts can be checked without Unity; figures.sh and figures.ps1 against fake-comfy, without ComfyUI
# or a graphics card; android-key.sh and android-key.ps1 against a fake gh, with a home of their own. CI runs this; run
# it after changing any of them. The PowerShell half needs pwsh, the figures python3 with pillow and numpy, the key a
# JDK's keytool. A part can be run alone: run.sh sh, run.sh ps1, run.sh figures or run.sh key.
set -eo pipefail

here="$(cd "$(dirname "$0")" && pwd)"
root="$(cd "$here/../../.." && pwd)"

# The parts share nothing, so without a name all of them run at once and print in turn.
if [ $# -eq 0 ]; then
    parts=(sh)
    if command -v pwsh > /dev/null; then parts+=(ps1); else echo "pwsh not found; skipped setup.ps1, watch.ps1 and figures.ps1"; fi
    if python3 -c "import PIL, numpy" 2> /dev/null; then parts+=(figures); else echo "python3 has no pillow or numpy; skipped figures.sh and figures.ps1"; fi
    if command -v keytool > /dev/null; then parts+=(key); else echo "keytool not found; skipped android-key.sh and android-key.ps1"; fi
    logs="$(mktemp -d)"
    trap 'rm -rf "$logs"' EXIT
    pids=()
    for part in "${parts[@]}"; do
        bash "$here/run.sh" "$part" > "$logs/$part" 2>&1 &
        pids+=($!)
    done
    failed=0
    for n in "${!parts[@]}"; do
        wait "${pids[$n]}" || failed=1
        cat "$logs/${parts[$n]}"
    done
    if [ "$failed" = 0 ]; then echo "All setup script checks passed"; fi
    exit "$failed"
fi

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
# The scripts never read binary assets, and a CI checkout has no LFS objects to give the clone.
export GIT_LFS_SKIP_SMUDGE=1

git init -q --bare "$work/remote.git"
# CI checks out one commit; the remote has to accept a push of that shallow history.
git -C "$work/remote.git" config receive.shallowUpdate true
git clone -q "$root" "$work/clone"
cd "$work/clone"
git checkout -q -B main
# Test the working copies, so uncommitted edits are covered too.
mkdir -p DevTools/Local
cp "$root/DevTools/Local/setup.sh" "$root/DevTools/Local/setup.ps1" "$root/DevTools/Local/watch.sh" "$root/DevTools/Local/watch.ps1" "$root/DevTools/Local/figures.sh" "$root/DevTools/Local/figures.ps1" "$root/DevTools/Local/android-key.sh" "$root/DevTools/Local/android-key.ps1" DevTools/Local/
mkdir -p DevTools/ArtImport/LocalAi/figures
cp "$root/DevTools/ArtImport/LocalAi/figures.py" DevTools/ArtImport/LocalAi/
cp "$root/DevTools/ArtImport/LocalAi/figures/edits.json" "$root/DevTools/ArtImport/LocalAi/figures/figures.json" DevTools/ArtImport/LocalAi/figures/
# On art/local-figures the figures already drawn are there, as LFS pointers nothing can open. The checks draw their own.
rm -rf DevTools/ArtImport/LocalAi/figures/made
cp "$root/.gitignore" .
cp "$root/LOCAL_TASKS.md" .
git config user.name test
git config user.email test@example.com
# The clone has no LFS objects of its own, so where the LFS hook is installed it would stop every push.
git config lfs.allowincompletepush true
git remote set-url origin "$work/remote.git"
git add -A
git commit -q --allow-empty -m "Test base"
git push -q origin main
git branch -q -u origin/main
base="$(git rev-parse HEAD)"
export UNITY_EXE="$here/fake-unity"
# The fake draws screenshots without a display.
export PRAY_TO_SCREENS=1

failed=0
expect() {
    if ! grep -qF -- "$2" "$1"; then
        echo "  FAIL: expected '$2' in $1"
        failed=1
    fi
}

# Puts the clone and its remote back to the test base before each case, without the logs, the watch's memory or
# the screenshots branch.
reset() {
    git reset -q --hard "$base"
    git clean -qfd
    rm -rf Logs
    git push -q -f origin "$base:main"
    git -C "$work/remote.git" branch -q -D local-screens 2> /dev/null || true
}

# The cloud pushes a commit to main, from a clone of its own.
cloud_push() {
    rm -rf "$work/cloud"
    git clone -q --branch main "$work/remote.git" "$work/cloud"
    (
        cd "$work/cloud"
        git config user.name cloud
        git config user.email cloud@example.com
        echo "$1" >> cloud.txt
        git add cloud.txt
        git commit -q -m "$1"
        git push -q origin HEAD:main
    )
}

# $1: label, $2: expected exit code, then the command
case_run() {
    local label="$1" want="$2"
    shift 2
    echo "== $label"
    local code=0
    "$@" > "$work/out.txt" 2>&1 || code=$?
    if [ "$code" != "$want" ]; then
        echo "  FAIL: exit code $code, expected $want"
        cat "$work/out.txt"
        failed=1
    fi
}

check_runner() {
    local name="$1" commit="$2"
    shift 2
    reset
    case_run "$name: everything passes" 0 "$@" "$commit"
    expect LOCAL_TASKS.md "EditMode 테스트: 140개 중 140개 통과, 0개 실패"
    expect LOCAL_TASKS.md "PlayMode 테스트: 2개 중 2개 통과, 0개 실패"
    expect LOCAL_TASKS.md "패키지: com.unity.netcode.gameobjects 2.13.3"
    git -C "$work/remote.git" log -1 --format=%s main > "$work/subject.txt"
    expect "$work/subject.txt" "Record local Unity setup results"
    git -C "$work/remote.git" show --stat --format= main > "$work/stat.txt"
    expect "$work/stat.txt" "Assets/_Project/Settings/URP-2D.asset"
    expect LOCAL_TASKS.md "화면 캡처: 사진 2장, 장면 7개 중 7개 통과"
    git -C "$work/remote.git" show --stat --format= local-screens > "$work/screens.txt" 2>&1
    expect "$work/screens.txt" "solo.jpg"
    expect "$work/screens.txt" "README.md"

    reset
    FAKE_SCREENS_HANG=1 PRAY_TO_SCREENS_SECONDS=4 case_run "$name: the screenshot run never ends" 1 "$@" "$commit"
    expect LOCAL_TASKS.md "화면 캡처: **4초 안에 끝나지 않아 껐다**"
    expect LOCAL_TASKS.md "NullReferenceException"

    reset
    FAKE_SCREENS_LINGER=1 PRAY_TO_SCREENS_GRACE=2 case_run "$name: the editor stays open after the screenshots" 0 "$@" "$commit"
    expect LOCAL_TASKS.md "화면 캡처: 사진 2장, 장면 7개 중 7개 통과"

    reset
    FAKE_PUSH_RACE=1 case_run "$name: the cloud pushes while the tests run" 0 "$@" "$commit"
    expect "$work/out.txt" "다시 푸시했다"
    git -C "$work/remote.git" log --format=%s -2 main > "$work/log.txt"
    expect "$work/log.txt" "Record local Unity setup results"
    expect "$work/log.txt" "Cloud change meanwhile"

    reset
    FAKE_PLAY_FAIL=1 FAKE_TOUCH_CS=1 case_run "$name: a play mode test fails and Unity changes a script" 1 "$@" "$commit"
    expect LOCAL_TASKS.md "PlayMode 테스트: 2개 중 1개 통과, 1개 실패"
    expect LOCAL_TASKS.md "Game.Client.Tests.SessionTests.HostSessionRuns: The host session never started playing."
    expect LOCAL_TASKS.md "Unity가 바꾼 스크립트 (커밋하지 않음): Assets/_Project/Scripts/Client/Palette.cs"
    git -C "$work/remote.git" show --stat --format= main > "$work/stat.txt"
    if grep -q "Palette.cs" "$work/stat.txt"; then
        echo "  FAIL: the changed script was committed"
        failed=1
    fi

    reset
    FAKE_EDIT_INCONCLUSIVE=1 case_run "$name: a test ends without a result" 0 "$@" "$commit"
    expect LOCAL_TASKS.md "EditMode 테스트: 140개 중 139개 통과, 0개 실패, **결과 없음 1개**"
    expect LOCAL_TASKS.md "결과 없음: Game.Core.Tests.ElementTests.ColdSlowsAMonsterDown: the frost bolt landed"

    reset
    FAKE_LICENSE_FAIL=1 case_run "$name: Unity has no license" 1 "$@"
    expect LOCAL_TASKS.md "프로젝트 설정: **실패** (종료 코드 198)"
    expect LOCAL_TASKS.md "[Licensing::Module] Error: 'com.unity.editor.headless' was not found."
    expect LOCAL_TASKS.md "라이선스 문제로 보인다"

    reset
    FAKE_SETUP_FAIL=1 case_run "$name: the project does not compile" 1 "$@"
    expect LOCAL_TASKS.md "프로젝트 설정: **실패** (종료 코드 1)"
    expect LOCAL_TASKS.md "error CS0246: The type or namespace name 'Foo' could not be found"
}

# $1: label, then the command that checks once
check_watch() {
    local name="$1"
    shift
    reset
    case_run "$name: a new commit is tested and the results pushed" 0 "$@"
    expect "$work/out.txt" "시험을 돌립니다"
    git -C "$work/remote.git" log -1 --format=%s main > "$work/subject.txt"
    expect "$work/subject.txt" "Record local Unity setup results"

    case_run "$name: then nothing is new" 0 "$@"
    expect "$work/out.txt" "새로 시험할 것이 없습니다."

    cloud_push "Cloud work"
    case_run "$name: the cloud's next commit is tested" 0 "$@"
    expect "$work/out.txt" "시험을 돌립니다"
    git -C "$work/remote.git" log --format=%s -3 main > "$work/log.txt"
    expect "$work/log.txt" "Cloud work"

    cloud_push "More cloud work"
    echo "edited by hand" >> LOCAL_TASKS.md
    case_run "$name: someone's uncommitted work is left alone" 0 "$@"
    expect "$work/out.txt" "커밋하지 않은 변경이 있어"
    git checkout -q -- LOCAL_TASKS.md
}

# $1: label, then the script. Two figures of the thirty-six.
check_figures() {
    local name="$1" made=DevTools/ArtImport/LocalAi/figures/made
    shift
    reset
    git -C "$work/remote.git" branch -q -D art/local-figures 2> /dev/null || true
    git update-ref -d refs/remotes/origin/art/local-figures
    git checkout -q -B art/local-figures
    export FIGURES_PYTHON=python3 COMFY_DIR="$here/fake-comfy" GPU_LOCK="$work/gpu-lock.json"

    echo '{"owner": "someone else"}' > "$GPU_LOCK"
    case_run "$name: someone else has the graphics card" 1 "$@" run necro_skull --wait 0
    expect "$work/out.txt" "남의 잠금은 지우지 않는다"
    expect "$GPU_LOCK" "someone else"

    # A lock of this tool's own whose run is gone (no process has this number).
    echo '{"owner": "local-figures", "pid": 99999999}' > "$GPU_LOCK"
    case_run "$name: two figures are drawn and pushed" 0 "$@" run necro_skull samurai_swallow
    expect "$work/out.txt" "지난번에 끊긴 내 잠금 파일을 지우고"
    expect "$work/out.txt" "necro_skull 해골: 후보 8장"
    expect "$made/necro_skull/made.json" "그림 끝에서 잘렸다: 왼쪽"
    expect "$made/necro_skull/made.json" "바탕이 한 색이 아니다"
    if [ -e "$GPU_LOCK" ]; then echo "  FAIL: the lock is still there"; failed=1; fi
    git -C "$work/remote.git" log --format=%s -2 art/local-figures > "$work/log.txt"
    expect "$work/log.txt" "Add figure candidates for necro_skull [skip ci]"
    expect "$work/log.txt" "Add figure candidates for samurai_swallow [skip ci]"
    git -C "$work/remote.git" ls-tree -r --name-only art/local-figures -- DevTools/ArtImport/LocalAi/figures > "$work/tree.txt"
    expect "$work/tree.txt" "$made/necro_skull/necro_skull_1101.png"
    expect "$work/tree.txt" "$made/necro_skull/sheet.jpg"
    if grep -q figures/raw "$work/tree.txt"; then echo "  FAIL: raw pictures were pushed"; failed=1; fi

    case_run "$name: then nothing is left to draw" 0 "$@" run necro_skull samurai_swallow
    expect "$work/out.txt" "그린 그림 0장"

    case_run "$name: one is thrown out by eye" 0 "$@" reject necro_skull 1101 "눈이 셋이다"
    case_run "$name: and another drawn in its place" 0 "$@" run necro_skull samurai_swallow
    expect "$made/necro_skull/made.json" "눈으로 뺌: 눈이 셋이다"
    expect "$work/out.txt" "necro_skull 해골: 후보 8장"
    git -C "$work/remote.git" ls-tree -r --name-only art/local-figures -- "$made" > "$work/tree.txt"
    if grep -q necro_skull_1101 "$work/tree.txt"; then echo "  FAIL: the thrown out picture is still on the branch"; failed=1; fi
    if [ -e "$made/necro_skull/necro_skull_1101.png" ]; then echo "  FAIL: the thrown out picture is still there"; failed=1; fi

    # The cloud asks for another round of one figure, on the branch.
    rm -rf "$work/cloud"
    git clone -q --branch art/local-figures "$work/remote.git" "$work/cloud"
    (
        cd "$work/cloud"
        python3 - DevTools/ArtImport/LocalAi/figures/figures.json <<'PY'
import json, sys
book = json.load(open(sys.argv[1], encoding="utf-8"))
next(f for f in book["figures"] if f["id"] == "samurai_swallow")["round"] = 2
json.dump(book, open(sys.argv[1], "w", encoding="utf-8"), ensure_ascii=False, indent=1)
PY
        git -c user.name=cloud -c user.email=cloud@example.com commit -q -am "Ask for the swallow again"
        git push -q origin HEAD:art/local-figures
    )
    case_run "$name: only the figure asked for again is drawn" 0 "$@" run necro_skull samurai_swallow
    expect "$work/out.txt" "그릴 것 1개"
    git -C "$work/remote.git" ls-tree -r --name-only art/local-figures -- "$made" > "$work/tree.txt"
    expect "$work/tree.txt" "samurai_swallow_2101.png"

    # Another pose, over a picture that was chosen.
    case_run "$name: a pose cannot be drawn without the chosen picture" 1 "$@" edits archer_hawk_dive
    expect "$work/out.txt" "고른 그림이 없다"
    mkdir -p "$made/archer_hawk"
    local skulls=("$made"/necro_skull/necro_skull_*.png)
    cp "${skulls[0]}" "$made/archer_hawk/archer_hawk_1102.png"
    case_run "$name: a pose is drawn over the chosen picture" 0 "$@" edits archer_hawk_dive
    expect "$work/out.txt" "archer_hawk_dive 내리꽂는 매: 후보 6장"
    git -C "$work/remote.git" ls-tree -r --name-only art/local-figures -- "$made" > "$work/tree.txt"
    expect "$work/tree.txt" "archer_hawk_dive_1201.png"
    rm -rf "$made/archer_hawk"
    git checkout -q main
    unset FIGURES_PYTHON COMFY_DIR GPU_LOCK
}

# $1: label, $2: the option for a new key, then the command
check_key() {
    local name="$1" new="$2"
    shift 2
    local home="$work/home" keys="$work/home/pray-to-keys" real_home="$HOME" real_path="$PATH"
    rm -rf "$home" "$work/fake-gh"
    mkdir -p "$home" "$work/fake-gh"
    export FAKE_GH="$work/fake-gh"
    # Keeps what it is told to upload, and lists it.
    cat > "$work/fake-gh/gh" <<'GH'
#!/usr/bin/env bash
if [ -e "$FAKE_GH/logged-out" ]; then echo "gh auth login" >&2; exit 4; fi
case "$1 $2" in
    "secret list") if [ -f "$FAKE_GH/uploaded" ]; then sed 's/=.*/\t2026-12-28/' "$FAKE_GH/uploaded"; fi ;;
    "secret set") echo "$*" > "$FAKE_GH/args"; cp "${*: -1}" "$FAKE_GH/uploaded" ;;
    *) exit 1 ;;
esac
GH
    chmod +x "$work/fake-gh/gh"
    export HOME="$home" PATH="$work/fake-gh:$PATH"

    touch "$work/fake-gh/logged-out"
    case_run "$name: not signed in to GitHub, the key is made and waits" 1 "$@"
    expect "$work/out.txt" "gh auth login"
    rm "$work/fake-gh/logged-out"
    cp "$keys/pray-to.keystore" "$work/first.keystore"
    case_run "$name: run again, the same key goes up" 0 "$@"
    expect "$work/out.txt" "이미 있는 키를 씁니다"
    expect "$work/fake-gh/args" "--repo LeArc6910/pray-to"
    if ! cmp -s "$keys/pray-to.keystore" "$work/first.keystore"; then echo "  FAIL: the key changed"; failed=1; fi
    if ! sed -n 's/^ANDROID_KEYSTORE_BASE64=//p' "$work/fake-gh/uploaded" | base64 --decode | cmp -s - "$work/first.keystore"; then
        echo "  FAIL: what went up is not the key"
        failed=1
    fi
    local password
    password="$(sed -n 's/^ANDROID_KEYSTORE_PASSWORD=//p' "$work/fake-gh/uploaded")"
    if [ "${#password}" != 48 ] || grep -qF "$password" "$work/out.txt"; then echo "  FAIL: the password is missing, or was shown"; failed=1; fi
    if ! grep -qE "[0-9a-f]{64}" "$work/out.txt"; then echo "  FAIL: no fingerprint"; failed=1; fi

    rm "$keys/github-secrets.env"
    case_run "$name: half a key is not used" 1 "$@"
    expect "$work/out.txt" "하나만 있습니다"
    rm -rf "$keys"
    case_run "$name: a key GitHub has is not replaced by a new one" 1 "$@"
    expect "$work/out.txt" "GitHub에는 이미 키가 있는데"
    if [ -e "$keys" ]; then echo "  FAIL: a key was made"; failed=1; fi
    case_run "$name: unless it is lost" 0 "$@" "$new"
    if cmp -s "$keys/pray-to.keystore" "$work/first.keystore"; then echo "  FAIL: no new key"; failed=1; fi
    if grep -qi keystore <<< "$(git status --porcelain --untracked-files=all)"; then echo "  FAIL: a key is in the repository"; failed=1; fi
    export HOME="$real_home" PATH="$real_path"
    unset FAKE_GH
}

case "$1" in
    key)
        check_key android-key.sh --new-key bash DevTools/Local/android-key.sh
        if command -v pwsh > /dev/null; then check_key android-key.ps1 -NewKey pwsh -NoProfile -File DevTools/Local/android-key.ps1; fi
        ;;
    sh)
        check_runner setup.sh --commit bash DevTools/Local/setup.sh --no-pull
        check_watch watch.sh bash DevTools/Local/watch.sh --once
        ;;
    ps1)
        check_runner setup.ps1 -Commit pwsh -NoProfile -File DevTools/Local/setup.ps1 -NoPull
        check_watch watch.ps1 pwsh -NoProfile -File DevTools/Local/watch.ps1 -Once
        ;;
    figures)
        check_figures figures.sh bash DevTools/Local/figures.sh
        if command -v pwsh > /dev/null; then check_figures figures.ps1 pwsh -NoProfile -File DevTools/Local/figures.ps1; fi
        ;;
esac
exit "$failed"
