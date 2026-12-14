// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AnointedAutomation.Deliverability
{
    /// <summary>
    /// Every finding code the checkers can report, in ordinal order. The parity fixture suite (#846) compares this
    /// table with the codes its fixtures expect, so a code that ships without a fixture fails the test run. The table is
    /// internal: it describes the checks, it does not add to the public API. The npm package keeps the same list.
    /// </summary>
    internal static class FindingCodes
    {
        /// <summary>Every code the checkers define, sorted ordinal and without duplicates.</summary>
        internal static readonly IReadOnlyList<string> All = new ReadOnlyCollection<string>(new string[]
        {
            "campaign.age-gated",
            "campaign.charity-needs-ein",
            "campaign.description-vague",
            "campaign.frequency-missing",
            "campaign.help-missing",
            "campaign.links-not-in-samples",
            "campaign.links-undeclared",
            "campaign.opt-in-unproven",
            "campaign.opt-out-keywords",
            "campaign.privacy-missing",
            "campaign.privacy-no-sms-statement",
            "campaign.privacy-text-not-supplied",
            "campaign.prohibited-content",
            "campaign.public-shortener",
            "campaign.sample-missing-brand",
            "campaign.sample-missing-opt-out",
            "campaign.sample-use-case-mismatch",
            "campaign.samples-too-few",
            "campaign.samples-too-many",
            "campaign.terms-missing",
            "campaign.url-not-https",
            "campaign.use-case-missing",
            "dkim.cname-chain-too-long",
            "dkim.dns-error",
            "dkim.key-revoked",
            "dkim.key-short",
            "dkim.key-too-short",
            "dkim.key-type",
            "dkim.none-found",
            "dkim.selector-missing",
            "dkim.sha1-only",
            "dkim.syntax",
            "dkim.test-mode",
            "dmarc.alignment-invalid",
            "dmarc.dns-error",
            "dmarc.missing",
            "dmarc.multiple-records",
            "dmarc.no-rua",
            "dmarc.pct-partial",
            "dmarc.policy-invalid",
            "dmarc.policy-none",
            "dmarc.report-uri-scheme",
            "dmarc.report-uri-unauthorized",
            "dmarc.subdomain-weaker",
            "dmarc.syntax",
            "spf.all-neutral",
            "spf.all-pass",
            "spf.all-softfail",
            "spf.dns-error",
            "spf.include-loop",
            "spf.include-missing",
            "spf.lookup-traversal-capped",
            "spf.macros-not-evaluated",
            "spf.missing",
            "spf.multiple-records",
            "spf.no-all",
            "spf.ptr-used",
            "spf.ranges-truncated",
            "spf.record-large",
            "spf.redirect-ignored",
            "spf.syntax",
            "spf.too-many-lookups",
            "spf.too-many-mx-hosts",
            "spf.too-many-void-lookups",
            "unsub.duplicate-header",
            "unsub.http-uri",
            "unsub.missing",
            "unsub.multiple-https",
            "unsub.no-dkim-signature",
            "unsub.no-https",
            "unsub.no-post-header",
            "unsub.not-signed",
            "unsub.post-value",
            "unsub.signature-not-verified",
            "unsub.syntax"
        });
    }
}
