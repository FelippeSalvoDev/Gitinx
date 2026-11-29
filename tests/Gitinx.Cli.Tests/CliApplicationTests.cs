using System.Diagnostics;
using System.Reflection;

namespace Gitinx.Cli.Tests;

public sealed class CliApplicationTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("--help")]
    public async Task ExecutarAjuda_DeveExplicarAFinalidadeSemErro(string? argument)
    {
        var result = await ExecutarCliAsync(argument is null ? [] : [argument]);

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("autoria dos commits", result.Output);
        Assert.Equal(string.Empty, result.Error);
    }

    [Fact]
    public async Task ExecutarVersao_DeveRetornarAVersaoDaFerramenta()
    {
        var result = await ExecutarCliAsync("--version");
        string? expectedVersion = typeof(CliApplication).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

        Assert.Equal(0, result.ExitCode);
        Assert.NotNull(expectedVersion);
        Assert.Equal(expectedVersion, result.Output.Trim());
        Assert.Equal(string.Empty, result.Error);
    }

    [Fact]
    public async Task ExecutarComandoInexistente_DeveRetornarErro()
    {
        var result = await ExecutarCliAsync("inexistente");

        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains("inexistente", result.Error);
    }

    private static async Task<(int ExitCode, string Output, string Error)> ExecutarCliAsync(params string[] args)
    {
        ProcessStartInfo startInfo = new("dotnet")
        {
            WorkingDirectory = Path.GetTempPath(),
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        startInfo.ArgumentList.Add(typeof(CliApplication).Assembly.Location);
        foreach (string argument in args)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using Process process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Não foi possível iniciar o CLI.");
        Task<string> output = process.StandardOutput.ReadToEndAsync();
        Task<string> error = process.StandardError.ReadToEndAsync();

        try
        {
            await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(15));
        }
        catch (TimeoutException)
        {
            process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
            throw;
        }

        return (process.ExitCode, await output, await error);
    }
}
