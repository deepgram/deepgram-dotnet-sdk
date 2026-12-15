// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

namespace Deepgram.Models.Agent.v2.WebSocket;

/// <summary>
/// Updates the active speech-to-text configuration during an Agent session.
/// </summary>
public class AgentUpdateListenSchema
{
    [JsonPropertyName("type")]
    public string Type { get; } = AgentClientTypes.UpdateListen;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("listen")]
    public Listen? Listen { get; set; }

    public override string ToString() => JsonSerializer.Serialize(this, JsonSerializeOptions.DefaultOptions);
}

/// <summary>
/// Updates the active Think configuration during an Agent session. The protocol accepts either a
/// single <see cref="Think"/> object or an array of Think configurations.
/// </summary>
public class AgentUpdateThinkSchema
{
    [JsonPropertyName("type")]
    public string Type { get; } = AgentClientTypes.UpdateThink;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("think")]
    public object? Think { get; set; }

    public override string ToString()
    {
        // Think.ThinkProviders serializes as {"think":[...]}. UpdateThink takes the list directly as
        // its think payload, the same as UpdateSpeak and the Settings message.
        if (Think is Think { ThinkProviders: not null } think)
        {
            return think.ThinkProviders.Count > 0
                ? JsonSerializer.Serialize(new { type = Type, think = think.ThinkProviders }, JsonSerializeOptions.DefaultOptions)
                // An empty list counts as not set: send the single think object without the empty list.
                : JsonSerializer.Serialize(new { type = Type, think = think with { ThinkProviders = null } }, JsonSerializeOptions.DefaultOptions);
        }

        return JsonSerializer.Serialize(this, JsonSerializeOptions.DefaultOptions);
    }
}

/// <summary>
/// Replaces the active Think Live provider configuration during an Agent session.
/// </summary>
public class AgentUpdateThinkLiveSchema
{
    [JsonPropertyName("type")]
    public string Type { get; } = AgentClientTypes.UpdateThinkLive;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("think_live")]
    public ThinkLiveSettings? ThinkLive { get; set; }

    public override string ToString() => JsonSerializer.Serialize(this, JsonSerializeOptions.DefaultOptions);
}

/// <summary>
/// Updates the active text-to-speech configuration during an Agent session. The protocol accepts
/// either a single <see cref="Speak"/> object or an array of Speak configurations.
/// </summary>
public class AgentUpdateSpeakSchema
{
    [JsonPropertyName("type")]
    public string Type { get; } = AgentClientTypes.UpdateSpeak;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("speak")]
    public object? Speak { get; set; }

    public override string ToString()
    {
        // Speak.SpeakProviders serializes as {"speak":[...]}. UpdateSpeak takes the provider list
        // directly as its speak payload, and so does the Settings message (see the Agent client).
        if (Speak is Speak { SpeakProviders: not null } speak)
        {
            return speak.SpeakProviders.Count > 0
                ? JsonSerializer.Serialize(new { type = Type, speak = speak.SpeakProviders }, JsonSerializeOptions.DefaultOptions)
                // An empty list counts as not set: send the single speak object without the empty list.
                : JsonSerializer.Serialize(new { type = Type, speak = speak with { SpeakProviders = null } }, JsonSerializeOptions.DefaultOptions);
        }

        return JsonSerializer.Serialize(this, JsonSerializeOptions.DefaultOptions);
    }
}

/// <summary>
/// Updates the Agent system prompt during an active session.
/// </summary>
public class AgentUpdatePromptSchema
{
    [JsonPropertyName("type")]
    public string Type { get; } = AgentClientTypes.UpdatePrompt;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("prompt")]
    public string? Prompt { get; set; }

    public override string ToString() => JsonSerializer.Serialize(this, JsonSerializeOptions.DefaultOptions);
}

/// <summary>
/// Immediately injects speech for the Agent to deliver.
/// </summary>
public class AgentInjectAgentMessageSchema
{
    [JsonPropertyName("type")]
    public string Type { get; } = AgentClientTypes.InjectAgentMessage;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("behavior")]
    public string? Behavior { get; set; }

    public override string ToString() => JsonSerializer.Serialize(this, JsonSerializeOptions.DefaultOptions);
}

/// <summary>
/// Asks the Think Live model to generate a short filler line instead of speaking a fixed message.
/// Requires <c>agent.think_live</c> in the Settings. No <c>message</c> is sent, because the model
/// writes the line. If it cannot generate one, nothing is spoken and the server sends a
/// <see cref="AgentWarningCodes.DynamicFillerUnavailable"/> warning.
/// </summary>
public class AgentInjectDynamicAgentMessageSchema
{
    [JsonPropertyName("type")]
    public string Type { get; } = AgentClientTypes.InjectAgentMessage;

    /// <summary>
    /// Always true. The spec requires it, and it is what tells the server to generate the line.
    /// </summary>
    [JsonPropertyName("is_dynamic")]
    public bool IsDynamic { get; } = true;

    /// <summary>
    /// How the injection interacts with an in-progress turn: "default", "queue" or "interrupt".
    /// Omitted when unset, and the server then uses "default".
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("behavior")]
    public string? Behavior { get; set; }

    public override string ToString() => JsonSerializer.Serialize(this, JsonSerializeOptions.DefaultOptions);
}

/// <summary>
/// Returns the result of a client-side function invocation to the Agent.
/// </summary>
public class AgentFunctionCallResponseSchema
{
    [JsonPropertyName("type")]
    public string Type { get; } = AgentClientTypes.FunctionCallResponse;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("content")]
    public string? Content { get; set; }

    public override string ToString() => JsonSerializer.Serialize(this, JsonSerializeOptions.DefaultOptions);
}

/// <summary>
/// Sends an arbitrary JSON value to a custom Think provider.
/// </summary>
public class AgentCustomToThinkProviderSchema
{
    [JsonPropertyName("type")]
    public string Type { get; } = AgentClientTypes.CustomToThinkProvider;

    [JsonPropertyName("content")]
    public JsonElement Content { get; set; }

    public override string ToString() => JsonSerializer.Serialize(this, JsonSerializeOptions.DefaultOptions);
}

/// <summary>
/// Ends the current user turn when the Agent uses a Flux STT listen provider.
/// </summary>
public class AgentForceEndTurnSchema
{
    [JsonPropertyName("type")]
    public string Type { get; } = AgentClientTypes.ForceEndTurn;

    public override string ToString() => JsonSerializer.Serialize(this, JsonSerializeOptions.DefaultOptions);
}
