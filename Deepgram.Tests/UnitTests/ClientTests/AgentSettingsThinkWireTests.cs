// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using Deepgram.Models.Agent.v2.WebSocket;
using Deepgram.Models.Authenticate.v1;
using Deepgram.Tests.Fakes;

namespace Deepgram.Tests.UnitTests.ClientTests;

/// <summary>
/// The exact Settings frame the Agent client puts on the wire for <c>agent.think</c>. The spec
/// allows a single think object or an array there. <see cref="Think.ThinkProviders"/> must
/// arrive as <c>agent.think:[...]</c>, not as <c>agent.think.think:[...]</c>.
/// </summary>
[TestFixture]
public class AgentSettingsThinkWireTests
{
    private static async Task<JsonElement> SendSettings(Think think) =>
        (await SendAgentSection(think)).GetProperty("think");

    /// <summary>The <c>agent</c> object of the Settings frame the client sends for this think config.</summary>
    private static async Task<JsonElement> SendAgentSection(Think think)
    {
        using var server = new LoopbackWebSocketServer(async connection =>
        {
            await connection.ReadFrameAsync();
        });
        var options = new DeepgramWsClientOptions(baseAddress: server.Endpoint, onPrem: true);
        var client = ClientFactory.CreateAgentWebSocketClient(options: options);

        var settings = new SettingsSchema();
        settings.Agent.Think = think;

        try
        {
            (await client.Connect(settings)).Should().BeTrue();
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
    public async Task ThinkProviders_Should_Be_Sent_As_The_Agent_Think_Array()
    {
        var think = await SendSettings(new Think
        {
            ThinkProviders = new List<ThinkProviderConfig>
            {
                new() { Provider = new DeepgramThinkProvider { Model = "phonellm-mini-alpha-2-fp8" }, Prompt = "Be brief" },
                new()
                {
                    Provider = new OpenAiThinkProvider { Model = "gpt-4o-mini", Temperature = 0.4 },
                    Endpoint = new Endpoint
                    {
                        URL = "https://api.openai.com/v1/chat/completions",
                        Headers = new Dictionary<string, string> { { "authorization", "Bearer {{OPENAI_API_KEY}}" } },
                    },
                },
            },
        });

        using (new AssertionScope())
        {
            think.ValueKind.Should().Be(JsonValueKind.Array);
            think.GetArrayLength().Should().Be(2);
            think[0].GetProperty("provider").GetProperty("type").GetString().Should().Be("deepgram");
            think[0].GetProperty("provider").GetProperty("model").GetString().Should().Be("phonellm-mini-alpha-2-fp8");
            think[0].GetProperty("prompt").GetString().Should().Be("Be brief");
            think[1].GetProperty("provider").GetProperty("type").GetString().Should().Be("open_ai");
            think[1].GetProperty("provider").GetProperty("temperature").GetDouble().Should().Be(0.4);
            think[1].GetProperty("endpoint").GetProperty("url").GetString().Should().Be("https://api.openai.com/v1/chat/completions");
        }
    }

    [Test]
    public async Task A_Think_Array_Item_Should_Carry_Its_Own_Functions_And_Context_Length()
    {
        var think = await SendSettings(new Think
        {
            ThinkProviders = new List<ThinkProviderConfig>
            {
                new()
                {
                    Provider = new OpenAiThinkProvider { Model = "gpt-4o-mini" },
                    ContextLength = "max",
                    Functions = new List<Function>
                    {
                        new()
                        {
                            Name = "get_weather",
                            Description = "Look up the weather for a city",
                            Parameters = new Dictionary<string, object> { { "type", "object" } },
                            DeferUntilEot = true,
                        },
                    },
                },
                new() { Provider = new DeepgramThinkProvider { Model = "phonellm-mini-alpha-2-fp8" }, ContextLength = 4096 },
            },
        });

        using (new AssertionScope())
        {
            think.ValueKind.Should().Be(JsonValueKind.Array);

            var functions = think[0].GetProperty("functions");
            functions.ValueKind.Should().Be(JsonValueKind.Array);
            functions.GetArrayLength().Should().Be(1);
            functions[0].GetProperty("name").GetString().Should().Be("get_weather");
            functions[0].GetProperty("description").GetString().Should().Be("Look up the weather for a city");
            functions[0].GetProperty("parameters").GetProperty("type").GetString().Should().Be("object");
            functions[0].GetProperty("defer_until_eot").GetBoolean().Should().BeTrue();

            think[0].GetProperty("context_length").GetString().Should().Be("max");
            think[1].GetProperty("context_length").GetInt32().Should().Be(4096);
            think[1].TryGetProperty("functions", out _).Should().BeFalse("an item sends only what it sets");
        }
    }

    [Test]
    public async Task A_Think_Array_Item_Cannot_Carry_A_Nested_Think_Array()
    {
        var think = await SendSettings(new Think
        {
            ThinkProviders = new List<ThinkProviderConfig>
            {
                new() { Provider = new OpenAiThinkProvider { Model = "gpt-4o-mini" } },
            },
        });

        using (new AssertionScope())
        {
            think.ValueKind.Should().Be(JsonValueKind.Array);
            think[0].TryGetProperty("think", out _).Should()
                .BeFalse("ThinkProviderConfig has no array property, so agent.think[n].think cannot be built");
        }
    }

    [Test]
    public async Task A_Single_Think_Object_Should_Still_Be_Sent_As_An_Object()
    {
        var think = await SendSettings(new Think
        {
            Provider = new OpenAiThinkProvider { Model = "gpt-4o-mini" },
            Prompt = "You are helpful",
        });

        using (new AssertionScope())
        {
            think.ValueKind.Should().Be(JsonValueKind.Object);
            think.GetProperty("provider").GetProperty("model").GetString().Should().Be("gpt-4o-mini");
            think.GetProperty("prompt").GetString().Should().Be("You are helpful");
            think.TryGetProperty("think", out _).Should().BeFalse();
        }
    }

    [Test]
    public async Task An_Empty_ThinkProviders_List_Should_Not_Send_An_Empty_Array()
    {
        var agent = await SendAgentSection(new Think { ThinkProviders = new List<ThinkProviderConfig>() });

        agent.TryGetProperty("think", out _).Should().BeFalse("an empty list is dropped like any other empty section");
    }

    [Test]
    public async Task An_Empty_ThinkProviders_List_Should_Fall_Back_To_The_Single_Provider()
    {
        var agent = await SendAgentSection(new Think
        {
            Provider = new DeepgramThinkProvider { Model = "phonellm-mini-alpha-2-fp8" },
            ThinkProviders = new List<ThinkProviderConfig>(),
        });

        using (new AssertionScope())
        {
            var think = agent.GetProperty("think");
            think.ValueKind.Should().Be(JsonValueKind.Object);
            think.GetProperty("provider").GetProperty("model").GetString().Should().Be("phonellm-mini-alpha-2-fp8");
            think.TryGetProperty("think", out _).Should().BeFalse();
        }
    }

    [Test]
    public async Task ThinkProviders_Should_Take_Precedence_Over_A_Single_Provider()
    {
        var think = await SendSettings(new Think
        {
            Provider = new OpenAiThinkProvider { Model = "gpt-4o-mini" },
            ThinkProviders = new List<ThinkProviderConfig>
            {
                new() { Provider = new DeepgramThinkProvider { Model = "phonellm-mini-alpha-2-fp8" } },
            },
        });

        using (new AssertionScope())
        {
            think.ValueKind.Should().Be(JsonValueKind.Array);
            think.GetArrayLength().Should().Be(1);
            think[0].GetProperty("provider").GetProperty("type").GetString().Should().Be("deepgram");
        }
    }

    /// <summary>
    /// Sends <paramref name="schema"/> through the public <c>SendUpdateThink</c> (so validation runs) and returns the
    /// <c>UpdateThink</c> frame the server received.
    /// </summary>
    private static async Task<JsonElement> SendUpdateThink(AgentUpdateThinkSchema schema)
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
            await client.SendUpdateThink(schema);

            var deadline = DateTime.UtcNow.AddSeconds(5);
            while (server.DataFrames.Count < 2 && DateTime.UtcNow < deadline)
            {
                await Task.Delay(10);
            }

            var frame = server.DataFrames.Where(f => f.IsText && f.Text.Contains("\"UpdateThink\"")).FirstOrDefault();
            frame.Should().NotBeNull("the client sends UpdateThink");
            using var document = JsonDocument.Parse(frame!.Text);
            return document.RootElement.Clone();
        }
        finally
        {
            await client.Stop();
        }
    }

