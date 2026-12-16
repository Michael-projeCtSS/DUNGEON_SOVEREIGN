#!/bin/sh
# Borin RECON v3 · full headless rebuild (CP048). Inputs: .local/borin/recon1/BORIN_RECON_v1.blend (u09_borin_head.py),
# the raw Meshy TANK-C hair GLB (.local/meshy/heroes/tank_c/hair) and the CF TANK-B textures (read only).
# sh tools/blender/u09_borin_v3_build.sh   ->  .local/borin/recon3/SK_BORIN_RECON_v3.fbx (+ Unity copy) and the skin set
set -e
ROOT="$(cd "$(dirname "$0")/../.." && pwd -W 2>/dev/null || pwd)"
BL="${BLENDER:-/c/Program Files/Blender Foundation/Blender 5.3/blender.exe}"
R="$ROOT/.local/borin"; B="$ROOT/Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Characters/Heroes/HERO-TANK-B-MOD"
U="$ROOT/Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Reconstruction/Borin"
run() { "$BL" -b --factory-startup --python "$ROOT/tools/blender/$1" -- "${@:2}" 2>&1 | grep -E "REPORT|SCULPT|SKIN|Traceback|Error:|assert" -A3 || true; }
run u09_borin_sculpt.py "$R/recon1/BORIN_RECON_v1.blend" "$R/recon1/s2.0.blend" 2.0
run u09_borin_face.py "$R/recon1/s2.0.blend" "$R/r3_2.0"
run u09_borin_skin.py "$B/T_HERO_TANK_B_BODY_BaseColor.png" "$R/skin" "$R/r3_2.0/BORIN_RECON_v2.blend"
run u09_borin_v3_post.py "$R/r3_2.0/BORIN_RECON_v2.blend" "$R/recon3" "$B/T_HERO_TANK_B_BODY_BaseColor.png" "$ROOT/.local/meshy/heroes/tank_c/hair/HERO-TANK-C-HAIR_meshy.glb"
cp "$R/recon3/BORIN_RECON_v3.blend" "$R/recon3/BORIN_RECON_v3_nohelm.blend"
run u09_borin_helm_open.py "$R/recon3/BORIN_RECON_v3.blend" "$R/r3_2.0/BORIN_RECON_v2.blend"
mkdir -p "$R/skinprev"; cp "$R/skin/T_BORIN_SKIN_BaseColor.png" "$R/skinprev/T_HERO_TANK_B_BODY_BaseColor.png"
cp "$R/recon3/SK_BORIN_RECON_v3.fbx" "$R/recon3/T_BORIN_HAIR_A_BaseColor.png" "$R/skin/T_BORIN_SKIN_BaseColor.png" "$R/skin/T_BORIN_SKIN_MetallicSmoothness.png" "$U/"
echo "v3 build done"
