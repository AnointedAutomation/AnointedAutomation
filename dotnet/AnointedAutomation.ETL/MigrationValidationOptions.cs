// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AnointedAutomation.DataMapper;
using AnointedAutomation.GraphTheory;

namespace AnointedAutomation.ETL
{

    /// <summary>Explicit operator choices for plan validation. Nothing is defaulted.</summary>
    public sealed class MigrationValidationOptions
    {
        /// <summary>Creates validation options.</summary>
        /// <param name="droppedFields">How unmapped target fields are treated.</param>
        /// <param name="cycles">How reference cycles are treated.</param>
        /// <param name="keyMapping">How the target key is produced.</param>
        public MigrationValidationOptions(DroppedFieldPolicy droppedFields, ReferenceCyclePolicy cycles, KeyMappingPolicy keyMapping)
        {
            if (droppedFields == DroppedFieldPolicy.Unknown) { throw new ArgumentException("The dropped field policy must be specified.", nameof(droppedFields)); }
            if (cycles == ReferenceCyclePolicy.Unknown) { throw new ArgumentException("The reference cycle policy must be specified.", nameof(cycles)); }
            if (keyMapping == KeyMappingPolicy.Unknown) { throw new ArgumentException("The key mapping policy must be specified.", nameof(keyMapping)); }
            DroppedFields = droppedFields;
            Cycles = cycles;
            KeyMapping = keyMapping;
        }

        /// <summary>Gets how reference cycles are treated.</summary>
        public ReferenceCyclePolicy Cycles { get; }

        /// <summary>Gets how unmapped target fields are treated.</summary>
        public DroppedFieldPolicy DroppedFields { get; }

        /// <summary>Gets how the target key is produced.</summary>
        public KeyMappingPolicy KeyMapping { get; }
    }
}
