namespace Gitinx.Cli.Installation;

internal static class ExecutableInstaller
{
    public static string Install(string caminhoOrigem, string diretorioDestino)
    {
        string? caminhoTemporario = null;
        try
        {
            if (string.IsNullOrWhiteSpace(diretorioDestino) || diretorioDestino.Any(char.IsControl))
            {
                throw new InstallationException("Informe uma pasta de instalação válida.");
            }

            caminhoOrigem = Path.GetFullPath(caminhoOrigem);
            diretorioDestino = Path.GetFullPath(diretorioDestino);
            string caminhoDestino = Path.Combine(diretorioDestino, OperatingSystem.IsWindows() ? "gnx.exe" : "gnx");
            if (!File.Exists(caminhoOrigem))
            {
                throw new InstallationException("O executável de origem não foi encontrado.");
            }

            StringComparison comparacao = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            if (string.Equals(caminhoOrigem, caminhoDestino, comparacao))
            {
                return caminhoDestino;
            }

            if (new FileInfo(caminhoDestino).LinkTarget is not null)
            {
                throw new InstallationException($"O destino '{caminhoDestino}' é um link simbólico. Escolha outra pasta com --directory.");
            }

            Directory.CreateDirectory(diretorioDestino);
            caminhoTemporario = Path.Combine(diretorioDestino, $".gnx-install-{Guid.NewGuid():N}.tmp");
            File.Copy(caminhoOrigem, caminhoTemporario);
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(caminhoTemporario,
                    UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
                    | UnixFileMode.GroupRead | UnixFileMode.GroupExecute
                    | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
            }

            if (File.Exists(caminhoDestino))
            {
                File.Replace(caminhoTemporario, caminhoDestino, destinationBackupFileName: null);
            }
            else
            {
                File.Move(caminhoTemporario, caminhoDestino);
            }

            return caminhoDestino;
        }
        catch (Exception excecao) when (excecao is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            throw new InstallationException($"Não foi possível instalar o executável: {excecao.Message}", excecao);
        }
        finally
        {
            if (caminhoTemporario is not null)
            {
                try
                {
                    File.Delete(caminhoTemporario);
                }
                catch (Exception excecao) when (excecao is IOException or UnauthorizedAccessException)
                {
                }
            }
        }
    }
}
