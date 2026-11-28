using System.Text.Json.Serialization;

namespace Gitinx.Cli.Profiles;

internal sealed record ProfileDocument(
    [property: JsonRequired] int Version,
    [property: JsonRequired] List<Profile> Profiles);

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = true,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    AllowDuplicateProperties = false)]
[JsonSerializable(typeof(ProfileDocument))]
internal partial class ProfileJsonContext : JsonSerializerContext
{
}
