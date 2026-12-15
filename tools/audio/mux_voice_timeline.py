"""CP030 AUD-02: build a 1x gameplay video with the voice lines placed exactly where the game started them.

Input: a recording folder from AgentScripts/U09VoiceRec.cs (tools/unity/u09/U09VoiceRec.cs):
  frames/f_0000.jpg ... (30 fps, Time.captureFramerate) and voice_timeline.json (frame, clip, subtitle).
Each clip is delayed to frame/30 s and mixed; lines without a clip are subtitle-only (listed, not voiced).
Output: H.264 MP4 (yuv420p, CRF 20) + AAC.

    python tools/audio/mux_voice_timeline.py <rec_dir> <out.mp4>
"""
import json
import os
import shutil
import subprocess
import sys


def main(rec, out):
    ffmpeg = shutil.which("ffmpeg")
    if not ffmpeg:
        print("ffmpeg not found on PATH")
        return 2
    frames = os.path.join(rec, "frames")
    n = len([f for f in os.listdir(frames) if f.endswith(".jpg")])
    duration = n / 30.0
    timeline = json.load(open(os.path.join(rec, "voice_timeline.json"), encoding="utf-8"))
    voiced = [e for e in timeline if e.get("clip") and os.path.exists(e["clip"])]
    cmd = [ffmpeg, "-y", "-v", "error", "-framerate", "30", "-i", os.path.join(frames, "f_%04d.jpg")]
    for e in voiced:
        cmd += ["-i", e["clip"]]
    if voiced:
        parts, labels = [], []
        for i, e in enumerate(voiced, start=1):
            ms = int(round(e["t"] * 1000))
            parts.append(f"[{i}:a]aresample=48000,aformat=channel_layouts=stereo,adelay={ms}|{ms}[a{i}]")
            labels.append(f"[a{i}]")
        parts.append(f"{''.join(labels)}amix=inputs={len(voiced)}:normalize=0:dropout_transition=0,apad,atrim=0:{duration:.3f}[aout]")
        cmd += ["-filter_complex", ";".join(parts), "-map", "0:v", "-map", "[aout]", "-c:a", "aac", "-b:a", "160k"]
    else:
        cmd += ["-map", "0:v"]
    cmd += ["-c:v", "libx264", "-preset", "medium", "-crf", "20", "-pix_fmt", "yuv420p", "-movflags", "+faststart", out]
    subprocess.run(cmd, check=True)
    print(f"{out}: {n} frames = {duration:.1f} s at 1x; voiced lines {len(voiced)}/{len(timeline)}")
    for e in timeline:
        print(f"  {e['t']:7.2f}s  {e['id']:<18} {'clip' if e in voiced else 'subtitle only'}  {e['subtitle'][:70]}")
    return 0


if __name__ == "__main__":
    if len(sys.argv) != 3:
        print(__doc__)
        sys.exit(2)
    sys.exit(main(sys.argv[1], sys.argv[2]))
