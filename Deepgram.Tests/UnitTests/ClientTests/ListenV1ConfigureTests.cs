// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using System.Text;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using Deepgram.Clients.Interfaces.v2;
using Deepgram.Models.Authenticate.v1;
using Deepgram.Models.Listen.v2.WebSocket;

namespace Deepgram.Tests.UnitTests.ClientTests;

public class ListenV1ConfigureTests
{
    [Test]
    public async Task SendConfigure_Should_Serialize_Nullable_Keyterms_And_Features()
    {
        var client = Substitute.For<IListenWebSocketClient>();
        byte[]? sent = null;
        client.When(x => x.SendMessageImmediately(Arg.Any<byte[]>(), Arg.Any<int>()))
            .Do(call => sent = call.Arg<byte[]>());

        await client.SendConfigure(new ConfigureSchema
        {
            Keyterms = null,
            Features = new Dictionary<string, bool> { ["numerals"] = true },
        });

        using var json = JsonDocument.Parse(Encoding.UTF8.GetString(sent!));
        json.RootElement.GetProperty("type").GetString().Should().Be("Configure");
        json.RootElement.TryGetProperty("keyterms", out _).Should().BeFalse();
        json.RootElement.GetProperty("features").GetProperty("numerals").GetBoolean().Should().BeTrue();
    }

    [Test]
    public async Task SendConfigure_Should_Serialize_Empty_Keyterms()
    {
        var client = Substitute.For<IListenWebSocketClient>();
        byte[]? sent = null;
        client.When(x => x.SendMessageImmediately(Arg.Any<byte[]>(), Arg.Any<int>()))
            .Do(call => sent = call.Arg<byte[]>());

        await client.SendConfigure(new ConfigureSchema { Keyterms = new List<string>() });

        using var json = JsonDocument.Parse(Encoding.UTF8.GetString(sent!));
        json.RootElement.GetProperty("keyterms").EnumerateArray().Should().BeEmpty();
    }

    [Test]
    public void ErrorResponse_Should_Deserialize_Configure_Rejection_Code()
    {
        var error = JsonSerializer.Deserialize<ErrorResponse>("""{"type":"Error","variant":"InvalidConfigureMessage","code":"KeytermsNotSupported","description":"unsupported"}""");

        error!.Variant.Should().Be("InvalidConfigureMessage");
        error.Code.Should().Be("KeytermsNotSupported");
    }

    [Test]
    public async Task SendConfigure_Should_Flush_Before_Sending_Configure()
    {
        var client = Substitute.For<IListenWebSocketClient>();

        await client.SendConfigure(new ConfigureSchema { Keyterms = new List<string> { "Deepgram" } });

        Received.InOrder(() =>
        {
            client.Flush();
            client.SendMessageImmediately(Arg.Any<byte[]>(), Arg.Any<int>());
        });
    }

    [Test]
    public async Task SendConfigure_Should_Drain_Queued_Audio_Before_Configure()
    {
        using var portProbe = new TcpListener(IPAddress.Loopback, 0);
        portProbe.Start();
        var port = ((IPEndPoint)portProbe.LocalEndpoint).Port;
        portProbe.Stop();

        using var listener = new HttpListener();
        listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        listener.Start();
        var received = ReceiveTwoFrames(listener);

        var options = new DeepgramWsClientOptions(
            apiKey: "test-api-key",
            baseAddress: $"ws://127.0.0.1:{port}/v1",
            onPrem: true);
        var client = new ListenWebSocketClient("test-api-key", options);

        try
        {
            (await client.Connect(new LiveSchema { Model = "nova-3" })).Should().BeTrue();
            client.Send(new byte[] { 1, 2, 3 });
            await client.SendConfigure(new ConfigureSchema { Features = new Dictionary<string, bool> { ["numerals"] = true } });

            var frames = await received.WaitAsync(TimeSpan.FromSeconds(10));
            frames[0].MessageType.Should().Be(WebSocketMessageType.Binary);
            frames[0].Payload.Should().Equal((byte)1, (byte)2, (byte)3);
            frames[1].MessageType.Should().Be(WebSocketMessageType.Text);
            using var configure = JsonDocument.Parse(frames[1].Payload);
            configure.RootElement.GetProperty("type").GetString().Should().Be("Configure");
        }
        finally
        {
            await client.Stop();
        }
    }

    private static async Task<List<(WebSocketMessageType MessageType, byte[] Payload)>> ReceiveTwoFrames(HttpListener listener)
    {
        var context = await listener.GetContextAsync();
        var socket = (await context.AcceptWebSocketAsync(null)).WebSocket;
        var frames = new List<(WebSocketMessageType MessageType, byte[] Payload)>();

        try
        {
            while (frames.Count < 2)
            {
                var buffer = new byte[1024];
                var result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                frames.Add((result.MessageType, buffer[..result.Count]));
            }

            await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None);
        }
        finally
        {
            socket.Dispose();
        }

