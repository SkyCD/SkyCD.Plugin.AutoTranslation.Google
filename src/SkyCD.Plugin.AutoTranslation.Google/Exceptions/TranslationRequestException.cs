using System;

namespace SkyCD.Plugin.AutoTranslation.Google.Exceptions;

internal abstract class TranslationRequestException(string reason, Exception? inner = null)
    : InvalidOperationException($"Translation failed: {reason}", inner);
