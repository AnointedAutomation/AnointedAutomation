// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace AnointedAutomation.ETL
{

    /// <summary>The kind of a declared schema constraint.</summary>
    public enum ConstraintKind
    {
        /// <summary>The kind was not declared.</summary>
        Unknown = 0,
        /// <summary>Primary key.</summary>
        PrimaryKey = 1,
        /// <summary>Foreign key.</summary>
        ForeignKey = 2,
        /// <summary>Unique values.</summary>
        Unique = 3,
        /// <summary>Value must not be null.</summary>
        NotNull = 4,
        /// <summary>Provider rule; the detail text is kept and never evaluated.</summary>
        Check = 5
    }
}
