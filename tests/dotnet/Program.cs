using System;
using System.IO;
using System.Text.Json;
using SupermarketRush.Core;
using SupermarketRush.Checks;

var options=new JsonSerializerOptions{IncludeFields=true};
var file=Path.Combine(AppContext.BaseDirectory,"PrototypeLevels.json");
var catalog=JsonSerializer.Deserialize<LevelCatalog>(File.ReadAllText(file),options)
    ?? throw new InvalidDataException("Missing fixture catalog");
UnitChecks.Run(catalog,Console.WriteLine);
