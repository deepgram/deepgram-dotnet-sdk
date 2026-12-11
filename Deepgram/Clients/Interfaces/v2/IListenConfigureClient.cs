// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using Deepgram.Models.Listen.v2.WebSocket;

namespace Deepgram.Clients.Interfaces.v2;

/// <summary>
/// Adds the responses to a Configure message without changing the
/// <see cref="IListenWebSocketClient"/> contract, so existing implementations keep compiling.
/// </summary>
/// <remarks>
/// The server answers every Configure with exactly one ConfigureSuccess or ConfigureFailure. Each
/// response type is delivered to the Unhandled event, as before this interface existed, until you
/// subscribe to that type. Subscribing to one type moves only that type to its handler; the other
/// still reaches Unhandled.
/// </remarks>
public interface IListenConfigureClient : IListenWebSocketClient
{
    /// <summary>
    /// Subscribe to a ConfigureSuccess event from the Deepgram API
    /// </summary>
    /// <returns>True if successful</returns>
    Task<bool> Subscribe(EventHandler<ConfigureSuccessResponse> eventHandler);

    /// <summary>
    /// Subscribe to a ConfigureFailure event from the Deepgram API
    /// </summary>
    /// <returns>True if successful</returns>
    Task<bool> Subscribe(EventHandler<ConfigureFailureResponse> eventHandler);
}
