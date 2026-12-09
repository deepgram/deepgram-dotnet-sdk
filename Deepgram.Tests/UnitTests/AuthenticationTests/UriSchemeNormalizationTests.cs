// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using Deepgram.Encapsulations;
using Deepgram.Models.Authenticate.v1;
using Deepgram.Models.Flux.Speak.WebSocket;
using Deepgram.Models.Listen.v1.REST;
using AgentClient = Deepgram.Clients.Agent.v2.WebSocket.Client;
using FluxSpeakWsClient = Deepgram.Clients.Flux.Speak.WebSocket.Client;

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

    [TestCase(" https://onprem.local:8080", "https://onprem.local:8080/v1")]
    [TestCase("  onprem.local:8080  ", "https://onprem.local:8080/v1")]
    [TestCase("api.internal/v2-proxy", "https://api.internal/v2-proxy")]
    [TestCase("https://host/v1-beta", "https://host/v1-beta")]
    [TestCase("https://host/v1.2", "https://host/v1.2")]
    [TestCase("https://host/v1?x=1", "https://host/v1?x=1")]
    [TestCase("https://api.internal/", "https://api.internal/v1")]
    [TestCase("https://api.internal/v1/", "https://api.internal/v1")]
    [TestCase("https://v2.internal", "https://v2.internal/v1")]
    [TestCase("https://api.internal/v2", "https://api.internal/v2")]
    public void HttpClientOptions_Normalizes_Whitespace_TrailingSlash_And_Keeps_Version_Like_Paths(string inputBaseAddress, string expectedBaseAddress)
    {
        var options = new DeepgramHttpClientOptions("test_key", baseAddress: inputBaseAddress);

        options.BaseAddress.Should().Be(expectedBaseAddress);
    }

    [TestCase(" https://onprem.local:8080", "wss://onprem.local:8080/v1")]
    [TestCase(" ws://onprem.local:8080 ", "ws://onprem.local:8080/v1")]
    [TestCase("api.internal/v2-proxy", "wss://api.internal/v2-proxy")]
    [TestCase("https://host/v1-beta", "wss://host/v1-beta")]
    [TestCase("https://host/v1.2", "wss://host/v1.2")]
    [TestCase("wss://api.internal/", "wss://api.internal/v1")]
    [TestCase("wss://api.internal/v1/", "wss://api.internal/v1")]
    [TestCase("wss://v2.internal", "wss://v2.internal/v1")]
    [TestCase("wss://api.internal/v2", "wss://api.internal/v2")]
    public void WsClientOptions_Normalizes_Whitespace_TrailingSlash_And_Keeps_Version_Like_Paths(string inputBaseAddress, string expectedBaseAddress)
    {
        var options = new DeepgramWsClientOptions("test_key", baseAddress: inputBaseAddress);

        options.BaseAddress.Should().Be(expectedBaseAddress);
    }

    [TestCase(" https://deepgram-http.internal:8080/v1/listen", "https://deepgram-http.internal:8080/v1/listen?paragraphs=true")]
    [TestCase("  deepgram.internal/v1/listen ", "https://deepgram.internal/v1/listen?paragraphs=true")]
    public void QueryParameterUtil_FormatURL_Tolerates_Whitespace(string inputUriSegment, string expectedUrl)
    {
        var schema = new PreRecordedSchema { Paragraphs = true };

        var result = QueryParameterUtil.FormatURL(inputUriSegment, schema);

        result.Should().Be(expectedUrl);
    }

    [Test]
    public void AgentClient_GetUri_Keeps_Version_Lookalike_Path()
    {
        var options = new DeepgramWsClientOptions("test_key", "example.com/v2-proxy") { OnPrem = true };

        var uri = AgentClient.GetUri(options);

        uri.ToString().Should().StartWith("wss://example.com/v2-proxy/");
    }

    [Test]
    public void FluxSpeakWebSocketClient_GetUri_Keeps_Version_Lookalike_Path()
    {
        var options = new DeepgramWsClientOptions("test_key", "example.com/v2-proxy") { OnPrem = true };

        var uri = FluxSpeakWsClient.GetUri(options, new SpeakSchema { Model = "aura-2-thalia-en" });

        uri.ToString().Should().StartWith("wss://example.com/v2-proxy/v2/speak?");
    }

    [Test]
    public void AgentClient_GetUri_Tolerates_Whitespace_Set_After_Construction()
    {
        var options = new DeepgramWsClientOptions("test_key", "example.com") { OnPrem = true };
        options.BaseAddress = " wss://example.com/v1\n";

        var uri = AgentClient.GetUri(options);

        // The Agent endpoint path itself starts with /v1; the configured /v1 must be stripped, not doubled.
        uri.ToString().Should().StartWith("wss://example.com/v1/");
        uri.ToString().Should().NotContain("/v1/v1").And.NotContain("%0A").And.NotContain("%20");
    }

    [Test]
    public void FluxSpeakWebSocketClient_GetUri_Tolerates_Whitespace_Set_After_Construction()
    {
        var options = new DeepgramWsClientOptions("test_key", "example.com") { OnPrem = true };
        options.BaseAddress = " wss://example.com/v1\n";

        var uri = FluxSpeakWsClient.GetUri(options, new SpeakSchema { Model = "aura-2-thalia-en" });

        uri.ToString().Should().StartWith("wss://example.com/v2/speak?");
    }
}
