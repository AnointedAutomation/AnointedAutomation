// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for the catalog queries by foundation, evidence and real-world analog.
    /// </summary>
    public class AlgorithmCatalogQueryTests
    {
        /// <summary>
        /// Proves that the evidence query returns only algorithms at that level and that every catalog entry is
        /// reachable by its own evidence.
        /// </summary>
        [Fact]
        public void Catalog_FindByEvidence_FiltersAndCoversEveryEntry()
        {
            foreach (Evidence evidence in Enum.GetValues<Evidence>())
            {
                IReadOnlyList<AlgorithmInfo> found = AlgorithmCatalog.FindByEvidence(evidence);
                Assert.All(found, info => Assert.Equal(evidence, info.Evidence));
            }

            Assert.Equal(
                AlgorithmCatalog.All.Count,
                Enum.GetValues<Evidence>().Sum(evidence => AlgorithmCatalog.FindByEvidence(evidence).Count));
            Assert.Contains(AlgorithmCatalog.FindByEvidence(Evidence.Proven), info => string.Equals(info.Name, "lerp", StringComparison.Ordinal));
            Assert.Contains(AlgorithmCatalog.FindByEvidence(Evidence.DesignTool), info => string.Equals(info.Name, "find-then-refute", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves that an undefined evidence value is refused instead of returning an empty or wrong list.
        /// </summary>
        [Fact]
        public void Catalog_FindByEvidence_UndefinedValue_Throws()
        {
            Assert.Throws<ArgumentException>(() => AlgorithmCatalog.FindByEvidence((Evidence)99));
        }

        /// <summary>
        /// Proves that the foundation query returns only algorithms that name that theory id.
        /// </summary>
        [Fact]
        public void Catalog_FindByFoundation_Filters()
        {
            IReadOnlyList<AlgorithmInfo> linear = AlgorithmCatalog.FindByFoundation("linear-interpolation");
            Assert.Contains(linear, info => string.Equals(info.Name, "lerp", StringComparison.Ordinal));
            Assert.Contains(linear, info => string.Equals(info.Name, "inverse-lerp", StringComparison.Ordinal));
            Assert.All(linear, info => Assert.Equal("linear-interpolation", info.Foundation));
            Assert.Empty(AlgorithmCatalog.FindByFoundation("no-such-theory"));
            Assert.Throws<ArgumentException>(() => AlgorithmCatalog.FindByFoundation(" "));
        }

        /// <summary>
        /// Proves that the real-world analog query returns only algorithms with that exact analog.
        /// </summary>
        [Fact]
        public void Catalog_FindByRealWorldAnalog_Filters()
        {
            IReadOnlyList<AlgorithmInfo> clocks = AlgorithmCatalog.FindByRealWorldAnalog("clock arithmetic");
            Assert.Contains(clocks, info => string.Equals(info.Name, "wrap-add", StringComparison.Ordinal));
            Assert.Contains(clocks, info => string.Equals(info.Name, "wrap-distance", StringComparison.Ordinal));
            Assert.All(clocks, info => Assert.Equal("clock arithmetic", info.RealWorldAnalog));

            Assert.Empty(AlgorithmCatalog.FindByRealWorldAnalog("no such analog"));
            Assert.Throws<ArgumentException>(() => AlgorithmCatalog.FindByRealWorldAnalog(" "));
        }
    }
}
