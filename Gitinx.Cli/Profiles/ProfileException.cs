namespace Gitinx.Cli.Profiles;

public sealed class ProfileException(string mensagem, Exception? excecaoInterna = null)
    : Exception(mensagem, excecaoInterna)
{
}
