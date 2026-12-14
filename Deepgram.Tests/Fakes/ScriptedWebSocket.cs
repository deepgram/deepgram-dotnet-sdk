// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Threading.Channels;

namespace Deepgram.Tests.Fakes;

/// <summary>
/// An open, in-memory <see cref="WebSocket"/> for tests of <c>DeepgramWsClientOptions.WebSocketFactory</c>.
/// The test queues the frames the "server" sends, and reads the frames the client sent. A close from the
/// client is answered with a close frame, as a server would.
/// </summary>
public sealed class ScriptedWebSocket : WebSocket
{
    private sealed record Frame(WebSocketMessageType Type, byte[] Data);

    private readonly Channel<Frame> _incoming = Channel.CreateUnbounded<Frame>();
    private WebSocketState _state = WebSocketState.Open;
    private WebSocketCloseStatus? _closeStatus;
    private string? _closeDescription;

    /// <summary>The data frames the client sent, in order.</summary>
    public ConcurrentQueue<(WebSocketMessageType Type, byte[] Data)> Sent { get; } = new();

    public bool Disposed { get; private set; }

    public void EnqueueText(string text) =>
        _incoming.Writer.TryWrite(new Frame(WebSocketMessageType.Text, Encoding.UTF8.GetBytes(text)));

    public void EnqueueBinary(byte[] data) =>
        _incoming.Writer.TryWrite(new Frame(WebSocketMessageType.Binary, data));

    public void EnqueueClose() =>
        _incoming.Writer.TryWrite(new Frame(WebSocketMessageType.Close, Array.Empty<byte>()));

    public IEnumerable<string> SentText() =>
        Sent.Where(frame => frame.Type == WebSocketMessageType.Text).Select(frame => Encoding.UTF8.GetString(frame.Data));

    public override WebSocketCloseStatus? CloseStatus => _closeStatus;

    public override string? CloseStatusDescription => _closeDescription;

    public override string? SubProtocol => null;

    public override WebSocketState State => _state;

    public override void Abort() => _state = WebSocketState.Aborted;

    public override Task CloseAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken) =>
        CloseOutputAsync(closeStatus, statusDescription, cancellationToken);

    public override Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken)
    {
        _closeStatus = closeStatus;
        _closeDescription = statusDescription;
        _state = _state == WebSocketState.CloseReceived ? WebSocketState.Closed : WebSocketState.CloseSent;
        EnqueueClose();
        return Task.CompletedTask;
    }

    public override async Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken cancellationToken)
    {
        Frame frame;
        try
        {
            frame = await _incoming.Reader.ReadAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (ChannelClosedException)
        {
            _state = WebSocketState.Closed;
            return new WebSocketReceiveResult(0, WebSocketMessageType.Close, true, WebSocketCloseStatus.NormalClosure, "closed");
        }

        if (frame.Type == WebSocketMessageType.Close)
        {
            _state = _state == WebSocketState.CloseSent ? WebSocketState.Closed : WebSocketState.CloseReceived;
            return new WebSocketReceiveResult(0, WebSocketMessageType.Close, true, WebSocketCloseStatus.NormalClosure, "closed");
        }

        if (frame.Data.Length > buffer.Count)
        {
            throw new InvalidOperationException("The scripted frame is larger than the client's receive buffer.");
        }

        Array.Copy(frame.Data, 0, buffer.Array!, buffer.Offset, frame.Data.Length);
        return new WebSocketReceiveResult(frame.Data.Length, frame.Type, true);
    }

    public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage, CancellationToken cancellationToken)
    {
        Sent.Enqueue((messageType, buffer.ToArray()));
        return Task.CompletedTask;
    }

    public override void Dispose()
    {
        Disposed = true;
        _incoming.Writer.TryComplete();
        if (_state != WebSocketState.Closed)
        {
            _state = WebSocketState.Aborted;
        }
    }
}
