// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using Deepgram.Models.Flux.WebSocket;

namespace Deepgram.Clients.Interfaces.v2;

/// <summary>
/// (PREVIEW) A Flux (v2 listen) WebSocket client that can also deliver typed Warning messages.
/// Kept as a derived interface so <see cref="IFluxWebSocketClient"/> stays source compatible
/// for existing implementers and mocks. Create one with
/// <c>ClientFactory.CreateFluxWarningClient</c>. The concrete <c>FluxWebSocketClient</c> exposes
/// the same members directly. This interface also carries <c>SendForceEndTurn</c>, the call that
/// produces the FORCE_END_TURN_NO_ACTIVE_TURN warning, so interface-typed code needs no cast.
/// The 8.0 interface revision can fold both members into <see cref="IFluxWebSocketClient"/>.
/// </summary>
public interface IFluxWarningClient : IFluxWebSocketClient
{
    /// <summary>
    /// Flushes queued audio, then sends ForceEndTurn to end the current turn on your own signal.
    /// When no turn is active the server ignores it and replies with a Warning (code
    /// FORCE_END_TURN_NO_ACTIVE_TURN). Same behavior as the concrete client's method.
    /// </summary>
    public Task SendForceEndTurn();

    /// <summary>
    /// Subscribe to a Warning event from the Deepgram API, for example
    /// <see cref="FluxWarningCodes.ForceEndTurnNoActiveTurn"/>. The connection stays open.
    /// Without a subscriber, Warning messages arrive as Unhandled, as before.
    /// </summary>
    /// <param name="eventHandler"></param>
    /// <returns>True if successful</returns>
    public Task<bool> Subscribe(EventHandler<WarningResponse> eventHandler);
}
