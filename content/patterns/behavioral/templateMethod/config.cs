// Register concrete importers in DI:
services.AddScoped<CsvProductImporter>();
services.AddScoped<JsonProductImporter>();