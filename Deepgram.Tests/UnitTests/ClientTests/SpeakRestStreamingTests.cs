// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Sockets;
using Deepgram.Clients.Interfaces.v1;
using Deepgram.Models.Authenticate.v1;
using Deepgram.Models.Exceptions.v1;
using Deepgram.Models.Speak.v1.REST;

namespace Deepgram.Tests.UnitTests.ClientTests;

/// <summary>
/// <c>ToAudioStream</c> hands the audio over as the server sends it. Each test runs against a real
/// loopback HTTP server, because whether the first bytes arrive before the last are made is a property
/// of the connection, not of anything a mock handler can show.
/// </summary>
[TestFixture]
public class SpeakRestStreamingTests
{
    private static ISpeakRESTAudioStreamClient NewClient(int port) =>
        ClientFactory.CreateSpeakRESTAudioStreamClient(options: new DeepgramHttpClientOptions(baseAddress: $"http://127.0.0.1:{port}", onPrem: true));

    private static HttpListener StartListener(out int port)
    {
        for (var attempt = 1; ; attempt++)
        {
            int candidate;
            using (var probe = new TcpListener(IPAddress.Loopback, 0))
            {
                probe.Start();
                candidate = ((IPEndPoint)probe.LocalEndpoint).Port;
            }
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

    // Answers each request with the next status in the list (200 last), and returns how many requests it served.
    // Failure statuses carry a body, because the retry layer reads nothing from a response it discards.
    private static Task<int> ServeStatusesAsync(HttpListener listener, params int[] statuses) => Task.Run(async () =>
    {
        foreach (var status in statuses)
        {
            var context = await listener.GetContextAsync();
            context.Response.StatusCode = status;
            context.Response.ContentType = status == 200 ? "audio/wav" : "application/json";
            var body = status == 200 ? new byte[] { 1 } : System.Text.Encoding.UTF8.GetBytes("{\"err_code\":\"BUSY\",\"err_msg\":\"try again\"}");
            await context.Response.OutputStream.WriteAsync(body, 0, body.Length);
            context.Response.Close();
        }
        return statuses.Length;
    });

    // A server that keeps sending only learns the client left when a write fails. The total stays small enough that a
    // client which never closes cannot block the writes, so a leak fails a test instead of hanging it.
    private static async Task<bool> KeepSendingUntilTheClientIsGoneAsync(HttpListenerResponse response)
    {
        var chunk = new byte[1024];
        for (var i = 0; i < 200; i++)
        {
            try
            {
                await response.OutputStream.WriteAsync(chunk, 0, chunk.Length);
                await response.OutputStream.FlushAsync();
            }
            catch (Exception ex) when (ex is HttpListenerException || ex is IOException || ex is ObjectDisposedException)
            {
                return true;
            }
            await Task.Delay(25);
        }
        return false;
    }

    private static async Task<byte[]> ReadExactlyAsync(Stream stream, int count)
    {
        var buffer = new byte[count];
        var read = 0;
        while (read < count)
        {
            var n = await stream.ReadAsync(buffer, read, count - read);
            if (n == 0)
            {
                break;
            }
            read += n;
        }
        return buffer.AsSpan(0, read).ToArray();
    }

    [Test]
    public async Task ToAudioStream_Should_Return_Audio_Before_The_Clip_Is_Complete()
    {
        using var listener = StartListener(out var port);
        var finish = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var served = Task.Run(async () =>
        {
            var context = await listener.GetContextAsync();
            context.Response.StatusCode = 200;
            context.Response.ContentType = "audio/wav";
            context.Response.SendChunked = true;
            await context.Response.OutputStream.WriteAsync(new byte[] { 1, 2, 3, 4 });
            await context.Response.OutputStream.FlushAsync();
            // The rest of the clip is not made until the test says so.
            await finish.Task;
            await context.Response.OutputStream.WriteAsync(new byte[] { 5, 6 });
            context.Response.Close();
        });

        using var response = await WithTimeoutAsync(
            NewClient(port).ToAudioStream(new TextSource("Ready."), new SpeakSchema { Model = "aura-2-thalia-en" }),
            "the response starts while the server is still making the clip");
        var first = await WithTimeoutAsync(ReadExactlyAsync(response.Stream, 4), "the first bytes arrive before the clip is finished");

        finish.SetResult(true);
        var rest = await WithTimeoutAsync(ReadExactlyAsync(response.Stream, 2), "the rest follows once the server sends it");
        await WithTimeoutAsync(served, "the server finishes");

        using (new AssertionScope())
        {
            first.Should().Equal(1, 2, 3, 4);
            rest.Should().Equal(5, 6);
            response.Stream.CanSeek.Should().BeFalse("the body is the network stream, not a finished copy of it");
            response.ContentType.Should().Be("audio/wav");
        }
    }

    [Test]
    public async Task ToAudioStream_Should_Read_The_Metadata_Headers()
    {
        using var listener = StartListener(out var port);
        var served = Task.Run(async () =>
        {
            var context = await listener.GetContextAsync();
            context.Response.StatusCode = 200;
            context.Response.ContentType = "audio/mpeg";
            context.Response.SendChunked = true;
            context.Response.Headers["Date"] = "Tue, 15 Nov 1994 08:12:31 GMT";
            context.Response.Headers["dg-request-id"] = "req-1";
            context.Response.Headers["dg-model-name"] = "aura-2-thalia-en";
            context.Response.Headers["dg-model-uuid"] = "uuid-1";
            context.Response.Headers["dg-char-count"] = "6";
            await context.Response.OutputStream.WriteAsync(new byte[] { 1 });
            context.Response.Close();
        });

        using var response = await NewClient(port).ToAudioStream(new TextSource("Ready."), new SpeakSchema());
        await WithTimeoutAsync(served, "the server answers");

        using (new AssertionScope())
        {
            response.RequestId.Should().Be("req-1");
            response.ModelName.Should().Be("aura-2-thalia-en");
            response.ModelUUID.Should().Be("uuid-1");
            response.Characters.Should().Be(6);
            response.ContentType.Should().Be("audio/mpeg");
            response.TransferEncoding.Should().Be("chunked");
            response.Date.Should().NotBeNull();
            response.Date!.Value.ToUniversalTime().Should().Be(new DateTime(1994, 11, 15, 8, 12, 31, DateTimeKind.Utc));
        }
    }

    [Test]
    public async Task ToAudioStream_Should_Leave_Metadata_Null_When_A_Local_Server_Sends_None_Or_Junk()
    {
        using var listener = StartListener(out var port);
        var served = Task.Run(async () =>
        {
            var context = await listener.GetContextAsync();
            context.Response.StatusCode = 200;
            context.Response.ContentType = "audio/wav";
            context.Response.Headers["dg-char-count"] = "not-a-number";
            context.Response.Headers["Date"] = "not a date";
            await context.Response.OutputStream.WriteAsync(new byte[] { 1 });
            context.Response.Close();
        });

        using var response = await NewClient(port).ToAudioStream(new TextSource("Ready."), new SpeakSchema());
        await WithTimeoutAsync(served, "the server answers");

        using (new AssertionScope())
        {
            response.Characters.Should().BeNull("a character count that is not a number is not an error");
            response.RequestId.Should().BeNull();
            response.ModelName.Should().BeNull();
            response.ContentType.Should().Be("audio/wav");
            response.Date.Should().BeNull("a date that does not parse is not an error");
        }
    }

    [Test]
    public async Task ToAudioStream_Should_Throw_The_Servers_Reason_On_A_Failure_Status()
    {
        using var listener = StartListener(out var port);
        var served = Task.Run(async () =>
        {
            var context = await listener.GetContextAsync();
            context.Response.StatusCode = 400;
            context.Response.ContentType = "application/json";
            await context.Response.OutputStream.WriteAsync(System.Text.Encoding.UTF8.GetBytes("{\"err_code\":\"INVALID_MODEL\",\"err_msg\":\"model is not installed\"}"));
            context.Response.Close();
        });

        Func<Task> act = () => NewClient(port).ToAudioStream(new TextSource("Ready."), new SpeakSchema());

        var thrown = await act.Should().ThrowAsync<DeepgramRESTException>("the server refused the request with a Deepgram error body");
        thrown.Which.ErrCode.Should().Be("INVALID_MODEL", "the error body was read into the exception, not passed along as raw text");
        thrown.Which.ErrMsg.Should().Contain("model is not installed", "the server's own reason reaches the caller");
        await WithTimeoutAsync(served, "the server answers");
    }

    [Test]
    public async Task ToAudioStream_Should_Retry_A_503_Before_The_Response_Starts()
    {
        using var listener = StartListener(out var port);
        var served = ServeStatusesAsync(listener, 503, 503, 200);

        using var response = await NewClient(port).ToAudioStream(new TextSource("Ready."), new SpeakSchema());

        (await WithTimeoutAsync(served, "the server answers three times", 30)).Should().Be(3, "two 503s are retried and the third attempt succeeds");
        (await ReadExactlyAsync(response.Stream, 1)).Should().Equal(1);
    }

    [Test]
    public async Task ToAudioStream_Should_Retry_A_429_Before_The_Response_Starts_On_Net8_And_Later()
    {
        // netstandard2.0 uses a policy that does not retry 429; this project runs on net8.0 only
        using var listener = StartListener(out var port);
        var served = ServeStatusesAsync(listener, 429, 200);

        using var response = await NewClient(port).ToAudioStream(new TextSource("Ready."), new SpeakSchema());

        (await WithTimeoutAsync(served, "the server answers twice", 30)).Should().Be(2, "a 429 is retried and the second attempt succeeds");
    }

    [Test]
    public async Task ToAudioStream_Should_Not_Retry_A_400()
    {
        using var listener = StartListener(out var port);
        var served = ServeStatusesAsync(listener, 400);

        Func<Task> act = () => NewClient(port).ToAudioStream(new TextSource("Ready."), new SpeakSchema());

        await act.Should().ThrowAsync<DeepgramRESTException>("a client error is final");
        (await WithTimeoutAsync(served, "the server answers once")).Should().Be(1, "a 400 is not retried");
    }

    [Test]
    public async Task ToAudioStream_Should_Close_The_Connection_When_The_Response_Is_Disposed()
    {
        using var listener = StartListener(out var port);
        var clientGone = Task.Run(async () =>
        {
            var context = await listener.GetContextAsync();
            context.Response.StatusCode = 200;
            context.Response.SendChunked = true;
            return await KeepSendingUntilTheClientIsGoneAsync(context.Response);
        });

        var response = await NewClient(port).ToAudioStream(new TextSource("Ready."), new SpeakSchema());
        var first = new byte[1];
        (await response.Stream.ReadAsync(first, 0, 1)).Should().Be(1, "the audio had started before the response was disposed");
        response.Dispose();

        await WithTimeoutAsync(clientGone, "the server notices the client closed the connection", 15);
        (await clientGone).Should().BeTrue("disposing the response closes the connection instead of leaving it open");
    }

    [Test]
    public async Task ToAudioStream_Should_Give_Up_When_The_Body_Of_A_Failure_Response_Stalls()
    {
        using var listener = StartListener(out var port);
        var gaveUp = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var clientGone = Task.Run(async () =>
        {
            var context = await listener.GetContextAsync();
            context.Response.StatusCode = 400;
            context.Response.SendChunked = true;
            await context.Response.OutputStream.WriteAsync(new byte[] { (byte)'{' }, 0, 1);
            await context.Response.OutputStream.FlushAsync();
            await gaveUp.Task;
            return await KeepSendingUntilTheClientIsGoneAsync(context.Response);
        });

        using var giveUp = new CancellationTokenSource();
        giveUp.CancelAfter(TimeSpan.FromSeconds(1.5));
        var call = NewClient(port).ToAudioStream(new TextSource("Ready."), new SpeakSchema(), giveUp);

        (await Task.WhenAny(call, Task.Delay(TimeSpan.FromSeconds(10)))).Should().BeSameAs(call, "a stalled error body must not hang the caller");
        Func<Task> act = () => call;
        await act.Should().ThrowAsync<OperationCanceledException>();
        gaveUp.SetResult(true);

        await WithTimeoutAsync(clientGone, "the server notices the client closed the connection", 15);
        (await clientGone).Should().BeTrue("giving up on the error body releases the connection");
    }

    [Test]
    public async Task ToAudioStream_Should_Let_A_Read_Give_Up_When_The_Audio_Stalls()
    {
        using var listener = StartListener(out var port);
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var served = Task.Run(async () =>
        {
            var context = await listener.GetContextAsync();
            context.Response.StatusCode = 200;
            context.Response.SendChunked = true;
            await context.Response.OutputStream.WriteAsync(new byte[] { 1, 2 });
            await context.Response.OutputStream.FlushAsync();
            // The server then goes quiet, as a slow model does.
            await release.Task;
            try { context.Response.Abort(); } catch (ObjectDisposedException) { }
        });

        using var response = await NewClient(port).ToAudioStream(new TextSource("Ready."), new SpeakSchema());
        var first = await WithTimeoutAsync(ReadExactlyAsync(response.Stream, 2), "the first bytes arrive");

        using var stalled = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));
        Func<Task> act = () => response.Stream.ReadAsync(new byte[16], 0, 16, stalled.Token);

        first.Should().Equal(1, 2);
        await WithTimeoutAsync(act.Should().ThrowAsync<OperationCanceledException>(), "a read with a token stops waiting for a stalled server");
        release.SetResult(true);
        await WithTimeoutAsync(served, "the server finishes");
    }

