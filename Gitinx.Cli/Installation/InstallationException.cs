namespace Gitinx.Cli.Installation;

internal sealed class InstallationException(string mensagem, Exception? excecaoInterna = null)
    : Exception(mensagem, excecaoInterna)
{
}
