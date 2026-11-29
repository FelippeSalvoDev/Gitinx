using System.Diagnostics;
using Gitinx.Cli.Installation;
using Gitinx.Cli.Tests.Support;

namespace Gitinx.Cli.Tests;

public sealed class InstallationTests : IDisposable
{
    private readonly CliTestEnvironment ambiente = new();

    [Fact]
    public void Instalar_DeveCopiarExecutavelParaPastaComEspacos()
    {
        string origem = CreateExecutable("versao nova");
        string diretorio = Path.Combine(ambiente.RootDirectory, "pasta de instalacao");

        string destino = ExecutableInstaller.Install(origem, diretorio);

        Assert.Equal(diretorio, Path.GetDirectoryName(destino));
        Assert.Equal(OperatingSystem.IsWindows() ? "gnx.exe" : "gnx", Path.GetFileName(destino));
        Assert.Equal("versao nova", File.ReadAllText(destino));
        Assert.Equal("versao nova", File.ReadAllText(origem));
        Assert.Empty(Directory.GetFiles(diretorio, "*.tmp"));
    }

    [Fact]
    public void Atualizar_DeveSubstituirVersaoAnteriorEPreservarOutrosArquivos()
    {
        string diretorio = Path.Combine(ambiente.RootDirectory, "instalacao");
        string origem = CreateExecutable("versao anterior");
        string destino = ExecutableInstaller.Install(origem, diretorio);
        string outroArquivo = Path.Combine(diretorio, "outro-programa");
        File.WriteAllText(outroArquivo, "preservar");
        File.WriteAllText(origem, "versao nova");

        ExecutableInstaller.Install(origem, diretorio);

        Assert.Equal("versao nova", File.ReadAllText(destino));
        Assert.Equal("preservar", File.ReadAllText(outroArquivo));
    }

    [Fact]
    public void ReinstalarDaMesmaPasta_DevePreservarExecutavelExistente()
    {
        string destino = ExecutableInstaller.Install(CreateExecutable("preservar"), Path.Combine(ambiente.RootDirectory, "instalacao"));
        DateTime dataOriginal = File.GetLastWriteTimeUtc(destino);

        string resultado = ExecutableInstaller.Install(destino, Path.GetDirectoryName(destino)!);

        Assert.Equal(destino, resultado);
        Assert.Equal("preservar", File.ReadAllText(destino));
        Assert.Equal(dataOriginal, File.GetLastWriteTimeUtc(destino));
    }

    [Fact]
    public void OrigemAusente_DevePreservarInstalacaoAnterior()
    {
        string diretorio = Path.Combine(ambiente.RootDirectory, "instalacao");
        string destino = ExecutableInstaller.Install(CreateExecutable("preservar"), diretorio);

        Assert.Throws<InstallationException>(() => ExecutableInstaller.Install(Path.Combine(ambiente.RootDirectory, "inexistente"), diretorio));

        Assert.Equal("preservar", File.ReadAllText(destino));
        Assert.Empty(Directory.GetFiles(diretorio, "*.tmp"));
    }

    [Fact]
    public void Path_DevePreservarEntradasExistentesSemDuplicarPasta()
    {
        string anterior = Path.Combine(ambiente.RootDirectory, "programa antigo");
        string diretorio = Path.Combine(ambiente.RootDirectory, "Gitinx");
        string caminhoAtual = anterior + Path.PathSeparator;

        string atualizado = UserPath.AppendDirectory(caminhoAtual, diretorio);
        string repetido = UserPath.AppendDirectory(atualizado, diretorio + Path.DirectorySeparatorChar);

        Assert.StartsWith(caminhoAtual, atualizado);
        Assert.EndsWith(diretorio, atualizado);
        Assert.Equal(atualizado, repetido);
        Assert.True(UserPath.ContainsDirectory(repetido, diretorio));
    }

    [Fact]
    public void Path_DevePreservarReferenciasAVariaveisExistentes()
    {
        string diretorio = Path.Combine(ambiente.RootDirectory, "Gitinx");
        string anterior = "%VARIAVEL_NAO_DEFINIDA_GITINX%" + Path.PathSeparator + Path.Combine(ambiente.RootDirectory, "outro");

        string atualizado = UserPath.AppendDirectory(anterior, diretorio);

        Assert.StartsWith(anterior + Path.PathSeparator, atualizado);
        Assert.EndsWith(diretorio, atualizado);
    }

    [Theory]
    [InlineData("bash", ".bashrc")]
    [InlineData("zsh", ".zshrc")]
    [InlineData("sh", ".profile")]
    [InlineData("dash", ".profile")]
    public void ConfigurarShell_DevePreservarConteudoEAdicionarPastaUmaVez(string shell, string arquivo)
    {
        string diretorio = Path.Combine(ambiente.RootDirectory, "pasta com espacos");
        string perfil = Path.Combine(ambiente.RootDirectory, arquivo);
        byte[] original = [0x23, 0x20, 0xe9, 0x0a];
        File.WriteAllBytes(perfil, original);

        Assert.Equal(perfil, UnixUserPath.Configure(diretorio, ambiente.RootDirectory, shell));
        byte[] configuracao = File.ReadAllBytes(perfil);
        UnixUserPath.Configure(diretorio, ambiente.RootDirectory, shell);

        Assert.True(configuracao.AsSpan().StartsWith(original));
        Assert.Equal(configuracao, File.ReadAllBytes(perfil));
        Assert.Contains("# Gitinx PATH", File.ReadAllText(perfil));
        Assert.Empty(Directory.GetFiles(ambiente.RootDirectory, "*.tmp"));
    }

