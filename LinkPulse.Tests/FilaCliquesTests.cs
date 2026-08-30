using LinkPulse.Server.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace LinkPulse.Tests;

public class FilaCliquesTests
{
    [Fact]
    public void Sinalizar_AgrupaDespertaresRepetidos()
    {
        var fila = new FilaCliques(NullLogger<FilaCliques>.Instance);

        Assert.True(fila.Sinalizar());
        Assert.False(fila.Sinalizar());
    }
}
