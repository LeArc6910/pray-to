#!/usr/bin/env bash
# Shared by build-web.sh and build-native.sh, which run inside GameCI's Unity image (unityci/editor): activates a
# Unity Personal license with the account's email and password, returns it however the build ends, and runs the
# editor. Source it, then call activate_unity and run_unity.
#
# GameCI's own activation (unity-builder) always passes a serial, taking it from a ULF file for Personal licenses.
# Unity 6 Personal licenses have no serial and Hub leaves no ULF, so that fails with "serial invalid". The Licensing
# Client that ships with the editor can activate Personal directly: --activate-ulf without --serial.
#
# Needs UNITY_EMAIL and UNITY_PASSWORD in the environment. UNITY_LICENSING_CLIENT and UNITY_EDITOR override the
# image's paths (for testing outside the image).
client="${UNITY_LICENSING_CLIENT:-${UNITY_PATH:-/opt/unity}/Editor/Data/Resources/Licensing/Client/Unity.Licensing.Client}"
# GameCI's wrapper: adds -batchmode and runs the editor under a virtual display.
editor="${UNITY_EDITOR:-unity-editor}"
client_log="$HOME/.config/unity3d/Unity/Unity.Licensing.Client.log"
: "${UNITY_EMAIL:?UNITY_EMAIL is not set}"
: "${UNITY_PASSWORD:?UNITY_PASSWORD is not set}"

personal_active() {
    "$client" --showEntitlements | grep -q "Product Name: Unity Personal"
}

return_license() {
    echo "Returning the license"
    "$client" --return-ulf || echo "::warning::Could not return the Unity license"
}

activate_unity() {
    # Set before activating, so a license that activated but did not check out is returned too.
    trap return_license EXIT

    # Activation talks to Unity's servers, so retry a few times before giving up.
    local attempt
    for attempt in 1 2 3; do
        echo "Activating a Unity Personal license (attempt $attempt)"
        if "$client" --activate-ulf --include-personal --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" && personal_active; then
            return
        fi
        if [ "$attempt" = 3 ]; then
            echo "::error::Unity Personal license activation failed. Check that UNITY_EMAIL and UNITY_PASSWORD sign in at https://id.unity.com (no social login or two-step verification)."
            if [ -f "$client_log" ]; then tail -n 40 "$client_log"; fi
            exit 1
        fi
        sleep $((attempt * 20))
    done
}

# $1: the build target, $2: the method to run, $3: where the build goes (in the project). Exits when the build fails.
#
# The editor is sometimes killed (exit 137) a second after it starts, before it has done anything; it happened in
# three of the first dozen builds (2026-10-28) and a second start has always worked.
#
# The builds share one account's license, so a build that ends and returns it just as another starts takes the other's
# away: "No valid Unity Editor license found", exit 198 (2026-12-28). The license is activated again and the editor
# started once more. Only these two are retried.
run_unity() {
    local attempt status
    for attempt in 1 2 3; do
        status=0
        "$editor" \
            -quit \
            -projectPath "$PWD" \
            -buildTarget "$1" \
            -executeMethod "$2" \
            -customBuildPath "$PWD/$3" \
            -logFile /dev/stdout || status=$?
        if [ "$attempt" = 3 ]; then break; fi
        case "$status" in
            137)
                echo "::warning::The editor was killed (exit 137) on attempt $attempt; starting it again"
                sleep 10
                ;;
            198)
                echo "::warning::The Unity license was gone (exit 198) on attempt $attempt; activating it again"
                sleep 10
                activate_unity
                ;;
            *) break ;;
        esac
    done
    if [ "$status" -ne 0 ]; then exit "$status"; fi
}
