// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using Deepgram.Models.Agent.v2.WebSocket;

namespace Deepgram.Tests.UnitTests.ClientTests;

/// <summary>
/// Ends a real Voice Agent session with SendClose() and Stop(). The Agent API rejects
/// {"type":"Close"}, so neither may produce an Error. Skipped unless DEEPGRAM_API_KEY is set.
/// </summary>
public class AgentCloseLiveIntegrationTests
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(20);

    private static SettingsSchema Settings()
    {
        var settings = new SettingsSchema();
        settings.Audio.Input.Encoding = "linear16";
        settings.Audio.Input.SampleRate = 24000;
        settings.Audio.Output.Encoding = "linear16";
        settings.Audio.Output.SampleRate = 24000;
        settings.Audio.Output.Container = "none";
        settings.Agent.Listen.Provider.Type = "deepgram";
        settings.Agent.Listen.Provider.Model = "nova-3";
        settings.Agent.Think.Provider.Type = "open_ai";
        settings.Agent.Think.Provider.Model = "gpt-4o-mini";
        settings.Agent.Speak.Provider.Type = "deepgram";
        settings.Agent.Speak.Provider.Model = "aura-2-thalia-en";
        settings.Tags = new List<string> { "dotnet-agent-close-test" };
        return settings;
    }

    private static string ApiKey()
    {
        var apiKey = GlobalTestEnvironment.DeepgramApiKeyAtStartup
            ?? Environment.GetEnvironmentVariable("DEEPGRAM_API_KEY");
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            Assert.Ignore("DEEPGRAM_API_KEY is not set. Skipping Voice Agent close integration test.");
        }
        return apiKey!;
    }

    private sealed class Session : IDisposable
    {
        public AgentWebSocketClient Client { get; }
        public TaskCompletionSource<bool> Applied { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<bool> Closed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public List<ErrorResponse> Errors { get; } = new();

        private Session(AgentWebSocketClient client) => Client = client;

        public static async Task<Session> Open(string apiKey)
        {
            var session = new Session(new AgentWebSocketClient(apiKey));
            await session.Client.Subscribe(new EventHandler<SettingsAppliedResponse>((_, _) => session.Applied.TrySetResult(true)));
            await session.Client.Subscribe(new EventHandler<CloseResponse>((_, _) => session.Closed.TrySetResult(true)));
            await session.Client.Subscribe(new EventHandler<ErrorResponse>((_, e) => { lock (session.Errors) { session.Errors.Add(e); } }));
            (await session.Client.Connect(Settings())).Should().BeTrue("the agent endpoint must accept the connection");
            await session.Applied.Task.WaitAsync(Wait);
            return session;
        }

        public void Dispose() => Client.Dispose();
    }

    [Test]
    public async Task Live_Agent_SendClose_Should_End_The_Session_Without_An_Error()
    {
        using var session = await Session.Open(ApiKey());

        await session.Client.SendClose();
        await session.Closed.Task.WaitAsync(Wait);

        using (new AssertionScope())
        {
            session.Client.IsConnected().Should().BeFalse();
            session.Errors.Should().BeEmpty("the client must not send a Close message the Agent API rejects");
        }
    }

    [Test]
    public async Task Live_Agent_Stop_Should_End_The_Session_Without_An_Error()
    {
        using var session = await Session.Open(ApiKey());

        (await session.Client.Stop()).Should().BeTrue();

        using (new AssertionScope())
        {
            session.Closed.Task.IsCompleted.Should().BeTrue("Stop() returns after Close is delivered");
            session.Client.IsConnected().Should().BeFalse();
            // Smoke check only: an Error sent in reply to a rejected message would arrive after Stop()
            // has released the connection, so the SendClose() test above is the one that guards #533.
            session.Errors.Should().BeEmpty("Stop() must end the session cleanly");
        }
    }
}
