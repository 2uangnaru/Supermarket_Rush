#!/bin/bash
# Builds the coin economy simulator and the Endless scores it reads, with the Mono compiler shipped in the pinned Unity editor.
# The scores (half a minute) are measured again only when the Endless code or bots changed.
# Usage: bash tools/coin-economy/build.sh [unity-editor-data-dir]; then see README.md.
set -e
cd "$(dirname "$0")/../.."
M="${1:-C:/Program Files/Unity/Hub/Editor/6000.0.80f1/Editor/Data}/MonoBleedingEdge"
C=unity/Assets/Scripts/Core
OUT=tools/coin-economy/bin
mkdir -p $OUT
scores() {
  if [ -s $OUT/scores.tsv ] && [ -z "$(find $C/EndlessRush $C/ItemCatalog.cs $C/RuleEngine.cs tools/endless-rush -maxdepth 1 -type f \( -name '*.cs' -o -name '*.sh' \) -newer $OUT/scores.tsv)" ]; then return; fi
  bash tools/endless-rush/build.sh "$@" && "$M/bin/mono.exe" tools/endless-rush/bin/endless-sim.exe scores 3000 > $OUT/scores.tmp && mv $OUT/scores.tmp $OUT/scores.tsv
}
scores "$@" & measured=$!
"$M/bin/mono.exe" "$M/lib/mono/4.5/csc.exe" -nologo -langversion:latest -optimize+ -nowarn:CS0168,CS0219,CS0414,CS0649 \
  -out:$OUT/coin-sim.exe tools/coin-economy/*.cs tools/timed-rival/TimedJson.cs \
  $C/RuleEngine.cs $C/Boosters.cs $C/Coins.cs $C/ItemCatalog.cs $C/RivalClock.cs $C/TimeAnalysis.cs $C/TimedRivalDesigner.cs $C/LevelAnalysis.cs $C/PlaythroughAnalysis.cs $C/RivalSequenceAnalysis.cs $C/SaleAnalysis.cs $C/BotSimulation.cs $C/LevelPacks.cs $C/Generation/*.cs
wait $measured
