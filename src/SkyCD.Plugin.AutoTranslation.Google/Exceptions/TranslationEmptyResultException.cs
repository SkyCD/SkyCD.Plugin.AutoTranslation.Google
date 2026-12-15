namespace SkyCD.Plugin.AutoTranslation.Google.Exceptions;

internal sealed class TranslationEmptyResultException()
    : TranslationRequestException("the service returned an empty result");
