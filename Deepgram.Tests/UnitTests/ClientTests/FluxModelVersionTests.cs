// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using System.Net.WebSockets;

using Deepgram.Clients.Flux.WebSocket;
using Deepgram.Models.Authenticate.v1;
using Deepgram.Models.Flux.WebSocket;

namespace Deepgram.Tests.UnitTests.ClientTests;

/// <summary>
/// Flux STT versioned model names and the Connected <c>model_info</c> field.
/// </summary>
public class FluxModelVersionTests
{
    private const string RequestId = "550e8400-e29b-41d4-a716-446655440000";
    private const string ModelUuid = "7f9c2f5e-3c1a-4c38-9a1e-2b7d1f0c6a11";

    [TestCase("flux-general-en", "model=flux-general-en")]
    [TestCase("flux-general-en-v1.0", "model=flux-general-en-v1.0")]
    [TestCase("flux-general-en-v1.5", "model=flux-general-en-v1.5")]
    [TestCase("flux-general-multi", "model=flux-general-multi")]
    [TestCase("flux-general-multi-v1.0", "model=flux-general-multi-v1.0")]
    [TestCase("flux-general-multi-v1.5", "model=flux-general-multi-v1.5")]
    [TestCase("flux-general-xx-v9.9", "model=flux-general-xx-v9.9")]
    public void BuildQueryString_Should_Send_Model_Name_Unchanged(string model, string expected)
    {
        var query = Client.BuildQueryString(new FluxSchema { Model = model });

        query.Should().Be(expected);
    }

    [Test]
    public void BuildQueryString_Should_Send_Keyterms_And_Language_Hints_With_Versioned_Multilingual_Model()
    {
        var schema = new FluxSchema
        {
            Model = "flux-general-multi-v1.5",
            Keyterm = new List<string> { "Deepgram", "customer service" },
            LanguageHint = new List<string> { "en", "es" },
        };

        var query = Client.BuildQueryString(schema);

        query.Should().Be(
            "model=flux-general-multi-v1.5&keyterm=Deepgram&keyterm=customer+service&language_hint=en&language_hint=es");
    }

    [Test]
    public async Task SendConfigure_Should_Send_Exact_Keyterms_And_Language_Hints_Frame()
    {
        var options = new DeepgramWsClientOptions(new Faker().Random.Guid().ToString()) { OnPrem = true };
        var client = Substitute.For<Client>(options.ApiKey, options);
        byte[]? sent = null;
        client.When(x => x.SendMessageImmediately(Arg.Any<byte[]>(), Arg.Any<int>(), Arg.Any<CancellationTokenSource>()))
              .DoNotCallBase();
        client.When(x => x.SendMessageImmediately(Arg.Any<byte[]>(), Arg.Any<int>(), Arg.Any<CancellationTokenSource>()))
              .Do(call => sent = call.Arg<byte[]>());

        await client.SendConfigure(new ConfigureSchema
        {
            Keyterms = new List<string> { "Deepgram", "customer service" },
            LanguageHints = new List<string> { "en", "es" },
        });

        sent.Should().NotBeNull();
        // The client sends indented JSON; compact it (whitespace only, key order and values
        // unchanged) so the assertion does not depend on the platform's line endings.
        Compact(sent!).Should().Be(
            "{\"type\":\"Configure\",\"keyterms\":[\"Deepgram\",\"customer service\"],\"language_hints\":[\"en\",\"es\"]}");
    }

    [Test]
    public void ConnectedResponse_Should_Parse_Model_Info()
    {
        var json = $"{{\"type\":\"Connected\",\"request_id\":\"{RequestId}\",\"sequence_id\":0," +
                   $"\"model_info\":[{{\"uuid\":\"{ModelUuid}\",\"name\":\"flux-general-en-v1.5\"}}]}}";

        var response = JsonSerializer.Deserialize<ConnectedResponse>(json);

        response.Should().NotBeNull();
        response!.ModelInfo.Should().ContainSingle();
        response.ModelInfo![0].Uuid.Should().Be(ModelUuid);
        response.ModelInfo[0].Name.Should().Be("flux-general-en-v1.5");
    }

