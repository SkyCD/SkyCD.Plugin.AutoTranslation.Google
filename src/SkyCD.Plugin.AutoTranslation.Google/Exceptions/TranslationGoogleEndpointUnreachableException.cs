using System;

namespace SkyCD.Plugin.AutoTranslation.Google.Exceptions;

internal sealed class TranslationGoogleEndpointUnreachableException(Exception innerException)
    : TranslationRequestException("the unofficial Google Translate endpoint could not be reached; check the network connection", innerException);