    [Test]
    public async Task ToAudioStream_Should_Stop_Waiting_When_The_Caller_Cancels_Before_The_Response_Starts()
    {
        using var listener = StartListener(out var port);
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var clientGone = Task.Run(async () =>
        {
            var context = await listener.GetContextAsync();
            await release.Task;
            context.Response.StatusCode = 200;
            context.Response.SendChunked = true;
            return await KeepSendingUntilTheClientIsGoneAsync(context.Response);
        });

        using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));
        Func<Task> act = () => NewClient(port).ToAudioStream(new TextSource("Ready."), new SpeakSchema(), cancel);

        await WithTimeoutAsync(act.Should().ThrowAsync<OperationCanceledException>(), "the caller's token ends the wait");
        release.SetResult(true);

        await WithTimeoutAsync(clientGone, "the server notices the client closed the connection", 15);
        (await clientGone).Should().BeTrue("cancelling before the response starts releases the connection");
    }

    [Test]
    public async Task ToAudioStream_Should_Reject_A_Schema_With_A_CallBack()
    {
        var client = NewClient(1);

        Func<Task> act = () => client.ToAudioStream(new TextSource("Ready."), new SpeakSchema { CallBack = "https://example.com/hook" });

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Test]
    public async Task ToAudioStream_Should_Keep_Delivering_Audio_When_The_Callers_Token_Fires_After_The_Response_Starts()
    {
        using var listener = StartListener(out var port);
        var served = Task.Run(async () =>
        {
            var context = await listener.GetContextAsync();
            context.Response.StatusCode = 200;
            context.Response.SendChunked = true;
            await context.Response.OutputStream.WriteAsync(new byte[] { 1, 2 });
            await context.Response.OutputStream.FlushAsync();
            // The token below fires while the server is still making the rest of the clip.
            await Task.Delay(800);
            await context.Response.OutputStream.WriteAsync(new byte[] { 3, 4 });
            context.Response.Close();
        });

        using var token = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        using var response = await NewClient(port).ToAudioStream(new TextSource("Ready."), new SpeakSchema(), token);
        token.CancelAfter(TimeSpan.FromMilliseconds(200));

        var all = await WithTimeoutAsync(ReadExactlyAsync(response.Stream, 4), "audio keeps arriving after the caller's token fires");
        await WithTimeoutAsync(served, "the server finishes");

        all.Should().Equal(1, 2, 3, 4);
        token.IsCancellationRequested.Should().BeTrue("the token did fire before the clip finished");
    }

    [Test]
    public async Task ToAudioStream_Should_Report_A_Missing_Content_Type_As_Null()
    {
        using var listener = StartListener(out var port);
        var served = Task.Run(async () =>
        {
            var context = await listener.GetContextAsync();
            context.Response.StatusCode = 200;
            await context.Response.OutputStream.WriteAsync(new byte[] { 1 });
            context.Response.Close();
        });

        using var response = await NewClient(port).ToAudioStream(new TextSource("Ready."), new SpeakSchema());
        await WithTimeoutAsync(served, "the server answers");

        response.ContentType.Should().BeNull("a server that sends no content type is not the same as one that sends an empty one");
    }

    [Test]
    public void The_Existing_Speak_Rest_Interface_And_Factory_Method_Should_Be_Unchanged()
    {
        // Adding a member to ISpeakRESTClient, or changing what CreateSpeakRESTClient returns, would break
        // code compiled against an earlier release. ToAudioStream lives on a derived interface instead.
        using (new AssertionScope())
        {
            typeof(ISpeakRESTClient).GetMembers().Select(m => m.Name).Should().BeEquivalentTo(new[] { "ToStream", "ToFile", "StreamCallBack" },
                "a new member on the existing interface breaks anyone who implements it");
            typeof(ISpeakRESTAudioStreamClient).GetMembers().Select(m => m.Name).Should().BeEquivalentTo(new[] { "ToAudioStream" },
                "only the derived interface's own member; ISpeakRESTClient's members are not redeclared on it");
            typeof(ClientFactory).GetMethod(nameof(ClientFactory.CreateSpeakRESTClient), new[] { typeof(string), typeof(DeepgramHttpClientOptions), typeof(string) })!
                .ReturnType.Should().Be(typeof(ISpeakRESTClient));
            typeof(ISpeakRESTAudioStreamClient).GetMethod("ToAudioStream").Should().NotBeNull();
            typeof(ISpeakRESTAudioStreamClient).Should().Implement<ISpeakRESTClient>();
        }
    }

    [Test]
    public void CreateSpeakRESTAudioStreamClient_Should_Return_A_Client_That_Is_Also_A_Speak_Rest_Client()
    {
        var client = ClientFactory.CreateSpeakRESTAudioStreamClient(options: new DeepgramHttpClientOptions(baseAddress: "http://127.0.0.1:1", onPrem: true));

        client.Should().BeAssignableTo<ISpeakRESTClient>();
    }
}
