#!/usr/bin/env bash
# U03 · QA evidence for one base (one Blender instance at a time):
#  1) audit renders of the raw generator mesh under the U02-RECOVERY conditions (matte = Unity material, clay)
#  2) clip deformation frames + weight views of the keep-stage rig
# bash tools/local_ai/u03_qa.sh <base> [tag=sel]   -> .local/u03/qa/<base>/
set -euo pipefail
B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
base=$1; tag=${2:-sel}; O="$(pwd)/${QA_ROOT:-.local/u03/qa}/$base"; W="$(pwd)/.local/u03/bases/$base/$tag"
key=$(python -c "import json,sys;print(json.load(open(sys.argv[1]))['fbx'].split('/')[-1][3:-4])" ".local/u03/bases/$base/$tag/keep.json")
for c in --matte --clay; do
  label="U03_${base}"; [ "$c" = --clay ] && label="${label}_clay"
  "$B" -b --factory-startup --python tools/blender/u02_audit_render.py -- "$O" "$label" "$W/raw.glb" $c 2>&1 | grep -E "AUDIT_OK|Error" | cut -c1-120
done
"$B" -b "$W/${base}_rig.blend" --python tools/blender/u02_deform_sheet.py -- "$O/deform" "$key" 2>&1 | grep -iE "^Error|Traceback" | head -3 || true
echo "QA_OK $base $key"
