#!/bin/bash
# Builds the Endless Rush simulator with the Mono compiler shipped in the pinned Unity editor.
# Usage: bash tools/endless-rush/build.sh [unity-editor-data-dir]; then run bin/endless-sim.exe with that Mono (see README.md).
set -e
cd "$(dirname "$0")/../.."
M="${1:-C:/Program Files/Unity/Hub/Editor/6000.0.80f1/Editor/Data}/MonoBleedingEdge"
C=unity/Assets/Scripts/Core
mkdir -p tools/endless-rush/bin
"$M/bin/mono.exe" "$M/lib/mono/4.5/csc.exe" -nologo -langversion:9 -optimize+ \
  -out:tools/endless-rush/bin/endless-sim.exe tools/endless-rush/EndlessSim.cs \
  $C/RuleEngine.cs $C/RivalClock.cs $C/EndlessRush/EndlessRushContract.cs $C/EndlessRush/EndlessRushRules.cs $C/EndlessRush/EndlessRushSession.cs
