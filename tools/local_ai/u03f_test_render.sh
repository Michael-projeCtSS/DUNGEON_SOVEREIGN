#!/usr/bin/env bash
# U03 FINAL · controlled quality test renders (identical audit conditions, matte material) -> .local/u03f/test/render
set -uo pipefail
B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"; O="$(pwd)/.local/u03f/test/render"; X=.local/u03/bases
while read label glb; do
  "$B" -b --factory-startup --python tools/blender/u02_audit_render.py -- "$O" "$label" "$(pwd)/$glb" --matte 2>&1 | grep -E "AUDIT_OK|Error" | cut -c1-60
done <<LIST
orc_A_U01 .local/u01/races/orc/raw.glb
orc_B_direct $X/orc_m/B_direct/raw.glb
orc_B_2k $X/orc_m/B_2k/raw.glb
orc_C_flux030 $X/orc_m/C_flux030/raw.glb
orc_D_U03 $X/orc_m/t6s2/raw.glb
wolf_A_U01 .local/u01/races/werewolf/raw.glb
wolf_B_direct $X/werewolf_m/B_direct/raw.glb
wolf_B_2k $X/werewolf_m/B_2k/raw.glb
wolf_C_flux030 $X/werewolf_m/C_flux030/raw.glb
wolf_D_U03 $X/werewolf_m/sel/raw.glb
troll_D_U03 $X/troll_m/sel/raw.glb
troll_board_p30_1k $X/troll_m/q_p30_1k/raw.glb
troll_board_p60_2k $X/troll_m/q_p60_2k/raw.glb
troll_board_t60_2k $X/troll_m/q_t60_2k/raw.glb
LIST
echo RENDER_DONE
