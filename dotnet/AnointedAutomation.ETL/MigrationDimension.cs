// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AnointedAutomation.DataMapper;
using AnointedAutomation.GraphTheory;

namespace AnointedAutomation.ETL
{

    /// <summary>A schema dimension the validator reports on.</summary>
    public enum MigrationDimension
    {
        /// <summary>The dimension was not declared.</summary>
        Unknown = 0,
        /// <summary>Type conversion.</summary>
        TypeConversion = 1,
        /// <summary>Decimal precision and scale.</summary>
        DecimalPrecision = 2,
        /// <summary>Null, missing and empty values.</summary>
        Nullability = 3,
        /// <summary>Array and nested JSON shape.</summary>
        ArrayShape = 4,
        /// <summary>Source-to-target key crosswalk.</summary>
        KeyCrosswalk = 5,
        /// <summary>Reference order and cycles.</summary>
        ReferenceCycle = 6,
        /// <summary>Provider constraints.</summary>
        Constraints = 7,
        /// <summary>Provider capabilities.</summary>
        Capabilities = 8,
        /// <summary>Unmapped target fields.</summary>
        DroppedField = 9,
        /// <summary>The plan contract version.</summary>
        PlanVersion = 10,
        /// <summary>Mapping declarations.</summary>
        Mapping = 11,
        /// <summary>Declared time zones of datetime fields.</summary>
        TimeZone = 12
    }
}
