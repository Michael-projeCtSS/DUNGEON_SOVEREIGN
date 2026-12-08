#!/usr/bin/env bash
# U03 FINAL · re-run keep stage + Unity export + QA for already projected bases: bash u03f_finish.sh <base>:<tag> ...
set -uo pipefail
PY=/c/AI/ComfyUI_windows_portable/python_embeded/python.exe
A="Unity/DUNGEON SOVEREIGN/Assets/DungeonSovereign/Art/Characters/U03F"
for bt in "$@"; do
  b=${bt%%:*}; g=${bt##*:}
  $PY tools/local_ai/u03_produce.py $b --tag $g --art "$A" --ref .local/u03/bases/$b/$g/input.png --status "REVISE: ocena właściciela (U03F)" 2>&1 | grep -o "PRODUCE_OK.*\|FAILED.*\|Error.*"
  key=$(python -c "import json,sys;print(json.load(open(sys.argv[1]))['fbx'].split('/')[-1][3:-4])" .local/u03/bases/$b/$g/keep.json)
  QA_ROOT=.local/u03f/qa bash tools/local_ai/u03_qa.sh $b $g | tail -1
  QA_ROOT=.local/u03f/qa bash tools/local_ai/u03_qasheet.sh $b $key $g
done
echo FINISH_DONE
