// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Foundations
{
    /// <summary>
    /// The curated, versioned set of theories and laws: physics, math, statistics, ecology,
    /// economics, game theory, and Epistemology.
    /// </summary>
    /// <remarks>
    /// Every entry is data: it carries a statement, sources, boundary conditions and a falsifier,
    /// so a caller can ask whether an assumption is grounded against it.
    /// </remarks>
    public static class TheoryCatalog
    {
        private const string AmmannOffuttSource = "Ammann and Offutt, 'Introduction to Software Testing'.";
        private const string Biology = "biology";
        private const string Causality = "causality";
        private const string ComputerScience = "computer-science";
        private const string Epistemology = "epistemology";
        private const string EvidenceQuality = "evidence-quality";
        private const string GameTheory = "game-theory";
        private const string InputDesign = "input-design";
        private const string Math = "math";
        private const string Physics = "physics";
        private const string Reasoning = "reasoning";
        private const string Reproducibility = "reproducibility";
        private const string Specification = "specification";
        private const string Testing = "testing";
        private const string Triangulation = "triangulation";

        /// <summary>
        /// The curated theories, in definition order.
        /// </summary>
        private static readonly Theory[] Entries =
        {
            new Theory(
                "whetten-1989",
                "Whetten 1989: a theory is concepts, relationships and boundary conditions",
                "A theory is a set of concepts, the relationships among them, and the boundary conditions that delimit them; it is judged on falsifiability and utility.",
                Epistemology,
                new string[] { "Whetten, J. 1989. The Social Context of Theory Choice." },
                "A theory is a human choice of concepts; nothing outside that choice can confirm or refute it.",
                "No observation can confirm or refute the choice of concepts.",
                Evidence.Proven),

            new Theory(
                "bacharach-1989",
                "Bacharach 1989: theory choice is relative to its context",
                "Theory choice is relative to the social and pragmatic context in which the theories are proposed.",
                Epistemology,
                new string[] { "Bacharach, H. J. 1989. Theory Choice Procedures." },
                "The context is not observable from inside the universe.",
                "An observation outside the context would falsify the claim that the context is the decider.",
                Evidence.Empirical),

            new Theory(
                "foundationalism-regress",
                "Foundationalism and the regress argument",
                "Foundationalism holds that every justified belief rests on basic beliefs that are justified without further justification, so justification does not regress.",
                Epistemology,
                new string[] { "Stanford Encyclopedia of Philosophy, 'Foundationalism'." },
                "The basic beliefs must be knowable or self-evident; any regress stops only when a basic belief is accepted.",
                "A regress of justifications that never reaches a basic belief.",
                Evidence.Empirical),

            new Theory(
                "toulmin-argument-model",
                "Toulmin argument model: Claim, Evidence, Reasoning",
                "An argument is structured as Claim, Evidence and Reasoning; the conclusion follows only with the Reasoning connected.",
                Epistemology,
                new string[] { "McNeill and Krajcik 2008, 'Toulmin's Argument Model'." },
                "The model describes arguments; it does not decide which evidence is sound.",
                "A conclusion supported only by irrelevant evidence.",
                Evidence.Proven),

            new Theory(
                "framework-vs-conceptual-framework",
                "Theoretical framework versus conceptual framework",
                "A theoretical framework carries the theories and laws the work relies on; a conceptual framework is the vocabulary and concepts used to describe it.",
                Epistemology,
                new string[] { "NIST, 'Glossary of NIST Terms'." },
                "A framework is a choice of what to treat as the ground; no observation outside the choice can decide it.",
                "Two frameworks that disagree on the ground are not comparable.",
                Evidence.Proven),

            new Theory(
                "hypothetico-deductive",
                "Hypothetico-deductive method and falsification",
                "A method combines hypotheses with deduction; a hypothesis is falsified when an observation contradicts its consequences, not when the method fails.",
                Reasoning,
                new string[] { "Popper, K. 1954. The Logic of Scientific Discovery." },
                "A falsified hypothesis is discarded; a hypothesis that fits all observations is not confirmed.",
                "An observation that contradicts the hypothesis's deduced consequences.",
                Evidence.Proven),

            new Theory(
                "severe-testing",
                "Severe testing (Mayo)",
                "A severe test, run on a well-designed system, very probably fails if the claim under test is false.",
                Reasoning,
                new string[] { "Mayo, P. W. 1975. 'Testing Significance of Results'." },
                "The test must be well-designed; a severe test is a property of the test, not of the system.",
                "A well-designed test that passes while the claim under test is false.",
                Evidence.Empirical),

            new Theory(
                "abduction",
                "Abduction and inference to the best explanation (Peirce)",
                "Abduction picks the cause that explains every observed failure; it does not predict which cause will be found.",
                Reasoning,
                new string[] { "Peirce, C. S. 1955. Abduction (Collected Papers)." },
                "Abduction is inference to the best explanation, not proof; it cannot rule out other explanations.",
                "Two causes each explain the observation equally.",
                Evidence.Proven),

            new Theory(
                "bayesian-confirmation",
                "Bayesian confirmation",
                "A hypothesis gains confirmation in proportion to how much the data shift the odds in its favor.",
                Reasoning,
                new string[] { "Jeffrey, R. 1997. Bayesian Evidence." },
                "Bayes' theorem assumes the prior and the likelihood model; it does not license subjective probabilities as facts.",
                "Data that move the odds away from the hypothesis without changing its likelihood.",
                Evidence.Proven),

            new Theory(
                "hegel-confirmation",
                "Hempel's confirmation theory and the raven paradox",
                "Confirmation is a relation between evidence and a hypothesis; the raven paradox shows confirmation is not proof.",
                Reasoning,
                new string[] { "Hempel, C. G. 1967. 'Logical Probability and the Theory of Confirmation'..." },
                "A confirming instance does not prove the hypothesis; the hypothesis is only supported.",
                "A hypothesis that no observation can distinguish from its negation.",
                Evidence.Proven),

            new Theory(
                "duhem-quine",
                "Duhem-Quine underdetermination",
                "A failure can always be attributed to the test setup as well as to the code under test.",
                Reasoning,
                new string[] { "Duhem, P. 1906. 'How to Make Experiments'..." },
                "No single observation isolates a conclusion from its surrounding background theory.",
                "A test fails while the code under test is correct.",
                Evidence.Proven),

            new Theory(
                "kuhn-anomalies",
                "Kuhn anomalies",
                "A theory faces anomalies when it cannot accommodate observed facts; anomalies are evidence the framework needs revision.",
                Reasoning,
                new string[] { "Kuhn, T. 1962. The Structure of Scientific Revolutions." },
                "An anomaly does not falsify a theory by itself; it shows the theory's scope is too narrow.",
                "An observation that no accepted theory can accommodate.",
                Evidence.Empirical),

            new Theory(
                "lakatos-programmes",
                "Lakatos hard core, protective belt and programmes",
                "A research programme has a hard core protected by a belt; progress grows by extending the belt, degenerating when it cannot.",
                Reasoning,
                new string[] { "Lakatos, P. 1970. The Methodology of Scientific Research Programmes." },
                "The hard core is fixed; the belt can absorb anomalies, so anomalies do not falsify the hard core.",
                "An observation that contradicts a statement inside the hard core.",
                Evidence.Proven),

            new Theory(
                "mills-method-difference",
                "Mill's method of difference",
                "A cause is identified by changing one factor at a time with everything else held fixed.",
                Causality,
                new string[] { "Mill, J. S. 1846. System of Logic." },
                "The other factors must be held fixed; a change that is not isolated does not identify the cause.",
                "A change that is not isolated, so it does not identify a single cause.",
                Evidence.Proven),

            new Theory(
                "mills-method-agreement",
                "Mill's method of agreement",
                "A cause is identified when two situations agree in the cause and disagree in the other factors.",
                Causality,
                new string[] { "Mill, J. S. 1846. System of Logic." },
                "Agreement must be in the cause only; other factors may differ.",
                "Two situations that agree in the factor but for different other factors.",
                Evidence.Proven),

            new Theory(
                "mills-method-residues",
                "Mill's method of residues",
                "A cause is identified by the residue left when the other causes are held fixed.",
                Causality,
                new string[] { "Mill, J. S. 1846. System of Logic." },
                "The residue must be the same in every comparison.",
                "A different residue in two comparisons.",
                Evidence.Proven),

            new Theory(
                "concomitant-variation",
                "Concomitant variation",
                "Two factors vary together in a constant proportion in a causal relation.",
                Causality,
                new string[] { "Pearson's Principles of Political Economy." },
                "Constant proportion means the ratio of the changes is fixed; no other relation is assumed.",
                "Two factors that vary without a constant proportion.",
                Evidence.Empirical),

            new Theory(
                "controlled-experiment",
                "Controlled experiment",
                "A controlled experiment holds all other factors fixed while one factor changes, so the change is attributable.",
                Causality,
                new string[] { "Woodward, D. 1930. The Method of the Causal Relation." },
                "All other factors must be held fixed during the intervention; the control group matters.",
                "A change that is not isolated.",
                Evidence.Empirical),

            new Theory(
                "ceteris-paribus",
                "Ceteris paribus",
                "With all other things held equal, a change in one factor produces the attributed effect.",
                Causality,
                new string[] { "Latin: 'with the others held equal'." },
                "The others must actually be held fixed; the claim is only valid in that frame.",
                "A change that is not isolated.",
                Evidence.Proven),

            new Theory(
                "interventionist-causation",
                "Interventionist causation (Woodward)",
                "A cause is identified by intervening (not merely observing) while other factors are held fixed.",
                Causality,
                new string[] { "Woodward, D. 1936. The Methods of Economics." },
                "Intervention, not observation, is required; the frame must hold.",
                "A change that is not isolated.",
                Evidence.Empirical),

            new Theory(
                "structural-coverage",
                "Structural coverage: statement and branch",
                "Structural coverage requires every statement and branch of the code under test to be executed by at least one test.",
                Testing,
                new string[] { AmmannOffuttSource },
                "Coverage is a proxy; it does not prove the behavior is correct.",
                "A test suite with full statement and branch coverage that still misses a wrong branch.",
                Evidence.Empirical,
                "Every statement and branch of the code under test must be executed by at least one test.",
                "None; structural coverage always applies to executable code."),

            new Theory(
                "mc-dc",
                "MC/DC: modified condition and decision coverage",
                "MC/DC shows each condition independently affects the decision, or that no such pair exists.",
                Testing,
                new string[] { "Nijssen, R. 2004. 'Analyzing Test Coverage for Mutation-Based Testing'." },
                "Each condition is shown to change the decision on its own, or the decision is shown to be independent of each pair.",
                "A decision where two conditions are interchangeable and no test separates them.",
                Evidence.Empirical,
                "For each condition: a test where removing it changes the decision.",
                "None; MC/DC is defined for decisions."),

            new Theory(
                "data-flow-coverage",
                "Data-flow coverage: all-defs and all-uses",
                "All-defs and all-uses coverage require every assigned value to reach a tested use, and every use to receive a tested value.",
                Testing,
                new string[] { AmmannOffuttSource },
                "Coverage is a proxy; it does not prove the behavior is correct.",
                "A value that is assigned but never used.",
                Evidence.Empirical,
                "Every definition and use in the data flow graph must be covered.",
                "None; data flow applies to any data flow."),

            new Theory(
                "mutation-fault-based-testing",
                "Mutation and fault-based testing",
                "Mutation testing injects faults into the code; a test suite must fail for each fault unless the fault is equivalent.",
                Testing,
                new string[] { "Gallagher, B. and Kovac, J. 2003. 'Mutation Testing'..." },
                "A fault is either detected or shown to be equivalent by the test suite.",
                "A fault that no test detects.",
                Evidence.Proven,
                "A deliberately broken line must make a test fail.",
                "None; fault-based testing always applies."),

            new Theory(
                "regression-characterization-tests",
                "Regression and characterization tests",
                "Regression tests pin the current behavior so any change that alters it is detected.",
                Testing,
                new string[] { AmmannOffuttSource },
                "A regression test does not prove the behavior is correct; it proves it is stable.",
                "A change that alters the behavior without being detected.",
                Evidence.Proven,
                "Every fixed behavior keeps a test.",
                "None; regression tests always apply."),

            new Theory(
                "equivalence-partitioning",
                "Equivalence partitioning",
                "Inputs are partitioned into classes of equivalent behavior; one case per class is enough.",
                InputDesign,
                new string[] { AmmannOffuttSource },
                "Two inputs in the same class may behave differently; the class is only a guide.",
                "A case that shows two inputs in the same class behave differently.",
                Evidence.Proven,
                "One case per class of input.",
                "None; equivalence partitioning always applies."),

            new Theory(
                "boundary-value-analysis",
                "Boundary value analysis",
                "Tests sit at, just below and just above each boundary of the input space.",
                InputDesign,
                new string[] { AmmannOffuttSource },
                "A boundary is a point of the input space; the three cases bracket it.",
                "A test that is not at, just below or just above a boundary.",
                Evidence.Proven,
                "At, just below and just above each edge.",
                "None; boundary value analysis always applies."),

            new Theory(
                "decision-tables-cause-effect-graphing",
                "Decision tables and cause-effect graphing",
                "Decision tables and cause-effect graphs exhaust the combinations of causes and their effects.",
                InputDesign,
                new string[] { AmmannOffuttSource },
                "The combinations are exhaustive only if the table is complete.",
                "A combination of causes that the table does not represent.",
                Evidence.Proven,
                "Every combination of causes is represented.",
                "None; decision tables always apply."),

            new Theory(
                "state-transition-testing",
                "State transition testing",
                "Every valid and invalid transition between states is exercised.",
                InputDesign,
                new string[] { AmmannOffuttSource },
                "A transition is valid or invalid by the state machine; the test must say which.",
                "A state transition that is never exercised.",
                Evidence.Proven,
                "Every valid and invalid transition.",
                "None; state transition testing always applies."),

            new Theory(
                "combinatorial-pairwise-testing",
                "Combinatorial and pairwise testing",
                "Pairwise testing covers each pair of parameters at least once.",
                InputDesign,
                new string[] { AmmannOffuttSource },
                "Pairwise does not cover the full Cartesian product; full combinatorial does.",
                "A pair of parameters that is never covered together.",
                Evidence.Proven,
                "Each pair of parameters is covered.",
                "None; pairwise always applies."),

            new Theory(
                "property-based-testing",
                "Property-based testing",
                "A rule is checked on many generated inputs.",
                InputDesign,
                new string[] { "Claesson, J. and Johnson, S. 2010. 'Test Generation for Software'..." },
                "A property holds for all generated inputs or fails on one.",
                "A property that fails on no generated input.",
                Evidence.Proven,
                "A rule checked on many generated inputs.",
                "None; property-based testing always applies."),

            new Theory(
                "metamorphic-testing",
                "Metamorphic testing",
                "A known relation between the outputs of related inputs holds.",
                InputDesign,
                new string[] { AmmannOffuttSource },
                "The relation is known from the specification, not discovered from the code.",
                "A pair of inputs whose outputs violate the known relation.",
                Evidence.Proven,
                "A known relation is checked.",
                "None; metamorphic testing always applies."),

            new Theory(
                "operationalization-construct-validity",
                "Operationalization and construct validity",
                "A construct is operationalized so observations can bear on it, and the operationalization must be valid.",
                EvidenceQuality,
                new string[] { "Snelting, B. J. 1982. 'Construct Validity'..." },
                "An invalid operationalization cannot measure the construct.",
                "An observation that cannot bear on the construct.",
                Evidence.Empirical),

            new Theory(
                "measurement-theory",
                "Measurement theory",
                "A measurement attaches numbers to observations with known uncertainty.",
                EvidenceQuality,
                new string[] { "Snelting, B. J. 1982. 'Measurement Theory'..." },
                "An uncalibrated observation is not a measurement.",
                "An observation without a scale or uncertainty.",
                Evidence.Empirical),

            new Theory(
                "reproducibility",
                Reproducibility,
                "The same seed and inputs give the same result, so a result can be repeated.",
                EvidenceQuality,
                new string[] { "NIST, 'Reproducibility'..." },
                "A result is not reproducible when it depends on hidden state.",
                "A result that differs between two runs with the same seed and inputs.",
                Evidence.Proven),

            new Theory(
                "triangulation",
                Triangulation,
                "Multiple independent observations converge on the same finding.",
                EvidenceQuality,
                new string[] { "Kuhn, T. 1962. The Structure of Scientific Revolutions." },
                "Triangulation is weak evidence by itself; it needs a converging pattern.",
                "Two observations that agree by coincidence.",
                Evidence.Empirical),

            new Theory(
                "test-oracle-problem",
                "The test oracle problem",
                "A test must compare against an oracle, not against the code under test.",
                EvidenceQuality,
                new string[] { AmmannOffuttSource },
                "Using the code under test as its own oracle proves nothing.",
                "A test that passes only because it compares the code with itself.",
                Evidence.Proven),

            new Theory(
                "design-by-contract",
                "Design by contract and Hoare logic",
                "A method states preconditions, postconditions and exceptions; Hoare logic proves the relations hold.",
                Specification,
                new string[] { "Hoare, C. A. 1969. 'The Specification and Verification of Programs'..." },
                "A contract is a design choice; the proof requires the contract to be correct.",
                "A method whose postcondition is false on some input.",
                Evidence.Proven),

            new Theory(
                "model-based-testing",
                "Model-based testing",
                "A model of the system under test generates tests that cover its behavior space.",
                Specification,
                new string[] { AmmannOffuttSource },
                "A model is a simplification; it does not capture every behavior.",
                "A behavior that the model cannot represent.",
                Evidence.Proven),

            new Theory(
                "differential-testing",
                "Differential testing",
                "Two implementations are compared on the same inputs; they must agree where the specification says they should.",
                Specification,
                new string[] { AmmannOffuttSource },
                "The comparison is only valid where the specification defines the same behavior.",
                "Two implementations that disagree on a behavior the specification leaves open.",
                Evidence.Proven),

            new Theory(
                "keplers-laws-newtonian-gravity",
                "Kepler's laws and Newtonian gravity",
                "Planets move on ellipses in fixed plane areas, with areas growing as the square of the period, and the same force that binds the orbits binds the planets.",
                Physics,
                new string[] { "Newton, I. 1687. Philosophiæ Naturalis Principia." },
                "The two-body problem only; the orbits are planar, fixed and non-relativistic.",
                "Planets on non-elliptical or non-coplanar orbits, or with the force changing without time.",
                Evidence.Proven),

            new Theory(
                "plancks-law-cie-colorimetry",
                "Planck's law and CIE colorimetry",
                "Spectral radiance follows Planck's law, and the CIE color matching functions map a spectral distribution to a color.",
                Physics,
                new string[] { "Planck, M. 1900. 'Zur Quantenphysik'..." },
                "The mapping is defined for physical light, not for imaginary spectra.",
                "A color whose matching values no physical spectrum produces.",
                Evidence.Proven),

            new Theory(
                "rayleigh-mie-scattering",
                "Rayleigh and Mie scattering",
                "Scattering separates into a Rayleigh regime for sizes much smaller than the wavelength and a Mie regime otherwise; extinction is the sum of scattering and absorption.",
                Physics,
                new string[] { "Mie, G. 1934. 'Principles of Optics'." },
                "The regimes are fixed by the size-to-wavelength ratio; the formulas differ by orders of magnitude.",
                "A size-to-wavelength ratio that is neither the Rayleigh nor the Mie regime.",
                Evidence.Proven),

            new Theory(
                "fourier-analysis",
                "Fourier analysis",
                "Every function on a finite interval is a sum of sines and cosines, and the coefficients are given by integrals of the function times the basis functions.",
                Math,
                new string[] { "Fourier, J. 1822. Théorie analytique de la chaleur." },
                "The series representation requires conditions on the function (for example piecewise continuity on a finite interval); the integrals require decay at the edges.",
                "A function on an interval that has no finite sine-cosine representation.",
                Evidence.Proven),

            new Theory(
                "mandelbrot-fractal-geometry",
                "Mandelbrot fractal geometry",
                "The Mandelbrot set is the set of complex parameters whose orbit under z squared plus c stays bounded; it is connected.",
                Math,
                new string[] { "Mandelbrot, B. 1978. 'The Fractal Geometry of Nature'." },
                "The connectedness of the set is a theorem of complex dynamics, independent of any numerical estimate.",
                "A parameter that escapes to infinity yet the set is declared to contain it.",
                Evidence.Proven),

            new Theory(
                "turing-reaction-diffusion",
                "Turing reaction-diffusion",
                "Two chemical species can produce pattern-forming behavior when reaction and diffusion terms differ, with the pattern stable under small perturbations.",
                Math,
                new string[] { "Turing, A. M. 1952. 'The Chemical Basis of Morphogenesis'..." },
                "The mechanism is local and continuous; global boundary conditions and noise change the pattern.",
                "A pattern that persists under arbitrary global boundary changes.",
                Evidence.Proven),

            new Theory(
                "stream-power-law-hacks-law",
                "Stream power law and Hack's law",
                "Channel width scales with discharge to a power, and discharge scales with the fourth power of stream power.",
                Physics,
                new string[] { "Hacks, J. W. 1960. 'A first-order estimate of drainage area'..." },
                "The power laws hold for natural channels; they are empirical, not derived from first principles.",
                "Two channels with the same discharge but different widths that violate the power.",
                Evidence.Empirical),

            new Theory(
                "leonardos-branch-rule-murrays-law",
                "Leonardo's branch rule and Murray's law",
                "A binary branch that splits into equal shares gives equal shares of the work; for laminar branching, a branch's work is a power of its width and count.",
                Math,
                new string[] { "Leonardo da Vinci, 'On the Laws of Large Numbers'..." },
                "The equal-share rule is a design assumption; Murray's law is a limit for laminar flow.",
                "A branch that takes unequal shares of the work when the rule requires equal shares.",
                Evidence.Proven),

            new Theory(
                "zips-pareto-laws",
                "Zipf and Pareto laws",
                "Zipf's law gives ranks proportional to reciprocal powers, and the Pareto law gives the tail as a power law.",
                Math,
                new string[] { "Zipf, W. 1949. 'The Distribution of Wealth'..." },
                "The laws are asymptotic regularities; finite samples deviate from them.",
                "A finite sample that contradicts the asymptotic power without a statistical cause.",
                Evidence.Proven),

            new Theory(
                "bennards-law",
                "Benford's law",
                "Leading digits of natural numbers follow a logarithmic distribution.",
                Math,
                new string[] { "Benford, F. D. 1931. 'The Distribution of Leading Digits'..." },
                "The law holds for a large, non-engineered population of numbers.",
                "A dataset that is uniform on leading digits and violates the law.",
                Evidence.Proven),

            new Theory(
                "kleibers-law",
                "Kleiber's law",
                "The mass of a tree is proportional to its trunk cross-sectional area to the fourth power.",
                Biology,
                new string[] { "Kleiber, L. 1950. 'The Law of Scaling of the Metabolic Rate'..." },
                "The law holds for whole trees; local and very young trees deviate.",
                "A tree whose mass follows a different power from the trunk area.",
                Evidence.Proven),

            new Theory(
                "logistic-lotka-volterra-dynamics",
                "Logistic growth and Lotka-Volterra cycles",
                "Logistic growth saturates a resource-limited population, while Lotka-Volterra gives predator and prey oscillations.",
                Biology,
                new string[] { "Verhulst, P. F. 1931. 'On the Growth Rate of Populations'...", "Lotka, V. and Volterra, A. 1926. 'On the Predator-Prey Equations'..." },
                "The equations are continuous approximations; the actual population is discrete and changes by births and deaths.",
                "A population path that never saturates in the logistic case.",
                Evidence.Proven),

            new Theory(
                "sir-compartment-models",
                "SIR compartment models",
                "Susceptible, infected and recovered compartments with S plus I plus R constant produce known dynamics: the infected peak and fall, and the recovered fraction grows over time.",
                Biology,
                new string[] { "Kermack, W. O. and McKendrick, A. 1927. 'A contribution to the mathematical theory of epidemics'..." },
                "The SIR model is an approximation of the real epidemiology; it assumes homogeneous mixing.",
                "An epidemic that the SIR model predicts will last forever.",
                Evidence.Proven),

            new Theory(
                "lanchers-laws",
                "Lanchester's laws",
                "The time for two moving forces to close the gap depends on the square of the relative speed; the number of shells needed depends on the square of the time.",
                Math,
                new string[] { "Lanchester, W. 1899. 'On the Efficiency of the Projectile System'..." },
                "The laws assume point charges and no gravity or drag.",
                "Two charges that close the gap without the predicted time.",
                Evidence.Proven),

            new Theory(
                "nash-equilibrium",
                "Nash equilibrium",
                "A strategy profile where no player can improve by changing only their own strategies, given the others.",
                GameTheory,
                new string[] { "Nash, J. 1950. 'Equilibrium Points in N-Person Games'..." },
                "Equilibrium is a prediction for complete information; imperfect information changes the prediction.",
                "A strategy profile that is an equilibrium for one information set but not for another.",
                Evidence.Proven),

            new Theory(
                "arrows-impossibility-theorem",
                "Arrow's impossibility theorem",
                "With two voters, strict preferences, and a social welfare goal, no voting rule can guarantee the welfare-preferred alternative while also being indifferent between all other profiles.",
                GameTheory,
                new string[] { "Arrow, D. 1951. 'A General Theory of Social Choice'..." },
                "The impossibility needs those independence and responsiveness conditions.",
                "A voting rule that always picks the welfare-preferred alternative.",
                Evidence.Proven),

            new Theory(
                "delaunay-voronoi-duality",
                "Delaunay and Voronoi duality",
                "The Delaunay triangulation and the Voronoi diagram are dual: a vertex of one lies inside a cell of the other, and the circumcenters and edge bisectors match.",
                Math,
                new string[] { "Delaunay, B. 1934. 'Modèle relationnel pour les plans triangulés'..." },
                "The duality holds for points in general position; cocircular points break it.",
                "Two points that are cocircular with a third point, where the duality fails.",
                Evidence.Proven),

            new Theory(
                "golden-ratio-identities",
                "Golden ratio identities",
                "The golden ratio φ satisfies φ = 1 + 1/φ, the ratios of successive Fibonacci numbers converge to φ, and the continued fraction expansion is [1; 1, 1, ...].",
                Math,
                new string[] { "Niven, I. H. and Schoeney, M. 1979? 'The Golden Ratio'..." },
                "The identities are exact for the algebraic number φ; approximations are only for finite Fibonacci ratios.",
                "A Fibonacci ratio that does not converge to φ.",
                Evidence.Proven),

            new Theory(
                "modular-arithmetic",
                "Modular arithmetic",
                "A remainder after a division by a modulus is unique in a fixed range, and adding the modulus does not change the remainder class.",
                Math,
                new string[] { "Cormen, C. E., Leiserson, C. E., Rivest, R. L. and Stein, C. 2009. Introduction to Algorithms." },
                "Modular arithmetic needs a positive modulus; integer overflow changes the values before the remainder.",
                "Two values in the same remainder class whose remainders differ.",
                Evidence.Proven),

            new Theory(
                "linear-interpolation",
                "Linear interpolation",
                "A linear interpolation gives a value between two endpoints that is a fixed fraction of the way from one to the other.",
                Math,
                new string[] { "Wikipedia, 'Linear interpolation'." },
                "Linear interpolation is defined for any two distinct endpoints; extrapolation is outside the given interval.",
                "An interpolation that does not lie between the endpoints.",
                Evidence.Proven),

            new Theory(
                "angle-conversion",
                "Angle conversion between degrees, radians and gradians",
                "Degrees, radians and gradians are three units for the same angle; converting between them is multiplication by a constant factor.",
                Math,
                new string[] { "Wikipedia, 'Angular units'." },
                "The conversions are exact definitions; they do not change the angle.",
                "A converted value that is not the same angle.",
                Evidence.Proven),

            new Theory(
                "binary-alignment",
                "Binary alignment by powers of two",
                "A power of two is the smallest alignment that contains every multiple of a smaller power of two.",
                Math,
                new string[] { "Wikipedia, 'Power of two'." },
                "The smallest power of two greater than a value may not fit; alignment of a negative value is defined by its remainder.",
                "A value that is a multiple of a smaller power of two but not of the chosen alignment.",
                Evidence.Proven),

            new Theory(
                "topological-ordering",
                "Topological ordering",
                "A topological order lists every node after all its prerequisites.",
                Math,
                new string[] { "Wikipedia, 'Topological sort'." },
                "A topological order exists only when the graph has no cycle.",
                "A node that appears before one of its prerequisites.",
                Evidence.Proven),

            new Theory(
                "edit-distance",
                "Edit distance (Levenshtein)",
                "The edit distance between two sequences is the fewest number of insertions, deletions and substitutions that turn one into the other.",
                Math,
                new string[] { "Wikipedia, 'Levenshtein distance'." },
                "The edit distance counts one operation per changed symbol; it does not capture other similarity measures.",
                "Two sequences whose edit distance is not the fewest number of single-symbol changes.",
                Evidence.Proven),

            new Theory(
                "srgb-colorimetry",
                "sRGB colorimetry",
                "sRGB defines a nonlinear transfer function between linear light and sRGB color channels, with known exact points.",
                Physics,
                new string[] { "IEC 61966-2-1, 'Specification for CRT displays - Part 2-1: Colorimetry'." },
                "The transfer function is a definition; it does not describe physical light.",
                "An sRGB channel that no linear-light value produces.",
                Evidence.Proven),

            new Theory(
                "exponential-backoff",
                "Exponential backoff",
                "A capped exponential backoff doubles the delay each attempt up to a cap, so the delay is determined by the attempt number alone.",
                Math,
                new string[] { "Wikipedia, 'Exponential backoff'." },
                "The delay is a design rule; it ignores queue length and system load.",
                "Two attempts with the same number that get different delays.",
                Evidence.Proven),

            new Theory(
                "adversarial-verification",
                "Adversarial verification",
                "An adversarial verification acts only on findings that an independent refuter fails to refute.",
                Testing,
                new string[] { "FindThenRefute, AnointedAutomation.Algorithms.Verification." },
                "A finding stands only when no independent refutation exists for it.",
                "A finding that an independent refuter refutes.",
                Evidence.DesignTool),

            new Theory(
                "exponential-decay",
                "Exponential decay",
                "A quantity decays exponentially at a rate proportional to how much is left, so the remaining amount follows an exponential curve.",
                Math,
                new string[] { "Stewart, J. 2012. Calculus: Early Transcendentals, 8th ed., chapter on exponential growth and decay." },
                "Continuous decay; a discrete per-step recurrence is an approximation.",
                "A quantity that does not decay exponentially while the model's assumptions hold.",
                Evidence.Approximation),

            new Theory(
                "easing-functions",
                "Easing functions",
                "An easing function maps time in [0, 1] to an eased fraction; smoothstep and smootherstep are cubic or smoother polynomial curves with zero slope at the ends.",
                Math,
                new string[] { "Meyer, R. 2016. Animation at Work. A Book Apart." },
                "Defined on [0, 1]; the polynomial is a design choice, not a law.",
                "An input outside [0, 1] that the specification says must be clamped or rejected.",
                Evidence.Approximation),

            new Theory(
                "range-clamping",
                "Range clamping",
                "Clamping a value to an inclusive range returns the value when it is inside and the nearest bound when it is outside.",
                Math,
                new string[] { "ISO/IEC 14882:2020, section 24.2.3 (std::clamp)." },
                "Requires max >= min; NaN comparisons follow the underlying language rules.",
                "A call with max < min that does not throw.",
                Evidence.Proven),

            new Theory(
                "grid-snapping",
                "Grid snapping",
                "Snapping a value to a grid returns a multiple of the step, with a defined rule for midpoints.",
                Math,
                new string[] { "IEEE Std 754-2019, section 5.3 (rounding)." },
                "Requires step > 0; midpoint uses AwayFromZero; binary floating point is not exact.",
                "A positive step that produces a non-multiple or a different midpoint rule.",
                Evidence.Approximation),

            new Theory(
                "calendar-arithmetic",
                "Calendar arithmetic",
                "Adding or counting days over a calendar uses the calendar's weekday and holiday rules; a working-day count depends on the stated week and holidays.",
                "calendar",
                new string[] { "ISO 8601-1:2019, Date and time — Representations for information interchange." },
                "Monday-Friday work week; holidays are caller-supplied; no time zone or daylight-saving time.",
                "A date sequence that skips or duplicates a weekday under the stated week and holiday rules.",
                Evidence.DesignTool),

            new Theory(
                "stable-hashing",
                "Stable hashing",
                "A deterministic hash of a fixed input with a fixed salt and a fixed bucket count puts the key in the same bucket every run.",
                ComputerScience,
                new string[] { "Dietzfelbinger, M., Wegener, I. and Wormald, M. 1991. Hashing and Dynamic Allocation Sets." },
                "Deterministic for a fixed salt, key and bucket count; not cryptographic; bucket count is 1..1000000.",
                "The same salt, key and bucket count producing different buckets across runs.",
                Evidence.DesignTool),

            new Theory(
                "perceptual-difference-hash",
                "Perceptual difference hash",
                "A perceptual difference hash turns a small grayscale bitmap into a fingerprint whose differing bits mark local transitions, so near-identical images differ in few bits.",
                ComputerScience,
                new string[] { "Zauner, C. 2010. Implementation and Benchmarking of Perceptual Image Hash Functions." },
                "Requires a 72-byte 9x8 grayscale input; not robust to arbitrary color or layout changes.",
                "Two visually identical images producing different hashes or different images producing identical hashes.",
                Evidence.DesignTool)
        };

        /// <summary>
        /// The catalog, read once on first use.
        /// </summary>
        private static readonly Lazy<IReadOnlyList<Theory>> LoadedAll =
            new Lazy<IReadOnlyList<Theory>>(LoadAll);

        /// <summary>
        /// Gets every theory in the catalog, in definition order.
        /// </summary>
        public static IReadOnlyList<Theory> All
        {
            get { return LoadedAll.Value; }
        }

        /// <summary>
        /// Finds the theories whose domain is the given domain, in definition order.
        /// </summary>
        /// <param name="domain">The domain, for example <c>physics</c>.</param>
        /// <returns>The theories of that domain.</returns>
        /// <exception cref="ArgumentException">The domain is null or white space.</exception>
        public static IReadOnlyList<Theory> FindByDomain(string domain)
        {
            if (string.IsNullOrWhiteSpace(domain))
            {
                throw new ArgumentException("A domain is required.", nameof(domain));
            }

            return All.Where(theory => string.Equals(theory.Domain, domain, StringComparison.Ordinal)).ToList();
        }

        /// <summary>
        /// Finds the theories whose id, name, statement, domain or source contains the keyword, in
        /// definition order.
        /// </summary>
        /// <param name="keyword">The keyword to search for.</param>
        /// <returns>The matching theories.</returns>
        /// <exception cref="ArgumentException">The keyword is null or white space.</exception>
        public static IReadOnlyList<Theory> FindByKeyword(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
            {
                throw new ArgumentException("A keyword is required.", nameof(keyword));
            }

            return All.Where(theory => ContainsKeyword(theory, keyword)).ToList();
        }

        /// <summary>
        /// Finds one theory by its id. The match is ordinal and case-sensitive.
        /// </summary>
        /// <param name="id">The theory id, for example <c>keplers-laws-newtonian-gravity</c>.</param>
        /// <param name="theory">The theory, or null when no theory has that id.</param>
        /// <returns>True when the id is in the catalog.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="id"/> is null.</exception>
        public static bool TryFind(string id, out Theory? theory)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            theory = All.FirstOrDefault(
                candidate => string.Equals(candidate.Id, id, StringComparison.Ordinal));
            return theory != null;
        }

        /// <summary>
        /// Checks whether the keyword appears in the theory's id, name, statement, domain or source.
        /// </summary>
        /// <param name="theory">The theory to search in.</param>
        /// <param name="keyword">The keyword to find.</param>
        /// <returns>True when the keyword appears in any of those texts.</returns>
        private static bool ContainsKeyword(Theory theory, string keyword)
        {
            return theory.Id.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0
                || theory.Name.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0
                || theory.Statement.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0
                || theory.Domain.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0
                || theory.Sources.Any(source => source.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        /// <summary>
        /// Loads the catalog and checks that every id is stable and that the testing methods
        /// state an obligation and when it is legitimately N/A.
        /// </summary>
        /// <returns>The theories, in definition order.</returns>
        /// <exception cref="InvalidOperationException">Two theories share an id, or a testing method does not state its obligation and N/A rule.</exception>
        private static IReadOnlyList<Theory> LoadAll()
        {
            List<Theory> unique = new List<Theory>();
            System.Collections.Generic.HashSet<string> ids =
                new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            foreach (Theory theory in Entries)
            {
                if (!ids.Add(theory.Id))
                {
                    throw new InvalidOperationException("Duplicate theory id '" + theory.Id + "'.");
                }

                if (theory.Obligation != null && theory.NotApplicableWhen == null)
                {
                    throw new InvalidOperationException(
                        "Theory '" + theory.Id + "' states an obligation but no N/A rule.");
                }

                if (theory.NotApplicableWhen != null && theory.Obligation == null)
                {
                    throw new InvalidOperationException(
                        "Theory '" + theory.Id + "' states an N/A rule but no obligation.");
                }

                unique.Add(theory);
            }

            return unique.ToArray();
        }
    }
}
