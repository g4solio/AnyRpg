#!/bin/sh
# usage: shot.sh <state> <out.png>   renders mockup.html#state at 1440x900 with headless Edge, a fresh profile each time
P="C:/Users/daddi/AppData/Local/Temp/claude/s/352875575728/scratchpad/ide/concepts/editor-first"
PROF="$P/work/prof-$1-$$"
timeout 60 "C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe" --headless=new --disable-gpu --hide-scrollbars --no-first-run \
  --user-data-dir="$PROF" --screenshot="$P/$2" --window-size=1440,900 "file:///$P/mockup.html#$1" >/dev/null 2>&1
echo "$1 -> $2 exit $?"; sleep 1; rm -rf "$PROF" 2>/dev/null
