// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.Foundations.Tests
{
    /// <summary>
    /// Unit tests for the grounding ledger: an assumption is grounded when it links to known
    /// theories and its domain is covered, contradicted when its domain is outside the linked
    /// theories, and ungrounded when it links to no known theory.
    /// </summary>
    public class GroundingLedgerTests
    {
        /// <summary>
        /// Proves that an assumption is refused without an id or statement, without theory ids,
        /// or with a white-space domain or theory id.
        /// </summary>
        [Fact]
        public void Assumption_InvalidInput_Throws()
        {
            Assert.Throws<ArgumentException>(() => new Assumption(" ", "Statement.", new string[0]));
            Assert.Throws<ArgumentException>(() => new Assumption("id", " ", new string[0]));
            Assert.Throws<ArgumentNullException>(() => new Assumption("id", "Statement.", null!));
            Assert.Throws<ArgumentException>(() => new Assumption(
                "id",
                "Statement.",
                new string[] { " " }));
            Assert.Throws<ArgumentException>(() => new Assumption(
                "id",
                "Statement.",
                new string[0],
                " "));
        }

        /// <summary>
        /// Proves that a domain outside every linked theory is contradicted.
        /// </summary>
        [Fact]
        public void Ground_DomainOutsideLinkedTheories_IsContradicted()
        {
            GroundingLedger ledger = new GroundingLedger();
            Assumption assumption = new Assumption(
                "economics-assumption",
                "An assumption about price.",
                new string[] { "keplers-laws-newtonian-gravity" },
                "economics");
            Grounding grounding = ledger.Ground(assumption);
            Assert.Equal(GroundingVerdict.Contradicted, grounding.Verdict);
            Assert.Contains(grounding.Derivation, step => step.Contains("outside every linked theory's domain"));
        }

        /// <summary>
        /// Proves that an assumption linked to a known theory and a covered domain is grounded.
        /// </summary>
        [Fact]
        public void Ground_KnownTheoryAndCoveredDomain_IsGrounded()
        {
            GroundingLedger ledger = new GroundingLedger();
            Assumption assumption = new Assumption(
                "two-body-gravity",
                "Two body systems are governed by the Newtonian gravity theory.",
                new string[] { "keplers-laws-newtonian-gravity" },
                "physics");
            Grounding grounding = ledger.Ground(assumption);
            Assert.Equal(GroundingVerdict.Grounded, grounding.Verdict);
            Assert.Contains(grounding.Derivation, step => step.Contains("keplers-laws-newtonian-gravity"));
        }

        /// <summary>
        /// Proves that a sub-domain of a linked theory's domain is covered.
        /// </summary>
        [Fact]
        public void Ground_SubDomainOfLinkedTheory_IsGrounded()
        {
            GroundingLedger ledger = new GroundingLedger();
            Assumption assumption = new Assumption(
                "two-body",
                "Two body systems are planar.",
                new string[] { "keplers-laws-newtonian-gravity" },
                "physics.two-body");
            Assert.Equal(GroundingVerdict.Grounded, ledger.Ground(assumption).Verdict);
        }

        /// <summary>
        /// Proves that an unknown theory id makes the assumption ungrounded.
        /// </summary>
        [Fact]
        public void Ground_UnknownTheoryId_IsUngrounded()
        {
            GroundingLedger ledger = new GroundingLedger();
            Assumption assumption = new Assumption(
                "unknown-link",
                "An assumption that links to nothing known.",
                new string[] { "no-such-theory" });
            Grounding grounding = ledger.Ground(assumption);
            Assert.Equal(GroundingVerdict.Ungrounded, grounding.Verdict);
            Assert.Contains(grounding.Derivation, step => step.Contains("no-such-theory"));
        }

        /// <summary>
        /// Proves that an assumption without theory links is ungrounded.
        /// </summary>
        [Fact]
        public void Ground_WithoutTheoryLinks_IsUngrounded()
        {
            GroundingLedger ledger = new GroundingLedger();
            Assumption assumption = new Assumption(
                "unlinked",
                "An assumption with no link.",
                new string[0]);
            Grounding grounding = ledger.Ground(assumption);
            Assert.Equal(GroundingVerdict.Ungrounded, grounding.Verdict);
            Assert.Contains(grounding.Derivation, step => step.Contains("links to no theory"));
        }
    }
}
