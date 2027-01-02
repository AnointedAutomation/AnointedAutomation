// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace AnointedAutomation.GrantKit.Bank
{
    /// <summary>Where one JSON property name sits in the text, so an error can name its line and column.</summary>
    internal readonly struct JsonSpot
    {
        internal JsonSpot(int line, int column)
        {
            this.line = line;
            this.column = column;
        }

        /// <summary>The one-based column of the property name.</summary>
        internal int column { get; }

        /// <summary>The one-based line of the property name.</summary>
        internal int line { get; }
    }
}
