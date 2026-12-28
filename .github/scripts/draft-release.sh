#!/usr/bin/env bash
# Puts a version tag's builds on the Releases page as a draft, for the Native build workflow: $1 is the tag, $2 the
# folder with a folder for each build (pray-to-<version>-windows, pray-to-<version>-android or -android-test). Only
# those who can write to the repository see a draft; a person looks it over and publishes it. Run again for the same
# tag, it replaces the files of the draft, and refuses once the release is published. SIGNED is true when the APK was
# signed with the project's key. Needs gh, with GH_TOKEN and GH_REPO.
set -euo pipefail

tag="${1:?usage: draft-release.sh <tag> <folder>}"
cd "${2:?usage: draft-release.sh <tag> <folder>}"

files=()
for folder in pray-to-*-windows; do
    zip -qr "$folder.zip" "$folder"
    files+=("$folder.zip")
done
for apk in pray-to-*-android*/*.apk; do files+=("$apk"); done
for file in "${files[@]}"; do
    if [ ! -f "$file" ]; then
        echo "::error::No $file to release"
        exit 1
    fi
done

{
    echo "## 받아서 하기"
    echo
    echo "- **Windows**: \`-windows.zip\`을 받아 압축을 풀고 \`pray-to.exe\`를 실행합니다. 전에 받은 폴더는 지우고 새 폴더로 바꿔도 저장은 그대로입니다."
    echo "- **안드로이드**: \`.apk\`를 휴대폰에서 열어 설치합니다(출처를 알 수 없는 앱 허용)."
    if [ "${SIGNED:-false}" != true ]; then
        echo
        echo "> **안드로이드는 시험용: 덮어 설치 불가.** 다음 버전을 깔려면 이 앱을 지워야 하고, 그러면 휴대폰의 저장이 사라집니다. 지우기 전에 시작 화면 [저장 데이터]에서 내보내 두세요."
    fi
    echo
    echo "버전의 앞 두 숫자가 같은 게임끼리 함께할 수 있습니다."
    echo
    echo "## 바뀐 것"
    echo
    echo "(공개하기 전에 적기)"
} > notes.md

if draft="$(gh release view "$tag" --json isDraft --jq .isDraft 2> /dev/null)"; then
    if [ "$draft" != true ]; then
        echo "::error::$tag is already published. Raise VERSION and tag a new version instead of changing what people have."
        exit 1
    fi
    gh release upload "$tag" "${files[@]}" --clobber
else
    gh release create "$tag" "${files[@]}" --draft --verify-tag --title "pray-to ${tag#v}" --notes-file notes.md
fi
echo "Draft of $tag: ${files[*]}"
