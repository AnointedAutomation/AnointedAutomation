// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// The result of opening a channel message: an error value and, only on success, the authenticated content.
    /// </summary>
    public sealed class ChannelOpenResult
    {
        internal ChannelOpenResult(ChannelError error, byte[] content)
        {
            Error = error;
            Content = content;
        }

        /// <summary>Gets the authenticated content, or an empty array on failure.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public byte[] Content { get; }

        /// <summary>Gets the error value; <see cref="ChannelError.None"/> means the message opened.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public ChannelError Error { get; }

        internal static ChannelOpenResult Failure(ChannelError error)
        {
            return new ChannelOpenResult(error, Array.Empty<byte>());
        }
    }
}
