// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.Foundations.Tests
{
    /// <summary>
    /// Unit tests for the theory catalog: the curated set is queryable by id, domain and keyword,
    /// ids are stable, and every entry is data.
    /// </summary>
    public class TheoryCatalogTests
    {
        /// <summary>
        /// Proves that the catalog contains the required theories and that every entry is data.
        /// </summary>
        [Fact]
        public void Catalog_ContainsRequiredTheories_AndEveryEntryIsData()
        {
            Assert.NotEmpty(TheoryCatalog.All);
            foreach (Theory theory in TheoryCatalog.All)
            {
                Assert.False(string.IsNullOrWhiteSpace(theory.Id));
                Assert.False(string.IsNullOrWhiteSpace(theory.Name));
                Assert.False(string.IsNullOrWhiteSpace(theory.Statement));
                Assert.False(string.IsNullOrWhiteSpace(theory.Domain));
                Assert.NotEmpty(theory.Sources);
                Assert.False(string.IsNullOrWhiteSpace(theory.BoundaryConditions));
                Assert.False(string.IsNullOrWhiteSpace(theory.Falsifier));
                Assert.True(Enum.IsDefined(typeof(Evidence), theory.Evidence));
                if (theory.Obligation != null)
                {
                    Assert.False(string.IsNullOrWhiteSpace(theory.NotApplicableWhen));
                }
            }
        }

        /// <summary>
        /// Proves that the catalog finds theories by domain and by keyword.
        /// </summary>
        [Fact]
        public void Catalog_FindByDomain_AndFindByKeyword()
        {
            IReadOnlyList<Theory> physics = TheoryCatalog.FindByDomain("physics");
            Assert.NotEmpty(physics);
            foreach (Theory theory in physics)
            {
                Assert.Equal("physics", theory.Domain);
            }

            IReadOnlyList<Theory> popper = TheoryCatalog.FindByKeyword("Popper");
            Assert.Contains(popper, theory => string.Equals(theory.Id, "hypothetico-deductive", StringComparison.Ordinal));

            IReadOnlyList<Theory> mill = TheoryCatalog.FindByKeyword("Mill");
            Assert.Contains(mill, theory => string.Equals(theory.Id, "mills-method-difference", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves that a missing domain or keyword is refused.
        /// </summary>
        [Fact]
        public void Catalog_FindByDomain_WithoutDomain_Throws()
        {
            Assert.Throws<ArgumentException>(() => TheoryCatalog.FindByDomain(" "));
            Assert.Throws<ArgumentException>(() => TheoryCatalog.FindByKeyword(" "));
        }

        /// <summary>
        /// Proves that the required seed ids are present, so the ids are stable.
        /// </summary>
        [Fact]
        public void Catalog_HasStableIds()
        {
            string[] expectedIds =
            {
                "whetten-1989",
                "bacharach-1989",
                "foundationalism-regress",
                "toulmin-argument-model",
                "framework-vs-conceptual-framework",
                "hypothetico-deductive",
                "severe-testing",
                "abduction",
                "bayesian-confirmation",
                "hegel-confirmation",
                "duhem-quine",
                "kuhn-anomalies",
                "lakatos-programmes",
                "mills-method-difference",
                "mills-method-agreement",
                "mills-method-residues",
                "concomitant-variation",
                "controlled-experiment",
                "ceteris-paribus",
                "interventionist-causation",
                "structural-coverage",
                "mc-dc",
                "data-flow-coverage",
                "mutation-fault-based-testing",
                "regression-characterization-tests",
                "equivalence-partitioning",
                "boundary-value-analysis",
                "decision-tables-cause-effect-graphing",
                "state-transition-testing",
                "combinatorial-pairwise-testing",
                "property-based-testing",
                "metamorphic-testing",
                "operationalization-construct-validity",
                "measurement-theory",
                "reproducibility",
                "triangulation",
                "test-oracle-problem",
                "design-by-contract",
                "model-based-testing",
                "differential-testing",
                "keplers-laws-newtonian-gravity",
                "plancks-law-cie-colorimetry",
                "rayleigh-mie-scattering",
                "fourier-analysis",
                "mandelbrot-fractal-geometry",
                "turing-reaction-diffusion",
                "stream-power-law-hacks-law",
                "leonardos-branch-rule-murrays-law",
                "zips-pareto-laws",
                "bennards-law",
                "kleibers-law",
                "logistic-lotka-volterra-dynamics",
                "sir-compartment-models",
                "lanchers-laws",
                "nash-equilibrium",
                "arrows-impossibility-theorem",
                "delaunay-voronoi-duality",
                "golden-ratio-identities"
            };
            foreach (string id in expectedIds)
            {
                Assert.True(TheoryCatalog.TryFind(id, out Theory? theory), "Missing theory id " + id);
                Assert.NotNull(theory);
            }
        }

        /// <summary>
        /// Proves that the catalog finds one theory by id and refuses unknown ids.
        /// </summary>
        [Fact]
        public void Catalog_TryFind_FindsById_AndRefusesUnknown()
        {
            Assert.True(TheoryCatalog.TryFind("keplers-laws-newtonian-gravity", out Theory? kepler));
            Assert.NotNull(kepler);
            Assert.False(TheoryCatalog.TryFind("no-such-theory", out Theory? missing));
            Assert.Null(missing);
        }
    }
}
