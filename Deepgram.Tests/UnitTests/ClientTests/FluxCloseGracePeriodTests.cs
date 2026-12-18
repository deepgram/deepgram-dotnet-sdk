// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using Deepgram.Models.Authenticate.v1;
using SttModels = Deepgram.Models.Flux.WebSocket;
using TtsModels = Deepgram.Models.Flux.Speak.WebSocket;

namespace Deepgram.Tests.UnitTests.ClientTests;

/// <summary>
/// DeepgramWsClientOptions.CloseGracePeriod: how long Flux Stop() waits for the server to close
/// after its close message. The server here never closes on its own, only answers the client's
/// close, so the default wait (3 s) runs to the end.
/// </summary>
public class FluxCloseGracePeriodTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private static LoopbackWebSocketServer AnswersCloseOnly() =>
        new(async connection =>
        {
            await connection.CloseFrameReceived;
            await connection.SendCloseAsync();
        });

    private static DeepgramWsClientOptions Options(LoopbackWebSocketServer server, TimeSpan? grace) =>
        new(apiKey: "test-key", baseAddress: server.Endpoint, onPrem: true) { CloseGracePeriod = grace };

    [Test]
    public async Task FluxStt_Stop_With_Zero_Grace_Should_Close_Without_Waiting_For_The_Server()
    {
        using var server = AnswersCloseOnly();
        var client = ClientFactory.CreateFluxWebSocketClient(options: Options(server, TimeSpan.Zero));
        (await client.Connect(new SttModels.FluxSchema { Model = "flux-general-en", Encoding = "linear16", SampleRate = 16000 })).Should().BeTrue();
        var connection = await server.WaitForConnectionAsync(1).WaitAsync(Timeout);

        var watch = Stopwatch.StartNew();
        (await client.Stop().WaitAsync(Timeout)).Should().BeTrue();
        watch.Stop();

        using (new AssertionScope())
        {
            watch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(1.5), "the default 3 s wait is skipped");
            connection.CloseFrameReceived.IsCompleted.Should().BeTrue("the client closes the WebSocket itself");
            server.DataFrames.Count(f => f.IsText && f.Text.Contains("CloseStream")).Should().Be(1);
        }
    }

    [Test]
    public async Task FluxTts_Stop_With_Zero_Grace_Should_Close_Without_Waiting_For_The_Server()
    {
        using var server = AnswersCloseOnly();
        var client = ClientFactory.CreateFluxSpeakWebSocketClient(options: Options(server, TimeSpan.Zero));
        (await client.Connect(new TtsModels.SpeakSchema { Model = "flux-alexis-en" })).Should().BeTrue();
        var connection = await server.WaitForConnectionAsync(1).WaitAsync(Timeout);

        var watch = Stopwatch.StartNew();
        (await client.Stop().WaitAsync(Timeout)).Should().BeTrue();
        watch.Stop();

        using (new AssertionScope())
        {
            watch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(1.5), "the default 3 s wait is skipped");
            connection.CloseFrameReceived.IsCompleted.Should().BeTrue("the client closes the WebSocket itself");
        }
    }

    [Test]
    public async Task FluxStt_Stop_With_No_Grace_Set_Should_Keep_The_Default_Wait()
    {
        using var server = AnswersCloseOnly();
        var client = ClientFactory.CreateFluxWebSocketClient(options: Options(server, null));
        (await client.Connect(new SttModels.FluxSchema { Model = "flux-general-en", Encoding = "linear16", SampleRate = 16000 })).Should().BeTrue();

        var watch = Stopwatch.StartNew();
        (await client.Stop().WaitAsync(Timeout)).Should().BeTrue();
        watch.Stop();

        watch.Elapsed.Should().BeGreaterThanOrEqualTo(TimeSpan.FromMilliseconds(2900));
    }

    [Test]
    public void A_Negative_Grace_Period_Should_Be_Refused()
    {
        var options = new DeepgramWsClientOptions(apiKey: "test-key");
        var set = () => options.CloseGracePeriod = TimeSpan.FromMilliseconds(-1);
        set.Should().Throw<ArgumentOutOfRangeException>();
    }
}
