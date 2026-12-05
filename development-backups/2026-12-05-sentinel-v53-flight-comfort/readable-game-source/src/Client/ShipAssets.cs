using Godot;
using System.Text.Json;
using System.Text.Json.Serialization;

public sealed class ShipAssetInfo
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("faction")] public string Faction { get; set; } = "";
    [JsonPropertyName("role")] public string Role { get; set; } = "";
    [JsonPropertyName("length_m")] public float Length { get; set; }
    [JsonPropertyName("priority")] public bool Priority { get; set; }
    [JsonPropertyName("resource")] public string Resource { get; set; } = "";
    [JsonPropertyName("paint_mask_resource")] public string PaintMask { get; set; } = "";
    [JsonPropertyName("status")] public string Status { get; set; } = "";
    [JsonPropertyName("visual_revision")] public string VisualRevision { get; set; } = "";
    [JsonPropertyName("turret_count")] public int ExpectedTurretCount { get; set; } = 5;
    [JsonPropertyName("triangle_counts")] public Dictionary<string,int> Triangles { get; set; } = new();
}
public sealed class ShipAssetCatalog
{
    [JsonPropertyName("ships")] public ShipAssetInfo[] Ships { get; set; } = Array.Empty<ShipAssetInfo>();
    [JsonPropertyName("factions")] public Dictionary<string,string[]> Palettes { get; set; } = new();
    public static ShipAssetCatalog Load() => JsonSerializer.Deserialize<ShipAssetCatalog>(Godot.FileAccess.GetFileAsString("res://assets/ships/catalog.json")) ?? throw new InvalidDataException("Missing visual asset catalogue.");
}
