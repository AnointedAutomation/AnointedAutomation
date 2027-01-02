// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

using static AnointedAutomation.Cryptography.AesGcm256;

namespace AnointedAutomation.Cryptography
{

    /// <summary>
    /// The result of encrypting for a set of devices: the envelope bytes and the devices that were wrapped or skipped.
    /// </summary>
    public sealed class EncryptedEnvelope
    {
        internal EncryptedEnvelope(byte[] bytes, IReadOnlyList<string> wrappedDeviceIds, IReadOnlyList<string> skippedDeviceIds)
        {
            Bytes = bytes;
            WrappedDeviceIds = wrappedDeviceIds;
            SkippedDeviceIds = skippedDeviceIds;
        }

        /// <summary>
        /// Gets the envelope bytes.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public byte[] Bytes { get; }

        /// <summary>
        /// Gets the identifiers of the devices that were skipped.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IReadOnlyList<string> SkippedDeviceIds { get; }

        /// <summary>
        /// Gets the identifiers of the devices whose key was wrapped.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<string> WrappedDeviceIds { get; }
    }
}
