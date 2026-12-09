using System.Text.Json;
using System.Text.Json.Serialization;
using Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Infrastructure.Database
{
    // Stores a complex object as one JSON text column (Appearance and the published snapshot): always read and written whole, never queried by content.
    internal static class JsonConversions
    {
        // Enums as text, so the stored JSON stays readable and survives enum reordering.
        private static readonly JsonSerializerOptions Options = new()
        {
            Converters = { new JsonStringEnumConverter() }
        };

        public static readonly ValueConverter<Appearance, string> AppearanceConverter =
            new(v => ToJson(v), v => AppearanceFromJson(v));

        public static readonly ValueConverter<VersionSnapshot, string> SnapshotConverter =
            new(v => ToJson(v), v => SnapshotFromJson(v));

        private static string ToJson<T>(T value) => JsonSerializer.Serialize(value, Options);

        public static readonly ValueConverter<IReadOnlyDictionary<Guid, Guid>, string> CorrectAnswersConverter =
            new(v => ToJson(v), v => CorrectAnswersFromJson(v));

        // A missing or empty value falls back to Appearance.Empty.
        private static Appearance AppearanceFromJson(string json) =>
            JsonSerializer.Deserialize<Appearance>(json, Options) ?? Appearance.Empty;

        // Snapshots are immutable and written in full, so never null.
        private static VersionSnapshot SnapshotFromJson(string json) =>
            JsonSerializer.Deserialize<VersionSnapshot>(json, Options)!;

        private static IReadOnlyDictionary<Guid, Guid> CorrectAnswersFromJson(string json) =>
            JsonSerializer.Deserialize<Dictionary<Guid, Guid>>(json, Options) ?? new Dictionary<Guid, Guid>();
    }
}