namespace Gitinx.Cli.Git;

internal sealed record GitConfigValue(string Value, string Scope, string Origin);

internal sealed record GitIdentity(GitConfigValue? Name, GitConfigValue? Email)
{
    public bool IsComplete => !string.IsNullOrWhiteSpace(Name?.Value) && !string.IsNullOrWhiteSpace(Email?.Value);
}
