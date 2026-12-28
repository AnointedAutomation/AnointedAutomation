// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Profile;
using AnointedAutomation.GrantKit.Rendering;
using AnointedAutomation.GrantKit.Templates;
using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    internal static class ReportFields
    {
        internal static MappedField Field(MappedReport report, string id)
        {
            for (int i = 0; i < report.Fields.Count; i++)
            {
                if (string.Equals(report.Fields[i].FieldId, id, StringComparison.Ordinal))
                {
                    return report.Fields[i];
                }
            }

            throw new InvalidOperationException("The report has no field '" + id + "'.");
        }
    }
}
