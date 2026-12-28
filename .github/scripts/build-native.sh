#!/usr/bin/env bash
# Runs inside GameCI's Unity image for the Native build and Run test workflows: builds the game for windows or android,
# or the run test's own APK (android-test), as $1 says, at the path given as $2, in the project. The license and the editor are unity.sh's business; so is what it needs in the
# environment.
#
# An APK is signed with the project's key when ANDROID_KEYSTORE_BASE64 and ANDROID_KEYSTORE_PASSWORD are given
# (DevTools/Local/android-key.sh makes and uploads them; Docs/Updates.md). Without them it is signed with a key made
# here and thrown away, the same way otherwise, so such a build never installs over another. The key and its password
# are kept outside the project and nothing that holds the password is left in it: the run fails rather than let the
# workflow keep a cache or a file with it in.
set -euo pipefail

platform="${1:?usage: build-native.sh windows|android|android-test <output>}"
output="${2:?usage: build-native.sh windows|android|android-test <output>}"
# shellcheck source=.github/scripts/unity.sh
. "$(dirname "$0")/unity.sh"

android_tools="${UNITY_ANDROID_TOOLS:-${UNITY_PATH:-/opt/unity}/Editor/Data/PlaybackEngines/AndroidPlayer}"
# As AndroidSigning.cs and android-key.sh name it.
key_alias="pray-to"

prepare_key() {
    local keys
    keys="$(mktemp -d)"
    export ANDROID_KEYSTORE_PATH="$keys/pray-to.keystore"
    if [ -n "${ANDROID_KEYSTORE_BASE64:-}" ] && [ -n "${ANDROID_KEYSTORE_PASSWORD:-}" ]; then
        printf %s "$ANDROID_KEYSTORE_BASE64" | base64 --decode > "$ANDROID_KEYSTORE_PATH" || {
            echo "::error::ANDROID_KEYSTORE_BASE64 is not base64. Upload the key again with DevTools/Local/android-key.sh (or .ps1)."
            exit 1
        }
    elif [ -n "${ANDROID_KEYSTORE_BASE64:-}${ANDROID_KEYSTORE_PASSWORD:-}" ]; then
        echo "::error::Only one of ANDROID_KEYSTORE_BASE64 and ANDROID_KEYSTORE_PASSWORD is set. Both are needed (Docs/Updates.md)."
        exit 1
    else
        ANDROID_KEYSTORE_PASSWORD="$(od -An -N16 -tx1 /dev/urandom | tr -d ' \n')"
        export ANDROID_KEYSTORE_PASSWORD
        "$(find "$android_tools" -name keytool -type f | head -n 1)" -genkeypair -keystore "$ANDROID_KEYSTORE_PATH" -storetype PKCS12 \
            -storepass:env ANDROID_KEYSTORE_PASSWORD -alias "$key_alias" -keyalg RSA -keysize 2048 -validity 30 -dname "CN=pray-to test"
    fi
    # The build needs only the file and the password.
    unset ANDROID_KEYSTORE_BASE64
    # A wrong password shows here, not twenty minutes into the build.
    "$(find "$android_tools" -name keytool -type f | head -n 1)" -list -keystore "$ANDROID_KEYSTORE_PATH" -storepass:env ANDROID_KEYSTORE_PASSWORD \
        -alias "$key_alias" > /dev/null || {
        echo "::error::The Android key does not open with ANDROID_KEYSTORE_PASSWORD, or has no key named $key_alias."
        exit 1
    }
}

# Unity writes the password into the Gradle project it makes (Library/Bee). Only what a later build reuses is kept.
forget_key() {
    rm -rf Library/Bee "$(dirname "$ANDROID_KEYSTORE_PATH")"
    local found=0 folder
    for folder in Library Temp Logs ProjectSettings UserSettings "$(dirname "$output")"; do
        if [ -e "$folder" ]; then
            # The pattern goes in by file, so it is on no command line; only the names of files come out.
            grep -rlF -f <(printf '%s\n' "$ANDROID_KEYSTORE_PASSWORD") "$folder" && found=1
        fi
    done
    if [ "$found" = 1 ]; then
        echo "::error::The signing key's password is still in the files above, so nothing of this build is kept."
        rm -rf Library "$(dirname "$output")"
        exit 1
    fi
    echo "The signing key's password is in no file left behind."
}

activate_unity
case "$platform" in
    windows)
        run_unity Win64 Game.Client.Editor.NativeBuild.RunBatchWindows "$output"
        ;;
    android)
        prepare_key
        run_unity Android Game.Client.Editor.NativeBuild.RunBatchAndroid "$output"
        ;;
    android-test)
        # Given no key, so signed with one thrown away: it is only for the emulator.
        prepare_key
        run_unity Android Game.Client.Editor.NativeBuild.RunBatchAndroidTest "$output"
        ;;
    *)
        echo "::error::Unknown platform $platform"
        exit 1
        ;;
esac

if [ ! -f "$output" ]; then
    echo "::error::The build finished without $output"
    exit 1
fi

if [ "$platform" != windows ]; then
    # Which key signed it, as anyone can read off the APK: two APKs with the same digest install over each other.
    # The JDK is not on the image's path, and apksigner is a script that wants java.
    java="$(find "$android_tools" -path '*/bin/java' -type f | head -n 1)"
    signer="$(find "$android_tools" "${ANDROID_HOME:-$android_tools}" -name apksigner.jar | sort | tail -n 1)"
    "$java" -jar "$signer" verify --print-certs "$output" | sed -n 's/.*certificate SHA-256 digest: //p' | head -n 1 > "$output.cert"
    if [ ! -s "$output.cert" ]; then
        echo "::error::Could not read which key signed the APK"
        exit 1
    fi
    echo "Signed with the key $(cat "$output.cert")"
    forget_key
fi
