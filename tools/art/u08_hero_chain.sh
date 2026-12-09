#!/bin/bash
# U08D · complete dressed hero (first step of the Armor Factory: whole character, then set, then parts) from a TRELLIS.2 run
# to Unity: Blender scale/pivot between the feet -> review renders -> URP maps -> Art/Characters/Unique/Party/<Role>.
# usage: tools/art/u08_hero_chain.sh <MESH_ID_TAG> <Role> <height_m>
set -e
cd "$(dirname "$0")/../.."
ID=$1; ROLE=$2; H=$3
B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
PY="${DS_TEX_PY:-$HOME/Documents/AI_TOOLS/Chatterbox/.venv/Scripts/python.exe}"
NAME=Hero$ROLE
W=.local/u08/heroes/$NAME
U="Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Characters/Unique/Party/$ROLE"
mkdir -p "$W" "$U"
"$B" -b --factory-startup --python tools/blender/u08_ds_process.py -- .local/u08/mesh/$ID/game.glb "$W" --height $H --legs 1.0 --name SK_$NAME --blend "$W/SK_$NAME.blend" | grep DSPROC
"$B" -b --factory-startup --python tools/blender/u08_review.py -- "$W/SK_$NAME.fbx" reports/U08/review/$NAME >/dev/null 2>&1
python tools/art/u08_sheet.py reports/U08/review/$NAME front side back q34 clay_q34 wire_q34 >/dev/null
"$PY" -I tools/art/u08_tex_urp.py "$W/T_${NAME}_Image_0.png" "$W/T_${NAME}_Image_1.png" "$W/T_${NAME}_Image_2.png" "$U" ${NAME}_v1 --metal_smooth 0.55 --cloth_smooth 0.25 --emit 0 | tail -1
rm -f "$U/T_${NAME}_v1_Emission.png"
cp "$W/SK_$NAME.fbx" "$U/SK_${NAME}_v1.fbx"
echo "CHAIN_OK $NAME"
