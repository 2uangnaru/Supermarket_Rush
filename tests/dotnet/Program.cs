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
UnitChecks.Run(catalog,pack,Console.WriteLine);
