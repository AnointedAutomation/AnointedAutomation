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

    /// <summary>The kind of node in a declarative rule condition.</summary>
    public enum ConditionNodeKind
    {
        /// <summary>The node kind was not specified.</summary>
        Unknown = 0,
        /// <summary>Compare one typed field with a value.</summary>
        Comparison = 1,
        /// <summary>All children must be true.</summary>
        All = 2,
        /// <summary>At least one child must be true.</summary>
        Any = 3,
        /// <summary>Negate one child.</summary>
        Not = 4,
        /// <summary>Test that one field is present and null.</summary>
        NullCheck = 5
    }
}
