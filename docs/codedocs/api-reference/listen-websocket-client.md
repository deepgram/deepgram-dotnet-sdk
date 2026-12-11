---
title: "ListenWebSocketClient"
description: "Live transcription connection lifecycle, event subscriptions, and audio send methods."
---

Source files: `Deepgram/ListenWebSocketClient.cs`, `Deepgram/ListenWebSocketClientExtensions.cs`, `Deepgram/Clients/Interfaces/v2/IListenWebSocketClient.cs`, `Deepgram/Clients/Interfaces/v2/IListenConfigureClient.cs`, `Deepgram/Clients/Listen/v2/WebSocket/Client.cs`.

Import paths:

- `using Deepgram;`
- `using Deepgram.Models.Listen.v2.WebSocket;`

Constructor:

```csharp
public ListenWebSocketClient(
    string apiKey = "",
    DeepgramWsClientOptions? deepgramClientOptions = null)
```

## Constructor parameters

| Parameter | Type | Default | Description |
|-----------|------|---------|-------------|
| `apiKey` | `string` | `""` | Explicit API key if not supplied through options or environment variables. |
| `deepgramClientOptions` | `DeepgramWsClientOptions?` | `null` | WebSocket auth, keepalive, autoflush, headers, and addons configuration. |

## Public methods

### Connection lifecycle

```csharp
Task<bool> Connect(
    LiveSchema options,
    CancellationTokenSource? cancelToken = null,
    Dictionary<string, string>? addons = null,
    Dictionary<string, string>? headers = null)

Task<bool> Stop(CancellationTokenSource? cancelToken = null, bool nullByte = false)
```

### Subscriptions

```csharp
Task<bool> Subscribe(EventHandler<OpenResponse> eventHandler)
Task<bool> Subscribe(EventHandler<MetadataResponse> eventHandler)
Task<bool> Subscribe(EventHandler<ResultResponse> eventHandler)
Task<bool> Subscribe(EventHandler<UtteranceEndResponse> eventHandler)
Task<bool> Subscribe(EventHandler<SpeechStartedResponse> eventHandler)
Task<bool> Subscribe(EventHandler<CloseResponse> eventHandler)
Task<bool> Subscribe(EventHandler<UnhandledResponse> eventHandler)
Task<bool> Subscribe(EventHandler<ErrorResponse> eventHandler)
// Only on IListenConfigureClient (ClientFactory.CreateListenConfigureClient):
Task<bool> Subscribe(EventHandler<ConfigureSuccessResponse> eventHandler)
Task<bool> Subscribe(EventHandler<ConfigureFailureResponse> eventHandler)
```

### Send and control methods

```csharp
Task SendKeepAlive()
Task SendFinalize()
Task SendClose(bool nullByte = false, CancellationTokenSource? _cancellationToken = null)
Task Flush()
void Send(byte[] data, int length = Constants.UseArrayLengthForSend)
void SendBinary(byte[] data, int length = Constants.UseArrayLengthForSend)
void SendMessage(byte[] data, int length = Constants.UseArrayLengthForSend)
Task SendBinaryImmediately(byte[] data, int length = Constants.UseArrayLengthForSend, CancellationTokenSource? _cancellationToken = null)
Task SendMessageImmediately(byte[] data, int length = Constants.UseArrayLengthForSend, CancellationTokenSource? _cancellationToken = null)
Task SendConfigure(ConfigureSchema configure) // extension method in Deepgram.ListenWebSocketClientExtensions
WebSocketState State()
bool IsConnected()
```

### Mid-stream Configure

`SendConfigure` updates an open `/v1/listen` stream without reconnecting. It first calls `Flush()` so
audio queued through `Send`, `SendBinary`, or `SendMessage` reaches the server before the Configure
frame. Await it to establish an audio/configuration boundary. `SendConfigure` sends nothing while
the client is not connected. Each new connection starts from its `LiveSchema` settings, so send the
update again after every `Connect()`.

```csharp
await client.SendConfigure(new ConfigureSchema
{
    Keyterms = new List<string> { "Deepgram" },
    Features = new Dictionary<string, bool> { ["numerals"] = true },
});
```

An empty `Keyterms` list clears the active list; `null` leaves it unchanged. Keyterm updates work
on Nova-3 streams on `api.deepgram.com`. They are not yet available on the EU, Australia, or India
regional hosts, and this SDK has not been checked against those hosts.

