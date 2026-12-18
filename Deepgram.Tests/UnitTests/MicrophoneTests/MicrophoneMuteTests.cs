// Copyright 2026 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Deepgram.Tests.UnitTests.MicrophoneTests;

public class MicrophoneMuteTests
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    [Test]
    public void Mute_And_Unmute_Should_Apply_While_Recording()
    {
        // Input and Output
        byte[] sent = Array.Empty<byte>();
        var microphone = new Deepgram.Microphone.Microphone((data, _) => sent = data);

        // Simulate a started microphone without opening a real audio device
        var streamField = typeof(Deepgram.Microphone.Microphone).GetField("_stream", Private)!;
        var stream = RuntimeHelpers.GetUninitializedObject(streamField.FieldType);
        GC.SuppressFinalize(stream);
        streamField.SetValue(microphone, stream);

        var samples = new byte[] { 1, 2, 3, 4 };
        var input = Marshal.AllocHGlobal(samples.Length);
        try
        {
            Marshal.Copy(samples, 0, input, samples.Length);
            var callback = typeof(Deepgram.Microphone.Microphone).GetMethod("_callback", Private)!;
            void Capture() => callback.Invoke(microphone, new object?[] { input, IntPtr.Zero, 2u, null, null, IntPtr.Zero });

            // Assert
            using (new AssertionScope())
            {
                microphone.Mute();
                Capture();
                sent.Should().Equal(new byte[samples.Length]);

                microphone.Unmute();
                Capture();
                sent.Should().Equal(samples);
            }
        }
        finally
        {
            Marshal.FreeHGlobal(input);
        }
    }
}
