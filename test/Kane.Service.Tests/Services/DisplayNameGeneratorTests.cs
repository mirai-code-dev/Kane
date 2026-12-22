using Kane.Service.Services.Participants;

namespace Kane.Service.Tests.Services;

public class DisplayNameGeneratorTests
{
    [Fact]
    public void Names_are_never_empty_and_fit_the_column()
    {
        var generator = new DisplayNameGenerator();

        for (var i = 0; i < 500; i++)
        {
            var name = generator.Next();
            Assert.False(string.IsNullOrWhiteSpace(name));
            Assert.True(name.Length <= 40, $"'{name}' passa de 40 caracteres (coluna DisplayName).");
        }
    }

    [Fact]
    public void Names_vary()
    {
        var generator = new DisplayNameGenerator();
        var names = Enumerable.Range(0, 200).Select(_ => generator.Next()).Distinct().Count();
        Assert.True(names > 50);
    }
}
