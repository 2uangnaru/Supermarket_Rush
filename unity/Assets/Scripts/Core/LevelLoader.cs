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
        // Production progression (Generator V5): Resources/ProductionLevels.json, played by default. Null when the file is
        // absent, so a build without it falls back to the approved prototype catalog.
        public static LevelCatalog Production(out CatalogMeta meta)=>Generated(ProductionCatalog.Resource,out meta);
        // Any generator catalog with the production layout (levels + progression + meta), e.g. the Balanced candidate.
        public static LevelCatalog Generated(string resource,out CatalogMeta meta)
        {
            meta=null;
            TextAsset file=Resources.Load<TextAsset>(resource);
            if(file==null)return null;
            var raw=JsonUtility.FromJson<LevelCatalog>(file.text);
            if(raw==null||raw.schemaVersion!=LevelPacks.TimeRivalSchema)throw new InvalidOperationException("Invalid production level catalog");
            meta=JsonUtility.FromJson<CatalogMeta>(file.text);
            return ProductionCatalog.Order(raw);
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
