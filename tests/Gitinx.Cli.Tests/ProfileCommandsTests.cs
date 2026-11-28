using System.Text.Json;
using Gitinx.Cli.Tests.Support;

namespace Gitinx.Cli.Tests;

public sealed class ProfileCommandsTests : IDisposable
{
    private readonly CliTestEnvironment ambiente = new();

    [Fact]
    public async Task CadastrarListarERemover_DevePersistirPerfisEntreDiretoriosEProcessos()
    {
        CliResult cadastro = await ambiente.RunAsync(["add", "Pessoal", "--name", "José da Silva", "--email", "jose+git@exemplo.com"]);
        Assert.Equal(0, cadastro.ExitCode);
        Assert.Contains("Perfil 'Pessoal' cadastrado.", cadastro.Output);
        Assert.Empty(cadastro.Error);

        CliResult listagem = await ambiente.RunAsync(["list"], ambiente.OtherWorkingDirectory);
        Assert.Equal(0, listagem.ExitCode);
        Assert.Contains("Pessoal  José da Silva <jose+git@exemplo.com>", listagem.Output);
        Assert.Empty(listagem.Error);

        CliResult remocao = await ambiente.RunAsync(["remove", "pessoal"], ambiente.OtherWorkingDirectory);
        Assert.Equal(0, remocao.ExitCode);
        Assert.Contains("Perfil 'Pessoal' removido.", remocao.Output);

        CliResult listagemVazia = await ambiente.RunAsync(["list"]);
        Assert.Contains("Nenhum perfil cadastrado", listagemVazia.Output);
        Assert.Empty(Directory.GetFiles(ambiente.WorkingDirectory));
        Assert.Empty(Directory.GetFiles(ambiente.OtherWorkingDirectory));
    }

    [Fact]
    public async Task ListarSemPerfis_DeveOrientarCadastroSemCriarArquivos()
    {
        CliResult resultado = await ambiente.RunAsync(["list"]);

        Assert.Equal(0, resultado.ExitCode);
        Assert.Contains("Nenhum perfil cadastrado", resultado.Output);
        Assert.Contains("gnx add", resultado.Output);
        Assert.Empty(resultado.Error);
        Assert.False(Directory.Exists(ambiente.ConfigDirectory));
    }

    [Fact]
    public async Task Listar_DeveOrdenarPorNomeEPreservarOutrosPerfisNaRemocao()
    {
        Assert.Equal(0, (await AddAsync("trabalho", "Empresa", "empresa@exemplo.com")).ExitCode);
        Assert.Equal(0, (await AddAsync("Pessoal", "Felippe", "pessoal@exemplo.com")).ExitCode);

        CliResult resultado = await ambiente.RunAsync(["list"]);
        string[] linhas = resultado.Output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(0, resultado.ExitCode);
        Assert.StartsWith("Pessoal  ", linhas[0]);
        Assert.StartsWith("trabalho  ", linhas[1]);

        Assert.Equal(0, (await ambiente.RunAsync(["remove", "pessoal"])).ExitCode);
        CliResult perfisRestantes = await ambiente.RunAsync(["list"]);
        Assert.Contains("trabalho  Empresa <empresa@exemplo.com>", perfisRestantes.Output);
        Assert.DoesNotContain("Pessoal", perfisRestantes.Output);
        Assert.Empty(Directory.GetFiles(ambiente.ConfigDirectory, "*.tmp"));
    }

