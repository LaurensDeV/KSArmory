#!/usr/bin/env bash
#
# Regenerates the generated art, the LAU-7 rail and the EO director: palette textures, then the atlas.
#
#   ./tools/model/build.sh                       # build, render previews, install into the mod
#   ./tools/model/build.sh --previews            # renders only, leave the committed atlas alone
#
# Blender is a Windows binary, so every path it is given is a Windows path, and it cannot write
# into the WSL tree reliably, so it works in a temp folder and the results are copied back.
#
set -euo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
BLENDER="${BLENDER:-/mnt/c/Program Files/Blender Foundation/Blender 5.2/blender.exe}"

WIN_WORK='C:\Windows\Temp\airdefence-model'
WORK="$(wslpath -u "$WIN_WORK")"

PREVIEWS_ONLY=0
while [[ $# -gt 0 ]]; do
    case "$1" in
        --previews) PREVIEWS_ONLY=1 ;;
        *)          echo "unknown option: $1" >&2; exit 2 ;;
    esac
    shift
done

EXPORT_FLAG=()
[[ $PREVIEWS_ONLY -eq 1 ]] && EXPORT_FLAG=(--no-export)

if [[ ! -x "$BLENDER" ]]; then
    echo "error: Blender not found at $BLENDER" >&2
    echo "       set BLENDER to your blender.exe and retry" >&2
    exit 1
fi

echo "generating palette textures..."
"$REPO_ROOT/tools/model/palette.py"

mkdir -p "$WORK"
cp "$REPO_ROOT/src/KSArmory/Textures/KSArmory_Diffuse.png" "$WORK/"
cp "$REPO_ROOT/tools/model/palette.json" "$WORK/"

echo
echo "building mesh (headless Blender)..."
"$BLENDER" --background \
    --python "$(wslpath -w "$REPO_ROOT/tools/model/atlas.py")" \
    -- "$WIN_WORK" "$WIN_WORK\\palette.json" "$WIN_WORK\\KSArmory_Diffuse.png" \
    "${EXPORT_FLAG[@]}" \
    2>&1 | grep -v '^Fra:' | sed '/^$/d'

# The geometry validate-parts.py checks the definitions against.
cp "$WORK/muzzles.json" "$REPO_ROOT/tools/model/"

if [[ $PREVIEWS_ONLY -eq 0 ]]; then
    mkdir -p "$REPO_ROOT/src/KSArmory/Meshes"
    cp "$WORK/KSArmory_MeshAtlas.glb" "$REPO_ROOT/src/KSArmory/Meshes/"
    echo
    echo "installed src/KSArmory/Meshes/KSArmory_MeshAtlas.glb"
    "$REPO_ROOT/tools/meshinfo.py" "$REPO_ROOT/src/KSArmory/Meshes/KSArmory_MeshAtlas.glb"

    # Zero-UV-area triangles and coplanar faces render as speckle in game and not in the previews.
    echo
    "$REPO_ROOT/tools/model/checkmesh.py" "$REPO_ROOT/src/KSArmory/Meshes/KSArmory_MeshAtlas.glb"
fi

echo
echo "previews in $WORK (Windows: $WIN_WORK)"
