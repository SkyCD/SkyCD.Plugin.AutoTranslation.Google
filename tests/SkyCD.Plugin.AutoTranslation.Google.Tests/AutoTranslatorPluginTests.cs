using SkyCD.SDK.Services;
using SkyCD.Plugin.AutoTranslation.Google.Configuration;
using SkyCD.Plugin.AutoTranslation.Google.Exceptions;
using SkyCD.UI.Localization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using SkyCD.SDK.Capabilities.AutoTranslation;
using SkyCD.SDK.Capabilities.Configuration;
using SkyCD.TestSupport;
using SkyCD.Plugin.AutoTranslation.Google.Models;
using SkyCD.SDK.Localization;
using Xunit;

namespace SkyCD.Plugin.AutoTranslation.Google.Tests;

public sealed class AutoTranslatorPluginTests
{
    [AvaloniaFact]
    public async Task ProviderOffersItsOwnMethodsAndOptionsPage()
    {
        var methodIds = new[] { "google", "google-web" };
        var translations = new TestTranslations();
        var database = new InMemoryPluginSettingsStorage();
        var stored = database.GetSettingsCollection<TranslationSettings, string>();
        using var translator = new GoogleTranslator(translations, database);
        var options = Assert.IsAssignableFrom<IPluginConfigurationCapability>(translator);
        var page = Assert.Single(options.ConfigurationPages).Value;

        Assert.Equal("Auto Translators", page.Group);
        Assert.Equal(translator.Name, page.Title);
        Assert.Equal(methodIds, translator.Methods.Select(method => method.Id));
        Assert.NotEmpty(translator.Icon);
        var catalog = Assert.IsType<EmbeddedTranslationCatalog>(translations.Catalog);
        Assert.NotNull(catalog.GetCatalog("en"));
        var localizer = new LocalizationService();
        localizer.Register(TranslationSettingsText.Namespace, catalog.GetCatalog);
        var failure = new TranslationMissingApiKeyException(translator.Name);
        Assert.NotEqual(failure.Message,
            localizer.ForNamespace(TranslationSettingsText.Namespace)
                .Get(ExceptionTranslationKey.FromType(failure.GetType())));

        Dictionary<string, string?> settings = new()
        {
            ["backend"] = methodIds[^1],
            [$"{methodIds[0]}.apiKey"] = "test-key"
        };
        Assert.DoesNotContain(methodIds[0], translator.ConfiguredMethodIds);
        stored.Save(TranslationSettings.From(settings));
        Assert.Contains(methodIds[0], translator.ConfiguredMethodIds);
        using var draft = await page.CreatePageAsync();
        Assert.IsAssignableFrom<Control>(draft.Content);
        Assert.True(await draft.ValidateAsync());
        await draft.CommitAsync();
        var persisted = stored.Get().ToDictionary();
        Assert.Equal(methodIds[^1], persisted["backend"]);
        Assert.Equal("test-key", persisted[$"{methodIds[0]}.apiKey"]);
        Assert.Contains(methodIds[0], translator.ConfiguredMethodIds);
        stored.Save(new TranslationSettings());
        Assert.DoesNotContain(methodIds[0], translator.ConfiguredMethodIds);
    }

    private sealed class TestTranslations : ITranslationService
    {
        public IReadOnlyList<ConfiguredAutomaticTranslator> ConfiguredAutomaticTranslators => [];
        public EmbeddedTranslationCatalog? Catalog { get; private set; }
        public void RegisterCatalog(EmbeddedTranslationCatalog catalog) => Catalog = catalog;
        public Task<string> DoAutomaticTranslatationAsync(string serviceId, string text, string? langFrom, string langTo,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
