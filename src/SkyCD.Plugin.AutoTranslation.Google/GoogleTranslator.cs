using SkyCD.SDK.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.AutoTranslation.Google.Configuration;
using SkyCD.Plugin.AutoTranslation.Google.Translation;
using SkyCD.Resource.Icons.Lobe;
using SkyCD.SDK.Capabilities.AutoTranslation;
using SkyCD.SDK.Capabilities.Configuration;

namespace SkyCD.Plugin.AutoTranslation.Google;

internal sealed class GoogleTranslator : IAutomaticTranslatorCapability, IPluginConfigurationCapability,
    IPluginSettingsConsumer
{
    private readonly ITranslationService translations;
    private readonly TranslationSettingsEditor editor;
    private readonly TranslationClient client = new();
    private volatile IReadOnlyDictionary<string, string?> settings =
        new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

    public GoogleTranslator(ITranslationService translations)
    {
        this.translations = translations;
        translations.RegisterCatalog(TranslationSettingsText.Catalogs);
        editor = new TranslationSettingsEditor(translations.Get);
        Icon = LoadIcon("google");
        Methods = TranslationBackend.All.Select(backend => new AutomaticTranslationMethod(backend.Id, backend.Name)).ToArray();
    }

    public string Name => "Google Translate";
    public byte[] Icon { get; }
    public IReadOnlyList<AutomaticTranslationMethod> Methods { get; }

    public void ApplySettings(IReadOnlyDictionary<string, string?> settings) =>
        this.settings = new Dictionary<string, string?>(settings, StringComparer.OrdinalIgnoreCase);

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

    public IReadOnlyList<PluginConfigurationDescriptor> Configurations
    {
        get
        {
            const string groupKey = "window.options.auto_translators";
            var group = translations.Get(groupKey);
            return [new("auto-translator", Name, group == groupKey ? "Auto Translators" : group)];
        }
    }

    public Task<PluginConfigurationPage> CreatePageAsync(PluginConfigurationRequest request,
        CancellationToken cancellationToken = default) =>
        editor.CreatePageAsync(request.CurrentSettings, cancellationToken);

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
