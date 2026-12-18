// Copyright 2024 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using Deepgram.Models.Speak.v1.REST;

namespace Deepgram.Clients.Interfaces.v1;

/// <summary>
/// A Speak (Aura text-to-speech) REST client that can hand back audio as it arrives.
/// </summary>
/// <remarks>
/// This is a separate interface, rather than a member of <see cref="ISpeakRESTClient"/>, so that adding it
/// does not break a class that implements <see cref="ISpeakRESTClient"/> itself. Create one with
/// <see cref="ClientFactory.CreateSpeakRESTAudioStreamClient"/>.
/// </remarks>
public interface ISpeakRESTAudioStreamClient : ISpeakRESTClient
{
    /// <summary>
    /// Speaks the text and returns the audio as it arrives, instead of after the whole clip is made.
    /// <see cref="ISpeakRESTClient.ToStream"/> returns once the clip is complete.
    /// </summary>
    /// <param name="source">The text to speak <see cref="TextSource"/></param>
    /// <param name="speakSchema">Options for the speech <see cref="SpeakSchema"/></param>
    /// <param name="cancellationToken">
    /// Bounds the wait for the response to start (30 seconds when null). It does not bound how long the audio
    /// takes to arrive: pass a token to the read calls on <see cref="SpeakStreamResponse.Stream"/> for that.
    /// </param>
    /// <returns>
    /// A <see cref="SpeakStreamResponse"/> to read audio from. Dispose it to release the connection.
    /// </returns>
    public Task<SpeakStreamResponse> ToAudioStream(TextSource source, SpeakSchema? speakSchema, CancellationTokenSource? cancellationToken = default,
        Dictionary<string, string>? addons = null, Dictionary<string, string>? headers = null);
}
