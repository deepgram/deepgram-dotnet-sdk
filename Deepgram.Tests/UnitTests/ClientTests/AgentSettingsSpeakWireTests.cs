// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using Deepgram.Models.Agent.v2.WebSocket;
using Deepgram.Models.Authenticate.v1;
using Deepgram.Tests.Fakes;

namespace Deepgram.Tests.UnitTests.ClientTests;

/// <summary>
/// The exact Settings frame the Agent client puts on the wire for <c>agent.speak</c>. The spec
/// allows a single provider object or an array there. <see cref="Speak.SpeakProviders"/> must
/// arrive as <c>agent.speak:[...]</c>, not as <c>agent.speak.speak:[...]</c>.
/// </summary>
[TestFixture]
public class AgentSettingsSpeakWireTests
{
    private static async Task<JsonElement> SendSettings(Speak speak) =>
        (await SendAgentSection(speak)).GetProperty("speak");

    /// <summary>The <c>agent</c> object of the Settings frame the client sends for this speak config.</summary>
    private static async Task<JsonElement> SendAgentSection(Speak speak)
    {
        using var server = new LoopbackWebSocketServer(async connection =>
        {
            await connection.ReadFrameAsync();
        });
        var options = new DeepgramWsClientOptions(baseAddress: server.Endpoint, onPrem: true);
        var client = ClientFactory.CreateAgentWebSocketClient(options: options);

        var settings = new SettingsSchema();
        settings.Agent.Speak = speak;

        try
        {
            (await client.Connect(settings)).Should().BeTrue();
            var connection = await server.WaitForConnectionAsync(1);
            // The Settings frame is the first data frame the server received.
            var deadline = DateTime.UtcNow.AddSeconds(5);
            while (server.DataFrames.IsEmpty && DateTime.UtcNow < deadline)
            {
                await Task.Delay(10);
            }

            server.DataFrames.TryPeek(out var frame).Should().BeTrue("the client sends Settings on connect");
            using var document = JsonDocument.Parse(frame!.Text);
            document.RootElement.GetProperty("type").GetString().Should().Be("Settings");
            return document.RootElement.GetProperty("agent").Clone();
        }
        finally
        {
            await client.Stop();
        }
    }

    [Test]
    public async Task SpeakProviders_Should_Be_Sent_As_The_Agent_Speak_Array()
    {
        var speak = await SendSettings(new Speak
        {
            SpeakProviders = new List<SpeakProviderConfig>
            {
                new() { Provider = new DeepgramSpeakProvider { Model = "aura-2-zeus-en" } },
                new()
                {
                    Provider = new OpenAiSpeakProvider { Model = "tts-1", Voice = "shimmer" },
                    Endpoint = new Endpoint
                    {
                        URL = "https://api.openai.com/v1/audio/speech",
                        Headers = new Dictionary<string, string> { { "authorization", "Bearer {{OPENAI_API_KEY}}" } },
                    },
                },
            },
        });

        using (new AssertionScope())
        {
            speak.ValueKind.Should().Be(JsonValueKind.Array);
            speak.GetArrayLength().Should().Be(2);
            speak[0].GetProperty("provider").GetProperty("type").GetString().Should().Be("deepgram");
            speak[0].GetProperty("provider").GetProperty("model").GetString().Should().Be("aura-2-zeus-en");
            speak[1].GetProperty("provider").GetProperty("type").GetString().Should().Be("open_ai");
            speak[1].GetProperty("provider").GetProperty("voice").GetString().Should().Be("shimmer");
            speak[1].GetProperty("endpoint").GetProperty("url").GetString().Should().Be("https://api.openai.com/v1/audio/speech");
        }
    }

