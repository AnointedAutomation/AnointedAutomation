// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.Deliverability.Checks
{
    /// <summary>
    /// Every finding code the checks can report, with the severity it is reported at. The catalogue is shared with the
    /// npm package through <c>fixtures/deliverability/codes.json</c>, and the cross-stack test fails when the two differ.
    /// </summary>
    public static class FindingCodes
    {
        /// <summary>Every code and its severity.</summary>
        public static IReadOnlyDictionary<string, DeliverabilitySeverity> All { get; } =
            new Dictionary<string, DeliverabilitySeverity>(System.StringComparer.Ordinal)
            {
                { "campaign.brand.missing", DeliverabilitySeverity.Error },
                { "campaign.brand.sample", DeliverabilitySeverity.Warning },
                { "campaign.data-sharing.missing", DeliverabilitySeverity.Warning },
                { "campaign.description.missing", DeliverabilitySeverity.Error },
                { "campaign.description.too-short", DeliverabilitySeverity.Error },
                { "campaign.description.vague", DeliverabilitySeverity.Warning },
                { "campaign.frequency.excessive", DeliverabilitySeverity.Warning },
                { "campaign.frequency.missing", DeliverabilitySeverity.Warning },
                { "campaign.opt-in.missing", DeliverabilitySeverity.Error },
                { "campaign.opt-in.too-short", DeliverabilitySeverity.Warning },
                { "campaign.opt-in.verbal", DeliverabilitySeverity.Error },
                { "campaign.privacy.insecure", DeliverabilitySeverity.Error },
                { "campaign.privacy.missing", DeliverabilitySeverity.Error },
                { "campaign.sample.help", DeliverabilitySeverity.Warning },
                { "campaign.sample.opt-out", DeliverabilitySeverity.Error },
                { "campaign.samples.missing", DeliverabilitySeverity.Error },
                { "campaign.shortener.public", DeliverabilitySeverity.Warning },
                { "campaign.use-case.invalid", DeliverabilitySeverity.Error },
                { "campaign.use-case.mismatch", DeliverabilitySeverity.Warning },
                { "campaign.valid", DeliverabilitySeverity.Info },
                { "dkim.key.malformed", DeliverabilitySeverity.Error },
                { "dkim.key.missing", DeliverabilitySeverity.Error },
                { "dkim.key.revoked", DeliverabilitySeverity.Error },
                { "dkim.key.short", DeliverabilitySeverity.Warning },
                { "dkim.key.testing", DeliverabilitySeverity.Warning },
                { "dkim.key.too-short", DeliverabilitySeverity.Error },
                { "dkim.key.type", DeliverabilitySeverity.Warning },
                { "dkim.record.missing", DeliverabilitySeverity.Error },
                { "dkim.valid", DeliverabilitySeverity.Info },
                { "dkim.version.invalid", DeliverabilitySeverity.Error },
                { "dmarc.alignment.invalid", DeliverabilitySeverity.Error },
                { "dmarc.pct.invalid", DeliverabilitySeverity.Error },
                { "dmarc.pct.partial", DeliverabilitySeverity.Warning },
                { "dmarc.policy.invalid", DeliverabilitySeverity.Error },
                { "dmarc.policy.missing", DeliverabilitySeverity.Error },
                { "dmarc.policy.none", DeliverabilitySeverity.Warning },
                { "dmarc.record.missing", DeliverabilitySeverity.Error },
                { "dmarc.record.multiple", DeliverabilitySeverity.Error },
                { "dmarc.rua.invalid", DeliverabilitySeverity.Error },
                { "dmarc.rua.missing", DeliverabilitySeverity.Warning },
                { "dmarc.subdomain.policy.invalid", DeliverabilitySeverity.Error },
                { "dmarc.valid", DeliverabilitySeverity.Info },
                { "dmarc.version.invalid", DeliverabilitySeverity.Error },
                { "readiness.dkim.failed", DeliverabilitySeverity.Error },
                { "readiness.dmarc.failed", DeliverabilitySeverity.Error },
                { "readiness.profile.skipped", DeliverabilitySeverity.Info },
                { "readiness.reverse-dns.missing", DeliverabilitySeverity.Warning },
                { "readiness.score", DeliverabilitySeverity.Info },
                { "readiness.spam-rate.elevated", DeliverabilitySeverity.Warning },
                { "readiness.spam-rate.high", DeliverabilitySeverity.Error },
                { "readiness.spf.failed", DeliverabilitySeverity.Error },
                { "readiness.tls.missing", DeliverabilitySeverity.Warning },
                { "readiness.unsubscribe.failed", DeliverabilitySeverity.Error },
                { "spf.all.missing", DeliverabilitySeverity.Warning },
                { "spf.include.missing", DeliverabilitySeverity.Error },
                { "spf.include.multiple", DeliverabilitySeverity.Error },
                { "spf.lookup.limit", DeliverabilitySeverity.Error },
                { "spf.mechanism.invalid", DeliverabilitySeverity.Error },
                { "spf.record.missing", DeliverabilitySeverity.Error },
                { "spf.record.multiple", DeliverabilitySeverity.Error },
                { "spf.redirect.missing", DeliverabilitySeverity.Error },
                { "spf.valid", DeliverabilitySeverity.Info },
                { "spf.version.invalid", DeliverabilitySeverity.Error },
                { "spf.void.lookup.limit", DeliverabilitySeverity.Warning },
                { "unsub.dkim.missing", DeliverabilitySeverity.Error },
                { "unsub.header.missing", DeliverabilitySeverity.Error },
                { "unsub.https.missing", DeliverabilitySeverity.Error },
                { "unsub.one-click.invalid", DeliverabilitySeverity.Error },
                { "unsub.one-click.missing", DeliverabilitySeverity.Error },
                { "unsub.valid", DeliverabilitySeverity.Info },
            };
    }
}
