#!/bin/sh
# shot.sh <html> <png>: renders a page at 1440x900 with headless Edge, in a fresh profile each time.
# Edge only waits for the screenshot when its output is piped.
P="C:/Users/daddi/AppData/Local/Temp/claude/s/352875575728/scratchpad/ide/concepts/sheet-first/work/profiles/p$$-$(date +%s%N)"
"C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe" --headless=new --disable-gpu --hide-scrollbars \
  --force-device-scale-factor=1 --no-first-run --user-data-dir="$P" --screenshot="$2" --window-size=1440,900 "file:///$1" 2>&1 | cat >/dev/null