    [Fact]
    public void ConfigurarZsh_DeveRespeitarZdotdir()
    {
        string pastaZsh = Path.Combine(ambiente.RootDirectory, "zsh config");

        string perfil = UnixUserPath.Configure(Path.Combine(ambiente.RootDirectory, "bin"), ambiente.RootDirectory, "zsh", diretorioZsh: pastaZsh);

        Assert.Equal(Path.Combine(pastaZsh, ".zshrc"), perfil);
        Assert.False(File.Exists(Path.Combine(ambiente.RootDirectory, ".zshrc")));
    }

    [Fact]
    public void ConfigurarFish_DeveRespeitarXdgConfigHomeESerIdempotente()
    {
        string pastaConfiguracao = Path.Combine(ambiente.RootDirectory, "xdg");
        string diretorio = Path.Combine(ambiente.RootDirectory, "bin");

        string perfil = UnixUserPath.Configure(diretorio, ambiente.RootDirectory, "fish", diretorioConfiguracao: pastaConfiguracao);
        string conteudo = File.ReadAllText(perfil);
        UnixUserPath.Configure(diretorio, ambiente.RootDirectory, "fish", diretorioConfiguracao: pastaConfiguracao);

        Assert.Equal(Path.Combine(pastaConfiguracao, "fish", "conf.d", "gitinx.fish"), perfil);
        Assert.Contains("contains --", conteudo);
        Assert.Contains("set -gx PATH", conteudo);
        Assert.Equal(conteudo, File.ReadAllText(perfil));
    }

    [Fact]
    public void ShellDesconhecido_DeveOrientarConfiguracaoManualSemAlterarArquivos()
    {
        InstallationException excecao = Assert.Throws<InstallationException>(() => UnixUserPath.Configure(
            Path.Combine(ambiente.RootDirectory, "bin"), ambiente.RootDirectory, "shell-desconhecido"));

        Assert.Contains("--no-path", excecao.Message);
        Assert.Empty(Directory.GetFiles(ambiente.RootDirectory));
    }

    [Theory]
    [InlineData("")]
    [InlineData("pasta-relativa")]
    public void PastaUsuarioInvalida_DeveImpedirAlteracaoNaPastaAtual(string pastaUsuario)
    {
        InstallationException excecao = Assert.Throws<InstallationException>(() => UnixUserPath.Configure(
            Path.Combine(ambiente.RootDirectory, "bin"), pastaUsuario, "bash"));

        Assert.Contains("pasta do usuário", excecao.Message);
        Assert.Empty(Directory.GetFiles(ambiente.RootDirectory));
    }

    [Fact]
    public void InstalarVersaoDeDesenvolvimento_DeveOrientarUsoDaRelease()
    {
        using StringWriter saida = new();
        using StringWriter erro = new();
        string diretorio = Path.Combine(ambiente.RootDirectory, "instalacao");

        int resultado = CliApplication.Run(["install", "--directory", diretorio, "--no-path"], saida, erro);

        Assert.Equal(1, resultado);
        Assert.Contains("executável independente", erro.ToString());
        Assert.False(Directory.Exists(diretorio));
    }

    [Fact]
    public async Task AjudaDeInstalacao_DeveExplicarOpcoesSemAlterarPerfil()
    {
        CliResult resultado = await ambiente.RunAsync(["install", "--help"]);

        Assert.Equal(0, resultado.ExitCode);
        Assert.Contains("--directory", resultado.Output);
        Assert.Contains("--no-path", resultado.Output);
        Assert.Empty(resultado.Error);
        Assert.False(Directory.Exists(ambiente.ConfigDirectory));
    }

    [Theory]
    [InlineData("/tmp/gitinx com espacos", "/usr/bin:/bin")]
    [InlineData("/tmp/gitinx's-$HOME-`echo teste`", "/usr/bin:/bin")]
    [InlineData("/tmp/gitinx", "")]
    public async Task ConfiguracaoBash_DeveFuncionarComCaracteresLiteraisESemDuplicarPath(string diretorio, string caminhoInicial)
    {
        string bash = "/bin/bash";
        if (OperatingSystem.IsWindows())
        {
            string pastaGit = ambiente.RunGit("--exec-path").Output.TrimEnd('\r', '\n');
            bash = Path.GetFullPath(Path.Combine(pastaGit, "..", "..", "..", "bin", "bash.exe"));
        }

        string perfil = UnixUserPath.Configure(diretorio, ambiente.RootDirectory, "bash");
        ProcessStartInfo configuracao = new(bash)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (string argumento in new[] { "--noprofile", "--norc", "-c", "PATH=\"$2\"\nexport PATH\n. \"$1\"\n. \"$1\"\nprintf '%s' \"$PATH\"", "gitinx-test", perfil.Replace('\\', '/'), caminhoInicial })
        {
            configuracao.ArgumentList.Add(argumento);
        }

        using Process processo = Process.Start(configuracao)!;
        Task<string> saida = processo.StandardOutput.ReadToEndAsync();
        Task<string> erro = processo.StandardError.ReadToEndAsync();
        await processo.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(15));

        Assert.Equal(0, processo.ExitCode);
        Assert.Empty(await erro);
        Assert.Equal(caminhoInicial.Length == 0 ? diretorio : caminhoInicial + ":" + diretorio, await saida);
    }

    private string CreateExecutable(string conteudo)
    {
        string caminho = Path.Combine(ambiente.WorkingDirectory, "executavel-origem");
        File.WriteAllText(caminho, conteudo);
        return caminho;
    }

    public void Dispose() => ambiente.Dispose();
}
