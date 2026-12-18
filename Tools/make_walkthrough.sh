#!/usr/bin/env bash
# Assembles Playtest/frames/f_*.jpg (6 fps capture) into an MP4 — run on the Mac side (Linux VM) or anywhere with ffmpeg.
# usage: make_walkthrough.sh <frames_dir> <out.mp4> [fps=6]
set -e
FR="$1"; OUT="$2"; FPS="${3:-6}"
ffmpeg -y -loglevel error -framerate "$FPS" -pattern_type glob -i "$FR/f_*.jpg" \
  -vf "scale=960:540:flags=lanczos,format=yuv420p" -c:v libx264 -preset medium -crf 23 -movflags +faststart "$OUT"
ls -la "$OUT"
