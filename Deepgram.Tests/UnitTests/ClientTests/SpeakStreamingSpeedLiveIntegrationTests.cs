// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using Deepgram.Models.Speak.v2.WebSocket;

namespace Deepgram.Tests.UnitTests.ClientTests;

public class SpeakStreamingSpeedLiveIntegrationTests
{
    // 1.2 exercises the fractional form; 1.0 is the default but .NET renders the double as
    // "1", so the integer-rendered form needs its own live confirmation that the server
    // accepts it rather than only a local URI-builder assertion.
    // The (1.0, true) case also covers mip_opt_out: opt-out has no observable output, so it only
    // proves the server accepts the parameter and still synthesizes audio.
    [TestCase(1.2, null)]
    [TestCase(1.0, null)]
    [TestCase(1.0, true)]
    public async Task Live_Speak_Streaming_Speed_And_MipOptOut_Should_Be_Accepted_And_Synthesize_Audio(double speed, bool? mipOptOut)
    {
        var apiKey = GlobalTestEnvironment.DeepgramApiKeyAtStartup
            ?? Environment.GetEnvironmentVariable("DEEPGRAM_API_KEY");
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            Assert.Ignore("DEEPGRAM_API_KEY is not set. Skipping Aura TTS streaming speed integration test.");
        }

        var client = new SpeakWebSocketClient(apiKey);
        var audioBytes = 0L;
        var flushed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var errors = new List<ErrorResponse>();

        await client.Subscribe(new EventHandler<AudioResponse>((_, e) =>
        {
            if (e.Stream is not null)
            {
                Interlocked.Add(ref audioBytes, e.Stream.Length);
            }
        }));
        await client.Subscribe(new EventHandler<FlushedResponse>((_, _) => flushed.TrySetResult(true)));
        await client.Subscribe(new EventHandler<ErrorResponse>((_, e) => { lock (errors) { errors.Add(e); } }));

        var connected = await client.Connect(new SpeakSchema
        {
            Model = "aura-2-thalia-en",
            Encoding = "linear16",
            SampleRate = 24000,
            Speed = speed,
            MipOptOut = mipOptOut,
        });
        connected.Should().BeTrue($"the live Speak endpoint must accept speed {speed} with mip_opt_out {(mipOptOut?.ToString() ?? "unset")}");

        client.SpeakWithText("Deepgram streaming speed control.");
        client.Flush();

        var flushedInTime = await Task.WhenAny(flushed.Task, Task.Delay(30000)) == flushed.Task;

        await client.Stop();

        using (new AssertionScope())
        {
            flushedInTime.Should().BeTrue("the server must acknowledge the flushed text");
            audioBytes.Should().BeGreaterThan(0, "a speed-adjusted request must still synthesize audio");
            errors.Should().BeEmpty($"speed {speed} is within the 0.7 to 1.5 range and must not raise an error");
        }
    }
}
