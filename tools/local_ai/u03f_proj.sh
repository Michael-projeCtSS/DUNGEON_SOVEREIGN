#!/usr/bin/env bash
# U03 FINAL · projection detail bake for one generated mesh.
# bash tools/local_ai/u03f_proj.sh <base> <src_tag> <ref.png> <dest_tag> [tex]
# .local/u03/bases/<base>/<src_tag>/raw.glb + ref -> .local/u03/bases/<base>/<dest_tag>/raw.glb (+ cam.json, raw.json)
set -euo pipefail
b=$1; src=$2; ref=$3; dst=$4; tex=${5:-2048}
PY=/c/AI/ComfyUI_windows_portable/python_embeded/python.exe
B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
S=.local/u03/bases/$b/$src; T=.local/u03/bases/$b/$dst
mkdir -p $T
cp $ref $T/input.png
[ -f $S/generation.json ] && cp $S/generation.json $T/generation.json
$PY tools/local_ai/u03f_refs.py mask --base $b --src $T/input.png --out $T/mask.png | grep -v Queued
"$B" -b --factory-startup --python tools/blender/u03f_project.py -- $S/raw.glb $T/input.png $T/mask.png $T/raw.glb --dump $T/mesh.npz 2>&1 | grep -E "DUMP_OK|Error"
$PY tools/local_ai/u03f_fit.py $T/mesh.npz $T/mask.png $T/cam.json
"$B" -b --factory-startup --python tools/blender/u03f_project.py -- $S/raw.glb $T/input.png $T/mask.png $T/raw.glb --cam $T/cam.json --tex $tex 2>&1 | grep -E "PROJECT_OK|Error" | cut -c1-200
rm -f $T/mesh.npz