    [Test]
    public async Task SendUpdateThink_Should_Send_ThinkProviders_As_The_Think_Array()
    {
        var root = await SendUpdateThink(new AgentUpdateThinkSchema
        {
            Think = new Think
            {
                ThinkProviders = new List<ThinkProviderConfig>
                {
                    new() { Provider = new DeepgramThinkProvider { Model = "phonellm-mini-alpha-2-fp8" } },
                    new() { Provider = new OpenAiThinkProvider { Model = "gpt-4o-mini" } },
                },
            },
        });

        using (new AssertionScope())
        {
            root.GetProperty("type").GetString().Should().Be("UpdateThink");
            root.GetProperty("think").ValueKind.Should().Be(JsonValueKind.Array);
            root.GetProperty("think").GetArrayLength().Should().Be(2);
            root.GetProperty("think")[1].GetProperty("provider").GetProperty("model").GetString().Should().Be("gpt-4o-mini");
        }
    }

    [Test]
    public async Task SendUpdateThink_Should_Reject_A_ThinkProviders_Item_Without_A_Model()
    {
        var client = ClientFactory.CreateAgentWebSocketClient(options: new DeepgramWsClientOptions(onPrem: true));
        var schema = new AgentUpdateThinkSchema
        {
            Think = new Think
            {
                ThinkProviders = new List<ThinkProviderConfig>
                {
                    new() { Provider = new DeepgramThinkProvider { Model = "phonellm-mini-alpha-2-fp8" } },
                    new() { Provider = new OpenAiThinkProvider() },
                },
            },
        };

        await client.Invoking(c => c.SendUpdateThink(schema)).Should().ThrowAsync<ArgumentException>();
    }

