// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Buffers;
using System.Text;
using System.Text.Unicode;

namespace AnointedAutomation.Cryptography
{

    /// <summary>
    /// The rules shared by device identifiers and the UTF-8 identifiers of the envelope.
    /// </summary>
    internal static class IdentityText
    {
        internal const int MaximumDeviceIdLength = 128;

        internal static bool IsValidDeviceId(string deviceId)
        {
            if (deviceId == null || deviceId.Length < 1 || deviceId.Length > MaximumDeviceIdLength)
            {
                return false;
            }

            for (int index = 0; index < deviceId.Length; index++)
            {
                if (deviceId[index] < 0x21 || deviceId[index] > 0x7e)
                {
                    return false;
                }
            }

            return true;
        }

        internal static bool TryEncode(string value, int minimumLength, int maximumLength, Span<byte> destination, out int written)
        {
            written = 0;
            if (value == null)
            {
                return minimumLength == 0;
            }

            // Strict conversion without exceptions: unpaired surrogates report InvalidData, and a value longer than the
            // allowed length reports DestinationTooSmall, so a rejected value never reaches a catch.
            int capacity = Math.Min(maximumLength, destination.Length);
            OperationStatus status = Utf8.FromUtf16(value, destination.Slice(0, capacity), out _, out int bytesWritten, replaceInvalidSequences: false, isFinalBlock: true);
            if (status != OperationStatus.Done || bytesWritten < minimumLength)
            {
                destination.Slice(0, bytesWritten).Clear();
                return false;
            }

            written = bytesWritten;
            return true;
        }

        internal static bool TryEncodeDeviceId(string deviceId, Span<byte> destination, out int written)
        {
            written = 0;
            if (!IsValidDeviceId(deviceId) || deviceId.Length > destination.Length)
            {
                return false;
            }

            for (int index = 0; index < deviceId.Length; index++)
            {
                destination[index] = (byte)deviceId[index];
            }

            written = deviceId.Length;
            return true;
        }
    }
}
