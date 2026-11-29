using System.CommandLine;

namespace Gitinx.Cli;

public static class CliApplication
{
    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        RootCommand root = new("Gitinx: alterne a autoria dos commits do Git entre perfis nomeados.");

        return root.Parse(args.Length == 0 ? ["--help"] : args).Invoke(new InvocationConfiguration
        {
            Output = output,
            Error = error,
        });
    }
}