    [Fact]
    public async Task CadastrarPerfilRepetido_DeveIgnorarCaixaEPreservarOArquivo()
    {
        Assert.Equal(0, (await AddAsync("Pessoal", "Felippe", "pessoal@exemplo.com")).ExitCode);
        byte[] conteudoOriginal = await File.ReadAllBytesAsync(ambiente.ProfileFilePath);

        CliResult duplicado = await AddAsync("pessoal", "Outro autor", "outro@exemplo.com");

        Assert.Equal(1, duplicado.ExitCode);
        Assert.Contains("já existe", duplicado.Error);
        Assert.Empty(duplicado.Output);
        Assert.Equal(conteudoOriginal, await File.ReadAllBytesAsync(ambiente.ProfileFilePath));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("--name", "Felippe")]
    [InlineData("--email", "felippe@exemplo.com")]
    public async Task CadastrarSemDadosObrigatorios_DeveFalharSemCriarArquivo(string? opcao, string? valor)
    {
        string[] argumentos = opcao is null ? ["add", "pessoal"] : ["add", "pessoal", opcao, valor!];

        CliResult resultado = await ambiente.RunAsync(argumentos);

        Assert.NotEqual(0, resultado.ExitCode);
        Assert.NotEmpty(resultado.Error);
        Assert.False(Directory.Exists(ambiente.ConfigDirectory));
    }

    [Theory]
    [InlineData("../pessoal", "Felippe", "felippe@exemplo.com")]
    [InlineData("perfil com espaco", "Felippe", "felippe@exemplo.com")]
    [InlineData("pessoal", " ", "felippe@exemplo.com")]
    [InlineData("pessoal", "Felippe\nOutro autor", "felippe@exemplo.com")]
    [InlineData("pessoal", "Felippe <Outro>", "felippe@exemplo.com")]
    [InlineData("pessoal", "Felippe", "email-invalido")]
    [InlineData("pessoal", "Felippe", "Nome <email@exemplo.com>")]
    [InlineData("pessoal", "Felippe", "email@exemplo.com\nuser.name=Outro")]
    public async Task CadastrarDadosInvalidos_DeveRetornarErroSemGravar(string nome, string nomeAutor, string emailAutor)
    {
        CliResult resultado = await AddAsync(nome, nomeAutor, emailAutor);

        Assert.Equal(1, resultado.ExitCode);
        Assert.StartsWith("Erro:", resultado.Error);
        Assert.Empty(resultado.Output);
        Assert.False(Directory.Exists(ambiente.ConfigDirectory));
    }

    [Fact]
    public async Task Cadastrar_DeveNormalizarEspacosNasExtremidades()
    {
        CliResult resultado = await AddAsync(" pessoal ", " José da Silva ", " jose@exemplo.com ");

        Assert.Equal(0, resultado.ExitCode);
        using JsonDocument documento = JsonDocument.Parse(await File.ReadAllTextAsync(ambiente.ProfileFilePath));
        JsonElement perfil = documento.RootElement.GetProperty("profiles")[0];
        Assert.Equal("pessoal", perfil.GetProperty("name").GetString());
        Assert.Equal("José da Silva", perfil.GetProperty("userName").GetString());
        Assert.Equal("jose@exemplo.com", perfil.GetProperty("userEmail").GetString());
    }

    [Fact]
    public async Task RemoverPerfilInexistente_DeveRetornarErroEPreservarOsPerfis()
    {
        Assert.Equal(0, (await AddAsync("pessoal", "Felippe", "pessoal@exemplo.com")).ExitCode);
        byte[] conteudoOriginal = await File.ReadAllBytesAsync(ambiente.ProfileFilePath);

        CliResult resultado = await ambiente.RunAsync(["remove", "inexistente"]);

        Assert.Equal(1, resultado.ExitCode);
        Assert.Contains("não foi encontrado", resultado.Error);
        Assert.Equal(conteudoOriginal, await File.ReadAllBytesAsync(ambiente.ProfileFilePath));
    }

