// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Xunit;

using static AnointedAutomation.Compliance.Tests.ComplianceFixtures;

namespace AnointedAutomation.Compliance.Tests
{
    internal static class AuditAssertions
    {
        internal static ComplianceRun RoundTrip(ComplianceRun run)
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (ControlResult control in run.Controls)
            {
                Assert.True(ids.Add(control.ControlId), "Control " + control.ControlId + " appears twice.");
            }

            ComplianceRun roundTripped = ComplianceJson.Deserialize(ComplianceJson.Serialize(run));
            Assert.Equal(run.Controls.Count, roundTripped.Controls.Count);
            return roundTripped;
        }

    }
}
