#!/usr/bin/env bash
# 직업 이펙트의 큰 형상 후보를 로컬 그림 모델로 뽑는다 (Git Bash, macOS, Linux). Windows PowerShell은 figures.ps1을 쓴다. 하는 일은 같다.
#
#   ComfyUI의 파이썬을 찾아 DevTools/ArtImport/LocalAi/figures.py를 부르기만 한다. 규칙은 Docs/FigureArt.md.
#
# 사용법: DevTools/Local/figures.sh [run [id ...] | edits [id ...] | reject <id> <번호> "<이유>" | status]
#   edits는 이미 고른 그림을 고쳐 다른 자세를 그린다(Docs/FigureArt.md 6절).
#   아무것도 안 적으면 run(전부). 끊기면 같은 명령을 다시 친다. 이미 만든 것은 건너뛴다.
# 파이썬이 다른 곳에 있으면 FIGURES_PYTHON으로 알려 준다(pillow와 numpy가 있어야 한다).
set -eo pipefail

root="$(cd "$(dirname "$0")/../.." && pwd)"
python="${FIGURES_PYTHON:-F:/Comfy-Desktop/ComfyUI-Installs/AI용/ComfyUI/.venv/Scripts/python.exe}"
if ! command -v "$python" > /dev/null; then
    echo "파이썬이 없습니다: $python (FIGURES_PYTHON으로 알려 주세요)" >&2
    exit 1
fi
if [ $# -eq 0 ]; then set -- run; fi
export PYTHONIOENCODING=utf-8
exec "$python" "$root/DevTools/ArtImport/LocalAi/figures.py" "$@"
