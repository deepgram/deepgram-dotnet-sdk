// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Sockets;
using System.Text;
using Deepgram.Models.Authenticate.v1;
using Deepgram.Models.Flux.WebSocket;
using Deepgram.Models.Speak.v1.REST;
using AgentModels = Deepgram.Models.Agent.v2.WebSocket;

namespace Deepgram.Tests.UnitTests.ClientTests;

/// <summary>
/// A Deepgram-compatible server on the same machine (<c>127.0.0.1</c>, plain <c>http://</c> and
/// <c>ws://</c>, no API key) as the SDK clients see it. These pin behavior a local server depends on:
/// no Authorization header without credentials, extra query parameters reaching the server, frames the
/// SDK has no type for arriving as Unhandled, and a slow <c>SettingsApplied</c> not being cut short.
/// </summary>
[TestFixture]
[NonParallelizable]
public class LocalRuntimeCompatibilityTests
{
    private string? _savedApiKey;
    private string? _savedAccessToken;

    [SetUp]
    public void ClearCredentialsFromTheEnvironment()
    {
        // The options read these when no credential is passed, which would put an Authorization header
        // on the request and hide what these tests check.
        _savedApiKey = Environment.GetEnvironmentVariable(Defaults.DEEPGRAM_API_KEY);
        _savedAccessToken = Environment.GetEnvironmentVariable(Defaults.DEEPGRAM_ACCESS_TOKEN);
        Environment.SetEnvironmentVariable(Defaults.DEEPGRAM_API_KEY, null);
        Environment.SetEnvironmentVariable(Defaults.DEEPGRAM_ACCESS_TOKEN, null);
    }

    [TearDown]
    public void RestoreCredentialsToTheEnvironment()
    {
        Environment.SetEnvironmentVariable(Defaults.DEEPGRAM_API_KEY, _savedApiKey);
        Environment.SetEnvironmentVariable(Defaults.DEEPGRAM_ACCESS_TOKEN, _savedAccessToken);
    }

