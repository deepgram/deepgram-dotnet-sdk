// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using FluentAssertions;
using FluentAssertions.Execution;
using Deepgram.Clients.Interfaces.v1;
using Deepgram.Models.Exceptions.v1;
using Deepgram.Models.Speak.v1.REST;

namespace Deepgram.Tests.UnitTests.ClientTests;

/// <summary>
/// End-to-end tests of <c>ToAudioStream</c> against the real Aura REST endpoint. Skipped unless
/// DEEPGRAM_API_KEY is set, so CI never touches the network.
/// </summary>
public class SpeakRestStreamingLiveIntegrationTests
{
    // About 600 characters: Aura paces a clip of this length over several seconds, which is what makes
    // "the first bytes arrive well before the last" measurable.
    private static readonly string LongText = string.Join(" ", Enumerable.Repeat("The quick brown fox jumps over the lazy dog while the weather stays calm and clear.", 7));

    private static readonly SpeakSchema Pcm = new()
    {
        Model = "aura-2-thalia-en",
        Encoding = "linear16",
        SampleRate = "16000",
        Container = "none",
    };

    private static ISpeakRESTAudioStreamClient LiveClient()
    {
        var apiKey = GlobalTestEnvironment.DeepgramApiKeyAtStartup
            ?? Environment.GetEnvironmentVariable("DEEPGRAM_API_KEY");
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            Assert.Ignore("DEEPGRAM_API_KEY is not set. Skipping live Aura REST streaming test.");
        }
        return ClientFactory.CreateSpeakRESTAudioStreamClient(apiKey!);
    }

    [Test]
    public async Task Live_AuraRest_ToAudioStream_Should_Return_Audio_Before_The_Clip_Is_Complete()
    {
        var client = LiveClient();

        var clock = Stopwatch.StartNew();
        using var response = await client.ToAudioStream(new TextSource(LongText), Pcm);
        var buffer = new byte[16 * 1024];
        long total = 0;
        long firstByteAt = -1;
        var reads = 0;
        int read;
        while ((read = await response.Stream.ReadAsync(buffer, 0, buffer.Length)) > 0)
        {
            if (firstByteAt < 0)
            {
                firstByteAt = clock.ElapsedMilliseconds;
            }
            total += read;
            reads++;
        }
        var lastByteAt = clock.ElapsedMilliseconds;

        using (new AssertionScope())
        {
            total.Should().BeGreaterThan(0);
            reads.Should().BeGreaterThan(1, "the audio arrives in pieces, not as one finished clip");
            firstByteAt.Should().BeLessThan(lastByteAt / 2, $"the first bytes arrive while the rest is still being made (first {firstByteAt} ms, last {lastByteAt} ms)");
            response.Stream.CanSeek.Should().BeFalse();
        }
    }

    [Test]
    public async Task Live_AuraRest_ToAudioStream_Should_Fill_The_Metadata_And_Honour_The_Encoding()
    {
        var client = LiveClient();
        const string text = "Hello from the streaming client.";

        using var response = await client.ToAudioStream(new TextSource(text), new SpeakSchema { Model = "aura-2-thalia-en", Encoding = "mp3" });
        using var received = new MemoryStream();
        await response.Stream.CopyToAsync(received);

        using (new AssertionScope())
        {
            received.Length.Should().BeGreaterThan(0);
            response.ContentType.Should().Be("audio/mpeg");
            response.ModelName.Should().Be("aura-2-thalia-en");
            response.Characters.Should().Be(text.Length);
            response.RequestId.Should().NotBeNullOrEmpty();
        }
    }

    [Test]
    public async Task Live_AuraRest_ToAudioStream_Should_Release_The_Connection_When_Disposed_Mid_Stream()
    {
        var client = LiveClient();

        var response = await client.ToAudioStream(new TextSource(LongText), Pcm);
        var buffer = new byte[4096];
        var first = await response.Stream.ReadAsync(buffer, 0, buffer.Length);
        response.Dispose();

        using var next = await client.ToAudioStream(new TextSource("Short line."), Pcm);
        var again = await next.Stream.ReadAsync(buffer, 0, buffer.Length);

        using (new AssertionScope())
        {
            first.Should().BeGreaterThan(0);
            again.Should().BeGreaterThan(0, "a new request works after the first was abandoned");
        }
    }

    [Test]
    public async Task Live_AuraRest_ToAudioStream_Should_Throw_The_Servers_Reason_For_An_Unknown_Model()
    {
        var client = LiveClient();

        Func<Task> act = () => client.ToAudioStream(new TextSource("Hi."), new SpeakSchema { Model = "aura-2-does-not-exist-en" });

        var thrown = await act.Should().ThrowAsync<DeepgramRESTException>();
        thrown.Which.Message.Should().Contain("model", "the server names the parameter it rejected");
    }
}
