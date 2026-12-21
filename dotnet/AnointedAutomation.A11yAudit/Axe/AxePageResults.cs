// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.A11yAudit.Axe
{
    /// <summary>
    /// The findings one page of an axe-core results file holds: the URL axe ran on, one finding per reported node, and
    /// the rules the import registered for the ids in that file, so a report can explain an imported finding without axe.
    /// </summary>
    public sealed class AxePageResults
    {
        private readonly List<A11yFinding> _findings;
        private readonly List<A11yRule> _importedRules;

        /// <summary>Creates the imported results of one page.</summary>
        /// <param name="url">The absolute URL axe ran on. Not null or blank.</param>
        /// <param name="findings">The imported findings, in file order. Not null.</param>
        /// <param name="importedRules">
        /// The rules the import registered for this page, in file order and one per axe id. Not null.
        /// </param>
        /// <exception cref="ArgumentException">The URL is blank or a list is null.</exception>
        public AxePageResults(string url, IReadOnlyList<A11yFinding> findings, IReadOnlyList<A11yRule> importedRules)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new ArgumentException("An axe result needs the page URL it ran on.", nameof(url));
            }
            if (findings == null)
            {
                throw new ArgumentException("An axe result needs a findings list; use an empty one for none.", nameof(findings));
            }
            if (importedRules == null)
            {
                throw new ArgumentException("An axe result needs a rule list; use an empty one for none.", nameof(importedRules));
            }

            Url = url;
            _findings = new List<A11yFinding>(findings);
            _importedRules = new List<A11yRule>(importedRules);
        }

        /// <summary>The imported findings, in file order: violations first, then incomplete items.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<A11yFinding> Findings { get { return _findings.AsReadOnly(); } }

        /// <summary>The rules the import registered for this page, one per axe id, in file order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IReadOnlyList<A11yRule> ImportedRules { get { return _importedRules.AsReadOnly(); } }

        /// <summary>The absolute URL axe ran on.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Url { get; }
    }
}
