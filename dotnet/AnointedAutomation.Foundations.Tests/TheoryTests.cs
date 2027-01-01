// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.Foundations.Tests
{
    /// <summary>
    /// Unit tests for the Theory record: every required text is checked, and the optional
    /// obligation fields are kept when present.
    /// </summary>
    public class TheoryTests
    {
        /// <summary>
        /// Proves that a complete theory keeps every field and the evidence value.
        /// </summary>
        [Fact]
        public void Theory_Complete_KeepsFields()
        {
            Theory theory = new Theory(
                "sample-theory",
                "Sample theory",
                "A sample statement.",
                "sample",
                new string[] { "https://example.com/source" },
                "The theory stops when X.",
                "An observation that violates the statement.",
                Evidence.Proven,
                "The obligation.",
                "Never.");
            Assert.Equal("sample-theory", theory.Id);
            Assert.Equal("Sample theory", theory.Name);
            Assert.Equal("A sample statement.", theory.Statement);
            Assert.Equal("sample", theory.Domain);
            Assert.Equal(new string[] { "https://example.com/source" }, theory.Sources);
            Assert.Equal("The theory stops when X.", theory.BoundaryConditions);
            Assert.Equal("An observation that violates the statement.", theory.Falsifier);
            Assert.Equal(Evidence.Proven, theory.Evidence);
            Assert.Equal("The obligation.", theory.Obligation);
            Assert.Equal("Never.", theory.NotApplicableWhen);
        }

        /// <summary>
        /// Proves that a theory without a boundary condition or a falsifier is refused.
        /// </summary>
        [Fact]
        public void Theory_WithoutBoundaryOrFalsifier_Throws()
        {
            Assert.Throws<ArgumentException>(() => new Theory(
                "sample-theory",
                "Sample theory",
                "A sample statement.",
                "sample",
                new string[] { "https://example.com/source" },
                " ",
                "An observation that violates the statement.",
                Evidence.Proven));
            Assert.Throws<ArgumentException>(() => new Theory(
                "sample-theory",
                "Sample theory",
                "A sample statement.",
                "sample",
                new string[] { "https://example.com/source" },
                "The boundary.",
                " ",
                Evidence.Proven));
        }

        /// <summary>
        /// Proves that a theory without sources is refused.
        /// </summary>
        [Fact]
        public void Theory_WithoutSources_Throws()
        {
            Assert.Throws<ArgumentException>(() => new Theory(
                "sample-theory",
                "Sample theory",
                "A sample statement.",
                "sample",
                new string[0],
                "The theory stops when X.",
                "An observation that violates the statement.",
                Evidence.Proven));
            Assert.Throws<ArgumentException>(() => new Theory(
                "sample-theory",
                "Sample theory",
                "A sample statement.",
                "sample",
                null!,
                "The theory stops when X.",
                "An observation that violates the statement.",
                Evidence.Proven));
        }

        /// <summary>
        /// Proves that a theory with an undefined evidence value is refused.
        /// </summary>
        [Fact]
        public void Theory_WithUndefinedEvidence_Throws()
        {
            Evidence undefined = (Evidence)99;
            Assert.Throws<ArgumentException>(() => new Theory(
                "sample-theory",
                "Sample theory",
                "A sample statement.",
                "sample",
                new string[] { "https://example.com/source" },
                "The boundary.",
                "An observation that violates the statement.",
                undefined));
        }
    }
}
