// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace AnointedAutomation.Compliance
{
    internal static class ManifestTypes
    {
        /// <summary>
        /// Tells whether a comma separated foreground service type list contains a type.
        /// </summary>
        /// <param name="types">The declared types.</param>
        /// <param name="wanted">The type to look for.</param>
        /// <returns>True when the type is declared.</returns>
        internal static bool HasType(string types, string wanted)
        {
            if (string.IsNullOrWhiteSpace(types))
            {
                return false;
            }

            return types.Split(',').Any(type => string.Equals(type.Trim(), wanted, StringComparison.OrdinalIgnoreCase));
        }
    }
}
