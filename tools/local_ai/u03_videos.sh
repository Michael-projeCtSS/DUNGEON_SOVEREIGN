#!/usr/bin/env bash
# U03 · clip recordings (all 7 clips, 3/4 view, textured matte) for one base per anatomy family -> reports/U03/videos/
set -uo pipefail
B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
mkdir -p reports/U03/videos
for x in orc_m:OrcMale:t6s2 troll_f:TrollFemale werewolf_m:WerewolfMale minotaur_f:MinotaurFemale dwarf_m:DwarfMale; do
  IFS=: read b K t <<<"$x"; t=${t:-sel}; O="$(pwd)/.local/u03/video/$b"
  "$B" -b ".local/u03/bases/$b/$t/${b}_rig.blend" --python tools/blender/u02_clip_video.py -- "$O" "SK_${K}_LOD0" threequarter 2>&1 | grep -E "^Error|Traceback" | head -2
  ffmpeg -y -loglevel error -framerate 24 -i "$O/f_%04d.png" -c:v libx264 -pix_fmt yuv420p -crf 26 -vf "scale=-2:720" "reports/U03/videos/clips_${b}.mp4" && echo "VIDEO_OK $b $(stat -c %s reports/U03/videos/clips_${b}.mp4)"
done
