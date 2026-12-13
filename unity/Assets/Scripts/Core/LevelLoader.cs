using System;
using UnityEngine;
using SupermarketRush.Core;

namespace SupermarketRush.Mobile
{
    public static class LevelLoader
    {
        public static LevelCatalog Load()
        {
            TextAsset file=Resources.Load<TextAsset>("PrototypeLevels");
            if(file==null)throw new InvalidOperationException("Missing Resources/PrototypeLevels.json");
            var catalog=JsonUtility.FromJson<LevelCatalog>(file.text);
            if(catalog==null||catalog.schemaVersion!=1||catalog.levels==null||catalog.levels.Length==0)
                throw new InvalidOperationException("Invalid prototype level catalog");
            foreach(var l in catalog.levels)RuleEngine.Validate(l);
            return catalog;
        }
        // Experimental timed-rival pack (Resources/TimeRivalLevels.json). The 15 approved levels are untouched;
        // the pack's progression decides where its levels are inserted.
        public static LevelCatalog WithTimeRivalPack(LevelCatalog baseCatalog)
        {
            TextAsset file=Resources.Load<TextAsset>("TimeRivalLevels");
            if(file==null)throw new InvalidOperationException("Missing Resources/TimeRivalLevels.json");
            var pack=JsonUtility.FromJson<LevelCatalog>(file.text);
            if(pack==null||pack.schemaVersion!=LevelPacks.TimeRivalSchema||pack.levels==null)
                throw new InvalidOperationException("Invalid time rival level pack");
            foreach(var l in pack.levels)RuleEngine.Validate(l);
            return LevelPacks.Compose(baseCatalog,pack);
        }
        // Experimental FLASH SALE pack (Resources/FlashSaleLevels.json), composed on top of the time pack because its
        // progression also places timed levels. Neither the approved catalog nor the time pack is modified.
        public static LevelCatalog WithFlashSalePack(LevelCatalog baseCatalog)
        {
            TextAsset file=Resources.Load<TextAsset>("FlashSaleLevels");
            if(file==null)throw new InvalidOperationException("Missing Resources/FlashSaleLevels.json");
            var pack=JsonUtility.FromJson<LevelCatalog>(file.text);
            if(pack==null||pack.schemaVersion!=LevelPacks.TimeRivalSchema||pack.levels==null)
                throw new InvalidOperationException("Invalid flash sale level pack");
            foreach(var l in pack.levels)RuleEngine.Validate(l);
            return LevelPacks.Compose(WithTimeRivalPack(baseCatalog),pack);
        }
    }
}
