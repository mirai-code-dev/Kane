using System.Data.SqlTypes;
using Kane.Common.Helpers;

namespace Kane.Service.Tests.Common;

public class SequentialGuidTests
{
    [Fact]
    public void Create_ClockAdvancing_IsAscendingInSqlServerOrder()
    {
        var clock = new ManualTimeProvider(DateTimeOffset.Parse("2026-12-22T10:00:00Z"));
        var previous = new SqlGuid(SequentialGuid.Create(clock));

        for (var i = 0; i < 1000; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(1));
            var next = new SqlGuid(SequentialGuid.Create(clock));
            Assert.True(previous.CompareTo(next) < 0);
            previous = next;
        }
    }

    [Fact]
    public void Create_SameInstant_ProducesDistinctValues()
    {
        var clock = new ManualTimeProvider(DateTimeOffset.Parse("2026-12-22T10:00:00Z"));
        var ids = Enumerable.Range(0, 1000).Select(_ => SequentialGuid.Create(clock)).ToHashSet();
        Assert.Equal(1000, ids.Count);
    }

    // Documenta o motivo do helper: o v7 NÃO é crescente na ordem do SQL Server.
    [Fact]
    public void GuidVersion7_ClockAdvancing_IsNotAscendingInSqlServerOrder()
    {
        var ids = new List<SqlGuid>();
        for (var i = 0; i < 200; i++)
        {
            ids.Add(new SqlGuid(Guid.CreateVersion7(DateTimeOffset.UnixEpoch.AddMilliseconds(i))));
        }
        var descents = ids.Zip(ids.Skip(1), (a, b) => a.CompareTo(b) > 0).Count(x => x);
        Assert.True(descents > 0);
    }

    private sealed class ManualTimeProvider(DateTimeOffset start) : TimeProvider
    {
        private DateTimeOffset _now = start;
        public void Advance(TimeSpan by) => _now += by;
        public override DateTimeOffset GetUtcNow() => _now;
    }
}
