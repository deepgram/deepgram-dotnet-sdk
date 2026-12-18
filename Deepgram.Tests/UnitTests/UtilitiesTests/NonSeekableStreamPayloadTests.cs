// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using System.Text;

using Deepgram.Models.Authenticate.v1;
using Deepgram.Models.Manage.v1;
using AnalyzeModels = Deepgram.Models.Analyze.v1;
using ListenModels = Deepgram.Models.Listen.v1.REST;
using V1HttpRequestUtil = Deepgram.Abstractions.v1.HttpRequestUtil;
using V2AbstractRestClient = Deepgram.Abstractions.v2.AbstractRestClient;
using V2HttpRequestUtil = Deepgram.Abstractions.v2.HttpRequestUtil;

namespace Deepgram.Tests.UnitTests.UtilitiesTests;

public class NonSeekableStreamPayloadTests
{
    private const string RequestId = "550e8400-e29b-41d4-a716-446655440000";
    private const string CallbackUrl = "https://example.com/hook";

    private DeepgramHttpClientOptions _options = null!;
    private string _apiKey = null!;

    [SetUp]
    public void Setup()
    {
        _apiKey = new Faker().Random.Guid().ToString();
        _options = new DeepgramHttpClientOptions(_apiKey) { OnPrem = true };
    }

    private sealed class NonSeekableReadStream(byte[] data) : Stream
    {
        private readonly MemoryStream _inner = new(data);

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush() => _inner.Flush();

