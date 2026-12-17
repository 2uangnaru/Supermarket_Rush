using SupermarketRush.Core;

namespace SupermarketRush.Presentation
{
    // One difficulty source for the gameplay Level Badge and the Checkout basket (no UnityEngine, so CI tests it).
    // The source is the difficultyClass of the level being played: the Generator V5 measured class written into the
    // catalog mirror, or the Level Type authored in the Level Tool. Catalogs reuse level ids (Level 3 is id 3 in both
    // Production V5.0 and Balanced V5.2 with different measured classes), so the class is never looked up by id first.
    public static class DifficultyContract
    {
        public static bool TryParse(string raw, out LevelDifficultyClass difficulty)
        {
            difficulty = LevelDifficultyClass.Normal;
            if (string.IsNullOrWhiteSpace(raw)) return false;
            switch (raw.Trim().ToLowerInvariant().Replace("-", "_").Replace(" ", "_"))
            {
                case "easy": difficulty = LevelDifficultyClass.Easy; return true;
                case "normal":
                case "medium": difficulty = LevelDifficultyClass.Normal; return true;
                case "hard": difficulty = LevelDifficultyClass.Hard; return true;
                case "super_hard":
                case "superhard":
                case "very_hard":
                case "extreme": difficulty = LevelDifficultyClass.SuperHard; return true;
                default: return false;
            }
        }

        // Official class carried by the level itself (priority 1 of LevelDifficultyResolver).
        public static bool TryOfficial(Level level, out LevelDifficultyClass difficulty)
        {
            difficulty = LevelDifficultyClass.Normal;
            return level != null && TryParse(level.difficultyClass, out difficulty);
        }

        // Checkout basket type for a badge class (Checkout Difficulty Add-on V1: Easy shows the Normal basket).
        public static LevelDifficulty CheckoutType(LevelDifficultyClass difficulty)
        {
            switch (difficulty)
            {
                case LevelDifficultyClass.Hard: return LevelDifficulty.Hard;
                case LevelDifficultyClass.SuperHard: return LevelDifficulty.SuperHard;
                default: return LevelDifficulty.Normal;
            }
        }
    }
}
