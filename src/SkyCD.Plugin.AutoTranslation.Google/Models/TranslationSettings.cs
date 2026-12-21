using System.Collections.Generic;
using System.Text.Json.Serialization;
using SkyCD.SDK.Database.Collections;

namespace SkyCD.Plugin.AutoTranslation.Google.Models;

internal sealed record TranslationSettings : IModel<string>
{
    public string Id => "settings";
    public string Backend { get; init; } = "google";
    [JsonPropertyName("google.apiKey")]
    public string? ApiKey { get; init; }

    public IReadOnlyDictionary<string, string?> ToDictionary() => new Dictionary<string, string?>
    {
        ["backend"] = Backend,
        ["google.apiKey"] = ApiKey,
    };

    public static TranslationSettings From(IReadOnlyDictionary<string, string?> settings) => new()
    {
        Backend = settings.GetValueOrDefault("backend") ?? "google",
        ApiKey = settings.GetValueOrDefault("google.apiKey"),
    };
}
