// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using System.Net.WebSockets;
using Deepgram.Abstractions.v2;
using Deepgram.Models.Authenticate.v1;
using Deepgram.Models.Exceptions.v1;
using Deepgram.Tests.Fakes;
using AgentSettings = Deepgram.Models.Agent.v2.WebSocket.SettingsSchema;
using AgentSettingsApplied = Deepgram.Models.Agent.v2.WebSocket.SettingsAppliedResponse;
using AgentUnhandled = Deepgram.Models.Agent.v2.WebSocket.UnhandledResponse;
using FluxSchema = Deepgram.Models.Flux.WebSocket.FluxSchema;

namespace Deepgram.Tests.UnitTests.ClientTests;

/// <summary>
/// <c>DeepgramWsClientOptions.WebSocketFactory</c>: the client builds and parses the messages, and the
/// factory supplies the socket they travel over.
/// </summary>
[TestFixture]
[NonParallelizable]
public class WebSocketFactoryTests
{
    private string? _savedApiKey;
    private string? _savedAccessToken;

    [SetUp]
    public void ClearCredentialEnvironment()
    {
        _savedApiKey = Environment.GetEnvironmentVariable("DEEPGRAM_API_KEY");
        _savedAccessToken = Environment.GetEnvironmentVariable("DEEPGRAM_ACCESS_TOKEN");
        Environment.SetEnvironmentVariable("DEEPGRAM_API_KEY", null);
        Environment.SetEnvironmentVariable("DEEPGRAM_ACCESS_TOKEN", null);
    }

    [TearDown]
    public void RestoreCredentialEnvironment()
    {
        Environment.SetEnvironmentVariable("DEEPGRAM_API_KEY", _savedApiKey);
        Environment.SetEnvironmentVariable("DEEPGRAM_ACCESS_TOKEN", _savedAccessToken);
    }

    private static async Task<bool> WaitFor(Func<bool> condition, int milliseconds = 5000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(milliseconds);
        while (!condition() && DateTime.UtcNow < deadline)
        {
            await Task.Delay(10);
        }

        return condition();
    }

    [Test]
    public async Task Agent_Should_Run_A_Session_Over_The_Factory_Socket()
    {
        var socket = new ScriptedWebSocket();
        Uri? seenUri = null;
        IReadOnlyDictionary<string, string>? seenHeaders = null;
        var options = new DeepgramWsClientOptions(apiKey: "test-key")
        {
            WebSocketFactory = (uri, headers, _) =>
            {
                seenUri = uri;
                seenHeaders = headers;
                return Task.FromResult<WebSocket>(socket);
            },
        };
        var client = ClientFactory.CreateAgentWebSocketClient(options: options);
        var applied = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var unhandled = new List<string?>();
        await client.Subscribe(new EventHandler<AgentSettingsApplied>((_, _) => applied.TrySetResult(true)));
        await client.Subscribe(new EventHandler<AgentUnhandled>((_, e) => { lock (unhandled) { unhandled.Add(e.Raw); } }));

        try
        {
            (await client.Connect(new AgentSettings())).Should().BeTrue();

            socket.EnqueueText("""{"type":"SettingsApplied"}""");
            socket.EnqueueText("""{"type":"UserTranscriptUpdate","event":"Update","turn_index":0,"content":"hi"}""");
            (await Task.WhenAny(applied.Task, Task.Delay(5000))).Should().BeSameAs(applied.Task);
            (await WaitFor(() => { lock (unhandled) { return unhandled.Count == 1; } })).Should().BeTrue();

            using (new AssertionScope())
            {
                seenUri!.AbsolutePath.Should().Be("/v1/agent/converse");
                seenHeaders!["Authorization"].Should().Be("token test-key");
                socket.SentText().Should().ContainSingle().Which.Should().Contain("\"type\":\"Settings\"");
                unhandled.Should().ContainSingle().Which.Should().Contain("UserTranscriptUpdate");
                client.IsConnected().Should().BeTrue();
                client.State().Should().Be(WebSocketState.Open);
            }
        }
        finally
        {
            await client.Stop();
        }

        using (new AssertionScope())
        {
            client.IsConnected().Should().BeFalse();
            socket.Disposed.Should().BeTrue("the client disposes the factory's socket when the connection ends");
        }
    }

