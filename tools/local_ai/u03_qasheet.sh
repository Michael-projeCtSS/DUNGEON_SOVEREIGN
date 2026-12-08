#!/usr/bin/env bash
# U03 · one review sheet per base: input, matte front/back, clay front, face, hand, clip frames, arm weights.
# bash tools/local_ai/u03_qasheet.sh <base> <Key> [tag=sel] -> .local/u03/qa/<base>/sheet_<base>.png
set -euo pipefail
b=$1; k=$2; t=${3:-sel}; Q=${QA_ROOT:-.local/u03/qa}/$b; D=$Q/deform
/c/AI/ComfyUI_windows_portable/python_embeded/python.exe tools/local_ai/u03_sheet.py $Q/sheet_$b.png 360 \
  .local/u03/bases/$b/$t/input.png $Q/U03_${b}_front.png $Q/U03_${b}_back.png $Q/U03_${b}_clay_front.png $Q/U03_${b}_face.png $Q/U03_${b}_hand.png \
  $D/deform_${k}_Idle_front.png $D/deform_${k}_Walk_side.png $D/deform_${k}_Attack_front.png $D/deform_${k}_Cast_front.png $D/deform_${k}_Hit_front.png $D/weights_${k}_LeftArm.png | tail -1
