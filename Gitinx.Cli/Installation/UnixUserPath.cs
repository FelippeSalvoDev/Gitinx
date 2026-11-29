using System.Text;

namespace Gitinx.Cli.Installation;

internal static class UnixUserPath
{
    public static string Configure(string diretorio, string pastaUsuario, string? shell, string? diretorioZsh = null, string? diretorioConfiguracao = null)
    {
        if (string.IsNullOrEmpty(pastaUsuario) || !Path.IsPathFullyQualified(pastaUsuario))
        {
            throw new InstallationException("Não foi possível localizar a pasta do usuário. Use --no-path para instalar sem alterar o shell.");
        }

        string nomeShell = Path.GetFileName(shell ?? string.Empty);
        string caminhoPerfil = nomeShell switch
        {
            "bash" => Path.Combine(pastaUsuario, ".bashrc"),
            "zsh" => Path.Combine(ResolveDirectory(diretorioZsh, pastaUsuario), ".zshrc"),
            "fish" => Path.Combine(ResolveDirectory(diretorioConfiguracao, Path.Combine(pastaUsuario, ".config")), "fish", "conf.d", "gitinx.fish"),
            "sh" or "dash" or "ksh" => Path.Combine(pastaUsuario, ".profile"),
            _ => throw new InstallationException("Não foi possível reconhecer o shell. Use --no-path e adicione a pasta de instalação ao PATH manualmente."),
        };
        _ = UserPath.AppendDirectory(null, diretorio);
        FileInfo arquivoPerfil = new(caminhoPerfil);
        if (arquivoPerfil.LinkTarget is not null)
        {
            caminhoPerfil = arquivoPerfil.ResolveLinkTarget(returnFinalTarget: true)?.FullName
                ?? throw new InstallationException("Não foi possível resolver o link da configuração do shell.");
        }

        string diretorioProtegido = "'" + diretorio.Replace("'", "'\"'\"'") + "'";
        string configuracao = nomeShell == "fish"
            ? $"if not contains -- {diretorioProtegido} $PATH\n    set -gx PATH $PATH {diretorioProtegido}\nend\n"
            : $"case \":${{PATH-}}:\" in\n    *:{diretorioProtegido}:*) ;;\n    *) export PATH=\"${{PATH:+$PATH:}}\"{diretorioProtegido} ;;\nesac\n";
        byte[] bloco = Encoding.UTF8.GetBytes($"# Gitinx PATH\n{configuracao}");
        bool existente = File.Exists(caminhoPerfil);
        byte[] original = existente ? File.ReadAllBytes(caminhoPerfil) : [];
        if (original.AsSpan().IndexOf(bloco) >= 0)
        {
            return caminhoPerfil;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(caminhoPerfil)!);
        string temporario = caminhoPerfil + $".gnx-{Guid.NewGuid():N}.tmp";
        try
        {
            using (FileStream fluxo = new(temporario, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                fluxo.Write(original);
                if (original.Length > 0 && original[^1] != (byte)'\n')
                {
                    fluxo.WriteByte((byte)'\n');
                }

                fluxo.Write(bloco);
                fluxo.Flush(flushToDisk: true);
            }

            if (existente)
            {
                if (!OperatingSystem.IsWindows())
                {
                    File.SetUnixFileMode(temporario, File.GetUnixFileMode(caminhoPerfil));
                }

                File.Replace(temporario, caminhoPerfil, destinationBackupFileName: null);
            }
            else
            {
                File.Move(temporario, caminhoPerfil);
            }
        }
        finally
        {
            try
            {
                File.Delete(temporario);
            }
            catch (Exception excecao) when (excecao is IOException or UnauthorizedAccessException)
            {
            }
        }

        return caminhoPerfil;
    }

    private static string ResolveDirectory(string? diretorio, string alternativa)
    {
        return !string.IsNullOrEmpty(diretorio) && Path.IsPathFullyQualified(diretorio) ? diretorio : alternativa;
    }
}
