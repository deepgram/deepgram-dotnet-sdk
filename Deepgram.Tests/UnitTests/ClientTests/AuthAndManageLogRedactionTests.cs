// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using System.Collections.Concurrent;
using Deepgram.Abstractions.v1;
using Deepgram.Clients.Auth.v1;
using Deepgram.Logger;
using Deepgram.Models.Auth.v1;
using Deepgram.Models.Authenticate.v1;
using Deepgram.Models.Manage.v1;
using Deepgram.Utilities;
using Microsoft.Extensions.Logging;
using MelLogLevel = Microsoft.Extensions.Logging.LogLevel;

namespace Deepgram.Tests.UnitTests.ClientTests;

[NonParallelizable] // Log is a process-wide facade; recording must not interleave with other fixtures.
public class AuthAndManageLogRedactionTests
{
    private const string AccessTokenSentinel = "SENTINEL_ACCESS_TOKEN_do_not_log_4a9f";
    private const string SecretKeySentinel = "SENTINEL_SECRET_KEY_do_not_log_8c2e";

    private RecordingLoggerProvider _provider = null!;
    private DeepgramHttpClientOptions _options = null!;
    private string _apiKey = null!;

    [SetUp]
    public void SetUp()
    {
        _provider = new RecordingLoggerProvider();
        Log.ResetAndConfigureForTests(LoggerFactory.Create(builder =>
        {
            builder.SetMinimumLevel(MelLogLevel.Trace);
            builder.AddProvider(_provider);
        }));

        _apiKey = "test-api-key";
        _options = new DeepgramHttpClientOptions(_apiKey) { OnPrem = true };
    }

    [TearDown]
    public void TearDown()
    {
        Log.Reset();
        _provider.Dispose();
    }

    private string Captured() => string.Join("\n", _provider.Entries.Select(e => e.Message));

    [Test]
    public async Task GrantToken_Should_Redact_AccessToken_In_Debug_Logs()
    {
        var url = AbstractRestClient.GetUri(_options, $"auth/{UriSegments.GRANTTOKEN}");
        var expectedResponse = new GrantTokenResponse
        {
            AccessToken = AccessTokenSentinel,
            ExpiresIn = 30,
        };

        var authClient = Substitute.For<AuthClient>(_apiKey, _options, null);
        authClient.When(x => x.PostAsync<object, GrantTokenResponse>(Arg.Any<string>(), Arg.Any<object>())).DoNotCallBase();
        authClient.PostAsync<object, GrantTokenResponse>(url, Arg.Any<object>()).Returns(expectedResponse);

        var result = await authClient.GrantToken();

        var logged = Captured();
        using (new AssertionScope())
        {
            result.AccessToken.Should().Be(AccessTokenSentinel);
            logged.Should().NotContain(AccessTokenSentinel);
            logged.Should().Contain(LogRedactionUtil.RedactedPlaceholder);
            logged.Should().Contain("30", "non-secret expires_in must still be logged");
        }
    }

    [Test]
    public async Task GrantToken_With_Schema_Should_Redact_AccessToken_In_Debug_Logs()
    {
        var url = AbstractRestClient.GetUri(_options, $"auth/{UriSegments.GRANTTOKEN}");
        var expectedResponse = new GrantTokenResponse
        {
            AccessToken = AccessTokenSentinel,
            ExpiresIn = 600,
        };
        var schema = new GrantTokenSchema { TtlSeconds = 600 };

        var authClient = Substitute.For<AuthClient>(_apiKey, _options, null);
        authClient.When(x => x.PostAsync<GrantTokenSchema, GrantTokenResponse>(Arg.Any<string>(), Arg.Any<GrantTokenSchema>())).DoNotCallBase();
        authClient.PostAsync<GrantTokenSchema, GrantTokenResponse>(url, Arg.Any<GrantTokenSchema>()).Returns(expectedResponse);

        var result = await authClient.GrantToken(schema);

        var logged = Captured();
        using (new AssertionScope())
        {
            result.AccessToken.Should().Be(AccessTokenSentinel);
            logged.Should().NotContain(AccessTokenSentinel);
            logged.Should().Contain(LogRedactionUtil.RedactedPlaceholder);
            logged.Should().Contain("600", "non-secret expires_in must still be logged");
        }
    }

    [Test]
    public async Task CreateKey_Should_Redact_SecretKey_In_Debug_Logs()
    {
        var projectId = "proj-123";
        var url = AbstractRestClient.GetUri(_options, $"{Deepgram.Clients.Manage.v1.UriSegments.PROJECTS}/{projectId}/keys");
        var expectedResponse = new KeyResponse
        {
            ApiKeyId = "key-id-456",
            SecretKey = SecretKeySentinel,
            Comment = "ci-token",
        };
        var keySchema = new KeySchema { Comment = "ci-token" };

        var manageClient = Substitute.For<ManageClient>(_apiKey, _options, null);
        manageClient.When(x => x.PostAsync<KeySchema, KeyResponse>(Arg.Any<string>(), Arg.Any<KeySchema>())).DoNotCallBase();
        manageClient.PostAsync<KeySchema, KeyResponse>(url, Arg.Any<KeySchema>()).Returns(expectedResponse);

        var result = await manageClient.CreateKey(projectId, keySchema);

        var logged = Captured();
        using (new AssertionScope())
        {
            result.SecretKey.Should().Be(SecretKeySentinel);
            logged.Should().NotContain(SecretKeySentinel);
            logged.Should().Contain(LogRedactionUtil.RedactedPlaceholder);
            logged.Should().Contain("key-id-456", "non-secret api_key_id must still be logged");
            logged.Should().Contain("ci-token", "non-secret comment must still be logged");
        }
    }

    private sealed class RecordingLoggerProvider : ILoggerProvider
    {
        public ConcurrentQueue<(MelLogLevel Level, string Message)> Entries { get; } = new();

        public ILogger CreateLogger(string categoryName) => new RecordingLogger(Entries);

        public void Dispose() { }

        private sealed class RecordingLogger(ConcurrentQueue<(MelLogLevel Level, string Message)> entries) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(MelLogLevel logLevel) => true;

            public void Log<TState>(MelLogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                entries.Enqueue((logLevel, formatter(state, exception)));
            }
        }
    }
}
