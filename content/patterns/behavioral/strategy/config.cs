services.AddScoped<IShippingStrategy, StandardShipping>(); // default
services.AddKeyedScoped<IShippingStrategy, ExpressShipping>("express");