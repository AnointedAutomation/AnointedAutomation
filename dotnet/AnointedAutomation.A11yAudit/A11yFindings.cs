// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>Every finding of a run, in one list: the page findings in page order, then the site findings.</summary>
    public static class A11yFindings
    {
        /// <summary>Collects every finding of a site result.</summary>
        /// <param name="site">The site result. Not null.</param>
        /// <returns>The page findings in page order, then the site findings.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="site"/> is null.</exception>
        public static IReadOnlyList<A11yFinding> All(A11ySiteResult site)
        {
            if (site == null)
            {
                throw new ArgumentNullException(nameof(site));
            }

            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < site.Pages.Count; i++)
            {
                findings.AddRange(site.Pages[i].Findings);
            }

            findings.AddRange(site.SiteFindings);
            return findings.AsReadOnly();
        }
    }
}
