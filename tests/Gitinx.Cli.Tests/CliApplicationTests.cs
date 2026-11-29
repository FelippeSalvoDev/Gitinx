using System.Reflection;
using Gitinx.Cli.Tests.Support;

namespace Gitinx.Cli.Tests;

public sealed class CliApplicationTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("--help")]
    public async Task ExecutarAjuda_DeveExplicarAFinalidadeSemErro(string? argumento)
    {
        using CliTestEnvironment ambiente = new();
        CliResult resultado = await ambiente.RunAsync(argumento is null ? [] : [argumento]);

        Assert.Equal(0, resultado.ExitCode);
        Assert.Contains("autoria dos commits", resultado.Output);
        Assert.Equal(string.Empty, resultado.Error);
    }

    [Fact]
    public async Task ExecutarVersao_DeveRetornarAVersaoDaFerramenta()
    {
        using CliTestEnvironment ambiente = new();
        CliResult resultado = await ambiente.RunAsync(["--version"]);
        string? versaoEsperada = typeof(CliApplication).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

        Assert.Equal(0, resultado.ExitCode);
        Assert.NotNull(versaoEsperada);
        Assert.Equal(versaoEsperada, resultado.Output.Trim());
        Assert.Equal(string.Empty, resultado.Error);
    }

    [Fact]
    public async Task ExecutarComandoInexistente_DeveRetornarErro()
    {
        using CliTestEnvironment ambiente = new();
        CliResult resultado = await ambiente.RunAsync(["inexistente"]);

        Assert.NotEqual(0, resultado.ExitCode);
        Assert.Contains("inexistente", resultado.Error);
    }
}
