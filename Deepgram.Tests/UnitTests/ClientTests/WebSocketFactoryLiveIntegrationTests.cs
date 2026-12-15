// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using System.Collections.Concurrent;
using System.Net.WebSockets;
using Deepgram.Models.Agent.v2.WebSocket;
using Deepgram.Models.Authenticate.v1;
using FluxConnected = Deepgram.Models.Flux.WebSocket.ConnectedResponse;
using FluxSchema = Deepgram.Models.Flux.WebSocket.FluxSchema;

namespace Deepgram.Tests.UnitTests.ClientTests;

/// <summary>
/// <c>DeepgramWsClientOptions.WebSocketFactory</c> against the real API: a factory that connects a
/// <see cref="ClientWebSocket"/> and wraps it so every frame in both directions is recorded.
/// </summary>
public class WebSocketFactoryLiveIntegrationTests
{
    /// <summary>Forwards everything to the real socket and records the text frames both ways.</summary>
    private sealed class RecordingWebSocket : WebSocket
    {
        private readonly WebSocket _inner;

        public RecordingWebSocket(WebSocket inner) => _inner = inner;

        public ConcurrentQueue<string> SentText { get; } = new();

        public ConcurrentQueue<string> ReceivedText { get; } = new();

        public override WebSocketCloseStatus? CloseStatus => _inner.CloseStatus;

        public override string? CloseStatusDescription => _inner.CloseStatusDescription;

        public override string? SubProtocol => _inner.SubProtocol;

        public override WebSocketState State => _inner.State;

        public override void Abort() => _inner.Abort();

        public override Task CloseAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken) =>
            _inner.CloseAsync(closeStatus, statusDescription, cancellationToken);

