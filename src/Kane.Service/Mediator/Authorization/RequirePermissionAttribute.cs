namespace Kane.Service.Mediator.Authorization;

/// <summary>Exige a permissão para executar o Command/Query, em qualquer host. Quem confere é o <c>AuthorizationBehavior</c>.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class RequirePermissionAttribute(string permission) : Attribute
{
    public string Permission { get; } = permission;
}
