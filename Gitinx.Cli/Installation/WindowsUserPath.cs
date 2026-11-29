using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32;

namespace Gitinx.Cli.Installation;

[SupportedOSPlatform("windows")]
internal static class WindowsUserPath
{
    public static void Configure(string diretorio)
    {
        using RegistryKey chave = Registry.CurrentUser.CreateSubKey("Environment", writable: true);
        object? valor = chave.GetValue("Path", defaultValue: null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        if (valor is not null and not string)
        {
            throw new InstallationException("O PATH do usuário tem um formato não reconhecido. Use --no-path e configure a pasta manualmente.");
        }

        string? caminhoAtual = valor as string;
        string novoCaminho = UserPath.AppendDirectory(caminhoAtual, diretorio);
        if (string.Equals(caminhoAtual, novoCaminho, StringComparison.Ordinal))
        {
            return;
        }

        RegistryValueKind tipo = valor is null ? RegistryValueKind.ExpandString : chave.GetValueKind("Path");
        if (tipo is not RegistryValueKind.String and not RegistryValueKind.ExpandString)
        {
            throw new InstallationException("O tipo do PATH do usuário não é suportado para atualização automática.");
        }

        chave.SetValue("Path", novoCaminho, tipo);
        SendMessageTimeout((nint)0xffff, 0x001a, nint.Zero, "Environment", 0x0002, 5_000, out _);
    }

    [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW", CharSet = CharSet.Unicode)]
    private static extern nint SendMessageTimeout(nint janela, uint mensagem, nint parametro, string area, uint flags, uint limite, out nint resultado);
}
