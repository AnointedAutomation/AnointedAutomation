// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// What one audit entry records: one value that was masked, or the summary of one call to the guard.
    /// <see cref="Unknown"/> is the undetermined value (the enum convention for value 0); an entry never carries it.
    /// </summary>
    public enum AuditEntryKind
    {
        /// <summary>Not determined. A constructor rejects it.</summary>
        Unknown = 0,

        /// <summary>One value was masked: its category, detector, span and hash.</summary>
        Detection = 1,

        /// <summary>The end of one call: how many values of each category were masked, and whether the call was blocked.</summary>
        Summary = 2
    }
}
