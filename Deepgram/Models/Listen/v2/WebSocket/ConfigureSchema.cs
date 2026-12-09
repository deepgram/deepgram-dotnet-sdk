// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

namespace Deepgram.Models.Listen.v2.WebSocket;

/// <summary>
/// Updates selected settings on an open <c>/v1/listen</c> stream. Keyterm updates work on Nova-3
/// streams on <c>api.deepgram.com</c>. They are not yet available on the EU, Australia, or India
/// regional hosts, and this SDK has not been checked against those hosts. The server answers every
/// Configure with one <see cref="ConfigureSuccessResponse"/> or <see cref="ConfigureFailureResponse"/>
/// (checked against <c>api.deepgram.com</c> in December 2026). Subscribe to both through
/// <see cref="Deepgram.Clients.Interfaces.v2.IListenConfigureClient"/>; with no subscriber they
/// arrive as Unhandled. A rejection leaves the stream open on its previous settings, with a
/// <see cref="ConfigureFailureCodes"/> code such as <c>CONFIGURE_KEYTERMS_NOT_SUPPORTED</c>
/// (keyterms on a model other than Nova-3) or <c>CONFIGURE_KEYTERM_LIMIT_EXCEEDED</c> (more than the
/// 500-token keyterm limit). The SDK does not check the limit before sending. Wait for the response
/// before sending another Configure, because only one can be pending.
/// </summary>
public class ConfigureSchema
{
    [JsonPropertyName("type")]
    public string Type { get; } = "Configure";

    /// <summary>
    /// Replaces the current keyterm list. An empty list clears keyterms; <c>null</c> leaves them unchanged.
    /// Keep each update under the 500-token keyterm limit.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("keyterms")]
    public List<string>? Keyterms { get; set; }

    /// <summary>
    /// Updates supported formatting features, such as <c>numerals</c>.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("features")]
    public Dictionary<string, bool>? Features { get; set; }

    public override string ToString() => JsonSerializer.Serialize(this, JsonSerializeOptions.DefaultOptions);
}
