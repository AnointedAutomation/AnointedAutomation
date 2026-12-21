// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.Optimization.Logging;
using AnointedAutomation.SEO;
using AnointedAutomation.SEO.WellKnown;
using Xunit;

namespace AnointedAutomation.SEO.Tests
{
    /// <summary>
    /// Unit tests for the <c>/.well-known</c> discovery builders and validators: security.txt (RFC 9116),
    /// change-password (W3C, provisional) and api-catalog (RFC 9727). The golden files are the same bytes the npm kit
    /// holds, so the two languages cannot drift.
    /// </summary>
    public class WellKnownTests
    {
        private static readonly DateTimeOffset FixedNow = new DateTimeOffset(2026, 12, 12, 0, 0, 0, TimeSpan.Zero);

        /// <summary>
        /// Proves that a document with an empty linkset is reported, because it names no API.
        /// </summary>
        [Fact]
        public void ApiCatalogValidate_EmptyLinkset_ReportsError()
        {
            SeoReport report = ApiCatalog.Validate("{\"linkset\":[]}");

            Assert.Contains(
                report.Findings,
                finding => string.Equals(finding.Code, "wellknown.api-catalog.empty", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves that the invalid-JSON catch writes a warning with the parser failure, so no failure is lost.
        /// </summary>
        [Fact]
        public void ApiCatalogValidate_InvalidJson_LogsWarning()
        {
            bool logged = false;
            LogMessage.LogAddedEventHandler handler = (sender, args) =>
            {
                if (args.Log.messageType == MessageType.Warning
                    && args.Log.Message != null
                    && args.Log.Message.Contains("api-catalog document is not valid JSON", StringComparison.Ordinal))
                {
                    logged = true;
                }
            };
            LogMessage.LogAdded += handler;
            try
            {
                ApiCatalog.Validate("{\"linkset\":");
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }

            Assert.True(logged);
        }

        /// <summary>
        /// Proves that text that is not JSON is reported with the invalid-json code instead of throwing, because
        /// Validate reads someone else's file.
        /// </summary>
        [Fact]
        public void ApiCatalogValidate_InvalidJson_ReportsError()
        {
            SeoReport report = ApiCatalog.Validate("{\"linkset\":");

            Assert.Contains(
                report.Findings,
                finding => string.Equals(finding.Code, "wellknown.api-catalog.invalid-json", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves that a catalog the builder wrote passes its own validator, so the writer and the reader agree on the
        /// RFC 9727 shape.
        /// </summary>
        [Fact]
        public void ApiCatalogValidate_RoundTrip_Passes()
        {
            ApiCatalog catalog = ParityApiCatalog().Build();

            SeoReport report = ApiCatalog.Validate(catalog.ToJson());

            Assert.True(report.Passed);
            Assert.Empty(report.Findings);
        }

        /// <summary>
        /// Proves that an empty catalog is refused when it is built, because RFC 9727 section 4 wants hyperlinks to the
        /// API endpoints and an empty linkset tells a client nothing.
        /// </summary>
        [Fact]
        public void ApiCatalog_Empty_BuildThrows()
        {
            ApiCatalogBuilder builder = new ApiCatalogBuilder();

            Assert.Throws<InvalidOperationException>(() => builder.Build());
        }

        /// <summary>
        /// Proves that a plain http link is refused at the call, for the anchor and for every optional member, because
        /// RFC 9727 section 3 serves the catalog over TLS only.
        /// </summary>
        [Fact]
        public void ApiCatalog_HttpHref_Throws()
        {
            ApiCatalogBuilder builder = new ApiCatalogBuilder();

            Assert.Throws<ArgumentException>(() => builder.AddApi("http://api.example.com", null, null, null));
            Assert.Throws<ArgumentException>(
                () => builder.AddApi("https://api.example.com", "http://api.example.com/openapi.json", null, null));
        }

        /// <summary>
        /// Proves that one API with no optional members renders the Linkset shape of RFC 9727 section 4, with the anchor
        /// and the item link that points at it.
        /// </summary>
        [Fact]
        public void ApiCatalog_OneApi_MatchesGolden()
        {
            ApiCatalog catalog = new ApiCatalogBuilder()
                .AddApi("https://api.example.com", null, null, null)
                .Build();

            Assert.Equal(
                "{\"linkset\":[{\"anchor\":\"https://api.example.com\",\"item\":[{\"href\":\"https://api.example.com\"}]}]}",
                catalog.ToJson());
        }

        /// <summary>
        /// Proves that a permanent 301 and a plain 200 are refused, because the specification asks for a temporary
        /// redirect and a 200 would serve the well-known path itself.
        /// </summary>
        [Fact]
        public void ChangePassword_301And200_Throw()
        {
            Assert.Throws<ArgumentException>(() => new ChangePasswordRedirect("/account/password", 301));
            Assert.Throws<ArgumentException>(() => new ChangePasswordRedirect("/account/password", 200));
        }

        /// <summary>
        /// Proves that each status the W3C change-password specification allows in its "Server integration" section is
        /// accepted, on the fixed well-known path, with the target kept as the Location.
        /// </summary>
        [Fact]
        public void ChangePassword_302_303_307_Accepted()
        {
            int[] statuses = new int[] { 302, 303, 307 };
            for (int i = 0; i < statuses.Length; i++)
            {
                ChangePasswordRedirect redirect = new ChangePasswordRedirect("/account/password", statuses[i]);

                Assert.Equal(WellKnownPaths.ChangePassword, redirect.Path);
                Assert.Equal("/account/password", redirect.Location);
                Assert.Equal(statuses[i], redirect.statusCode);
            }
        }

        /// <summary>
        /// Proves that a protocol relative target is refused, because it would leave the site the well-known URL names.
        /// </summary>
        [Fact]
        public void ChangePassword_ProtocolRelativeTarget_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ChangePasswordRedirect("//evil.example/password", 302));
        }

        /// <summary>
        /// Proves that a site-relative path and an absolute https URL are both accepted, so a site can point at its own
        /// page or at a page on the account provider's host.
        /// </summary>
        [Fact]
        public void ChangePassword_RelativeAndAbsoluteTargets_Accepted()
        {
            ChangePasswordRedirect relative = new ChangePasswordRedirect("/account/password", 302);
            ChangePasswordRedirect absolute = new ChangePasswordRedirect("https://accounts.example.com/password", 303);

            Assert.Equal("/account/password", relative.Location);
            Assert.Equal("https://accounts.example.com/password", absolute.Location);
        }

        /// <summary>
        /// Proves that every other form of the well-known URL is refused as a target too: a trailing slash, a query
        /// string, and an absolute https URL whose path is the well-known path, so a target never redirects back to
        /// itself.
        /// </summary>
        [Fact]
        public void ChangePassword_SelfTargetInOtherForms_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ChangePasswordRedirect("/.well-known/change-password/", 302));
            Assert.Throws<ArgumentException>(
                () => new ChangePasswordRedirect("/.well-known/change-password?next=/home", 302));
            Assert.Throws<ArgumentException>(
                () => new ChangePasswordRedirect("https://example.com/.well-known/change-password", 302));
            Assert.Throws<ArgumentException>(
                () => new ChangePasswordRedirect("https://example.com/.well-known/change-password/?from=email", 303));
        }

        /// <summary>
        /// Proves that the well-known path cannot point at itself, which would redirect a client to the URL it just
        /// called and never reach the real page.
        /// </summary>
        [Fact]
        public void ChangePassword_TargetIsWellKnown_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new ChangePasswordRedirect(WellKnownPaths.ChangePassword, 302));
        }

