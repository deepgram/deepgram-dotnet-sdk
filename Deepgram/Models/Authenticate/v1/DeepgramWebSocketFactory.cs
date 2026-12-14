// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

namespace Deepgram.Models.Authenticate.v1;

/// <summary>
/// Creates and connects the WebSocket a streaming client uses, in place of the SDK's own
/// <see cref="ClientWebSocket"/>. Set it as <see cref="DeepgramWsClientOptions.WebSocketFactory"/>.
/// </summary>
/// <param name="uri">The full URI the client would connect to, including query parameters.</param>
/// <param name="headers">
/// The request headers the client would send: the authentication header when credentials exist,
/// then <see cref="IDeepgramClientOptions.Headers"/>, then headers the client adds itself.
/// Values may be credentials; do not log them.
/// </param>
/// <param name="cancellationToken">Cancelled when the connect times out or the client is stopped or disposed.</param>
/// <returns>
/// A connected <see cref="WebSocket"/> whose <see cref="WebSocket.State"/> is <see cref="WebSocketState.Open"/>.
/// The client owns it from then on and disposes it when the connection ends.
/// </returns>
public delegate Task<WebSocket> DeepgramWebSocketFactory(
    Uri uri,
    IReadOnlyDictionary<string, string> headers,
    CancellationToken cancellationToken);
