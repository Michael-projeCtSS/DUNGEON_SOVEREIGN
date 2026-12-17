#!/bin/sh
# CP053 Sylwen RECON v1 rebuild (headless Blender; Character Factory files read only) -> .local/sylwen and the isolated
# Art/Reconstruction/Sylwen folder. Then Unity: U09AldaRecon.Import("SYLWEN") + Build("original","SYLWEN").
set -e
ROOT="$(cd "$(dirname "$0")/../.." && pwd -W 2>/dev/null || pwd)"
BL="${BLENDER:-/c/Program Files/Blender Foundation/Blender 5.3/blender.exe}"
R="$ROOT/.local/sylwen"; H="$ROOT/Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Characters/Heroes/HERO-HUNTER"
U="$ROOT/Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Reconstruction/Sylwen"; CFG="$ROOT/tools/blender/face_cfg/sylwen.json"
run() { "$BL" -b --factory-startup --python "$ROOT/tools/blender/$1" -- "${@:2}" 2>&1 | grep -E "LANDMARKS|REPORT|FACETEX|Traceback|Error:|assert" -A3 || true; }
mkdir -p "$R/tex" "$U"
run u09_hero_prep.py "$H/SK_HERO_HUNTER_Rig.fbx" "$R/r0" SYLWEN 1.738 1.755
FACECFG="$CFG" run u09_borin_face.py "$R/r0/SYLWEN_RECON_v0.blend" "$R/r1"
run u09_hero_face_tex.py "$R/r1/SYLWEN_RECON_v1.blend" "$H/T_HERO_HUNTER_BaseColor.png" "$R/tex/T_HERO_HUNTER_BaseColor.png" "$CFG"
cp "$R/r1/SK_SYLWEN_RECON_v1.fbx" "$R/r1/T_SYLWEN_EYE_Iris.png" "$U/"; cp "$R/tex/T_HERO_HUNTER_BaseColor.png" "$U/T_SYLWEN_BaseColor.png"
echo "sylwen v1 build done"
