#!/bin/bash
# U08G · monumental prop from a TRELLIS.2 run to Unity: Blender scale/pivot -> review renders -> URP maps -> Art/Environment/Monumental/<Folder>.
# usage: tools/art/u08_prop_chain.sh <MESH_ID_TAG> <Folder> <Name> <height_m> [metal_smooth]
set -e
cd "$(dirname "$0")/../.."
ID=$1; FOLDER=$2; NAME=$3; H=$4; MS=${5:-0.5}
B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
PY="${DS_TEX_PY:-$HOME/Documents/AI_TOOLS/Chatterbox/.venv/Scripts/python.exe}"
W=.local/u08/props/$NAME
U="Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Environment/Monumental/$FOLDER"
mkdir -p "$W" "$U"
"$B" -b --factory-startup --python tools/blender/u08_ds_process.py -- .local/u08/mesh/$ID/game.glb "$W" --height $H --legs 1.0 --name SM_$NAME --blend "$W/SM_$NAME.blend" | grep DSPROC
"$B" -b --factory-startup --python tools/blender/u08_review.py -- "$W/SM_$NAME.fbx" reports/U08/review/$NAME >/dev/null 2>&1
python tools/art/u08_sheet.py reports/U08/review/$NAME front side back q34 clay_q34 wire_q34 >/dev/null
"$PY" -I tools/art/u08_tex_urp.py "$W/T_${NAME}_Image_0.png" "$W/T_${NAME}_Image_1.png" "$W/T_${NAME}_Image_2.png" "$U" ${NAME}_v1 --metal_smooth $MS --cloth_smooth 0.3 --emit 0 | tail -1
rm -f "$U/T_${NAME}_v1_Emission.png"
cp "$W/SM_$NAME.fbx" "$U/SM_${NAME}_v1.fbx"
python tools/blender/fbx_scrub.py "$U/SM_${NAME}_v1.fbx" >/dev/null   # no local paths in Git
echo "CHAIN_OK $NAME"
