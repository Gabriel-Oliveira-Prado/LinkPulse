using LinkPulse.Server.Services;
using Xunit;

namespace LinkPulse.Tests;

public class SlugGeneratorTests
{
    [Theory]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(10)]
    public void Generate_ProducesStringOfRequestedLength(int length)
    {
        var slug = SlugGenerator.Generate(length);
        Assert.NotNull(slug);
        Assert.Equal(length, slug.Length);
    }

    [Fact]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0058:Expression value is never used", Justification = "Test assertion")]
    public void Generate_ContainsOnlyAlphanumericCharacters()
    {
        for (int i = 0; i < 50; i++)
        {
            var slug = SlugGenerator.Generate(7);
            Assert.True(slug.All(c => char.IsLetterOrDigit(c)), $"Slug '{slug}' contains invalid non-alphanumeric characters.");
        }
    }
}
