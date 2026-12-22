namespace Kane.Service.Mediator.Authorization;

/// <summary>Declara de propósito que o caso de uso é público. Sem este atributo nem <c>[RequirePermission]</c>, o request é negado.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class AnonymousAccessAttribute : Attribute;
