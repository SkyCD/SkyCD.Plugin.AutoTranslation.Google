using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.AutoTranslation.Google.Configuration;
using SkyCD.Plugin.AutoTranslation.Google.Exceptions;
using SkyCD.Plugin.AutoTranslation.Google.Parsing;

namespace SkyCD.Plugin.AutoTranslation.Google.Translation;

internal sealed class TranslationClient(HttpClient? httpClient = null)
{
    private const int BatchLimit = 25;
    private const int GoogleBodyLimit = 100_000;
    private const int GoogleWebValueLimit = 4_000;
    private const int GoogleWebAttempts = 3;

    private static readonly TimeSpan GoogleWebRetryDelay = TimeSpan.FromMilliseconds(400);

    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(20) };
    private readonly HttpClient client = httpClient ?? Client;

    public async Task<IReadOnlyList<string>> TranslateAsync(IReadOnlyDictionary<string, string?> current,
        IReadOnlyList<string> values, string? sourceLanguage, string language, CancellationToken cancellationToken,
        TranslationBackend? backend = null)
    {
        if (values.Count == 0)
        {
            return [];
        }

        var selected = backend ?? TranslationBackend.FromSettings(current);
        var key = selected.ApiKeySetting is { } keySetting
            ? current.GetValueOrDefault(keySetting)?.Trim() ?? string.Empty
            : string.Empty;
        if (selected.ApiKeySetting is not null && string.IsNullOrWhiteSpace(key))
        {
            throw new TranslationMissingApiKeyException(selected.Name);
        }

        var translated = new List<string>(values.Count);
        foreach (var batch in GetBatches(values, selected, sourceLanguage, language))
        {
            if (selected.Id == TranslationBackend.GoogleWebId)
            {
                translated.Add(await TranslateWebAsync(batch[0], sourceLanguage, language, cancellationToken).ConfigureAwait(false));
                continue;
            }

            using var request = CreateRequest(batch, sourceLanguage, language, key);
            try
            {
                using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                {
                    var errorBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                    if (TranslationProviderErrorClassifier.IsUnsupportedTargetLanguage(response.StatusCode, errorBody))
                    {
                        throw new TranslationUnsupportedTargetLanguageException();
                    }
                }

                response.EnsureSuccessStatusCode();
                using var result = await response.Content.ReadFromJsonAsync<JsonDocument>(
                    cancellationToken: cancellationToken).ConfigureAwait(false);
                var root = result!.RootElement;
                var items = root.GetProperty("data").GetProperty("translations");
                if (items.GetArrayLength() != batch.Length)
                {
                    throw new TranslationUnexpectedResultCountException();
                }

                foreach (var item in items.EnumerateArray())
                {
                    var value = item.GetProperty("translatedText");

                    if (value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(value.GetString()))
                    {
                        throw new TranslationEmptyResultException();
                    }

                    translated.Add(value.GetString()!);
                }
            }
            catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TranslationTimeoutException(exception);
            }
            catch (Exception exception) when (exception is HttpRequestException or JsonException or KeyNotFoundException)
            {
                throw new TranslationServiceFailureException(exception);
            }
        }

        return translated;
    }

    private static IEnumerable<string[]> GetBatches(
        IReadOnlyList<string> values, TranslationBackend backend, string? sourceLanguage, string language) =>
        backend.Id == TranslationBackend.GoogleWebId
            ? BatchWeb(values, backend.Name)
            : BatchBySize(values, backend.Name, GoogleBodyLimit,
                JsonSerializer.SerializeToUtf8Bytes(new GooglePayload([], language, sourceLanguage), JsonSerializerOptions.Web).Length,
                static value => JsonSerializer.SerializeToUtf8Bytes(value, JsonSerializerOptions.Web).Length, separatorSize: 1);

    private static IEnumerable<string[]> BatchWeb(IReadOnlyList<string> values, string backendName)
    {
        foreach (var value in values)
        {
            if (value.Length > GoogleWebValueLimit)
            {
                throw new TranslationValueSizeLimitException(backendName);
            }

            yield return [value];
        }
    }

    private static IEnumerable<string[]> BatchBySize(
        IReadOnlyList<string> values, string backendName, int limit, int baseSize,
        Func<string, int> measure, int separatorSize = 0)
    {
        var batch = new List<string>(BatchLimit);
        var size = baseSize;
        foreach (var value in values)
        {
            var valueSize = measure(value);
            if (valueSize > limit - baseSize)
            {
                throw new TranslationValueSizeLimitException(backendName);
            }

            var separator = batch.Count > 0 ? separatorSize : 0;
            if (batch.Count == BatchLimit || valueSize > limit - size - separator)
            {
                yield return batch.ToArray();
                batch.Clear();
                size = baseSize;
                separator = 0;
            }

            batch.Add(value);
            size += valueSize + separator;
        }

        if (batch.Count > 0) yield return batch.ToArray();
    }

    private async Task<string> TranslateWebAsync(string value, string? sourceLanguage, string language, CancellationToken cancellationToken)
    {
        var uri = "https://translate.googleapis.com/translate_a/single?client=gtx&sl=" +
                  Uri.EscapeDataString(sourceLanguage ?? "auto") + "&dt=t&tl=" +
                  Uri.EscapeDataString(language) + "&q=" + Uri.EscapeDataString(value);
        for (var attempt = 1; ; attempt++)
        {
            HttpResponseMessage response;
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, uri);
                response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TranslationTimeoutException(exception);
            }
            catch (HttpRequestException exception)
            {
                throw new TranslationGoogleEndpointUnreachableException(exception);
            }

            using (response)
            {
                if (response.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable)
                {
                    if (attempt < GoogleWebAttempts)
                    {
                        await Task.Delay(GoogleWebRetryDelay * attempt, cancellationToken).ConfigureAwait(false);
                        continue;
                    }

                    throw new TranslationGoogleEndpointThrottledException(response.StatusCode);
                }

                if (!response.IsSuccessStatusCode)
                {
                    var errorBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                    if (TranslationProviderErrorClassifier.IsUnsupportedTargetLanguage(response.StatusCode, errorBody))
                    {
                        throw new TranslationUnsupportedTargetLanguageException();
                    }

                    throw new TranslationGoogleEndpointRefusedException(response.StatusCode);
                }

                return await ParseWebResponseAsync(response, value, language, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private static async Task<string> ParseWebResponseAsync(HttpResponseMessage response, string sourceText,
        string targetLanguage, CancellationToken cancellationToken)
    {
        JsonDocument? result;
        try
        {
            result = await response.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }
        catch (JsonException exception)
        {
            throw new TranslationGoogleUnexpectedResponseException(exception);
        }

        using (result)
        {
            var root = result!.RootElement;
            if (root.ValueKind != JsonValueKind.Array || root.GetArrayLength() == 0 ||
                root[0].ValueKind != JsonValueKind.Array)
            {
                throw new TranslationGoogleUnexpectedResponseException();
            }

            var translated = new StringBuilder();
            foreach (var segment in root[0].EnumerateArray())
            {
                if (segment.ValueKind == JsonValueKind.Array && segment.GetArrayLength() > 0 &&
                    segment[0].ValueKind == JsonValueKind.String)
                {
                    translated.Append(segment[0].GetString());
                }
            }

            var text = translated.ToString();
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new TranslationEmptyResultException();
            }

            if (text == sourceText && IsWebLanguagePassthrough(root, targetLanguage))
            {
                throw new TranslationUnsupportedTargetLanguageException();
            }

            return text;
        }
    }

    private static bool IsWebLanguagePassthrough(JsonElement root, string targetLanguage)
    {
        if (root.GetArrayLength() < 3 || root[2].ValueKind != JsonValueKind.String ||
            GetWebLanguage(root[2].GetString()!) == GetWebLanguage(targetLanguage))
        {
            return false;
        }

        // The keyless endpoint marks echoed segments with 5 when it bypasses translation.
        // Translated segments can also preserve names and numbers, so the text alone is insufficient.
        foreach (var segment in root[0].EnumerateArray())
        {
            if (segment.ValueKind != JsonValueKind.Array || segment.GetArrayLength() < 5 ||
                segment[4].ValueKind != JsonValueKind.Number || !segment[4].TryGetInt32(out var kind) || kind != 5)
            {
                return false;
            }
        }

        return true;
    }

    private static string GetWebLanguage(string code) => code.Split('-')[0].ToLowerInvariant() switch
    {
        "iw" => "he",
        "in" => "id",
        "ji" => "yi",
        var language => language
    };

    private sealed record GooglePayload(string[] Q, string Target,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Source, string Format = "text");
    private static HttpRequestMessage CreateRequest(string[] batch,
        string? sourceLanguage, string language, string key)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "https://translation.googleapis.com/language/translate/v2");
        request.Headers.Add("x-goog-api-key", key);
        request.Content = JsonContent.Create(new GooglePayload(batch, language, sourceLanguage), options: JsonSerializerOptions.Web);
        return request;
    }
}
