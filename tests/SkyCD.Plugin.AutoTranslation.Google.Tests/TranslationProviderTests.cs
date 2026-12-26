using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.AutoTranslation.Google;
using SkyCD.Plugin.AutoTranslation.Google.Configuration;
using SkyCD.Plugin.AutoTranslation.Google.Translation;
using SkyCD.Plugin.AutoTranslation.Google.Exceptions;
using Xunit;

namespace SkyCD.Plugin.AutoTranslation.Google.Tests;

public sealed class TranslationProviderTests
{
    [Theory]
    [InlineData("google", "https://translation.googleapis.com/language/translate/v2")]
    public async Task ExplicitMethodUsesItsSavedCredentials(string backend, string endpoint)
    {
        using var client = new HttpClient(new TranslationHandler(endpoint));
        var settings = new Dictionary<string, string?>
        {
            ["backend"] = "google-web",
            [$"{backend}.apiKey"] = "test-key"
        };
        var method = TranslationBackend.All.Single(candidate => candidate.Id == backend);

        var result = await new TranslationClient(httpClient: client).TranslateAsync(
            settings, ["Story"], "en", "lt", CancellationToken.None, method);

        Assert.Equal("Istorija", Assert.Single(result));
    }

    [Fact]
    public async Task KeylessWebProviderSendsAnUnauthenticatedGetAndJoinsTranslatedSegments()
    {
        using var handler = new WebEndpointHandler(request =>
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("translate.googleapis.com", request.RequestUri!.Host);
            Assert.Equal("/translate_a/single", request.RequestUri.AbsolutePath);
            var query = request.RequestUri.Query;
            Assert.Contains("client=gtx", query);
            Assert.Contains("sl=auto", query);
            Assert.Contains("dt=t", query);
            Assert.Contains("tl=lt", query);
            Assert.Contains("q=Story", query);
            Assert.False(request.Headers.Contains("x-goog-api-key"));
            Assert.False(request.Headers.Contains("Authorization"));
            return Task.FromResult(WebResponse(
                """[[["Istori","Story",null,null,10],["ja."," already",null,null,10]],null,"en"]"""));
        });
        using var client = new HttpClient(handler);
        var provider = new TranslationTestClient(client);
        provider.ApplySettings(new Dictionary<string, string?> { ["backend"] = "google-web" });

        var result = await provider.TranslateAsync(["Story"], "lt", CancellationToken.None);

