// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.RulesEngine
{
    /// <summary>
    /// Compares one fact with one value: equality, inequality or ordering. The supported value types are <c>string</c>,
    /// <c>bool</c>, <c>long</c>, <c>decimal</c> and <see cref="DateTimeOffset"/>; an <c>int</c> value is widened to
    /// <c>long</c>. A <c>double</c> or <c>float</c> value, any other type and an ordering operator on a <c>bool</c> are
    /// refused at construction, so a bad expression is a programming error and never a fact problem.
    /// </summary>
    public sealed class Comparison : RuleExpression
    {
        /// <summary>
        /// Creates a comparison of a fact with a value.
        /// </summary>
        /// <param name="id">The expression id, unique within the rule that contains this comparison.</param>
        /// <param name="factName">The name of the fact to read. Must not be null.</param>
        /// <param name="op">The comparison to apply. Must be a defined <see cref="ComparisonOperator"/>.</param>
        /// <param name="value">The value to compare the fact with. Must not be null, must be a supported type, and an
        /// ordering operator requires an ordered type.</param>
        /// <exception cref="ArgumentNullException"><paramref name="id"/>, <paramref name="factName"/> or
        /// <paramref name="value"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="id"/> is empty, <paramref name="op"/> is not a defined
        /// <see cref="ComparisonOperator"/>, <paramref name="value"/> is a <c>double</c>, a <c>float</c> or another
        /// unsupported type, or <paramref name="op"/> orders a <c>bool</c>.</exception>
        public Comparison(string id, string factName, ComparisonOperator op, object value)
            : base(id)
        {
            if (factName == null)
            {
                throw new ArgumentNullException(nameof(factName));
            }

            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            ValidateOperator(op);
            object normalized = NormalizeValue(value);
            ValidateOrdering(op, normalized.GetType());

            FactName = factName;
            Operator = op;
            Value = normalized;
        }

        /// <summary>Gets the name of the fact this comparison reads.</summary>
        public string FactName { get; }

        /// <summary>Gets the comparison this expression applies to the fact and the value.</summary>
        public ComparisonOperator Operator { get; }

        /// <summary>
        /// Gets the value to compare the fact with. An <c>int</c> value is stored as the <c>long</c> it was widened to.
        /// </summary>
        public object Value { get; }

        /// <summary>
        /// Reports whether an operator orders two values.
        /// </summary>
        /// <param name="op">The operator to classify.</param>
        /// <returns>True for LessThan, LessThanOrEqual, GreaterThan and GreaterThanOrEqual; otherwise false.</returns>
        private static bool IsOrdering(ComparisonOperator op)
        {
            return op == ComparisonOperator.LessThan
                || op == ComparisonOperator.LessThanOrEqual
                || op == ComparisonOperator.GreaterThan
                || op == ComparisonOperator.GreaterThanOrEqual;
        }

        /// <summary>
        /// Checks that the value is a supported type and widens an int to long.
        /// </summary>
        /// <param name="value">The value to normalize.</param>
        /// <returns>The normalized value.</returns>
        /// <exception cref="ArgumentException">The type is double, float or unsupported.</exception>
        private static object NormalizeValue(object value)
        {
            Type valueType = value.GetType();
            if (valueType == typeof(int))
            {
                return (long)(int)value;
            }

            if (valueType == typeof(double) || valueType == typeof(float))
            {
                throw new ArgumentException(
                    "A comparison value of type double or float is not supported; use decimal for fractional numbers.",
                    nameof(value));
            }

            if (valueType != typeof(string)
                && valueType != typeof(bool)
                && valueType != typeof(long)
                && valueType != typeof(decimal)
                && valueType != typeof(DateTimeOffset))
            {
                throw new ArgumentException(
                    "A comparison value of type " + valueType.Name + " is not supported. Supported types are string, "
                    + "bool, long, decimal and DateTimeOffset; int is widened to long.",
                    nameof(value));
            }

            return value;
        }

        /// <summary>
        /// Checks that the operator is a defined <see cref="ComparisonOperator"/> value.
        /// </summary>
        /// <param name="op">The operator to check.</param>
        private static void ValidateOperator(ComparisonOperator op)
        {
            if (!Enum.IsDefined(op))
            {
                throw new ArgumentException(
                    "The operator " + op + " is not a defined ComparisonOperator.",
                    nameof(op));
            }
        }

        /// <summary>
        /// Checks that an ordering operator does not apply to a bool value.
        /// </summary>
        /// <param name="op">The operator to check.</param>
        /// <param name="valueType">The value's runtime type.</param>
        private static void ValidateOrdering(ComparisonOperator op, Type valueType)
        {
            if (IsOrdering(op) && valueType == typeof(bool))
            {
                throw new ArgumentException(
                    "The operator " + op + " orders values, and a bool has no order; use Equal or NotEqual on a bool.",
                    nameof(op));
            }
        }
    }
}
