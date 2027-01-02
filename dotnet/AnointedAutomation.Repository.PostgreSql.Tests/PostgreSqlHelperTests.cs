// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Repository.PostgreSql;
using System;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Repository.PostgreSql.Tests
{
    /// <summary>
    /// Tests for <see cref="PostgreSqlHelper"/>.
    /// </summary>
    public class PostgreSqlHelperTests
    {
        [Fact]
        public void Constructor_EmptyConnectionString_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => new PostgreSqlHelper(string.Empty));
        }

        [Fact]
        public void Constructor_NullConnectionString_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new PostgreSqlHelper(null!));
        }

        [Fact]
        public async Task PostgreSqlHelper_ImplementsIAsyncDisposable()
        {
            await using PostgreSqlHelper helper = new PostgreSqlHelper("Host=localhost;Database=test;");
            Assert.IsAssignableFrom<IAsyncDisposable>(helper);
        }

        [Fact]
        public async Task QuoteIdentifier_DoublesEmbeddedQuotes()
        {
            await using PostgreSqlHelper helper = new PostgreSqlHelper("Host=localhost;Database=test;");
            Assert.Equal("\"a\"\"b\"", helper.QuoteIdentifier("a\"b"));
        }

        [Fact]
        public async Task QuoteIdentifier_WrapsSegmentInDoubleQuotes()
        {
            await using PostgreSqlHelper helper = new PostgreSqlHelper("Host=localhost;Database=test;");
            string quoted = helper.QuoteIdentifier("Table");
            Assert.Equal("\"Table\"", quoted);
        }
    }
}
