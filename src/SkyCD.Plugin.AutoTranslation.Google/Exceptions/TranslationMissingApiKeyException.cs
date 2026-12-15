namespace SkyCD.Plugin.AutoTranslation.Google.Exceptions;

internal sealed class TranslationMissingApiKeyException(string provider)
    : TranslationRequestException($"enter an API key for {provider} in Options → Translations");
