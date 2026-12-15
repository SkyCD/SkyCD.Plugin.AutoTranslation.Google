using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.AutoTranslation.Google.Exceptions;
using SkyCD.Plugin.AutoTranslation.Google.Translation;

namespace SkyCD.Plugin.AutoTranslation.Google.Configuration;

internal static class TranslationProviderTest
{
    public static async Task<string> RunAsync(IReadOnlyDictionary<string, string?> settings,
        CancellationToken cancellationToken, HttpClient? client = null)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var backend = TranslationBackend.FromSettings(settings);
        if (backend.ApiKeySetting is { } key && string.IsNullOrWhiteSpace(settings.GetValueOrDefault(key)))
        {
            return TranslationSettingsText.TestMissingKey;
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        var testToken = timeout.Token;
        try
        {
            var translator = new TranslationClient(client);
            await translator.TranslateAsync(settings, ["Hello world"], null, "de", testToken).ConfigureAwait(false);
            return TranslationSettingsText.TestSucceeded;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return TranslationSettingsText.TestTimeout;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Provider exceptions and response bodies can contain credentials: only the
            // machine-readable failure kind reaches the user, never the underlying detail.
            var cause = exception is TranslationRequestException { InnerException: { } inner } ? inner : exception;
            return cause switch
            {
                HttpRequestException
                {
                    StatusCode: HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized
                        or HttpStatusCode.Forbidden or HttpStatusCode.UnprocessableEntity
                } => TranslationSettingsText.TestRejected,
                HttpRequestException { StatusCode: HttpStatusCode.TooManyRequests or (HttpStatusCode)456 } =>
                    TranslationSettingsText.TestQuota,
                HttpRequestException { StatusCode: null } => TranslationSettingsText.TestNetwork,
                OperationCanceledException => TranslationSettingsText.TestTimeout,
                _ => TranslationSettingsText.TestFailed
            };
        }
    }
}
