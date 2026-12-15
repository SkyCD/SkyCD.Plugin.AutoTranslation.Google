using System.Net;
using System.Net.Http;

namespace SkyCD.Plugin.AutoTranslation.Google.Exceptions;

internal sealed class TranslationGoogleEndpointRefusedException(HttpStatusCode statusCode)
    : TranslationRequestException("the unofficial Google Translate endpoint refused the request; it may be blocked or unavailable",
        new HttpRequestException("The endpoint refused the request.", null, statusCode));
