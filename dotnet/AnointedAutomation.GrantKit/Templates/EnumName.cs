// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace AnointedAutomation.GrantKit.Templates
{

    /// <summary>Writes enum values as stable lower-case JSON names.</summary>
    internal static class EnumName
    {
        /// <summary>Writes a field type as its lower-case name.</summary>
        /// <param name="value">The value to write.</param>
        /// <returns>The lower-case name.</returns>
        internal static string Of(FieldType value)
        {
            return value.ToString().ToLowerInvariant();
        }

        /// <summary>Writes a limit unit as its lower-case name.</summary>
        /// <param name="value">The value to write.</param>
        /// <returns>The lower-case name.</returns>
        internal static string Of(LimitUnit value)
        {
            return value.ToString().ToLowerInvariant();
        }
    }
}
