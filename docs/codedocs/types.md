---
title: "Types"
description: "Key C# request and configuration models exported by the Deepgram .NET SDK."
---

This project does not export TypeScript interfaces. Instead, it exports C# classes and records that serve the same purpose: request payloads, response models, and client configuration types. The most important exported models are the option classes and the request schemas that drive each client family.

## Core configuration types

`Deepgram.Models.Authenticate.v1.DeepgramHttpClientOptions`

```csharp
public class DeepgramHttpClientOptions : IDeepgramClientOptions
{
    public string ApiKey { get; set; }
    public string AccessToken { get; set; }
    public string BaseAddress { get; set; } = Defaults.DEFAULT_URI;
    public string APIVersion { get; set; } = Defaults.DEFAULT_API_VERSION;
    public Dictionary<string, string> Headers { get; set; }
    public Dictionary<string, string> Addons { get; set; }
    public bool OnPrem { get; set; } = false;
}
```

`Deepgram.Models.Authenticate.v1.DeepgramWsClientOptions`

```csharp
public class DeepgramWsClientOptions : IDeepgramClientOptions
{
    public string ApiKey { get; set; }
    public string AccessToken { get; set; }
    public string BaseAddress { get; set; } = Defaults.DEFAULT_URI;
    public string APIVersion { get; set; } = Defaults.DEFAULT_API_VERSION;
    public Dictionary<string, string> Headers { get; set; }
    public Dictionary<string, string> Addons { get; set; }
    public bool KeepAlive { get; set; } = false;
    public decimal AutoFlushReplyDelta { get; set; } = 0;
    public bool OnPrem { get; set; } = false;
    public decimal AutoFlushSpeakDelta { get; set; } = 0;
}
```

Use these types whenever you need to override host, transport behavior, or credentials beyond the default environment-variable flow.

## Speech-to-text request models

`Deepgram.Models.Listen.v1.REST.UrlSource`

```csharp
public class UrlSource(string url)
{
    public string? Url { get; set; } = url;
}
```

`Deepgram.Models.Listen.v1.REST.PreRecordedSchema`

```csharp
public class PreRecordedSchema
{
    public int? Alternatives { get; set; }
    public string? CallBack { get; set; }
    public bool? CallbackMethod { get; set; }
    public List<string>? CustomIntent { get; set; }
    public List<string>? CustomTopic { get; set; }
    public bool? DetectEntities { get; set; }
    public bool? DetectLanguage { get; set; }
    public bool? DetectTopics { get; set; }
    public bool? Diarize { get; set; }
    public string? Encoding { get; set; }
    public Dictionary<string, string>? Extra { get; set; }
    public bool? Intents { get; set; }
    public List<string>? Keywords { get; set; }
    public List<string>? Keyterm { get; set; }
    public string? Language { get; set; }
    public bool? MipOptOut { get; set; }
    public string? Model { get; set; }
    public bool? MultiChannel { get; set; }
    public bool? Numerals { get; set; }
    public bool? Paragraphs { get; set; }
    public bool? Punctuate { get; set; }
    public List<string>? Redact { get; set; }
    public List<string>? Replace { get; set; }
    public int? SampleRate { get; set; }
    public List<string>? Search { get; set; }
    public bool? Sentiment { get; set; }
    public bool? SmartFormat { get; set; }
    public string? Summarize { get; set; }
    public List<string>? Tag { get; set; }
    public bool? Topics { get; set; }
}
```

`Deepgram.Models.Listen.v2.WebSocket.LiveSchema`

```csharp
public class LiveSchema
{
    public int? Alternatives { get; set; }
    public string? CallBack { get; set; }
    public int? Channels { get; set; }
    public bool? Diarize { get; set; }
    public string? Encoding { get; set; }
    public string? EndPointing { get; set; }
    public bool? InterimResults { get; set; }
    public List<string>? Keywords { get; set; }
    public List<string>? Keyterm { get; set; }
    public string? Language { get; set; }
    public bool? MipOptOut { get; set; }
    public string? Model { get; set; }
    public bool? NoDelay { get; set; }
    public bool? Punctuate { get; set; }
    public int? SampleRate { get; set; }
    public bool? SmartFormat { get; set; }
    public string? UtteranceEnd { get; set; }
    public bool? VadEvents { get; set; }
}
```

