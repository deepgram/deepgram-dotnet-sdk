// Copyright 2021-2024 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

namespace Deepgram.Models.Authenticate.v1;

/// <summary>
/// Configuration for the Deepgram client
/// </summary>
public class DeepgramWsClientOptions : IDeepgramClientOptions, IAuthenticationHeaderOptions
{
    /*****************************/
    // Thread Safety
    /*****************************/
    private readonly object _credentialLock = new object();

    /*****************************/
    // General Options
    /*****************************/
    /// <summary>
    /// Deepgram API KEY
    /// </summary>
    public string ApiKey { get; set; }

    /// <summary>
    /// Deepgram Access Token (OAuth 2.0 compliant)
    /// </summary>
    public string AccessToken { get; set; }

    /// <summary>
    /// BaseAddress of the server :defaults to api.deepgram.com
    /// no need to attach the protocol it will be added internally
    /// </summary>
    public string BaseAddress { get; set; } = Defaults.DEFAULT_URI;

    /// <summary>
    /// Api endpoint version
    /// </summary>
    public string APIVersion { get; set; } = Defaults.DEFAULT_API_VERSION;

    /// <summary>
    /// Global headers to always be added to the request
    /// </summary>
    public Dictionary<string, string> Headers { get; set; }

    /// <summary>
    /// Global addons to always be added to the request
    /// </summary>
    public Dictionary<string, string> Addons { get; set; }

    /*****************************/
    // Live
    /*****************************/
    /// <summary>
    /// Enable sending KeepAlives for Streaming
    /// </summary>
    public bool KeepAlive { get; set; } = false;

    /// <summary>
    /// When true, rejected WebSocket upgrades throw a <see cref="Deepgram.Models.Exceptions.v1.DeepgramWebSocketException"/>
    /// with the original <see cref="System.Net.WebSockets.WebSocketException"/> as its inner exception.
    /// Defaults to false to preserve the raw <see cref="System.Net.WebSockets.WebSocketException"/> behavior in 7.x;
    /// the default changes in the next major version.
    /// </summary>
    public bool ThrowDeepgramWebSocketExceptions { get; set; } = false;

    /// <summary>
    /// Optional callback that configures the underlying <see cref="ClientWebSocketOptions"/> before each connect on the
    /// Listen, Speak, Agent, Flux STT, and Flux TTS WebSocket clients, for settings the SDK does not expose, such as
    /// <c>KeepAliveInterval</c> and, on .NET 9 or later, <c>KeepAliveTimeout</c>. The deprecated v1 WebSocket clients
    /// ignore it. Defaults to null, which leaves the socket configuration unchanged.
    /// <para>
    /// Those settings are WebSocket ping/pong keep-alives, separate from <see cref="KeepAlive"/>, the SDK option that
    /// makes the Listen and Agent clients send Deepgram's <c>{"type":"KeepAlive"}</c> message.
    /// </para>
    /// <para>
    /// When a keep-alive timeout aborts the socket, no <c>Close</c> or <c>Error</c> event is raised:
    /// <c>IsConnected()</c> returns false, and <c>Stop()</c> must be called before <c>Connect()</c> on the same client.
    /// <c>Stop()</c> then raises the <c>Close</c> event.
    /// </para>
    /// <para>
    /// The callback runs after the SDK has applied its own headers, so it can override them. It can also override
    /// <c>CollectHttpResponseDetails</c>, which the SDK enables so that
    /// <see cref="Deepgram.Models.Exceptions.v1.DeepgramWebSocketException.HttpStatusCode"/> is populated.
    /// </para>
    /// </summary>
    public Action<ClientWebSocketOptions>? ConfigureClientWebSocket { get; set; }

