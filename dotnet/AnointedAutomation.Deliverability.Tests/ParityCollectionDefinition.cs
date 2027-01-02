// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dns;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>
    /// Marks the parity tests as a collection that never runs next to another one, because they read the
    /// process-wide resolver construction counter.
    /// </summary>
    [CollectionDefinition(ParityCollectionDefinition.Name, DisableParallelization = true)]
    public static class ParityCollectionDefinition
    {
        /// <summary>The collection name.</summary>
        public const string Name = "Deliverability parity fixtures";
    }
}
