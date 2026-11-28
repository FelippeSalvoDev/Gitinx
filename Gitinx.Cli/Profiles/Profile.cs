using System.Net.Mail;

namespace Gitinx.Cli.Profiles;

public sealed record Profile(string Name, string UserName, string UserEmail)
{
    public static Profile Create(string? nome, string? nomeAutor, string? emailAutor)
    {
        string nomePerfil = ValidateName(nome);
        string nomeAutorNormalizado = nomeAutor?.Trim() ?? string.Empty;
        string emailNormalizado = emailAutor?.Trim() ?? string.Empty;

        if (nomeAutorNormalizado.Length == 0 || nomeAutorNormalizado.Any(IsInvalidIdentityCharacter))
        {
            throw new ProfileException("Informe um nome de autor válido, sem caracteres de controle, '<' ou '>'.");
        }

        if (emailNormalizado.Any(caractere => char.IsWhiteSpace(caractere) || IsInvalidIdentityCharacter(caractere))
            || !MailAddress.TryCreate(emailNormalizado, out MailAddress? endereco)
            || !string.Equals(endereco.Address, emailNormalizado, StringComparison.Ordinal))
        {
            throw new ProfileException("Informe um e-mail válido, como voce@exemplo.com.");
        }

        return new Profile(nomePerfil, nomeAutorNormalizado, emailNormalizado);
    }

    public static string ValidateName(string? nome)
    {
        string nomeNormalizado = nome?.Trim() ?? string.Empty;

        if (nomeNormalizado.Length is < 1 or > 64
            || !char.IsAsciiLetterOrDigit(nomeNormalizado[0])
            || nomeNormalizado.Any(caractere => !char.IsAsciiLetterOrDigit(caractere) && caractere is not '.' and not '-' and not '_'))
        {
            throw new ProfileException("O nome do perfil deve ter de 1 a 64 caracteres, começar com uma letra ou número e usar apenas letras de A a Z, números, '.', '-' ou '_'.");
        }

        return nomeNormalizado;
    }

    private static bool IsInvalidIdentityCharacter(char caractere)
    {
        return char.IsControl(caractere) || caractere is '<' or '>';
    }
}