    /// <summary>
    /// Optional factory that creates and connects the <see cref="WebSocket"/> the Listen, Speak, Agent, Flux STT, and
    /// Flux TTS WebSocket clients use, in place of the SDK's own <see cref="ClientWebSocket"/>. Use it to route the
    /// connection through something other than a plain socket: a test double, a recording or replaying wrapper, a proxy,
    /// or a non-WebSocket transport exposed as a <see cref="WebSocket"/>. The client still builds the messages, parses
    /// the responses and raises the events; only the connection changes.
    /// <para>
    /// The factory receives the URI and the request headers (authentication included) and returns an open socket. When
    /// it is set, <see cref="ConfigureClientWebSocket"/> and the SDK's own header handling do not apply, because the
    /// factory owns the connection. The deprecated v1 WebSocket clients ignore it. Defaults to null, which uses the
    /// SDK's <see cref="ClientWebSocket"/>.
    /// </para>
    /// <para>
    /// A failure the factory throws surfaces from <c>Connect</c> as it does for the default socket. With
    /// <see cref="ThrowDeepgramWebSocketExceptions"/> set, a <see cref="WebSocketException"/> from the factory is wrapped in a
    /// <see cref="Deepgram.Models.Exceptions.v1.DeepgramWebSocketException"/>.
    /// </para>
    /// </summary>
    public DeepgramWebSocketFactory? WebSocketFactory { get; set; }

    /// <summary>
    /// Enable sending KeepAlives for Listen Streaming
    /// </summary>
    public decimal AutoFlushReplyDelta { get; set; } = 0;

    /// <summary>
    /// Based on the options set, do we want to inspect the Listen Messages. If yes, then return true.
    /// </summary>
    public bool InspectListenMessage()
    {
        return AutoFlushReplyDelta > 0;
    }

    /// <summary>
    /// Based on the options set, do we want to inspect the Speak Messages. If yes, then return true.
    /// </summary>
    public bool InspectSpeakMessage()
    {
        return AutoFlushSpeakDelta > 0;
    }

