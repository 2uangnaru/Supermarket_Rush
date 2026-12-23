using System;
using System.Linq;

namespace SupermarketRush.Core
{
    // Production catalog metadata (Generator V5, 16/12/2026). Lives next to the levels in Resources/ProductionLevels.json
    // ("meta" array) so the Level class and the rule engine stay unchanged. Display Level is the 1-based position in the
    // progression, Internal ID is Level.id. Used by analytics, the Level Tool and the checks; never by gameplay rules.
    [Serializable] public sealed class LevelMeta
    {
        public int id, display;
        public string target, measured, intent, arc, confidence;
        public float difficulty, quality, tension;
    }
    [Serializable] public sealed class CatalogMeta
    {
        public int schemaVersion;
        public string catalogVersion;
        public LevelMeta[] meta;
        public LevelMeta For(int id)=>meta?.FirstOrDefault(m=>m.id==id);
    }

    // Which generator catalog the default run plays. Production = the 50-level journey (ĐỀ XUẤT 23/12/2026, first 30 levels
    // brief); CandidateBalanced = the Generator V5.2 Balanced candidate; PreviousV50 = the 20-level V5.0 run that was the
    // default before, kept playable so the owner can compare or go back.
    public enum CatalogChoice { Production=0, CandidateBalanced=1, PreviousV50=2 }

    public static class ProductionCatalog
    {
        public const string Resource="ProductionLevels";
        public const string CandidateResource="CandidateBalancedLevels";
        public const string PreviousResource="ProductionV50Levels";
        public static string ResourceFor(CatalogChoice c)=>c==CatalogChoice.CandidateBalanced?CandidateResource:c==CatalogChoice.PreviousV50?PreviousResource:Resource;
        // Save slot suffix: production keeps ".production" (old saves still valid); a candidate catalog gets a slot per
        // catalog version, so progress and a saved attempt never carry over to a regenerated or different catalog.
        public static string SlotSuffix(CatalogChoice c,string catalogVersion)
        {
            if(c==CatalogChoice.Production)return ".production";
            var v=new string((catalogVersion??"unknown").Select(ch=>char.IsLetterOrDigit(ch)||ch=='.'||ch=='-'?ch:'_').ToArray());
            return ".candidate."+v;
        }
        // The production run keeps its own save slot. A player coming from the previous default catalog keeps the number
        // of levels already cleared (levels 1-3 are identical; later positions continue in the new progression). The old
        // keys are left untouched, and an in-progress attempt of the old catalog is never replayed on a different level.
        public static int MigrateCleared(int legacyCleared,int total)=>Math.Max(0,Math.Min(total,legacyCleared));
        public static int MigrateStreak(int legacyStreak,int migratedCleared)=>Math.Max(0,Math.Min(migratedCleared,legacyStreak));
        // Levels ordered by the catalog's progression (ids), each validated by the rule engine.
        public static LevelCatalog Order(LevelCatalog c)
        {
            if(c==null||c.levels==null||c.levels.Length==0)throw new ArgumentException("Empty production catalog");
            var order=c.progression!=null&&c.progression.Length>0?c.progression:c.levels.Select(l=>l.id).ToArray();
            if(order.Distinct().Count()!=order.Length||order.Length!=c.levels.Length)throw new ArgumentException("Production progression must list every level once");
            var levels=order.Select(id=>c.levels.FirstOrDefault(l=>l.id==id)??throw new ArgumentException("Progression references missing level "+id)).ToArray();
            foreach(var l in levels)RuleEngine.Validate(l);
            return new LevelCatalog{schemaVersion=c.schemaVersion,levels=levels,progression=order};
        }
    }
}