    [Test]
    public async Task SendUpdateThink_Should_Reject_An_Empty_ThinkProviders_List_With_No_Single_Provider()
    {
        var client = ClientFactory.CreateAgentWebSocketClient(options: new DeepgramWsClientOptions(onPrem: true));
        var schema = new AgentUpdateThinkSchema { Think = new Think { ThinkProviders = new List<ThinkProviderConfig>() } };

        await client.Invoking(c => c.SendUpdateThink(schema)).Should().ThrowAsync<ArgumentException>();
    }

    [Test]
    public async Task An_Empty_ThinkProviders_List_Should_Fall_Back_To_The_Single_Provider_On_Update()
    {
        var root = await SendUpdateThink(new AgentUpdateThinkSchema
        {
            Think = new Think
            {
                Provider = new DeepgramThinkProvider { Model = "phonellm-mini-alpha-2-fp8" },
                ThinkProviders = new List<ThinkProviderConfig>(),
            },
        });

        using (new AssertionScope())
        {
            var think = root.GetProperty("think");
            think.ValueKind.Should().Be(JsonValueKind.Object);
            think.GetProperty("provider").GetProperty("model").GetString().Should().Be("phonellm-mini-alpha-2-fp8");
            think.TryGetProperty("think", out _).Should().BeFalse("the empty list is not sent");
        }
    }
}
