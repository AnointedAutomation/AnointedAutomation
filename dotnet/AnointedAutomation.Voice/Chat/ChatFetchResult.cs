// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>The answer to <see cref="ChatClient.FetchBundleAsync"/>.</summary>
    public sealed class ChatFetchResult
    {
        /// <summary>Creates the result.</summary>
        /// <param name="status">The relay's status.</param>
        /// <param name="devices">The claimed device bundles, empty unless the status is Ok.</param>
        public ChatFetchResult(ChatStatus status, IReadOnlyList<ChatDeviceBundle> devices)
        {
            Status = status;
            Devices = devices;
        }

        /// <summary>The claimed device bundles, empty unless <see cref="Status"/> is <see cref="ChatStatus.Ok"/>.</summary>
        public IReadOnlyList<ChatDeviceBundle> Devices { get; }

        /// <summary>The relay's status: Ok, UnknownRecipient or Malformed.</summary>
        public ChatStatus Status { get; }
    }
}
