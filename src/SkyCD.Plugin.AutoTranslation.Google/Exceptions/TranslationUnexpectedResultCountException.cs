namespace SkyCD.Plugin.AutoTranslation.Google.Exceptions;

internal sealed class TranslationUnexpectedResultCountException()
    : TranslationRequestException("the service returned an unexpected number of results");
