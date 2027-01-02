// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Diagnostics;
using System.Text;
using AnointedAutomation.A11yAudit.Html;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Runs the HTML parser tests alone so the timing test is not skewed by parallel work.
    /// </summary>
    [CollectionDefinition("HtmlParser", DisableParallelization = true)]
    public sealed class HtmlParserCollection
    {
    }
}
