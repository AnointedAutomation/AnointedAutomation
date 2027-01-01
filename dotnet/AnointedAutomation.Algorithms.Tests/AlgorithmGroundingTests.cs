// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using System.Reflection;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Proves that every algorithm carries grounding metadata and that the catalog exposes it and can query it.
    /// </summary>
    public class AlgorithmGroundingTests
    {
        /// <summary>
        /// Proves that AlgorithmInfo exposes the same grounding metadata as the attribute.
        /// </summary>
        [Fact]
        public void AlgorithmInfo_ExposesGroundingMetadata()
        {
            Assert.True(AlgorithmCatalog.TryFind("wrap-add", out var info));
            Assert.NotNull(info);
            Assert.Equal("modular-arithmetic", info.Foundation);
            Assert.Equal("clock arithmetic", info.RealWorldAnalog);
            Assert.Equal(Evidence.Proven, info.Evidence);
            Assert.Contains("Rosen", info.Source);
            Assert.False(string.IsNullOrWhiteSpace(info.Boundary));
        }

        /// <summary>
        /// Proves that a blank foundation, source or boundary is refused where the attribute is written.
        /// </summary>
        [Fact]
        public void Attribute_RequiresFoundationSourceAndBoundary()
        {
            Assert.Throws<ArgumentException>(() => new AlgorithmAttribute("sample", "Pattern.", "value (long)", "long", "sample 1 => 1", " ", "source", "boundary", Evidence.Proven));
            Assert.Throws<ArgumentException>(() => new AlgorithmAttribute("sample", "Pattern.", "value (long)", "long", "sample 1 => 1", "foundation", " ", "boundary", Evidence.Proven));
            Assert.Throws<ArgumentException>(() => new AlgorithmAttribute("sample", "Pattern.", "value (long)", "long", "sample 1 => 1", "foundation", "source", " ", Evidence.Proven));
            Assert.Throws<ArgumentException>(() => new AlgorithmAttribute("sample", "Pattern.", "value (long)", "long", "sample 1 => 1", "foundation", "source", "boundary", (Evidence)99));
        }

        /// <summary>
        /// Proves that every [Algorithm] Foundation names a theory in the Foundations catalog.
        /// </summary>
        [Fact]
        public void EveryAlgorithm_FoundationExistsInTheTheoryCatalog()
        {
            foreach (var algorithm in AlgorithmCatalog.All)
            {
                Assert.True(Foundations.TheoryCatalog.TryFind(algorithm.Foundation, out var theory), algorithm.Name + " names unknown theory " + algorithm.Foundation);
                Assert.NotNull(theory);
            }
        }

        /// <summary>
        /// Proves that every public method with [Algorithm] has non-empty Foundation, Source and Boundary and a defined Evidence value.
        /// </summary>
        [Fact]
        public void EveryAlgorithm_HasFoundationSourceBoundaryAndEvidence()
        {
            var methods = typeof(AlgorithmCatalog).Assembly
                .GetTypes()
                .SelectMany(type => type.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly))
                .Where(method => method.GetCustomAttribute<AlgorithmAttribute>() != null)
                .ToArray();

            Assert.NotEmpty(methods);
            foreach (var method in methods)
            {
                var attribute = method.GetCustomAttribute<AlgorithmAttribute>();
                Assert.NotNull(attribute);
                Assert.False(string.IsNullOrWhiteSpace(attribute.Foundation), method.Name + " has no foundation.");
                Assert.False(string.IsNullOrWhiteSpace(attribute.Source), method.Name + " has no source.");
                Assert.False(string.IsNullOrWhiteSpace(attribute.Boundary), method.Name + " has no boundary.");
                Assert.True(System.Enum.IsDefined(typeof(Algorithms.Evidence), attribute.Evidence), method.Name + " has undefined evidence.");
            }
        }
    }
}