        /// <summary>
        /// Proves that the api-catalog the kit builds for the fixed inputs is byte for byte the committed golden file,
        /// the same bytes the npm kit holds, so the two languages cannot drift.
        /// </summary>
        [Fact]
        public void Parity_ApiCatalog_MatchesGolden()
        {
            Assert.Equal(ReadGolden("api-catalog.json"), ParityApiCatalog().Build().ToJson());
        }

        /// <summary>
        /// Proves that the security.txt the kit builds for the fixed inputs is byte for byte the committed golden file,
        /// the same bytes the npm kit holds, so the two languages cannot drift.
        /// </summary>
        [Fact]
        public void Parity_SecurityTxt_MatchesGolden()
        {
            SecurityTxt text = new SecurityTxtBuilder()
                .AddComment("Security policy for anointed.example")
                .AddContact("mailto:security@anointed.example")
                .WithExpires(Expires())
                .AddContact("https://anointed.example/report")
                .AddEncryption("https://anointed.example/pgp-key.txt")
                .AddAcknowledgments("https://anointed.example/hall-of-fame")
                .WithPreferredLanguages("en", "fr-CA")
                .AddCanonical("https://anointed.example/.well-known/security.txt")
                .AddPolicy("https://anointed.example/security-policy")
                .AddHiring("https://anointed.example/jobs")
                .Build();

            Assert.Equal(ReadGolden("security.txt"), text.ToText());
        }