    [Test]
    public async Task A_Single_Speak_Provider_Should_Still_Be_Sent_As_An_Object()
    {
        var speak = await SendSettings(new Speak
        {
            Provider = new DeepgramSpeakProvider { Model = "aura-2-thalia-en" },
        });

        using (new AssertionScope())
        {
            speak.ValueKind.Should().Be(JsonValueKind.Object);
            speak.GetProperty("provider").GetProperty("model").GetString().Should().Be("aura-2-thalia-en");
            speak.TryGetProperty("speak", out _).Should().BeFalse();
        }
    }

    [Test]
    public async Task An_Empty_SpeakProviders_List_Should_Not_Send_An_Empty_Array()
    {
        var agent = await SendAgentSection(new Speak { SpeakProviders = new List<SpeakProviderConfig>() });

        agent.TryGetProperty("speak", out _).Should().BeFalse("an empty list is dropped like any other empty section");
    }

    [Test]
    public async Task An_Empty_SpeakProviders_List_Should_Fall_Back_To_The_Single_Provider()
    {
        var agent = await SendAgentSection(new Speak
        {
            Provider = new DeepgramSpeakProvider { Model = "aura-2-thalia-en" },
            SpeakProviders = new List<SpeakProviderConfig>(),
        });

        using (new AssertionScope())
        {
            var speak = agent.GetProperty("speak");
            speak.ValueKind.Should().Be(JsonValueKind.Object);
            speak.GetProperty("provider").GetProperty("model").GetString().Should().Be("aura-2-thalia-en");
            speak.TryGetProperty("speak", out _).Should().BeFalse();
        }
    }

    [Test]
    public async Task An_Empty_SpeakProviders_List_Should_Fall_Back_To_The_Single_Provider_On_Update()
    {
        using var server = new LoopbackWebSocketServer(async connection =>
        {
            await connection.ReadFrameAsync();
        });
        var options = new DeepgramWsClientOptions(baseAddress: server.Endpoint, onPrem: true);
        var client = ClientFactory.CreateAgentWebSocketClient(options: options);

        try
        {
            (await client.Connect(new SettingsSchema())).Should().BeTrue();
            await client.SendUpdateSpeak(new AgentUpdateSpeakSchema
            {
                Speak = new Speak
                {
                    Provider = new DeepgramSpeakProvider { Model = "aura-2-thalia-en" },
                    SpeakProviders = new List<SpeakProviderConfig>(),
                },
            });

            var deadline = DateTime.UtcNow.AddSeconds(5);
            while (server.DataFrames.Count < 2 && DateTime.UtcNow < deadline)
            {
                await Task.Delay(10);
            }

            var frame = server.DataFrames.Where(f => f.IsText && f.Text.Contains("\"UpdateSpeak\"")).FirstOrDefault();
            frame.Should().NotBeNull("the client sends UpdateSpeak");
            using var document = JsonDocument.Parse(frame!.Text);
            var speak = document.RootElement.GetProperty("speak");

            using (new AssertionScope())
            {
                speak.ValueKind.Should().Be(JsonValueKind.Object);
                speak.GetProperty("provider").GetProperty("model").GetString().Should().Be("aura-2-thalia-en");
                speak.TryGetProperty("speak", out _).Should().BeFalse("the empty list is not sent");
            }
        }
        finally
        {
            await client.Stop();
        }
    }

    [Test]
    public async Task SpeakProviders_Should_Take_Precedence_Over_A_Single_Provider()
    {
        var speak = await SendSettings(new Speak
        {
            Provider = new DeepgramSpeakProvider { Model = "aura-2-thalia-en" },
            SpeakProviders = new List<SpeakProviderConfig>
            {
                new() { Provider = new DeepgramSpeakProvider { Model = "aura-2-zeus-en" } },
            },
        });

        using (new AssertionScope())
        {
            speak.ValueKind.Should().Be(JsonValueKind.Array);
            speak.GetArrayLength().Should().Be(1);
            speak[0].GetProperty("provider").GetProperty("model").GetString().Should().Be("aura-2-zeus-en");
        }
    }
}
