services.AddScoped<IFoo, FooImpl>();
services.Decorate<IFoo, LoggedFoo>();
services.Decorate<IFoo, CachedFoo>();