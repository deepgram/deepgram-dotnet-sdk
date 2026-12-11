// Copyright 2021-2024 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

namespace Deepgram.Abstractions.v1;

/// <summary>
/// Helper funcitons for HttpRequests
/// </summary>
internal static class HttpRequestUtil
{
    public const string DEFAULT_CONTENT_TYPE = "application/json";

    static readonly JsonSerializerOptions _jsonSerializerOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    /// <summary>
    /// Create the body payload of a HttpRequestMessage
    /// </summary>
    /// <typeparam name="T">Type of the body to be sent</typeparam>
    /// <param name="body">instance value for the body</param>
    /// <param name="contentType">What type of content is being sent default is : application/json</param>
    /// <returns></returns>
    internal static StringContent CreatePayload<T>(T body)
    {
        var serialized = JsonSerializer.Serialize(body, _jsonSerializerOptions);
        return new(serialized, Encoding.UTF8, DEFAULT_CONTENT_TYPE);
    }


    /// <summary>
    /// Create the stream payload of a HttpRequestMessage
    /// </summary>
    /// <param name="body">of type stream</param>
    /// <returns>HttpContent</returns>
    internal static HttpContent CreateStreamPayload(Stream body)
    {
        if (body.CanSeek)
        {
            body.Seek(0, SeekOrigin.Begin);
        }
        HttpContent httpContent = new StreamContent(body);
        return httpContent;
    }


    /// <summary>
    /// method that deserializes DeepgramResponse and performs null checks on values
    /// </summary>
    /// <typeparam name="TResponse">Class Type of expected response</typeparam>
    /// <param name="httpResponseMessage">Http Response to be deserialized</param>
    /// <returns>instance of TResponse or a Exception</returns>
    internal static Task<TResponse> DeserializeAsync<TResponse>(HttpResponseMessage httpResponseMessage)
        => DeserializeAsync<TResponse>(httpResponseMessage, allowEmptyBody: false);

    /// <summary>
    /// Deserializes a Deepgram response body. By default an empty or whitespace body is a
    /// contract violation and fails fast with a <see cref="JsonException"/> (a truncated 200
    /// must never become a successful null result). Operations documented to return an empty
    /// success body (currently only the Agent management update/delete calls) opt in with
    /// <paramref name="allowEmptyBody"/> = true and receive the type's default value.
    /// </summary>
    /// <typeparam name="TResponse">Class Type of expected response</typeparam>
    /// <param name="httpResponseMessage">Http Response to be deserialized</param>
    /// <param name="allowEmptyBody">True only for endpoints whose success contract permits an empty body</param>
    /// <returns>instance of TResponse or a Exception</returns>
    internal static async Task<TResponse> DeserializeAsync<TResponse>(HttpResponseMessage httpResponseMessage, bool allowEmptyBody)
    {
        var content = await httpResponseMessage.Content.ReadAsStringAsync();
        if (allowEmptyBody && string.IsNullOrWhiteSpace(content))
        {
            return default!;
        }
        var deepgramResponse = JsonSerializer.Deserialize<TResponse>(content);
        return deepgramResponse;
    }

}
