// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

namespace Deepgram.Models.Listen.v2.WebSocket;

/// <summary>
/// Values of <see cref="ConfigureFailureResponse.Code"/> that the <c>/v1/listen</c> API documents.
/// </summary>
public static class ConfigureFailureCodes
{
    /// <summary>The stream's model does not support mid-stream keyterm updates. Only Nova-3 models do.</summary>
    public const string KeytermsNotSupported = "CONFIGURE_KEYTERMS_NOT_SUPPORTED";

    /// <summary>The keyterms exceed the 500-token keyterm limit.</summary>
    public const string KeytermLimitExceeded = "CONFIGURE_KEYTERM_LIMIT_EXCEEDED";

    /// <summary>Another Configure is still awaiting its response.</summary>
    public const string AlreadyPending = "CONFIGURE_ALREADY_PENDING";

    /// <summary>The server failed to apply the configuration.</summary>
    public const string InternalError = "CONFIGURE_INTERNAL_ERROR";
}

/// <summary>
/// Sent by the <c>/v1/listen</c> API when a Configure message was rejected in full. The stream
/// keeps its previous configuration and stays open.
/// </summary>
public record ConfigureFailureResponse
{
    /// <summary>
    /// ConfigureFailure event type.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("type")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public ListenType? Type { get; set; } = ListenType.ConfigureFailure;

    /// <summary>
    /// The unique identifier of the request.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("request_id")]
    public string? RequestId { get; set; }

    /// <summary>
    /// Why the Configure was rejected. See <see cref="ConfigureFailureCodes"/> for the documented values.
    /// Kept as a string so a code added later still reads.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("code")]
    public string? Code { get; set; }

    /// <summary>
    /// A human-readable explanation of the rejection.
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