        public override Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken) =>
            _inner.CloseOutputAsync(closeStatus, statusDescription, cancellationToken);

        public override async Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken cancellationToken)
        {
            var result = await _inner.ReceiveAsync(buffer, cancellationToken).ConfigureAwait(false);
            // Frames here are small enough to arrive whole; a partial text frame is recorded as received.
            if (result.MessageType == WebSocketMessageType.Text && result.Count > 0)
            {
                ReceivedText.Enqueue(Encoding.UTF8.GetString(buffer.Array!, buffer.Offset, result.Count));
            }

            return result;
        }

        public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage, CancellationToken cancellationToken)
        {
            if (messageType == WebSocketMessageType.Text)
            {
                SentText.Enqueue(Encoding.UTF8.GetString(buffer.Array!, buffer.Offset, buffer.Count));
            }

            return _inner.SendAsync(buffer, messageType, endOfMessage, cancellationToken);
        }

        public override void Dispose() => _inner.Dispose();
    }

    private static string RequireApiKey(string skipReason)
    {
        var apiKey = GlobalTestEnvironment.DeepgramApiKeyAtStartup
            ?? Environment.GetEnvironmentVariable("DEEPGRAM_API_KEY");
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            Assert.Ignore(skipReason);
        }

        return apiKey!;
    }

    private static DeepgramWebSocketFactory RecordingFactory(List<RecordingWebSocket> made, List<string> headerNames) =>
        async (uri, headers, cancellationToken) =>
        {
            lock (headerNames)
            {
                headerNames.AddRange(headers.Keys);
            }

            var socket = new ClientWebSocket();
            foreach (var header in headers)
            {
                socket.Options.SetRequestHeader(header.Key, header.Value);
            }

            await socket.ConnectAsync(uri, cancellationToken);
            var recording = new RecordingWebSocket(socket);
            lock (made)
            {
                made.Add(recording);
            }

            return recording;
        };

    [Test]
    public async Task Live_Agent_Should_Apply_Settings_Over_A_Factory_Socket_And_Record_The_Frames()
    {
        var apiKey = RequireApiKey("DEEPGRAM_API_KEY is not set. Skipping the WebSocketFactory Voice Agent integration test.");
        var made = new List<RecordingWebSocket>();
        var headerNames = new List<string>();
        var options = new DeepgramWsClientOptions(apiKey: apiKey)
        {
            WebSocketFactory = RecordingFactory(made, headerNames),
        };
        var client = ClientFactory.CreateAgentWebSocketClient(options: options);
        var applied = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var errors = new List<ErrorResponse>();
        await client.Subscribe(new EventHandler<SettingsAppliedResponse>((_, _) => applied.TrySetResult(true)));
        await client.Subscribe(new EventHandler<ErrorResponse>((_, e) => { lock (errors) { errors.Add(e); } }));

        var settings = new SettingsSchema();
        settings.Audio.Input.Encoding = "linear16";
        settings.Audio.Input.SampleRate = 24000;
        settings.Audio.Output.Encoding = "linear16";
        settings.Audio.Output.SampleRate = 24000;
        settings.Audio.Output.Container = "none";
        settings.MipOptOut = true;
        settings.Agent.Listen = new Listen { Provider = new DeepgramListenProviderV1 { Model = "nova-3" } };
        settings.Agent.Think = new Think { Provider = new DeepgramThinkProvider { Model = "phonellm-mini-alpha-2-fp8" } };
        settings.Agent.Speak = new Speak { Provider = new DeepgramSpeakProvider { Model = "aura-2-thalia-en" } };

        bool appliedInTime;
        try
        {
            (await client.Connect(settings)).Should().BeTrue("the agent endpoint must accept a connection made by the factory");
            appliedInTime = await Task.WhenAny(applied.Task, Task.Delay(20000)) == applied.Task;
        }
        finally
        {
            await client.Stop();
        }

        using (new AssertionScope())
        {
            appliedInTime.Should().BeTrue("the server must apply Settings sent over the factory's socket");
            errors.Should().BeEmpty();
            made.Should().ContainSingle();
            headerNames.Should().Contain("Authorization");
            // The first frame is Settings; Stop() then sends the Voice Agent's Close message.
            made[0].SentText.First().Should().Contain("\"type\":\"Settings\"");
            made[0].ReceivedText.Should().Contain(frame => frame.Contains("\"type\":\"Welcome\""));
            made[0].ReceivedText.Should().Contain(frame => frame.Contains("\"type\":\"SettingsApplied\""));
            made[0].State.Should().NotBe(WebSocketState.Open, "the client closes and disposes the factory's socket");
        }
    }

    [Test]
    public async Task Live_Flux_Should_Connect_Over_A_Factory_Socket_And_Record_The_Frames()
    {
        var apiKey = RequireApiKey("DEEPGRAM_API_KEY is not set. Skipping the WebSocketFactory Flux STT integration test.");
        var made = new List<RecordingWebSocket>();
        var headerNames = new List<string>();
        var options = new DeepgramWsClientOptions(apiKey: apiKey)
        {
            WebSocketFactory = RecordingFactory(made, headerNames),
        };
        var client = ClientFactory.CreateFluxWebSocketClient(options: options);
        var connected = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await client.Subscribe(new EventHandler<FluxConnected>((_, _) => connected.TrySetResult(true)));

        bool connectedInTime;
        try
        {
            (await client.Connect(new FluxSchema { Model = "flux-general-en", Encoding = "linear16", SampleRate = 16000 }))
                .Should().BeTrue("the Flux STT endpoint must accept a connection made by the factory");
            connectedInTime = await Task.WhenAny(connected.Task, Task.Delay(15000)) == connected.Task;
        }
        finally
        {
            await client.Stop();
        }

        using (new AssertionScope())
        {
            connectedInTime.Should().BeTrue("Flux STT sends Connected over the factory's socket");
            made.Should().ContainSingle();
            made[0].ReceivedText.Should().Contain(frame => frame.Contains("\"type\":\"Connected\""));
        }
    }
}
