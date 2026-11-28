using System.CommandLine;
using Gitinx.Cli.Configuration;
using Gitinx.Cli.Profiles;

namespace Gitinx.Cli.Commands;

internal static class ProfileCommands
{
    public static void Register(RootCommand comandoRaiz, TextWriter saida)
    {
        comandoRaiz.Subcommands.Add(CreateAddCommand(saida));
        comandoRaiz.Subcommands.Add(CreateListCommand(saida));
        comandoRaiz.Subcommands.Add(CreateRemoveCommand(saida));
    }

    private static Command CreateAddCommand(TextWriter saida)
    {
        Command comando = new("add", "Cadastra um perfil com nome e e-mail para a autoria dos commits.");
        Argument<string> argumentoPerfil = new("perfil") { Description = "Nome do perfil, como pessoal ou trabalho." };
        Option<string> opcaoNome = new("--name") { Description = "Nome do autor dos commits.", Required = true };
        Option<string> opcaoEmail = new("--email") { Description = "E-mail do autor dos commits.", Required = true };
        comando.Arguments.Add(argumentoPerfil);
        comando.Options.Add(opcaoNome);
        comando.Options.Add(opcaoEmail);
        comando.SetAction(resultadoAnalise =>
        {
            Profile perfil = CreateStore().Add(
                resultadoAnalise.GetValue(argumentoPerfil)!,
                resultadoAnalise.GetValue(opcaoNome)!,
                resultadoAnalise.GetValue(opcaoEmail)!);
            saida.WriteLine($"Perfil '{perfil.Name}' cadastrado.");
            return 0;
        });
        return comando;
    }

    private static Command CreateListCommand(TextWriter saida)
    {
        Command comando = new("list", "Lista os perfis cadastrados.");
        comando.SetAction(_ =>
        {
            IReadOnlyList<Profile> perfis = CreateStore().List();
            if (perfis.Count == 0)
            {
                saida.WriteLine("Nenhum perfil cadastrado. Use 'gnx add <perfil> --name <nome> --email <email>' para cadastrar.");
                return 0;
            }

            foreach (Profile perfil in perfis)
            {
                saida.WriteLine($"{perfil.Name}  {perfil.UserName} <{perfil.UserEmail}>");
            }

            return 0;
        });
        return comando;
    }

    private static Command CreateRemoveCommand(TextWriter saida)
    {
        Command comando = new("remove", "Remove um perfil cadastrado, preservando a configuração do Git.");
        Argument<string> argumentoPerfil = new("perfil") { Description = "Nome do perfil que será removido." };
        comando.Arguments.Add(argumentoPerfil);
        comando.SetAction(resultadoAnalise =>
        {
            Profile perfil = CreateStore().Remove(resultadoAnalise.GetValue(argumentoPerfil)!);
            saida.WriteLine($"Perfil '{perfil.Name}' removido.");
            return 0;
        });
        return comando;
    }

    private static JsonProfileStore CreateStore()
    {
        return new JsonProfileStore(ProfilePathResolver.Resolve());
    }
}