The server answers every Configure with one `ConfigureSuccess` or `ConfigureFailure` (checked
against `api.deepgram.com` in December 2026). Subscribe to them on a client from
`ClientFactory.CreateListenConfigureClient` (`IListenConfigureClient`). With no subscriber they still
arrive as Unhandled, as before.

```csharp
var client = ClientFactory.CreateListenConfigureClient(apiKey);
await client.Subscribe(new EventHandler<ConfigureSuccessResponse>((_, e) =>
    Console.WriteLine($"Configure applied, keyterms {e.Keyterms?.Count}")));
await client.Subscribe(new EventHandler<ConfigureFailureResponse>((_, e) =>
    Console.Error.WriteLine($"Configure rejected: {e.Code} {e.Description}")));
```

`request_id` in these responses is the id of the stream, not of one Configure (observed on
`api.deepgram.com`; the spec does not say). Match a response to a Configure by order: send one
Configure, wait for its response, then send the next. A second Configure sent while one is pending
fails with `AlreadyPending`.

```csharp
var done = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
await client.Subscribe(new EventHandler<ConfigureSuccessResponse>((_, _) => done.TrySetResult(null)));
await client.Subscribe(new EventHandler<ConfigureFailureResponse>((_, e) => done.TrySetResult(e.Code)));

await client.SendConfigure(new ConfigureSchema { Keyterms = new List<string> { "Deepgram" } });
var failureCode = await done.Task.WaitAsync(TimeSpan.FromSeconds(10)); // null means applied
```

| `ConfigureFailureCodes` | Meaning |
| --- | --- |
| `KeytermsNotSupported` | The stream's model is not Nova-3. |
| `KeytermLimitExceeded` | The keyterms exceed 500 tokens. The SDK does not check this before sending. |
| `AlreadyPending` | Another Configure is still awaiting its response. |
| `InternalError` | The server failed to apply the configuration. |

A rejection leaves the stream open on its previous settings. `ConfigureSuccess` echoes only the
fields the Configure replaced; `Keyterms` is an empty list when they were cleared (observed against
`api.deepgram.com`; the spec does not state this).

The Flux client has same-named `ConfigureSuccessResponse` and `ConfigureFailureResponse` types in
`Deepgram.Models.Flux.WebSocket`. If a file imports both namespaces, qualify the type or use a using
alias to avoid CS0104.

## Key `LiveSchema` fields

| Property | Type | Default | Description |
|-----------|------|---------|-------------|
| `Model` | `string?` | `null` | Streaming recognition model. |
| `Encoding` | `string?` | `null` | Raw audio encoding such as `linear16`. |
| `SampleRate` | `int?` | `null` | Raw audio sample rate. |
| `InterimResults` | `bool?` | `null` | Emit provisional transcripts. |
| `Punctuate` | `bool?` | `null` | Enable punctuation. |
| `SmartFormat` | `bool?` | `null` | Enable formatting. |
| `UtteranceEnd` | `string?` | `null` | End-of-utterance delay in milliseconds. |
| `VadEvents` | `bool?` | `null` | Emit voice activity events. |
| `Keyterm` | `List<string>?` | `null` | Keyterm prompting, restricted by model check in the client. |

## Example

```csharp
var client = ClientFactory.CreateListenWebSocketClient();
var finalResult = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

await client.Subscribe(new EventHandler<ResultResponse>((_, e) =>
{
    Console.WriteLine(e.Channel?.Alternatives?[0].Transcript);
    if (e.IsFinal == true && e.FromFinalize == true)
    {
        finalResult.TrySetResult();
    }
}));

await client.Connect(new LiveSchema
{
    Model = "nova-3",
    Encoding = "linear16",
    SampleRate = 16000,
    InterimResults = true
});

client.Send(audioChunk);
await client.SendFinalize();
await finalResult.Task.WaitAsync(TimeSpan.FromSeconds(30));
await client.Stop();
```

`Flush()` waits for audio queued with `Send`, `SendBinary`, or `SendMessage` to reach the socket. You rarely call it directly: `SendFinalize()` calls it before it sends the `Finalize` control message, which prevents finalization from overtaking queued audio. `SendFinalize()` is a Nova Listen control message; Flux STT uses `Stop()`/`CloseStream` instead.

Related pages: [Streaming Transcription](/docs/streaming-transcription), [Microphone](/docs/api-reference/microphone).
