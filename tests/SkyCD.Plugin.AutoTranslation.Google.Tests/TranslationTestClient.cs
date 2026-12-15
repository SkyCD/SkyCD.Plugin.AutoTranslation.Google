using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.AutoTranslation.Google.Translation;

namespace SkyCD.Plugin.AutoTranslation.Google;

internal sealed class TranslationTestClient
{
    private readonly TranslationClient client;
    private volatile IReadOnlyDictionary<string, string?> settings = new Dictionary<string, string?>();

    public TranslationTestClient(HttpClient client) => this.client = new TranslationClient(client);

    public void ApplySettings(IReadOnlyDictionary<string, string?> settings) =>
        this.settings = new Dictionary<string, string?>(settings, System.StringComparer.OrdinalIgnoreCase);

    public Task<IReadOnlyList<string>> TranslateAsync(IReadOnlyList<string> values, string language,
        CancellationToken cancellationToken) =>
        client.TranslateAsync(settings, values, null, language, cancellationToken);
}
