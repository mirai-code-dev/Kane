using System.Reflection;
using Kane.Api.Controllers;
using Kane.Common.Constantes;
using Kane.Common.Pagination;
using Kane.Database.Entities;
using Kane.Database;
using Kane.Infrastructure;
using Kane.Service;
using Kane.Service.Mediator.Authorization;
using Kane.Service.Mediator.Idempotency;
using Mediator;
using Microsoft.AspNetCore.Authorization;
using NetArchTest.Rules;

namespace Kane.Architecture.Tests;

/// <summary>
/// As regras que o README promete, travadas em build. Quebrar uma delas é decisão de arquitetura: o teste falha
/// e a conversa acontece antes do merge, não depois.
/// </summary>
public sealed class ArchitectureTests
{
    private static readonly Assembly Common = typeof(Roles).Assembly;
    private static readonly Assembly Database = typeof(KaneDbContext).Assembly;
    private static readonly Assembly Service = typeof(ServiceRegistration).Assembly;
    private static readonly Assembly Infrastructure = typeof(SystemAuthenticationContext).Assembly;
    private static readonly Assembly Api = typeof(AuctionsController).Assembly;

    private const string Features = "Kane.Service.Features";

    // ----- camadas: a seta só desce (Common -> Database -> Service -> Infrastructure -> Api | Worker) -----

    [Theory]
    [InlineData("Kane.Common", new string[0])]
    [InlineData("Kane.Database", new[] { "Kane.Common" })]
    [InlineData("Kane.Service", new[] { "Kane.Common", "Kane.Database" })]
    [InlineData("Kane.Infrastructure", new[] { "Kane.Common", "Kane.Database", "Kane.Service" })]
    public void Camada_so_referencia_as_de_baixo(string assemblyName, string[] allowed)
    {
        var assembly = new[] { Common, Database, Service, Infrastructure }.Single(a => a.GetName().Name == assemblyName);

        var forbidden = assembly.GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(n => n.StartsWith("Kane.") && !allowed.Contains(n))
            .ToList();

        Assert.Empty(forbidden);
    }

    // ----- fatias: uma pasta, um caso de uso, sem depender de outra fatia -----

    public static TheoryData<string> Slices()
    {
        var data = new TheoryData<string>();
        foreach (var ns in SliceNamespaces())
            data.Add(ns);
        return data;
    }

    private static IEnumerable<string> SliceNamespaces() => Service.GetTypes()
        .Select(t => t.Namespace)
        .Where(n => n is not null && n.StartsWith(Features + "."))
        .Select(n => string.Join('.', n!.Split('.').Take(5))) // Kane.Service.Features.<Área>.<Caso>
        .Where(n => n.Split('.').Length == 5 && !n.EndsWith(".Shared"))
        .Distinct()
        .Order();

    [Theory]
    [MemberData(nameof(Slices))]
    public void Fatia_nao_depende_de_outra_fatia(string slice)
    {
        var others = SliceNamespaces().Where(n => n != slice).ToArray();

        var result = Types.InAssembly(Service).That().ResideInNamespace(slice)
            .ShouldNot().HaveDependencyOnAny(others).GetResult();

        Assert.True(result.IsSuccessful, "Dependências entre fatias: " + string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Existem_fatias_para_o_teste_acima_valer_alguma_coisa() => Assert.True(SliceNamespaces().Count() >= 5);

    [Fact]
    public void Nenhum_caso_de_uso_chama_outro_pelo_mediator()
    {
        var result = Types.InAssembly(Service).That().ResideInNamespace(Features)
            .ShouldNot().HaveDependencyOnAny("Mediator.ISender", "Mediator.IMediator", "Mediator.IPublisher").GetResult();

        Assert.True(result.IsSuccessful, "Casos de uso chamando casos de uso: " + string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Services_nao_dependem_de_fatias()
    {
        var result = Types.InAssembly(Service).That().ResideInNamespace("Kane.Service.Services")
            .ShouldNot().HaveDependencyOn(Features).GetResult();

        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? []));
    }

    // ----- autorização: nega por padrão, e o público é uma lista curta e explícita -----

    private static IEnumerable<Type> Messages() => Service.GetTypes()
        .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IMessage).IsAssignableFrom(t));

    [Fact]
    public void Todo_command_e_query_declara_cargo_ou_acesso_anonimo()
    {
        var sem = Messages()
            .Where(t => !t.IsDefined(typeof(RequireRoleAttribute), false) && !t.IsDefined(typeof(AnonymousAccessAttribute), false))
            .Select(t => t.FullName);

        Assert.Empty(sem);
    }

    [Fact]
    public void Acesso_anonimo_so_nos_casos_da_lista()
    {
        string[] permitidos = ["Kane.Service.Features.Sessions.Start.Command"];

        var anonimos = Messages().Where(t => t.IsDefined(typeof(AnonymousAccessAttribute), false)).Select(t => t.FullName!);

        Assert.Equal(permitidos.Order(), anonimos.Order());
    }

    [Fact]
    public void AllowAnonymous_nos_controllers_so_nas_rotas_da_lista()
    {
        string[] permitidos = ["SessionsController.IniciarSessao"];

        var anonimos = Api.GetTypes().Where(t => typeof(Microsoft.AspNetCore.Mvc.ControllerBase).IsAssignableFrom(t))
            .SelectMany(t => t.IsDefined(typeof(AllowAnonymousAttribute), false)
                ? [$"{t.Name} (classe inteira)"]
                : t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .Where(m => m.IsDefined(typeof(AllowAnonymousAttribute), false)).Select(m => $"{t.Name}.{m.Name}"));

        Assert.Equal(permitidos.Order(), anonimos.Order());
    }

    // ----- idempotência: a chave gravada precisa do rollback, então só Command pode declarar -----

    [Fact]
    public void Request_idempotente_e_sempre_command()
    {
        var queries = Messages().Where(t => typeof(IIdempotentRequest).IsAssignableFrom(t) && !typeof(IBaseCommand).IsAssignableFrom(t))
            .Select(t => t.FullName);

        Assert.Empty(queries);
    }

    // ----- entidades: o Id nasce no new, sequencial; só chave derivada fica de fora -----

    [Fact]
    public void Entidade_com_id_proprio_herda_de_Entity()
    {
        string[] comChaveDerivada = [nameof(IdempotencyRecord)];

        var fora = Database.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, Namespace: "Kane.Database.Entities" } && !t.IsNested)
            .Where(t => !typeof(Entity).IsAssignableFrom(t) && !comChaveDerivada.Contains(t.Name))
            .Select(t => t.Name);

        Assert.Empty(fora);
    }

    // ----- listagens: toda query que devolve PagedResponse usa o contrato de paginação -----

    [Fact]
    public void Query_que_devolve_pagina_implementa_o_contrato_de_listagem()
    {
        var fora = Messages().Where(t => t.GetInterfaces().Any(IsQueryOfPagedResponse))
            .Where(t => !t.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IListagemQuery<>)))
            .Select(t => t.FullName);

        Assert.Empty(fora);
    }

    private static bool IsQueryOfPagedResponse(Type i) =>
        i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IQuery<>)
        && i.GetGenericArguments()[0] is { IsGenericType: true } r && r.GetGenericTypeDefinition() == typeof(PagedResponse<>);
}
