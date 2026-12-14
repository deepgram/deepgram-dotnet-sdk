// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using Deepgram.Constants;
using Deepgram.Models.Authenticate.v1;
using Deepgram.Tests.Fakes;
using AgentSettings = Deepgram.Models.Agent.v2.WebSocket.SettingsSchema;
using AgentUnhandled = Deepgram.Models.Agent.v2.WebSocket.UnhandledResponse;
using FluxSchema = Deepgram.Models.Flux.WebSocket.FluxSchema;
using FluxUnhandled = Deepgram.Models.Flux.WebSocket.UnhandledResponse;

namespace Deepgram.Tests.UnitTests.ClientTests;

/// <summary>
/// Pins how the WebSocket clients behave against a local or on-device server on a loopback address
/// (the "Local and on-device servers" README section): no credentials, a plain ws:// address, only
/// the query parameters the caller set, and server-specific messages that this SDK has no type for.
/// </summary>
[TestFixture]
[NonParallelizable] // clears DEEPGRAM_API_KEY and DEEPGRAM_ACCESS_TOKEN for the process while a test runs
public class LocalServerEndpointTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private string? _previousApiKey;
    private string? _previousAccessToken;

    [SetUp]
    public void ClearCredentialEnvironment()
    {
        _previousApiKey = Environment.GetEnvironmentVariable(Defaults.DEEPGRAM_API_KEY);
        _previousAccessToken = Environment.GetEnvironmentVariable(Defaults.DEEPGRAM_ACCESS_TOKEN);
        Environment.SetEnvironmentVariable(Defaults.DEEPGRAM_API_KEY, null);
        Environment.SetEnvironmentVariable(Defaults.DEEPGRAM_ACCESS_TOKEN, null);
    }

    [TearDown]
    public void RestoreCredentialEnvironment()
    {
        Environment.SetEnvironmentVariable(Defaults.DEEPGRAM_API_KEY, _previousApiKey);
        Environment.SetEnvironmentVariable(Defaults.DEEPGRAM_ACCESS_TOKEN, _previousAccessToken);
    }

    [Test]
    public void WsOptions_Without_Credentials_Should_Throw_Unless_OnPrem()
    {
        var withoutOnPrem = () => new DeepgramWsClientOptions(baseAddress: "ws://127.0.0.1:8320");
        withoutOnPrem.Should().Throw<ArgumentException>()
            .WithMessage("Deepgram authentication is required. Please provide either an API Key or Access Token.");

        var withOnPrem = new DeepgramWsClientOptions(baseAddress: "ws://127.0.0.1:8320", onPrem: true);
        withOnPrem.BaseAddress.Should().Be("ws://127.0.0.1:8320/v1");
    }

    [Test]
    public async Task Flux_Should_Connect_To_Loopback_Without_Credentials_And_Send_Only_Set_Parameters()
    {
        using var server = new LoopbackWebSocketServer();
        var options = new DeepgramWsClientOptions(baseAddress: server.Endpoint, onPrem: true);
        var client = ClientFactory.CreateFluxWebSocketClient(options: options);

        var connected = await client.Connect(new FluxSchema
        {
            Model = "flux-general-multi",
            Encoding = "linear16",
            SampleRate = 16000,
        });

        connected.Should().BeTrue();
        var connection = await server.WaitForConnectionAsync(1).WaitAsync(Timeout);
        connection.Request.Should().StartWith("GET /v2/listen?model=flux-general-multi&encoding=linear16&sample_rate=16000 HTTP/1.1");
        connection.Request.Should().NotContainEquivalentOf("Authorization:");

        await client.Stop();
    }

    [Test]
    public async Task Flux_Should_Send_Authorization_When_A_Key_Is_Supplied_To_A_Loopback_Server()
    {
        using var server = new LoopbackWebSocketServer();
        var options = new DeepgramWsClientOptions("local-key", server.Endpoint, onPrem: true);
        var client = ClientFactory.CreateFluxWebSocketClient(options: options);

        (await client.Connect(new FluxSchema { Model = "flux-general-multi" })).Should().BeTrue();

        var connection = await server.WaitForConnectionAsync(1).WaitAsync(Timeout);
        connection.Request.Should().ContainEquivalentOf("Authorization: token local-key");

        await client.Stop();
    }

    [Test]
    public async Task Flux_Should_Raise_Unhandled_With_The_Raw_Json_For_Server_Specific_Messages()
    {
        const string serverMessage = """{"type":"EmotionSelected","emotion":"happy"}""";
        using var server = new LoopbackWebSocketServer(connection => connection.SendTextAsync(serverMessage));
        var options = new DeepgramWsClientOptions(baseAddress: server.Endpoint, onPrem: true);
        var client = ClientFactory.CreateFluxWebSocketClient(options: options);
        var raw = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        await client.Subscribe(new EventHandler<FluxUnhandled>((_, e) => raw.TrySetResult(e.Raw)));

        (await client.Connect(new FluxSchema { Model = "flux-general-multi" })).Should().BeTrue();

        (await raw.Task.WaitAsync(Timeout)).Should().Be(serverMessage);

        await client.Stop();
    }

    [Test]
    public async Task Agent_Should_Raise_Unhandled_For_Server_Specific_Events_And_Send_A_Raw_Message()
    {
        string[] serverMessages =
        {
            """{"type":"EmotionSelected","emotion":"happy"}""",
            """{"type":"UserTranscriptUpdate","event":"partial","turn_index":0,"content":"hi"}""",
            """{"type":"EndOfTurn","trigger":"auto"}""",
        };
        using var server = new LoopbackWebSocketServer(async connection =>
        {
            var settings = await connection.ReadFrameAsync();
            settings.Text.Should().Contain("\"type\":\"Settings\"");

            // Settings carries these two even though this test sets neither, which is what the
            // "Local and on-device servers" README section tells a local server to expect.
            settings.Text.Should().Contain("\"mip_opt_out\":false");
            settings.Text.Should().Contain("\"language\":\"en\"");

            foreach (var message in serverMessages)
            {
                await connection.SendTextAsync(message);
            }
        });
        var options = new DeepgramWsClientOptions(baseAddress: server.Endpoint, onPrem: true);
        var client = ClientFactory.CreateAgentWebSocketClient(options: options);
        var received = new List<string?>();
        var all = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await client.Subscribe(new EventHandler<AgentUnhandled>((_, e) =>
        {
            lock (received)
            {
                received.Add(e.Raw);
                if (received.Count == serverMessages.Length)
                {
                    all.TrySetResult(true);
                }
            }
        }));
        var settings = new AgentSettings();
        settings.Agent.Think.Provider.Type = "open_ai";
        settings.Agent.Think.Provider.Model = "gpt-4o-mini";

        (await client.Connect(settings)).Should().BeTrue();
        await all.Task.WaitAsync(Timeout);
        lock (received)
        {
            received.Should().Equal(serverMessages);
        }

        // A message type this SDK has no method for still goes out verbatim, as a text frame.
        const string clientMessage = """{"type":"playback_complete"}""";
        await client.SendMessageImmediately(Encoding.UTF8.GetBytes(clientMessage));
        var connection = await server.WaitForConnectionAsync(1).WaitAsync(Timeout);
        var frame = await connection.ReadFrameAsync().WaitAsync(Timeout);
        frame.IsText.Should().BeTrue();
        frame.Text.Should().Be(clientMessage);

        await client.Stop();
    }
}
