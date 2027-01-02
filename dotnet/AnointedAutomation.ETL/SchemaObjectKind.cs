// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace AnointedAutomation.ETL
{
    /// <summary>The shape a schema object has in its provider.</summary>
    public enum SchemaObjectKind
    {
        /// <summary>The kind was not declared.</summary>
        Unknown = 0,
        /// <summary>A relational table.</summary>
        Table = 1,
        /// <summary>A document collection.</summary>
        Collection = 2
    }
}
