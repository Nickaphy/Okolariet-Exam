using System.Text.Json;
using System.Text.Json.Serialization;

namespace Web.Api;

// JSON settings shared by every Refit client (see Program.cs) and TokenStore.
public static class ApiJson
{
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        // Enums are sent as camelCase text (StaffRole.Admin → "admin"), as openapi.yaml expects. System.Text.Json ignores the
        // generated [EnumMember] values, and this converter wins over the generated [JsonConverter].
        // If a new enum value isn't the camelCase of its C# name, this line must change.
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };
}