        public override int Read(byte[] buffer, int offset, int count) => _inner.Read(buffer, offset, count);

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            _inner.ReadAsync(buffer, offset, count, cancellationToken);

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _inner.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    private sealed class CapturingHttpMessageHandler(string responseBody) : HttpMessageHandler
    {
        public byte[]? CapturedBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CapturedBody = request.Content != null
                ? await request.Content.ReadAsByteArrayAsync(cancellationToken)
                : null;

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseBody, Encoding.UTF8, "application/json")
            };
        }
    }

    private sealed class TestV2RestClient(string apiKey, DeepgramHttpClientOptions options, HttpClient httpClient)
        : V2AbstractRestClient(apiKey, options)
    {
        public void SetHttpClient() => _httpClient = httpClient;
    }

    private static (HttpClient Client, CapturingHttpMessageHandler Handler) CreateCapturingHttpClient(string responseBody)
    {
        var handler = new CapturingHttpMessageHandler(responseBody);
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri($"https://{Defaults.DEFAULT_URI}")
        };
        return (httpClient, handler);
    }

    [Test]
    public async Task V1_CreateStreamPayload_Should_Accept_NonSeekable_Stream_And_Preserve_Bytes()
    {
        var payload = Encoding.UTF8.GetBytes("non-seekable-v1-audio-bytes");
        using var stream = new NonSeekableReadStream(payload);

        using var content = V1HttpRequestUtil.CreateStreamPayload(stream);
        var actual = await content.ReadAsByteArrayAsync();

        actual.Should().Equal(payload);
    }

    [Test]
    public async Task V2_CreateStreamPayload_Should_Accept_NonSeekable_Stream_And_Preserve_Bytes()
    {
        var payload = Encoding.UTF8.GetBytes("non-seekable-v2-audio-bytes");
        using var stream = new NonSeekableReadStream(payload);

        using var content = V2HttpRequestUtil.CreateStreamPayload(stream);
        var actual = await content.ReadAsByteArrayAsync();

        actual.Should().Equal(payload);
    }

    [Test]
    public async Task V1_CreateStreamPayload_Should_Rewind_Seekable_Stream()
    {
        var payload = Encoding.UTF8.GetBytes("seekable-v1-audio-bytes");
        using var stream = new MemoryStream(payload);
        stream.Position = payload.Length;

        using var content = V1HttpRequestUtil.CreateStreamPayload(stream);
        var actual = await content.ReadAsByteArrayAsync();

        actual.Should().Equal(payload);
    }

    [Test]
    public async Task V2_CreateStreamPayload_Should_Rewind_Seekable_Stream()
    {
        var payload = Encoding.UTF8.GetBytes("seekable-v2-audio-bytes");
        using var stream = new MemoryStream(payload);
        stream.Position = payload.Length;

        using var content = V2HttpRequestUtil.CreateStreamPayload(stream);
        var actual = await content.ReadAsByteArrayAsync();

        actual.Should().Equal(payload);
    }

    [Test]
    public async Task ListenRESTClient_TranscribeFile_Should_Upload_NonSeekable_Stream()
    {
        var payload = Encoding.UTF8.GetBytes("listen-transcribe-file-stream");
        using var stream = new NonSeekableReadStream(payload);
        var (httpClient, handler) = CreateCapturingHttpClient("""{"metadata":{"request_id":"550e8400-e29b-41d4-a716-446655440000"}}""");
        var client = new Deepgram.Clients.Listen.v1.REST.Client(_apiKey, _options) { _httpClient = httpClient };

        var response = await client.TranscribeFile(stream, new ListenModels.PreRecordedSchema());

        using (new AssertionScope())
        {
            response.Should().NotBeNull();
            handler.CapturedBody.Should().Equal(payload);
        }
    }

    [Test]
    public async Task ListenRESTClient_TranscribeFileCallBack_Should_Upload_NonSeekable_Stream()
    {
        var payload = Encoding.UTF8.GetBytes("listen-transcribe-callback-stream");
        using var stream = new NonSeekableReadStream(payload);
        var (httpClient, handler) = CreateCapturingHttpClient($$"""{"request_id":"{{RequestId}}"}""");
        var client = new Deepgram.Clients.Listen.v1.REST.Client(_apiKey, _options) { _httpClient = httpClient };

        var response = await client.TranscribeFileCallBack(stream, CallbackUrl, new ListenModels.PreRecordedSchema());

        using (new AssertionScope())
        {
            response.Should().NotBeNull();
            response.RequestId.Should().Be(RequestId);
            handler.CapturedBody.Should().Equal(payload);
        }
    }

    [Test]
    public async Task AnalyzeClient_AnalyzeFile_Should_Upload_NonSeekable_Stream()
    {
        var payload = Encoding.UTF8.GetBytes("analyze-file-stream");
        using var stream = new NonSeekableReadStream(payload);
        var (httpClient, handler) = CreateCapturingHttpClient("""{"metadata":{"request_id":"550e8400-e29b-41d4-a716-446655440000"}}""");
        var client = new Deepgram.Clients.Analyze.v1.Client(_apiKey, _options) { _httpClient = httpClient };

        var response = await client.AnalyzeFile(stream, new AnalyzeModels.AnalyzeSchema());

        using (new AssertionScope())
        {
            response.Should().NotBeNull();
            handler.CapturedBody.Should().Equal(payload);
        }
    }

    [Test]
    public async Task AnalyzeClient_AnalyzeFileCallBack_Should_Upload_NonSeekable_Stream()
    {
        var payload = Encoding.UTF8.GetBytes("analyze-file-callback-stream");
        using var stream = new NonSeekableReadStream(payload);
        var (httpClient, handler) = CreateCapturingHttpClient($$"""{"request_id":"{{RequestId}}"}""");
        var client = new Deepgram.Clients.Analyze.v1.Client(_apiKey, _options) { _httpClient = httpClient };

        var response = await client.AnalyzeFileCallBack(stream, CallbackUrl, new AnalyzeModels.AnalyzeSchema());

        using (new AssertionScope())
        {
            response.Should().NotBeNull();
            response.RequestId.Should().Be(RequestId);
            handler.CapturedBody.Should().Equal(payload);
        }
    }

    [Test]
    public async Task V2_AbstractRestClient_PostAsync_Should_Upload_NonSeekable_Stream()
    {
        var payload = Encoding.UTF8.GetBytes("v2-rest-client-stream");
        using var stream = new NonSeekableReadStream(payload);
        var (httpClient, handler) = CreateCapturingHttpClient("""{"message":"ok"}""");
        var client = new TestV2RestClient(_apiKey, _options, httpClient);
        client.SetHttpClient();

        var response = await client.PostAsync<Stream, ProjectSchema, MessageResponse>(
            "https://api.deepgram.com/v1/projects",
            new ProjectSchema { Name = "test" },
            stream);

        using (new AssertionScope())
        {
            response.Should().NotBeNull();
            response.Message.Should().Be("ok");
            handler.CapturedBody.Should().Equal(payload);
        }
    }
}