    [Test]
    public void ConnectedResponse_Without_Model_Info_Should_Parse_With_Null_ModelInfo()
    {
        var json = $"{{\"type\":\"Connected\",\"request_id\":\"{RequestId}\",\"sequence_id\":0}}";

        var response = JsonSerializer.Deserialize<ConnectedResponse>(json);

        response.Should().NotBeNull();
        response!.RequestId.Should().Be(RequestId);
        response.SequenceId.Should().Be(0);
        response.ModelInfo.Should().BeNull();
        response.ToString().Should().NotContain("model_info",
            "an absent model_info must stay absent when the response is serialized again");
    }

    [Test]
    public async Task ProcessTextMessage_Should_Dispatch_Connected_With_And_Without_Model_Info()
    {
        var options = new DeepgramWsClientOptions(new Faker().Random.Guid().ToString()) { OnPrem = true };
        var client = new FluxWebSocketClient(options.ApiKey, options);
        var received = new List<ConnectedResponse>();
        var mutex = new object();

        await client.Subscribe(new EventHandler<ConnectedResponse>((_, e) =>
        {
            lock (mutex)
            {
                received.Add(e);
            }
        }));

        var frames = new[]
        {
            $"{{\"type\":\"Connected\",\"request_id\":\"{RequestId}\",\"sequence_id\":0," +
            $"\"model_info\":[{{\"uuid\":\"{ModelUuid}\",\"name\":\"flux-general-multi-v1.5\"}}]}}",
            $"{{\"type\":\"Connected\",\"request_id\":\"{RequestId}\",\"sequence_id\":0}}",
        };
        var result = new WebSocketReceiveResult(1, WebSocketMessageType.Text, true);
        foreach (var frame in frames)
        {
            using var ms = new MemoryStream(Encoding.UTF8.GetBytes(frame));
            client.ProcessTextMessage(result, ms);
        }

        received.Should().HaveCount(2);
        received[0].ModelInfo.Should().ContainSingle()
            .Which.Name.Should().Be("flux-general-multi-v1.5");
        received[1].ModelInfo.Should().BeNull();
    }

    [Test]
    public void TurnInfoResponse_Should_Parse_Per_Word_Language_When_Present()
    {
        var json = $"{{\"type\":\"TurnInfo\",\"request_id\":\"{RequestId}\",\"sequence_id\":14," +
                   "\"event\":\"EndOfTurn\",\"turn_index\":1,\"audio_window_start\":1.3,\"audio_window_end\":3.4," +
                   "\"transcript\":\"mi bank\",\"words\":[" +
                   "{\"word\":\"mi\",\"confidence\":0.96,\"start\":2.1,\"end\":2.26,\"language\":\"es\"}," +
                   "{\"word\":\"bank\",\"confidence\":0.95,\"start\":2.34,\"end\":2.58,\"language\":\"en\"}," +
                   "{\"word\":\"ok\",\"confidence\":0.9}]," +
                   "\"end_of_turn_confidence\":0.9}";

        var response = JsonSerializer.Deserialize<TurnInfoResponse>(json);

        response.Should().NotBeNull();
        response!.Words.Should().HaveCount(3);
        response.Words![0].Language.Should().Be("es");
        response.Words[1].Language.Should().Be("en");
        response.Words[2].Language.Should().BeNull();
        response.Words[2].ToString().Should().NotContain("language",
            "an absent per-word language must stay absent when the word is serialized again");
    }

    private static string Compact(byte[] json)
    {
        using var doc = JsonDocument.Parse(json);
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions
        {
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        }))
        {
            doc.WriteTo(writer);
        }
        return Encoding.UTF8.GetString(stream.ToArray());
    }
}
