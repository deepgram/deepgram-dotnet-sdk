// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using Deepgram.Models.Flux.Speak.WebSocket;

namespace Deepgram.Clients.Interfaces.v2;

/// <summary>
/// Implements the Flux (v2 speak) text-to-speech WebSocket Client: stream text in and
/// receive synthesized audio out, turn by turn, for voice-agent pipelines.
///
/// Sends five client messages — Speak, Flush, Interrupt, Configure, and Close. There
/// are intentionally no binary-send members (the client receives audio, it does not send it).
/// </summary>
public interface IFluxSpeakWebSocketClient
{
    #region Connect and Disconnect
    /// <summary>
    /// Connects to the Deepgram Flux (v2 speak) WebSocket API.
    /// </summary>
    /// <remarks>
    /// Open event handlers run before Connect() returns, and the receive loop starts only after they
    /// return, so an Open handler that waits for a message from the server blocks until its own
    /// timeout. A blocking Stop().Wait() inside an Open handler waits out this client's close grace
    /// period (<c>DefaultCloseGracePeriodMs</c>, 3 s). An exception thrown by an Open handler is
    /// logged at Error level and Connect() still returns true. SendText(), SendFlush(),
    /// SendInterrupt() and SendConfigure() are not queued: while the client is not connected,
    /// including while Connect() is still in progress, they are dropped. If a previous connection is
    /// still being released, Connect() waits for that to finish (within its connect token) and then
    /// opens a new connection. If another Connect() is still opening the connection or a Stop() is
    /// closing it, Connect() waits for it within the same timeout and returns true only for an open
    /// connection that is not stopping.
    /// A Stop() that begins before Connect() returns (for example, from an Open handler) makes
    /// Connect() return false even after Open fired; Close then follows.
    /// If the previous connection's Close handlers are still running once it is released,
    /// Connect() waits for them only up to its connect token or a fresh disconnect timeout (5 s),
    /// whichever comes first. Then it logs a Warning and opens the new connection anyway, so the
    /// new connection's Open can be raised while the old Close handler is still running.
    /// </remarks>
    public Task<bool> Connect(SpeakSchema options, CancellationTokenSource? cancelToken = null, Dictionary<string, string>? addons = null,
        Dictionary<string, string>? headers = null);

    /// <summary>
    /// Gracefully closes the connection: sends a Close message and waits briefly for the server to
    /// drain remaining audio, emit a final SessionMetadata, and close the socket.
    /// </summary>
    /// <remarks>
    /// Stop() returns after the Close event has been delivered, except when it ends a connection
    /// whose Open handlers are still running: then it returns without waiting for them, and Close
    /// fires as soon as they return. If a new Connect() runs before then, that Close can arrive after
    /// the new connection's Open. Dispose() raises no Close.
    /// If another Stop() or a server close is delivering Close for the same connection, this Stop()
    /// waits until the connection is released, then waits for that Close only up to its own token
    /// or the disconnect timeout (5 s), whichever comes first. If that runs out, it logs a Warning
    /// and returns true while the Close handler may still be running, so Stop() followed by
    /// Connect() can raise the new connection's Open before the old Close handler has finished.
    /// Handlers for the remaining audio and SessionMetadata the server sends after the close message run before Stop() returns.
    /// </remarks>
    public Task<bool> Stop(CancellationTokenSource? cancelToken = null, bool nullByte = false);
    #endregion

    #region Subscribe Event
    /// <summary>
    /// Subscribe to an Open event (raised locally when the connection opens).
    /// </summary>
    /// <remarks>
    /// The handler runs before Connect() returns. If it throws, the exception is logged at Error
    /// level and the connection stays open; Connect() still returns true. The receive loop starts
    /// only after the Open handlers return, so a handler that waits for a message from the server
    /// blocks until its own timeout. A blocking Stop().Wait() inside an Open handler waits out this
    /// client's close grace period (<c>DefaultCloseGracePeriodMs</c>, 3 s).
    /// </remarks>
    /// <returns>True if successful</returns>
    public Task<bool> Subscribe(EventHandler<OpenResponse> eventHandler);

    /// <summary>
    /// Subscribe to a binary Audio event carrying a chunk of synthesized audio.
    /// </summary>
    /// <returns>True if successful</returns>
    public Task<bool> Subscribe(EventHandler<AudioResponse> eventHandler);

    /// <summary>
    /// Subscribe to a Connected event from the Deepgram API.
    /// </summary>
    /// <returns>True if successful</returns>
    public Task<bool> Subscribe(EventHandler<ConnectedResponse> eventHandler);

    /// <summary>
    /// Subscribe to a SpeechStarted event, emitted at the start of each new turn.
    /// </summary>
    /// <returns>True if successful</returns>
    public Task<bool> Subscribe(EventHandler<SpeechStartedResponse> eventHandler);

    /// <summary>
    /// Subscribe to a SpeechMetadata event, carrying per-turn billing and timing after a Flush.
    /// </summary>
    /// <returns>True if successful</returns>
    public Task<bool> Subscribe(EventHandler<SpeechMetadataResponse> eventHandler);

    /// <summary>
    /// Subscribe to a SpeechInterrupted event, sent in response to a client Interrupt.
    /// </summary>
    /// <returns>True if successful</returns>
    public Task<bool> Subscribe(EventHandler<SpeechInterruptedResponse> eventHandler);

