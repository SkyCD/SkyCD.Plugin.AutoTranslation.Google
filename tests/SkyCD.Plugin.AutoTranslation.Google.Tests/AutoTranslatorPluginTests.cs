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
        var translator = new GoogleTranslator(translations);
        var settingsConsumer = Assert.IsAssignableFrom<IPluginSettingsConsumer>(translator);
        var options = Assert.IsAssignableFrom<IPluginConfigurationCapability>(translator);
        var page = Assert.Single(options.Configurations);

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
        Assert.DoesNotContain(methodIds[0], translator.GetConfiguredMethodIds());
        using var draft = await options.CreatePageAsync(new PluginConfigurationRequest
        {
            ConfigurationId = page.ConfigurationId,
            CurrentSettings = settings
        });
        Assert.IsAssignableFrom<Control>(draft.Content);

        var accepted = await draft.AcceptAsync();
        Assert.True(accepted.Success);
        Assert.Equal(methodIds[^1], accepted.Settings["backend"]);
        Assert.Equal("test-key", accepted.Settings[$"{methodIds[0]}.apiKey"]);
        Assert.DoesNotContain(methodIds[0], translator.GetConfiguredMethodIds());

        settingsConsumer.ApplySettings(accepted.Settings);
        Assert.Contains(methodIds[0], translator.GetConfiguredMethodIds());

        settingsConsumer.ApplySettings(new Dictionary<string, string?>());
        Assert.DoesNotContain(methodIds[0], translator.GetConfiguredMethodIds());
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
