// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using SpeakV1Metadata = Deepgram.Models.Speak.v1.WebSocket.MetadataResponse;
using SpeakV2Metadata = Deepgram.Models.Speak.v2.WebSocket.MetadataResponse;

namespace Deepgram.Tests.UnitTests.ClientTests;

public class SpeakMetadataResponseTests
{
    // SpeakV1Metadata on /v1/speak: type, request_id, model_name, model_version,
    // model_uuid are required; additional_model_uuids is optional.
    private const string Wire = """
        {
          "type": "Metadata",
          "request_id": "8c1e2b7a-4f0d-4c3a-9b12-6d5e4f3a2b10",
          "model_name": "aura-2-thalia-en",
          "model_version": "2024-11-19.0",
          "model_uuid": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
          "additional_model_uuids": ["b2c3d4e5-f6a7-8901-bcde-f12345678901"]
        }
        """;

    [Test]
    public void Speak_V1_Metadata_Should_Keep_Model_Fields()
    {
        using var document = JsonDocument.Parse(Wire);
        var response = document.Deserialize<SpeakV1Metadata>();

        AssertModelFields(response);
        AssertWireRoundTrip(response!.ToString());
    }

    [Test]
    public void Speak_V2_Metadata_Should_Keep_Model_Fields()
    {
        using var document = JsonDocument.Parse(Wire);
        var response = document.Deserialize<SpeakV2Metadata>();

        AssertModelFields(response);
        AssertWireRoundTrip(response!.ToString());
    }

    private static void AssertModelFields(SpeakV1Metadata? response) => AssertModelFields(
        response?.RequestId,
        response?.ModelName,
        response?.ModelVersion,
        response?.ModelUUID,
        response?.AdditionalModelUuids);

    private static void AssertModelFields(SpeakV2Metadata? response) => AssertModelFields(
        response?.RequestId,
        response?.ModelName,
        response?.ModelVersion,
        response?.ModelUUID,
        response?.AdditionalModelUuids);

    private static void AssertModelFields(
        string? requestId,
        string? modelName,
        string? modelVersion,
        string? modelUuid,
        IEnumerable<string>? additionalModelUuids)
    {
        using (new AssertionScope())
        {
            requestId.Should().Be("8c1e2b7a-4f0d-4c3a-9b12-6d5e4f3a2b10");
            modelName.Should().Be("aura-2-thalia-en");
            modelVersion.Should().Be("2024-11-19.0");
            modelUuid.Should().Be("a1b2c3d4-e5f6-7890-abcd-ef1234567890");
            additionalModelUuids.Should().Equal("b2c3d4e5-f6a7-8901-bcde-f12345678901");
        }
    }

    private static void AssertWireRoundTrip(string json)
    {
        using var roundTrip = JsonDocument.Parse(json);
        var root = roundTrip.RootElement;
        using (new AssertionScope())
        {
            root.GetProperty("model_name").GetString().Should().Be("aura-2-thalia-en");
            root.GetProperty("model_version").GetString().Should().Be("2024-11-19.0");
            root.GetProperty("model_uuid").GetString().Should().Be("a1b2c3d4-e5f6-7890-abcd-ef1234567890");
            root.GetProperty("additional_model_uuids")[0].GetString().Should().Be("b2c3d4e5-f6a7-8901-bcde-f12345678901");
        }
    }
}
