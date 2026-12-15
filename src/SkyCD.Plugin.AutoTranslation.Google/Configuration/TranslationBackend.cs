using System;
using System.Collections.Generic;
using System.Linq;
using IconPacks.Avalonia.Lucide;

namespace SkyCD.Plugin.AutoTranslation.Google.Configuration;

internal sealed record TranslationBackend(string Id, string Name, PackIconLucideKind Icon, string Setup,
    string? ApiKeySetting = null, string? SetupKey = null, string? SetupUrl = null, string? SetupLinkKey = null,
    string? Brand = null)
{
    public const string Setting = "backend";
    public const string GoogleWebId = "google-web";

    public static IReadOnlyList<TranslationBackend> All { get; } =
    [
        new("google", "Google Cloud Translation", PackIconLucideKind.Cloud,
            "", "google.apiKey", TranslationSettingsText.GoogleSetup,
            "https://console.cloud.google.com/apis/credentials", TranslationSettingsText.GoogleSetupLink,
            Brand: "googlecloud"),
        new(GoogleWebId, "Google Translate (unofficial, no key)", PackIconLucideKind.Globe,
            "", SetupKey: TranslationSettingsText.GoogleWebSetup, Brand: "google")
    ];

    public static TranslationBackend FromSettings(IReadOnlyDictionary<string, string?> settings) =>
        All.FirstOrDefault(backend => backend.Id == settings.GetValueOrDefault(Setting)) ?? All[0];
}
