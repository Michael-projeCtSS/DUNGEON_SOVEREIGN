#!/usr/bin/env bash
# U03 · re-rig + export every produced base, then clip deformation and face blend-shape renders (one Blender at a time)
set -uo pipefail
B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
for x in orc_m:OrcMale:t6s2 human_m:HumanMale human_f:HumanFemale orc_f:OrcFemale troll_m:TrollMale troll_f:TrollFemale dwarf_m:DwarfMale dwarf_f:DwarfFemale high_elf_m:HighElfMale high_elf_f:HighElfFemale dark_elf_m:DarkElfMale dark_elf_f:DarkElfFemale undead_m:UndeadMale undead_f:UndeadFemale werewolf_m:WerewolfMale goblin_m:GoblinMale goblin_f:GoblinFemale gnome_m:GnomeMale gnome_f:GnomeFemale ogre_m:OgreMale minotaur_m:MinotaurMale; do
  IFS=: read b K t <<<"$x"; t=${t:-sel}
  python tools/local_ai/u03_produce.py $b --tag $t --status "QA w toku" 2>&1 | grep -E "PRODUCE_OK|Traceback|Error" | head -2
  W=.local/u03/bases/$b/$t; Q="$(pwd)/.local/u03/qa/$b"
  "$B" -b "$W/${b}_rig.blend" --python tools/blender/u02_deform_sheet.py -- "$Q/deform" $K 2>&1 | grep -E "^Error|Traceback" | head -2
  "$B" -b "$W/${b}_rig.blend" --python tools/blender/u03_face_render.py -- "$Q/face" $K 2>&1 | grep -E "FACE_OK|Error|Traceback" | head -2
  bash tools/local_ai/u03_qasheet.sh $b $K $t >/dev/null
done
echo RERIG_DONE
