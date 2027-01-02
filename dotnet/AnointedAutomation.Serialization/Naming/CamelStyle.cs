// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//
// The ONE home for member-name casing rules. The System.Text.Json casing convention, the Mongo hybrid
// element-name convention and the Mongo snake_case convention all delegate here, so the JSON wire and the
// database follow the same rule by construction.

using System;
using System.Linq;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json;

namespace AnointedAutomation.Serialization.Naming
{
    /// <summary>How the camelCase half of the hybrid rule lower-cases a name.</summary>
    public enum CamelStyle
    {
        /// <summary>Lower-case the first character only ("URLValue" -> "uRLValue"). The Mongo convention uses this.</summary>
        FirstChar = 0,

        /// <summary>System.Text.Json's acronym-aware camel case ("URLValue" -> "urlValue"). The JSON wire uses this.</summary>
        SystemTextJson = 1,
    }
}
