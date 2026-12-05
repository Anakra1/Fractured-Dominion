using Godot;
using System.Text.Json;

public sealed record EnvironmentProfile(string Id,string Name,string Texture,float Exposure,string Fill);
public sealed record EnvironmentProfiles(string Default,EnvironmentProfile[] Profiles)
{
    public static EnvironmentProfiles Load()=>JsonSerializer.Deserialize<EnvironmentProfiles>(Godot.FileAccess.GetFileAsString("res://data/environment_profiles.json"),new JsonSerializerOptions {PropertyNameCaseInsensitive=true})??throw new InvalidDataException("Missing environment profiles.");
}
