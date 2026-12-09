// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

namespace Deepgram.Utilities;

/// <summary>
/// Shared patterns for inspecting a configured base address.
/// </summary>
internal static class UriPatterns
{
    /// <summary>
    /// Matches an API version path segment such as /v1 or /v2. The segment must be a whole path
    /// segment (followed by / or the very end of the address) and must not be the authority itself, so
    /// lookalikes such as /v2-proxy or the host in https://v2/ are left alone.
    /// </summary>
    internal static readonly Regex ApiVersionSegment =
        new Regex(@"(?<=[^\/:])\/v[0-9]+(?=\/|\z)", RegexOptions.IgnoreCase);
}
