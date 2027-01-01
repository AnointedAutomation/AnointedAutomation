// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using AnointedAutomation.Foundations;
using Xunit;

namespace AnointedAutomation.Foundations.Tests.Claims
{
    /// <summary>
    /// Proves that the claim ledger is domain-neutral: the same epistemology works for any claim, foundation and
    /// proposition types, and records peer tensions without letting them change a verdict.
    /// </summary>
    public class ClaimLedgerTests
    {
        /// <summary>
        /// Proves that a collision with a peer records a tension but does not change either verdict.
        /// </summary>
        [Fact]
        public void Admit_RecordsPeerTension_WithoutChangingVerdict()
        {
            var proposition = new TestProposition("Shared", true);
            var neutral = new TestFoundation(
                "Neutral",
                0.8,
                false,
                Array.Empty<TestProposition>(),
                Array.Empty<TestProposition>());
            var ledger = new ClaimLedger<TestClaim, TestFoundation, TestProposition>(
                new[] { neutral });
            var first = new TestClaim(
                "asserts the shared proposition",
                "source-one",
                0.5,
                new[] { proposition },
                Array.Empty<TestProposition>());
            var second = new TestClaim(
                "denies the shared proposition",
                "source-two",
                0.5,
                Array.Empty<TestProposition>(),
                new[] { proposition });

            ledger.Admit(first);
            Examination<TestClaim, TestProposition> secondExamination = ledger.Admit(second);

            Assert.Equal(ClaimVerdict.Undetermined, ledger.Examine(first).Verdict);
            Assert.Equal(ClaimVerdict.Undetermined, secondExamination.Verdict);
            Assert.Single(ledger.Tensions);
            Assert.Same(first, ledger.Tensions[0].First);
            Assert.Same(second, ledger.Tensions[0].Second);
            Assert.Same(proposition, ledger.Tensions[0].Proposition);
        }

        /// <summary>
        /// Proves that claims about a proposition and claims from a source are queryable in admission order.
        /// </summary>
        [Fact]
        public void ClaimsAbout_And_ClaimsFrom_QueryAdmittedClaims()
        {
            var firstProposition = new TestProposition("First", true);
            var secondProposition = new TestProposition("Second", true);
            var neutral = new TestFoundation(
                "Neutral",
                0.8,
                false,
                Array.Empty<TestProposition>(),
                Array.Empty<TestProposition>());
            var ledger = new ClaimLedger<TestClaim, TestFoundation, TestProposition>(
                new[] { neutral });
            var first = new TestClaim(
                "first",
                "source-one",
                0.5,
                new[] { firstProposition },
                Array.Empty<TestProposition>());
            var second = new TestClaim(
                "second",
                "source-two",
                0.5,
                new[] { secondProposition },
                Array.Empty<TestProposition>());
            ledger.Admit(first);
            ledger.Admit(second);

            Assert.Same(first, ledger.ClaimsAbout(firstProposition)[0]);
            Assert.Same(second, ledger.ClaimsAbout(secondProposition)[0]);
            Assert.Empty(ledger.ClaimsAbout(new TestProposition("Missing", true)));
            Assert.Same(first, ledger.ClaimsFrom("source-one")[0]);
            Assert.Same(second, ledger.ClaimsFrom("source-two")[0]);
            Assert.Empty(ledger.ClaimsFrom("missing"));
        }

        /// <summary>
        /// Proves that duplicate foundational claim names are refused rather than silently ambiguous.
        /// </summary>
        [Fact]
        public void DuplicateFoundationName_Throws()
        {
            var proposition = new TestProposition("P", true);
            var first = new TestFoundation(
                "Same",
                0.8,
                false,
                new[] { proposition },
                Array.Empty<TestProposition>());
            var second = new TestFoundation(
                "Same",
                0.8,
                false,
                Array.Empty<TestProposition>(),
                Array.Empty<TestProposition>());
            Assert.Throws<System.ArgumentException>(() => new ClaimLedger<TestClaim, TestFoundation, TestProposition>(
                new[] { first, second }));
        }

