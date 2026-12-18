// Copyright 2024 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

namespace Deepgram.Abstractions.v1;

/// <summary>
/// A response body that is still being received, with the metadata read from its headers.
/// </summary>
internal sealed class StreamedFileWithMetadata : IDisposable
{
    private readonly IDisposable _owner;

    /// <summary>
    /// Wraps a body stream. <paramref name="owner"/> is the HTTP response, disposed with this object.
    /// </summary>
    public StreamedFileWithMetadata(Stream content, Dictionary<string, string> metadata, IDisposable owner)
    {
        Content = content;
        Metadata = metadata;
        _owner = owner;
    }

    /// <summary>
    /// The response headers that were asked for, keyed by the name without the <c>dg-</c> or <c>x-dg-</c> prefix.
    /// </summary>
    public Dictionary<string, string> Metadata { get; }

    /// <summary>
    /// The body as it arrives. Not seekable.
    /// </summary>
    public Stream Content { get; }

    /// <summary>
    /// Disposes the body stream and the HTTP response.
    /// </summary>
    public void Dispose()
    {
        Content.Dispose();
        _owner.Dispose();
    }
}
