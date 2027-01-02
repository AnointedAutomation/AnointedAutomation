// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using AnointedAutomation.DataMapper;

namespace AnointedAutomation.ETL
{
    /// <summary>Declared target field type for explicit validation.</summary>
    public enum FieldType
    {
        /// <summary>The type was not specified.</summary>
        Unknown = 0,
        /// <summary>Text.</summary>
        String = 1,
        /// <summary>Whole number.</summary>
        Integer = 2,
        /// <summary>Decimal number with explicit precision/scale.</summary>
        Decimal = 3,
        /// <summary>Boolean.</summary>
        Boolean = 4,
        /// <summary>UTC timestamp.</summary>
        DateTimeUtc = 5,
        /// <summary>Binary bytes (base64 in JSON).</summary>
        Binary = 6,
        /// <summary>JSON array/object value.</summary>
        Json = 7
    }
}