        Assert.Equal("Istorija.", Assert.Single(result));
        Assert.Equal(1, handler.RequestCount);
    }

    [Fact]
    public async Task KeylessWebProviderTranslatesEachValueInOrderWithOneRequest()
    {
        using var handler = new WebEndpointHandler(request =>
        {
            var value = QueryValue(request.RequestUri!, "q");
            return Task.FromResult(WebResponse($$"""[[["{{value}} (lt)","{{value}}"]]]"""));
        });
        using var client = new HttpClient(handler);
        var provider = new TranslationTestClient(client);
        provider.ApplySettings(new Dictionary<string, string?> { ["backend"] = "google-web" });

        var translated = await provider.TranslateAsync(["Story", "Cover"], "lt", CancellationToken.None);

        Assert.Equal(["Story (lt)", "Cover (lt)"], translated);
        Assert.Equal(2, handler.RequestCount);
    }

    [Theory]
    [InlineData("zz-invalid", "en", 5, true)]
    [InlineData("en", "en", 5, false)]
    [InlineData("en-US", "en", 5, false)]
    [InlineData("lt", "en", 3, false)]
    [InlineData("he", "iw", 5, false)]
    public async Task KeylessWebProviderDistinguishesLanguagePassthroughFromValidUnchangedText(
        string targetLanguage, string detectedLanguage, int segmentKind, bool unsupported)
    {
        using var handler = new WebEndpointHandler(_ =>
            Task.FromResult(WebResponse($$"""[[["OpenAI","OpenAI",null,null,{{segmentKind}}]],null,"{{detectedLanguage}}"]""")));
        using var client = new HttpClient(handler);
        var provider = new TranslationTestClient(client);
        provider.ApplySettings(new Dictionary<string, string?> { ["backend"] = "google-web" });

        var result = provider.TranslateAsync(["OpenAI"], targetLanguage, CancellationToken.None);
        if (unsupported)
        {
            await Assert.ThrowsAsync<TranslationUnsupportedTargetLanguageException>(() => result);
        }
        else
        {
            Assert.Equal("OpenAI", Assert.Single(await result));
        }
    }

    [Fact]
    public async Task KeylessWebProviderRetriesThrottledRequests()
    {
        var attempts = 0;
        using var handler = new WebEndpointHandler(_ => Task.FromResult(++attempts switch
        {
            1 => new HttpResponseMessage(HttpStatusCode.TooManyRequests),
            2 => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable),
            _ => WebResponse("""[[["Istorija","Story"]]]""")
        }));
        using var client = new HttpClient(handler);
        var provider = new TranslationTestClient(client);
        provider.ApplySettings(new Dictionary<string, string?> { ["backend"] = "google-web" });

        var result = await provider.TranslateAsync(["Story"], "lt", CancellationToken.None);

        Assert.Equal("Istorija", Assert.Single(result));
        Assert.Equal(3, handler.RequestCount);
    }

    [Fact]
    public async Task KeylessWebProviderReportsThrottlingAfterBoundedRetries()
    {
        using var handler = new WebEndpointHandler(_ =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.TooManyRequests)));
        using var client = new HttpClient(handler);
        var provider = new TranslationTestClient(client);
        provider.ApplySettings(new Dictionary<string, string?> { ["backend"] = "google-web" });

        var exception = await Assert.ThrowsAnyAsync<InvalidOperationException>(
            () => provider.TranslateAsync(["Story"], "lt", CancellationToken.None));

        Assert.Contains("throttling requests", exception.Message);
        Assert.Equal(3, handler.RequestCount);
    }

    [Theory]
    [InlineData("<html><body>Sorry...</body></html>")]
    [InlineData("{\"sentences\":[]}")]
    [InlineData("[]")]
    public async Task KeylessWebProviderReportsAnUnexpectedResponse(string response)
    {
        using var handler = new WebEndpointHandler(_ => Task.FromResult(WebResponse(response)));
        using var client = new HttpClient(handler);
        var provider = new TranslationTestClient(client);
        provider.ApplySettings(new Dictionary<string, string?> { ["backend"] = "google-web" });

        var exception = await Assert.ThrowsAnyAsync<InvalidOperationException>(
            () => provider.TranslateAsync(["Story"], "lt", CancellationToken.None));

        Assert.Contains("unexpected response", exception.Message);
    }

    [Fact]
    public async Task KeylessWebProviderReportsAnUnreachableEndpoint()
    {
        using var handler = new WebEndpointHandler(_ =>
            Task.FromException<HttpResponseMessage>(new HttpRequestException("The network is offline.")));
        using var client = new HttpClient(handler);
        var provider = new TranslationTestClient(client);
        provider.ApplySettings(new Dictionary<string, string?> { ["backend"] = "google-web" });

        var exception = await Assert.ThrowsAnyAsync<InvalidOperationException>(
            () => provider.TranslateAsync(["Story"], "lt", CancellationToken.None));

        Assert.Contains("could not be reached", exception.Message);
    }

    [Theory]
    [InlineData("google", "{\"data\":{\"translations\":[{\"translatedText\":\"\"}]}}")]
    [InlineData("google", "{\"data\":{\"translations\":[{\"translatedText\":\"   \"}]}}")]
    [InlineData("google-web", "[[[null]]]")]
    [InlineData("google-web", "[[[\"   \"]],null,\"en\"]")]
    public async Task ProviderRejectsBlankTranslationResults(string backend, string response)
    {
        using var client = new HttpClient(new FixedResponseHandler(response));
        var provider = new TranslationTestClient(client);
        provider.ApplySettings(new Dictionary<string, string?>
        {
            ["backend"] = backend,
            [$"{backend}.apiKey"] = "test-key"
        });

        var exception = await Assert.ThrowsAnyAsync<InvalidOperationException>(
            () => provider.TranslateAsync(["Hello world"], "de", CancellationToken.None));

        Assert.Contains("service returned an empty result", exception.Message);
    }

    [Theory]
    [InlineData("google", 48000, 'a', 3, 2)]
    [InlineData("google", 12000, 'é', 3, 3)]
    public async Task ProviderBatchesWithinRequestLimitsInOrder(
        string backend, int length, char character, int count, int expectedRequests)
    {
        using var handler = new RequestLimitHandler();
        using var client = new HttpClient(handler);
        var provider = new TranslationTestClient(client);
        provider.ApplySettings(new Dictionary<string, string?>
        {
            ["backend"] = backend,
            [$"{backend}.apiKey"] = "test-key"
        });
        var values = Enumerable.Range(0, count).Select(index => index + new string(character, length)).ToArray();

        var translated = await provider.TranslateAsync(values, "lt", CancellationToken.None);

        Assert.Equal(Enumerable.Range(0, count).Select(index => index.ToString(CultureInfo.InvariantCulture)), translated);
        Assert.Equal(expectedRequests, handler.RequestCount);
    }

    [Theory]
    [InlineData("google", 100_000)]
    [InlineData("google-web", 4_001)]
    public async Task IndividuallyOversizedValueFailsBeforeSending(string backend, int length)
    {
        using var handler = new RequestLimitHandler();
        using var client = new HttpClient(handler);
        var provider = new TranslationTestClient(client);
        provider.ApplySettings(new Dictionary<string, string?>
        {
            ["backend"] = backend,
            [$"{backend}.apiKey"] = "test-key"
        });

        var failure = await Assert.ThrowsAnyAsync<InvalidOperationException>(() =>
            provider.TranslateAsync([new string('a', length)], "lt", CancellationToken.None));

        Assert.Contains("request limit", failure.Message);
        Assert.Equal(0, handler.RequestCount);
    }


    private static HttpResponseMessage WebResponse(string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body) };

    private static string QueryValue(Uri uri, string name)
    {
        foreach (var pair in uri.Query.TrimStart('?').Split('&'))
        {
            var separator = pair.IndexOf('=');
            if (separator > 0 && pair[..separator] == name)
            {
                return Uri.UnescapeDataString(pair[(separator + 1)..]);
            }
        }

        throw new InvalidOperationException($"The request has no '{name}' query parameter.");
    }

    private sealed class WebEndpointHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send)
        : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestCount++;
            return send(request);
        }
    }

    private sealed class RequestLimitHandler : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestCount++;
            var bytes = await request.Content!.ReadAsByteArrayAsync(cancellationToken);
            using var json = JsonDocument.Parse(bytes);
            var values = json.RootElement.GetProperty("q").EnumerateArray().Select(item => item.GetString()!).ToArray();
            if (bytes.Length > 100_000)
                return new HttpResponseMessage(HttpStatusCode.BadRequest);

            var response = JsonSerializer.Serialize(new { data = new { translations = values.Select(value => new { translatedText = value[..1] }) } });
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(response) };
        }
    }

    private sealed class TranslationHandler(string endpoint) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal(endpoint, request.RequestUri!.AbsoluteUri);
            using var body = JsonDocument.Parse(request.Content!.ReadAsStringAsync(cancellationToken).GetAwaiter().GetResult());
            var root = body.RootElement;
            Assert.Equal("test-key", Assert.Single(request.Headers.GetValues("x-goog-api-key")));
            Assert.Equal("lt", root.GetProperty("target").GetString());
            Assert.Equal("en", root.GetProperty("source").GetString());
            Assert.Equal("text", root.GetProperty("format").GetString());
            Assert.Equal("Story", root.GetProperty("q")[0].GetString());
            var response = """{"data":{"translations":[{"translatedText":"Istorija"}]}}""";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(response)
            });
        }
    }

    private sealed class FixedResponseHandler(string response) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(response)
            });
    }
}
