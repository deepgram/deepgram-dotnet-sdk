// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using Deepgram.Models.Listen.v2.WebSocket;

namespace Deepgram.Tests.UnitTests.ClientTests;

public class ListenV1ConfigureLiveIntegrationTests
{
    [Test]
    public async Task Live_ListenV1_Configure_Keyterms_Should_Not_Return_Error()
    {
        var apiKey = GlobalTestEnvironment.DeepgramApiKeyAtStartup
            ?? Environment.GetEnvironmentVariable("DEEPGRAM_API_KEY");
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            Assert.Ignore("DEEPGRAM_API_KEY is not set. Skipping Listen v1 Configure integration test.");
        }

        var client = new ListenWebSocketClient(apiKey);
        ErrorResponse? error = null;
        await client.Subscribe(new EventHandler<ErrorResponse>((_, response) => error = response));

        try
        {
            await client.Connect(new LiveSchema { Model = "nova-3", InterimResults = true });
            client.IsConnected().Should().BeTrue();
            await client.SendConfigure(new ConfigureSchema { Keyterms = new List<string> { "Deepgram" } });
            await Task.Delay(TimeSpan.FromSeconds(1));

            error.Should().BeNull();
        }
        finally
        {
            await client.Stop();
        }
    }

    [Test]
    public async Task Live_ListenV1_Configure_Should_Answer_With_ConfigureSuccess_On_Nova3()
    {
        var apiKey = GlobalTestEnvironment.DeepgramApiKeyAtStartup
            ?? Environment.GetEnvironmentVariable("DEEPGRAM_API_KEY");
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            Assert.Ignore("DEEPGRAM_API_KEY is not set. Skipping Listen v1 ConfigureSuccess integration test.");
        }

        var client = ClientFactory.CreateListenConfigureClient(apiKey);
        var success = new TaskCompletionSource<ConfigureSuccessResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        var failure = new TaskCompletionSource<ConfigureFailureResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        await client.Subscribe(new EventHandler<ConfigureSuccessResponse>((_, response) => success.TrySetResult(response)));
        await client.Subscribe(new EventHandler<ConfigureFailureResponse>((_, response) => failure.TrySetResult(response)));

        try
        {
            await client.Connect(new LiveSchema { Model = "nova-3", InterimResults = true });
            client.IsConnected().Should().BeTrue();
            await client.SendConfigure(new ConfigureSchema { Keyterms = new List<string> { "Deepgram" } });

            (await Task.WhenAny(success.Task, failure.Task, Task.Delay(TimeSpan.FromSeconds(10)))).Should().Be(success.Task,
                "a Nova-3 stream must accept a keyterm update");
            var response = await success.Task;
            response.RequestId.Should().NotBeNullOrEmpty();
            response.Keyterms.Should().Equal("Deepgram");
        }
        finally
        {
            await client.Stop();
        }
    }

    [Test]
    public async Task Live_ListenV1_Configure_Should_Answer_With_ConfigureFailure_On_Nova2()
    {
        var apiKey = GlobalTestEnvironment.DeepgramApiKeyAtStartup
            ?? Environment.GetEnvironmentVariable("DEEPGRAM_API_KEY");
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            Assert.Ignore("DEEPGRAM_API_KEY is not set. Skipping Listen v1 ConfigureFailure integration test.");
        }

        var client = ClientFactory.CreateListenConfigureClient(apiKey);
        var success = new TaskCompletionSource<ConfigureSuccessResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        var failure = new TaskCompletionSource<ConfigureFailureResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        await client.Subscribe(new EventHandler<ConfigureSuccessResponse>((_, response) => success.TrySetResult(response)));
        await client.Subscribe(new EventHandler<ConfigureFailureResponse>((_, response) => failure.TrySetResult(response)));

        try
        {
            await client.Connect(new LiveSchema { Model = "nova-2", InterimResults = true });
            client.IsConnected().Should().BeTrue();
            await client.SendConfigure(new ConfigureSchema { Keyterms = new List<string> { "Deepgram" } });

            (await Task.WhenAny(success.Task, failure.Task, Task.Delay(TimeSpan.FromSeconds(10)))).Should().Be(failure.Task,
                "a model other than Nova-3 must reject a keyterm update");
            var response = await failure.Task;
            response.Code.Should().Be(ConfigureFailureCodes.KeytermsNotSupported);
            response.Description.Should().NotBeNullOrEmpty();
            client.IsConnected().Should().BeTrue("a rejected Configure leaves the stream open");
        }
        finally
        {
            await client.Stop();
        }
    }
}
