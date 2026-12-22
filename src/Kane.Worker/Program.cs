var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddOptions<HostOptions>();

var host = builder.Build();
host.Run();
