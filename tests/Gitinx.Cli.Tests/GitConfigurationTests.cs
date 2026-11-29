using System.Runtime.Versioning;
using Gitinx.Cli.Git;
using Gitinx.Cli.Profiles;
using Gitinx.Cli.Tests.Support;

namespace Gitinx.Cli.Tests;

public sealed class GitConfigurationTests : IDisposable
{
    private readonly CliTestEnvironment ambiente = new();

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FalhaAoPrepararEmail_DevePreservarConfiguracaoOriginal(bool arquivoExistente)
    {
        const string configuracaoOriginal = "# preservar\n[user]\n name = Autor Anterior\n email = anterior@example.com\n[core]\n editor = editor-original\n";
        if (arquivoExistente)
        {
            File.WriteAllText(ambiente.GlobalGitConfigPath, configuracaoOriginal);
        }

        GitConfiguration configuracao = new(new FailEmailRunner(ambiente.CreateGitRunner()));

        Assert.Throws<GitException>(() => configuracao.Apply(Profile.Create("pessoal", "Novo Autor", "novo@example.com"), local: false));

        if (arquivoExistente)
        {
            Assert.Equal(configuracaoOriginal, File.ReadAllText(ambiente.GlobalGitConfigPath));
        }
        else
        {
            Assert.False(File.Exists(ambiente.GlobalGitConfigPath));
        }

        Assert.False(File.Exists(ambiente.GlobalGitConfigPath + ".lock"));
        Assert.Empty(Directory.GetFiles(ambiente.RootDirectory, ".gnx-*"));
    }

    [Fact]
    public void GitAusente_DeveInformarComoInstalar()
    {
        GitCommandRunner executor = new(ambiente.WorkingDirectory, ambiente.GitEnvironment, Path.Combine(ambiente.RootDirectory, "git-inexistente"));

        GitException excecao = Assert.Throws<GitException>(() => executor.Run("--version"));

        Assert.Contains("O Git não foi encontrado", excecao.Message);
    }

    [Fact]
    public void ConfiguracaoGitInvalida_DeveFalharSemSobrescreverArquivo()
    {
        const string conteudo = "[user\n name = Autor\n";
        File.WriteAllText(ambiente.GlobalGitConfigPath, conteudo);
        GitConfiguration configuracao = new(ambiente.CreateGitRunner());

        Assert.Throws<GitException>(() => configuracao.Apply(Profile.Create("pessoal", "Autor", "autor@example.com"), local: false));

        Assert.Equal(conteudo, File.ReadAllText(ambiente.GlobalGitConfigPath));
        Assert.False(File.Exists(ambiente.GlobalGitConfigPath + ".lock"));
    }

    [UnixFact]
    [UnsupportedOSPlatform("windows")]
    public void AtualizarConfiguracao_DevePreservarPermissoesUnix()
    {
        File.WriteAllText(ambiente.GlobalGitConfigPath, "[user]\n name = Anterior\n email = anterior@example.com\n");
        UnixFileMode permissoes = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        File.SetUnixFileMode(ambiente.GlobalGitConfigPath, permissoes);
        GitConfiguration configuracao = new(ambiente.CreateGitRunner());

        configuracao.Apply(Profile.Create("pessoal", "Novo Autor", "novo@example.com"), local: false);

        Assert.Equal(permissoes, File.GetUnixFileMode(ambiente.GlobalGitConfigPath));
        Assert.Contains("Novo Autor", File.ReadAllText(ambiente.GlobalGitConfigPath));
    }

    [UnixFact]
    public void ConfiguracaoComLinkSimbolico_DeveAtualizarDestinoEPreservarLink()
    {
        const string nomeDestino = "configuracao real.gitconfig";
        string caminhoDestino = Path.Combine(ambiente.RootDirectory, nomeDestino);
        File.WriteAllText(caminhoDestino, "[user]\n name = Anterior\n email = anterior@example.com\n");
        File.CreateSymbolicLink(ambiente.GlobalGitConfigPath, nomeDestino);
        GitConfiguration configuracao = new(ambiente.CreateGitRunner());

        configuracao.Apply(Profile.Create("pessoal", "Novo Autor", "novo@example.com"), local: false);

        Assert.Equal(nomeDestino, new FileInfo(ambiente.GlobalGitConfigPath).LinkTarget);
        Assert.Contains("Novo Autor", File.ReadAllText(caminhoDestino));
        Assert.Contains("novo@example.com", File.ReadAllText(caminhoDestino));
        Assert.False(File.Exists(caminhoDestino + ".lock"));
    }

    private sealed class FailEmailRunner(IGitCommandRunner executor) : IGitCommandRunner
    {
        public GitCommandResult Run(params string[] argumentos)
        {
            return argumentos.Contains("--replace-all") && argumentos.Contains("user.email")
                ? new GitCommandResult(3, string.Empty, "falha simulada na segunda alteração")
                : executor.Run(argumentos);
        }
    }

    public void Dispose() => ambiente.Dispose();
}
