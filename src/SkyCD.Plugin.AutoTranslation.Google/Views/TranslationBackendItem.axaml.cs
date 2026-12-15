using System;
using Avalonia.Controls;
using Avalonia.Layout;
using IconPacks.Avalonia;
using SkyCD.Plugin.AutoTranslation.Google.Configuration;
using SkyCD.UI.Icons;

namespace SkyCD.Plugin.AutoTranslation.Google.Views;

internal sealed partial class TranslationBackendItem : UserControl
{
    public TranslationBackendItem() => InitializeComponent();

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (DataContext is not TranslationBackend backend)
        {
            Icon.Content = null;
            BackendName.Text = null;
            return;
        }

        Icon.Content = ProviderBrandIcons.TryCreate(backend.Brand) is not null
            ? new ProviderBrandIcon { Brand = backend.Brand }
            : new PackIconControl { Kind = backend.Icon, VerticalAlignment = VerticalAlignment.Center };
        BackendName.Text = backend.Name;
    }
}
