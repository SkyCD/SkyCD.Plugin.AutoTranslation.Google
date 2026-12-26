using SkyCD.SDK.Database.PluginData;
using SkyCD.SDK.Localization;
using SkyCD.SDK.UI;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.AutoTranslation.Google.Configuration;
using SkyCD.Plugin.AutoTranslation.Google.Translation;
using SkyCD.Resource.Icons.Lobe;
using SkyCD.SDK.Localization.AutomaticTranslation;
using SkyCD.SDK.UI.Configuration;
using SkyCD.Plugin.AutoTranslation.Google.Models;

namespace SkyCD.Plugin.AutoTranslation.Google;

internal sealed class GoogleTranslator : IAutomaticTranslatorCapability, IPluginConfigurationCapability,
    IDisposable
{
    private readonly ITranslationService translations;
    private readonly TranslationSettingsEditor editor;
    private readonly IPluginSettingsCollection<TranslationSettings, string> storedSettings;
    private readonly TranslationClient client = new();
    private volatile IReadOnlyDictionary<string, string?> settings =
        new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

    public GoogleTranslator(ITranslationService translations, IPluginDatabaseService database, IUserInterfaceService? userInterface = null)
    {
        this.translations = translations;
        translations.RegisterCatalog(TranslationSettingsText.Catalogs);
        editor = new TranslationSettingsEditor(translations.Get);
        storedSettings = database.GetSettingsCollection<TranslationSettings, string>();
        OnSettingsChanged(this, storedSettings.Get());
        storedSettings.Changed += OnSettingsChanged;
        const string groupKey = "window.options.auto_translators";
        var group = translations.Get(groupKey);
        ConfigurationPages = new Dictionary<string, IPluginConfigurationPage>
        {
            ["auto-translator"] = new TranslationOptionsPage(Name, group == groupKey ? "Auto Translators" : group,
                editor, storedSettings, userInterface)
        };
        Icon = LoadIcon("google");
        Methods = TranslationBackend.All.Select(backend => new AutomaticTranslationMethod(backend.Id, backend.Name)
        {
            Icon = backend.Brand is { } brand && brand != "google" ? LoadIcon(brand) : []
        }).ToArray();
    }

    public string Name => "Google Translate";
    public byte[] Icon { get; }
    public IReadOnlyList<AutomaticTranslationMethod> Methods { get; }

    private void OnSettingsChanged(object? sender, TranslationSettings value) => settings = value.ToDictionary();

    public void Dispose() => storedSettings.Changed -= OnSettingsChanged;

    public IReadOnlyList<string> ConfiguredMethodIds
    {
        get
        {
            var current = settings;
            return TranslationBackend.All.Where(backend => backend.ApiKeySetting is not { } key ||
                    !string.IsNullOrWhiteSpace(current.GetValueOrDefault(key)))
                .Select(backend => backend.Id).ToArray();
        }
    }

    public IReadOnlyDictionary<string, IPluginConfigurationPage> ConfigurationPages { get; }

    public async Task<string> TranslateAsync(string methodId, string text, string? langFrom, string langTo,
        CancellationToken cancellationToken = default)
    {
        var backend = GetBackend(methodId);
        var results = await client.TranslateAsync(settings, [text], langFrom, langTo, cancellationToken, backend)
            .ConfigureAwait(false);
        return results[0];
    }

    private TranslationBackend GetBackend(string methodId) => TranslationBackend.All.FirstOrDefault(backend => backend.Id == methodId)
        ?? throw new ArgumentOutOfRangeException(nameof(methodId), methodId, "Unknown translation method.");

    private static byte[] LoadIcon(string brand)
    {
        using var stream = LobeIcons.Open($"svg/{brand}.svg");
        if (stream is null)
        {
            return [];
        }

        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }
}
