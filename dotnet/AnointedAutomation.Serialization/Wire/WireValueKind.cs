// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Serialization.Wire
{
    /// <summary>
    /// The casing class of a raw JSON key, decided from the JSON kind of its value (the Anointed hybrid rule:
    /// reference types PascalCase, value types camelCase).
    /// </summary>
    public enum WireValueKind
    {
        /// <summary>Object, array, non-date string or null: the key is PascalCase.</summary>
        Reference = 0,

        /// <summary>Number, true/false or an ISO-8601 date string: the key is camelCase.</summary>
        Value = 1,
    }
}
