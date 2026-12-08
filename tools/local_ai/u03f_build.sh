#!/usr/bin/env bash
# U03 FINAL · one base end to end with the chosen pipeline (one GPU/Blender job at a time):
# reference (as given) -> Pixal3D 30k -> projection bake 2048 -> keep-stage rig/clips/faces/tones -> Unity U03F -> QA sheet
# bash tools/local_ai/u03f_build.sh <base> <ref.png> [gen_tag=F1]
set -euo pipefail
b=$1; ref=$2; g=${3:-F1}
PY=/c/AI/ComfyUI_windows_portable/python_embeded/python.exe
A="Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Characters/U03F"
(cd tools/local_ai && $PY u03_factory.py mesh --base $b --src $ref --tag ${g}_raw | grep -v Queued)
cp $ref .local/u03/bases/$b/${g}_raw/input.png
bash tools/local_ai/u03f_proj.sh $b ${g}_raw $ref $g
$PY tools/local_ai/u03_produce.py $b --tag $g --art "$A" --ref .local/u03/bases/$b/$g/input.png --status "REVISE: ocena właściciela (U03F)" 2>&1 | grep -o "PRODUCE_OK.*\|FAILED.*\|Error.*" || true
key=$(python -c "import json,sys;print(json.load(open(sys.argv[1]))['fbx'].split('/')[-1][3:-4])" .local/u03/bases/$b/$g/keep.json)
QA_ROOT=.local/u03f/qa bash tools/local_ai/u03_qa.sh $b $g | tail -1
QA_ROOT=.local/u03f/qa bash tools/local_ai/u03_qasheet.sh $b $key $g
echo "BUILD_DONE $b $key"
