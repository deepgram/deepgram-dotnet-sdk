// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using Deepgram.Models.Authenticate.v1;

namespace Deepgram.Abstractions.v2;

/// <summary>
/// The socket of a connection whose real <see cref="WebSocket"/> comes from a
/// <see cref="DeepgramWebSocketFactory"/>. The client publishes a connection before it connects it,
/// so this stands in for the socket from the start: it reports <see cref="WebSocketState.Connecting"/>
/// until the factory returns, then forwards everything to the socket the factory made. Disposing it
/// first cancels a connect still in progress and disposes the socket the factory returns afterwards,
/// the same way disposing a <see cref="ClientWebSocket"/> stops its pending connect.
/// </summary>
internal sealed class DeferredWebSocket : WebSocket
{
    private readonly object _gate = new();
    private readonly CancellationTokenSource _connectCancellation = new();
    private WebSocket? _inner;
    private bool _disposed;

    /// <summary>Calls the factory and adopts the socket it returns.</summary>
    internal async Task ConnectAsync(
        DeepgramWebSocketFactory factory,
        Uri uri,
        IReadOnlyDictionary<string, string> headers,
        CancellationToken cancellationToken)
    {
        WebSocket created;
        using (var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _connectCancellation.Token))
        {
            try
            {
                created = await factory(uri, headers, linked.Token).ConfigureAwait(false)
                    ?? throw new InvalidOperationException("The WebSocketFactory returned null.");
            }
            catch (OperationCanceledException) when (_connectCancellation.IsCancellationRequested
                && !cancellationToken.IsCancellationRequested)
            {
                // Disposed while connecting: the way a disposed ClientWebSocket reports it.
                throw new ObjectDisposedException(nameof(DeferredWebSocket));
            }
        }

        lock (_gate)
        {
            if (!_disposed)
            {
                _inner = created;
                return;
            }
        }

        // Disposed while the factory was finishing: nobody else will dispose what it made.
        created.Dispose();
        throw new ObjectDisposedException(nameof(DeferredWebSocket));
    }

    private WebSocket Connected =>
        Volatile.Read(ref _inner) ?? throw new InvalidOperationException("The WebSocket is not connected.");

    public override WebSocketCloseStatus? CloseStatus => Volatile.Read(ref _inner)?.CloseStatus;

    public override string? CloseStatusDescription => Volatile.Read(ref _inner)?.CloseStatusDescription;

    public override string? SubProtocol => Volatile.Read(ref _inner)?.SubProtocol;

    public override WebSocketState State
    {
        get
        {
            var inner = Volatile.Read(ref _inner);
            if (inner != null)
            {
                return inner.State;
            }

            lock (_gate)
            {
                return _disposed ? WebSocketState.Aborted : WebSocketState.Connecting;
            }
        }
    }

    public override void Abort()
    {
        try
        {
            _connectCancellation.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // Disposed already: the inner socket was disposed with it, so there is nothing left to abort.
            return;
        }
        catch (AggregateException)
        {
            // a cancellation callback threw; the token is still cancelled
        }

        Volatile.Read(ref _inner)?.Abort();
    }

    public override Task CloseAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken) =>
        Connected.CloseAsync(closeStatus, statusDescription, cancellationToken);

    public override Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken) =>
        Connected.CloseOutputAsync(closeStatus, statusDescription, cancellationToken);

    public override Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken cancellationToken) =>
        Connected.ReceiveAsync(buffer, cancellationToken);

    public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage, CancellationToken cancellationToken) =>
        Connected.SendAsync(buffer, messageType, endOfMessage, cancellationToken);

    public override void Dispose()
    {
        WebSocket? inner;
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            inner = _inner;
        }

        try
        {
            _connectCancellation.Cancel();
        }
        catch (AggregateException)
        {
            // a cancellation callback threw; the token is still cancelled
        }

        inner?.Dispose();
        _connectCancellation.Dispose();
    }
}
