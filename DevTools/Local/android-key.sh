#!/usr/bin/env bash
# 안드로이드 앱의 서명 키를 만들고 GitHub 비밀 값에 넣는다 (macOS·Linux·Git Bash). Windows는 android-key.ps1을 쓴다. 하는 일은 같다.
#
#   1. 키가 없으면 홈 폴더의 pray-to-keys에 키(pray-to.keystore)와 무작위 비밀번호(github-secrets.env)를 만든다. 있으면 그대로 쓴다.
#   2. 둘을 GitHub의 비밀 값 ANDROID_KEYSTORE_BASE64와 ANDROID_KEYSTORE_PASSWORD로 올린다(gh가 있고 로그인돼 있어야 한다).
#
# 사용법: DevTools/Local/android-key.sh [--new-key]
#   --new-key는 GitHub에 이미 키가 있는데 그 키를 정말 잃었을 때만. 새 키로 서명한 앱은 전에 깐 앱 위에 깔리지 않는다.
#
# 이 폴더는 저장소 밖이다. 통째로 USB나 비밀번호 관리자에 백업하고, 남에게 주거나 저장소·채팅에 올리지 않는다.
# 자세한 것은 Docs/Updates.md의 "서명 키".
set -euo pipefail

repository="LeArc6910/pray-to"
folder="$HOME/pray-to-keys"
key="$folder/pray-to.keystore"
secrets="$folder/github-secrets.env"
key_alias="pray-to"

new_key=0
case "${1:-}" in
    "") ;;
    --new-key) new_key=1 ;;
    *) echo "모르는 옵션입니다: $1 (사용법은 파일 맨 위)"; exit 1 ;;
esac

find_keytool() {
    local candidate
    for candidate in "${JAVA_HOME:-/nowhere}/bin/keytool" "$(command -v keytool || true)" \
        /Applications/Unity/Hub/Editor/*/PlaybackEngines/AndroidPlayer/OpenJDK/bin/keytool \
        "$HOME"/Unity/Hub/Editor/*/Editor/Data/PlaybackEngines/AndroidPlayer/OpenJDK/bin/keytool \
        "/c/Program Files/Unity/Hub/Editor"/*/Editor/Data/PlaybackEngines/AndroidPlayer/OpenJDK/bin/keytool.exe; do
        # macOS has a keytool that only says there is no Java, so ask it something.
        if [ -x "$candidate" ] && "$candidate" -help > /dev/null 2>&1; then
            echo "$candidate"
            return
        fi
    done
    echo "keytool이 없습니다. Unity Hub > 설치 > 6000.6.3f1 > 모듈 추가에서 \"Android Build Support\"의 OpenJDK를 깔거나 JDK 17을 까세요." >&2
    return 1
}

can_upload=0
if command -v gh > /dev/null && uploaded="$(gh secret list --repo "$repository" 2> /dev/null)"; then can_upload=1; fi

keytool="$(find_keytool)"
if [ -f "$key" ] && [ -f "$secrets" ]; then
    echo "이미 있는 키를 씁니다: $folder"
elif [ -e "$key" ] || [ -e "$secrets" ]; then
    echo "$folder 에 키와 비밀번호 가운데 하나만 있습니다. 백업에서 둘 다 되돌려 놓고 다시 하세요."
    exit 1
else
    if [ "$can_upload" = 1 ] && [ "$new_key" = 0 ] && grep -q "^ANDROID_KEYSTORE_BASE64" <<< "$uploaded"; then
        echo "GitHub에는 이미 키가 있는데 이 컴퓨터에는 없습니다. 새로 만들면 지금까지 깐 앱을 업데이트할 수 없게 됩니다."
        echo "백업한 pray-to-keys 폴더를 $folder 에 되돌려 놓고 다시 하세요. 정말 잃었으면 --new-key를 붙입니다."
        exit 1
    fi
    umask 077
    mkdir -p "$folder"
    password="$(od -An -N24 -tx1 /dev/urandom | tr -d ' \n')"
    PRAY_TO_KEY_PASSWORD="$password" "$keytool" -genkeypair -keystore "$key" -storetype PKCS12 -storepass:env PRAY_TO_KEY_PASSWORD \
        -alias "$key_alias" -keyalg RSA -keysize 4096 -validity 18250 -dname "CN=pray-to"
    printf 'ANDROID_KEYSTORE_BASE64=%s\nANDROID_KEYSTORE_PASSWORD=%s\n' "$(base64 < "$key" | tr -d '\r\n')" "$password" > "$secrets"
    echo "키를 만들었습니다: $folder"
fi

password="$(sed -n 's/^ANDROID_KEYSTORE_PASSWORD=//p' "$secrets" | tr -d '\r')"
if ! listed="$(PRAY_TO_KEY_PASSWORD="$password" "$keytool" -J-Duser.language=en -list -v -keystore "$key" -storepass:env PRAY_TO_KEY_PASSWORD -alias "$key_alias" 2>&1)"; then
    echo "키가 github-secrets.env의 비밀번호로 열리지 않습니다. 백업에서 폴더를 되돌려 놓고 다시 하세요."
    exit 1
fi
echo "키 지문(SHA-256, 비밀이 아니다. 빌드 결과에 나오는 것과 같아야 한다): $(sed -n 's/^.*SHA256: //p' <<< "$listed" | head -n 1 | tr -d ':\r' | tr 'A-F' 'a-f')"

if [ "$can_upload" = 0 ]; then
    echo
    echo "GitHub에는 아직 올리지 못했습니다. 둘 가운데 하나를 하세요."
    echo "  - gh를 깔고(https://cli.github.com) gh auth login 뒤 이 명령을 다시 친다"
    echo "  - https://github.com/$repository/settings/secrets/actions 에서 New repository secret으로 $secrets 의 두 줄을 넣는다(= 앞이 이름, 뒤가 값)"
    exit 1
fi
gh secret set --repo "$repository" --env-file "$secrets"
echo
echo "GitHub 비밀 값에 올렸습니다. 이제 $folder 폴더를 통째로 다른 곳(USB, 비밀번호 관리자)에 백업하세요."
echo "이 키를 잃으면 이미 깐 앱을 업데이트할 수 없습니다. 저장소, 채팅, 공개된 곳에는 올리지 마세요."
