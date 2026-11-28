using Gitinx.Cli.Profiles;

namespace Gitinx.Cli.Configuration;

internal static class ProfilePathResolver
{
    public static string Resolve()
    {
        string? diretorioConfiguracao = Environment.GetEnvironmentVariable("GNX_CONFIG_DIR");
        if (!string.IsNullOrEmpty(diretorioConfiguracao))
        {
            if (!Path.IsPathFullyQualified(diretorioConfiguracao) || diretorioConfiguracao.Any(char.IsControl))
            {
                throw new ProfileException("GNX_CONFIG_DIR deve apontar para uma pasta usando um caminho absoluto válido.");
            }

            return Path.Combine(diretorioConfiguracao, "profiles.json");
        }

        if (OperatingSystem.IsWindows())
        {
            string dadosAplicacao = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrEmpty(dadosAplicacao))
            {
                throw new ProfileException("Não foi possível localizar a pasta de configuração do usuário. Defina GNX_CONFIG_DIR com um caminho absoluto.");
            }

            return Path.Combine(dadosAplicacao, "Gitinx", "profiles.json");
        }

        string? diretorioConfiguracaoXdg = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        if (!string.IsNullOrEmpty(diretorioConfiguracaoXdg) && Path.IsPathFullyQualified(diretorioConfiguracaoXdg))
        {
            return Path.Combine(diretorioConfiguracaoXdg, "gitinx", "profiles.json");
        }

        string diretorioUsuario = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (string.IsNullOrEmpty(diretorioUsuario))
        {
            throw new ProfileException("Não foi possível localizar a pasta do usuário. Defina GNX_CONFIG_DIR com um caminho absoluto.");
        }

        return Path.Combine(diretorioUsuario, ".config", "gitinx", "profiles.json");
    }
}
