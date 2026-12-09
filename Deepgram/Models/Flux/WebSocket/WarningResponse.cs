// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

namespace Deepgram.Models.Flux.WebSocket;

/// <summary>
/// Warning codes the Deepgram Flux (v2 listen) API documents. The server may add more, so
/// compare <see cref="WarningResponse.Code"/> as a string and tolerate unknown values.
/// </summary>
public static class FluxWarningCodes
{
    /// <summary>
    /// A ForceEndTurn message arrived while no turn was active. The server ignored it.
    /// </summary>
    public const string ForceEndTurnNoActiveTurn = "FORCE_END_TURN_NO_ACTIVE_TURN";
}

/// <summary>
/// (PREVIEW) Informational message sent by the Deepgram Flux (v2 listen) API. The server
/// ignores the requested action and keeps the connection open, unlike <see cref="ErrorResponse"/>.
/// </summary>
public record WarningResponse
{
    /// <summary>
    /// Warning event type. The wire value is "Warning".
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("type")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public FluxType? Type { get; set; } = FluxType.Warning;

    /// <summary>
    /// The unique identifier of the request.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("request_id")]
    public string? RequestId { get; set; }

    /// <summary>
    /// Starts at 0 and increments for each message the server sends to the client,
    /// including messages of other types.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("sequence_id")]
    public int? SequenceId { get; set; }

    /// <summary>
    /// Warning code in SCREAMING_SNAKE_CASE, e.g. FORCE_END_TURN_NO_ACTIVE_TURN.
    /// See <see cref="FluxWarningCodes"/>.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("code")]
    public string? Code { get; set; }

    /// <summary>
    /// Human-readable description of the warning.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("description")]
    public string? Description { get; set; }

    /// <summary>
    /// Override ToString method to serialize the object
    /// </summary>
    public override string ToString()
    {
        return JsonSerializer.Serialize(this, JsonSerializeOptions.DefaultOptions);
    }
}
