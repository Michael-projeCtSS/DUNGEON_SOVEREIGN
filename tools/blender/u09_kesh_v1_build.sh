#!/bin/sh
# CP050 Kesh RECON v1 rebuild (headless Blender; Character Factory files read only) -> .local/kesh and the isolated
# Art/Reconstruction/Kesh folder. Then Unity: U09AldaRecon.Import("KESH") + Build("original","KESH").
set -e
ROOT="$(cd "$(dirname "$0")/../.." && pwd -W 2>/dev/null || pwd)"
BL="${BLENDER:-/c/Program Files/Blender Foundation/Blender 5.3/blender.exe}"
R="$ROOT/.local/kesh"; H="$ROOT/Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Characters/Heroes/HERO-ROGUE"
U="$ROOT/Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Reconstruction/Kesh"; CFG="$ROOT/tools/blender/face_cfg/kesh.json"
run() { "$BL" -b --factory-startup --python "$ROOT/tools/blender/$1" -- "${@:2}" 2>&1 | grep -E "LANDMARKS|REPORT|FACETEX|Traceback|Error:|assert" -A3 || true; }
mkdir -p "$R/tex" "$U"
run u09_hero_prep.py "$H/SK_HERO_ROGUE_Rig.fbx" "$R/r0" KESH 1.745 1.80
FACECFG="$CFG" run u09_borin_face.py "$R/r0/KESH_RECON_v0.blend" "$R/r1"
run u09_hero_face_tex.py "$R/r1/KESH_RECON_v1.blend" "$H/T_HERO_ROGUE_BaseColor.png" "$R/tex/T_HERO_ROGUE_BaseColor.png" "$CFG"
cp "$R/r1/SK_KESH_RECON_v1.fbx" "$R/r1/T_KESH_EYE_Iris.png" "$U/"; cp "$R/tex/T_HERO_ROGUE_BaseColor.png" "$U/T_KESH_BaseColor.png"
echo "kesh v1 build done"
