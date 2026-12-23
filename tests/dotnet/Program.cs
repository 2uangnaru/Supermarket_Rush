using System;
using System.IO;
using System.Text.Json;
using SupermarketRush.Core;
using SupermarketRush.Checks;

var options=new JsonSerializerOptions{IncludeFields=true};
var file=Path.Combine(AppContext.BaseDirectory,"PrototypeLevels.json");
var catalog=JsonSerializer.Deserialize<LevelCatalog>(File.ReadAllText(file),options)
    ?? throw new InvalidDataException("Missing fixture catalog");
var packFile=Path.Combine(AppContext.BaseDirectory,"TimeRivalLevels.json");
var pack=File.Exists(packFile)?JsonSerializer.Deserialize<LevelCatalog>(File.ReadAllText(packFile),options):null;
var saleFile=Path.Combine(AppContext.BaseDirectory,"FlashSaleLevels.json");
var salePack=File.Exists(saleFile)?JsonSerializer.Deserialize<LevelCatalog>(File.ReadAllText(saleFile),options):null;
// Generator V5.0 progression (the previous default run, still playable) and its metadata, from the same file.
var productionFile=Path.Combine(AppContext.BaseDirectory,"ProductionV50Levels.json");
// Default run: the 30-level journey (23/12/2026). A missing copy is a failure, never a silent skip.
var journeyText=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"ProductionLevels.json"));
var journey=JsonSerializer.Deserialize<LevelCatalog>(journeyText,options);var journeyMeta=JsonSerializer.Deserialize<CatalogMeta>(journeyText,options);
JourneyChecks.Run(journey,journeyMeta,catalog,Console.WriteLine);
// Item Director: levels 31-50 generated after the default run, products chosen automatically.
var nextText=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"v5_3/Journey31to50.json"));var nextLevels=JsonSerializer.Deserialize<LevelCatalog>(nextText,options);
ItemDirectorChecks.Run(journey,journeyMeta,nextLevels,JsonSerializer.Deserialize<CatalogMeta>(nextText,options),Console.WriteLine);
var production=File.Exists(productionFile)?JsonSerializer.Deserialize<LevelCatalog>(File.ReadAllText(productionFile),options):null;
var productionMeta=File.Exists(productionFile)?JsonSerializer.Deserialize<CatalogMeta>(File.ReadAllText(productionFile),options):null;
UnitChecks.Run(catalog,pack,salePack,production,productionMeta,Console.WriteLine);
// Generator V5.1/V5.2 candidate catalogs (ĐỀ XUẤT, never the default run): mirrors in tests/fixtures/v5_1 and v5_2.
// CI must really check every committed fixture: a missing copy is a failure, never a silent skip.
foreach(var fx in GeneratorV5Checks.GeneratorFixtures)
    if(!File.Exists(Path.Combine(AppContext.BaseDirectory,fx.file)))throw new FileNotFoundException("Generator fixture not copied to the test output: "+fx.file);
GeneratorV5Checks.RunGeneratorFixtures(f=>{var p=Path.Combine(AppContext.BaseDirectory,f);return File.Exists(p)?File.ReadAllText(p):null;},
    t=>JsonSerializer.Deserialize<LevelCatalog>(t,options),t=>JsonSerializer.Deserialize<CatalogMeta>(t,options),Console.WriteLine);
// Difficulty badge contract: Production V5.0 and the Balanced V5.2 candidate (same ids 1-3, different measured classes).
var candidateText=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"v5_2/BalancedV52.json"));
DifficultyBadgeChecks.Run(production,productionMeta,JsonSerializer.Deserialize<LevelCatalog>(candidateText,options),
    JsonSerializer.Deserialize<CatalogMeta>(candidateText,options),Console.WriteLine);
// INITIAL BOARD MUST BE FULL (20/12/2026): every catalog in use starts full, without SOLD OUT or match, and still solves.
var scaleText=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"v5_2/ScaleV52.json"));
var activeCatalogs=new[]{("Prototype",catalog),("Time Rival pack",pack),("FLASH SALE pack",salePack),("Production V5.0",production),("Journey 1-30",journey),("Journey 31-50",nextLevels),
    ("Balanced V5.2",JsonSerializer.Deserialize<LevelCatalog>(candidateText,options)),("Scale V5.2",JsonSerializer.Deserialize<LevelCatalog>(scaleText,options))};
InitialBoardChecks.Run(activeCatalogs,Console.WriteLine);
// FLASH SALE charge analysis and gates (22/12/2026): Production V5.0 (classifier v5.0) and the V5.2 candidates.
ChargeChecks.Run(new[]{("Production V5.0",production,productionMeta,"v5.0"),
    ("Balanced V5.2",JsonSerializer.Deserialize<LevelCatalog>(candidateText,options),JsonSerializer.Deserialize<CatalogMeta>(candidateText,options),"v5.2"),
    ("Scale V5.2",JsonSerializer.Deserialize<LevelCatalog>(scaleText,options),JsonSerializer.Deserialize<CatalogMeta>(scaleText,options),"v5.2")},Console.WriteLine);
RivalCountdownChecks.Run(activeCatalogs,production,catalog,pack,Console.WriteLine);
// Fresh Market items (22/12/2026): registry, renaming invariance, planner determinism, each line follows its schedule.
ItemChecks.Run(new[]{("Production V5.0",ItemChecks.Line((production,productionMeta)),SupermarketRush.Core.Generation.ItemPlanner.ProductionV5),
    ("V5.2 line",ItemChecks.Line((JsonSerializer.Deserialize<LevelCatalog>(candidateText,options),JsonSerializer.Deserialize<CatalogMeta>(candidateText,options)),
        (JsonSerializer.Deserialize<LevelCatalog>(scaleText,options),JsonSerializer.Deserialize<CatalogMeta>(scaleText,options))),SupermarketRush.Core.Generation.ItemPlanner.LineV52)},
    pack,Console.WriteLine);
