// Autofac with Castle DynamicProxy
builder.RegisterType<RealService>()
    .As<IService>()
    .EnableInterfaceInterceptors();
builder.InterceptedBy<LoggingInterceptor>();