using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using SupermarketRush.Core;
using UnityEngine;

namespace SupermarketRush.Presentation
{
    /// <summary>
    /// Resolves LevelDifficultyClass from real level metadata (never hardcoded by level number).
    /// Priority 1: Explicit "difficulty" / "difficultyClass" metadata in level JSON catalogs (Generator V4 compatible);
    ///             the Generator V5 production catalog (ProductionLevels.json, measured class) overrides older metadata.
    /// Priority 2: Deterministic classification from verification & mechanic metadata on the Level object
    ///             (winningTerminalStates / states, minMoves, rivalEvents, timed/adaptive/sale complexity).
    /// </summary>
    public static class LevelDifficultyResolver
    {
        private static Dictionary<int, LevelDifficultyClass> explicitById;

        public static LevelDifficultyClass Resolve(Level level)
        {
            if (level == null) return LevelDifficultyClass.Normal;
            EnsureExplicitMetadataLoaded();
            if (explicitById != null && explicitById.TryGetValue(level.id, out var explicitClass))
                return explicitClass;

            return ClassifyFromMetadata(level);
        }

        public static LevelDifficultyClass ClassifyFromMetadata(Level level)
        {
            if (level == null) return LevelDifficultyClass.Normal;

            var rivals = level.rivalEvents ?? Array.Empty<RivalEvent>();
            int rivalCount = rivals.Length;
            bool hasTimed = false;
            bool hasImmediate = false;
            bool hasAdaptive = false;
            bool hasTriggered = false;

            for (int i = 0; i < rivalCount; i++)
            {
                var e = rivals[i];
                if (e == null) continue;
                if (RuleEngine.IsTimed(e)) hasTimed = true;
                if (RuleEngine.IsImmediate(e)) hasImmediate = true;
                if (e.mode == RivalMode.Triggered) hasTriggered = true;
                if (!string.IsNullOrEmpty(e.zoneMode) && e.zoneMode != ZoneMode.Fixed) hasAdaptive = true;
            }

            bool hasSale = RuleEngine.HasSale(level);
            int saleWaves = hasSale ? level.saleWaves.Length : 0;
            bool discardOverflow = hasSale && level.saleOverflow == SaleRule.Discard;

            int states = level.verification != null ? level.verification.states : 0;
            int wins = level.verification != null ? level.verification.winningTerminalStates : 0;
            int minMoves = level.verification != null ? level.verification.minMoves : (level.expectedSolution?.Length ?? 0);
            int validFirst = level.verification != null ? level.verification.validFirstMoves : 0;
            double winShare = states > 0 ? (double)wins / states : -1.0;

            // Easy: no rival & no sale, or gentle single turn-based rival with generous win density
            if (rivalCount == 0 && !hasSale && minMoves <= 3)
                return LevelDifficultyClass.Easy;
            if (rivalCount == 1 && !hasTimed && !hasAdaptive && !hasSale && minMoves <= 3 && (winShare < 0 || winShare >= 0.14))
                return LevelDifficultyClass.Easy;

            // Compute weighted complexity & tightness score purely from level metadata
            double pressure = 0.0;
            pressure += rivalCount * 1.1;
            if (rivalCount >= 2) pressure += 0.9;
            if (hasTimed) pressure += 0.8;
            if (hasImmediate) pressure += 1.0;
            if (hasAdaptive) pressure += 0.7;
            if (hasTriggered) pressure += 0.4;
            if (hasSale) pressure += 0.6 + 0.35 * Math.Max(0, saleWaves - 1);
            if (discardOverflow) pressure += 0.4;
            if (minMoves >= 5) pressure += 0.7;
            else if (minMoves >= 4) pressure += 0.35;
            if (validFirst > 0 && validFirst <= 3) pressure += 0.6;

            if (winShare >= 0)
            {
                if (winShare < 0.025) pressure += 2.2;
                else if (winShare < 0.06) pressure += 1.3;
                else if (winShare < 0.12) pressure += 0.6;
                else if (winShare >= 0.25) pressure -= 0.7;
            }

            if (pressure >= 4.2 || (hasImmediate && rivalCount >= 2) || (winShare >= 0 && winShare < 0.02 && minMoves >= 4))
                return LevelDifficultyClass.SuperHard;
            if (pressure >= 2.3 || (winShare >= 0 && winShare < 0.075 && rivalCount >= 1))
                return LevelDifficultyClass.Hard;
            if (pressure <= 1.2)
                return LevelDifficultyClass.Easy;
            return LevelDifficultyClass.Normal;
        }

        public static string BadgeVisualId(LevelDifficultyClass difficulty)
        {
            switch (difficulty)
            {
                case LevelDifficultyClass.Easy: return VisualIds.LevelBadgeEasy;
                case LevelDifficultyClass.Hard: return VisualIds.LevelBadgeHard;
                case LevelDifficultyClass.SuperHard: return VisualIds.LevelBadgeSuperHard;
                default: return VisualIds.LevelBadgeNormal;
            }
        }

        public static bool TryParse(string raw, out LevelDifficultyClass difficulty)
        {
            difficulty = LevelDifficultyClass.Normal;
            if (string.IsNullOrWhiteSpace(raw)) return false;
            string norm = raw.Trim().ToLowerInvariant().Replace("-", "_").Replace(" ", "_");
            switch (norm)
            {
                case "easy":
                    difficulty = LevelDifficultyClass.Easy;
                    return true;
                case "normal":
                case "medium":
                    difficulty = LevelDifficultyClass.Normal;
                    return true;
                case "hard":
                    difficulty = LevelDifficultyClass.Hard;
                    return true;
                case "super_hard":
                case "superhard":
                case "very_hard":
                case "extreme":
                    difficulty = LevelDifficultyClass.SuperHard;
                    return true;
                default:
                    return false;
            }
        }

        private static void EnsureExplicitMetadataLoaded()
        {
            if (explicitById != null) return;
            explicitById = new Dictionary<int, LevelDifficultyClass>();
            ParseCatalogMetadata("PrototypeLevels");
            ParseCatalogMetadata("TimeRivalLevels");
            ParseCatalogMetadata("FlashSaleLevels");
            // Generator V5 production catalog (default run): official measured class per level ("difficultyClass" in
            // ProductionLevels.json, written by tools/sync-unity-fixtures.mjs from meta.measured). Parsed last so it wins over
            // any older metadata for the same id; the heuristic below is only for levels without an official class.
            ParseCatalogMetadata("ProductionLevels");
        }

        private static void ParseCatalogMetadata(string resourceName)
        {
            var asset = Resources.Load<TextAsset>(resourceName);
            if (asset == null || string.IsNullOrEmpty(asset.text)) return;
            // Lightweight scan for optional Generator V4 metadata: "id": <n> ... "difficulty" / "difficultyClass": "<tier>"
            // without modifying Core Level schema or breaking Unity JsonUtility compatibility.
            string json = asset.text;
            var idMatches = Regex.Matches(json, "\"id\"\\s*:\\s*(\\d+)");
            for (int i = 0; i < idMatches.Count; i++)
            {
                int start = idMatches[i].Index;
                int end = i + 1 < idMatches.Count ? idMatches[i + 1].Index : json.Length;
                string slice = json.Substring(start, end - start);
                var diffMatch = Regex.Match(slice, "\"(?:difficultyClass|difficulty)\"\\s*:\\s*\"([^\"]+)\"");
                if (diffMatch.Success &&
                    int.TryParse(idMatches[i].Groups[1].Value, out int id) &&
                    TryParse(diffMatch.Groups[1].Value, out var tier))
                {
                    explicitById[id] = tier;
                }
            }
        }
    }
}
