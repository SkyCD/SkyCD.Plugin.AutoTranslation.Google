using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Themes.Simple;

[assembly: AvaloniaTestApplication(typeof(SkyCD.Plugin.AutoTranslation.Google.Tests.TestAppBuilder))]

namespace SkyCD.Plugin.AutoTranslation.Google.Tests;

public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<TestApplication>().UseHeadless(new AvaloniaHeadlessPlatformOptions());

    private sealed class TestApplication : Application
    {
        public override void Initialize() => Styles.Add(new SimpleTheme());
    }
}