    [Theory]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{\"version\":1,\"profiles\":null}")]
    [InlineData("{\"version\":1,\"profiles\":[null]}")]
    [InlineData("{\"version\":2,\"profiles\":[]}")]
    [InlineData("{\"version\":1,\"version\":1,\"profiles\":[]}")]
    [InlineData("{\"version\":1,\"profiles\":[],\"campoDesconhecido\":true}")]
    [InlineData("{\"version\":1,\"profiles\":[{\"name\":\"pessoal\",\"userName\":null,\"userEmail\":\"email@exemplo.com\"}]}")]
    [InlineData("{\"version\":1,\"profiles\":[{\"name\":\"pessoal\",\"userName\":\"Nome\",\"userEmail\":\"email@exemplo.com\"},{\"name\":\"PESSOAL\",\"userName\":\"Outro\",\"userEmail\":\"outro@exemplo.com\"}]}")]
    public async Task ArquivoInvalidoOuIncompativel_DeveImpedirLeituraEGravacao(string json)
    {
        Directory.CreateDirectory(ambiente.ConfigDirectory);
        await File.WriteAllTextAsync(ambiente.ProfileFilePath, json);

        CliResult listagem = await ambiente.RunAsync(["list"]);
        CliResult cadastro = await AddAsync("novo", "Felippe", "novo@exemplo.com");

        Assert.Equal(1, listagem.ExitCode);
        Assert.StartsWith("Erro:", listagem.Error);
        Assert.Equal(1, cadastro.ExitCode);
        Assert.StartsWith("Erro:", cadastro.Error);
        Assert.Equal(json, await File.ReadAllTextAsync(ambiente.ProfileFilePath));
    }

    [Fact]
    public async Task GravacaoComBloqueioAtivo_DeveFalharSemPerderPerfis()
    {
        Assert.Equal(0, (await AddAsync("pessoal", "Felippe", "pessoal@exemplo.com")).ExitCode);
        byte[] conteudoOriginal = await File.ReadAllBytesAsync(ambiente.ProfileFilePath);
        using FileStream bloqueioAlteracao = new(Path.Combine(ambiente.ConfigDirectory, "profiles.lock"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        CliResult resultado = await AddAsync("trabalho", "Empresa", "empresa@exemplo.com");

        Assert.Equal(1, resultado.ExitCode);
        Assert.Contains("acesso exclusivo", resultado.Error);
        Assert.Equal(conteudoOriginal, await File.ReadAllBytesAsync(ambiente.ProfileFilePath));
    }

    [Fact]
    public async Task ConfiguracaoComCaminhoRelativo_DeveFalharSemCriarArquivoNaPastaAtual()
    {
        CliResult resultado = await ambiente.RunAsync(["list"], variaveisAmbiente: new Dictionary<string, string?>
        {
            ["GNX_CONFIG_DIR"] = "config-relativa",
        });

        Assert.Equal(1, resultado.ExitCode);
        Assert.Contains("caminho absoluto", resultado.Error);
        Assert.Empty(Directory.GetFileSystemEntries(ambiente.WorkingDirectory));
    }

    [Fact]
    public async Task Ajuda_DeveFuncionarMesmoComConfiguracaoInvalida()
    {
        CliResult resultado = await ambiente.RunAsync(["add", "--help"], variaveisAmbiente: new Dictionary<string, string?>
        {
            ["GNX_CONFIG_DIR"] = "config-relativa",
        });

        Assert.Equal(0, resultado.ExitCode);
        Assert.Contains("--name", resultado.Output);
        Assert.Contains("--email", resultado.Output);
        Assert.Empty(resultado.Error);
        Assert.False(Directory.Exists(ambiente.ConfigDirectory));
    }

    [Fact]
    public async Task CaminhoOcupadoPorPasta_DeveInformarErroDeAcesso()
    {
        Directory.CreateDirectory(ambiente.ProfileFilePath);

        CliResult resultado = await AddAsync("pessoal", "Felippe", "pessoal@exemplo.com");

        Assert.Equal(1, resultado.ExitCode);
        Assert.Contains("Não foi possível ler os perfis", resultado.Error);
        Assert.True(Directory.Exists(ambiente.ProfileFilePath));
    }

    private Task<CliResult> AddAsync(string nome, string nomeAutor, string emailAutor)
    {
        return ambiente.RunAsync(["add", nome, "--name", nomeAutor, "--email", emailAutor]);
    }

    public void Dispose()
    {
        ambiente.Dispose();
    }
}
