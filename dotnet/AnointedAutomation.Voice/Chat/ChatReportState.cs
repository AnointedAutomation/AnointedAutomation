// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Voice.Chat
{
    /// <summary>
    /// Where an abuse report sits in the owner's report queue. <see cref="Unknown"/> is the zero value.
    /// </summary>
    public enum ChatReportState : byte
    {
        /// <summary>No state was read.</summary>
        Unknown = 0,
        /// <summary>The report is waiting for an owner decision.</summary>
        Open = 1,
        /// <summary>The owner acted on the report.</summary>
        Resolved = 2,
        /// <summary>The owner decided the report needs no action.</summary>
        Dismissed = 3
    }
}
