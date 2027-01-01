// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using AnointedAutomation.DonationReceipts;
using AnointedAutomation.DonationReceipts.Abstractions;
using AnointedAutomation.DonationReceipts.Rendering;
using AnointedAutomation.DonationReceipts.Statements;
using AnointedAutomation.DonationReceipts.Templates;
using AnointedAutomation.DonationReceipts.Rules;
using AnointedAutomation.DonationReceipts.Receipts;
using Xunit;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>
    /// Covers #830: the stock template's header and footer sections, its tokens, its statement methods, the
    /// self-contained HTML it writes and the pass-through renderer, all compared against committed snapshots.
    /// </summary>
    public class TemplateTests
    {
        private static readonly DateOnly ClockDate = new DateOnly(2027, 1, 15);

        /// <summary>Proves the cash receipt renders exactly the committed HTML.</summary>
        [Fact]
        public void Cash_MatchesSnapshot()
        {
            Receipt receipt = CashReceipt();
            HtmlReceiptTemplate template = Template();

            Assert.Equal(Snapshot("cash-receipt.html"), template.RenderHtml(receipt));
            Assert.Equal(Snapshot("cash-receipt.txt"), template.RenderText(receipt));
        }

        /// <summary>Proves a custom renderer receives exactly the template's HTML and its bytes come back unchanged.</summary>
        [Fact]
        public void CustomRenderer_ReceivesExactHtml()
        {
            Receipt receipt = CashReceipt();
            HtmlReceiptTemplate template = Template();
            byte[] marker = { 1, 2, 3 };
            StubRenderer renderer = new StubRenderer(marker);

            byte[] bytes = ReceiptDocument.Render(receipt, template, renderer, new RenderOptions("Receipt R-000001"));

            Assert.Equal(template.RenderHtml(receipt), renderer.ReceivedHtml);
            Assert.Equal(marker, bytes);
        }

        /// <summary>Proves a null organization signer renders as an empty token value, not a missing token.</summary>
        [Fact]
        public void Header_NullSignerTokens_RenderEmpty()
        {
            Organization organization = new Organization("Example Charity", "00-0000000", Address(), false, null, null);
            Receipt receipt = ReceiptBuilder.Build(
                organization,
                Donor(),
                Gift("gift-cash", new DateOnly(2026, 12, 1), GiftKind.Cash, 25000L, null, new List<GiftBenefit>()),
                new ReceiptOptions(StatementTexts.Pub1771, new FixedClock(ClockDate), new CounterNumbering(), null));
            HtmlReceiptTemplate template = new HtmlReceiptTemplate(new TemplateSections("<p>{signerName}|{signerTitle}</p>\n", "<p>{issuedOn}</p>\n"), "en");

            string html = template.RenderHtml(receipt);

            Assert.Contains("<p>|</p>", html);
        }

        /// <summary>Proves the signer tokens print the organization signer values, HTML-encoded.</summary>
        [Fact]
        public void Header_SignerTokens_UseOrganizationSigner()
        {
            Organization organization = new Organization("Example Charity", "00-0000000", Address(), false, "Pat & <Signer>", "Treasurer & Co");
            Receipt receipt = ReceiptBuilder.Build(
                organization,
                Donor(),
                Gift("gift-cash", new DateOnly(2026, 12, 1), GiftKind.Cash, 25000L, null, new List<GiftBenefit>()),
                new ReceiptOptions(StatementTexts.Pub1771, new FixedClock(ClockDate), new CounterNumbering(), null));
            HtmlReceiptTemplate template = new HtmlReceiptTemplate(new TemplateSections("<p>{signerName}</p>\n", "<p>{signerTitle}</p>\n"), "en");

            string html = template.RenderHtml(receipt);

            Assert.Contains("<p>Pat &amp; &lt;Signer&gt;</p>", html);
            Assert.Contains("<p>Treasurer &amp; Co</p>", html);
            Assert.DoesNotContain("<Signer>", html);
        }

        /// <summary>Proves a token value that carries markup is encoded before it reaches the header.</summary>
        [Fact]
        public void Header_TokenValueWithMarkup_IsEncoded()
        {
            Organization organization = new Organization("Example & <Charity>", "00-0000000", Address(), false, "Pat Example", "Treasurer");
            Receipt receipt = ReceiptBuilder.Build(
                organization,
                Donor(),
                Gift("gift-cash", new DateOnly(2026, 12, 1), GiftKind.Cash, 25000L, null, new List<GiftBenefit>()),
                new ReceiptOptions(StatementTexts.Pub1771, new FixedClock(ClockDate), new CounterNumbering(), null));
            HtmlReceiptTemplate template = Template();

            string html = template.RenderHtml(receipt);

            Assert.Contains("<h1>Example &amp; &lt;Charity&gt;</h1>", html);
            Assert.DoesNotContain("<Charity>", html);
        }

        /// <summary>Proves an unknown token is an argument error that names the token, not a silent blank.</summary>
        [Fact]
        public void Header_UnknownToken_Throws()
        {
            HtmlReceiptTemplate template = new HtmlReceiptTemplate(new TemplateSections("<h1>{unknownToken}</h1>\n", "{organizationEin}\n"), "en");

            ArgumentException error = Assert.Throws<ArgumentException>(() => template.RenderHtml(CashReceipt()));

            Assert.Equal("Unknown template token {unknownToken}. (Parameter 'template')", error.Message);
        }

        /// <summary>Proves the year-end statement renders exactly the committed HTML and text.</summary>
        [Fact]
        public void HouseholdStatement_MatchesSnapshot()
        {
            YearEndStatement statement = HouseholdStatement();
            HtmlReceiptTemplate template = Template();

            Assert.Equal(Snapshot("household-statement.html"), template.RenderHtml(statement));
            Assert.Equal(Snapshot("household-statement.txt"), template.RenderText(statement));
        }

        /// <summary>Proves every rendered document points at nothing outside itself.</summary>
        [Fact]
        public void Html_HasNoExternalReferences()
        {
            HtmlReceiptTemplate template = Template();
            string[] documents =
            {
                template.RenderHtml(CashReceipt()),
                template.RenderHtml(QuidProQuoReceipt()),
                template.RenderHtml(NonCashReceipt()),
                template.RenderHtml(HouseholdStatement())
            };
            // "://" catches every scheme, so the test names no endpoint of its own and still proves that no
            // document points at anything outside itself.
            string[] forbidden = { "://", "<script", "<link", "<img", "url(" };

            for (int i = 0; i < documents.Length; i++)
            {
                for (int f = 0; f < forbidden.Length; f++)
                {
                    Assert.DoesNotContain(forbidden[f], documents[i]);
                }

                Assert.Contains("@media print", documents[i]);
                Assert.Single(System.Text.RegularExpressions.Regex.Matches(documents[i], "<style>"));
            }
        }

        /// <summary>Proves the language is required and must be a code such as <c>en</c> or <c>en-US</c>.</summary>
        [Fact]
        public void Language_IsValidated()
        {
            Assert.Equal("en-US", new HtmlReceiptTemplate(TemplateSections.Default, "en-US").Language);
            Assert.Equal("en-US\n", new HtmlReceiptTemplate(TemplateSections.Default, "en-US\n").Language);
            Assert.Throws<ArgumentException>(() => new HtmlReceiptTemplate(TemplateSections.Default, "en-US\r\n"));
            Assert.Throws<ArgumentNullException>(() => new HtmlReceiptTemplate(null!, "en"));
            Assert.Throws<ArgumentException>(() => new HtmlReceiptTemplate(TemplateSections.Default, ""));
            Assert.Throws<ArgumentException>(() => new HtmlReceiptTemplate(TemplateSections.Default, "english"));
            Assert.Throws<ArgumentException>(() => new HtmlReceiptTemplate(TemplateSections.Default, "EN"));
            Assert.Throws<ArgumentException>(() => new HtmlReceiptTemplate(TemplateSections.Default, "en-us"));
        }

        /// <summary>Proves the non-cash receipt renders exactly the committed HTML, with no dollar amount.</summary>
        [Fact]
        public void NonCash_MatchesSnapshot()
        {
            Receipt receipt = NonCashReceipt();
            HtmlReceiptTemplate template = Template();

            Assert.Equal(Snapshot("noncash-receipt.html"), template.RenderHtml(receipt));
            Assert.Equal(Snapshot("noncash-receipt.txt"), template.RenderText(receipt));
        }

        /// <summary>Proves the pass-through renderer returns the HTML as UTF-8 bytes and nothing else.</summary>
        [Fact]
        public void PassThroughRenderer_ReturnsUtf8Bytes()
        {
            string html = Template().RenderHtml(CashReceipt());

            byte[] bytes = new PassThroughHtmlRenderer().Render(html, new RenderOptions("Receipt"));

            Assert.Equal(Encoding.UTF8.GetBytes(html), bytes);
            Assert.NotEqual((byte)0xEF, bytes[0]);
        }

        /// <summary>Proves the quid pro quo receipt renders exactly the committed HTML, disclosure included.</summary>
        [Fact]
        public void QuidProQuo_MatchesSnapshot()
        {
            Receipt receipt = QuidProQuoReceipt();
            HtmlReceiptTemplate template = Template();

            Assert.Equal(Snapshot("qpq-receipt.html"), template.RenderHtml(receipt));
            Assert.Equal(Snapshot("qpq-receipt.txt"), template.RenderText(receipt));
        }

        /// <summary>Proves a donor name that carries markup and a script tag cannot inject one.</summary>
        [Fact]
        public void Render_ScriptInDonorName_IsEncoded()
        {
            Donor donor = new Donor("donor-1", "<script>alert(1)</script> & Co", "Example", Address(), new List<string>(), null);
            Receipt receipt = ReceiptBuilder.Build(
                Organization(),
                donor,
                Gift("gift-cash", new DateOnly(2026, 12, 1), GiftKind.Cash, 25000L, null, new List<GiftBenefit>()),
                new ReceiptOptions(StatementTexts.Pub1771, new FixedClock(ClockDate), new CounterNumbering(), null));
            HtmlReceiptTemplate template = Template();

            string html = template.RenderHtml(receipt);
            string text = template.RenderText(receipt);

            Assert.Contains("&lt;script&gt;", html);
            Assert.Contains("&amp; Co", html);
            Assert.DoesNotContain("<script>", html);
            Assert.Contains("<script>alert(1)</script> & Co", text);
        }

        /// <summary>Proves the sections themselves reject a null header or footer.</summary>
        [Fact]
        public void Sections_RejectNull()
        {
            Assert.Throws<ArgumentNullException>(() => new TemplateSections(null!, "footer"));
            Assert.Throws<ArgumentNullException>(() => new TemplateSections("header", null!));
            Assert.Equal("<h1>{organizationName}</h1>\n", TemplateSections.Default.Header);
        }

        /// <summary>The cash receipt the cash snapshot covers.</summary>
        /// <returns>The cash receipt.</returns>
        internal static Receipt CashReceipt()
        {
            return BuildReceipt(Gift("gift-cash", new DateOnly(2026, 12, 1), GiftKind.Cash, 25000L, null, new List<GiftBenefit>()), new CounterNumbering());
        }

        /// <summary>The year-end statement the statement snapshot covers.</summary>
        /// <returns>The household statement.</returns>
        internal static YearEndStatement HouseholdStatement()
        {
            List<Gift> gifts = new List<Gift>
            {
                Gift("gift-1", new DateOnly(2026, 1, 15), GiftKind.Cash, 12500L, null, new List<GiftBenefit>()),
                Gift("gift-2", new DateOnly(2026, 6, 10), GiftKind.Cash, 10000L, null, new List<GiftBenefit> { new GiftBenefit("A concert ticket", 4000L, false, false) }),
                Gift("gift-3", new DateOnly(2026, 9, 5), GiftKind.NonCash, null, "A used upright piano", new List<GiftBenefit>())
            };
            StatementOptions options = new StatementOptions(
                StatementTexts.Pub1771,
                new FixedClock(ClockDate),
                new HouseholdOptions(false, false, false, new List<(string, string)>()),
                null);

            return StatementBuilder.Build(Organization(), new List<Donor> { Donor() }, gifts, 2026, options)[0];
        }

        /// <summary>The non-cash receipt the non-cash snapshot covers.</summary>
        /// <returns>The non-cash receipt.</returns>
        internal static Receipt NonCashReceipt()
        {
            return BuildReceipt(Gift("gift-noncash", new DateOnly(2026, 11, 4), GiftKind.NonCash, null, "A used upright piano", new List<GiftBenefit>()), new CounterNumbering());
        }

        /// <summary>The quid pro quo receipt the quid pro quo snapshot covers.</summary>
        /// <returns>The quid pro quo receipt.</returns>
        internal static Receipt QuidProQuoReceipt()
        {
            List<GiftBenefit> benefits = new List<GiftBenefit> { new GiftBenefit("A concert ticket", 4000L, false, false) };
            return BuildReceipt(Gift("gift-qpq", new DateOnly(2026, 9, 9), GiftKind.Cash, 10000L, null, benefits), new CounterNumbering());
        }

        /// <summary>Builds a test address.</summary>
        /// <returns>The address.</returns>
        private static PostalAddress Address()
        {
            return new PostalAddress("1 Example Way", null, "Exampleville", "EX", "00000", "US");
        }

        /// <summary>Builds a receipt for one gift.</summary>
        /// <param name="gift">The gift.</param>
        /// <param name="numbering">The receipt numbering to use.</param>
        /// <returns>The receipt.</returns>
        private static Receipt BuildReceipt(Gift gift, IReceiptNumbering numbering)
        {
            return ReceiptBuilder.Build(
                Organization(),
                Donor(),
                gift,
                new ReceiptOptions(StatementTexts.Pub1771, new FixedClock(ClockDate), numbering, null));
        }

        /// <summary>Builds a test donor.</summary>
        /// <returns>The donor.</returns>
        private static Donor Donor()
        {
            return new Donor("donor-1", "Pat Example", "Example", Address(), new List<string>(), null);
        }

        /// <summary>Builds a test gift.</summary>
        /// <param name="id">The gift id.</param>
        /// <param name="date">The gift date.</param>
        /// <param name="kind">The gift kind.</param>
        /// <param name="amountMinor">The amount in minor units, or null.</param>
        /// <param name="description">The non-cash description, or null.</param>
        /// <param name="benefits">The goods or services given in return.</param>
        /// <returns>The gift.</returns>
        private static Gift Gift(string id, DateOnly date, GiftKind kind, long? amountMinor, string? description, IReadOnlyList<GiftBenefit> benefits)
        {
            return new Gift(
                id,
                "donor-1",
                date,
                (kind, amountMinor, "USD"),
                (description, kind == GiftKind.NonCash ? NonCashCategory.Property : NonCashCategory.None),
                null,
                benefits);
        }

        /// <summary>Builds a test organization.</summary>
        /// <returns>The organization.</returns>
        private static Organization Organization()
        {
            return new Organization("Example Community Fellowship", "00-0000000", Address(), false, "Pat Example", "Treasurer");
        }

        /// <summary>Reads one committed snapshot.</summary>
        /// <param name="fileName">The snapshot file name.</param>
        /// <returns>The file text, exactly as committed.</returns>
        private static string Snapshot(string fileName)
        {
            DirectoryInfo? current = new DirectoryInfo(AppContext.BaseDirectory);
            while (current != null)
            {
                if (File.Exists(Path.Combine(current.FullName, "dotnet", "AnointedAutomation.sln")))
                {
                    string path = Path.Combine(current.FullName, "dotnet", "AnointedAutomation.DonationReceipts.Tests", "Snapshots", fileName);
                    if (!File.Exists(path))
                    {
                        throw new InvalidOperationException("The snapshot is missing: " + path);
                    }

                    return File.ReadAllText(path);
                }

                current = current.Parent;
            }

            throw new InvalidOperationException("Could not find dotnet/AnointedAutomation.sln above " + AppContext.BaseDirectory + ".");
        }

        /// <summary>Creates the default English HTML template.</summary>
        /// <returns>The template.</returns>
        private static HtmlReceiptTemplate Template()
        {
            return new HtmlReceiptTemplate(TemplateSections.Default, "en");
        }

        /// <summary>A numbering that counts from one in the reference form, so every document names its own numbers.</summary>
        private sealed class CounterNumbering : IReceiptNumbering
        {
            private long _next;

            /// <summary>Gets the next zero-padded receipt number.</summary>
            /// <returns>The receipt number.</returns>
            public string Next()
            {
                _next++;
                return "R-" + _next.ToString("000000", System.Globalization.CultureInfo.InvariantCulture);
            }
        }

        /// <summary>A renderer that keeps the HTML it was handed and returns fixed bytes.</summary>
        private sealed class StubRenderer : IReceiptRenderer
        {
            private readonly byte[] _bytes;

            /// <summary>Creates a renderer that returns fixed bytes.</summary>
            /// <param name="bytes">The bytes to return.</param>
            internal StubRenderer(byte[] bytes)
            {
                _bytes = bytes;
            }

            /// <summary>Gets the HTML the renderer received.</summary>
            internal string ReceivedHtml { get; private set; } = string.Empty;

            /// <summary>Records the HTML and returns the fixed bytes.</summary>
            /// <param name="html">The HTML to render.</param>
            /// <param name="options">The render options.</param>
            /// <returns>The fixed bytes.</returns>
            public byte[] Render(string html, RenderOptions options)
            {
                ReceivedHtml = html;
                return _bytes;
            }
        }
    }
}
