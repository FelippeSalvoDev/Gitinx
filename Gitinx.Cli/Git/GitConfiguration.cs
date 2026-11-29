using Gitinx.Cli.Profiles;

namespace Gitinx.Cli.Git;

internal sealed class GitConfiguration(IGitCommandRunner executor)
{
    public GitIdentity ReadIdentity()
    {
        GitConfigValue? nome = ReadValue("user.name");
        GitConfigValue? email = ReadValue("user.email");
        string? nomeAmbiente = Environment.GetEnvironmentVariable("GIT_AUTHOR_NAME");
        string? emailAmbiente = Environment.GetEnvironmentVariable("GIT_AUTHOR_EMAIL");
        string? emailPadrao = Environment.GetEnvironmentVariable("EMAIL");

        if (nomeAmbiente is not null)
        {
            nome = new GitConfigValue(nomeAmbiente, "ambiente", "GIT_AUTHOR_NAME");
        }

        if (emailAmbiente is not null)
        {
            email = new GitConfigValue(emailAmbiente, "ambiente", "GIT_AUTHOR_EMAIL");
        }
        else if (email is null && !string.IsNullOrEmpty(emailPadrao))
        {
            email = new GitConfigValue(emailPadrao, "ambiente", "EMAIL");
        }

        return new GitIdentity(nome, email);
    }

    public void Apply(Profile perfil, bool local)
    {
        FileStream? bloqueio = null;
        string? caminhoBloqueio = null;
        string? caminhoTemporario = null;

        try
        {
            string caminhoArquivo = ResolvePath(local);
            FileInfo arquivo = new(caminhoArquivo);
            if (arquivo.LinkTarget is not null)
            {
                caminhoArquivo = arquivo.ResolveLinkTarget(returnFinalTarget: true)?.FullName
                    ?? throw new GitException("Não foi possível resolver o link simbólico da configuração do Git.");
            }

            string diretorio = Path.GetDirectoryName(caminhoArquivo)!;
            Directory.CreateDirectory(diretorio);
            caminhoBloqueio = caminhoArquivo + ".lock";
            try
            {
                bloqueio = new FileStream(caminhoBloqueio, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            }
            catch (IOException excecao)
            {
                throw new GitException($"Não foi possível bloquear '{caminhoArquivo}'. Verifique se outra operação do Git está em andamento.", excecao);
            }

            caminhoTemporario = Path.Combine(diretorio, $".gnx-{Guid.NewGuid():N}.config");
            bool arquivoExistente = File.Exists(caminhoArquivo);
            if (arquivoExistente)
            {
                File.Copy(caminhoArquivo, caminhoTemporario);
            }
            else
            {
                File.WriteAllBytes(caminhoTemporario, []);
            }

            EnsureSuccess(executor.Run("config", "--file", caminhoTemporario, "--no-includes", "--replace-all", "--", "user.name", perfil.UserName));
            EnsureSuccess(executor.Run("config", "--file", caminhoTemporario, "--no-includes", "--replace-all", "--", "user.email", perfil.UserEmail));

            if (arquivoExistente)
            {
                if (!OperatingSystem.IsWindows())
                {
                    File.SetUnixFileMode(caminhoTemporario, File.GetUnixFileMode(caminhoArquivo));
                }

                File.Replace(caminhoTemporario, caminhoArquivo, destinationBackupFileName: null);
            }
            else
            {
                File.Move(caminhoTemporario, caminhoArquivo);
            }
        }
        catch (Exception excecao) when (excecao is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            throw new GitException($"Não foi possível atualizar a configuração do Git: {excecao.Message}", excecao);
        }
        finally
        {
            if (bloqueio is not null)
            {
                bloqueio.Dispose();
                DeleteTemporary(caminhoTemporario);
                DeleteTemporary(caminhoTemporario is null ? null : caminhoTemporario + ".lock");
                DeleteTemporary(caminhoBloqueio);
            }
        }
    }

    private GitConfigValue? ReadValue(string chave)
    {
        GitCommandResult resultado = executor.Run("config", "--null", "--show-scope", "--show-origin", "--get", chave);
        if (resultado.ExitCode == 1 && resultado.Error.Length == 0)
        {
            return null;
        }

        EnsureSuccess(resultado);
        string[] campos = resultado.Output.Split('\0');
        if (campos.Length != 4 || campos[3].Length != 0)
        {
            throw new GitException("O Git retornou um formato de configuração inesperado. Confira a versão instalada do Git.");
        }

        return new GitConfigValue(campos[2], campos[0], campos[1]);
    }

    private string ResolvePath(bool local)
    {
        if (local)
        {
            GitCommandResult repositorio = executor.Run("rev-parse", "--path-format=absolute", "--git-path", "config");
            if (repositorio.ExitCode != 0)
            {
                throw new GitException("A opção --local exige executar o comando dentro de um repositório Git.");
            }

            return Path.GetFullPath(repositorio.Output.TrimEnd('\r', '\n'));
        }

        GitCommandResult resultado = executor.Run("var", "GIT_CONFIG_GLOBAL");
        if (resultado.ExitCode != 0)
        {
            throw new GitException($"Não foi possível localizar a configuração global. Confira o ambiente e use Git 2.43 ou superior. {resultado.Error.Trim()}");
        }

        string[] caminhos = resultado.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(caminho => Path.GetFullPath(caminho.TrimEnd('\r'))).ToArray();
        if (caminhos.Length == 1)
        {
            return caminhos[0];
        }

        string? caminhoPrincipal = caminhos.FirstOrDefault(caminho => Path.GetFileName(caminho) == ".gitconfig");
        if (caminhoPrincipal is null)
        {
            throw new GitException("O Git não informou um caminho global de configuração reconhecido.");
        }

        return File.Exists(caminhoPrincipal)
            ? caminhoPrincipal
            : caminhos.FirstOrDefault(File.Exists) ?? caminhoPrincipal;
    }

    private static void EnsureSuccess(GitCommandResult resultado)
    {
        if (resultado.ExitCode != 0)
        {
            throw new GitException($"O Git não concluiu a operação: {resultado.Error.Trim()}");
        }
    }

    private static void DeleteTemporary(string? caminho)
    {
        if (caminho is null)
        {
            return;
        }

        try
        {
            File.Delete(caminho);
        }
        catch (Exception excecao) when (excecao is IOException or UnauthorizedAccessException)
        {
        }
    }
}
