// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Concepts.Reasoning.Language
{
    /// <summary>
    /// The stable reason a language model reply was rejected. Use it together with the schema
    /// field name and position instead of the raw reply text.
    /// </summary>
    public enum RejectionCode
    {
        /// <summary>The reason is not classified.</summary>
        Unknown = 0,

        /// <summary>The reply is empty or only whitespace.</summary>
        EmptyReply = 1,

        /// <summary>The reply is not valid JSON.</summary>
        MalformedJson = 2,

        /// <summary>A field is missing, extra, repeated or has the wrong JSON kind.</summary>
        WrongFields = 3,

        /// <summary>A value is not one of the allowed choices.</summary>
        InvalidChoice = 4,

        /// <summary>A value is not a valid number.</summary>
        InvalidNumber = 5,

        /// <summary>A required text field is blank.</summary>
        BlankField = 6,

        /// <summary>A Scripture reference does not parse.</summary>
        InvalidReference = 7,

        /// <summary>A number is outside its allowed range.</summary>
        OutOfRange = 8,
    }
}
