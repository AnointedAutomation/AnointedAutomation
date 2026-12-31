// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;
using AnointedAutomation.DonationReceipts.Abstractions;
using AnointedAutomation.DonationReceipts.Receipts;
using AnointedAutomation.DonationReceipts.Rendering;
using AnointedAutomation.DonationReceipts.Rules;
using AnointedAutomation.DonationReceipts.Templates;
using Xunit;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>
    /// Covers #830: the stock HTML and text template and the pluggable renderer that turns HTML into document bytes.
    /// </summary>
    public class ReceiptTemplateTests
    {

        /// <summary>Proves every document helper rejects a null argument instead of rendering something blank.</summary>
        [Fact]
        public void Document_NullArguments_Throw()
        {
            Receipt receipt = Build("Example Donor", 12500L, new List<GiftBenefit>(), null, NonCashCategory.None);
            HtmlReceiptTemplate template = Template();

            Assert.Throws<ArgumentNullException>(() => Template().RenderHtml((Receipt)null!));
            Assert.Throws<ArgumentNullException>(() => Template().RenderText((Receipt)null!));
            Assert.Throws<ArgumentNullException>(() => ReceiptDocument.Html(null!, template));
            Assert.Throws<ArgumentNullException>(() => ReceiptDocument.Html(receipt, null!));
            Assert.Throws<ArgumentNullException>(() => ReceiptDocument.Text(receipt, null!));
            Assert.Throws<ArgumentNullException>(() => ReceiptDocument.Render(receipt, template, null!, new RenderOptions("Title")));
            Assert.Throws<ArgumentNullException>(() => ReceiptDocument.Render(receipt, template, new FakeRenderer(), null!));
            Assert.Throws<ArgumentNullException>(() => ReceiptDocument.Utf8(null!));
        }

        /// <summary>Proves ReceiptDocument.Html and ReceiptDocument.Text are the template output, and UTF-8 bytes match.</summary>
        [Fact]
        public void HtmlTextAndUtf8_ReturnTheTemplateOutput()
        {
            Receipt receipt = Build("Example Donor", 12500L, new List<GiftBenefit>(), null, NonCashCategory.None);
            HtmlReceiptTemplate template = Template();

            string html = ReceiptDocument.Html(receipt, template);

            Assert.Equal(template.RenderHtml(receipt), html);
            Assert.Equal(template.RenderText(receipt), ReceiptDocument.Text(receipt, template));
            Assert.Equal(Encoding.UTF8.GetBytes(html), ReceiptDocument.Utf8(html));
        }

        /// <summary>Proves the same receipt renders byte-identical HTML twice, so a reprint never changes.</summary>
        [Fact]
        public void RenderHtml_CalledTwice_IsByteIdentical()
        {
            Receipt receipt = Build("Example Donor", 12500L, new List<GiftBenefit>(), null, NonCashCategory.None);
            HtmlReceiptTemplate template = Template();

            Assert.Equal(template.RenderHtml(receipt), template.RenderHtml(receipt));
            Assert.Equal(Encoding.UTF8.GetBytes(template.RenderText(receipt)), Encoding.UTF8.GetBytes(template.RenderText(receipt)));
        }

        /// <summary>Proves a donor name with markup is escaped, so a name cannot inject HTML into the acknowledgment.</summary>
        [Fact]
        public void RenderHtml_EscapesTheDonorName()
        {
            Receipt receipt = Build("Example & <Donor>", 12500L, new List<GiftBenefit>(), null, NonCashCategory.None);

            string html = Template().RenderHtml(receipt);

            Assert.Contains("<dd>Example &amp; &lt;Donor&gt;</dd>", html);
            Assert.DoesNotContain("<Donor>", html);
        }

        /// <summary>Proves a non-cash receipt prints its property description and no dollar amount anywhere.</summary>
        [Fact]
        public void RenderHtml_NonCashHasNoDollarAmount()
        {
            Receipt receipt = Build("Example Donor", null, new List<GiftBenefit>(), "A used piano", NonCashCategory.Property);

            string html = Template().RenderHtml(receipt);
            string text = Template().RenderText(receipt);

            Assert.Contains("Property: A used piano", html);
            Assert.Contains("Property: A used piano", text);
            Assert.DoesNotContain("$", html);
            Assert.DoesNotContain("$", text);
        }

        /// <summary>Proves the HTML prints the receipt number, the amount in dollars, the statement and the EIN.</summary>
        [Fact]
        public void RenderHtml_PrintsTheReceiptData()
        {
            Receipt receipt = Build("Example Donor", 12500L, new List<GiftBenefit>(), null, NonCashCategory.None);

            string html = Template().RenderHtml(receipt);

            Assert.StartsWith("<!DOCTYPE html>\n", html);
            Assert.Contains("<dd>R-000001</dd>", html);
            Assert.Contains("<dd>$125.00</dd>", html);
            Assert.Contains("<dd>2027-01-15</dd>", html);
            Assert.Contains("<p>No goods or services were provided in exchange for this contribution.</p>", html);
            Assert.Contains("<p>EIN 12-3456789</p>", html);
        }

        /// <summary>Proves the goods-or-services statement and the quid pro quo disclosure both reach the document.</summary>
        [Fact]
        public void RenderHtml_QuidProQuo_PrintsDisclosureAndDeductible()
        {
            List<GiftBenefit> benefits = new List<GiftBenefit> { new GiftBenefit("A concert ticket", 4000L, false, false) };
            Receipt receipt = Build("Example Donor", 10000L, benefits, null, NonCashCategory.None);

            string html = Template().RenderHtml(receipt);
            string text = Template().RenderText(receipt);

            Assert.Contains("<h2>Quid pro quo disclosure</h2>", html);
            Assert.Contains("<p>Deductible amount: $60.00</p>", html);
            Assert.Contains("Deductible amount: $60.00", text);
        }

        /// <summary>Proves the plain text carries the same fields in the same order as the HTML.</summary>
        [Fact]
        public void RenderText_PrintsTheSameFields()
        {
            Receipt receipt = Build("Example Donor", 12500L, new List<GiftBenefit>(), null, NonCashCategory.None);

            string text = Template().RenderText(receipt);

            Assert.StartsWith("Example Charity\nWritten acknowledgment of a charitable contribution\n", text);
            Assert.Contains("Receipt number: R-000001\n", text);
            Assert.Contains("Issued on: 2027-01-15\n", text);
            Assert.Contains("Donor: Example Donor\n", text);
            Assert.Contains("Gift date: 2026-12-01\n", text);
            Assert.Contains("Amount: $125.00\n", text);
            Assert.Contains("Goods or services: No goods or services were provided in exchange for this contribution.\n", text);
            Assert.EndsWith("EIN: 12-3456789\n", text);
        }

        /// <summary>Proves ReceiptDocument.Render hands the template's HTML to the caller's renderer and returns its bytes.</summary>
        [Fact]
        public void Render_PassesTheHtmlToTheRenderer()
        {
            Receipt receipt = Build("Example Donor", 12500L, new List<GiftBenefit>(), null, NonCashCategory.None);
            FakeRenderer renderer = new FakeRenderer();

            byte[] bytes = ReceiptDocument.Render(receipt, Template(), renderer, new RenderOptions("Receipt R-000001"));

            Assert.Equal(Encoding.UTF8.GetBytes(renderer.RenderedHtml), bytes);
            Assert.Contains("<dd>R-000001</dd>", renderer.RenderedHtml);
            Assert.Equal("Receipt R-000001", renderer.Title);
        }

        /// <summary>Builds a test address.</summary>
        /// <returns>The address.</returns>
        private static PostalAddress Address()
        {
            return new PostalAddress("1 Example Way", null, "Exampleville", "EX", "00000", "US");
        }

        /// <summary>Builds a receipt for one gift.</summary>
        /// <param name="donorName">The donor display name.</param>
        /// <param name="amountMinor">The amount in minor units, or null.</param>
        /// <param name="benefits">The goods or services given in return.</param>
        /// <param name="description">The non-cash description, or null.</param>
        /// <param name="category">The non-cash category.</param>
        /// <returns>The receipt.</returns>
        private static Receipt Build(string donorName, long? amountMinor, IReadOnlyList<GiftBenefit> benefits, string? description, NonCashCategory category)
        {
            Organization organization = new Organization("Example Charity", "12-3456789", Address(), false, "Example Signer", "Treasurer");
            Donor donor = new Donor("donor-1", donorName, "Donor", Address(), new List<string>(), null);
            Gift gift = new Gift(
                "gift-1",
                "donor-1",
                new DateOnly(2026, 12, 1),
                (amountMinor.HasValue ? GiftKind.Cash : GiftKind.NonCash, amountMinor, "USD"),
                (description, category),
                null,
                benefits);
            ReceiptOptions options = new ReceiptOptions(
                StatementTexts.Pub1771,
                new FixedClock(new DateOnly(2027, 1, 15)),
                new InMemoryReceiptNumbering("R-", 1L),
                null);
            return ReceiptBuilder.Build(organization, donor, gift, options);
        }
        /// <summary>Creates the default English HTML template.</summary>
        /// <returns>The template.</returns>
        private static HtmlReceiptTemplate Template()
        {
            return new HtmlReceiptTemplate(TemplateSections.Default, "en");
        }

        /// <summary>A renderer that keeps the HTML it was given and returns it as UTF-8, standing in for a PDF library.</summary>
        private sealed class FakeRenderer : IReceiptRenderer
        {
            /// <summary>Gets the HTML the renderer received.</summary>
            public string RenderedHtml { get; private set; } = string.Empty;

            /// <summary>Gets the document title the renderer received.</summary>
            public string Title { get; private set; } = string.Empty;

            /// <summary>Records the HTML and title and returns the HTML as bytes.</summary>
            /// <param name="html">The HTML to render.</param>
            /// <param name="options">The render options.</param>
            /// <returns>The HTML as UTF-8 bytes.</returns>
            public byte[] Render(string html, RenderOptions options)
            {
                RenderedHtml = html;
                Title = options.DocumentTitle;
                return Encoding.UTF8.GetBytes(html);
            }
        }
    }
}
