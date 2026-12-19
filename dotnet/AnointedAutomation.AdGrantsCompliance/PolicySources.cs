// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{
    /// <summary>
    /// One official policy page a rule cites: its id, title, URL and the date the page was last checked against the
    /// rule's wording. The date is stored so a report tells the reader how current the rule is; re-verify each page and
    /// move the date before a release.
    /// </summary>
    public sealed class PolicySource
    {
        /// <summary>Creates a policy source.</summary>
        /// <param name="id">Stable kebab-case id, for example <c>account-management</c>. Not null or blank.</param>
        /// <param name="title">The page title. Not null or blank.</param>
        /// <param name="url">The absolute https URL of the page. Not null or blank.</param>
        /// <param name="verifiedOn">The date the page was checked. Not a future day of the default date.</param>
        /// <exception cref="ArgumentException">A string is null or blank, the URL is not https, or the date is default.</exception>
        public PolicySource(string id, string title, string url, DateOnly verifiedOn)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("A policy source needs an id.", nameof(id));
            }
            if (string.IsNullOrWhiteSpace(title))
            {
                throw new ArgumentException("A policy source needs a title.", nameof(title));
            }
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new ArgumentException("A policy source needs a URL.", nameof(url));
            }
            if (!url.StartsWith("https://", StringComparison.Ordinal))
            {
                throw new ArgumentException("A policy source URL is https.", nameof(url));
            }
            if (verifiedOn == default)
            {
                throw new ArgumentException("A policy source needs the date it was verified.", nameof(verifiedOn));
            }

            this.Id = id;
            this.Title = title;
            this.Url = url;
            this.verifiedOn = verifiedOn;
        }

        /// <summary>Stable kebab-case id, for example <c>account-management</c>.</summary>
        public string Id { get; }

        /// <summary>The page title.</summary>
        public string Title { get; }

        /// <summary>The absolute https URL of the page.</summary>
        public string Url { get; }

        /// <summary>The date the page was checked against the rule wording.</summary>
        public DateOnly verifiedOn { get; }

        /// <summary>Renders the source as <c>title - url (verified yyyy-MM-dd)</c>.</summary>
        /// <returns>The readable line.</returns>
        public override string ToString()
        {
            return this.Title + " - " + this.Url + " (verified " + this.verifiedOn.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) + ")";
        }
    }

    /// <summary>
    /// The policy pages this kit cites, each with the date it was last checked. The set is fixed, so two runs always
    /// cite the same pages in the same order.
    /// </summary>
    public static class PolicySources
    {
        private static readonly string AccountManagementUri = new UriBuilder(
            Uri.UriSchemeHttps,
            "support.google.com") { Path = "/nonprofits/answer/117827" }.Uri.AbsoluteUri;

        private static readonly string ComplianceGuideUri = new UriBuilder(
            Uri.UriSchemeHttps,
            "support.google.com") { Path = "/nonprofits/answer/9314402" }.Uri.AbsoluteUri;

        private static readonly string SingleWordKeywordsUri = new UriBuilder(
            Uri.UriSchemeHttps,
            "support.google.com") { Path = "/nonprofits/answer/7587473" }.Uri.AbsoluteUri;

        /// <summary>The date every page in this release was checked.</summary>
        public static readonly DateOnly VerifiedOn = new DateOnly(2026, 12, 9);

        static PolicySources()
        {
            ComplianceGuide = new PolicySource(
                "compliance-guide",
                "Ad Grants policy compliance guide",
                ComplianceGuideUri,
                VerifiedOn);
            AccountManagement = new PolicySource(
                "account-management",
                "Account management policy",
                AccountManagementUri,
                VerifiedOn);
            SingleWordKeywords = new PolicySource(
                "single-word-keywords",
                "Single keyword policy",
                SingleWordKeywordsUri,
                VerifiedOn);
            All = Array.AsReadOnly(new PolicySource[]
            {
                ComplianceGuide,
                AccountManagement,
                SingleWordKeywords,
            });
        }

        /// <summary>The account management policy: 5 percent account CTR, location settings, sitelinks and conversion tracking.</summary>
        public static PolicySource AccountManagement { get; }

        /// <summary>Every policy page this kit cites, in a fixed order.</summary>
        public static IReadOnlyList<PolicySource> All { get; }

        /// <summary>The Ad Grants policy compliance guide: CTR, Quality Score, keywords, ad groups, sitelinks and conversions.</summary>
        public static PolicySource ComplianceGuide { get; }

        /// <summary>The single keyword policy: the documented single-word keyword exceptions.</summary>
        public static PolicySource SingleWordKeywords { get; }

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
    }
}
