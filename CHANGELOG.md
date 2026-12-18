# Changelog

## [7.10.0](https://github.com/deepgram/deepgram-dotnet-sdk/compare/7.9.0...7.10.0) (2026-12-18)


### Features

* **speak:** add ToAudioStream to read Speak REST audio as it arrives ([60a2228](https://github.com/deepgram/deepgram-dotnet-sdk/commit/60a222872073572509dcecff519c11d843a2aae6))

## [7.9.0](https://github.com/deepgram/deepgram-dotnet-sdk/compare/7.8.0...7.9.0) (2026-12-17)


### Features

* add Flux STT versioned model names and Connected model_info ([14c9c7c](https://github.com/deepgram/deepgram-dotnet-sdk/commit/14c9c7ce6bf40127a5861233f2304f54fc4a0048))

## [7.8.0](https://github.com/deepgram/deepgram-dotnet-sdk/compare/7.7.0...7.8.0) (2026-12-15)


### Features

* **Voice Agent:** Add `SendInjectDynamicAgentMessage`, which sends `InjectAgentMessage` with `is_dynamic: true` and an optional `behavior` (`default`, `queue`, `interrupt`) so the Think Live model writes the injected line. It requires `agent.think_live` in Settings. Add `AgentWarningCodes.DynamicFillerUnavailable` for the `DYNAMIC_FILLER_UNAVAILABLE` warning the server returns when no filler can be spoken. ([#511](https://github.com/deepgram/deepgram-dotnet-sdk/pull/511)) ([1af10d1](https://github.com/deepgram/deepgram-dotnet-sdk/commit/1af10d18e94ac8123093443cb99fde736a0cadf6))
* **Voice Agent:** Add `NvidiaThinkProvider` (`type: nvidia`) with `version`, `model`, `temperature`, and `reasoning_mode`. Unset properties are omitted, and the model string is passed through for the server to validate. ([#512](https://github.com/deepgram/deepgram-dotnet-sdk/pull/512)) ([deced10](https://github.com/deepgram/deepgram-dotnet-sdk/commit/deced10c46d9aa74d8a36ef4b0b6018290c43389))
* **Voice Agent:** Add `Think.ThinkProviders` (a list of the new `ThinkProviderConfig`) so Settings can send an ordered `agent.think` array of LLMs, each with its own `provider`, `endpoint`, `prompt`, `functions`, and `context_length`. `UpdateThink` sends the same array as `think: [...]`. When set, the list takes precedence over the single `Provider`, `Endpoint`, `Prompt`, `Functions`, and `ContextLength`. ([#519](https://github.com/deepgram/deepgram-dotnet-sdk/pull/519)) ([964d75e](https://github.com/deepgram/deepgram-dotnet-sdk/commit/964d75eda3a041482c73075c0653e8912d8b51e0))
* **Listen:** Add typed `ConfigureSuccess` and `ConfigureFailure` responses for `/v1/listen` streaming, plus `ConfigureFailureCodes`. Subscribe through the new `IListenConfigureClient` from `ClientFactory.CreateListenConfigureClient`. `IListenWebSocketClient` is unchanged, and without a subscriber the responses still arrive as `Unhandled`. ([#513](https://github.com/deepgram/deepgram-dotnet-sdk/pull/513)) ([f73ebac](https://github.com/deepgram/deepgram-dotnet-sdk/commit/f73ebac6ac35a101a6aaba4bf3ed93395299ddb4))
* **Flux STT:** Add a typed `Warning` message (`WarningResponse` with `request_id`, `sequence_id`, `code`, `description`) and `FluxWarningCodes.ForceEndTurnNoActiveTurn`. Subscribe through the new `IFluxWarningClient` from `ClientFactory.CreateFluxWarningClient`. `IFluxWebSocketClient` is unchanged, and without a subscriber warnings still arrive as `Unhandled`. ([#514](https://github.com/deepgram/deepgram-dotnet-sdk/pull/514)) ([9d10808](https://github.com/deepgram/deepgram-dotnet-sdk/commit/9d1080836f2876da53e4dbdf0e75c0c67c29a9ce))
* **Flux STT:** Expose `SendForceEndTurn` on `IFluxWarningClient`, so code typed against the interface can trigger and observe the `FORCE_END_TURN_NO_ACTIVE_TURN` warning without a cast. ([#514](https://github.com/deepgram/deepgram-dotnet-sdk/pull/514)) ([ed23f7a](https://github.com/deepgram/deepgram-dotnet-sdk/commit/ed23f7a40eec4acb61b687084aeac27cfc8b394b))
* **WebSocket:** Add `DeepgramWsClientOptions.WebSocketFactory` so callers can supply the `WebSocket` that the Listen, Speak, Voice Agent, Flux STT, and Flux TTS clients use, for recording or replaying sessions, test doubles, proxies, or custom transports. The factory receives the URI and request headers (including authentication) and returns an open socket, which the client then owns. Without a factory the default `ClientWebSocket` path is unchanged. ([#522](https://github.com/deepgram/deepgram-dotnet-sdk/pull/522)) ([58d5c41](https://github.com/deepgram/deepgram-dotnet-sdk/commit/58d5c41049ecc5fb9fde9f726f5b3b6fb3b66de3))


### Bug Fixes

* **Voice Agent:** Send `Speak.SpeakProviders` as the `agent.speak` array in Settings. It was nested as `agent.speak.speak`, which the Voice Agent rejected with `UNPARSABLE_CLIENT_MESSAGE`. When both `SpeakProviders` and a single `Provider` are set, the array wins. The README Voice Agent example now compiles against the real models. ([#518](https://github.com/deepgram/deepgram-dotnet-sdk/pull/518)) ([8ac4e71](https://github.com/deepgram/deepgram-dotnet-sdk/commit/8ac4e7152f04cadbaab0a16381370a1ad6604271))
* **Voice Agent:** Drop an empty `SpeakProviders` list instead of sending `agent.speak: []`, falling back to the single `Provider` when one is set. ([#518](https://github.com/deepgram/deepgram-dotnet-sdk/pull/518)) ([0f59c3c](https://github.com/deepgram/deepgram-dotnet-sdk/commit/0f59c3cc3958a4f4e22e57986674f6c19670b93a))
* **Voice Agent:** Use a dedicated `ThinkProviderConfig` item type for `ThinkProviders`, so an item cannot carry its own nested `think` array and emit `agent.think[0].think`. ([#519](https://github.com/deepgram/deepgram-dotnet-sdk/pull/519)) ([088a256](https://github.com/deepgram/deepgram-dotnet-sdk/commit/088a25676b2d2e6f06b62450f2d0cf3b97019b60))
* **Voice Agent:** Let `SendUpdateThink` accept a `Think` that carries only `ThinkProviders`; it previously threw `ArgumentException` before sending. Each item is now validated for a provider type and model. An empty `ThinkProviders` or `SpeakProviders` list counts as not set for `UpdateThink` and `UpdateSpeak`, so `"think":[]` and `"speak":[]` are never sent. ([#519](https://github.com/deepgram/deepgram-dotnet-sdk/pull/519)) ([c2af517](https://github.com/deepgram/deepgram-dotnet-sdk/commit/c2af517c3295b730a6b257826bc167b2491f003d))
* **REST:** Apply the current credentials on every REST request. `SetApiKey` and `SetAccessToken` previously had no effect on a long-lived REST client, which kept sending the key it was constructed with. ([#501](https://github.com/deepgram/deepgram-dotnet-sdk/pull/501)) ([a85ba47](https://github.com/deepgram/deepgram-dotnet-sdk/commit/a85ba474705c50b31e30a85bacf8fc334480888f)), closes [#500](https://github.com/deepgram/deepgram-dotnet-sdk/issues/500)
* **REST:** Keep a per-request `Authorization` override set by the caller instead of replacing it with the SDK credentials. ([#501](https://github.com/deepgram/deepgram-dotnet-sdk/pull/501)) ([a25959d](https://github.com/deepgram/deepgram-dotnet-sdk/commit/a25959db0d262a4063e3324e6073c2b6c3b6b025))
* **REST:** Synchronize credential rotation and snapshot the API key and access token together, so concurrent requests during a rotation never send a mix of old and new credentials. ([#501](https://github.com/deepgram/deepgram-dotnet-sdk/pull/501)) ([9dae91b](https://github.com/deepgram/deepgram-dotnet-sdk/commit/9dae91bba4ff030c9f281a7528f0befb5031809d)), ([83fea0f](https://github.com/deepgram/deepgram-dotnet-sdk/commit/83fea0f1285035a19dc40941efe4756c1af9a5ea))
* **URLs:** Match URI schemes only as a leading `http(s)://` or `ws(s)://` prefix. Hosts or paths containing `http`, `https`, `ws`, or `wss` (for example `deepgram-http.internal:8080` or `ws-gateway.internal`) were left without a scheme or truncated to `wss://1`, and an explicit `ws://` was rewritten to `wss://`. ([#508](https://github.com/deepgram/deepgram-dotnet-sdk/pull/508)) ([b6e54f6](https://github.com/deepgram/deepgram-dotnet-sdk/commit/b6e54f6d9e3b5f68e0e60cecff5c1484429c537f))
* **URLs:** Trim surrounding whitespace from base addresses and REST segments, and strip the API version only when it is a whole `/vN` path segment, so `/v1-beta`, `/v1.2`, and `/v2-proxy` in Flux STT, Flux TTS, and Voice Agent URLs are kept intact. ([#508](https://github.com/deepgram/deepgram-dotnet-sdk/pull/508)) ([b84ffbd](https://github.com/deepgram/deepgram-dotnet-sdk/commit/b84ffbddaa7f982f71332aa63bb0735b38b0d994)), ([dd423e4](https://github.com/deepgram/deepgram-dotnet-sdk/commit/dd423e40d71a52f783d9e8e60e11940af8e633ef))
* **URLs:** Drop a trailing slash before appending the API version, so `https://host/` becomes `https://host/v1` instead of `https://host//v1`. A bare scheme such as `https://` still fails with `UriFormatException`. ([#508](https://github.com/deepgram/deepgram-dotnet-sdk/pull/508)) ([40ba48a](https://github.com/deepgram/deepgram-dotnet-sdk/commit/40ba48a7cebf2f789e6f4677bb510b311d7b0583)), ([aa29616](https://github.com/deepgram/deepgram-dotnet-sdk/commit/aa2961698f62ff2b9ede584346be7fadc0eb7f88))
* **Logging:** Redact the temporary `access_token` from `GrantToken` and the new API key secret from `CreateKey` in debug logs, including `log.txt` written by `Library.Initialize`. ([#509](https://github.com/deepgram/deepgram-dotnet-sdk/pull/509)) ([f9b72f9](https://github.com/deepgram/deepgram-dotnet-sdk/commit/f9b72f90aa7a27cdaf498be10b18057133e2d1f1))
* **WebSocket:** Make `Abort()` after `Dispose()` a no-op instead of throwing when a `WebSocketFactory` socket is in use, and document that `_clientWebSocket` stays null for subclassers when a factory is set. ([#522](https://github.com/deepgram/deepgram-dotnet-sdk/pull/522)) ([083cfdb](https://github.com/deepgram/deepgram-dotnet-sdk/commit/083cfdbf181d43c1dbb0083dc8a468b06811aced))

## [7.7.0](https://github.com/deepgram/deepgram-dotnet-sdk/compare/7.6.0...7.7.0) (2026-11-20)


### Features

* **Voice Agent:** Add a dedicated Think Live protocol client so applications can use the typed Think Live controls and events without relying on raw WebSocket frames. ([d9c393b](https://github.com/deepgram/deepgram-dotnet-sdk/commit/d9c393bfab3e4d0f6e5a0048d50a30f94fe73f73))
* **Voice Agent:** Complete the typed Deepgram Think provider surface, including provider model, version, temperature, reasoning mode, and Think Fast voice-prompt opt-out settings. ([9d493a7](https://github.com/deepgram/deepgram-dotnet-sdk/commit/9d493a7426838e5f5717f155cbf8cf9ef79b9ffb))
* **Voice Agent:** Add provider-option tests, documentation, and a typed-provider example for the completed Deepgram Think provider settings. ([135b65f](https://github.com/deepgram/deepgram-dotnet-sdk/commit/135b65f11b5190d85616035d10f4e202e778a253))
* **HTTP:** Reuse pooled HTTP connections across REST clients and treat `httpId` as a process-lifetime pool key, so clients sharing an identifier share their underlying HTTP provider. ([a47df71](https://github.com/deepgram/deepgram-dotnet-sdk/commit/a47df71b559be07c80f0cafe0b78fd74eb6cb149))


### Bug Fixes

* **Voice Agent:** Align the voice-prompt option documentation and examples with the server contract. ([910144d](https://github.com/deepgram/deepgram-dotnet-sdk/commit/910144de02e752ab3fb50651759f0ac7fec7d67e))
* **Voice Agent:** Restrict `VoicePromptOptOut` to Think Fast, matching the models that support the option. ([54c060e](https://github.com/deepgram/deepgram-dotnet-sdk/commit/54c060e88b9241aa9797b792df3a220e4490adff))
* **HTTP:** Construct each pooled provider once and document how `httpId` selects a shared provider. ([fc30ca1](https://github.com/deepgram/deepgram-dotnet-sdk/commit/fc30ca1aa7e10519756f34544a8d0d83d62bbbe9))
* **HTTP:** Preserve the platform-default HTTP handler on browser and mobile targets instead of replacing it with the pooled handler. ([836a816](https://github.com/deepgram/deepgram-dotnet-sdk/commit/836a8164856f86d23ff9edd1a6052f4193ca59d4))
* **HTTP:** Reuse pooled HTTP connections across REST clients, reducing duplicate connection setup for clients that share a provider. ([7d8b8ad](https://github.com/deepgram/deepgram-dotnet-sdk/commit/7d8b8adcf53e898e01b4c055e2116719def4a459)), closes [#498](https://github.com/deepgram/deepgram-dotnet-sdk/issues/498)
* **WebSocket:** Prevent a stale v1 Listen or Speak session from closing a newer reconnected session when `Stop` runs. ([a570c1d](https://github.com/deepgram/deepgram-dotnet-sdk/commit/a570c1ddb44f53517fd75c46dca898cc3db472b5))
* **WebSocket:** Tear down active v1 Listen and Speak sessions and their workers when cancellation interrupts `Stop`. ([d264edf](https://github.com/deepgram/deepgram-dotnet-sdk/commit/d264edf75ec7bec0aeed60af8de85c53bc4d500c))
* **WebSocket:** Add regression coverage for cancellation during v1 Listen and Speak shutdown, ensuring session teardown completes. ([69676e3](https://github.com/deepgram/deepgram-dotnet-sdk/commit/69676e362c0084cd7cad899582d6e3fd96ffabb8)), closes [#471](https://github.com/deepgram/deepgram-dotnet-sdk/issues/471)

## [7.6.0](https://github.com/deepgram/deepgram-dotnet-sdk/compare/7.5.1...7.6.0) (2026-11-16)


### Features

* **agent:** Add typed Think Live configuration, live-update controls, and typed events for Think Live updates and frustration detection. Voice Agent function settings now support initial agent fillers, filler limits, and filler intervals; conversation-text responses also expose `ConversationalBehavior`. ([83497db](https://github.com/deepgram/deepgram-dotnet-sdk/commit/83497db2af357fd4ee6c69d5642043ede0a58695))
* **flux-tts:** Add optional `NormalizeVolume` controls to Flux TTS REST and WebSocket connections. ([f203725](https://github.com/deepgram/deepgram-dotnet-sdk/commit/f203725019ce0f1771fe9772fb9e8da9e0bee167))
* **listen:** Add repeatable `LanguageHint` options for Nova-3 multilingual prerecorded and streaming transcription, and return normalized hints in transcription results. Add `RedactUsage` for prerecorded, streaming, and Flux STT connections and Flux STT configuration messages, so user-supplied terms can be redacted from usage records without changing transcription results. ([d590c49](https://github.com/deepgram/deepgram-dotnet-sdk/commit/d590c497fcdecbb71e263437de7b3cbfdccf9972))


### Bug Fixes

* **listen:** Reject `LanguageHint` on Nova-3 connections that are not configured for multilingual transcription. ([95efb2c](https://github.com/deepgram/deepgram-dotnet-sdk/commit/95efb2c1f783d661e3875b46de0cef1cec5d1e4e))
* **websocket:** Clean up failed legacy Listen and Speak WebSocket connection attempts and preserve the HTTP status returned by a failed upgrade. ([382c7c5](https://github.com/deepgram/deepgram-dotnet-sdk/commit/382c7c5a7890c09e39238a20b1390f3d5a862636))

## [7.5.1](https://github.com/deepgram/deepgram-dotnet-sdk/compare/7.5.0...7.5.1) (2026-11-13)


### Bug Fixes

* **speak,listen:** Aura TTS streaming no longer deadlocks when AutoFlushSpeakDelta is set ([4bc854d](https://github.com/deepgram/deepgram-dotnet-sdk/commit/4bc854de4cbfcc35bbe3f4c4c3bacbf1b89f4ae6))
* **speak:** discard stale autoflush after stop ([332d346](https://github.com/deepgram/deepgram-dotnet-sdk/commit/332d3461427d44ce489e932e0a8ec5b62c417cac))
* **websocket:** bound teardown waits on another teardown's Close delivery ([6f5b0d7](https://github.com/deepgram/deepgram-dotnet-sdk/commit/6f5b0d7ec9edc189710b1d7b5e06d63fcd0e718b))
* **websocket:** bound teardown waits on another teardown's Close delivery ([9453372](https://github.com/deepgram/deepgram-dotnet-sdk/commit/94533727fadd784bed0b2e2165cd5481ee3749e2)), closes [#468](https://github.com/deepgram/deepgram-dotnet-sdk/issues/468)
* **websocket:** deliver Close to every handler when one throws ([5d86590](https://github.com/deepgram/deepgram-dotnet-sdk/commit/5d865909adeb15c14a0ed8f02472013257ed6d2d))
* **websocket:** deliver v1 Listen and Speak events to every handler when one throws ([9a846e2](https://github.com/deepgram/deepgram-dotnet-sdk/commit/9a846e20bdd4343fef00ef442d92dda9c0711ac2))
* **websocket:** deliver v1 Listen and Speak events to every handler when one throws ([5f2ba58](https://github.com/deepgram/deepgram-dotnet-sdk/commit/5f2ba586e77bcb38b841b53c4f2d052a7b3bf9d3)), closes [#469](https://github.com/deepgram/deepgram-dotnet-sdk/issues/469)
* **websocket:** drop stale received frames ([8285bd9](https://github.com/deepgram/deepgram-dotnet-sdk/commit/8285bd97ff40fa0cac105cca639c5d74aaca6e31))
* **websocket:** preserve autoflush across reconnect ([3d5b755](https://github.com/deepgram/deepgram-dotnet-sdk/commit/3d5b7553d17d38273caf1f2086098d97f6d50492))

## [7.5.0](https://github.com/deepgram/deepgram-dotnet-sdk/compare/7.4.1...7.5.0) (2026-11-13)


### Features

* **listen:** Add `DetectEntities` to Nova streaming requests. Final transcript results now expose typed entities with their label, normalized value, optional raw spoken value, confidence, and word span. Add `DiarizeModel` to select the `v1` or `latest` diarization model; setting it enables diarization without also setting `Diarize`. ([3b7735d](https://github.com/deepgram/deepgram-dotnet-sdk/commit/3b7735d883870801e102fb0646e55c728caa9338))
* **speak:** Add the `Speed` option to Aura streaming TTS connections so callers can control synthesis speed. ([7cc1c29](https://github.com/deepgram/deepgram-dotnet-sdk/commit/7cc1c29b9bc3101f250de209f287c1c2042afef9))


### Bug Fixes

* **listen:** Make the streaming entity-detection example independent of the caller's working directory and ensure the live test waits for final transcription before checking entity results. ([d55bc5c](https://github.com/deepgram/deepgram-dotnet-sdk/commit/d55bc5c2b351c4383d66da374467551969c6ddf6))
* **speak:** Return audio streams from REST TTS `ToStream` APIs rewound to the beginning so callers can read them immediately. ([865e727](https://github.com/deepgram/deepgram-dotnet-sdk/commit/865e7279138f037fd6dcf8582559ceebce5432e1))

## [7.4.1](https://github.com/deepgram/deepgram-dotnet-sdk/compare/7.4.0...7.4.1) (2026-11-12)


### Bug Fixes

* **agent:** Redact the caller-supplied Voice Agent prompt and greeting from connection settings logs. This prevents conversation content from being written to the SDK's default `log.txt` while retaining safe configuration details for troubleshooting. ([0066fa7](https://github.com/deepgram/deepgram-dotnet-sdk/commit/0066fa7311f8a1686b44fade72108357072b6241))

## [7.4.0](https://github.com/deepgram/deepgram-dotnet-sdk/compare/7.3.1...7.4.0) (2026-11-12)


### Features

* **agent:** Add typed Listen, Think, and Speak provider settings to Voice Agent configuration. ([d44f2e4](https://github.com/deepgram/deepgram-dotnet-sdk/commit/d44f2e47f765e79d55b9f1a13961cf34517d9747))
* **agent:** Add optional conversation context to Voice Agent settings so callers can provide session context at startup. ([a58fa16](https://github.com/deepgram/deepgram-dotnet-sdk/commit/a58fa16172a9ff2993c6344eb1415b521dbad0f7))


### Bug Fixes

* **agent:** Redact conversation context from settings logs and omit the field when no client-side context is configured. ([a58fa16](https://github.com/deepgram/deepgram-dotnet-sdk/commit/a58fa16172a9ff2993c6344eb1415b521dbad0f7))
* **websocket:** Redact API keys, bearer tokens, callback values, and sensitive connection options from WebSocket connect logs across all current clients. ([488a669](https://github.com/deepgram/deepgram-dotnet-sdk/commit/488a669e19f33482cd065dea22d0c25b3a7e7cd5))

## [7.3.1](https://github.com/deepgram/deepgram-dotnet-sdk/compare/7.3.0...7.3.1) (2026-11-09)


### Bug Fixes

* **websocket:** fix retry and teardown behavior in current v2 WebSocket clients (Listen, Speak, Agent, Flux STT, and Flux TTS), so failed or dropped connections release their own resources, retries establish a usable connection, and stale cleanup cannot tear down a later connection. ([18c8e35](https://github.com/deepgram/deepgram-dotnet-sdk/commit/18c8e35ff4d5252813aea45d780a2cd79c0947aa))
* **websocket:** send Voice Agent Settings before Open handlers and queued messages, and keep connection-specific controls scoped to their active connection. ([46aecb6](https://github.com/deepgram/deepgram-dotnet-sdk/commit/46aecb67ee4ce252e4e20f773b89092f46a6dca5))

## [7.3.0](https://github.com/deepgram/deepgram-dotnet-sdk/compare/7.2.1...7.3.0) (2026-11-09)


### Features

* **websocket:** Add `DeepgramWsClientOptions.ConfigureClientWebSocket` to configure the underlying `ClientWebSocketOptions` before every connection on current Listen, Speak, Agent, Flux STT, and Flux TTS clients. This supports settings the SDK does not expose, including WebSocket ping/pong keep-alive settings; the callback runs after SDK headers and a thrown callback leaves the client reusable. Deprecated v1 WebSocket clients ignore the option. ([ad6d7c9](https://github.com/deepgram/deepgram-dotnet-sdk/commit/ad6d7c9cb26093dc139327b7341eb969d8a56f06))

## [7.2.1](https://github.com/deepgram/deepgram-dotnet-sdk/compare/7.2.0...7.2.1) (2026-10-30)


### Bug Fixes

* **flux:** scope stale stop cleanup ([a8d4d2d](https://github.com/deepgram/deepgram-dotnet-sdk/commit/a8d4d2d13f0caae9e48f0bebce26868201f9bee8))
* **websocket:** dispose failed connect scopes ([ddf0eec](https://github.com/deepgram/deepgram-dotnet-sdk/commit/ddf0eec2fd7622cbca06d429a0e9815a473d709c))
* **websocket:** isolate failed connect cleanup ([9ed3624](https://github.com/deepgram/deepgram-dotnet-sdk/commit/9ed3624a4685a5cdca26c31904b1ef53270a7e7e))
* **websocket:** let Connect retry after a failed connection attempt ([8cd512f](https://github.com/deepgram/deepgram-dotnet-sdk/commit/8cd512fd767cb1b6fa8a3e55022c61d74dad4823))
* **websocket:** scope stale stop cleanup ([c0c11bf](https://github.com/deepgram/deepgram-dotnet-sdk/commit/c0c11bf01c3fbb1cdcb5fd7e691cf827aa953d8c))
* **websocket:** serialize retry cleanup publication ([d9b1e1e](https://github.com/deepgram/deepgram-dotnet-sdk/commit/d9b1e1e7a86159cf405315d1d3f51859f5729178))

## [7.2.0](https://github.com/deepgram/deepgram-dotnet-sdk/compare/7.1.3...7.2.0) (2026-10-13)


### Features

* **self-hosted:** Add `CreateSelfHostedDistributionCredentialsClient()` for the current `/v1/projects/{project_id}/self-hosted/distribution/credentials` endpoints, including typed create options and responses, while retaining the legacy on-prem client. ([24adb8e](https://github.com/deepgram/deepgram-dotnet-sdk/commit/24adb8e8402b4d8cb975de777a4d2420370e5f9f))
* **agent:** Add `CreateAgentProtocolClient()` and typed Voice Agent protocol controls, events, acknowledgements, warnings, history, and latency reports without changing legacy `IAgentWebSocketClient` fallback behavior. ([80b4e6f](https://github.com/deepgram/deepgram-dotnet-sdk/commit/80b4e6f92dba8f7f5d1d70aa2761c1971b1f9b77))
* **agent:** Add `CreateAgentCatalogClient()` to list available Think models and support typed custom Think-provider frames with arbitrary JSON content. ([2eac499](https://github.com/deepgram/deepgram-dotnet-sdk/commit/2eac4999c228d2427e5d4168ec2efc7b59a08885))
* Add current API request and response fields across Aura REST and streaming TTS, Listen REST and WebSocket, Text Intelligence, Management, and Voice Agent models, including Model Improvement Program opt-out and metadata tags. ([971f8c9](https://github.com/deepgram/deepgram-dotnet-sdk/commit/971f8c99a48eb9af57c3ada7df9104fce87b7207))
* **flux:** Add Flux STT numeral formatting and number redaction options for connection setup and mid-session `Configure` updates. ([1cb7168](https://github.com/deepgram/deepgram-dotnet-sdk/commit/1cb7168e4351a53f64585934a4a74e3c44fb385b))
* **flux:** Add Flux TTS helpers for IPA pronunciation markers in REST and WebSocket text, plus REST-only pause markers. ([70db782](https://github.com/deepgram/deepgram-dotnet-sdk/commit/70db7821dc73edeaadc144f5efb91151181c31f6))
* **listen:** Add `SendConfigure` for Nova-3 streaming so callers can update keyterms and feature flags during a session, with typed server rejection details. ([95bd033](https://github.com/deepgram/deepgram-dotnet-sdk/commit/95bd033acfcd0136c476000d6d0794e44ee5ebf4))
* **manage:** Add `CreateManagementReportingClient()` with typed usage and billing breakdowns, billing fields, purchases, and reporting filters while preserving existing `IManageClient` APIs. ([d2faa81](https://github.com/deepgram/deepgram-dotnet-sdk/commit/d2faa81092f9e778009e02a14a959e09d2ea4171))
* **speak:** Add `MipOptOut` to the current Speak WebSocket options so Aura streaming callers can send `mip_opt_out=true`. ([99a3a5d](https://github.com/deepgram/deepgram-dotnet-sdk/commit/99a3a5d14dd27cd6313205cc41c423e045c8827b))


### Bug Fixes

* **manage:** Use `decimal` rather than `double` for billing and purchase amounts to preserve exact currency values in sums and comparisons. ([730100a](https://github.com/deepgram/deepgram-dotnet-sdk/commit/730100a7eccfacf5ca663c9adb2f5c209cb54263))
* Mark the legacy self-hosted client factory and concrete client types obsolete, and direct callers to `SelfHostedDistributionCredentialsClient` for the current self-hosted distribution credentials routes. ([db2bf04](https://github.com/deepgram/deepgram-dotnet-sdk/commit/db2bf04517444d5734c76866f2439fef31621b0c))

## [7.1.3](https://github.com/deepgram/deepgram-dotnet-sdk/compare/7.1.2...7.1.3) (2026-10-05)


### Bug Fixes

* **Listen v1 WebSocket:** `LiveSchema.Model` is optional. `Connect` no longer throws `NullReferenceException` when a caller omits the model, with or without keyterms. Keyterms with an explicitly non-Nova-3 model still fail validation with `DeepgramException`. ([4fa3fe1](https://github.com/deepgram/deepgram-dotnet-sdk/commit/4fa3fe135148741cafce7f1c8ec768108fc6737c))

## [7.1.2](https://github.com/deepgram/deepgram-dotnet-sdk/compare/7.1.1...7.1.2) (2026-09-30)


### Bug Fixes

* **websocket:** Surface unknown, malformed, and non-object server frames through the existing `Unhandled` event instead of dropping them or treating them as fatal ([829305a](https://github.com/deepgram/deepgram-dotnet-sdk/commit/829305a07e1f5c223aad400f2ebcd091e0e9313e), [3fb72e8](https://github.com/deepgram/deepgram-dotnet-sdk/commit/3fb72e851afea78cf05e84df1de9e6ae92a32842), [668a3ff](https://github.com/deepgram/deepgram-dotnet-sdk/commit/668a3ff69c5bd216a9b5bfe8667f0a9bd78ab1b5), [26f5910](https://github.com/deepgram/deepgram-dotnet-sdk/commit/26f59104e5c4dd725d4f612a953784f4d16cf96a), [ed49d27](https://github.com/deepgram/deepgram-dotnet-sdk/commit/ed49d277980d82d722986a558e322598047fee6a))
* **websocket:** Add opt-in `DeepgramWebSocketException` errors for rejected WebSocket upgrades, including an inspectable HTTP status code; raw `WebSocketException` remains the default behavior in 7.x ([f581f81](https://github.com/deepgram/deepgram-dotnet-sdk/commit/f581f815cc6069c526b07f79862d138c82e2555b), [9e981b9](https://github.com/deepgram/deepgram-dotnet-sdk/commit/9e981b9907a9f027d446ead1b8b6941d3f8f1ab1), [3dee0cd](https://github.com/deepgram/deepgram-dotnet-sdk/commit/3dee0cd874d0792bb1bed55ecf00f72e6ec44529))
