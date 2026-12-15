using System;

namespace SkyCD.Plugin.AutoTranslation.Google.Exceptions;

internal sealed class TranslationServiceFailureException(Exception innerException)
    : TranslationRequestException("the service request did not complete successfully", innerException);