`Deepgram.Models.Flux.WebSocket.FluxSchema` configures Flux STT on `/v2/listen`. `Model` is required: a bare name (`flux-general-en`, `flux-general-multi`) or a versioned name such as `flux-general-multi-v1.5`. For raw audio, set `Encoding` and `SampleRate`; optional turn controls are `EotThreshold`, `EagerEotThreshold`, and `EotTimeoutMs`. `LanguageHint` is only valid with `flux-general-multi` or one of its versioned names.

```csharp
public class FluxSchema
{
    public string? Model { get; set; }
    public string? Encoding { get; set; }
    public int? SampleRate { get; set; }
    public double? EotThreshold { get; set; }
    public double? EagerEotThreshold { get; set; }
    public int? EotTimeoutMs { get; set; }
    public List<string>? Keyterm { get; set; }
    public List<string>? LanguageHint { get; set; }
}
```

## Text and speech models

`Deepgram.Models.Speak.v1.REST.TextSource`

```csharp
public class TextSource(string text)
{
    public string? Text { get; set; } = text;
}
```

`Deepgram.Models.Speak.v1.REST.SpeakSchema`

```csharp
public class SpeakSchema
{
    public string? Model { get; set; }
    public string? BitRate { get; set; }
    public string? CallBack { get; set; }
    public string? CallBackMethod { get; set; }
    public string? Container { get; set; }
    public string? Encoding { get; set; }
    public string? SampleRate { get; set; }
    public double? Speed { get; set; }
    public List<string>? Tag { get; set; }
    public bool? MipOptOut { get; set; }
}
```

`Deepgram.Models.Speak.v2.WebSocket.SpeakSchema`

```csharp
public class SpeakSchema
{
    public string? Model { get; set; } = "aura-asteria-en";
    public int? BitRate { get; set; }
    public string? Encoding { get; set; }
    public int? SampleRate { get; set; }
    public bool? MipOptOut { get; set; }
}
```

`Deepgram.Models.Flux.Speak.REST.SpeakSchema` and `Deepgram.Models.Flux.Speak.WebSocket.SpeakSchema` configure Flux TTS on `/v2/speak`. Both require a `flux-*` model. The REST schema adds `Container`, `BitRate`, callback options, and `Priority`; the WebSocket schema emits raw audio and supports only `Encoding` and `SampleRate` output options. Both support `Speed`, beta `Expressivity`, and `NormalizeVolume` (enabled by default; `false` opts out while peak limiting remains active).

```csharp
public class SpeakSchema
{
    public string? Model { get; set; }
    public string? Encoding { get; set; }
    public int? SampleRate { get; set; }
    public double? Speed { get; set; }
    public int? Expressivity { get; set; }
    public bool? NormalizeVolume { get; set; }
}
```

## Analyze and management models

`Deepgram.Models.Analyze.v1.AnalyzeSchema`

```csharp
public class AnalyzeSchema
{
    public string? CallBack { get; set; }
    public string? CallbackMethod { get; set; }
    public List<string>? CustomIntent { get; set; }
    public List<string>? CustomTopic { get; set; }
    public bool? Intents { get; set; }
    public string? Language { get; set; }
    public bool? Sentiment { get; set; }
    public bool? Summarize { get; set; }
    public List<string>? Tag { get; set; }
    public bool? Topics { get; set; }
}
```

`Deepgram.Models.Auth.v1.GrantTokenSchema`

```csharp
public record GrantTokenSchema
{
    public int? TtlSeconds { get; set; }
}
```

`Deepgram.Models.Manage.v1.ProjectSchema`

