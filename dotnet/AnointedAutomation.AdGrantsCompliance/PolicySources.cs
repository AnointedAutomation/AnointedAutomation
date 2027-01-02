// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{

    /// <summary>
    /// The policy pages this kit cites, each with the date it was last checked. The set is fixed, so two runs always
    /// cite the same pages in the same order.
    /// </summary>
    public static class PolicySources
    {
        /// <summary>The date every page in this release was checked.</summary>
        public static readonly DateOnly VerifiedOn = new DateOnly(2026, 12, 9);

        /// <summary>The account management policy: 5 percent account CTR, location settings, sitelinks and conversion tracking.</summary>
        public static PolicySource AccountManagement { get; } = new PolicySource(
            "account-management",
            "Account management policy",
            Article("117827"),
            VerifiedOn);

        /// <summary>Every policy page this kit cites, in a fixed order.</summary>
        public static IReadOnlyList<PolicySource> All => Catalog.Ordered;

        /// <summary>The Ad Grants policy compliance guide: CTR, Quality Score, keywords, ad groups, sitelinks and conversions.</summary>
        public static PolicySource ComplianceGuide { get; } = new PolicySource(
            "compliance-guide",
            "Ad Grants policy compliance guide",
            Article("9314402"),
            VerifiedOn);

        /// <summary>The single keyword policy: the documented single-word keyword exceptions.</summary>
        public static PolicySource SingleWordKeywords { get; } = new PolicySource(
            "single-word-keywords",
            "Single keyword policy",
            Article("7587473"),
            VerifiedOn);

        /// <summary>Finds a policy page by id.</summary>
        /// <param name="id">The stable kebab-case id. Not null or blank.</param>
        /// <returns>The source.</returns>
        /// <exception cref="ArgumentException">The id is null or blank.</exception>
        /// <exception cref="KeyNotFoundException">No page has that id.</exception>
        public static PolicySource Find(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("A policy source lookup needs an id.", nameof(id));
            }

            for (int i = 0; i < All.Count; i++)
            {
                if (string.Equals(All[i].Id, id, StringComparison.Ordinal))
                {
                    return All[i];
                }
            }

            throw new KeyNotFoundException("No policy source has the id '" + id + "'.");
        }

        private static string Article(string id)
        {
            return new UriBuilder(Uri.UriSchemeHttps, "support.google.com", -1, "nonprofits/answer/" + id).Uri.AbsoluteUri;
        }

        private static class Catalog
        {
            internal static readonly IReadOnlyList<PolicySource> Ordered = Array.AsReadOnly(new PolicySource[]
            {
                ComplianceGuide,
                AccountManagement,
                SingleWordKeywords,
            });
        }
    }
}
