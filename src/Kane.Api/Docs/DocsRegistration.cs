using System.Reflection;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

namespace Kane.Api.Docs;

public static class DocsRegistration
{
    private const string BearerScheme = "Bearer";
    private const string SessionsPath = "/api/sessions";

    public static IServiceCollection AddKaneDocs(this IServiceCollection services) =>
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = new OpenApiInfo
                {
                    Title = "Kane",
                    Version = "v1",
                    Description = """
                        Leilão em tempo real. Para começar, chame **Iniciar sessão** (`POST /api/sessions`): ela cria um participante
                        anônimo com saldo inicial e devolve o `token`. Use o token em **Authorize** para as demais rotas.

                        O tempo real não aparece aqui: o hub SignalR fica em `/hubs/auctions` (`JoinAuction`, `LeaveAuction`) e emite
                        `BidPlaced`, `Outbid`, `AuctionClosed`, `Watchers`, `QuestionAsked` e `QuestionAnswered`.
                        """,
                };
                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>
                {
                    [BearerScheme] = new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT" },
                };
                return Task.CompletedTask;
            });

            options.AddOperationTransformer((operation, context, _) =>
            {
                var path = context.Description.RelativePath;
                if (path is null || !$"/{path}".Equals(SessionsPath, StringComparison.OrdinalIgnoreCase))
                {
                    operation.Security =
                    [
                        new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(BearerScheme, context.Document)] = [] },
                    ];
                }
                return Task.CompletedTask;
            });
        });

    /// <summary>Em desenvolvimento sempre; em outros ambientes só com <c>Docs:Enabled=true</c>.</summary>
    public static void MapKaneDocs(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment() && !app.Configuration.GetValue<bool>("Docs:Enabled"))
            return;

        app.MapOpenApi().AllowAnonymous();
        app.MapGet("/docs-assets/{arquivo}", (string arquivo) => Asset(arquivo))
            .AllowAnonymous()
            .ExcludeFromDescription();
        app.MapScalarApiReference("/docs", options => options
            .WithTitle("Kane")
            .WithTheme(ScalarTheme.None)
            .EnableDarkMode()
            .DisableDefaultFonts()
            .WithFavicon("/docs-assets/favicon.svg")
            .WithCustomCss(LerTexto("scalar-kane.css"))
            .AddHeadContent($"<script>{LerTexto("scalar-sidebar.js")}</script>")
            .HideDeveloperTools()
            .DisableAgent()
            .DisableMcp()
            .DisableTelemetry()
            .AddPreferredSecuritySchemes(BearerScheme)
            .EnablePersistentAuthentication())
            .AllowAnonymous();
    }

    private static IResult Asset(string arquivo)
    {
        var tipo = Path.GetExtension(arquivo) switch { ".woff2" => "font/woff2", ".svg" => "image/svg+xml", _ => null };
        var stream = tipo is null ? null : AbrirRecurso(arquivo);
        return stream is null ? Results.NotFound() : Results.Stream(stream, tipo);
    }

    private static string LerTexto(string nome)
    {
        using var reader = new StreamReader(AbrirRecurso(nome) ?? throw new InvalidOperationException($"Recurso {nome} não encontrado."));
        return reader.ReadToEnd();
    }

    private static Stream? AbrirRecurso(string nome)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var recurso = assembly.GetManifestResourceNames().SingleOrDefault(n => n.EndsWith("." + nome, StringComparison.Ordinal));
        return recurso is null ? null : assembly.GetManifestResourceStream(recurso);
    }
}
