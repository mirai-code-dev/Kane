using Kane.Service.Exceptions;
using Kane.Service.Mediator.Behaviors;
using Mediator;

namespace Kane.Service.Tests.Mediator;

public class NestedRequestGuardBehaviorTests
{
    private static readonly NestedRequestGuardBehavior<PublicQuery, int> Outer = new();
    private static readonly NestedRequestGuardBehavior<ProtectedQuery, int> Inner = new();

    [Fact]
    public async Task Send_inside_send_is_rejected_even_for_a_different_message_type()
    {
        var ex = await Assert.ThrowsAsync<InternalException>(async () =>
            await Outer.Handle(new PublicQuery(), (_, ct) => Inner.Handle(new ProtectedQuery(), (_, _) => ValueTask.FromResult(1), ct), CancellationToken.None));

        Assert.Contains(nameof(ProtectedQuery), ex.Message);
    }

    [Fact]
    public async Task Flag_is_released_after_success_and_after_failure()
    {
        await Outer.Handle(new PublicQuery(), (_, _) => ValueTask.FromResult(1), CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await Outer.Handle(new PublicQuery(), (_, _) => throw new InvalidOperationException(), CancellationToken.None));

        var result = await Outer.Handle(new PublicQuery(), (_, _) => ValueTask.FromResult(7), CancellationToken.None);
        Assert.Equal(7, result);
    }
}
