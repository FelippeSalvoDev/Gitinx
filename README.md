# Gitinx

Alterne a autoria dos commits do Git entre perfis nomeados, direto do terminal.

```sh
gnx add pessoal --name "Felippe Salvo" --email "felippe@example.com"
gnx use pessoal
gnx status
```

O Gitinx guarda seus perfis e aplica o nome e o e-mail escolhidos em `user.name` e `user.email`. Você pode definir um perfil global de qualquer pasta ou escolher outro apenas para um repositório.

A troca afeta os próximos commits. Ela não modifica commits existentes, credenciais, tokens, chaves SSH ou a conta autenticada no GitHub.

Escrito em C# com .NET 10, com executáveis independentes para Windows e Linux. **Não é necessário instalar .NET para usar as releases.**

## Instalação

Você precisa do **Git 2.43 ou superior** disponível no terminal:

```sh
git --version
```

Baixe o arquivo do seu sistema na página de [releases](https://github.com/FelippeSalvoDev/Gitinx/releases). Os pacotes publicados são:

| Sistema | Arquivo | Pasta de instalação padrão |
| --- | --- | --- |
| Windows x64 | `gnx-win-x64.zip` | `%LOCALAPPDATA%\Gitinx\bin` |
| Linux x64 | `gnx-linux-x64.tar.gz` | `~/.local/bin` |

O pacote Linux usa glibc. Distribuições com musl, como Alpine, e arquiteturas ARM não são atendidas pelos pacotes atuais. Em instalações Linux mínimas, podem ser necessárias [bibliotecas nativas do sistema](https://learn.microsoft.com/en-us/dotnet/core/install/linux-scripted-manual#dependencies), mesmo com o runtime .NET incluído no executável.

### Windows

Abra o PowerShell na pasta do download e execute:

```powershell
Expand-Archive -LiteralPath .\gnx-win-x64.zip -DestinationPath .\gitinx
.\gitinx\gnx.exe install
```

A instalação copia o executável para a pasta do usuário e adiciona essa pasta ao `PATH` do usuário. Não exige executar como administrador.

### Linux

Na pasta do download, execute:

```sh
mkdir -p gitinx
tar -xzf gnx-linux-x64.tar.gz -C gitinx
./gitinx/gnx install
```

A instalação copia o executável para `~/.local/bin` e configura o `PATH` no arquivo do shell identificado por `SHELL`: `.bashrc` para Bash, `.zshrc` para Zsh, `fish/conf.d/gitinx.fish` para Fish ou `.profile` para sh, dash e ksh. Os diretórios personalizados por `ZDOTDIR` e `XDG_CONFIG_HOME` são respeitados quando definidos com caminhos absolutos. Execute como seu usuário, sem `sudo`.

### Depois de instalar

Feche e abra o terminal. Você pode executar o comando de qualquer pasta:

```sh
gnx --version
gnx --help
```

Para escolher outra pasta ou configurar o `PATH` manualmente, use as opções de `install` no executável extraído. Exemplo no Linux:

```sh
./gitinx/gnx install --directory "$HOME/ferramentas/gitinx" --no-path
```

No Windows, as mesmas opções estão disponíveis em `.\gitinx\gnx.exe install`. Com `--no-path`, adicione a pasta escolhida ao `PATH` manualmente. Você também pode executar o binário extraído diretamente, sem instalar.

## Uso

### Cadastrar e escolher perfis

O nome do perfil é um apelido que você escolhe. Ele não precisa ser seu nome de usuário no GitHub.

```sh
gnx add pessoal --name "Felippe Salvo" --email "felippe@example.com"
gnx add trabalho --name "Felippe Salvo" --email "felippe@empresa.example"
gnx list
gnx use pessoal
gnx status
```

Os nomes dos perfis não diferenciam maiúsculas de minúsculas. Eles devem ter de 1 a 64 caracteres, começar com uma letra ou número e conter apenas letras ASCII (`a-z`, `A-Z`), números, `.`, `-` ou `_`.

Para associar os commits à conta correta no GitHub, use um e-mail vinculado àquela conta ou o endereço `noreply` fornecido pelo GitHub. Consulte [como configurar o e-mail dos commits](https://docs.github.com/en/account-and-profile/how-tos/email-preferences/setting-your-commit-email-address).

### Escopo global e local

Por padrão, `use` altera a configuração global do seu usuário. Os dois comandos abaixo têm o mesmo efeito:

```sh
gnx use pessoal
gnx use pessoal --global
```

Para aplicar um perfil apenas ao repositório atual, execute dentro dele ou de uma de suas subpastas:

```sh
gnx use trabalho --local
gnx status
```

Uma configuração local tem prioridade sobre a global. Por isso, executar `gnx use pessoal` dentro desse repositório muda o padrão global, mas ele continua usando o perfil local `trabalho`. Para trocar a autoria desse repositório, use `gnx use pessoal --local`.

O Gitinx avisa quando outra configuração ou variável de ambiente tem prioridade sobre o perfil aplicado. `gnx status` mostra o nome e o e-mail em vigor, a origem de cada valor e os perfis correspondentes. Isso inclui valores definidos por `GIT_AUTHOR_NAME`, `GIT_AUTHOR_EMAIL` e, na ausência de e-mail configurado, `EMAIL`.

### Remover ou alterar um perfil

```sh
gnx remove trabalho
```

Remover um perfil apaga apenas o cadastro no Gitinx: os valores já aplicados ao Git continuam configurados. Para alterar um cadastro, remova o perfil, cadastre-o novamente com os novos dados e aplique-o com `use` no escopo desejado.

### Referência dos comandos

| Comando | Função |
| --- | --- |
| `gnx add <perfil> --name <nome> --email <email>` | Cadastra um perfil. |
| `gnx list` | Lista os perfis cadastrados. |
| `gnx use <perfil> [--global \| --local]` | Aplica o perfil; o padrão é global. |
| `gnx status` | Consulta a autoria em vigor e suas origens. |
| `gnx remove <perfil>` | Remove um cadastro. |
| `gnx install [--directory <pasta>] [--no-path]` | Instala o executável independente para o usuário. |
| `gnx --version` | Mostra a versão instalada. |
| `gnx --help` | Exibe a ajuda. |

Use `gnx <comando> --help` para consultar as opções de cada comando. `status` retorna código de saída `1` quando o nome ou o e-mail estão ausentes ou vazios.

## Armazenamento dos perfis

Os cadastros ficam em um arquivo JSON no seu computador:

| Ambiente | Arquivo |
| --- | --- |
| Windows | `%APPDATA%\Gitinx\profiles.json` |
| Linux com `XDG_CONFIG_HOME` absoluto | `$XDG_CONFIG_HOME/gitinx/profiles.json` |
| Linux sem `XDG_CONFIG_HOME` válido | `~/.config/gitinx/profiles.json` |

Para usar outra pasta, defina `GNX_CONFIG_DIR` com um caminho absoluto. O arquivo será `<GNX_CONFIG_DIR>/profiles.json`. Essa variável muda o armazenamento dos perfis; a localização da configuração do Git continua sendo definida pelo próprio Git.

Os perfis contêm apelido, nome e e-mail. O Gitinx não armazena senhas ou tokens de acesso.

## Atualização e remoção

Para atualizar, baixe e extraia uma nova release e execute `install` a partir do novo executável. Se você escolheu outra pasta na instalação anterior, informe a mesma pasta com `--directory`. Os perfis cadastrados são preservados.

Não há comando de desinstalação. Para remover o Gitinx:

1. Apague somente o executável instalado (`gnx.exe` ou `gnx`).
2. No Windows, remova a entrada da pasta do Gitinx do `PATH` do usuário. No Linux, remova o bloco iniciado por `# Gitinx PATH` no arquivo do shell indicado pela instalação; no Fish, o arquivo dedicado é `gitinx.fish`.
3. Se quiser apagar os cadastros, apague `profiles.json` na pasta de configuração dos perfis.

A remoção do programa não desfaz a autoria configurada no Git.

## Integridade e avisos do sistema

As releases incluem `SHA256SUMS.txt`. Baixe-o junto com o pacote para conferir a integridade antes de extrair e executar.

No PowerShell, calcule o hash e compare com a linha correspondente no arquivo:

```powershell
Get-FileHash -LiteralPath .\gnx-win-x64.zip -Algorithm SHA256
Get-Content -LiteralPath .\SHA256SUMS.txt
```

No Linux, execute na pasta dos downloads. A opção `--ignore-missing` permite verificar apenas o pacote baixado:

```sh
sha256sum --ignore-missing --check SHA256SUMS.txt
```

Os executáveis atuais não possuem assinatura digital. O Windows pode mostrar avisos do SmartScreen ou bloquear a execução pelo Smart App Control, conforme as políticas e a reputação do arquivo. Os checksums não substituem uma assinatura nem garantem a ausência de alertas. Consulte a [documentação da Microsoft sobre reputação e assinatura](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/smartscreen-reputation).

## Desenvolvimento

Para compilar ou contribuir, instale o SDK .NET 10 compatível com [global.json](global.json) e o Git 2.43 ou superior.

```sh
git clone https://github.com/FelippeSalvoDev/Gitinx.git
cd Gitinx
dotnet restore Gitinx.slnx --locked-mode
dotnet build Gitinx.slnx -c Release --no-restore
dotnet test Gitinx.slnx -c Release --no-build
dotnet format Gitinx.slnx --verify-no-changes --no-restore
```

Para executar a partir do código:

```sh
dotnet run --project Gitinx.Cli -- --help
```

O comando `install` exige um executável independente; ele não funciona com `dotnet run`. Para gerar os executáveis independentes localmente:

```sh
dotnet publish Gitinx.Cli -c Release -p:PublishProfile=Standalone -r win-x64
dotnet publish Gitinx.Cli -c Release -p:PublishProfile=Standalone -r linux-x64
```

Os executáveis ficam em `artifacts/publish/<runtime>/`. A CLI está em [Gitinx.Cli](Gitinx.Cli/) e os testes em [tests/Gitinx.Cli.Tests](tests/Gitinx.Cli.Tests/).

A [CI](.github/workflows/ci.yml) verifica formatação, compilação, testes e instalação em Windows e Linux. No Linux, também verifica a execução em um container sem .NET instalado.

A [publicação de releases](.github/workflows/release.yml) é disparada por tags `v<versão>`. A tag deve corresponder à versão de [Gitinx.Cli.csproj](Gitinx.Cli/Gitinx.Cli.csproj) e apontar para um commit que já esteja na `main`. Após a CI concluir, são publicados os pacotes de Windows e Linux, os checksums SHA-256 e as notas da release.