    [Test]
    public async Task A_Factory_That_Connects_A_ClientWebSocket_Should_Reach_A_Real_Server_With_The_Headers()
    {
        using var server = new LoopbackWebSocketServer(async connection =>
        {
            await connection.ReadFrameAsync();
        });
        var options = new DeepgramWsClientOptions(apiKey: "test-key", baseAddress: server.Endpoint)
        {
            // The sample from the README.
            WebSocketFactory = async (uri, headers, cancellationToken) =>
            {
                var socket = new ClientWebSocket();
                foreach (var header in headers)
                {
                    socket.Options.SetRequestHeader(header.Key, header.Value);
                }

                await socket.ConnectAsync(uri, cancellationToken);
                return socket;
            },
        };
        var client = ClientFactory.CreateAgentWebSocketClient(options: options);

        try
        {
            (await client.Connect(new AgentSettings())).Should().BeTrue();
            var connection = await server.WaitForConnectionAsync(1);

            using (new AssertionScope())
            {
                connection.Request.Should().StartWith("GET /v1/agent/converse HTTP/1.1");
                connection.Request.Should().Contain("Authorization: token test-key");
                client.IsConnected().Should().BeTrue();
            }
        }
        finally
        {
            await client.Stop();
        }
    }

    [Test]
    public async Task Flux_Should_Run_Over_The_Factory_Socket()
    {
        var socket = new ScriptedWebSocket();
        Uri? seenUri = null;
        var options = new DeepgramWsClientOptions(onPrem: true)
        {
            WebSocketFactory = (uri, _, _) =>
            {
                seenUri = uri;
                return Task.FromResult<WebSocket>(socket);
            },
        };
        var client = ClientFactory.CreateFluxWebSocketClient(options: options);
        var connected = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await client.Subscribe(new EventHandler<Deepgram.Models.Flux.WebSocket.ConnectedResponse>((_, _) => connected.TrySetResult(true)));

        try
        {
            (await client.Connect(new FluxSchema { Model = "flux-general-multi", Encoding = "linear16", SampleRate = 16000 })).Should().BeTrue();
            socket.EnqueueText("""{"type":"Connected","request_id":"r1","sequence_id":0}""");
            (await Task.WhenAny(connected.Task, Task.Delay(5000))).Should().BeSameAs(connected.Task);

            seenUri!.PathAndQuery.Should().StartWith("/v2/listen?model=flux-general-multi");
        }
        finally
        {
            await client.Stop();
        }
    }

    [Test]
    public async Task Factory_Should_Get_Option_And_Client_Headers_And_No_Authorization_Without_Credentials()
    {
        var socket = new ScriptedWebSocket();
        IReadOnlyDictionary<string, string>? seen = null;
        var options = new DeepgramWsClientOptions(onPrem: true, headers: new Dictionary<string, string> { ["X-Test"] = "1" })
        {
            WebSocketFactory = (_, headers, _) =>
            {
                seen = headers;
                return Task.FromResult<WebSocket>(socket);
            },
        };
        var client = ClientFactory.CreateAgentWebSocketClient(options: options);

        try
        {
            (await client.Connect(new AgentSettings())).Should().BeTrue();
            seen!.Should().ContainKey("X-Test").WhoseValue.Should().Be("1");
            seen.Should().NotContainKey("Authorization");
        }
        finally
        {
            await client.Stop();
        }
    }

    [Test]
    public async Task ConfigureClientWebSocket_Should_Not_Run_When_A_Factory_Owns_The_Connection()
    {
        var configured = 0;
        var options = new DeepgramWsClientOptions(onPrem: true)
        {
            ConfigureClientWebSocket = _ => configured++,
            WebSocketFactory = (_, _, _) => Task.FromResult<WebSocket>(new ScriptedWebSocket()),
        };
        var client = ClientFactory.CreateAgentWebSocketClient(options: options);

        try
        {
            (await client.Connect(new AgentSettings())).Should().BeTrue();
            configured.Should().Be(0);
        }
        finally
        {
            await client.Stop();
        }
    }

