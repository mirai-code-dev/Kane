namespace Kane.Service.Mediator.Authorization;

/// <summary>
/// Exige que quem executa tenha QUALQUER um dos cargos listados, em qualquer host. Quem confere é o <c>AuthorizationBehavior</c>.
/// Cargo, e não permissão por ação, para o catálogo não crescer a cada caso de uso: o que um cargo pode fazer se lê nos atributos.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class RequireRoleAttribute(params string[] roles) : Attribute
{
    public IReadOnlyList<string> Roles { get; } = roles;
}
