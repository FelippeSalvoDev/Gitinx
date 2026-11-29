using System.CommandLine;
using System.Reflection;
using System.Security;
using Gitinx.Cli.Installation;

namespace Gitinx.Cli.Commands;

internal static class InstallationCommands
{
    public static void Register(RootCommand comandoRaiz, TextWriter saida)
    {
        Command comando = new("install", "Instala o executável independente para seu usuário e configura o PATH.");
        Option<string> opcaoDiretorio = new("--directory") { Description = "Pasta de instalação. O padrão é a pasta de programas do usuário." };
        Option<bool> opcaoSemPath = new("--no-path") { Description = "Instala o executável sem alterar o PATH ou a configuração do shell." };
        comando.Options.Add(opcaoDiretorio);
        comando.Options.Add(opcaoSemPath);
        comando.SetAction(resultadoAnalise =>
        {
            bool independente = typeof(CliApplication).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                .Any(atributo => atributo.Key == "GitinxStandalone" && atributo.Value == "true");
            if (!independente)
            {
                throw new InstallationException("A instalação exige o executável independente da release. Use essa versão para instalar o gnx.");
            }

            string diretorio = resultadoAnalise.GetValue(opcaoDiretorio) ?? ResolveDefaultDirectory();
            string origem = Environment.ProcessPath ?? throw new InstallationException("Não foi possível localizar o executável em execução.");
            string destino = ExecutableInstaller.Install(origem, diretorio);
            diretorio = Path.GetDirectoryName(destino)!;
            saida.WriteLine($"Executável instalado em: {destino}");

            if (!resultadoAnalise.GetValue(opcaoSemPath))
            {
                ConfigurePath(diretorio, saida);
                saida.WriteLine("Feche e abra o terminal para usar 'gnx' de qualquer pasta.");
            }

            return 0;
        });
        comandoRaiz.Subcommands.Add(comando);
    }

    private static string ResolveDefaultDirectory()
    {
        string pasta = Environment.GetFolderPath(OperatingSystem.IsWindows()
            ? Environment.SpecialFolder.LocalApplicationData : Environment.SpecialFolder.UserProfile);
        if (string.IsNullOrEmpty(pasta))
        {
            throw new InstallationException("Não foi possível localizar a pasta do usuário. Escolha uma pasta com --directory.");
        }

        return OperatingSystem.IsWindows() ? Path.Combine(pasta, "Gitinx", "bin") : Path.Combine(pasta, ".local", "bin");
    }

    private static void ConfigurePath(string diretorio, TextWriter saida)
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                WindowsUserPath.Configure(diretorio);
                saida.WriteLine("PATH do usuário configurado.");
            }
            else
            {
                string perfil = UnixUserPath.Configure(diretorio,
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    Environment.GetEnvironmentVariable("SHELL"),
                    Environment.GetEnvironmentVariable("ZDOTDIR"),
                    Environment.GetEnvironmentVariable("XDG_CONFIG_HOME"));
                saida.WriteLine($"PATH configurado em: {perfil}");
            }
        }
        catch (Exception excecao) when (excecao is IOException or UnauthorizedAccessException or SecurityException or InstallationException or ArgumentException or DllNotFoundException or EntryPointNotFoundException)
        {
            throw new InstallationException($"O executável foi instalado, mas não foi possível configurar o PATH: {excecao.Message}", excecao);
        }
    }
}
