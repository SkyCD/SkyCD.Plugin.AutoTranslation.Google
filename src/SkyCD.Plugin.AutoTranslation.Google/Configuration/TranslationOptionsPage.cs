using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.AutoTranslation.Google.Models;
using SkyCD.SDK.Capabilities.Configuration;
using SkyCD.SDK.Collections;
using SkyCD.SDK.Services;

namespace SkyCD.Plugin.AutoTranslation.Google.Configuration;

internal sealed class TranslationOptionsPage(string title, string group, TranslationSettingsEditor editor,
    IPluginSettingsCollection<TranslationSettings, string> storage, IUserInterfaceService? userInterface) : IPluginConfigurationPage
{
    public string Title => title;
    public string Group => group;
    public Task OpenAsync(CancellationToken cancellationToken = default) =>
        userInterface?.AvailableConfigurationPages.TryGetValue("plugin:skycd.autotranslation.google/auto-translator", out var page) == true
            ? page.OpenAsync(cancellationToken) : Task.CompletedTask;

    public Task<IPluginConfigurationPageInstance> CreatePageAsync(CancellationToken cancellationToken = default) =>
        editor.CreatePageAsync(storage, cancellationToken);
}
