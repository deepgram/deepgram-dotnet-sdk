// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using Deepgram.Models.Flux.WebSocket;

namespace Deepgram.Clients.Interfaces.v2;

/// <summary>
/// (PREVIEW) A Flux (v2 listen) WebSocket client that can also deliver typed Warning messages.
/// Kept as a derived interface so <see cref="IFluxWebSocketClient"/> stays source compatible
/// for existing implementers and mocks. Create one with
/// <c>ClientFactory.CreateFluxWarningClient</c>.
/// </summary>
public interface IFluxWarningClient : IFluxWebSocketClient
{
    /// <summary>
    /// Subscribe to a Warning event from the Deepgram API, for example
    /// <see cref="FluxWarningCodes.ForceEndTurnNoActiveTurn"/>. The connection stays open.
    /// Without a subscriber, Warning messages arrive as Unhandled, as before.
    /// </summary>
    /// <param name="eventHandler"></param>
    /// <returns>True if successful</returns>
    public Task<bool> Subscribe(EventHandler<WarningResponse> eventHandler);
}
