---
name: deepgram-dotnet-conversational-stt
description: "Use when writing or reviewing C# code in this repo that uses Flux STT, Deepgram's conversational speech-to-text with turn detection (`wss /v2/listen`). Covers `ClientFactory.CreateFluxWebSocketClient()` and `CreateFluxWarningClient()`, `FluxSchema`, `TurnInfoResponse` turn events, `Configure` and `ForceEndTurn` controls, versioned model names, and `ConnectedResponse.ModelInfo`. Use `deepgram-dotnet-speech-to-text` for Nova prerecorded or live transcription without turn awareness, and `deepgram-dotnet-voice-agent` for full voice assistants."
---

# Using Deepgram Flux STT (.NET SDK)

Flux STT is conversational speech-to-text over `wss://api.deepgram.com/v2/listen`. Instead of Nova's interim and final `Results`, the server sends `TurnInfo` messages that track each speaker turn from start to end.

**Use a different skill when:**
- You need standard prerecorded or live transcription without turn awareness → `deepgram-dotnet-speech-to-text`.
- You need a full voice assistant (STT + LLM + TTS) → `deepgram-dotnet-voice-agent`.

## Authentication

`Library.Initialize()` plus `ClientFactory.CreateFluxWebSocketClient()` reads `DEEPGRAM_API_KEY` from the environment. Pass an API key, or `DeepgramWsClientOptions`, to the factory to set credentials or a self-hosted base address explicitly.

## Quick start

```csharp
using Deepgram;
using Deepgram.Models.Flux.WebSocket;

Library.Initialize(); // reads DEEPGRAM_API_KEY env var
var fluxClient = ClientFactory.CreateFluxWebSocketClient();

await fluxClient.Subscribe(new EventHandler<ConnectedResponse>((_, e) =>
{
    Console.WriteLine($"Connected. Request ID: {e.RequestId}");
    // ModelInfo lists the models serving this request; it is null when the
    // server sends no model information.
    foreach (var model in e.ModelInfo ?? new List<FluxModelInfo>())
    {
        Console.WriteLine($"Serving model: {model.Name} ({model.Uuid})");
    }
}));

await fluxClient.Subscribe(new EventHandler<TurnInfoResponse>((_, e) =>
{
    switch (e.EventType)
    {
        case TurnEvent.StartOfTurn:
            Console.WriteLine($"[Turn {e.TurnIndex}] started");
            break;
        case TurnEvent.Update:
            Console.WriteLine($"[Turn {e.TurnIndex}] ... {e.Transcript}");
            break;
        case TurnEvent.EndOfTurn:
            Console.WriteLine($"[Turn {e.TurnIndex}] FINAL: {e.Transcript}");
            break;
    }
}));

await fluxClient.Subscribe(new EventHandler<ErrorResponse>((_, e) =>
{
    Console.WriteLine($"Error: {e.Code} - {e.Description}");
}));

bool connected = await fluxClient.Connect(new FluxSchema
{
    Model = "flux-general-en",
    Encoding = "linear16",
    SampleRate = 16000,
    EotThreshold = 0.7,
});
if (!connected)
{
    throw new InvalidOperationException("Could not connect to Flux STT.");
}

// Send raw audio in ~80 ms chunks (2560 bytes of 16 kHz linear16), then:
// fluxClient.Send(chunk);

await fluxClient.Stop(); // sends CloseStream and waits briefly for final turn events
Library.Terminate();
```

## Key parameters

- `FluxSchema` (connection query parameters)
  - `Model` is required and sent unchanged. A bare name (`flux-general-en`, `flux-general-multi`) uses the current default version; a versioned name such as `flux-general-en-v1.5` or `flux-general-multi-v1.5` pins an exact model. `Connect` throws a `DeepgramException` when it is not set.
  - `Encoding` and `SampleRate` are needed for raw audio; omit them for containerized audio.
  - `EotThreshold`, `EagerEotThreshold`, and `EotTimeoutMs` tune turn detection. Setting `EagerEotThreshold` enables `EagerEndOfTurn` and `TurnResumed` events.
  - `Keyterm` boosts terms. `LanguageHint` takes BCP-47 codes and applies to `flux-general-multi` and its versioned names.
  - `Numerals`, `Redact` (Flux STT supports `numbers` and `aggressive_numbers`), `RedactUsage`, `ProfanityFilter`, `MipOptOut`, and `Tag` are also available.
