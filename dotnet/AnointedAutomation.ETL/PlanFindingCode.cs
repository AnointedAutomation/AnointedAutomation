// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AnointedAutomation.DataMapper;
using AnointedAutomation.GraphTheory;

namespace AnointedAutomation.ETL
{

    /// <summary>What a validation finding is about.</summary>
    public enum PlanFindingCode
    {
        /// <summary>The code was not declared.</summary>
        Unknown = 0,
        /// <summary>The plan version is not the one this validator supports.</summary>
        UnsupportedPlanVersion = 1,
        /// <summary>The source object named by the plan is absent from the source profile.</summary>
        UnknownSourceObject = 2,
        /// <summary>The target object named by the plan is absent from the target profile.</summary>
        UnknownTargetObject = 3,
        /// <summary>A mapping names a source field that the source object does not declare.</summary>
        UnknownSourceField = 4,
        /// <summary>A mapping names a target field that the target object does not declare.</summary>
        UnknownTargetField = 5,
        /// <summary>Two mappings write the same target path.</summary>
        DuplicateTargetPath = 6,
        /// <summary>A target field has no mapping.</summary>
        DroppedTargetField = 7,
        /// <summary>The type change loses precision or range without a converter.</summary>
        LossyTypeConversion = 8,
        /// <summary>The type change needs an explicit converter.</summary>
        UnsupportedTypeConversion = 9,
        /// <summary>The type change uses an explicit converter.</summary>
        TypeConversionByConverter = 10,
        /// <summary>The source may be null or absent and the target field is not nullable.</summary>
        NullIntoRequired = 11,
        /// <summary>The target decimal scale is smaller than the source decimal scale.</summary>
        DecimalScaleLoss = 12,
        /// <summary>The target decimal precision is smaller than the source range.</summary>
        DecimalPrecisionLoss = 13,
        /// <summary>The target length bound may cut a source value.</summary>
        NarrowedMaxLength = 14,
        /// <summary>The source and target disagree on whether a field holds a list.</summary>
        ArrayShapeMismatch = 15,
        /// <summary>The source key does not map to the target key.</summary>
        MissingKeyCrosswalk = 16,
        /// <summary>A mapping writes the target key while the target generates its key.</summary>
        UnexpectedKeyMapping = 17,
        /// <summary>A referencing field has no mapping.</summary>
        UnmappedReferenceField = 18,
        /// <summary>A reference names an object or field the target profile does not declare.</summary>
        UnknownReference = 19,
        /// <summary>The target reference graph has a cycle.</summary>
        ReferenceCycle = 20,
        /// <summary>The target reference graph has a cycle that needs explicit staging.</summary>
        ReferenceCycleRequiresStaging = 21,
        /// <summary>The provider lacks a capability the plan needs.</summary>
        UnsupportedCapability = 22,
        /// <summary>A provider check constraint is preserved but not evaluated.</summary>
        ConstraintNotEvaluated = 23,
        /// <summary>The source and target declare different time zones for a datetime mapping.</summary>
        TimeZoneConversion = 24,
        /// <summary>The target decimal declares no precision, so whether the source range fits is unknown.</summary>
        DecimalPrecisionUnknown = 25
    }
}