        /// <summary>
        /// Proves that a file with CRLF line endings and an unknown field passes, because RFC 9116 section 2.2 allows
        /// either ending and section 2.4 tells a parser to ignore a field it does not know.
        /// </summary>
        [Fact]
        public void SecurityTxtValidate_CrlfAndUnknownField_Passes()
        {
            string text = "Contact: mailto:a@b.c\r\nExpires: 2027-01-01T00:00:00Z\r\nX-Custom: ignored\r\n";

            SeoReport report = SecurityTxt.Validate(text, FixedNow);

            Assert.True(report.Passed);
            Assert.Empty(report.Findings);
        }

        /// <summary>
        /// Proves that a file carrying Expires twice is an error, because RFC 9116 section 2.5.5 allows exactly one and a
        /// client cannot know which value to trust.
        /// </summary>
        [Fact]
        public void SecurityTxtValidate_DuplicateExpires_ReportsError()
        {
            string text = "Contact: mailto:a@b.c\nExpires: 2027-01-01T00:00:00Z\nExpires: 2028-01-01T00:00:00Z\n";

            SeoReport report = SecurityTxt.Validate(text, FixedNow);

            Assert.Contains(
                report.Findings,
                finding => string.Equals(finding.Code, "wellknown.security.duplicate-expires", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves that a file whose Expires is past is reported with the expired code, because RFC 9116 section 2.5.5
        /// makes an expired file invalid.
        /// </summary>
        [Fact]
        public void SecurityTxtValidate_Expired_ReportsError()
        {
            SeoReport report = SecurityTxt.Validate(Minimal().Build().ToText(), FixedNow.AddYears(2));

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "wellknown.security.expired", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves that a web URI that is not https is reported, because RFC 9116 section 2.5 lets a researcher reach it
        /// securely only.
        /// </summary>
        [Fact]
        public void SecurityTxtValidate_InsecureUri_ReportsError()
        {
            string text = "Contact: http://example.com/contact\nExpires: 2027-01-01T00:00:00Z\n";

            SeoReport report = SecurityTxt.Validate(text, FixedNow);

            Assert.Contains(
                report.Findings,
                finding => string.Equals(finding.Code, "wellknown.security.insecure-uri", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves that lenient non-RFC 3339 forms are refused: a bare date, a slash date and an offset with no colon
        /// all report unparseable, so the two kits accept the same inputs.
        /// </summary>
        [Fact]
        public void SecurityTxtValidate_LenientForms_ReportError()
        {
            string[] values = new string[] { "2027-01-01", "01/02/2027", "2027-01-01T00:00:00+0200", "2027-02-30T00:00:00Z" };
            for (int i = 0; i < values.Length; i++)
            {
                string text = "Contact: mailto:a@b.c\nExpires: " + values[i] + "\n";

                SeoReport report = SecurityTxt.Validate(text, FixedNow);

                Assert.Contains(
                    report.Findings,
                    finding => string.Equals(finding.Code, "wellknown.security.expires-unparseable", StringComparison.Ordinal));
            }
        }

        /// <summary>
        /// Proves that a file without a Contact is reported, so an audit finds the same gap the builder refuses to
        /// create.
        /// </summary>
        [Fact]
        public void SecurityTxtValidate_MissingContact_ReportsError()
        {
            string text = "Expires: 2027-01-01T00:00:00Z\n";

            SeoReport report = SecurityTxt.Validate(text, FixedNow);

            Assert.Contains(
                report.Findings,
                finding => string.Equals(finding.Code, "wellknown.security.missing-contact", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves that a numeric offset is accepted as RFC 3339, so a file written in a non-UTC zone stays valid.
        /// </summary>
        [Fact]
        public void SecurityTxtValidate_NumericOffset_Passes()
        {
            string text = "Contact: mailto:a@b.c\nExpires: 2027-01-01T00:00:00+02:00\n";

            SeoReport report = SecurityTxt.Validate(text, FixedNow);

            Assert.True(report.Passed);
            Assert.Empty(report.Findings);
        }

        /// <summary>
        /// Proves that an Expires more than a year ahead is a warning, as RFC 9116 section 2.5.5 recommends under a year,
        /// and not an error, because the value is still readable and valid.
        /// </summary>
        [Fact]
        public void SecurityTxtValidate_TooFar_ReportsWarning()
        {
            string text = "Contact: mailto:a@b.c\nExpires: 2028-06-01T00:00:00Z\n";

            SeoReport report = SecurityTxt.Validate(text, FixedNow);

            Assert.Contains(
                report.Findings,
                finding => string.Equals(finding.Code, "wellknown.security.expires-too-far", StringComparison.Ordinal)
                    && finding.Severity == SeoSeverity.Warning);
        }

        /// <summary>
        /// Proves that an Expires with no offset is reported as unparseable, because RFC 3339 requires an offset or Z
        /// and reading it as local time would make the result depend on the host time zone.
        /// </summary>
        [Fact]
        public void SecurityTxtValidate_UnparseableNoOffset_ReportsError()
        {
            string text = "Contact: mailto:a@b.c\nExpires: 2027-01-01T00:00:00\n";

            SeoReport report = SecurityTxt.Validate(text, FixedNow);

            Assert.Contains(
                report.Findings,
                finding => string.Equals(finding.Code, "wellknown.security.expires-unparseable", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves that an Expires a parser cannot read is an error, because a client cannot tell when the file stops
        /// being valid.
        /// </summary>
        [Fact]
        public void SecurityTxtValidate_Unparseable_ReportsError()
        {
            string text = "Contact: mailto:a@b.c\nExpires: next year\n";

            SeoReport report = SecurityTxt.Validate(text, FixedNow);

            Assert.Contains(
                report.Findings,
                finding => string.Equals(finding.Code, "wellknown.security.expires-unparseable", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves that a Preferred-Languages tag that is not an RFC 5646 tag is refused, so a client reading the file
        /// never has to guess what a language means.
        /// </summary>
        [Fact]
        public void SecurityTxt_BadLanguageTag_Throws()
        {
            SecurityTxtBuilder builder = Minimal();

            Assert.Throws<ArgumentException>(() => builder.WithPreferredLanguages("en_US"));
        }

        /// <summary>
        /// Proves that a comment with a line break is refused, because a raw line break would forge a field line that
        /// the RFC 9116 parser would then read as real.
        /// </summary>
        [Fact]
        public void SecurityTxt_CommentWithNewline_Throws()
        {
            SecurityTxtBuilder builder = Minimal();

            Assert.Throws<ArgumentException>(() => builder.AddComment("first\nExpires: 1999-01-01T00:00:00Z"));
        }

        /// <summary>
        /// Proves that comments are written above the fields with a leading hash, which RFC 9116 section 2.4 defines.
        /// </summary>
        [Fact]
        public void SecurityTxt_Comment_RenderedFirst()
        {
            SecurityTxt text = Minimal().AddComment("Security policy").Build();

            Assert.StartsWith("# Security policy\n", text.ToText(), StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves that Expires can be set once only, so a builder cannot produce a file that breaks the RFC 9116
        /// section 2.5.5 rule of exactly one Expires.
        /// </summary>
        [Fact]
        public void SecurityTxt_ExpiresTwice_Throws()
        {
            SecurityTxtBuilder builder = Minimal();

            Assert.Throws<InvalidOperationException>(() => builder.WithExpires(Expires()));
        }

        /// <summary>
        /// Proves that valid RFC 5646 tags are written as one comma separated Preferred-Languages line, in the order
        /// given, as RFC 9116 section 2.5.8 states.
        /// </summary>
        [Fact]
        public void SecurityTxt_GoodLanguageTags_Rendered()
        {
            SecurityTxt text = Minimal().WithPreferredLanguages("en", "fr-CA").Build();

            Assert.Contains("Preferred-Languages: en, fr-CA\n", text.ToText());
        }

        /// <summary>
        /// Proves that a plain http Contact is refused at the call, because RFC 9116 section 2.5.1 lets a researcher
        /// reach a secure address only.
        /// </summary>
        [Fact]
        public void SecurityTxt_HttpContact_Throws()
        {
            SecurityTxtBuilder builder = new SecurityTxtBuilder();

            Assert.Throws<ArgumentException>(() => builder.AddContact("http://example.com/contact"));
        }

        /// <summary>
        /// Proves that mailto, tel and https Contacts are all accepted and written in the order added, which is the
        /// order of preference RFC 9116 section 2.5.1 asks for.
        /// </summary>
        [Fact]
        public void SecurityTxt_MailtoTelHttps_Accepted()
        {
            SecurityTxt text = new SecurityTxtBuilder()
                .AddContact("tel:+15550100")
                .AddContact("mailto:a@b.c")
                .AddContact("https://example.com/report")
                .WithExpires(Expires())
                .Build();

            string[] lines = text.ToText().Split('\n');
            Assert.Equal("Contact: tel:+15550100", lines[0]);
            Assert.Equal("Contact: mailto:a@b.c", lines[1]);
            Assert.Equal("Contact: https://example.com/report", lines[2]);
        }

        /// <summary>
        /// Proves that a file with one mailto Contact and one Expires renders exactly the RFC 9116 lines, with the
        /// date-time in the RFC 3339 UTC form and LF line endings.
        /// </summary>
        [Fact]
        public void SecurityTxt_Minimal_RendersContactAndExpires()
        {
            SecurityTxt text = Minimal().Build();

            Assert.Equal("Contact: mailto:a@b.c\nExpires: 2027-01-01T00:00:00.000Z\n", text.ToText());
        }

        /// <summary>
        /// Proves that a file without a Contact is refused when it is built, because RFC 9116 section 2.5.1 requires
        /// one and a served file without it tells a researcher nothing.
        /// </summary>
        [Fact]
        public void SecurityTxt_NoContact_BuildThrows()
        {
            SecurityTxtBuilder builder = new SecurityTxtBuilder().WithExpires(Expires());

            Assert.Throws<InvalidOperationException>(() => builder.Build());
        }

        /// <summary>
        /// Proves that a file without an Expires is refused when it is built, because RFC 9116 section 2.5.5 requires
        /// exactly one and a file that never expires cannot be trusted.
        /// </summary>
        [Fact]
        public void SecurityTxt_NoExpires_BuildThrows()
        {
            SecurityTxtBuilder builder = new SecurityTxtBuilder().AddContact("mailto:a@b.c");

            Assert.Throws<InvalidOperationException>(() => builder.Build());
        }

        /// <summary>
        /// The Expires the tests share: one second after the fixed clock.
        /// </summary>
        /// <returns>The date-time.</returns>
        private static DateTimeOffset Expires()
        {
            return new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
        }

        /// <summary>
        /// Starts a valid file: one mailto Contact and the Expires the tests share.
        /// </summary>
        /// <returns>The builder.</returns>
        private static SecurityTxtBuilder Minimal()
        {
            return new SecurityTxtBuilder().AddContact("mailto:a@b.c").WithExpires(Expires());
        }

        /// <summary>
        /// The builder the parity tests and the round trip share: the first API with every optional member, the second
        /// with none.
        /// </summary>
        /// <returns>The builder, ready for <see cref="ApiCatalogBuilder.Build"/>.</returns>
        private static ApiCatalogBuilder ParityApiCatalog()
        {
            return new ApiCatalogBuilder()
                .AddApi(
                    "https://api.anointed.example",
                    "https://api.anointed.example/openapi.json",
                    "https://api.anointed.example/docs",
                    "https://status.anointed.example")
                .AddApi("https://api.anointed.example/v2", null, null, null);
        }

        /// <summary>
        /// Reads one committed golden file from the test output folder.
        /// </summary>
        /// <param name="name">The file name under <c>WellKnownGolden</c>.</param>
        /// <returns>The file text, unchanged.</returns>
        private static string ReadGolden(string name)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "WellKnownGolden", name);
            return File.ReadAllText(path);
        }
    }
}
