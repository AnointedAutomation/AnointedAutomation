// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Compliance
{
    internal abstract class ProjectScan
    {
        public Finding FindingAt(string ruleId, FindingSeverity severity, string message, string remediation, string? token)
        {
            return ScanFindings.FindingAt(FirstFileContaining, ruleId, severity, message, remediation, token);
        }

        public abstract ScannedFile? FirstFileContaining(string token);
    }
}
