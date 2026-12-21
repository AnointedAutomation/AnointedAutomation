// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Reconciliation;
using Xunit;

namespace AnointedAutomation.Reconciliation.Tests
{
    /// <summary>
    /// Proves the options copy the key field list and refuse an empty, duplicate, null or empty key field and a
    /// negative tolerance, so a bad configuration fails before any record is read.
    /// </summary>
    public sealed class ReconciliationOptionsTests
    {

        /// <summary>
        /// The key field list is copied at construction, so a later change by the caller leaves the options exactly
        /// as they were built.
        /// </summary>
        [Fact]
        public void Ctor_CopiesKeyFields()
        {
            List<string> fields = new List<string> { "invoice" };
            ReconciliationOptions options = new ReconciliationOptions(fields, 0.01m);

            fields.Add("line");
            fields[0] = "other";

            Assert.Single(options.KeyFields);
            Assert.Equal("invoice", options.KeyFields[0]);
        }

        /// <summary>
        /// The same key field listed twice is refused, because the bucket key would carry the value twice for no
        /// reason.
        /// </summary>
        [Fact]
        public void Ctor_DuplicateKeyField_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new ReconciliationOptions(new string[] { "invoice", "invoice" }, 0.01m));
        }
        /// <summary>
        /// No key field at all is refused, because records could never be bucketed.
        /// </summary>
        [Fact]
        public void Ctor_EmptyKeyFields_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ReconciliationOptions(new string[] { }, 0.01m));
        }

        /// <summary>
        /// A negative tolerance is refused, because it is an absolute distance that can never be reached.
        /// </summary>
        [Fact]
        public void Ctor_NegativeTolerance_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ReconciliationOptions(new string[] { "invoice" }, -0.01m));
        }

        /// <summary>
        /// A null or empty key field name is refused, because no record could ever carry a value for it.
        /// </summary>
        [Fact]
        public void Ctor_NullKeyFieldName_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ReconciliationOptions(new string[] { null! }, 0.01m));
            Assert.Throws<ArgumentException>(() => new ReconciliationOptions(new string[] { string.Empty }, 0.01m));
        }

        /// <summary>
        /// A null key field list throws <see cref="ArgumentNullException"/> with the parameter name.
        /// </summary>
        [Fact]
        public void Ctor_NullKeyFields_Throws()
        {
            ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
                () => new ReconciliationOptions(null!, 0.01m));

            Assert.Equal("keyFields", exception.ParamName);
        }

        /// <summary>
        /// A tolerance of zero is valid: only equal amounts pair.
        /// </summary>
        [Fact]
        public void Ctor_ZeroTolerance_Allowed()
        {
            ReconciliationOptions options = new ReconciliationOptions(new string[] { "invoice" }, 0m);

            Assert.Equal(0m, options.Tolerance);
            Assert.Single(options.KeyFields);
            Assert.Equal("invoice", options.KeyFields[0]);
        }
    }
}
