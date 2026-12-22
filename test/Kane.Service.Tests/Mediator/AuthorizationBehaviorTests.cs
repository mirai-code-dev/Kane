using Kane.Service.Exceptions;
using Kane.Service.Mediator.Behaviors;

namespace Kane.Service.Tests.Mediator;

public class AuthorizationBehaviorTests
{
    private static ValueTask<int> Run<T>(T message, FakeAuthenticationContext auth, NextProbe<T> next)
        where T : global::Mediator.IMessage =>
        new AuthorizationBehavior<T, int>(auth).Handle(message, next.Delegate, CancellationToken.None);

    [Fact]
    public async Task Anonymous_request_passes_without_session()
    {
        var next = new NextProbe<AnonymousQuery>();
        await Run(new AnonymousQuery(), new FakeAuthenticationContext(false), next);
        Assert.Equal(1, next.Calls);
    }

    [Fact]
    public async Task Request_without_declaration_is_denied_by_default()
    {
        var next = new NextProbe<PublicQuery>();
        await Assert.ThrowsAsync<InternalException>(async () =>
            await Run(new PublicQuery(), new FakeAuthenticationContext(true, "reader"), next));
        Assert.Equal(0, next.Calls);
    }

    [Fact]
    public async Task Contradictory_declaration_fails_loudly()
    {
        var next = new NextProbe<ContradictoryQuery>();
        await Assert.ThrowsAsync<InternalException>(async () =>
            await Run(new ContradictoryQuery(), new FakeAuthenticationContext(true, "reader"), next));
        Assert.Equal(0, next.Calls);
    }

    [Fact]
    public async Task Missing_session_is_401()
    {
        var next = new NextProbe<ProtectedQuery>();
        var ex = await Assert.ThrowsAsync<UnauthorizedException>(async () =>
            await Run(new ProtectedQuery(), new FakeAuthenticationContext(false), next));
        Assert.Equal(401, ex.StatusCode);
        Assert.Equal(0, next.Calls);
    }

    [Fact]
    public async Task Missing_role_is_403()
    {
        var next = new NextProbe<ProtectedQuery>();
        var ex = await Assert.ThrowsAsync<ForbiddenException>(async () =>
            await Run(new ProtectedQuery(), new FakeAuthenticationContext(true, "other"), next));
        Assert.Equal(403, ex.StatusCode);
        Assert.Equal(0, next.Calls);
    }

    [Fact]
    public async Task Role_present_passes()
    {
        var next = new NextProbe<ProtectedQuery>();
        var result = await Run(new ProtectedQuery(), new FakeAuthenticationContext(true, "reader"), next);
        Assert.Equal(42, result);
        Assert.Equal(1, next.Calls);
    }

    [Fact]
    public async Task Any_listed_role_is_enough()
    {
        var next = new NextProbe<EitherRoleQuery>();
        await Assert.ThrowsAsync<ForbiddenException>(async () =>
            await Run(new EitherRoleQuery(), new FakeAuthenticationContext(true, "other"), next));

        await Run(new EitherRoleQuery(), new FakeAuthenticationContext(true, "writer"), next);
        await Run(new EitherRoleQuery(), new FakeAuthenticationContext(true, "reader"), next);
        Assert.Equal(2, next.Calls);
    }
}
