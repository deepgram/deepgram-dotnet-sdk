// Copyright 2024 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

namespace Deepgram.Models.Agent.v2.WebSocket;

public record Think
{
    /// <summary>
    /// The provider configuration for the LLM.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("provider")]
    public dynamic Provider { get; set; } = new Provider();
    
    /// <summary>
    /// Custom endpoint for custom models - to use a custom model, set provider.type to the flavour of API you are using (e.g. open_ai for OpenAI-like APIs).
    /// This is optional ONLY if you are using OpenAI or Anthropic as your `provider.type`.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("endpoint")]
    public Endpoint? Endpoint { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("prompt")]
    public string? Prompt { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("functions")]
    public List<Function>? Functions { get; set; }

    /// <summary>
    /// The context length, which can be an integer or the literal string "max".
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("context_length")]
    // The object type allows for both integer and string values, accommodating the "max" case.
    public object? ContextLength { get; set; }

    /// <summary>
    /// Array of think configurations, for example an ordered list of LLMs. Each item has its own
    /// provider, endpoint, prompt, functions and context length. When this property is set, it takes
    /// precedence over this object's own Provider, Endpoint, Prompt, Functions and ContextLength, and
    /// the Settings message carries it as <c>agent.think: [ ... ]</c> (the spec allows a single think
    /// object or an array there). The item type is <see cref="ThinkProviderConfig"/> rather than
    /// <see cref="Think"/> so an item cannot carry a nested array of its own, which the spec does
    /// not allow and the server would reject.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("think")]
    public List<ThinkProviderConfig>? ThinkProviders { get; set; }

    /// <summary>
    /// Override ToString method to serialize the object
    /// </summary>
    public override string ToString()
    {
        return JsonSerializer.Serialize(this, JsonSerializeOptions.DefaultOptions);
    }
}

/// <summary>
/// One item of the <c>agent.think</c> array. It carries everything a single think configuration
/// can carry, but no nested array, which keeps <c>agent.think[n].think</c> unrepresentable. This
/// mirrors <see cref="SpeakProviderConfig"/> for the <c>agent.speak</c> array.
/// </summary>
public record ThinkProviderConfig
{
    /// <summary>
    /// The provider configuration for this specific LLM.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("provider")]
    public dynamic Provider { get; set; } = new Provider();

    /// <summary>
    /// Custom endpoint for this specific provider.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("endpoint")]
    public Endpoint? Endpoint { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("prompt")]
    public string? Prompt { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("functions")]
    public List<Function>? Functions { get; set; }

    /// <summary>
    /// The context length, which can be an integer or the literal string "max".
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("context_length")]
    // The object type allows for both integer and string values, accommodating the "max" case.
    public object? ContextLength { get; set; }

    /// <summary>
    /// Override ToString method to serialize the object
    /// </summary>
    public override string ToString()
    {
        return JsonSerializer.Serialize(this, JsonSerializeOptions.DefaultOptions);
    }
}
