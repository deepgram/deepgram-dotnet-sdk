# API-spec parity

This SDK is hand-written. It does not have a Fern generator target, so generated
SDK changes do not automatically reach C#. Use this document to keep the public
.NET surface aligned with the Deepgram API definitions.

## Baseline

- **API definitions:** `deepgram/deepgram-docs`
- **Reviewed spec snapshot:** `ecef023aaf811e314e52e3f8cb9c3fc4de4064c8`
  (`2026-12-08`, the latest commit touching `api/specs` on `deepgram-docs` `origin/main` as of 2026-12-09)
- **Previous snapshot:** `229defd4c32f220af07902c24efca5e94b4c47a4`
  (`2026-11-10`). The 14 rows below were implemented against it, and the
  snapshot-to-snapshot diff is recorded under "Spec changes since 229defd".
- **.NET SDK baseline:** `7.7.0` (tag `4c98eb9`) plus unreleased `main`, verified on 2026-12-09
- **Contract fixture:** `Deepgram.Tests/Fixtures/ApiParity/current-contract.json` keeps its own
  `specSnapshot` (`229defd`), which no test compares with the snapshot above. It
  records the wire fields of implemented rows, so it only changes when a row does.
- **Generated SDKs:** reviewed against `229defd` only (Java `0.11.5`,
  JavaScript `5.20.0`, Python `7.19.0`). They have not been re-reviewed against
  `ecef023aa`.

`deepgram-docs` can receive content-only changes after this commit. Before
treating an update as an SDK change, inspect the diff under
`api/specs/openapi/` and `api/specs/asyncapi/`, including both `overrides.yml`
files.

## Current parity matrix

| API surface | SDK model or client | Status | Required regression coverage |
| --- | --- | --- | --- |
| `/v1/listen` REST `language_hint` | `PreRecordedSchema`, `Alternative` | Supported | Exact repeated-query serialization plus normalized `LanguagesHinted` unit and gated live assertions. |
| `/v1/listen` REST `redact_usage` | `PreRecordedSchema` | Supported | Lowercase serialization plus a gated live Nova-3 request. |
| `/v1/listen` WebSocket `language_hint` | `Models/Listen/v2/WebSocket/LiveSchema`, `Alternative` | Supported | Repeated connection-query serialization plus normalized `LanguagesHinted` unit and gated live assertions. |
| `/v1/listen` WebSocket `redact_usage` | `Models/Listen/v2/WebSocket/LiveSchema` | Supported | Lowercase connection-query serialization plus a gated live multilingual stream. |
| Flux STT connection `redact_usage` | `FluxSchema` | Supported | Lowercase `/v2/listen` query serialization plus a gated live Flux session. |
| Flux STT Configure `redact_usage` | `ConfigureSchema` | Supported | Configure-frame serialization and a gated live ConfigureSuccess assertion. |
| Flux STT `Warning` message | `WarningResponse`, `IFluxWarningClient` | Supported | Spec-shape deserialization, subscriber dispatch, Unhandled fallback without a subscriber, and a gated live `FORCE_END_TURN_NO_ACTIVE_TURN` warning. |
| Flux TTS REST `normalize_volume` | `Models/Flux/Speak/REST/SpeakSchema` | Supported | Lowercase URL serialization, omission when unset, and a gated live batch request. |
| Flux TTS WebSocket `normalize_volume` | `Models/Flux/Speak/WebSocket/SpeakSchema` | Supported | Lowercase connection-query serialization, omission when unset, and a gated live stream. |
| Voice Agent Think Live settings | `Agent`, typed provider models | Supported | Full payload serialization plus a gated SettingsApplied integration test. |
| Voice Agent dynamic filler (`InjectAgentMessage` with `is_dynamic: true`) | `AgentInjectDynamicAgentMessageSchema`, `SendInjectDynamicAgentMessage`, `AgentWarningCodes.DynamicFillerUnavailable` | Supported | Exact frame (`is_dynamic` always sent, `message` never sent, `behavior` omitted when unset), warning-code coverage, and a gated live test that checks the server accepts the frame and answers with the documented `DYNAMIC_FILLER_UNAVAILABLE` warning when no turn is in progress. A real filler line needs a pending wait, which the live test does not create. |
| Voice Agent `UpdateThink_Live` | protocol schema and extension | Supported | Exact control-frame serialization plus typed `ThinkLiveUpdated` dispatch coverage. |
| Voice Agent NVIDIA Think provider (`type: nvidia`) | `NvidiaThinkProvider` | Supported | Full provider serialization, a type-and-model-only default frame, omission of every unset property, and a gated SettingsApplied integration test. |
| `/v1/listen` WebSocket `ConfigureSuccess` and `ConfigureFailure` | `ConfigureSuccessResponse`, `ConfigureFailureResponse`, `ConfigureFailureCodes`, `IListenConfigureClient` | Supported | Response deserialization (keyterms replaced, cleared and omitted), dispatch to subscribers, delivery as Unhandled when nobody subscribed, and gated live tests for Nova-3 success and Nova-2 `CONFIGURE_KEYTERMS_NOT_SUPPORTED`. |
| Voice Agent `FrustrationDetected` | protocol response and interface | Supported | Typed payload dispatch and no-subscriber forward-compat coverage. |
| Think Live function fillers | `Function` | Supported | All wire names serialize and the gated Think Live settings test covers server acceptance. |
| Voice Agent `conversational_behavior` | `ConversationTextResponse` | Supported | Values dispatch typed and legacy/self-hosted payloads default to `default`. |
| Voice Agent Deepgram Think provider options | `DeepgramThinkProvider` | Supported | Full provider serialization plus a gated SettingsApplied integration test. |
| Voice Agent Settings `agent.think` and `UpdateThink` `think`, one object or an array | `Think` (`ThinkProviders`) | Supported | Exact Settings frame from a loopback server for the array, single-object and array-over-single cases, the `UpdateThink` frame read off the socket through `SendUpdateThink` (validation included), empty-list handling for `think` and `speak`, and a gated SettingsApplied test with a two-item array. |
| Voice Agent Settings `agent.speak`, one provider or an array | `Speak` (`Provider`, `Endpoint`, `SpeakProviders`) | Supported | Exact Settings frame from a loopback server for the array, single-provider and array-over-single cases, plus a gated SettingsApplied test with a two-provider array. |

