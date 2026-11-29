namespace Gitinx.Cli.Tests.Support;

internal sealed class UnixFactAttribute : FactAttribute
{
    public UnixFactAttribute()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip = "Este teste verifica permissões ou links simbólicos em sistemas Unix.";
        }
    }
}
