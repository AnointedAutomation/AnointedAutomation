// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{

    /// <summary>Memory and expansion limits for one transformation run.</summary>
    public sealed class TransformationOptions
    {
        /// <summary>Gets or sets how many rows a working store keeps in memory before it spills to protected local storage.</summary>
        public int MaxInMemoryRows { get; set; } = 10000;

        /// <summary>Gets or sets the maximum number of output rows a lookup expansion may produce.</summary>
        public int MaxExpansionRows { get; set; } = 1000000;

        /// <summary>Gets or sets the maximum number of right rows one left lookup key may match.</summary>
        public int MaxExpansionPerKey { get; set; } = 1000;

        /// <summary>Gets or sets the parent directory of the protected spill directory; null uses the system temp directory.</summary>
        public string? SpillDirectory { get; set; }

        /// <summary>Validates the options and throws a clear error when a limit is out of range.</summary>
        public void Validate()
        {
            if (MaxInMemoryRows < 1)
            {
                throw new TransformationException("MaxInMemoryRows must be at least 1.");
            }

            if (MaxExpansionRows < 1)
            {
                throw new TransformationException("MaxExpansionRows must be at least 1.");
            }

            if (MaxExpansionPerKey < 1)
            {
                throw new TransformationException("MaxExpansionPerKey must be at least 1.");
            }
        }
    }
}