- `ConfigureSchema`: send with `SendConfigure()` to change `Thresholds` (`ConfigureThresholds`), `Keyterms`, `LanguageHints`, `Numerals`, or `RedactUsage` mid-session. The server answers with `ConfigureSuccessResponse` (the active values) or `ConfigureFailureResponse`.
- Events to subscribe to before `Connect`: `OpenResponse`, `ConnectedResponse`, `TurnInfoResponse`, `ConfigureSuccessResponse`, `ConfigureFailureResponse`, `ErrorResponse`, `CloseResponse`, `UnhandledResponse`.
- `WarningResponse` (non-fatal; for example `FluxWarningCodes.ForceEndTurnNoActiveTurn`) can be subscribed on the concrete `FluxWebSocketClient` or on `IFluxWarningClient` from `ClientFactory.CreateFluxWarningClient()`. Without a subscriber, warnings arrive as `UnhandledResponse`.
- `TurnInfoResponse`: `EventType` (`TurnEvent?`, parsed from the raw `Event` string), `TurnIndex`, `Transcript`, `Words`, `EndOfTurnConfidence`, `AudioWindowStart` and `AudioWindowEnd`, `Trigger` (why the turn ended), and, for the multilingual models, `Languages` and `LanguagesHinted`.

## API reference (layered)

1. In-repo reference
   - `docs/codedocs/flux-transcription.md`
   - `docs/codedocs/api-reference/flux-websocket-client.md`
   - `Deepgram/Clients/Interfaces/v2/IFluxWebSocketClient.cs`
   - `Deepgram/Clients/Interfaces/v2/IFluxWarningClient.cs`
   - `Deepgram/Clients/Flux/WebSocket/Client.cs`
   - `Deepgram/Models/Flux/WebSocket/*.cs`
2. AsyncAPI
   - `https://developers.deepgram.com/asyncapi.yaml`
3. Product docs
   - `https://developers.deepgram.com/reference/speech-to-text/listen-flux`

## Gotchas

1. **Flux STT is not the Nova live client.** Use `CreateFluxWebSocketClient()` and `Deepgram.Models.Flux.WebSocket`, not `CreateListenWebSocketClient()` and `LiveSchema`.
2. **Don't send `SendKeepAlive()` or `SendFinalize()`.** Flux STT accepts only binary audio, `Configure`, `ForceEndTurn`, and `CloseStream`. End a session with `Stop()`, which sends `CloseStream` and lets the final turn events arrive.
3. **`SendForceEndTurn()` is not on `IFluxWebSocketClient` in 7.x.** Use `ClientFactory.CreateFluxWarningClient()`, whose `IFluxWarningClient` carries it (and the `WarningResponse` subscription), or the concrete `FluxWebSocketClient`. Combine it with `EotThreshold = 1.0` to end turns yourself; forcing an end with no active turn yields a `FORCE_END_TURN_NO_ACTIVE_TURN` warning.
4. **Handle `StartOfTurn` even when `Transcript` is empty, and treat `EndOfTurn` as the final transcript for the turn.** `EventType` is null for event names the SDK does not know; keep the raw `Event` value rather than failing.
5. **Keep event handlers fast.** They run on the receive loop, so a slow handler delays the next message, including `EndOfTurn`.
6. **Treat `FluxModelInfo.Name` as an opaque string.** Do not parse a version out of it, and expect `ModelInfo` to be null.

## Example files in this repo

- `examples/speech-to-text/websocket/flux/Program.cs`: file streaming, turn events, eager end of turn, `Configure`, and `ModelInfo`.
- `examples/speech-to-text/websocket/flux-force-end-turn/Program.cs`: manual turn control with `SendForceEndTurn()`.
- `examples/speech-to-text/websocket/flux-raw/Program.cs`: the same protocol over a raw `ClientWebSocket`, without the SDK.
