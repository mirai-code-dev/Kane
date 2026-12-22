var builder = WebApplication.CreateBuilder(args);
builder.Host.UseDefaultServiceProvider(o => { o.ValidateOnBuild = true; o.ValidateScopes = true; });

var app = builder.Build();
app.MapGet("/health", () => Results.Ok());
app.Run();
