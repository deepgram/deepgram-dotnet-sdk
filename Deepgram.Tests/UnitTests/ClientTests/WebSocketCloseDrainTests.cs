// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using Deepgram.Models.Authenticate.v1;
using Deepgram.Tests.Fakes;
using NovaModels = Deepgram.Models.Listen.v2.WebSocket;
using SttModels = Deepgram.Models.Flux.WebSocket;
using TtsModels = Deepgram.Models.Flux.Speak.WebSocket;
using AuraModels = Deepgram.Models.Speak.v2.WebSocket;

namespace Deepgram.Tests.UnitTests.ClientTests;

// Stop() waits after its close message so the last results arrive. They must reach subscribers.
public class WebSocketCloseDrainTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    // Answers the close message with the given frames, then closes.
    private static LoopbackWebSocketServer DrainingServer(string closeType, params string[] finalFrames) =>
        DrainingServer(closeType, TimeSpan.FromMilliseconds(50), finalFrames);

    private static LoopbackWebSocketServer DrainingServer(string closeType, TimeSpan delay, params string[] finalFrames) =>
        new(async connection =>
        {
            while (true)
            {
                var frame = await connection.ReadFrameAsync();
                if (!frame.IsText || !frame.Text.Contains($"\"{closeType}\"")) continue;
                await Task.Delay(delay);
                foreach (var final in finalFrames) await connection.SendTextAsync(final);
                await connection.SendCloseAsync();
                return;
            }
        });

    [Test]
    public async Task FluxStt_Stop_Should_Deliver_The_Final_Turn_Sent_After_CloseStream()
    {
        using var server = DrainingServer("CloseStream",
            """{"type":"TurnInfo","request_id":"r1","sequence_id":1,"event":"EndOfTurn","turn_index":0,"audio_window_start":0.0,"audio_window_end":1.2,"transcript":"last words","words":[],"end_of_turn_confidence":0.9}""");
        var client = ClientFactory.CreateFluxWebSocketClient(options: new DeepgramWsClientOptions(baseAddress: server.Endpoint, onPrem: true));
        var final = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        await client.Subscribe(new EventHandler<SttModels.TurnInfoResponse>((_, e) => final.TrySetResult(e.Transcript)));

        (await client.Connect(new SttModels.FluxSchema { Model = "flux-general-en", Encoding = "linear16", SampleRate = 16000 })).Should().BeTrue();
        (await client.Stop().WaitAsync(Timeout)).Should().BeTrue();

        final.Task.IsCompleted.Should().BeTrue("the EndOfTurn arrived before the server closed");
        (await final.Task).Should().Be("last words");
    }

    [Test]
    public async Task FluxTts_Stop_Should_Deliver_The_SessionMetadata_Sent_After_Close()
    {
        using var server = DrainingServer("Close",
            """{"type":"SessionMetadata","total_audio_duration_ms":554,"total_input_character_count":46,"total_billable_character_count":46}""");
        var client = ClientFactory.CreateFluxSpeakWebSocketClient(options: new DeepgramWsClientOptions(baseAddress: server.Endpoint, onPrem: true));
        var metadata = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await client.Subscribe(new EventHandler<TtsModels.SessionMetadataResponse>((_, _) => metadata.TrySetResult(true)));

        (await client.Connect(new TtsModels.SpeakSchema { Model = "flux-tts-en" })).Should().BeTrue();
        (await client.Stop().WaitAsync(Timeout)).Should().BeTrue();

        metadata.Task.IsCompleted.Should().BeTrue("SessionMetadata arrived before the server closed");
    }

    // Nova streaming waits 100 ms after CloseStream for the final transcript.
    [Test]
    public async Task Nova_Stop_Should_Deliver_The_Final_Results_Sent_After_CloseStream()
    {
        using var server = DrainingServer("CloseStream", TimeSpan.FromMilliseconds(10),
            """{"type":"Results","channel_index":[0,1],"duration":1.0,"start":0.0,"is_final":true,"speech_final":true,"channel":{"alternatives":[{"transcript":"last words","confidence":0.9,"words":[]}]}}""");
        var client = ClientFactory.CreateListenWebSocketClient(options: new DeepgramWsClientOptions(baseAddress: server.Endpoint, onPrem: true));
        var final = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        await client.Subscribe(new EventHandler<NovaModels.ResultResponse>((_, e) => final.TrySetResult(e.Channel?.Alternatives?[0].Transcript)));

        (await client.Connect(new NovaModels.LiveSchema())).Should().BeTrue();
        (await client.Stop().WaitAsync(Timeout)).Should().BeTrue();

        final.Task.IsCompleted.Should().BeTrue("the final Results arrived inside Stop()'s wait");
        (await final.Task).Should().Be("last words");
    }
    [Test]
    public async Task Nova_Stop_From_A_Handler_During_Stop_Should_Send_CloseStream_Once()
    {
        using var server = DrainingServer("CloseStream", TimeSpan.FromMilliseconds(10),
            """{"type":"Results","channel_index":[0,1],"duration":1.0,"start":0.0,"is_final":true,"speech_final":true,"channel":{"alternatives":[{"transcript":"last words","confidence":0.9,"words":[]}]}}""");
        var client = ClientFactory.CreateListenWebSocketClient(options: new DeepgramWsClientOptions(baseAddress: server.Endpoint, onPrem: true));
        Task<bool>? inner = null;
        await client.Subscribe(new EventHandler<NovaModels.ResultResponse>((_, _) => inner = client.Stop()));

        (await client.Connect(new NovaModels.LiveSchema())).Should().BeTrue();
        (await client.Stop().WaitAsync(Timeout)).Should().BeTrue();
        inner.Should().NotBeNull();
        (await inner!.WaitAsync(Timeout)).Should().BeTrue();

        server.DataFrames.Count(f => f.IsText && f.Text.Contains("CloseStream")).Should().Be(1);
    }

    // Aura streaming waits 100 ms after Close.
    [Test]
    public async Task Aura_Stop_Should_Deliver_The_Flushed_Sent_After_Close()
    {
        using var server = DrainingServer("Close", TimeSpan.FromMilliseconds(10), """{"type":"Flushed","sequence_id":1}""");
        var client = ClientFactory.CreateSpeakWebSocketClient(options: new DeepgramWsClientOptions(baseAddress: server.Endpoint, onPrem: true));
        var flushed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await client.Subscribe(new EventHandler<AuraModels.FlushedResponse>((_, _) => flushed.TrySetResult(true)));

        (await client.Connect(new AuraModels.SpeakSchema())).Should().BeTrue();
        (await client.Stop().WaitAsync(Timeout)).Should().BeTrue();

        flushed.Task.IsCompleted.Should().BeTrue("Flushed arrived inside Stop()'s wait");
    }

    [Test]
    public async Task Aura_Stop_Should_Deliver_The_Audio_Sent_After_Close()
    {
        using var server = new LoopbackWebSocketServer(async connection =>
        {
            while (true)
            {
                var frame = await connection.ReadFrameAsync();
                if (!frame.IsText || !frame.Text.Contains("\"Close\"")) continue;
                await Task.Delay(10);
                await connection.SendBinaryAsync(new byte[] { 1, 2, 3, 4 });
                await connection.SendCloseAsync();
                return;
            }
        });
        var client = ClientFactory.CreateSpeakWebSocketClient(options: new DeepgramWsClientOptions(baseAddress: server.Endpoint, onPrem: true));
        var audio = new TaskCompletionSource<long>(TaskCreationOptions.RunContinuationsAsynchronously);
        await client.Subscribe(new EventHandler<AuraModels.AudioResponse>((_, e) => audio.TrySetResult(e.Stream?.Length ?? 0)));

        (await client.Connect(new AuraModels.SpeakSchema())).Should().BeTrue();
        (await client.Stop().WaitAsync(Timeout)).Should().BeTrue();

        audio.Task.IsCompleted.Should().BeTrue("audio arrived inside Stop()'s wait");
        (await audio.Task).Should().Be(4);
    }

    // Without delivery during Stop() the handler never runs, so inner stays null.
    [Test]
    public async Task Aura_Stop_From_A_Handler_During_Stop_Should_Send_Close_Once()
    {
        using var server = DrainingServer("Close", TimeSpan.FromMilliseconds(10), """{"type":"Flushed","sequence_id":1}""");
        var client = ClientFactory.CreateSpeakWebSocketClient(options: new DeepgramWsClientOptions(baseAddress: server.Endpoint, onPrem: true));
        Task<bool>? inner = null;
        await client.Subscribe(new EventHandler<AuraModels.FlushedResponse>((_, _) => inner = client.Stop()));

        (await client.Connect(new AuraModels.SpeakSchema())).Should().BeTrue();
        (await client.Stop().WaitAsync(Timeout)).Should().BeTrue();
        inner.Should().NotBeNull();
        (await inner!.WaitAsync(Timeout)).Should().BeTrue();

        server.DataFrames.Count(f => f.IsText && f.Text.Contains("\"Close\"")).Should().Be(1);
    }
}