    /// <summary>
    /// How long a Flux STT or Flux TTS Stop() waits after its close message for the server to close
    /// the connection, delivering the frames it sends meanwhile. Null keeps the client's default
    /// (3 s). Zero closes the WebSocket right after the close message, so frames the server would
    /// have sent after it are lost. Other clients ignore it.
    /// </summary>
    public TimeSpan? CloseGracePeriod
    {
        get => _closeGracePeriod;
        set
        {
            if (value < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "CloseGracePeriod cannot be negative.");
            }
            _closeGracePeriod = value;
        }
    }

    private TimeSpan? _closeGracePeriod;

    /*****************************/
    // OnPrem
    /*****************************/
    /// <summary>
    /// Enable when using OnPrem mode
    /// </summary>
    public bool OnPrem { get; set; } = false;

    /*****************************/
    // Speak
    /*****************************/

    /// <summary>
    /// Enable sending Flush for Speak Streaming
    /// </summary>
    public decimal AutoFlushSpeakDelta { get; set; } = 0;

    /*****************************/
    // Constructor
    /*****************************/
    public DeepgramWsClientOptions(string? apiKey = null, string? baseAddress = null, bool? keepAlive = null, bool? onPrem = null, Dictionary<string, string>? addons = null, Dictionary<string, string>? headers = null, string? accessToken = null)
    {
        Log.Verbose("DeepgramWsClientOptions", "ENTER");
        Log.Debug("DeepgramWsClientOptions", apiKey == null ? "API KEY is null" : "API KEY provided");
        Log.Debug("DeepgramWsClientOptions", baseAddress == null ? "BaseAddress is null" : "BaseAddress provided");
        Log.Debug("DeepgramWsClientOptions", accessToken == null ? "ACCESS TOKEN is null" : "ACCESS TOKEN provided");
        Log.Debug("DeepgramWsClientOptions", keepAlive == null ? "KeepAlive is null" : "KeepAlive provided");
        Log.Debug("DeepgramWsClientOptions", onPrem == null ? "OnPrem is null" : "OnPrem provided");
        Log.Debug("DeepgramWsClientOptions", headers == null ? "Headers is null" : "Headers provided");
        Log.Debug("DeepgramWsClientOptions", addons == null ? "Addons is null" : "Addons provided");

        BaseAddress = baseAddress ?? Defaults.DEFAULT_URI;
        KeepAlive = keepAlive ?? false;
        OnPrem = onPrem ?? false;
        Addons = addons ?? new Dictionary<string, string>();
        Headers = headers ?? new Dictionary<string, string>();

        Log.Information("DeepgramWsClientOptions", $"KeepAlive: {KeepAlive}");
        Log.Information("DeepgramWsClientOptions", $"OnPrem: {OnPrem}");
        Log.Information("DeepgramWsClientOptions", $"APIVersion: {APIVersion}");

        // Priority-based credential resolution
        // 1. Explicit accessToken parameter (highest priority)
        // 2. Explicit apiKey parameter
        // 3. DEEPGRAM_ACCESS_TOKEN environment variable
        // 4. DEEPGRAM_API_KEY environment variable (lowest priority)

        // Initialize both credentials to empty strings
        ApiKey = "";
        AccessToken = "";

        if (!string.IsNullOrWhiteSpace(accessToken))
        {
            AccessToken = accessToken;
            // ApiKey remains empty (cleared above)
            Log.Information("DeepgramWsClientOptions", "ACCESS TOKEN set from parameter");
        }
        else if (!string.IsNullOrWhiteSpace(apiKey))
        {
            ApiKey = apiKey;
            // AccessToken remains empty (cleared above)
            Log.Information("DeepgramWsClientOptions", "API KEY set from parameter");
        }
        else
        {
            // Try environment variables with same priority order
            var envAccessToken = Environment.GetEnvironmentVariable(Defaults.DEEPGRAM_ACCESS_TOKEN);
            var envApiKey = Environment.GetEnvironmentVariable(Defaults.DEEPGRAM_API_KEY);

            if (!string.IsNullOrWhiteSpace(envAccessToken))
            {
                AccessToken = envAccessToken;
                // ApiKey remains empty (cleared above)
                Log.Information("DeepgramWsClientOptions", "ACCESS TOKEN set from environment variable");
            }
            else if (!string.IsNullOrWhiteSpace(envApiKey))
            {
                ApiKey = envApiKey;
                // AccessToken remains empty (cleared above)
                Log.Information("DeepgramWsClientOptions", "API KEY set from environment variable");
            }
            else
            {
                Log.Warning("DeepgramWsClientOptions", "No authentication credentials found in parameters or environment variables");
            }
        }

        // Ensure we have some form of authentication for non-OnPrem deployments
        if (!OnPrem && string.IsNullOrWhiteSpace(AccessToken) && string.IsNullOrWhiteSpace(ApiKey))
        {
            var exStr = "Deepgram authentication is required. Please provide either an API Key or Access Token.";
            Log.Error("DeepgramWsClientOptions", exStr);
            throw new ArgumentException(exStr);
        }

        // base url (surrounding whitespace is tolerated, as it was before the scheme checks were anchored;
        // a trailing slash is dropped so the API version is appended as /v1 rather than //v1)
        BaseAddress = BaseAddress.Trim();
        if (!BaseAddress.EndsWith("://", StringComparison.Ordinal))
        {
            // keep the // of a bare scheme so a malformed address still fails loudly
            BaseAddress = BaseAddress.TrimEnd('/');
        }
        Log.Debug("DeepgramWsClientOptions", $"WS BaseAddress: {BaseAddress}");

        Regex regex = new Regex(@"\b(\/v[0-9]+)\b", RegexOptions.IgnoreCase);
        if (!regex.IsMatch(BaseAddress))
        {
            Log.Information("DeepgramWsClientOptions", $"WS BaseAddress does not contain API version: {BaseAddress}");
            BaseAddress = $"{BaseAddress}/{APIVersion}";
            Log.Debug("DeepgramWsClientOptions", $"BaseAddress: {BaseAddress}");
        }

        // Strip leading http:// or https:// scheme prefix so BaseAddress can be normalized to wss://
        regex = new Regex(@"^https?:\/\/", RegexOptions.IgnoreCase);
        if (regex.IsMatch(BaseAddress))
        {
            Log.Information("DeepgramWsClientOptions", $"BaseAddress contains HTTP(s) protocol. Remove: {BaseAddress}");
            BaseAddress = regex.Replace(BaseAddress, "", 1);
            Log.Debug("DeepgramWsClientOptions", $"BaseAddress: {BaseAddress}");
        }

        // Ensure BaseAddress starts with a ws:// or wss:// scheme prefix
        regex = new Regex(@"^wss?:\/\/", RegexOptions.IgnoreCase);
        if (!regex.IsMatch(BaseAddress))
        {
            Log.Information("DeepgramWsClientOptions", $"BaseAddress does not contain protocol: {BaseAddress}");
            BaseAddress = $"wss://{BaseAddress}";
            Log.Debug("DeepgramWsClientOptions", $"BaseAddress: {BaseAddress}");
        }
        BaseAddress = BaseAddress.TrimEnd('/');

        // addons
        if (Addons.ContainsKey(Constants.AutoFlushReplyDelta))
        {
            var addonValue = Addons[Constants.AutoFlushReplyDelta];
            if (decimal.TryParse(addonValue, out var parsedValue))
            {
                Log.Verbose("DeepgramWsClientOptions", $"AutoFlushReplyDelta: {parsedValue}");
                AutoFlushReplyDelta = parsedValue;
            }
        }
        if (Addons.ContainsKey(Constants.AutoFlushSpeakDelta))
        {
            var addonValue = Addons[Constants.AutoFlushSpeakDelta];
            if (decimal.TryParse(addonValue, out var parsedValue))
            {
                Log.Verbose("DeepgramWsClientOptions", $"AutoFlushSpeakDelta: {parsedValue}");
                AutoFlushSpeakDelta = parsedValue;
            }
        }

        Log.Information("DeepgramWsClientOptions", $"BaseAddress: {BaseAddress}");
        Log.Verbose("DeepgramWsClientOptions", "LEAVE");
    }

    /*****************************/
    // Dynamic Authentication Methods
    /*****************************/

    /// <summary>
    /// Sets the API Key for authentication (clears AccessToken)
    /// </summary>
    /// <param name="apiKey">The API Key to use</param>
    /// <exception cref="ArgumentException">Thrown when apiKey is null or empty</exception>
    public void SetApiKey(string apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            var exStr = "API Key cannot be null or empty";
            Log.Error("DeepgramWsClientOptions.SetApiKey", exStr);
            throw new ArgumentException(exStr, nameof(apiKey));
        }

        lock (_credentialLock)
        {
            ApiKey = apiKey;
            AccessToken = ""; // Clear access token when setting API key
            Log.Information("DeepgramWsClientOptions", "API KEY set, ACCESS TOKEN cleared");
        }
    }

    /// <summary>
    /// Sets the Access Token for authentication (clears ApiKey)
    /// </summary>
    /// <param name="accessToken">The Access Token to use</param>
    /// <exception cref="ArgumentException">Thrown when accessToken is null or empty</exception>
    public void SetAccessToken(string accessToken)
    {
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            var exStr = "Access Token cannot be null or empty";
            Log.Error("DeepgramWsClientOptions.SetAccessToken", exStr);
            throw new ArgumentException(exStr, nameof(accessToken));
        }

        lock (_credentialLock)
        {
            AccessToken = accessToken;
            ApiKey = ""; // Clear API key when setting access token
            Log.Information("DeepgramWsClientOptions", "ACCESS TOKEN set, API KEY cleared");
        }
    }

    /// <summary>
    /// Clears all authentication credentials
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when attempting to clear credentials in non-OnPrem deployments</exception>
    public void ClearCredentials()
    {
        // Validate that credential clearing is allowed
        if (!OnPrem)
        {
            var exStr = "Cannot clear authentication credentials in non-OnPrem deployments. Authentication is required for cloud-based Deepgram services.";
            Log.Error("DeepgramWsClientOptions.ClearCredentials", exStr);
            throw new InvalidOperationException(exStr);
        }

        lock (_credentialLock)
        {
            ApiKey = "";
            AccessToken = "";
            Log.Information("DeepgramWsClientOptions", "All authentication credentials cleared (OnPrem deployment)");
        }
    }

    /// <summary>
    /// Gets the current authentication header from one consistent credential snapshot.
    /// </summary>
    internal AuthenticationHeaderValue? GetAuthenticationHeader()
    {
        lock (_credentialLock)
        {
            if (!string.IsNullOrWhiteSpace(AccessToken))
            {
                return new AuthenticationHeaderValue("Bearer", AccessToken);
            }

            if (!string.IsNullOrWhiteSpace(ApiKey))
            {
                return new AuthenticationHeaderValue("token", ApiKey);
            }

            return null;
        }
    }

    AuthenticationHeaderValue? IAuthenticationHeaderOptions.GetAuthenticationHeader() => GetAuthenticationHeader();
}
