#!/bin/bash
# Builds the timed-rival authoring CLI with the Mono compiler shipped in the pinned Unity editor.
# Usage: bash tools/timed-rival/build.sh [unity-editor-data-dir]; then run with that Mono (see README.md).
set -e
cd "$(dirname "$0")/../.."
M="${1:-C:/Program Files/Unity/Hub/Editor/6000.0.80f1/Editor/Data}/MonoBleedingEdge"
C=unity/Assets/Scripts/Core
mkdir -p tools/timed-rival/bin
"$M/bin/mono.exe" "$M/lib/mono/4.5/csc.exe" -nologo -langversion:latest -optimize+ -nowarn:CS0168,CS0219,CS0414,CS0649 \
  -out:tools/timed-rival/bin/timed-rival.exe tools/timed-rival/*.cs \
  $C/RuleEngine.cs $C/ItemCatalog.cs $C/RivalClock.cs $C/TimeAnalysis.cs $C/TimedRivalDesigner.cs $C/LevelAnalysis.cs $C/PlaythroughAnalysis.cs $C/RivalSequenceAnalysis.cs $C/SaleAnalysis.cs $C/BotSimulation.cs $C/LevelPacks.cs $C/Generation/*.cs
