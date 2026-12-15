using System;

namespace SkyCD.Plugin.AutoTranslation.Google.Exceptions;

internal sealed class TranslationGoogleUnexpectedResponseException(Exception? innerException = null)
    : TranslationRequestException("the unofficial Google Translate endpoint returned an unexpected response; it may have changed", innerException);
