// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using System.Web;

using Deepgram.Models.Authenticate.v1;
using ListenModels = Deepgram.Models.Listen.v1.REST;
using SpeakModels = Deepgram.Models.Speak.v1.REST;
using FluxSpeakModels = Deepgram.Models.Flux.Speak.REST;
using AnalyzeModels = Deepgram.Models.Analyze.v1;

namespace Deepgram.Tests.UnitTests.ClientTests;

public class RestCallBackNullSchemaTests
{
    private const string CallbackUrl = "https://example.com/hook";
    private const string RequestId = "550e8400-e29b-41d4-a716-446655440000";

    private DeepgramHttpClientOptions _options = null!;
    private string _apiKey = null!;

    [SetUp]
    public void Setup()
    {
        _apiKey = new Faker().Random.Guid().ToString();
        _options = new DeepgramHttpClientOptions(_apiKey) { OnPrem = true };
    }

    private sealed class RecordingAsyncResponseHandler : HttpMessageHandler
    {
        public Uri? LastRequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequestUri = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent($$"""{"request_id":"{{RequestId}}"}""")
            });
        }
    }

    private static (HttpClient Client, RecordingAsyncResponseHandler Handler) CreateRecordingHttpClient()
    {
        var handler = new RecordingAsyncResponseHandler();
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri($"https://{Defaults.DEFAULT_URI}")
        };
        return (httpClient, handler);
    }

    private static void AssertCallbackQuery(Uri? requestUri, string expectedPath)
    {
        requestUri.Should().NotBeNull();
        requestUri!.AbsolutePath.Should().Be(expectedPath);
        requestUri.Query.Should().Contain($"callback={HttpUtility.UrlEncode(CallbackUrl)}");
    }

    [Test]
    public async Task Listen_TranscribeUrlCallBack_With_Null_Schema_Should_Send_Callback_Query()
    {
        var (httpClient, handler) = CreateRecordingHttpClient();
        var client = new ListenRESTClient(_apiKey, _options) { _httpClient = httpClient };

        var result = await client.TranscribeUrlCallBack(new ListenModels.UrlSource("https://example.com/audio.wav"), CallbackUrl, null);

        result.RequestId.Should().Be(RequestId);
        AssertCallbackQuery(handler.LastRequestUri, "/v1/listen");
    }

    [Test]
    public async Task Listen_TranscribeFileCallBack_Bytes_With_Null_Schema_Should_Send_Callback_Query()
    {
        var (httpClient, handler) = CreateRecordingHttpClient();
        var client = new ListenRESTClient(_apiKey, _options) { _httpClient = httpClient };

        var result = await client.TranscribeFileCallBack(new byte[] { 1, 2, 3 }, CallbackUrl, null);

        result.RequestId.Should().Be(RequestId);
        AssertCallbackQuery(handler.LastRequestUri, "/v1/listen");
    }

    [Test]
    public async Task Listen_TranscribeFileCallBack_Stream_With_Null_Schema_Should_Send_Callback_Query()
    {
        var (httpClient, handler) = CreateRecordingHttpClient();
        var client = new ListenRESTClient(_apiKey, _options) { _httpClient = httpClient };
        using var stream = new MemoryStream(new byte[] { 1, 2, 3 });

        var result = await client.TranscribeFileCallBack(stream, CallbackUrl, null);

        result.RequestId.Should().Be(RequestId);
        AssertCallbackQuery(handler.LastRequestUri, "/v1/listen");
    }

    [Test]
    public async Task Listen_TranscribeUrlCallBack_With_Null_Callback_And_Null_Schema_Should_Throw_ArgumentException()
    {
        var client = new ListenRESTClient(_apiKey, _options);

        await client.Invoking(c => c.TranscribeUrlCallBack(new ListenModels.UrlSource("https://example.com/audio.wav"), null, null))
            .Should().ThrowAsync<ArgumentException>();
    }

    [Test]
    public async Task Listen_TranscribeFileCallBack_With_Null_Callback_And_Null_Schema_Should_Throw_ArgumentException()
    {
        var client = new ListenRESTClient(_apiKey, _options);
        using var stream = new MemoryStream(new byte[] { 1, 2, 3 });

        await client.Invoking(c => c.TranscribeFileCallBack(stream, null, null))
            .Should().ThrowAsync<ArgumentException>();
    }

    [Test]
    public async Task Speak_StreamCallBack_With_Null_Schema_Should_Send_Callback_Query()
    {
        var (httpClient, handler) = CreateRecordingHttpClient();
        var client = new SpeakRESTClient(_apiKey, _options) { _httpClient = httpClient };

        var result = await client.StreamCallBack(new SpeakModels.TextSource("hello"), CallbackUrl, null);

        result.RequestId.Should().Be(RequestId);
        AssertCallbackQuery(handler.LastRequestUri, "/v1/speak");
    }

    [Test]
    public async Task Speak_StreamCallBack_With_Null_Callback_And_Null_Schema_Should_Throw_ArgumentException()
    {
        var client = new SpeakRESTClient(_apiKey, _options);

        await client.Invoking(c => c.StreamCallBack(new SpeakModels.TextSource("hello"), null, null))
            .Should().ThrowAsync<ArgumentException>();
    }

    [Test]
    public async Task FluxSpeak_StreamCallBack_With_Null_Schema_Should_Send_Callback_Query()
    {
        var (httpClient, handler) = CreateRecordingHttpClient();
        var client = new FluxSpeakRESTClient(_apiKey, _options) { _httpClient = httpClient };

        var result = await client.StreamCallBack(new FluxSpeakModels.TextSource("hello"), CallbackUrl, null);

        result.RequestId.Should().Be(RequestId);
        AssertCallbackQuery(handler.LastRequestUri, "/v2/speak");
    }

    [Test]
    public async Task FluxSpeak_StreamCallBack_With_Null_Callback_And_Null_Schema_Should_Throw_ArgumentException()
    {
        var client = new FluxSpeakRESTClient(_apiKey, _options);

        await client.Invoking(c => c.StreamCallBack(new FluxSpeakModels.TextSource("hello"), null, null))
            .Should().ThrowAsync<ArgumentException>();
    }

    [Test]
    public async Task Analyze_AnalyzeUrlCallBack_With_Null_Schema_Should_Send_Callback_Query()
    {
        var (httpClient, handler) = CreateRecordingHttpClient();
        var client = new AnalyzeClient(_apiKey, _options) { _httpClient = httpClient };

        var result = await client.AnalyzeUrlCallBack(new AnalyzeModels.UrlSource("https://example.com/doc.txt"), CallbackUrl, null);

        result.RequestId.Should().Be(RequestId);
        AssertCallbackQuery(handler.LastRequestUri, "/v1/read");
    }

    [Test]
    public async Task Analyze_AnalyzeTextCallBack_With_Null_Schema_Should_Send_Callback_Query()
    {
        var (httpClient, handler) = CreateRecordingHttpClient();
        var client = new AnalyzeClient(_apiKey, _options) { _httpClient = httpClient };

        var result = await client.AnalyzeTextCallBack(new AnalyzeModels.TextSource("hello"), CallbackUrl, null);

        result.RequestId.Should().Be(RequestId);
        AssertCallbackQuery(handler.LastRequestUri, "/v1/read");
    }

    [Test]
    public async Task Analyze_AnalyzeFileCallBack_Bytes_With_Null_Schema_Should_Send_Callback_Query()
    {
        var (httpClient, handler) = CreateRecordingHttpClient();
        var client = new AnalyzeClient(_apiKey, _options) { _httpClient = httpClient };

        var result = await client.AnalyzeFileCallBack(new byte[] { 1, 2, 3 }, CallbackUrl, null);

        result.RequestId.Should().Be(RequestId);
        AssertCallbackQuery(handler.LastRequestUri, "/v1/read");
    }

    [Test]
    public async Task Analyze_AnalyzeFileCallBack_Stream_With_Null_Schema_Should_Send_Callback_Query()
    {
        var (httpClient, handler) = CreateRecordingHttpClient();
        var client = new AnalyzeClient(_apiKey, _options) { _httpClient = httpClient };
        using var stream = new MemoryStream(new byte[] { 1, 2, 3 });

        var result = await client.AnalyzeFileCallBack(stream, CallbackUrl, null);

        result.RequestId.Should().Be(RequestId);
        AssertCallbackQuery(handler.LastRequestUri, "/v1/read");
    }

    [Test]
    public async Task Analyze_AnalyzeUrlCallBack_With_Null_Callback_And_Null_Schema_Should_Throw_ArgumentException()
    {
        var client = new AnalyzeClient(_apiKey, _options);

        await client.Invoking(c => c.AnalyzeUrlCallBack(new AnalyzeModels.UrlSource("https://example.com/doc.txt"), null, null))
            .Should().ThrowAsync<ArgumentException>();
    }

    [Test]
    public async Task Analyze_AnalyzeTextCallBack_With_Null_Callback_And_Null_Schema_Should_Throw_ArgumentException()
    {
        var client = new AnalyzeClient(_apiKey, _options);

        await client.Invoking(c => c.AnalyzeTextCallBack(new AnalyzeModels.TextSource("hello"), null, null))
            .Should().ThrowAsync<ArgumentException>();
    }

    [Test]
    public async Task Analyze_AnalyzeFileCallBack_With_Null_Callback_And_Null_Schema_Should_Throw_ArgumentException()
    {
        var client = new AnalyzeClient(_apiKey, _options);
        using var stream = new MemoryStream(new byte[] { 1, 2, 3 });

        await client.Invoking(c => c.AnalyzeFileCallBack(stream, null, null))
            .Should().ThrowAsync<ArgumentException>();
    }
}
