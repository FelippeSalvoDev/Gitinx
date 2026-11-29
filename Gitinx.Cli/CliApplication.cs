using System.CommandLine;
using Gitinx.Cli.Commands;
using Gitinx.Cli.Profiles;

namespace Gitinx.Cli;

public static class CliApplication
{
    public static int Run(string[] argumentos, TextWriter saida, TextWriter erro)
    {
        RootCommand comandoRaiz = new("Gitinx: alterne a autoria dos commits do Git entre perfis nomeados.");
        ProfileCommands.Register(comandoRaiz, saida);

        try
        {
            return comandoRaiz.Parse(argumentos.Length == 0 ? ["--help"] : argumentos).Invoke(new InvocationConfiguration
            {
                Output = saida,
                Error = erro,
                EnableDefaultExceptionHandler = false,
            });
        }
        catch (ProfileException excecao)
        {
            erro.WriteLine($"Erro: {excecao.Message}");
            return 1;
        }
    }
}