```csharp
public class ProjectSchema
{
    public string? Name { get; set; }
    public string? Company { get; set; }
}
```

`Deepgram.Models.Manage.v1.KeySchema`

```csharp
public class KeySchema
{
    public string? Comment { get; set; }
    public List<string>? Scopes { get; set; }
    public List<string>? Tags { get; set; }
    public DateTime? ExpirationDate { get; set; }
    public int? TimeToLiveInSeconds { get; set; }
}
```

`Deepgram.Models.SelfHosted.v1.DistributionCredentialsCreateSchema` is the JSON body for `CreateDistributionCredentials`.

```csharp
public class DistributionCredentialsCreateSchema
{
    public string? Comment { get; set; }
}
```

`Deepgram.Models.SelfHosted.v1.DistributionCredentialsCreateOptions` holds the query options for `CreateDistributionCredentials`. Each entry in `Scopes` is sent as its own `scopes` query parameter.

```csharp
public class DistributionCredentialsCreateOptions
{
    public List<string>? Scopes { get; set; }
    public string? Provider { get; set; }
}
```

`Deepgram.Models.SelfHosted.v1.CredentialsSchema` is the request body for the obsolete `SelfHostedClient.CreateCredentials`.

```csharp
public class CredentialsSchema
{
    public string? Comment { get; set; }
    public List<string>? Scopes { get; set; }
    public string? Provider { get; set; }
}
```

## Agent management models

`Deepgram.Models.AgentManage.v1` contains request models for reusable Voice Agent configurations and their project-scoped template variables. `AgentConfigurationSchema.Config` is a JSON-encoded string containing the `agent` settings block. `AgentVariableSchema.Key` must use the `DG_<VARIABLE_NAME>` form, and `Value` may be any JSON value. Agent configuration metadata and template variables are visible to project members, so do not use them for secrets.

```csharp
public class AgentConfigurationSchema
{
    public string? Config { get; set; }
    public Dictionary<string, string>? Metadata { get; set; }
    public int? ApiVersion { get; set; }
}

public class AgentVariableSchema
{
    public string? Key { get; set; }
    public object? Value { get; set; }
    public bool? IsSensitive { get; set; } = false;
    public int? ApiVersion { get; set; }
}
```

## Agent models

`Deepgram.Models.Agent.v2.WebSocket.SettingsSchema`

```csharp
public class SettingsSchema
{
    public string? Type { get; } = AgentClientTypes.Settings;
    public bool? Experimental { get; set; }
    public List<string>? Tags { get; set; }
    public bool? MipOptOut { get; set; } = false;
    public AgentFlags? Flags { get; set; }
    public Audio Audio { get; set; } = new Audio();
    public Agent Agent { get; set; } = new Agent();
}
```

`AgentFlags` currently exposes nullable `History`, which enables or disables History event
reporting for the session.

`Deepgram.Models.Agent.v2.WebSocket.InjectUserMessageSchema`

```csharp
public class InjectUserMessageSchema
{
    public string? Type { get; } = AgentClientTypes.InjectUserMessage;
    public string? Content { get; set; }
}
```

`Deepgram.Models.Agent.v2.WebSocket.AgentFunctionCallResponseSchema`

```csharp
public class AgentFunctionCallResponseSchema
{
    public string? Type { get; } = AgentClientTypes.FunctionCallResponse;
    public string? Id { get; set; }
    public string? Name { get; set; }
    public string? Content { get; set; }
}
```

`FunctionCallResponseSchema` remains the legacy payload shape. Use
`AgentFunctionCallResponseSchema` with `SendFunctionCallResponse` for the current protocol.

These agent models are notable because they mix strongly typed structure with dynamic provider payloads. `Provider` in `Deepgram/Models/Agent/v2/WebSocket/Provider.cs` stores extra JSON properties through `JsonExtensionData`, which lets the SDK support provider-specific fields without a separate class for every vendor.
