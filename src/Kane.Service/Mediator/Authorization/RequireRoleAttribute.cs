namespace Kane.Service.Mediator.Authorization;

/// <summary>QUALQUER um dos cargos listados. Cargo, e não permissão por ação, para o catálogo não crescer a cada caso de uso.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class RequireRoleAttribute(params string[] roles) : Attribute
{
    public IReadOnlyList<string> Roles { get; } = roles;
}