    [Test]
    public async Task A_WebSocketException_From_The_Factory_Should_Be_Wrapped_When_Requested()
    {
        var options = new DeepgramWsClientOptions(onPrem: true)
        {
            ThrowDeepgramWebSocketExceptions = true,
            WebSocketFactory = (_, _, _) => throw new WebSocketException("refused by the factory"),
        };
        var client = ClientFactory.CreateAgentWebSocketClient(options: options);

        var act = () => client.Connect(new AgentSettings());

        var thrown = await act.Should().ThrowAsync<DeepgramWebSocketException>();
        thrown.Which.InnerException.Should().BeOfType<WebSocketException>();
    }

    [Test]
    public async Task A_WebSocketException_From_The_Factory_Should_Surface_Raw_By_Default()
    {
        var options = new DeepgramWsClientOptions(onPrem: true)
        {
            WebSocketFactory = (_, _, _) => throw new WebSocketException("refused by the factory"),
        };
        var client = ClientFactory.CreateAgentWebSocketClient(options: options);

        var act = () => client.Connect(new AgentSettings());

        await act.Should().ThrowAsync<WebSocketException>();
        client.IsConnected().Should().BeFalse();
    }

    [Test]
    public async Task A_Factory_That_Returns_Null_Should_Fail_The_Connect()
    {
        var options = new DeepgramWsClientOptions(onPrem: true)
        {
            WebSocketFactory = (_, _, _) => Task.FromResult<WebSocket>(null!),
        };
        var client = ClientFactory.CreateAgentWebSocketClient(options: options);

        var act = () => client.Connect(new AgentSettings());

        await act.Should().ThrowAsync<InvalidOperationException>();
        client.IsConnected().Should().BeFalse();
    }

    [Test]
    public async Task A_Factory_That_Returns_A_Socket_That_Is_Not_Open_Should_Fail_The_Connect_And_Dispose_It()
    {
        var notOpen = new ScriptedWebSocket();
        notOpen.Abort();
        var options = new DeepgramWsClientOptions(onPrem: true)
        {
            WebSocketFactory = (_, _, _) => Task.FromResult<WebSocket>(notOpen),
        };
        var client = ClientFactory.CreateAgentWebSocketClient(options: options);

        var connected = await client.Connect(new AgentSettings());

        using (new AssertionScope())
        {
            connected.Should().BeFalse("only an open socket counts as connected");
            client.IsConnected().Should().BeFalse();
            notOpen.Disposed.Should().BeTrue("the client owns the socket the factory returned, so it disposes it");
        }
    }

    [Test]
    public void Abort_After_Dispose_Should_Not_Throw()
    {
        var socket = new DeferredWebSocket();
        socket.Dispose();

        var act = () => socket.Abort();

        act.Should().NotThrow();
    }

    [Test]
    public async Task Stopping_While_The_Factory_Is_Connecting_Should_Cancel_It_And_Dispose_What_It_Makes()
    {
        var entered = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var late = new ScriptedWebSocket();
        var options = new DeepgramWsClientOptions(onPrem: true)
        {
            WebSocketFactory = async (_, _, token) =>
            {
                entered.TrySetResult(token);
                await release.Task;
                return late;
            },
        };
        var client = ClientFactory.CreateAgentWebSocketClient(options: options);

        var connect = client.Connect(new AgentSettings());
        var token = await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        client.State().Should().Be(WebSocketState.Connecting);

        ((IDisposable)client).Dispose();
        release.SetResult(true);
        var connected = await connect.WaitAsync(TimeSpan.FromSeconds(10));

        using (new AssertionScope())
        {
            token.IsCancellationRequested.Should().BeTrue("disposing the client cancels a connect in progress");
            connected.Should().BeFalse();
            late.Disposed.Should().BeTrue("the socket the factory made after the dispose has no owner");
        }
    }
}
