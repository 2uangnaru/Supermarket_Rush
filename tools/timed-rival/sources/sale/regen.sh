#!/bin/bash
# Regenerates the FLASH SALE / Adaptive Zone pack sources (deterministic: same binary + arguments = same files).
# Usage: bash tools/timed-rival/sources/sale/regen.sh [mono.exe]; then salepack (see tools/timed-rival/README.md).
set -e
cd "$(dirname "$0")/../../../.."
M="${1:-C:/Program Files/Unity/Hub/Editor/6000.0.80f1/Editor/Data/MonoBleedingEdge/bin/mono.exe}"
X() { "$M" tools/timed-rival/bin/timed-rival.exe "$@"; }
O=tools/timed-rival/sources/sale
X sale IntroSale gen:Relax:6 1 600 3 $O/intro.json 950
X sale ComboSale gen:Cascade:6 1 800 2 $O/combo.json 960
X sale SalePreparation gen:Relax:6 1 1500 2 $O/preparation.json 970
X sale CompetitiveSale gen:Relax:6 1 1500 2 $O/competitive.json 970
X sale CompetitiveSale gen:Direct:6 1 1500 2 $O/mixed.json 970
X sale SaleComeback gen:Sacrifice:6 1 1000 2 $O/comeback.json 970
X sale SaleComeback levels/time_rival_levels.json:105,102 5 2500 2 $O/comeback-hybrid.json 985
X sale LastChanceSale gen:Relax:6 1 1500 2 $O/last-chance.json 970
X zone levels/time_rival_levels.json 110 2 $O/second-wave-replenish.json
