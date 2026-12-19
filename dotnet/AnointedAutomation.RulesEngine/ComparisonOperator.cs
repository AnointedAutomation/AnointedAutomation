// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.RulesEngine
{
    /// <summary>
    /// The comparison a <see cref="Comparison"/> applies to a fact and a value. Strings compare ordinal, numbers and
    /// instants compare by value, and an ordering operator on a <c>bool</c> is refused at construction because true and
    /// false have no order.
    /// </summary>
    public enum ComparisonOperator
    {
        /// <summary>The fact equals the value.</summary>
        Equal,

        /// <summary>The fact differs from the value.</summary>
        NotEqual,

        /// <summary>The fact sorts before the value.</summary>
        LessThan,

        /// <summary>The fact sorts before or equal to the value.</summary>
        LessThanOrEqual,

        /// <summary>The fact sorts after the value.</summary>
        GreaterThan,

        /// <summary>The fact sorts after or equal to the value.</summary>
        GreaterThanOrEqual,
    }
}
