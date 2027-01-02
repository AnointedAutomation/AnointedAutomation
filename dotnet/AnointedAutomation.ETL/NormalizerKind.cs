// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using AnointedAutomation.RulesEngine;

namespace AnointedAutomation.ETL
{

    /// <summary>A text normalizer the recipe can declare; each maps to a normalizer in AnointedAutomation.DataQuality.</summary>
    public enum NormalizerKind
    {
        /// <summary>The normalizer was not specified.</summary>
        Unknown = 0,
        /// <summary>Trim leading and trailing whitespace.</summary>
        Trim = 1,
        /// <summary>Change letters to upper case with the invariant culture.</summary>
        Upper = 2,
        /// <summary>Change letters to lower case with the invariant culture.</summary>
        Lower = 3,
        /// <summary>Trim and collapse internal whitespace runs to one space.</summary>
        WhitespaceCollapse = 4
    }
}