        /// <summary>
        /// Proves that a foundational collision yields Contradicts with the lesser confidence, while an agreeing
        /// foundation yields Consistent, an unbearied testable claim yields Undetermined, and a beyond-observation
        /// claim behind an intra-universe foundation yields Unfalsifiable.
        /// </summary>
        [Fact]
        public void Examine_CollisionSupportAndUndetermined()
        {
            var testable = new TestProposition("Testable", true);
            var beyond = new TestProposition("Beyond", false);

            var collisionFoundation = new TestFoundation(
                "Collision",
                0.8,
                false,
                new[] { testable },
                Array.Empty<TestProposition>());
            var collisionLedger = new ClaimLedger<TestClaim, TestFoundation, TestProposition>(
                new[] { collisionFoundation });
            var collisionClaim = new TestClaim(
                "denies the testable proposition",
                "source",
                0.5,
                Array.Empty<TestProposition>(),
                new[] { testable });
            Examination<TestClaim, TestProposition> collision = collisionLedger.Examine(collisionClaim);
            Assert.Equal(ClaimVerdict.Contradicts, collision.Verdict);
            Assert.Equal(0.5, collision.Confidence);

            var supportFoundation = new TestFoundation(
                "Support",
                0.8,
                false,
                new[] { testable },
                Array.Empty<TestProposition>());
            var supportLedger = new ClaimLedger<TestClaim, TestFoundation, TestProposition>(
                new[] { supportFoundation });
            var supportClaim = new TestClaim(
                "asserts the testable proposition",
                "source",
                0.5,
                new[] { testable },
                Array.Empty<TestProposition>());
            Examination<TestClaim, TestProposition> support = supportLedger.Examine(supportClaim);
            Assert.Equal(ClaimVerdict.Consistent, support.Verdict);
            Assert.Equal(0.5, support.Confidence);

            var bareLedger = new ClaimLedger<TestClaim, TestFoundation, TestProposition>(
                Array.Empty<TestFoundation>());
            var bareClaim = new TestClaim(
                "asserts an unbearied testable proposition",
                "source",
                0.5,
                new[] { testable },
                Array.Empty<TestProposition>());
            Examination<TestClaim, TestProposition> bare = bareLedger.Examine(bareClaim);
            Assert.Equal(ClaimVerdict.Undetermined, bare.Verdict);
            Assert.Equal(0.5, bare.Confidence);

            var domainFoundation = new TestFoundation(
                "Domain",
                0.8,
                true,
                new[] { beyond },
                Array.Empty<TestProposition>());
            var domainLedger = new ClaimLedger<TestClaim, TestFoundation, TestProposition>(
                new[] { domainFoundation });
            var domainClaim = new TestClaim(
                "asserts a beyond-observation proposition",
                "source",
                0.5,
                new[] { beyond },
                Array.Empty<TestProposition>());
            Examination<TestClaim, TestProposition> domain = domainLedger.Examine(domainClaim);
            Assert.Equal(ClaimVerdict.Unfalsifiable, domain.Verdict);
            Assert.Contains(domain.Derivation, step => string.Equals(step.Explanation, "domain skip: intra-universe authority does not reach beyond observation", StringComparison.Ordinal));
        }

        private sealed class TestClaim : IClaim<TestProposition>
        {
            public TestClaim(
                string statement,
                string source,
                double confidence,
                IEnumerable<TestProposition> asserts,
                IEnumerable<TestProposition> denies)
            {
                Statement = statement;
                Source = source;
                Confidence = confidence;
                Asserts = asserts.ToList();
                Denies = denies.ToList();
            }

            public System.Collections.Generic.IReadOnlyCollection<TestProposition> Asserts { get; }

            public double Confidence { get; }

            public System.Collections.Generic.IReadOnlyCollection<TestProposition> Denies { get; }

            public string Source { get; }

            public string Statement { get; }

            public bool AssertsProposition(TestProposition proposition)
            {
                return Asserts.Contains(proposition);
            }

            public bool DeniesProposition(TestProposition proposition)
            {
                return Denies.Contains(proposition);
            }
        }

        private sealed class TestFoundation : IFoundationalClaim<TestProposition>
        {
            public TestFoundation(
                string name,
                double weight,
                bool isIntraUniverse,
                IEnumerable<TestProposition> asserts,
                IEnumerable<TestProposition> denies)
            {
                Name = name;
                SurvivedFalsificationWeight = weight;
                IsIntraUniverse = isIntraUniverse;
                Asserts = asserts.ToList();
                Denies = denies.ToList();
            }

            public System.Collections.Generic.IReadOnlyCollection<TestProposition> Asserts { get; }

            public System.Collections.Generic.IReadOnlyCollection<TestProposition> Denies { get; }

            public bool IsIntraUniverse { get; }

            public string Name { get; }

            public double SurvivedFalsificationWeight { get; }

            public bool AssertsProposition(TestProposition proposition)
            {
                return Asserts.Contains(proposition);
            }

            public bool DeniesProposition(TestProposition proposition)
            {
                return Denies.Contains(proposition);
            }
        }

        private sealed class TestProposition : IProposition
        {
            public TestProposition(string id, bool isEmpiricallyTestable)
            {
                Id = id;
                IsEmpiricallyTestable = isEmpiricallyTestable;
            }

            public string Id { get; }

            public bool IsEmpiricallyTestable { get; }
        }
    }
}
