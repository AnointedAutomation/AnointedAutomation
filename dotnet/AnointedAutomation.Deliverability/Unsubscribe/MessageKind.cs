// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Deliverability.Unsubscribe
{
    /// <summary>
    /// What kind of mail the checked message is, which decides how strict the unsubscribe rules are. <see cref="None"/>
    /// is the undetermined value (the enum convention for value 0) and every check rejects it; bulk marketing mail needs
    /// one-click unsubscribe, and transactional mail only has its headers checked when they are present.
    /// </summary>
    public enum MessageKind
    {
        /// <summary>Not determined. A check rejects it.</summary>
        None = 0,

        /// <summary>Bulk marketing or subscribed mail, which Gmail and Yahoo require to offer one-click unsubscribe.</summary>
        Marketing = 1,

        /// <summary>Transactional mail, which does not need one-click unsubscribe; headers that are present are validated.</summary>
        Transactional = 2
    }
}
