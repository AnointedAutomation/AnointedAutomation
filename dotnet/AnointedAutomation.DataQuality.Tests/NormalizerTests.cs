// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.DataQuality;
using AnointedAutomation.Logging;
using Xunit;

namespace AnointedAutomation.DataQuality.Tests
{
    /// <summary>
    /// Tests for the built-in normalizers and the per-field normalization plan they run in.
    /// </summary>
    public class NormalizerTests
    {

        /// <summary>
        /// Every constructor rejects its invalid definitions with the documented exception.
        /// </summary>
        [Fact]
        public void Normalizers_InvalidDefinitions_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new NormalizationPlan(null!));
            Assert.Throws<ArgumentException>(() => new NormalizationPlan(
                new Dictionary<string, IReadOnlyList<INormalizer>>
                {
                    ["name"] = null!,
                }));
            Assert.Throws<ArgumentException>(() => new NormalizationPlan(
                new Dictionary<string, IReadOnlyList<INormalizer>>
                {
                    ["name"] = new INormalizer[] { null! },
                }));
            Assert.Throws<ArgumentException>(() => new NormalizationPlan(
                new Dictionary<string, IReadOnlyList<INormalizer>>
                {
                    [" "] = new INormalizer[] { new TrimNormalizer() },
                }));
            Assert.Throws<ArgumentNullException>(() => new NormalizationPlan(
                new Dictionary<string, IReadOnlyList<INormalizer>>()).Normalize(null!, "value"));
            Assert.Throws<ArgumentException>(() => new CaseNormalizer(CaseMode.Unknown));
        }

        /// <summary>
        /// The normalizer names and case mode names match their documented values.
        /// </summary>
        [Fact]
        public void Normalizers_NamesMatchContract()
        {
            Assert.Equal("trim", new TrimNormalizer().Name);
            Assert.Equal("whitespace-collapse", new WhitespaceCollapseNormalizer().Name);
            Assert.Equal("upper", new CaseNormalizer(CaseMode.Upper).Name);
            Assert.Equal("lower", new CaseNormalizer(CaseMode.Lower).Name);
        }

        /// <summary>
        /// A field with no normalizers keeps its value unchanged.
        /// </summary>
        [Fact]
        public void Normalize_FieldWithoutNormalizers_KeepsValue()
        {
            NormalizationPlan plan = new NormalizationPlan(
                new Dictionary<string, IReadOnlyList<INormalizer>>
                {
                    ["name"] = new INormalizer[] { new TrimNormalizer() },
                });

            Assert.Equal("  untouched  ", plan.Normalize("note", "  untouched  "));
        }
        /// <summary>
        /// A null value stays null through every normalizer and through the plan.
        /// </summary>
        [Fact]
        public void Normalize_NullStaysNull()
        {
            NormalizationPlan plan = new NormalizationPlan(
                new Dictionary<string, IReadOnlyList<INormalizer>>
                {
                    ["name"] = new INormalizer[]
                    {
                        new TrimNormalizer(),
                        new CaseNormalizer(CaseMode.Upper),
                        new WhitespaceCollapseNormalizer(),
                    },
                });

            Assert.Null(plan.Normalize("name", null));
        }

        /// <summary>
        /// Trimming then collapsing whitespace then lower-casing normalizes mixed input to one lowercase word stream.
        /// </summary>
        [Fact]
        public void Normalize_TrimsCollapsesAndLowerCases()
        {
            NormalizationPlan plan = new NormalizationPlan(
                new Dictionary<string, IReadOnlyList<INormalizer>>
                {
                    ["name"] = new INormalizer[]
                    {
                        new TrimNormalizer(),
                        new CaseNormalizer(CaseMode.Lower),
                        new WhitespaceCollapseNormalizer(),
                    },
                });

            string? normalized = plan.Normalize("name", "  Too   Much   Space  ");

            Assert.Equal("too much space", normalized);
        }
    }
}
