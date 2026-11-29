namespace Gitinx.Cli.Installation;

internal static class UserPath
{
    public static bool ContainsDirectory(string? caminhoAtual, string diretorio)
    {
        StringComparison comparacao = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        string diretorioNormalizado = Path.TrimEndingDirectorySeparator(Path.GetFullPath(diretorio));
        foreach (string entrada in (caminhoAtual ?? string.Empty).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            string caminho = Environment.ExpandEnvironmentVariables(entrada.Trim().Trim('"'));
            if (!Path.IsPathFullyQualified(caminho))
            {
                continue;
            }

            try
            {
                if (string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(caminho)), diretorioNormalizado, comparacao))
                {
                    return true;
                }
            }
            catch (Exception excecao) when (excecao is ArgumentException or NotSupportedException)
            {
            }
        }

        return false;
    }

    public static string AppendDirectory(string? caminhoAtual, string diretorio)
    {
        if (diretorio.Contains(Path.PathSeparator) || diretorio.Any(char.IsControl))
        {
            throw new InstallationException("A pasta escolhida contém caracteres incompatíveis com o PATH. Escolha outra pasta ou use --no-path.");
        }

        if (ContainsDirectory(caminhoAtual, diretorio))
        {
            return caminhoAtual!;
        }

        return string.IsNullOrEmpty(caminhoAtual) ? diretorio : caminhoAtual + Path.PathSeparator + diretorio;
    }
}