    private static int FreePort()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        try
        {
            return ((IPEndPoint)probe.LocalEndpoint).Port;
        }
        finally
        {
            probe.Stop();
        }
    }

    /// <summary>
    /// A started listener on a free loopback port. Probing for the port and binding it are separate
    /// steps, so another process can take it in between; retry rather than fail the run on that race.
    /// </summary>
    private static HttpListener StartLocalHttpListener(out int port)
    {
        for (var attempt = 1; ; attempt++)
        {
            var candidate = FreePort();
            var listener = new HttpListener();
            listener.Prefixes.Add($"http://127.0.0.1:{candidate}/");
            try
            {
                listener.Start();
                port = candidate;
                return listener;
            }
            catch (HttpListenerException) when (attempt < 5)
            {
                listener.Close();
            }
        }
    }

    private static async Task WaitUntilAsync(Func<bool> condition, string because)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (!condition() && DateTime.UtcNow < deadline)
        {
            await Task.Delay(10);
        }
        condition().Should().BeTrue(because);
    }

    /// <summary>
    /// Awaits a task that has no timeout of its own, so a client that never arrives fails the test
    /// with <paramref name="because"/> instead of hanging until the CI job times out.
    /// </summary>
    private static async Task<T> WithTimeoutAsync<T>(Task<T> task, string because, int seconds = 10)
    {
        (await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(seconds)))).Should().BeSameAs(task, because);
        return await task;
    }

    private static async Task WithTimeoutAsync(Task task, string because, int seconds = 10)
    {
        (await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(seconds)))).Should().BeSameAs(task, because);
        await task;
    }

    // ---- /v1/speak over plain HTTP ----

    [Test]
    public async Task Speak_Rest_Should_Reach_A_Local_Http_Server_Without_A_Key_Or_Metadata_Headers()
    {
        using var listener = StartLocalHttpListener(out var port);

        var audio = new byte[] { 0x52, 0x49, 0x46, 0x46, 1, 2, 3, 4 };
        string? path = null;
        string? query = null;
        string? authorization = "not-seen";
        string? body = null;
        var served = Task.Run(async () =>
        {
            var context = await listener.GetContextAsync();
            path = context.Request.Url!.AbsolutePath;
            query = context.Request.Url.Query;
            authorization = context.Request.Headers["Authorization"];
            using (var reader = new StreamReader(context.Request.InputStream))
            {
                body = await reader.ReadToEndAsync();
            }
            // A local server owes the client audio and nothing else: none of the dg-* metadata headers.
            context.Response.StatusCode = 200;
            context.Response.ContentType = "audio/wav";
            await context.Response.OutputStream.WriteAsync(audio);
            context.Response.Close();
        });

        var options = new DeepgramHttpClientOptions(baseAddress: $"http://127.0.0.1:{port}", onPrem: true);
        var client = ClientFactory.CreateSpeakRESTClient(options: options);

        var result = await client.ToStream(new TextSource("Ready."), new SpeakSchema { Model = "aura-2-thalia-en", Encoding = "linear16", SampleRate = "16000", Container = "none" });
        await WithTimeoutAsync(served, "the local server receives the request and answers it");

        using var received = new MemoryStream();
        using (var returned = result.Stream!)
        {
            await returned.CopyToAsync(received);
        }

        using (new AssertionScope())
        {
            path.Should().Be("/v1/speak", "the SDK appends /v1 to a base address that has no version");
            query.Should().Contain("model=aura-2-thalia-en");
            authorization.Should().BeNull("no credential was given, so no Authorization header is sent");
            body.Should().Contain("Ready.");
            received.ToArray().Should().Equal(audio);

            // These four are carried only by Deepgram's own dg-* / x-dg-* response headers, which a
            // local server does not send, so the metadata pass leaves them unset instead of throwing.
            result.Characters.Should().BeNull("a local server sends no dg-char-count header");
            result.RequestId.Should().BeNull("a local server sends no dg-request-id header");
            result.ModelName.Should().BeNull("a local server sends no dg-model-name header");
            result.ModelUUID.Should().BeNull("a local server sends no dg-model-uuid header");

            // Content-Type is read from the real header rather than a dg- prefixed one, so it still
            // arrives: the metadata pass ran and simply found nothing of Deepgram's own.
            // SyncResponse.TransferEncoding and .Date are deliberately not asserted here. The key
            // match in AbstractRestClient falls through to plain header names, so both are filled
            // from the ordinary Transfer-Encoding and Date headers that any HTTP server sends.
            result.ContentType.Should().Be("audio/wav");
        }
    }

    // ---- /v2/listen (Flux) on ws:// ----

    [Test]
    public async Task Flux_Should_Send_Local_Query_Params_Take_Local_Frames_And_Send_CloseStream()
    {
        using var server = new LoopbackWebSocketServer();
        var options = new DeepgramWsClientOptions(baseAddress: server.Endpoint, onPrem: true);
        var client = ClientFactory.CreateFluxWebSocketClient(options: options);

        var unhandled = new List<string>();
        var turns = 0;
        var errors = 0;
        await client.Subscribe(new EventHandler<UnhandledResponse>((_, e) => { lock (unhandled) { unhandled.Add(e.Raw ?? ""); } }));
        await client.Subscribe(new EventHandler<TurnInfoResponse>((_, _) => Interlocked.Increment(ref turns)));
        await client.Subscribe(new EventHandler<ErrorResponse>((_, _) => Interlocked.Increment(ref errors)));

        var schema = new FluxSchema { Model = "flux-general-multi", Encoding = "linear16", SampleRate = 16000 };
        var addons = new Dictionary<string, string> { { "stream_kind", "meeting" }, { "finish_tail_ms", "600" } };

        try
        {
            (await client.Connect(schema, addons: addons)).Should().BeTrue();
            var connection = await WithTimeoutAsync(server.WaitForConnectionAsync(1), "the client reaches the loopback server");

            // What the local runtime sends: Connected, a Warning, a TurnInfo, and a frame type the SDK does not model.
            await connection.SendTextAsync("""{"type":"Connected","request_id":"r1","sequence_id":0}""");
            await connection.SendTextAsync("""{"type":"Warning","request_id":"r1","sequence_id":1,"code":"SOMETHING","description":"not fatal"}""");
            await connection.SendTextAsync("""{"type":"TurnInfo","request_id":"r1","sequence_id":2,"event":"EndOfTurn","turn_index":0,"audio_window_start":0.0,"audio_window_end":1.2,"transcript":"hello","words":[],"end_of_turn_confidence":0.9,"trigger":"timeout"}""");
            await connection.SendTextAsync("""{"type":"SomeLocalOnlyFrame","request_id":"r1","sequence_id":3}""");

            await WaitUntilAsync(() => Volatile.Read(ref turns) == 1, "the TurnInfo frame is delivered");
            await WaitUntilAsync(() => { lock (unhandled) { return unhandled.Count == 2; } },
                "the Warning (no subscriber) and the unknown frame both arrive as Unhandled");

            using (new AssertionScope())
            {
                connection.Request.Should().StartWith("GET /v2/listen?");
                connection.Request.Should().Contain("model=flux-general-multi");
                connection.Request.Should().Contain("stream_kind=meeting");
                connection.Request.Should().Contain("finish_tail_ms=600");
                connection.Request.ToLowerInvariant().Should().NotContain("authorization:", "no credential was given");
                Volatile.Read(ref errors).Should().Be(0);

                lock (unhandled)
                {
                    unhandled.Should().ContainSingle(raw => raw.Contains("\"type\":\"Warning\""),
                        "Warning has no subscriber here, so it arrives as Unhandled rather than being dropped");
                    unhandled.Should().ContainSingle(raw => raw.Contains("SomeLocalOnlyFrame"),
                        "the SDK has no type for this frame, so it arrives as Unhandled");
                }
            }

            await client.Stop();

            // Stop sends CloseStream as a text frame so the runtime finishes the last turn.
            await WaitUntilAsync(() => server.DataFrames.Any(f => f.IsText && f.Text.Contains("CloseStream")),
                "Stop sends a CloseStream text frame");
        }
        finally
        {
            await client.Stop();
        }
    }

    // ---- Voice Agent: a Settings round trip that takes longer than the connect timeout ----

    [Test]
    public async Task Agent_Should_Deliver_A_Slow_SettingsApplied_And_Local_Frames_Without_Sending_A_KeepAlive()
    {
        // The local runtime can take up to 120 s to answer the first Settings. The connect timeout is 5 s and
        // must not apply once the socket is open, and the SDK must not invent a KeepAlive unless asked to.
        using var server = new LoopbackWebSocketServer();
        var options = new DeepgramWsClientOptions(baseAddress: server.Endpoint, onPrem: true);
        var client = ClientFactory.CreateAgentWebSocketClient(options: options);

        var applied = new TaskCompletionSource<AgentModels.SettingsAppliedResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        var unhandled = new List<string>();
        await client.Subscribe(new EventHandler<AgentModels.SettingsAppliedResponse>((_, e) => applied.TrySetResult(e)));
        await client.Subscribe(new EventHandler<AgentModels.UnhandledResponse>((_, e) => { lock (unhandled) { unhandled.Add(e.Raw ?? ""); } }));

        try
        {
            (await client.Connect(new AgentModels.SettingsSchema())).Should().BeTrue();
            var connection = await WithTimeoutAsync(server.WaitForConnectionAsync(1), "the client reaches the loopback server");
            await Task.Delay(TimeSpan.FromSeconds(6.5));

            applied.Task.IsCompleted.Should().BeFalse("the server has not answered yet");
            client.IsConnected().Should().BeTrue("the 5 s connect timeout does not close an open socket");

            await connection.SendTextAsync("""{"type":"SettingsApplied"}""");
            await connection.SendTextAsync("""{"type":"UserTranscriptUpdate","text":"hel"}""");
            await connection.SendTextAsync("""{"type":"EmotionSelected","emotion":"warm"}""");
            await connection.SendTextAsync("""{"type":"EndOfTurn"}""");

            (await Task.WhenAny(applied.Task, Task.Delay(TimeSpan.FromSeconds(5)))).Should().BeSameAs(applied.Task);
            await WaitUntilAsync(() => { lock (unhandled) { return unhandled.Count == 3; } },
                "the three local-only frames arrive as Unhandled");

            // A local-only frame the runtime expects from the client goes out as an exact text frame.
            await client.SendMessageImmediately(Encoding.UTF8.GetBytes("""{"type":"playback_complete"}"""));
            await WaitUntilAsync(() => server.DataFrames.Any(f => f.IsText && f.Text == """{"type":"playback_complete"}"""),
                "playback_complete reaches the server unchanged");

            server.DataFrames.Where(f => f.IsText).Select(f => f.Text).Should().NotContain(t => t.Contains("KeepAlive"),
                "KeepAlive is opt-in through DeepgramWsClientOptions.KeepAlive");
        }
        finally
        {
            await client.Stop();
        }
    }
}
