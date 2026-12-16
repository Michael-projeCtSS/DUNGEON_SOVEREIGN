#!/bin/sh
# CP049 Alda RECON v1 rebuild (headless Blender; Character Factory files read only). Outputs to .local/alda and the
# isolated Art/Reconstruction/Alda folder. Paths inside cfg (fbx_out, hair_albedo_out) point at .local/alda.
set -e
ROOT="$(cd "$(dirname "$0")/../.." && pwd -W 2>/dev/null || pwd)"
BL="${BLENDER:-/c/Program Files/Blender Foundation/Blender 5.3/blender.exe}"
R="$ROOT/.local/alda"; H="$ROOT/Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Characters/Heroes/HERO-HEALER"
U="$ROOT/Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Reconstruction/Alda"; CFG="$ROOT/tools/blender/face_cfg/alda.json"
run() { "$BL" -b --factory-startup --python "$ROOT/tools/blender/$1" -- "${@:2}" 2>&1 | grep -E "LANDMARKS|REPORT|FACETEX|^HAIR|Traceback|Error:|assert" -A3 || true; }
mkdir -p "$R/tex" "$U"
run u09_hero_prep.py "$H/SK_HERO_HEALER_Rig.fbx" "$R/r0" ALDA 1.715 1.76
FACECFG="$CFG" run u09_borin_face.py "$R/r0/ALDA_RECON_v0.blend" "$R/r1"
run u09_hero_face_tex.py "$R/r1/ALDA_RECON_v1.blend" "$H/T_HERO_HEALER_BaseColor.png" "$R/tex/face_clean.png" "$CFG"
run u09_hero_hair.py "$R/r1/ALDA_RECON_v1.blend" "$R/r1/ALDA_RECON_v1h.blend" "$R/tex/face_clean.png" "$CFG"
cp "$R/r1/SK_ALDA_RECON_v1.fbx" "$U/"; cp "$R/r1/T_ALDA_EYE_Iris.png" "$U/"; cp "$R/tex/T_HERO_HEALER_BaseColor.png" "$U/T_ALDA_BaseColor.png"
echo "alda v1 build done"
