using System.Net;
using System.Net.Http;

namespace SkyCD.Plugin.AutoTranslation.Google.Exceptions;

internal sealed class TranslationGoogleEndpointThrottledException(HttpStatusCode statusCode)
    : TranslationRequestException("the unofficial Google Translate endpoint is throttling requests; try again later",
        new HttpRequestException("The endpoint is throttling requests.", null, statusCode));
