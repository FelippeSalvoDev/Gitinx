using Gitinx.Cli.Git;
using Gitinx.Cli.Tests.Support;

namespace Gitinx.Cli.Tests;

public sealed class IdentityCommandsTests : IDisposable
{
    private readonly CliTestEnvironment ambiente = new();

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UsarPerfilGlobal_DeveAplicarNomeEEmailDeQualquerPasta(bool explicitarEscopo)
    {
        await AddProfileAsync("Pessoal", "José da Silva", "jose+git@example.com");
        byte[] perfisOriginais = await File.ReadAllBytesAsync(ambiente.ProfileFilePath);
        SetConfig("--global", "core.editor", "editor --opcao");
        string[] argumentos = explicitarEscopo ? ["use", "pessoal", "--global"] : ["use", "pessoal"];

        CliResult resultado = await ambiente.RunAsync(argumentos, ambiente.OtherWorkingDirectory);

        Assert.Equal(0, resultado.ExitCode);
        Assert.Contains("Perfil 'Pessoal' aplicado no escopo global.", resultado.Output);
        Assert.Empty(resultado.Error);
        Assert.Equal("José da Silva", GetConfig("--global", "user.name"));
        Assert.Equal("jose+git@example.com", GetConfig("--global", "user.email"));
        Assert.Equal("editor --opcao", GetConfig("--global", "core.editor"));
        Assert.Equal(perfisOriginais, await File.ReadAllBytesAsync(ambiente.ProfileFilePath));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task ConfiguracaoGlobalPadrao_DeveEscolherMesmoArquivoQueOGit(bool criarPrincipal, bool criarXdg)
    {
        string caminhoPrincipal = Path.Combine(ambiente.RootDirectory, ".gitconfig");
        string caminhoXdg = Path.Combine(ambiente.RootDirectory, "xdg", "git", "config");
        const string conteudoPrincipal = "[core]\n editor = principal\n";
        const string conteudoXdg = "[core]\n editor = xdg\n";
        if (criarPrincipal)
        {
            await File.WriteAllTextAsync(caminhoPrincipal, conteudoPrincipal);
        }

        if (criarXdg)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(caminhoXdg)!);
            await File.WriteAllTextAsync(caminhoXdg, conteudoXdg);
        }

        await AddProfileAsync("pessoal", "Autor", "autor@example.com");

        CliResult resultado = await ambiente.RunAsync(["use", "pessoal"], variaveisAmbiente: new Dictionary<string, string?>
        {
            ["GIT_CONFIG_GLOBAL"] = null,
        });

