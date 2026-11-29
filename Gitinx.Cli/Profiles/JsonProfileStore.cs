using System.Text.Json;

namespace Gitinx.Cli.Profiles;

public sealed class JsonProfileStore
{
    private const int VersaoAtual = 1;
    private readonly string caminhoArquivo;
    private readonly string caminhoDiretorio;

    public JsonProfileStore(string caminhoArquivo)
    {
        this.caminhoArquivo = Path.GetFullPath(caminhoArquivo);
        caminhoDiretorio = Path.GetDirectoryName(this.caminhoArquivo)!;
    }

    public IReadOnlyList<Profile> List()
    {
        return Read().Profiles.OrderBy(perfil => perfil.Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public Profile Get(string nome)
    {
        string nomePerfil = Profile.ValidateName(nome);
        return List().FirstOrDefault(perfil => string.Equals(perfil.Name, nomePerfil, StringComparison.OrdinalIgnoreCase))
            ?? throw new ProfileException($"O perfil '{nomePerfil}' não foi encontrado. Use 'gnx list' para ver os perfis cadastrados.");
    }

    public Profile Add(string nome, string nomeAutor, string emailAutor)
    {
        Profile perfil = Profile.Create(nome, nomeAutor, emailAutor);

        return Mutate(perfis =>
        {
            if (perfis.Any(perfilExistente => string.Equals(perfilExistente.Name, perfil.Name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ProfileException($"O perfil '{perfil.Name}' já existe.");
            }

            perfis.Add(perfil);
            return perfil;
        });
    }

    public Profile Remove(string nome)
    {
        string nomePerfil = Profile.ValidateName(nome);

        return Mutate(perfis =>
        {
            Profile? perfil = perfis.Find(perfilExistente => string.Equals(perfilExistente.Name, nomePerfil, StringComparison.OrdinalIgnoreCase));
            if (perfil is null)
            {
                throw new ProfileException($"O perfil '{nomePerfil}' não foi encontrado. Use 'gnx list' para ver os perfis cadastrados.");
            }

            perfis.Remove(perfil);
            return perfil;
        });
    }

    private Profile Mutate(Func<List<Profile>, Profile> alteracao)
    {
        try
        {
            Directory.CreateDirectory(caminhoDiretorio);
            using FileStream bloqueioAlteracao = AcquireLock();
            ProfileDocument documento = Read();
            Profile resultado = alteracao(documento.Profiles);
            Save(documento);
            return resultado;
        }
        catch (Exception excecao) when (excecao is IOException or UnauthorizedAccessException)
        {
            throw new ProfileException($"Não foi possível alterar os perfis em '{caminhoArquivo}': {excecao.Message}", excecao);
        }
    }

    private FileStream AcquireLock()
    {
        string caminhoBloqueio = Path.Combine(caminhoDiretorio, "profiles.lock");

        try
        {
            return new FileStream(caminhoBloqueio, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException excecao)
        {
            throw new ProfileException($"Não foi possível obter acesso exclusivo aos perfis em '{caminhoDiretorio}'. Tente novamente após concluir outras operações do gnx.", excecao);
        }
    }

    private ProfileDocument Read()
    {
        try
        {
            using FileStream fluxo = new(caminhoArquivo, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            ProfileDocument? documento = JsonSerializer.Deserialize(fluxo, ProfileJsonContext.Default.ProfileDocument);
            if (documento?.Profiles is null)
            {
                throw InvalidDocument();
            }

            if (documento.Version != VersaoAtual)
            {
                throw new ProfileException($"O arquivo de perfis '{caminhoArquivo}' usa a versão {documento.Version}, que não é suportada por esta versão do Gitinx.");
            }

            HashSet<string> nomes = new(StringComparer.OrdinalIgnoreCase);
            foreach (Profile? perfil in documento.Profiles)
            {
                if (perfil is null)
                {
                    throw InvalidDocument();
                }

                Profile perfilValidado;
                try
                {
                    perfilValidado = Profile.Create(perfil.Name, perfil.UserName, perfil.UserEmail);
                }
                catch (ProfileException excecao)
                {
                    throw InvalidDocument(excecao);
                }

                if (perfilValidado != perfil || !nomes.Add(perfilValidado.Name))
                {
                    throw InvalidDocument();
                }
            }

            return documento;
        }
        catch (Exception excecao) when (excecao is FileNotFoundException or DirectoryNotFoundException)
        {
            return new ProfileDocument(VersaoAtual, []);
        }
        catch (JsonException excecao)
        {
            throw InvalidDocument(excecao);
        }
        catch (Exception excecao) when (excecao is IOException or UnauthorizedAccessException)
        {
            throw new ProfileException($"Não foi possível ler os perfis em '{caminhoArquivo}': {excecao.Message}", excecao);
        }
    }

    private void Save(ProfileDocument documento)
    {
        string caminhoTemporario = Path.Combine(caminhoDiretorio, $".profiles.{Guid.NewGuid():N}.tmp");

        try
        {
            using (FileStream fluxo = new(caminhoTemporario, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(fluxo, documento, ProfileJsonContext.Default.ProfileDocument);
                fluxo.Flush(flushToDisk: true);
            }

            // O arquivo temporário fica no mesmo diretório para permitir a substituição atômica.
            File.Move(caminhoTemporario, caminhoArquivo, overwrite: true);
        }
        finally
        {
            try
            {
                File.Delete(caminhoTemporario);
            }
            catch (Exception excecao) when (excecao is IOException or UnauthorizedAccessException)
            {
                // Uma falha de limpeza não deve esconder o erro original da gravação.
            }
        }
    }

    private ProfileException InvalidDocument(Exception? excecaoInterna = null)
    {
        return new ProfileException($"O arquivo de perfis '{caminhoArquivo}' é inválido. Verifique seu conteúdo antes de continuar.", excecaoInterna);
    }
}