        return frames;
    }

    [Test]
    public void ConfigureSuccessResponse_Should_Deserialize_Replaced_Fields_Only()
    {
        var withKeyterms = JsonSerializer.Deserialize<ConfigureSuccessResponse>(
            """{"type":"ConfigureSuccess","request_id":"01a25b2e-d1fc-749b-a7b2-c8b257d8e9a4","keyterms":["Deepgram","customer service"]}""");
        var featuresOnly = JsonSerializer.Deserialize<ConfigureSuccessResponse>(
            """{"type":"ConfigureSuccess","request_id":"01a25b2e-ea69-7700-81ce-32f618ef68c3"}""");
        var cleared = JsonSerializer.Deserialize<ConfigureSuccessResponse>(
            """{"type":"ConfigureSuccess","request_id":"01a25b2f-02fb-70bc-acda-3be4bcb8afe6","keyterms":[]}""");

        using (new AssertionScope())
        {
            withKeyterms!.Type.Should().Be(ListenType.ConfigureSuccess);
            withKeyterms.RequestId.Should().Be("01a25b2e-d1fc-749b-a7b2-c8b257d8e9a4");
            withKeyterms.Keyterms.Should().Equal("Deepgram", "customer service");
            featuresOnly!.Keyterms.Should().BeNull("the server omits fields the Configure did not replace");
            cleared!.Keyterms.Should().NotBeNull().And.BeEmpty("an empty list means the keyterms were cleared");
        }
    }

    [Test]
    public void ConfigureFailureResponse_Should_Deserialize_Code_And_Description()
    {
        var failure = JsonSerializer.Deserialize<ConfigureFailureResponse>(
            """{"type":"ConfigureFailure","request_id":"01a25b2f-1b53-7280-be14-7f2c8f822410","code":"CONFIGURE_KEYTERMS_NOT_SUPPORTED","description":"`keyterms` are not supported by this model."}""");

        using (new AssertionScope())
        {
            failure!.Type.Should().Be(ListenType.ConfigureFailure);
            failure.RequestId.Should().Be("01a25b2f-1b53-7280-be14-7f2c8f822410");
            failure.Code.Should().Be(ConfigureFailureCodes.KeytermsNotSupported);
            failure.Description.Should().Contain("not supported");
            ConfigureFailureCodes.KeytermLimitExceeded.Should().Be("CONFIGURE_KEYTERM_LIMIT_EXCEEDED");
            ConfigureFailureCodes.AlreadyPending.Should().Be("CONFIGURE_ALREADY_PENDING");
            ConfigureFailureCodes.InternalError.Should().Be("CONFIGURE_INTERNAL_ERROR");
        }
    }

    [Test]
    public async Task Client_Should_Dispatch_Configure_Responses_To_Subscribers()
    {
        await using var server = new ConfigureResponseServer(
            """{"type":"ConfigureSuccess","request_id":"req-1","keyterms":["Deepgram"]}""",
            """{"type":"ConfigureFailure","request_id":"req-2","code":"CONFIGURE_KEYTERM_LIMIT_EXCEEDED","description":"too many"}""",
            """{"type":"Sentinel"}""");
        IListenConfigureClient client = new ListenWebSocketClient("test-api-key", server.Options);
        var success = new TaskCompletionSource<ConfigureSuccessResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        var failure = new TaskCompletionSource<ConfigureFailureResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        var unhandled = new List<string>();
        var sentinel = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await client.Subscribe(new EventHandler<ConfigureSuccessResponse>((_, e) => success.TrySetResult(e)));
        await client.Subscribe(new EventHandler<ConfigureFailureResponse>((_, e) => failure.TrySetResult(e)));
        await client.Subscribe(new EventHandler<UnhandledResponse>((_, e) =>
        {
            lock (unhandled) { unhandled.Add(e.Raw ?? string.Empty); }
            if ((e.Raw ?? string.Empty).Contains("Sentinel")) { sentinel.TrySetResult(true); }
        }));

        try
        {
            (await client.Connect(new LiveSchema { Model = "nova-3" })).Should().BeTrue();

            var s = await success.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var f = await failure.Task.WaitAsync(TimeSpan.FromSeconds(10));
            // Frames are processed in order, so once the trailing sentinel reaches Unhandled,
            // any double delivery of the two frames before it would already be recorded.
            await sentinel.Task.WaitAsync(TimeSpan.FromSeconds(10));
            using (new AssertionScope())
            {
                s.RequestId.Should().Be("req-1");
                s.Keyterms.Should().Equal("Deepgram");
                f.RequestId.Should().Be("req-2");
                f.Code.Should().Be(ConfigureFailureCodes.KeytermLimitExceeded);
                lock (unhandled)
                {
                    unhandled.Should().ContainSingle("a subscribed response type must not also arrive as Unhandled")
                        .Which.Should().Contain("Sentinel");
                }
            }
        }
        finally
        {
            await client.Stop();
        }
    }

    [Test]
    public async Task Client_Should_Send_Only_The_Unsubscribed_Configure_Response_To_Unhandled()
    {
        await using var server = new ConfigureResponseServer(
            """{"type":"ConfigureSuccess","request_id":"req-1"}""",
            """{"type":"ConfigureFailure","request_id":"req-2","code":"CONFIGURE_INTERNAL_ERROR","description":"boom"}""",
            """{"type":"Sentinel"}""");
        IListenConfigureClient client = new ListenWebSocketClient("test-api-key", server.Options);
        var success = new TaskCompletionSource<ConfigureSuccessResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        var unhandled = new List<string>();
        var sentinel = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await client.Subscribe(new EventHandler<ConfigureSuccessResponse>((_, e) => success.TrySetResult(e)));
        await client.Subscribe(new EventHandler<UnhandledResponse>((_, e) =>
        {
            lock (unhandled) { unhandled.Add(e.Raw ?? string.Empty); }
            if ((e.Raw ?? string.Empty).Contains("Sentinel")) { sentinel.TrySetResult(true); }
        }));

        try
        {
            (await client.Connect(new LiveSchema { Model = "nova-3" })).Should().BeTrue();

            await success.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await sentinel.Task.WaitAsync(TimeSpan.FromSeconds(10));
            lock (unhandled)
            {
                unhandled.Should().HaveCount(2);
                unhandled[0].Should().Contain("ConfigureFailure");
                unhandled[1].Should().Contain("Sentinel");
                unhandled.Should().NotContain(u => u.Contains("ConfigureSuccess"));
            }
        }
        finally
        {
            await client.Stop();
        }
    }

    [Test]
    public async Task Client_Should_Deliver_Configure_Responses_As_Unhandled_Without_Subscribers()
    {
        await using var server = new ConfigureResponseServer(
            """{"type":"ConfigureSuccess","request_id":"req-1"}""",
            """{"type":"ConfigureFailure","request_id":"req-2","code":"CONFIGURE_INTERNAL_ERROR","description":"boom"}""");
        var client = new ListenWebSocketClient("test-api-key", server.Options);
        var unhandled = new List<string>();
        var both = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await client.Subscribe(new EventHandler<UnhandledResponse>((_, e) =>
        {
            lock (unhandled)
            {
                unhandled.Add(e.Raw ?? string.Empty);
                if (unhandled.Count == 2) both.TrySetResult(true);
            }
        }));

        try
        {
            (await client.Connect(new LiveSchema { Model = "nova-3" })).Should().BeTrue();
            await both.Task.WaitAsync(TimeSpan.FromSeconds(10));

            unhandled.Should().HaveCount(2, "responses nobody subscribed to keep reaching Unhandled, as before");
            unhandled[0].Should().Contain("ConfigureSuccess");
            unhandled[1].Should().Contain("ConfigureFailure");
        }
        finally
        {
            await client.Stop();
        }
    }

    // Accepts one /v1/listen connection and sends the given text frames as soon as it is open.
    private sealed class ConfigureResponseServer : IAsyncDisposable
    {
        private readonly HttpListener _listener = new();
        private readonly Task _serve;

        public DeepgramWsClientOptions Options { get; }

        public ConfigureResponseServer(params string[] frames)
        {
            using var portProbe = new TcpListener(IPAddress.Loopback, 0);
            portProbe.Start();
            var port = ((IPEndPoint)portProbe.LocalEndpoint).Port;
            portProbe.Stop();

            _listener.Prefixes.Add($"http://127.0.0.1:{port}/");
            _listener.Start();
            Options = new DeepgramWsClientOptions(
                apiKey: "test-api-key",
                baseAddress: $"ws://127.0.0.1:{port}/v1",
                onPrem: true);
            _serve = Serve(frames);
        }

        private async Task Serve(string[] frames)
        {
            try
            {
                var context = await _listener.GetContextAsync();
                var socket = (await context.AcceptWebSocketAsync(null)).WebSocket;
                foreach (var frame in frames)
                {
                    await socket.SendAsync(Encoding.UTF8.GetBytes(frame), WebSocketMessageType.Text, true, CancellationToken.None);
                }

                var buffer = new byte[1024];
                while (socket.State == WebSocketState.Open)
                {
                    var result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        break;
                    }
                }

                socket.Dispose();
            }
            catch (Exception)
            {
                // The client stopping tears the socket down; nothing to report.
            }
        }

        public async ValueTask DisposeAsync()
        {
            // The serve loop can dispose the accepted socket while the listener is closing, which
            // surfaces as ObjectDisposedException. That is teardown noise, not a test failure.
            try
            {
                _listener.Close();
            }
            catch (ObjectDisposedException)
            {
            }

            try
            {
                await _serve.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
            }
            catch (ObjectDisposedException)
            {
            }
        }
    }
}
