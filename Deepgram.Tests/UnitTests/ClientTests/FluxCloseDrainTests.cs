// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using Deepgram.Models.Authenticate.v1;
using Deepgram.Tests.Fakes;
using SttModels = Deepgram.Models.Flux.WebSocket;
using TtsModels = Deepgram.Models.Flux.Speak.WebSocket;

namespace Deepgram.Tests.UnitTests.ClientTests;

// Stop() waits for the server to close so the last results arrive. They must reach subscribers.
public class FluxCloseDrainTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    // Answers the close message with the given frames, then closes, as Flux STT and Flux TTS do.
    private static LoopbackWebSocketServer DrainingServer(string closeType, params string[] finalFrames) =>
        new(async connection =>
        {
            while (true)
            {
                var frame = await connection.ReadFrameAsync();
                if (!frame.IsText || !frame.Text.Contains($"\"{closeType}\"")) continue;
                await Task.Delay(50);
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
}
