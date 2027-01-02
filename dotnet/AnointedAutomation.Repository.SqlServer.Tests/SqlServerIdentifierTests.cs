// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Repository.SqlServer;
using Xunit;

namespace AnointedAutomation.Repository.SqlServer.Tests
{
    /// <summary>
    /// Covers <see cref="SqlServerIdentifier"/>: every dynamic name is a delimited identifier, reserved words and
    /// embedded brackets cannot escape quoting, and a schema is quoted as its own identifier.
    /// </summary>
    public class SqlServerIdentifierTests
    {
        /// <summary>Proves the single-argument overload qualifies with the default dbo schema.</summary>
        [Fact]
        public void QuoteSchemaObject_DefaultSchema_UsesDbo()
        {
            Assert.Equal("[dbo].[Order]", SqlServerIdentifier.QuoteSchemaObject("Order"));
        }

        /// <summary>Proves a null or whitespace schema falls back to quoting only the object, not an empty schema part.</summary>
        [Fact]
        public void QuoteSchemaObject_NullOrWhitespaceSchema_QuotesOnlyTheName()
        {
            Assert.Equal("[Order]", SqlServerIdentifier.QuoteSchemaObject(null, "Order"));
            Assert.Equal("[Order]", SqlServerIdentifier.QuoteSchemaObject("  ", "Order"));
        }

        /// <summary>Proves a schema-qualified name quotes both parts separately and joins them with a dot.</summary>
        [Fact]
        public void QuoteSchemaObject_QuotesSchemaAndName()
        {
            Assert.Equal("[sales].[Order Details]", SqlServerIdentifier.QuoteSchemaObject("sales", "Order Details"));
        }

        /// <summary>Proves an empty or whitespace-only name is refused because it cannot identify an object.</summary>
        [Fact]
        public void Quote_EmptyOrWhitespace_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => SqlServerIdentifier.Quote(string.Empty));
            Assert.Throws<ArgumentException>(() => SqlServerIdentifier.Quote("   "));
        }

        /// <summary>Proves an embedded close bracket is doubled, so a name cannot terminate the identifier early.</summary>
        [Fact]
        public void Quote_EscapesEmbeddedCloseBracket()
        {
            Assert.Equal("[a]]b]", SqlServerIdentifier.Quote("a]b"));
        }

        /// <summary>Proves a null name is refused rather than producing an empty or malformed identifier.</summary>
        [Fact]
        public void Quote_Null_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => SqlServerIdentifier.Quote(null!));
        }

        /// <summary>Proves a reserved word is quoted as a delimited identifier instead of being parsed as SQL.</summary>
        [Fact]
        public void Quote_ReservedWord_QuotessTheWholeName()
        {
            Assert.Equal("[Order]", SqlServerIdentifier.Quote("Order"));
            Assert.Equal("[SELECT]", SqlServerIdentifier.Quote("SELECT"));
        }
    }
}