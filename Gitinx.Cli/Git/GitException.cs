namespace Gitinx.Cli.Git;

internal sealed class GitException(string mensagem, Exception? excecaoInterna = null)
    : Exception(mensagem, excecaoInterna)
{
}
