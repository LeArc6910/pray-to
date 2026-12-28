#!/usr/bin/env bash
# Runs inside GameCI's Unity image for the Web demo workflow: builds the web demo into the folder given as $1. The
# license and the editor are unity.sh's business; so is what it needs in the environment.
set -euo pipefail

output="${1:?usage: build-web.sh <output folder>}"
# shellcheck source=.github/scripts/unity.sh
. "$(dirname "$0")/unity.sh"

activate_unity
run_unity WebGL Game.Client.Editor.WebBuild.RunBatch "$output"

if [ ! -f "$output/index.html" ]; then
    echo "::error::The build finished without $output/index.html"
    exit 1
fi
