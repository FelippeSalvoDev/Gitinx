using System.Diagnostics;

namespace Gitinx.Cli.Tests.Support;

internal sealed class CliTestEnvironment : IDisposable
{
    public string RootDirectory { get; } = Path.Combine(Path.GetTempPath(), "gitinx-tests", Guid.NewGuid().ToString("N"));
    public string ConfigDirectory => Path.Combine(RootDirectory, "config directory");
    public string ProfileFilePath => Path.Combine(ConfigDirectory, "profiles.json");
    public string WorkingDirectory => Path.Combine(RootDirectory, "working directory");
    public string OtherWorkingDirectory => Path.Combine(RootDirectory, "other directory");

    public CliTestEnvironment()
    {
        Directory.CreateDirectory(WorkingDirectory);
        Directory.CreateDirectory(OtherWorkingDirectory);
    }

    public async Task<CliResult> RunAsync(
        string[] argumentos,
        string? diretorioTrabalho = null,
        IReadOnlyDictionary<string, string?>? variaveisAmbiente = null)
    {
        string? caminhoExecutavel = Environment.GetEnvironmentVariable("GNX_TEST_EXECUTABLE");
        ProcessStartInfo configuracaoProcesso = new(string.IsNullOrEmpty(caminhoExecutavel) ? "dotnet" : caminhoExecutavel)
        {
            WorkingDirectory = diretorioTrabalho ?? WorkingDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        configuracaoProcesso.Environment["GNX_CONFIG_DIR"] = ConfigDirectory;
        if (variaveisAmbiente is not null)
        {
            foreach (var variavel in variaveisAmbiente)
            {
                configuracaoProcesso.Environment[variavel.Key] = variavel.Value;
            }
        }

        if (string.IsNullOrEmpty(caminhoExecutavel))
        {
            configuracaoProcesso.ArgumentList.Add(typeof(CliApplication).Assembly.Location);
        }

        foreach (string argumento in argumentos)
        {
            configuracaoProcesso.ArgumentList.Add(argumento);
        }

        using Process processo = Process.Start(configuracaoProcesso)
            ?? throw new InvalidOperationException("Não foi possível iniciar o CLI.");
        Task<string> saida = processo.StandardOutput.ReadToEndAsync();
        Task<string> erro = processo.StandardError.ReadToEndAsync();

        try
        {
            await processo.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(15));
        }
        catch (TimeoutException)
        {
            processo.Kill(entireProcessTree: true);
            await processo.WaitForExitAsync();
            throw;
        }

        return new CliResult(processo.ExitCode, await saida, await erro);
    }

    public void Dispose()
    {
        Directory.Delete(RootDirectory, recursive: true);
    }
}

internal sealed record CliResult(int ExitCode, string Output, string Error);
