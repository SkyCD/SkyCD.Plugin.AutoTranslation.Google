using SkyCD.SDK.Localization;

namespace SkyCD.Plugin.AutoTranslation.Google.Configuration;

public static class TranslationSettingsText
{
    /// <summary>Translation namespace for this plugin, derived like the host registry derives it.</summary>
    public static readonly string Namespace = TranslationNamespace.FromAssemblyName(
        typeof(TranslationSettingsText).Assembly.GetName().Name, "skycd.autotranslation.google");

    internal static readonly EmbeddedTranslationCatalog Catalogs =
        new(typeof(TranslationSettingsText).Assembly, "SkyCD.Plugin.AutoTranslation.Google.Translations.");

    public const string Method = "window.options.method";
    public const string ApiKey = "window.options.api_key";
    public const string GoogleSetup = "window.options.google.setup";
    public const string GoogleSetupLink = "window.options.google.link";
    public const string GoogleWebSetup = "window.options.google.web";

    public const string TestProvider = "window.options.test.button";
    public const string TestUsage = "window.options.test.hint";
    public const string TestRunning = "window.options.test.action";
    public const string TestResultTitle = "dialog.test.title";
    public const string TestSucceeded = "message.test.succeeded";
    public const string TestMissingKey = "message.test.missing_key";
    public const string TestRejected = "message.test.rejected";
    public const string TestQuota = "message.test.quota";
    public const string TestNetwork = "message.test.network";
    public const string TestTimeout = "message.test.timeout";
    public const string TestFailed = "message.test.failed";
}
