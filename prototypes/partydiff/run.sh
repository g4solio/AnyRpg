#!/usr/bin/env bash
# The whole prototype in one command, from Git Bash: ./run.sh
# Builds the engine, makes the 8 cases, compares them, checks every number against the console,
# checks the code for D&D words, and renders each page to a PNG with headless Edge.
set -euo pipefail
cd "$(dirname "$0")"

echo "== build the engine (MyRpg.slnx), whose DLLs partydiff reads"
dotnet build ../../MyRpg.slnx -nologo -v q

echo "== make the cases"
bash make-cases.sh

echo "== build partydiff"
dotnet build partydiff -c Release -nologo -v q

echo "== compare: out/NN-name.txt and .html"
dotnet partydiff/bin/Release/net10.0/partydiff.dll cases out

echo "== verify every sheet against the console (myrpg)"
dotnet partydiff/bin/Release/net10.0/partydiff.dll --verify cases ../../src/MyRpg.Cli/bin/Debug/net10.0/myrpg.exe out

echo "== no D&D word in the code"
bash check-words.sh

echo "== render out/*.png at 1440x900"
pwsh -NoProfile -File render.ps1 out
