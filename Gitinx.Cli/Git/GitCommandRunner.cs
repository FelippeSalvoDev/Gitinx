using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace Gitinx.Cli.Git;

internal sealed record GitCommandResult(int ExitCode, string Output, string Error);

internal interface IGitCommandRunner
{
    GitCommandResult Run(params string[] argumentos);
}

internal sealed class GitCommandRunner(
    string diretorioTrabalho,
    IReadOnlyDictionary<string, string?>? variaveisAmbiente = null,
    string executavel = "git") : IGitCommandRunner
{
    public GitCommandResult Run(params string[] argumentos)
    {
        ProcessStartInfo configuracao = new(executavel)
        {
            WorkingDirectory = diretorioTrabalho,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        configuracao.Environment["GIT_TERMINAL_PROMPT"] = "0";
        if (variaveisAmbiente is not null)
        {
            foreach (var variavel in variaveisAmbiente)
            {
                configuracao.Environment[variavel.Key] = variavel.Value;
            }
        }

        foreach (string argumento in argumentos)
        {
            configuracao.ArgumentList.Add(argumento);
        }

        try
        {
            using Process processo = Process.Start(configuracao)
                ?? throw new GitException("Não foi possível iniciar o Git.");
            Task<string> saida = processo.StandardOutput.ReadToEndAsync();
            Task<string> erro = processo.StandardError.ReadToEndAsync();
            if (!processo.WaitForExit(15_000))
            {
                processo.Kill(entireProcessTree: true);
                processo.WaitForExit();
                throw new GitException("O Git excedeu o limite de 15 segundos para concluir a operação.");
            }

            return new GitCommandResult(processo.ExitCode, saida.GetAwaiter().GetResult(), erro.GetAwaiter().GetResult());
        }
        catch (Win32Exception excecao) when (excecao.NativeErrorCode is 2 or 3)
        {
            throw new GitException("O Git não foi encontrado. Instale o Git e confira se o comando 'git' está no PATH.", excecao);
        }
        catch (Win32Exception excecao)
        {
            throw new GitException($"Não foi possível iniciar o Git: {excecao.Message}", excecao);
        }
    }
}
