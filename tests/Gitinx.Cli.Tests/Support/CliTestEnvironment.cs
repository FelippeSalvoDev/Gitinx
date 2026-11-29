using System.Diagnostics;
using Gitinx.Cli.Git;

namespace Gitinx.Cli.Tests.Support;

internal sealed class CliTestEnvironment : IDisposable
{
    public string RootDirectory { get; } = Path.Combine(Path.GetTempPath(), "gitinx-tests", Guid.NewGuid().ToString("N"));
    public string ConfigDirectory => Path.Combine(RootDirectory, "config directory");
    public string ProfileFilePath => Path.Combine(ConfigDirectory, "profiles.json");
    public string WorkingDirectory => Path.Combine(RootDirectory, "working directory");
    public string OtherWorkingDirectory => Path.Combine(RootDirectory, "other directory");
    public string GlobalGitConfigPath => Path.Combine(RootDirectory, "global.gitconfig");

    public IReadOnlyDictionary<string, string?> GitEnvironment => new Dictionary<string, string?>
    {
        ["HOME"] = RootDirectory,
        ["USERPROFILE"] = RootDirectory,
        ["XDG_CONFIG_HOME"] = Path.Combine(RootDirectory, "xdg"),
        ["GIT_CONFIG_GLOBAL"] = GlobalGitConfigPath,
        ["GIT_CONFIG_SYSTEM"] = Path.Combine(RootDirectory, "system.gitconfig"),
        ["GIT_CONFIG_NOSYSTEM"] = "1",
        ["GIT_CONFIG_COUNT"] = "0",
        ["GIT_CONFIG_PARAMETERS"] = null,
        ["GIT_CONFIG"] = null,
        ["GIT_DIR"] = null,
        ["GIT_COMMON_DIR"] = null,
        ["GIT_WORK_TREE"] = null,
        ["GIT_INDEX_FILE"] = null,
        ["GIT_OBJECT_DIRECTORY"] = null,
        ["GIT_ALTERNATE_OBJECT_DIRECTORIES"] = null,
        ["GIT_CEILING_DIRECTORIES"] = RootDirectory,
        ["GIT_AUTHOR_NAME"] = null,
        ["GIT_AUTHOR_EMAIL"] = null,
        ["GIT_COMMITTER_NAME"] = null,
        ["GIT_COMMITTER_EMAIL"] = null,
        ["EMAIL"] = null,
    };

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
        foreach (var variavel in GitEnvironment)
        {
            configuracaoProcesso.Environment[variavel.Key] = variavel.Value;
        }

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

    public GitCommandRunner CreateGitRunner(string? diretorioTrabalho = null)
    {
        return new GitCommandRunner(diretorioTrabalho ?? WorkingDirectory, GitEnvironment);
    }

    public GitCommandResult RunGit(params string[] argumentos)
    {
        return CreateGitRunner().Run(argumentos);
    }

    public void Dispose()
    {
        Directory.Delete(RootDirectory, recursive: true);
    }
}

internal sealed record CliResult(int ExitCode, string Output, string Error);
