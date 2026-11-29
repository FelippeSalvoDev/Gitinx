using System.CommandLine;
using Gitinx.Cli.Configuration;
using Gitinx.Cli.Git;
using Gitinx.Cli.Profiles;

namespace Gitinx.Cli.Commands;

internal static class IdentityCommands
{
    private static JsonProfileStore CreateStore() => new(ProfilePathResolver.Resolve());

    private static GitConfiguration CreateConfiguration() => new(new GitCommandRunner(Environment.CurrentDirectory));

    public static void Register(RootCommand comandoRaiz, TextWriter saida, TextWriter erro)
    {
        comandoRaiz.Subcommands.Add(CreateUseCommand(saida, erro));
        comandoRaiz.Subcommands.Add(CreateStatusCommand(saida));
    }

    private static Command CreateUseCommand(TextWriter saida, TextWriter erro)
    {
        Command comando = new("use", "Aplica a autoria de um perfil no Git. O escopo padrão é global.");
        Argument<string> argumentoPerfil = new("perfil") { Description = "Nome do perfil que será aplicado." };
        Option<bool> opcaoLocal = new("--local") { Description = "Aplica a autoria apenas no repositório atual." };
        Option<bool> opcaoGlobal = new("--global") { Description = "Aplica a autoria global do usuário (padrão)." };
        comando.Arguments.Add(argumentoPerfil);
        comando.Options.Add(opcaoLocal);
        comando.Options.Add(opcaoGlobal);
        comando.SetAction(resultadoAnalise =>
        {
            bool local = resultadoAnalise.GetValue(opcaoLocal);
            if (local && resultadoAnalise.GetValue(opcaoGlobal))
            {
                throw new GitException("Escolha apenas um escopo: --local ou --global.");
            }

            Profile perfil = CreateStore().Get(resultadoAnalise.GetValue(argumentoPerfil)!);
            GitConfiguration configuracao = CreateConfiguration();
            configuracao.Apply(perfil, local);
            saida.WriteLine($"Perfil '{perfil.Name}' aplicado no escopo {(local ? "local" : "global")}.");

            GitIdentity identidade = configuracao.ReadIdentity();
            if (!Matches(perfil, identidade))
            {
                erro.WriteLine("Aviso: outra configuração ou variável de ambiente tem prioridade neste contexto. Use 'gnx status' para consultar a autoria em vigor.");
            }

            return 0;
        });
        return comando;
    }

    private static Command CreateStatusCommand(TextWriter saida)
    {
        Command comando = new("status", "Mostra a autoria configurada em vigor e a origem de cada valor.");
        comando.SetAction(_ =>
        {
            GitIdentity identidade = CreateConfiguration().ReadIdentity();
            IReadOnlyList<Profile> perfis = CreateStore().List();
            WriteValue(saida, "Nome", identidade.Name);
            WriteValue(saida, "E-mail", identidade.Email);
            string[] nomes = perfis.Where(perfil => Matches(perfil, identidade)).Select(perfil => perfil.Name).ToArray();
            saida.WriteLine(nomes.Length == 0 ? "Perfil: nenhum perfil cadastrado corresponde à autoria atual." : $"Perfis correspondentes: {string.Join(", ", nomes)}");

            if (!identidade.IsComplete)
            {
                saida.WriteLine("A autoria está incompleta. Use 'gnx use <perfil>' para configurar nome e e-mail.");
                return 1;
            }

            return 0;
        });
        return comando;
    }

    private static bool Matches(Profile perfil, GitIdentity identidade)
    {
        return string.Equals(perfil.UserName, identidade.Name?.Value, StringComparison.Ordinal)
            && string.Equals(perfil.UserEmail, identidade.Email?.Value, StringComparison.OrdinalIgnoreCase);
    }

    private static void WriteValue(TextWriter saida, string rotulo, GitConfigValue? valor)
    {
        if (valor is null)
        {
            saida.WriteLine($"{rotulo}: não configurado");
            return;
        }

        string escopo = valor.Scope switch
        {
            "global" => "global",
            "local" => "local",
            "worktree" => "árvore de trabalho",
            "system" => "sistema",
            "command" => "comando/ambiente",
            _ => valor.Scope,
        };
        saida.WriteLine($"{rotulo}: {valor.Value}");
        saida.WriteLine($"  Origem ({escopo}): {valor.Origin}");
    }
}