### Spec changes since `229defd`

`git diff 229defd..ecef023aa -- api/specs` touches only Voice Agent schemas
(4 commits: #1308, #1414, #1427, #1435). No Listen, Speak or Flux surface
changed.

| API surface | SDK model or client | Status | Required regression coverage |
| --- | --- | --- | --- |
| Voice Agent NVIDIA Think provider (`type: nvidia`, #1308) | No typed model: there is no `NvidiaThinkProvider` in `Models/Agent/v2/WebSocket/Providers/`. `Think.Provider` is `dynamic`, so an ad hoc object with `type: nvidia` can be sent today. | **Pending** | New record with `type`, `version`, `model`, `temperature`, `reasoning_mode`, a `GroqThinkProvider`-style omit-when-null serialization test, and a gated SettingsApplied test. |
| Think models catalog `nvidia` and `deepgram` variants, discriminated on `provider` (#1427, #1435) | `AgentThinkModelsResponse`, `AgentThinkModel` (`id`, `name`, `provider` as strings) | Supported (untested) | Every variant has the same three fields, so the flat model reads them. Add a fixture case in `AgentCatalogClientTests` with `nvidia` and `deepgram` entries. |
| Voice Agent Deepgram speak provider, more `flux-*` voices (#1414; `version: v2` and `flux-*` voices already existed at `229defd`) | `DeepgramSpeakProvider` (`Version`, `Model` as strings) | Supported (untested) | Model names are strings, so new voices need no change. Add one serialization case for `version: v2` with a `flux-*` model. |
| `think.endpoint` rules (#1308) | `Endpoint` (`URL`, `Headers` nullable) | Supported | Wire shape unchanged. The server now rejects a `deepgram` provider that has an endpoint (`INVALID_SETTINGS`), and `headers` is optional. Document this in the examples, no model change. |
| `UpdatePrompt` appends to the current system prompt (#1308) | `AgentUpdatePromptSchema` | Supported | Wire shape unchanged. Description-only change. Check README and `docs/codedocs` wording before claiming it replaces the prompt. |

### Open gaps from the full spec audit (2026-12-08)

Found by comparing every `deepgram-docs` route, query parameter and message
type at `ecef023aa` with the SDK source. Response-body fields, enum values and
nested response types were not audited. Rows stay **Pending** until a PR adds
the model plus an exact wire regression test and moves the row up to the
matrix above.

| API surface | SDK model or client | Status | Required regression coverage |
| --- | --- | --- | --- |
| Voice Agent dynamic filler (`InjectAgentMessage` with `is_dynamic: true`, `behavior`) and the `DYNAMIC_FILLER_UNAVAILABLE` warning | None. `SendInjectAgentMessage` throws `ArgumentException` when `Message` is blank, so a dynamic frame (no `message`) cannot be sent today. | **Pending** | New schema with `is_dynamic` and `behavior`, a separate send path that skips the `Message` check, an exact-frame test, a check that the existing `AgentWarningResponse` surfaces `DYNAMIC_FILLER_UNAVAILABLE`, and a gated test that needs `agent.think_live`. |
| `/v1/listen` WebSocket `ConfigureSuccess` and `ConfigureFailure` | `Models/Listen/v2/WebSocket` has `ConfigureSchema` only | **Pending** | Response models, dispatch through the typed events, and a gated live Configure round trip. |
| Flux STT (`/v2/listen`) `Warning` message | None. `ErrorResponse` covers `FatalError` only. | **Pending** | Response model with `code`, `description`, `request_id` and `sequence_id`, typed dispatch, and a forward-compat test with no subscriber. |

Checked and not gaps: `AgentInjectAgentMessageSchema` (the type
`SendInjectAgentMessage` accepts) already sends `message` and `behavior`; the
older `InjectAgentMessageSchema` that sends `content` is not referenced by any
client. `ClientFactory.CreateSelfHostedClient` is already `[Obsolete]` and
points to the client that uses the spec route
`self-hosted/distribution/credentials`. The `/v1/speak` WebSocket
`speed` and `mip_opt_out` parameters are already on
`Models/Speak/v2/WebSocket/SpeakSchema.cs`, which is the schema the current
`SpeakWebSocketClient` uses; the `Models/Speak/v1/WebSocket` copy belongs to the
frozen, deprecated v1 client.

The expanded Flux TTS voice roster is not listed as a gap. The .NET SDK accepts
model names as strings, so newly listed server models work without a generated
enum update.

`Deepgram.Tests/Fixtures/ApiParity/current-contract.json` records each supported
public field and wire name in this matrix. `ApiSpecParityContractTests` runs in
the ordinary test job and fails when a recorded field or its wire name disappears.

## Implementation sequence

1. **Speech-to-text controls:** add Nova `language_hint` and `redact_usage`,
   then Flux STT connection and Configure `redact_usage`.
2. **Flux TTS volume normalization:** add `normalize_volume` to both batch and
   streaming schemas.
3. **Voice Agent Think Live:** add settings, control and event types, function
   filler options, and conversational behavior.
4. **NVIDIA Think provider:** add `NvidiaThinkProvider`, then the catalog and
   Flux speak fixture cases from "Spec changes since 229defd".
5. **Open gaps from the full audit:** work through the Pending rows in "Open
   gaps from the full spec audit", one focused PR per row.

Each implementation PR must update this matrix from `Pending` to `Supported`
and link its focused unit tests. Use additive public models and omit unset
properties with `JsonIgnoreCondition.WhenWritingNull`.

## Review workflow

For an API-spec change:

1. Inspect the OpenAPI or AsyncAPI change and the matching override.
2. Compare the generator output in Java, JavaScript, and Python when it is
   available. Treat it as a shape and wire-behavior oracle, not as .NET code to
   copy mechanically.
3. Map the change to the current .NET REST schema, WebSocket connection schema,
   control model, response model, and public interface.
4. Add exact query-string or frame assertions, plus response dispatch coverage
   for new server events.
5. Update this matrix, examples, README sections, and the applicable
   code-documentation page. For an added or changed field, update
   `current-contract.json` and add an exact query, frame, response, or dispatch
   regression test before marking the matrix row Supported.

Do not add CI that fetches a mutable remote specification. Keep this reviewed
local baseline and update its snapshot in the same change that implements new
API surface.
