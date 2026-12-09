// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using System.Text.Json.Nodes;

namespace Deepgram.Utilities;

/// <summary>
/// Masks credential-bearing fields before a payload is written to the log.
///
/// The Voice Agent Settings payload is the one connect payload that carries secrets: provider
/// credentials (AWS access keys and STS session tokens), per-provider endpoint headers, and caller
/// conversation content. Settings is logged on connect, and
/// <see cref="Library.Initialize(Logger.LogLevel, string?)"/> writes log.txt by default, so an
/// unredacted payload puts secrets and conversation content on disk.
/// </summary>
internal static class LogRedactionUtil
{
    internal const string RedactedPlaceholder = "***REDACTED***";

    /// <summary>
    /// Property names whose value is a credential wherever they appear. Matching is on the exact
    /// name, case-insensitive, so lookalikes such as max_tokens or token_count stay readable.
    /// </summary>
    private static readonly HashSet<string> SensitiveKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "access_key_id",
        "secret_access_key",
        "session_token",
        "callback",
        "access_token",
        "api_key",
        "apikey",
        "x-api-key",
        "key",
        "token",
        "authorization",
        "password",
        "client_secret",
        "secret",
    };

    /// <summary>
    /// Property names whose nested object holds caller-supplied values that are credentials by
    /// convention. Every string value inside is masked, while the keys are kept so the shape of
    /// the request stays debuggable.
    /// </summary>
    private static readonly HashSet<string> SensitiveContainers = new(StringComparer.OrdinalIgnoreCase)
    {
        "headers",
        "extra",
        "tag",
        "callback",
    };

    /// <summary>
    /// Property names whose entire payload is caller-supplied and should not be logged. Unlike
    /// headers, these have no diagnostic substructure worth retaining.
    /// </summary>
    private static readonly HashSet<string> SensitivePayloads = new(StringComparer.OrdinalIgnoreCase)
    {
        "context",
        "prompt",
        "greeting",
    };

    /// <summary>
    /// String overload of <see cref="RedactUri(Uri)"/> for call sites that hold the URL as text.
    /// A value that does not parse as an absolute URI is returned masked rather than raw.
    /// </summary>
    public static string RedactUri(string? uri)
    {
        if (string.IsNullOrEmpty(uri))
        {
            return "null";
        }

        return Uri.TryCreate(uri, UriKind.Absolute, out var parsed)
            ? RedactUri(parsed)
            : "<unparsable uri, redacted>";
    }

    /// <summary>
    /// Query parameters whose value is free-form caller content. A caller can put anything in
    /// them, including a secret, and nothing in the name signals that — so their values are
    /// masked in logged URLs while every typed Deepgram option stays visible.
    /// </summary>
    private static readonly HashSet<string> FreeFormQueryParameters = new(StringComparer.OrdinalIgnoreCase)
    {
        "extra",
        "tag",
    };

    /// <summary>
    /// Returns <paramref name="uri"/> with the values of free-form and credential-bearing query
    /// parameters masked. Typed options such as model or sample_rate stay readable, so the logged
    /// URL is still useful for confirming what reached the wire.
    /// </summary>
    public static string RedactUri(Uri? uri)
    {
        if (uri is null)
        {
            return "null";
        }

        try
        {
            var builder = new UriBuilder(uri) { UserName = string.Empty, Password = string.Empty };
            uri = builder.Uri;
            if (string.IsNullOrEmpty(uri.Query))
            {
                return uri.ToString();
            }

            var parts = uri.Query.TrimStart('?').Split(new[] { '&' }, StringSplitOptions.RemoveEmptyEntries);
            var rebuilt = parts.Select(part =>
            {
                var separator = part.IndexOf('=');
                if (separator < 0)
                {
                    return part;
                }

                var name = Uri.UnescapeDataString(part.Substring(0, separator));
                return FreeFormQueryParameters.Contains(name) || SensitiveKeys.Contains(name)
                    ? $"{part.Substring(0, separator)}={RedactedPlaceholder}"
                    : part;
            });

            return $"{uri.GetLeftPart(UriPartial.Path)}?{string.Join("&", rebuilt)}";
        }
        catch (Exception)
        {
            // Never risk emitting an unredacted URL because parsing went wrong.
            return "<unparsable uri, redacted>";
        }
    }

    /// <summary>
    /// Serializes <paramref name="payload"/> and returns it with every credential-bearing value
    /// replaced by <see cref="RedactedPlaceholder"/>. Never throws: if the payload cannot be
    /// serialized or walked, a placeholder is returned rather than risking an unredacted dump.
    /// </summary>
    public static string SerializeRedacted(object? payload)
    {
        if (payload is null)
        {
            return "null";
        }

        try
        {
            var node = JsonNode.Parse(JsonSerializer.Serialize(payload, JsonSerializeOptions.DefaultOptions));
            if (node is null)
            {
                return "null";
            }

            Redact(node);
            return node.ToJsonString(JsonSerializeOptions.DefaultOptions);
        }
        catch (Exception)
        {
            // A logging helper must never break the call it is logging, and must never fall back
            // to emitting the raw payload.
            return "<unserializable payload, redacted>";
        }
    }

    private static void Redact(JsonNode node)
    {
        switch (node)
        {
            case JsonObject obj:
                // Materialize first: assigning to an indexer while enumerating invalidates it.
                foreach (var name in obj.Select(property => property.Key).ToList())
                {
                    var value = obj[name];

                    if (SensitivePayloads.Contains(name))
                    {
                        obj[name] = RedactedPlaceholder;
                        continue;
                    }

                    // Whatever shape the value has (string, object, array), the whole node is replaced.
                    if (SensitiveKeys.Contains(name) && value is not null)
                    {
                        obj[name] = RedactedPlaceholder;
                        continue;
                    }

                    if (SensitiveContainers.Contains(name) && value is JsonObject container)
                    {
                        foreach (var headerName in container.Select(header => header.Key).ToList())
                        {
                            container[headerName] = RedactedPlaceholder;
                        }

                        continue;
                    }

                    if (SensitiveContainers.Contains(name) && value is JsonArray list)
                    {
                        for (var i = 0; i < list.Count; i++)
                        {
                            list[i] = RedactedPlaceholder;
                        }

                        continue;
                    }

                    if (SensitiveContainers.Contains(name) && value is JsonValue)
                    {
                        obj[name] = RedactedPlaceholder;
                        continue;
                    }

                    if (value is not null)
                    {
                        Redact(value);
                    }
                }

                break;

            case JsonArray array:
                foreach (var item in array)
                {
                    if (item is not null)
                    {
                        Redact(item);
                    }
                }

                break;
        }
    }
}
