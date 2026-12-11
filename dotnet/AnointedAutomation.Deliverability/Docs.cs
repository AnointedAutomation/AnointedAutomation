// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Deliverability
{
    /// <summary>
    /// The specification and guideline URLs every finding cites. The npm package uses the same strings, so a finding
    /// from either stack carries the same documentation link.
    /// </summary>
    internal static class Docs
    {
        /// <summary>RFC 7208, Sender Policy Framework (SPF).</summary>
        internal const string Spf = "https://www.rfc-editor.org/rfc/rfc7208";

        /// <summary>RFC 6376, DomainKeys Identified Mail (DKIM) Signatures.</summary>
        internal const string Dkim = "https://www.rfc-editor.org/rfc/rfc6376";

        /// <summary>RFC 7489, Domain-based Message Authentication, Reporting, and Conformance (DMARC).</summary>
        internal const string Dmarc = "https://www.rfc-editor.org/rfc/rfc7489";

        /// <summary>RFC 8058, Signaling One-Click Functionality for List Email Headers.</summary>
        internal const string OneClick = "https://www.rfc-editor.org/rfc/rfc8058";

        /// <summary>RFC 2369, the List-Unsubscribe header.</summary>
        internal const string ListUnsubscribe = "https://www.rfc-editor.org/rfc/rfc2369";

        /// <summary>Google email sender guidelines.</summary>
        internal const string Google = "https://support.google.com/a/answer/81126";

        /// <summary>Yahoo Sender Hub best practices.</summary>
        internal const string Yahoo = "https://senders.yahooinc.com/best-practices";

        /// <summary>The Campaign Registry, the 10DLC registration system the carriers use.</summary>
        internal const string TenDlc = "https://www.campaignregistry.com";
    }
}