    /// <summary>
    /// Subscribe to a Flushed event echoing receipt of a manual Flush.
    /// </summary>
    /// <returns>True if successful</returns>
    public Task<bool> Subscribe(EventHandler<FlushedResponse> eventHandler);

    /// <summary>
    /// Subscribe to a SessionMetadata event, carrying cumulative session totals before close.
    /// </summary>
    /// <returns>True if successful</returns>
    public Task<bool> Subscribe(EventHandler<SessionMetadataResponse> eventHandler);

    /// <summary>
    /// Subscribe to a Warning event. Synthesis continues and the connection is unaffected.
    /// </summary>
    /// <returns>True if successful</returns>
    public Task<bool> Subscribe(EventHandler<WarningResponse> eventHandler);

    /// <summary>
    /// Subscribe to a ConfigureSuccess event, acknowledging a client Configure message.
    /// </summary>
    /// <returns>True if successful</returns>
    public Task<bool> Subscribe(EventHandler<ConfigureSuccessResponse> eventHandler);

    /// <summary>
    /// Subscribe to a ConfigureFailure event, rejecting a client Configure message. Non-fatal —
    /// the connection stays open.
    /// </summary>
    /// <returns>True if successful</returns>
    public Task<bool> Subscribe(EventHandler<ConfigureFailureResponse> eventHandler);

    /// <summary>
    /// Subscribe to a fatal Error event. The server closes the connection after sending it.
    /// </summary>
    /// <returns>True if successful</returns>
    public Task<bool> Subscribe(EventHandler<ErrorResponse> eventHandler);

    /// <summary>
    /// Subscribe to a Close event (raised locally when the connection closes).
    /// </summary>
    /// <remarks>
    /// Close fires once for each connection that raised Open, always after Open, when Stop(), a
    /// server close or a dropped connection ends it. If a Stop() ends the connection while Open
    /// handlers are still running, Close fires as soon as they return; if a new Connect() runs before
    /// then, that Close can arrive after the new connection's Open. Dispose() raises no Close.
    /// Keep Close handlers short. A different Stop() of the same connection waits for Close to be
    /// delivered only up to its own token or the disconnect timeout (5 s), whichever comes first,
    /// then logs a Warning and returns true. So a handler that blocks on such a Stop() waits at
    /// most that long, and a Stop() that races a slow handler can return while it still runs. The
    /// Stop() or server close that raised Close still waits for its handlers. A Stop() called from
    /// inside the handler returns at once, unless a newer connection has opened since; then it
    /// stops that connection.
    /// </remarks>
    /// <returns>True if successful</returns>
    public Task<bool> Subscribe(EventHandler<CloseResponse> eventHandler);

    /// <summary>
    /// Subscribe to an Unhandled event carrying the raw JSON of an unrecognized message type.
    /// </summary>
    /// <returns>True if successful</returns>
    public Task<bool> Subscribe(EventHandler<UnhandledResponse> eventHandler);
    #endregion

    #region Send Functions
    /// <summary>
    /// Sends text to be synthesized into the active turn ({"type":"Speak","text":...}).
    /// </summary>
    /// <remarks>
    /// Sent immediately, not queued: dropped while the client is not connected, including while
    /// Connect() is still in progress.
    /// </remarks>
    public Task SendText(string text);

    /// <summary>
    /// Ends the active turn and generates the remaining audio ({"type":"Flush"}). The server
    /// replies with Flushed, then SpeechMetadata once the turn's audio has been sent.
    /// </summary>
    /// <remarks>
    /// Sent immediately, not queued: dropped while the client is not connected, including while
    /// Connect() is still in progress.
    /// </remarks>
    public Task SendFlush();

    /// <summary>
    /// Cancels the currently active turn (barge-in). The server replies with SpeechInterrupted,
    /// or a Warning if it cannot act on the interrupt.
    /// </summary>
    /// <remarks>
    /// Sent immediately, not queued: dropped while the client is not connected, including while
    /// Connect() is still in progress.
    /// </remarks>
    public Task SendInterrupt(InterruptSchema? interrupt = null);

    /// <summary>
    /// Cancels the currently active turn (barge-in), reporting the given playback offset.
    /// Convenience overload of <see cref="SendInterrupt(InterruptSchema?)"/>.
    /// </summary>
    /// <remarks>
    /// Sent immediately, not queued: dropped while the client is not connected, including while
    /// Connect() is still in progress.
    /// </remarks>
    public Task SendInterrupt(long playbackOffsetMs);

    /// <summary>
    /// Changes the speaking rate mid-session, without reconnecting. The server responds with
    /// ConfigureSuccess or ConfigureFailure.
    /// </summary>
    /// <remarks>
    /// Sent immediately, not queued: dropped while the client is not connected, including while
    /// Connect() is still in progress.
    /// </remarks>
    public Task SendConfigure(ConfigureSchema configure);

    /// <summary>
    /// Sends a Close message ({"type":"Close"}) and waits briefly for the server to drain all
    /// remaining and queued audio, emit a final SessionMetadata, and close the socket.
    /// </summary>
    public Task SendClose(bool nullByte = false, CancellationTokenSource? _cancellationToken = null);
    #endregion

    #region Helpers
    /// <summary>
    /// Retrieves the connection state of the WebSocket.
    /// </summary>
    public WebSocketState State();

    /// <summary>
    /// Indicates whether the WebSocket is connected.
    /// </summary>
    public bool IsConnected();
    #endregion
}
