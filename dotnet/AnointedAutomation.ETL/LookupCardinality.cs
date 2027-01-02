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

    /// <summary>The declared relationship between the left and right lookup keys.</summary>
    public enum LookupCardinality
    {
        /// <summary>The cardinality was not specified.</summary>
        Unknown = 0,
        /// <summary>One left key matches at most one right row; duplicate right keys are reported as ambiguous.</summary>
        OneToOne = 1,
        /// <summary>One left key may match several right rows; the expansion budget bounds the result.</summary>
        OneToMany = 2,
        /// <summary>Several left rows and several right rows may share a key; the expansion budget bounds the result.</summary>
        ManyToMany = 3
    }
}
