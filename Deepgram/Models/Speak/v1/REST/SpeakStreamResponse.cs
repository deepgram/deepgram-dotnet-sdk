// Copyright 2024 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

namespace Deepgram.Models.Speak.v1.REST;

/// <summary>
/// A text-to-speech response whose audio is still arriving. Read <see cref="Stream"/> as the server
/// produces it, and dispose this object to release the connection.
/// </summary>
/// <remarks>
/// Unlike <see cref="SyncResponse"/>, whose stream holds the finished clip, <see cref="Stream"/> is the
/// network stream. It is not seekable and each read can wait for the server.
/// </remarks>
public sealed class SpeakStreamResponse : IDisposable
{
    private readonly IDisposable? _owner;

    /// <summary>
    /// Wraps a response stream. <paramref name="owner"/> is disposed with this object.
    /// </summary>
    public SpeakStreamResponse(Stream stream, IDisposable? owner = null)
    {
        Stream = stream ?? throw new ArgumentNullException(nameof(stream));
        _owner = owner;
    }

    /// <summary>
    /// The audio as it arrives. Not seekable.
    /// </summary>
    public Stream Stream { get; }

    /// <summary>
    /// Content type of the audio, for example <c>audio/mpeg</c>. Null when the server did not send one.
    /// </summary>
    public string? ContentType { get; set; }

    /// <summary>
    /// Request ID for support purposes.
    /// </summary>
    public string? RequestId { get; set; }

    /// <summary>
    /// Model UUID.
    /// </summary>
    public string? ModelUUID { get; set; }

    /// <summary>
    /// Model name.
    /// </summary>
    public string? ModelName { get; set; }

    /// <summary>
    /// Character count the server reported for the request. Null when the server did not send it.
    /// </summary>
    public int? Characters { get; set; }

    /// <summary>
    /// Transfer encoding of the response, for example <c>chunked</c>.
    /// </summary>
    public string? TransferEncoding { get; set; }

    /// <summary>
    /// Date the server sent with the response.
    /// </summary>
    public DateTime? Date { get; set; }

    /// <summary>
    /// Disposes <see cref="Stream"/> and the underlying HTTP response.
    /// </summary>
    public void Dispose()
    {
        Stream.Dispose();
        _owner?.Dispose();
    }
}
