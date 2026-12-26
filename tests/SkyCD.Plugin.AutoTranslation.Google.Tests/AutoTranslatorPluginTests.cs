using SkyCD.SDK.Localization;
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
using Avalonia.Media;
using Avalonia.Styling;
using SkyCD.Plugin.AutoTranslation.Google.Views;
using SkyCD.SDK.Localization.AutomaticTranslation;
using SkyCD.SDK.UI.Configuration;
using SkyCD.TestSupport;
using SkyCD.Plugin.AutoTranslation.Google.Models;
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
        var cloud = Assert.Single(translator.Methods, method => method.Id == "google");
        Assert.NotEmpty(cloud.Icon);
        Assert.False(translator.Icon.SequenceEqual(cloud.Icon));
        var web = Assert.Single(translator.Methods, method => method.Id == TranslationBackend.GoogleWebId);
        Assert.Empty(web.Icon);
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

    [AvaloniaTheory]
    [InlineData("google")]
    [InlineData("googlecloud")]
    public void BackendItemDisplaysPluginArtwork(string brand)
    {
        var backend = TranslationBackend.All.First(backend => backend.Brand == brand);
        var item = new TranslationBackendItem { DataContext = backend };
        var scope = new ThemeVariantScope { RequestedThemeVariant = ThemeVariant.Light, Child = item };
        var window = new Window { Content = scope };
        window.Show();
        try
        {
            var icon = Assert.IsType<ProviderBrandIcon>(item.FindControl<ContentControl>("Icon")?.Content);
            var light = Assert.IsAssignableFrom<DrawingImage>(icon.Source);

            scope.RequestedThemeVariant = ThemeVariant.Dark;
            Assert.Same(light, icon.Source);
        }
        finally
        {
            window.Close();
        }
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