        string caminhoEsperado = !criarPrincipal && criarXdg ? caminhoXdg : caminhoPrincipal;
        Assert.Equal(0, resultado.ExitCode);
        Assert.Empty(resultado.Error);
        GitCommandResult leitura = ambiente.RunGit("config", "--file", caminhoEsperado, "--get", "user.name");
        Assert.Equal(0, leitura.ExitCode);
        Assert.Equal("Autor", leitura.Output.TrimEnd('\r', '\n'));
        if (criarPrincipal && criarXdg)
        {
            Assert.Equal(conteudoXdg, await File.ReadAllTextAsync(caminhoXdg));
        }
    }

    [Theory]
    [InlineData("--global")]
    [InlineData("-Autor")]
    [InlineData("Autor \"Empresa\" & $HOME")]
    public async Task NomeComCaracteresEspeciais_DeveSerTratadoComoValorLiteral(string nomeAutor)
    {
        CliResult cadastro = await ambiente.RunAsync(["add", "pessoal", $"--name={nomeAutor}", "--email", "autor@example.com"]);
        Assert.Equal(0, cadastro.ExitCode);

        CliResult resultado = await ambiente.RunAsync(["use", "pessoal"]);

        Assert.Equal(0, resultado.ExitCode);
        Assert.Empty(resultado.Error);
        Assert.Equal(nomeAutor, GetConfig("--global", "user.name"));
        Assert.Equal("autor@example.com", GetConfig("--global", "user.email"));
    }

    [Fact]
    public async Task UsarPerfilLocal_DeveFuncionarEmSubpastaEPreservarConfiguracaoGlobal()
    {
        InitializeRepository();
        SetConfig("--global", "user.name", "Autor Global");
        SetConfig("--global", "user.email", "global@example.com");
        byte[] globalOriginal = await File.ReadAllBytesAsync(ambiente.GlobalGitConfigPath);
        await AddProfileAsync("trabalho", "Autor da Empresa", "empresa@example.com");
        string subpasta = Path.Combine(ambiente.WorkingDirectory, "subpasta com espacos");
        Directory.CreateDirectory(subpasta);

        CliResult resultado = await ambiente.RunAsync(["use", "trabalho", "--local"], subpasta);

        Assert.Equal(0, resultado.ExitCode);
        Assert.Empty(resultado.Error);
        Assert.Equal("Autor da Empresa", GetConfig("--local", "user.name"));
        Assert.Equal("empresa@example.com", GetConfig("--local", "user.email"));
        Assert.Equal("0", GetConfig("--local", "core.repositoryformatversion"));
        Assert.Equal(globalOriginal, await File.ReadAllBytesAsync(ambiente.GlobalGitConfigPath));
    }

    [Fact]
    public async Task UsarEscopoLocalForaDeRepositorio_DeveFalharSemAlterarAutoria()
    {
        await AddProfileAsync("pessoal", "Autor", "autor@example.com");

        CliResult resultado = await ambiente.RunAsync(["use", "pessoal", "--local"]);

        Assert.Equal(1, resultado.ExitCode);
        Assert.Contains("dentro de um repositório Git", resultado.Error);
        Assert.False(File.Exists(ambiente.GlobalGitConfigPath));
    }

    [Fact]
    public async Task UsarDoisEscopos_DeveFalharAntesDeAlterarArquivos()
    {
        CliResult resultado = await ambiente.RunAsync(["use", "pessoal", "--global", "--local"]);

        Assert.Equal(1, resultado.ExitCode);
        Assert.Contains("apenas um escopo", resultado.Error);
        Assert.False(File.Exists(ambiente.GlobalGitConfigPath));
    }

    [Fact]
    public async Task UsarPerfilInexistente_DeveOrientarConsultaSemCriarConfiguracaoGit()
    {
        CliResult resultado = await ambiente.RunAsync(["use", "inexistente"]);

        Assert.Equal(1, resultado.ExitCode);
        Assert.Contains("não foi encontrado", resultado.Error);
        Assert.False(File.Exists(ambiente.GlobalGitConfigPath));
        Assert.False(Directory.Exists(ambiente.ConfigDirectory));
    }

    [Fact]
    public async Task ConfiguracaoLocalComPrioridade_DeveAvisarEPreservarValoresLocais()
    {
        InitializeRepository();
        SetConfig("--local", "user.name", "Autor Local");
        await AddProfileAsync("pessoal", "Autor Global", "global@example.com");

        CliResult resultado = await ambiente.RunAsync(["use", "pessoal"]);
        CliResult status = await ambiente.RunAsync(["status"]);

        Assert.Equal(0, resultado.ExitCode);
        Assert.Contains("tem prioridade", resultado.Error);
        Assert.Equal("Autor Global", GetConfig("--global", "user.name"));
        Assert.Equal("global@example.com", GetConfig("--global", "user.email"));
        Assert.Equal("Autor Local", GetConfig("--local", "user.name"));
        Assert.Equal(0, status.ExitCode);
        Assert.Contains("Nome: Autor Local", status.Output);
        Assert.Contains("E-mail: global@example.com", status.Output);
        Assert.Contains("Origem (local)", status.Output);
        Assert.Contains("Origem (global)", status.Output);
        Assert.Contains("nenhum perfil cadastrado corresponde", status.Output);
    }

    [Fact]
    public async Task VariaveisDeAutoria_DeveExibirPrioridadeSemImpedirGravacaoDoPerfil()
    {
        await AddProfileAsync("pessoal", "Autor do Perfil", "perfil@example.com");
        Dictionary<string, string?> variaveis = new()
        {
            ["GIT_AUTHOR_NAME"] = "Autor do Ambiente",
            ["GIT_AUTHOR_EMAIL"] = "ambiente@example.com",
        };

        CliResult resultado = await ambiente.RunAsync(["use", "pessoal"], variaveisAmbiente: variaveis);
        CliResult status = await ambiente.RunAsync(["status"], variaveisAmbiente: variaveis);

        Assert.Equal(0, resultado.ExitCode);
        Assert.Contains("tem prioridade", resultado.Error);
        Assert.Equal("Autor do Perfil", GetConfig("--global", "user.name"));
        Assert.Equal("perfil@example.com", GetConfig("--global", "user.email"));
        Assert.Equal(0, status.ExitCode);
        Assert.Contains("Autor do Ambiente", status.Output);
        Assert.Contains("ambiente@example.com", status.Output);
        Assert.Contains("GIT_AUTHOR_NAME", status.Output);
        Assert.Contains("GIT_AUTHOR_EMAIL", status.Output);
    }

    [Fact]
    public async Task ConfiguracaoPorAmbiente_DeveMostrarEscopoDeComando()
    {
        SetConfig("--global", "user.name", "Autor Global");
        SetConfig("--global", "user.email", "global@example.com");

        CliResult status = await ambiente.RunAsync(["status"], variaveisAmbiente: new Dictionary<string, string?>
        {
            ["GIT_CONFIG_COUNT"] = "1",
            ["GIT_CONFIG_KEY_0"] = "user.name",
            ["GIT_CONFIG_VALUE_0"] = "Autor do Comando",
        });

        Assert.Equal(0, status.ExitCode);
        Assert.Contains("Nome: Autor do Comando", status.Output);
        Assert.Contains("Origem (comando/ambiente)", status.Output);
    }

    [Fact]
    public async Task StatusSemAutoria_DeveInformarCamposAusentesSemCriarArquivos()
    {
        CliResult resultado = await ambiente.RunAsync(["status"]);

        Assert.Equal(1, resultado.ExitCode);
        Assert.Contains("Nome: não configurado", resultado.Output);
        Assert.Contains("E-mail: não configurado", resultado.Output);
        Assert.Contains("autoria está incompleta", resultado.Output);
        Assert.Empty(resultado.Error);
        Assert.False(File.Exists(ambiente.GlobalGitConfigPath));
        Assert.False(Directory.Exists(ambiente.ConfigDirectory));
    }

    [Fact]
    public async Task Status_DeveRefletirAlteracoesFeitasDiretamenteNoGit()
    {
        await AddProfileAsync("pessoal", "Autor Pessoal", "pessoal@example.com");
        await AddProfileAsync("trabalho", "Autor da Empresa", "empresa@example.com");
        SetConfig("--global", "user.name", "Autor Pessoal");
        SetConfig("--global", "user.email", "pessoal@example.com");
        Assert.Contains("Perfis correspondentes: pessoal", (await ambiente.RunAsync(["status"])).Output);

        SetConfig("--global", "user.name", "Autor da Empresa");
        SetConfig("--global", "user.email", "empresa@example.com");
        CliResult resultado = await ambiente.RunAsync(["status"]);

        Assert.Equal(0, resultado.ExitCode);
        Assert.Contains("Perfis correspondentes: trabalho", resultado.Output);
        Assert.Contains("Autor da Empresa", resultado.Output);
    }

    [Fact]
    public async Task StatusComPerfisEquivalentes_DeveListarTodosOsCorrespondentes()
    {
        await AddProfileAsync("pessoal", "Autor", "autor@example.com");
        await AddProfileAsync("trabalho", "Autor", "autor@example.com");
        Assert.Equal(0, (await ambiente.RunAsync(["use", "pessoal"])).ExitCode);

        CliResult resultado = await ambiente.RunAsync(["status"]);

        Assert.Equal(0, resultado.ExitCode);
        Assert.Contains("Perfis correspondentes: pessoal, trabalho", resultado.Output);
    }

    [Fact]
    public async Task ConfiguracaoIncluida_DeveSerPreservadaEAvisarQuandoTemPrioridade()
    {
        string caminhoIncluido = Path.Combine(ambiente.RootDirectory, "included.gitconfig");
        await File.WriteAllTextAsync(caminhoIncluido, "[user]\n name = Autor Incluido\n email = incluido@example.com\n");
        await File.WriteAllTextAsync(ambiente.GlobalGitConfigPath, "# comentario preservado\n[user]\n name = Anterior\n email = anterior@example.com\n[include]\n path = included.gitconfig\n");
        string conteudoIncluido = await File.ReadAllTextAsync(caminhoIncluido);
        await AddProfileAsync("pessoal", "Novo Autor", "novo@example.com");

        CliResult resultado = await ambiente.RunAsync(["use", "pessoal"]);
        CliResult status = await ambiente.RunAsync(["status"]);

        Assert.Equal(0, resultado.ExitCode);
        Assert.Contains("tem prioridade", resultado.Error);
        Assert.Contains("# comentario preservado", await File.ReadAllTextAsync(ambiente.GlobalGitConfigPath));
        Assert.Equal(conteudoIncluido, await File.ReadAllTextAsync(caminhoIncluido));
        Assert.Contains("Nome: Autor Incluido", status.Output);
    }

    [Fact]
    public async Task BloqueioDoGit_DeveSerRespeitadoSemExcluirArquivoDeOutraOperacao()
    {
        await AddProfileAsync("pessoal", "Autor", "autor@example.com");
        SetConfig("--global", "user.name", "Anterior");
        string conteudoOriginal = await File.ReadAllTextAsync(ambiente.GlobalGitConfigPath);
        string caminhoBloqueio = ambiente.GlobalGitConfigPath + ".lock";
        await File.WriteAllTextAsync(caminhoBloqueio, "bloqueio de outra operacao");

        CliResult resultado = await ambiente.RunAsync(["use", "pessoal"]);

        Assert.Equal(1, resultado.ExitCode);
        Assert.Contains("Não foi possível bloquear", resultado.Error);
        Assert.Equal(conteudoOriginal, await File.ReadAllTextAsync(ambiente.GlobalGitConfigPath));
        Assert.Equal("bloqueio de outra operacao", await File.ReadAllTextAsync(caminhoBloqueio));
    }

    [Theory]
    [InlineData("use")]
    [InlineData("status")]
    public async Task AjudaDeAutoria_DeveFuncionarSemRepositorioOuPerfil(string comando)
    {
        CliResult resultado = await ambiente.RunAsync([comando, "--help"]);

        Assert.Equal(0, resultado.ExitCode);
        Assert.Empty(resultado.Error);
        Assert.False(File.Exists(ambiente.GlobalGitConfigPath));
    }

    private async Task AddProfileAsync(string nome, string nomeAutor, string emailAutor)
    {
        CliResult resultado = await ambiente.RunAsync(["add", nome, "--name", nomeAutor, "--email", emailAutor]);
        Assert.Equal(0, resultado.ExitCode);
    }

    private void InitializeRepository()
    {
        GitCommandResult resultado = ambiente.RunGit("init", "--initial-branch=main");
        Assert.Equal(0, resultado.ExitCode);
    }

    private void SetConfig(string escopo, string chave, string valor)
    {
        GitCommandResult resultado = ambiente.RunGit("config", escopo, chave, valor);
        Assert.Equal(0, resultado.ExitCode);
    }

    private string GetConfig(string escopo, string chave)
    {
        GitCommandResult resultado = ambiente.RunGit("config", escopo, "--get", chave);
        Assert.Equal(0, resultado.ExitCode);
        return resultado.Output.TrimEnd('\r', '\n');
    }

    public void Dispose() => ambiente.Dispose();
}
