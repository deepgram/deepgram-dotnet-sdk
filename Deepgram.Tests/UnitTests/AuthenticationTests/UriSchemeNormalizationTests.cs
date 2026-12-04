// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using Deepgram.Encapsulations;
using Deepgram.Models.Authenticate.v1;
using Deepgram.Models.Listen.v1.REST;

namespace Deepgram.Tests.UnitTests.AuthenticationTests;

[TestFixture]
public class UriSchemeNormalizationTests
{
    [TestCase("deepgram-http.internal:8080", "https://deepgram-http.internal:8080/v1")]
    [TestCase("https-gateway.internal", "https://https-gateway.internal/v1")]
    [TestCase("api.internal/http", "https://api.internal/http/v1")]
    [TestCase("http://deepgram-http.internal:8080", "http://deepgram-http.internal:8080/v1")]
    [TestCase("https://deepgram-http.internal:8080", "https://deepgram-http.internal:8080/v1")]
    [TestCase("HTTP://deepgram.internal:8080", "HTTP://deepgram.internal:8080/v1")]
    public void HttpClientOptions_NormalizesBaseAddressSchemePrefix(string inputBaseAddress, string expectedBaseAddress)
    {
        var options = new DeepgramHttpClientOptions("test_key", baseAddress: inputBaseAddress);

        options.BaseAddress.Should().Be(expectedBaseAddress);

        using var httpClient = new HttpClient();
        var configured = HttpClientFactory.ConfigureDeepgram(httpClient, options);
        configured.BaseAddress.Should().Be(new Uri(expectedBaseAddress));
    }

    [TestCase("deepgram-http.internal:8080", "wss://deepgram-http.internal:8080/v1")]
    [TestCase("ws-gateway.internal:8080", "wss://ws-gateway.internal:8080/v1")]
    [TestCase("wss-proxy.internal:8080", "wss://wss-proxy.internal:8080/v1")]
    [TestCase("ws://deepgram-http.internal:8080", "ws://deepgram-http.internal:8080/v1")]
    [TestCase("wss://deepgram-http.internal:8080", "wss://deepgram-http.internal:8080/v1")]
    [TestCase("http://ws-gateway.internal:8080", "wss://ws-gateway.internal:8080/v1")]
    [TestCase("https://api.deepgram.com", "wss://api.deepgram.com/v1")]
    [TestCase("HTTP://deepgram-http.internal:8080", "wss://deepgram-http.internal:8080/v1")]
    public void WsClientOptions_NormalizesBaseAddressSchemePrefix(string inputBaseAddress, string expectedBaseAddress)
    {
        var options = new DeepgramWsClientOptions("test_key", baseAddress: inputBaseAddress);

        options.BaseAddress.Should().Be(expectedBaseAddress);
    }

    [TestCase("deepgram-http.internal:8080/v1/listen", "https://deepgram-http.internal:8080/v1/listen?paragraphs=true")]
    [TestCase("deepgram-https.internal/v1/listen", "https://deepgram-https.internal/v1/listen?paragraphs=true")]
    [TestCase("http://deepgram-http.internal:8080/v1/listen", "http://deepgram-http.internal:8080/v1/listen?paragraphs=true")]
    [TestCase("https://deepgram-http.internal:8080/v1/listen", "https://deepgram-http.internal:8080/v1/listen?paragraphs=true")]
    public void QueryParameterUtil_FormatURL_NormalizesSchemePrefix(string inputUriSegment, string expectedUrl)
    {
        var schema = new PreRecordedSchema { Paragraphs = true };

        var result = QueryParameterUtil.FormatURL(inputUriSegment, schema);

        result.Should().Be(expectedUrl);
    }
}
