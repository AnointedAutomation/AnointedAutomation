// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.RulesEngine.Tests
{
    /// <summary>
    /// Unit tests for the comparison constructor: the value types and operators a caller may build are checked up
    /// front, so a double, an unsupported type or an ordering on a bool never reaches evaluation.
    /// </summary>
    public sealed class ComparisonTests
    {
        private const string Value = "value";
        /// <summary>
        /// Proves a double comparison value is refused at construction: money and other fractional numbers belong in
        /// decimal, so a double never becomes a fact problem later.
        /// </summary>
        [Fact]
        public void Ctor_DoubleValue_Throws()
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(
                () => new Comparison("c", "amount", ComparisonOperator.Equal, 1.5d));

            Assert.Equal(Value, exception.ParamName);
            Assert.Contains("double", exception.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves a float value is refused like a double, for the same decimal-not-float reason.
        /// </summary>
        [Fact]
        public void Ctor_FloatValue_Throws()
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(
                () => new Comparison("c", "amount", ComparisonOperator.Equal, 1.5f));

            Assert.Equal(Value, exception.ParamName);
        }

        /// <summary>
        /// Proves an int value is widened to long at construction, so an int value and a long fact meet as longs.
        /// </summary>
        [Fact]
        public void Ctor_IntValue_IsStoredAsLong()
        {
            Comparison comparison = new Comparison("c", "age", ComparisonOperator.Equal, 18);

            Assert.Equal(typeof(long), comparison.Value.GetType());
            Assert.Equal(18L, comparison.Value);
        }

        /// <summary>
        /// Proves a null value is refused: the only way to test for null is the NullCheck expression, so a comparison
        /// never carries a null value.
        /// </summary>
        [Fact]
        public void Ctor_NullValue_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new Comparison("c", "age", ComparisonOperator.Equal, null!));
        }

        /// <summary>
        /// Proves an ordering operator on a bool is refused at construction: true and false have no order, so
        /// LessThan on a bool is a programming error, not an indeterminate fact.
        /// </summary>
        [Fact]
        public void Ctor_OrderingOnBool_Throws()
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(
                () => new Comparison("c", "active", ComparisonOperator.LessThan, true));

            Assert.Equal("op", exception.ParamName);
            Assert.Contains("bool", exception.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves an operator outside the enum is refused at construction instead of comparing nothing.
        /// </summary>
        [Fact]
        public void Ctor_UndefinedOperator_Throws()
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(
                () => new Comparison("c", "age", (ComparisonOperator)42, 18L));

            Assert.Equal("op", exception.ParamName);
        }

        /// <summary>
        /// Proves a value type outside the supported set is refused at construction and the message names the type.
        /// </summary>
        [Fact]
        public void Ctor_UnsupportedValueType_Throws()
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(
                () => new Comparison("c", "identifier", ComparisonOperator.Equal, Guid.NewGuid()));

            Assert.Equal(Value, exception.ParamName);
            Assert.Contains("Guid", exception.Message, StringComparison.Ordinal);
        }
    }
}
