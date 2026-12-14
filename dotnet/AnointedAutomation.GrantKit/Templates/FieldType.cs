// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.GrantKit.Templates
{
    /// <summary>What a template field holds.</summary>
    public enum FieldType
    {
        /// <summary>Not determined; a <see cref="TemplateField"/> rejects it.</summary>
        None = 0,

        /// <summary>Free text.</summary>
        Text = 1,

        /// <summary>A number.</summary>
        Number = 2,

        /// <summary>A date.</summary>
        Date = 3,

        /// <summary>A list of values.</summary>
        List = 4,

        /// <summary>A table of rows.</summary>
        Table = 5,
    }
}
