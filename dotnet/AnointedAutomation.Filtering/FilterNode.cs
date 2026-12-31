// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Filtering
{
    /// <summary>
    /// Base class for all filter tree nodes.
    /// </summary>
    public abstract class FilterNode
    {
        /// <summary>
        /// Initializes a new instance of the FilterNode class.
        /// </summary>
        protected FilterNode()
        {
        }
    }

    /// <summary>
    /// Logical operator for combining filter conditions.
    /// </summary>
    public enum LogicalOperator
    {
        /// <summary>
        /// And.
        /// </summary>
        And = 0,
        /// <summary>
        /// Or.
        /// </summary>
        Or = 1,
    }

    /// <summary>
    /// Filter operator for comparing field values.
    /// </summary>
    public enum FilterOperator
    {
        /// <summary>
        /// Equal.
        /// </summary>
        Equal = 0,
        /// <summary>
        /// NotEqual.
        /// </summary>
        NotEqual = 1,
        /// <summary>
        /// GreaterThan.
        /// </summary>
        GreaterThan = 2,
        /// <summary>
        /// GreaterThanOrEqual.
        /// </summary>
        GreaterThanOrEqual = 3,
        /// <summary>
        /// LessThan.
        /// </summary>
        LessThan = 4,
        /// <summary>
        /// LessThanOrEqual.
        /// </summary>
        LessThanOrEqual = 5,
        /// <summary>
        /// Between.
        /// </summary>
        Between = 6,
        /// <summary>
        /// In.
        /// </summary>
        In = 7,
        /// <summary>
        /// NotIn.
        /// </summary>
        NotIn = 8,
        /// <summary>
        /// Contains.
        /// </summary>
        Contains = 9,
        /// <summary>
        /// StartsWith.
        /// </summary>
        StartsWith = 10,
        /// <summary>
        /// EndsWith.
        /// </summary>
        EndsWith = 11,
        /// <summary>
        /// IsNull.
        /// </summary>
        IsNull = 12,
        /// <summary>
        /// IsNotNull.
        /// </summary>
        IsNotNull = 13,
    }

    /// <summary>
    /// A group of filter nodes combined with a logical operator.
    /// </summary>
    public sealed class FilterGroup : FilterNode
    {
        /// <summary>
        /// Creates a new filter group.
        /// </summary>
        /// <param name="op">The logical operator.</param>
        /// <param name="children">The child filter nodes.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="children"/> == null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="op"/> is not a defined logical operator, or when <paramref name="children"/> contains null entries.</exception>
        public FilterGroup(LogicalOperator op, IReadOnlyList<FilterNode> children)
        {
            if (!Enum.IsDefined(typeof(LogicalOperator), op))
            {
                throw new ArgumentException("Logical operator is not defined.", nameof(op));
            }

            if (children == null)
            {
                throw new ArgumentNullException(nameof(children));
            }

            if (children.Any(child => child == null))
            {
                throw new ArgumentException("Filter group children must not contain null entries.", nameof(children));
            }

            Operator = op;
            Children = children;
        }

        /// <summary>
        /// Gets the logical operator.
        /// </summary>
        /// <summary>
        /// Gets the child filter nodes.
        /// </summary>
        public IReadOnlyList<FilterNode> Children { get; }

        /// <summary>
        /// Gets the logical operator.
        /// </summary>
        public LogicalOperator Operator { get; }
    }

    /// <summary>
    /// A single filter condition comparing a field to values.
    /// </summary>
    public sealed class FilterCondition : FilterNode
    {
        /// <summary>
        /// Creates a new filter condition.
        /// </summary>
        /// <param name="field">The field name.</param>
        /// <param name="op">The filter operator.</param>
        /// <param name="values">The condition values as invariant-culture strings.</param>
        /// <param name="ignoreCase">Whether string comparisons are case-insensitive.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="field"/> or <paramref name="values"/> == null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="field"/> is whitespace, or <paramref name="op"/> is not defined, or <paramref name="values"/> contains null entries.</exception>
        public FilterCondition(string field, FilterOperator op, IReadOnlyList<string> values, bool ignoreCase)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            if (string.IsNullOrWhiteSpace(field))
            {
                throw new ArgumentException("Field name must not be whitespace.", nameof(field));
            }

            if (!Enum.IsDefined(typeof(FilterOperator), op))
            {
                throw new ArgumentException("Filter operator is not defined.", nameof(op));
            }

            if (values == null)
            {
                throw new ArgumentNullException(nameof(values));
            }

            if (values.Any(value => value == null))
            {
                throw new ArgumentException("Condition values must not contain null entries.", nameof(values));
            }

            Field = field;
            Operator = op;
            Values = values;
            IgnoreCase = ignoreCase;
        }

        /// <summary>
        /// Gets the field name.
        /// </summary>
        public string Field { get; }

        /// <summary>
        /// Gets whether string comparisons are case-insensitive.
        /// </summary>
        public bool IgnoreCase { get; }

        /// <summary>
        /// Gets the filter operator.
        /// </summary>
        public FilterOperator Operator { get; }

        /// <summary>
        /// Gets the condition values as invariant-culture strings.
        /// </summary>
        public IReadOnlyList<string> Values { get; }
    }
}