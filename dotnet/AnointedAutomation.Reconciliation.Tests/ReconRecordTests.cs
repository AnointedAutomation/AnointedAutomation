// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Reconciliation;
using Xunit;

namespace AnointedAutomation.Reconciliation.Tests
{
    /// <summary>
    /// Proves a record copies its keys, keeps its members read-only and refuses an id or currency that is not a
    /// usable value, so every programming error fails at construction.
    /// </summary>
    public sealed class ReconRecordTests
    {
        /// <summary>
        /// A currency that is not three upper-case ASCII letters is refused: lower case, too short and too long all
        /// throw <see cref="ArgumentException"/>, never quietly match.
        /// </summary>
        [Fact]
        public void Ctor_BadCurrency_Throws()
        {
            Dictionary<string, string> keys = new Dictionary<string, string>(StringComparer.Ordinal);
            keys.Add("invoice", "INV-1");

            Assert.Throws<ArgumentException>(() => new ReconRecord("L1", keys, "usd", 10.00m));
            Assert.Throws<ArgumentException>(() => new ReconRecord("L1", keys, "US", 10.00m));
            Assert.Throws<ArgumentException>(() => new ReconRecord("L1", keys, "USDD", 10.00m));
            Assert.Throws<ArgumentException>(() => new ReconRecord("L1", keys, "U1D", 10.00m));
        }

        /// <summary>
        /// The key dictionary is copied at construction, so a later change by the caller, adding a key or removing
        /// one, leaves the record's keys exactly as they were.
        /// </summary>
        [Fact]
        public void Ctor_CopiesKeys()
        {
            Dictionary<string, string> keys = new Dictionary<string, string>(StringComparer.Ordinal);
            keys.Add("invoice", "INV-1");
            ReconRecord record = new ReconRecord("L1", keys, "USD", 10.00m);

            keys.Add("line", "1");
            Assert.Equal("INV-1", keys["invoice"]);
            keys["invoice"] = "INV-2";
            Assert.Equal("INV-1", record.Keys["invoice"]);
            keys.Remove("invoice");

            Assert.Single(record.Keys);
            Assert.Equal("INV-1", record.Keys["invoice"]);
        }

        /// <summary>
        /// An empty id is refused, because the id is how a record is reported back in every outcome.
        /// </summary>
        [Fact]
        public void Ctor_EmptyId_Throws()
        {
            Dictionary<string, string> keys = new Dictionary<string, string>(StringComparer.Ordinal);
            keys.Add("invoice", "INV-1");

            Assert.Throws<ArgumentException>(() => new ReconRecord(string.Empty, keys, "USD", 10.00m));
        }

        /// <summary>
        /// An empty key field name is refused, because a field with no name can never be configured as a key.
        /// </summary>
        [Fact]
        public void Ctor_EmptyKeyFieldName_Throws()
        {
            Dictionary<string, string> keys = new Dictionary<string, string>(StringComparer.Ordinal);
            keys.Add(string.Empty, "INV-1");

            Assert.Throws<ArgumentException>(() => new ReconRecord("L1", keys, "USD", 10.00m));
        }

        /// <summary>
        /// The members a caller handed in come back unchanged, so a record is a plain value.
        /// </summary>
        [Fact]
        public void Ctor_KeepsGivenValues()
        {
            Dictionary<string, string> keys = new Dictionary<string, string>(StringComparer.Ordinal);
            keys.Add("invoice", "INV-1");
            ReconRecord record = new ReconRecord("L1", keys, "USD", 12.34m);

            Assert.Equal("L1", record.Id);
            Assert.Equal("USD", record.Currency);
            Assert.Equal(12.34m, record.Amount);
            Assert.Equal("INV-1", record.Keys["invoice"]);
        }

        /// <summary>
        /// A null currency is a programming error distinct from a malformed one, so it throws
        /// <see cref="ArgumentNullException"/> with the parameter name.
        /// </summary>
        [Fact]
        public void Ctor_NullCurrency_Throws()
        {
            Dictionary<string, string> keys = new Dictionary<string, string>(StringComparer.Ordinal);
            keys.Add("invoice", "INV-1");

            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => new ReconRecord("L1", keys, null!, 10.00m));

            Assert.Equal("currency", exception.ParamName);
        }

        /// <summary>
        /// A null id throws <see cref="ArgumentNullException"/> with the parameter name.
        /// </summary>
        [Fact]
        public void Ctor_NullId_Throws()
        {
            Dictionary<string, string> keys = new Dictionary<string, string>(StringComparer.Ordinal);
            keys.Add("invoice", "INV-1");

            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => new ReconRecord(null!, keys, "USD", 10.00m));

            Assert.Equal("id", exception.ParamName);
        }

        /// <summary>
        /// Null keys throw <see cref="ArgumentNullException"/> with the parameter name.
        /// </summary>
        [Fact]
        public void Ctor_NullKeys_Throws()
        {
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => new ReconRecord("L1", null!, "USD", 10.00m));

            Assert.Equal("keys", exception.ParamName);
        }

        /// <summary>
        /// A key field with a null value is refused, because the matcher cannot bucket on a value that is not there.
        /// </summary>
        [Fact]
        public void Ctor_NullKeyValue_Throws()
        {
            Dictionary<string, string> keys = new Dictionary<string, string>(StringComparer.Ordinal);
            keys.Add("invoice", null!);

            Assert.Throws<ArgumentException>(() => new ReconRecord("L1", keys, "USD", 10.00m));
        }
    }
}
