#!/usr/bin/env bash
# U03 FINAL · clip recordings (7 clips, 3/4 view, textured matte, u02_clip_video conditions) for the F2 bases -> reports/U03F/videos/
set -uo pipefail
B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
mkdir -p reports/U03F/videos
for x in troll_m:TrollMale:F2R2 troll_f:TrollFemale:F2R2 minotaur_m:MinotaurMale:F2R2 minotaur_f:MinotaurFemale:F2R3; do
  IFS=: read b K t <<<"$x"; O="$(pwd)/.local/u03f/video/$b"; rm -rf "$O"
  "$B" -b ".local/u03/bases/$b/$t/${b}_rig.blend" --python tools/blender/u02_clip_video.py -- "$O" "SK_${K}_LOD0" threequarter 2>&1 | grep -E "^Error|Traceback" | head -2
  ffmpeg -y -loglevel error -framerate 24 -i "$O/f_%04d.png" -c:v libx264 -pix_fmt yuv420p -crf 26 -vf "scale=-2:720" "reports/U03F/videos/clips_${b}.mp4" && echo "VIDEO_OK $b $(stat -c %s reports/U03F/videos/clips_${b}.mp4)"
done
