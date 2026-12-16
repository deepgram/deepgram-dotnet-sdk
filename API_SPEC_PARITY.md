# API-spec parity

This SDK is hand-written. It does not have a Fern generator target, so generated
SDK changes do not automatically reach C#. Use this document to keep the public
.NET surface aligned with the Deepgram API definitions.

## Baseline

- **API definitions:** `deepgram/deepgram-docs`
- **Reviewed spec snapshot:** `229defd4c32f220af07902c24efca5e94b4c47a4`
  (`2026-11-10`)
- **.NET SDK baseline:** `7.5.1`
- **Generated SDKs reviewed against the same snapshot:** Java `0.11.5`,
  JavaScript `5.20.0`, and Python `7.19.0`
- **Flux STT v1.5 rows (not in the snapshot yet):** reviewed against
  deepgram-docs PR #1415 head `2ccd18ff`, for
  `api/specs/asyncapi/schemas/schemas.listen.v2.yml` only. That file is
  identical at the PR's earlier heads (`491ac249`, `5281babf`), and `main` has
  not changed it since `229defd4`. The per-word `language` row comes from
  deepgram-docs PR #1452 (head `f0d10700`). Re-pin the snapshot once both merge.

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
| Flux STT versioned model names (`flux-general-en-v1.0`, `flux-general-en-v1.5`, `flux-general-multi-v1.0`, `flux-general-multi-v1.5`) | `FluxSchema.Model` (plain string) | Supported | Exact `/v2/listen` query for bare, versioned, and unrecognized names (`FluxModelVersionTests`). |
| Flux STT `Connected` `model_info` | `ConnectedResponse.ModelInfo`, `FluxModelInfo` | Supported | Parse and dispatch with and without `model_info`; absent stays null and omitted on re-serialization (`FluxModelVersionTests`). |
| Flux STT connection `keyterm` and `language_hint` with a versioned multilingual model | `FluxSchema` | Supported | Exact repeated-query serialization with `flux-general-multi-v1.5` (`FluxModelVersionTests`). |
| Flux STT per-word `language` on `TurnInfo` (deepgram-docs PR #1452, not yet in the reviewed snapshot) | `Word.Language` (nullable) | Supported | Parse with and without the field; absent stays null and omitted on re-serialization (`FluxModelVersionTests`). |
| Flux STT Configure `keyterms` and `language_hints` | `ConfigureSchema`, `ConfigureSuccessResponse`, `TurnInfoResponse.LanguagesHinted` | Supported | Exact Configure frame (`FluxModelVersionTests`) and Configure API-shape serialization (`FluxClientTests`). |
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

The expanded Flux TTS voice roster is not listed as a gap. The .NET SDK accepts
model names as strings, so newly listed server models work without a generated
enum update. The same applies to versioned Flux STT model names: the SDK sends
`FluxSchema.Model` unchanged and does not validate it.

Flux STT `model_info` is nullable because the specification does not list it as
required and the server can send no model information. Whether it becomes
required, and how a retired `-v1.0` model name behaves, are open; the SDK makes
no assumption about either.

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
