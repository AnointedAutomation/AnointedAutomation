// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.DonationReceipts.Templates
{
    /// <summary>
    /// The two parts of a receipt or statement a caller may reword: the header above the legal body and the footer
    /// below it. Each part is an HTML fragment that may carry the tokens <c>{organizationName}</c>,
    /// <c>{organizationEin}</c>, <c>{signerName}</c>, <c>{signerTitle}</c> and <c>{issuedOn}</c>; every token value is
    /// HTML-encoded before it is substituted, and an unknown token is an argument error. The body and the
    /// goods-or-services statement are not overridable, because they carry the wording the IRS requires.
    /// </summary>
    public sealed class TemplateSections
    {
        /// <summary>
        /// The header and footer this package ships: the organization name and nothing else, so a caller that wants
        /// different wording passes its own sections instead of accepting a hidden default.
        /// </summary>
        private static readonly TemplateSections DefaultSections = new TemplateSections(
            "<h1>{organizationName}</h1>\n",
            "<p>EIN {organizationEin}</p>\n");

        /// <summary>Creates the overrideable sections of a document.</summary>
        /// <param name="header">The HTML fragment above the body, with tokens allowed. Not null.</param>
        /// <param name="footer">The HTML fragment below the body, with tokens allowed. Not null.</param>
        /// <exception cref="ArgumentNullException">A section is null.</exception>
        public TemplateSections(string header, string footer)
        {
            if (header == null)
            {
                throw new ArgumentNullException(nameof(header));
            }
            if (footer == null)
            {
                throw new ArgumentNullException(nameof(footer));
            }

            Header = header;
            Footer = footer;
        }

        /// <summary>
        /// The shipped header and footer. A caller passes this one explicitly, so no document is laid out by a default
        /// the caller never chose.
        /// </summary>
        public static TemplateSections Default { get { return DefaultSections; } }

        /// <summary>The HTML fragment below the body, with tokens allowed.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Footer { get; }

        /// <summary>The HTML fragment above the body, with tokens allowed.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Header { get; }
    }
}
