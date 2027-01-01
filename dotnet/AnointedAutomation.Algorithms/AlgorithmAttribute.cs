// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️


using System;

namespace AnointedAutomation.Algorithms
{
    /// <summary>
    /// Describes one algorithm in plain words, so people and tools can find it by the real-world pattern it solves.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
    public sealed class AlgorithmAttribute : Attribute
    {
        /// <summary>
        /// Creates the attribute for a foundation and its citation, using the foundation's own boundary and the
        /// Proven evidence level.
        /// </summary>
        /// <param name="name">The kebab-case name, unique in the assembly, for example <c>wrap-add</c>.</param>
        /// <param name="pattern">When to use the algorithm, in plain words.</param>
        /// <param name="inputs">The parameters, for example <c>value (long), step (long), size (long &gt; 0)</c>.</param>
        /// <param name="output">The result, for example <c>long in [0, size)</c>.</param>
        /// <param name="example">One worked example, for example <c>wrap-add 11 3 12 =&gt; 2</c>.</param>
        /// <param name="foundation">The theory id from <c>AnointedAutomation.Foundations.TheoryCatalog</c>.</param>
        /// <param name="source">A citation: a DOI, paper, specification or URL.</param>
        public AlgorithmAttribute(
            string name,
            string pattern,
            string inputs,
            string output,
            string example,
            string foundation,
            string source)
            : this(
                name,
                pattern,
                inputs,
                output,
                example,
                foundation,
                source,
                "The boundary is the foundation's own boundary.",
                Evidence.Proven)
        {
        }

        /// <summary>
        /// Creates the attribute and checks every text it carries.
        /// </summary>
        /// <param name="name">The kebab-case name, unique in the assembly, for example <c>wrap-add</c>.</param>
        /// <param name="pattern">When to use the algorithm, in plain words.</param>
        /// <param name="inputs">The parameters, for example <c>value (long), step (long), size (long &gt; 0)</c>.</param>
        /// <param name="output">The result, for example <c>long in [0, size)</c>.</param>
        /// <param name="example">One worked example, for example <c>wrap-add 11 3 12 =&gt; 2</c>.</param>
        /// <param name="foundation">The theory id from <c>AnointedAutomation.Foundations.TheoryCatalog</c>, for example <c>keplers-laws-newtonian-gravity</c>.</param>
        /// <param name="source">A citation: a DOI, paper, specification or URL.</param>
        /// <param name="boundary">Where the foundation stops holding, for example <c>two-body only; ignores perturbations</c>.</param>
        /// <param name="evidence">How the foundation is supported.</param>
        /// <param name="realWorldAnalog">An optional natural process or system the algorithm models.</param>
        /// <exception cref="ArgumentException">A required text is null or whitespace, the name is not kebab-case, the evidence is not defined, or the real-world analog is blank.</exception>
        public AlgorithmAttribute(
            string name,
            string pattern,
            string inputs,
            string output,
            string example,
            string foundation,
            string source,
            string boundary,
            Evidence evidence,
            string? realWorldAnalog = null)
        {
            Name = Required(name, nameof(name));
            Pattern = Required(pattern, nameof(pattern));
            Inputs = Required(inputs, nameof(inputs));
            Output = Required(output, nameof(output));
            Example = Required(example, nameof(example));
            Foundation = Required(foundation, nameof(foundation));
            Source = Required(source, nameof(source));
            Boundary = Required(boundary, nameof(boundary));
            if (!Enum.IsDefined(typeof(Evidence), evidence))
            {
                throw new ArgumentException(
                    "The evidence must be one of Proven, Empirical, Approximation, Folklore, DesignTool.",
                    nameof(evidence));
            }

            Evidence = evidence;
            RealWorldAnalog = string.IsNullOrWhiteSpace(realWorldAnalog) ? null : realWorldAnalog;
            if (!IsKebabCase(Name))
            {
                throw new ArgumentException(
                    "The algorithm name must be kebab-case, for example wrap-add, but it is '" + Name + "'.",
                    nameof(name));
            }
        }

        /// <summary>Gets where the foundation stops holding.</summary>
        public string Boundary { get; }

        /// <summary>Gets how the foundation is supported.</summary>
        public Evidence Evidence { get; }

        /// <summary>Gets one worked example.</summary>
        public string Example { get; }

        /// <summary>Gets the theory id from <c>AnointedAutomation.Foundations.TheoryCatalog</c> that grounds the algorithm.</summary>
        public string Foundation { get; }

        /// <summary>
        /// Gets or sets whether the algorithm runs only inside a .NET process, because its parameters or result (an
        /// interface, a callback, a task) cannot cross a command line. The catalog lists such an algorithm with
        /// <see cref="AlgorithmInfo.inProcessOnly"/> set and skips its command-line type check; command-line tools must
        /// not offer it. Off unless the attribute names it, so a shell type mistake is still refused.
        /// </summary>
        public bool inProcessOnly { get; set; }

        /// <summary>Gets the parameters, with their types and limits, in plain words.</summary>
        public string Inputs { get; }

        /// <summary>Gets the kebab-case name, unique in the assembly.</summary>
        public string Name { get; }

        /// <summary>Gets the result and its range, in plain words.</summary>
        public string Output { get; }

        /// <summary>Gets the real-world pattern the algorithm solves, in plain words.</summary>
        public string Pattern { get; }

        /// <summary>Gets an optional natural process or system the algorithm models.</summary>
        public string? RealWorldAnalog { get; }

        /// <summary>Gets the citation for the foundation: a DOI, paper, specification or URL.</summary>
        public string Source { get; }

        /// <summary>
        /// Tells whether a name is kebab-case: lower-case letters and digits in groups of one or more, joined by single
        /// hyphens, as in <c>wrap-add</c>.
        /// </summary>
        /// <param name="name">The name to check.</param>
        /// <returns>True when the name is kebab-case.</returns>
        private static bool IsKebabCase(string name)
        {
            bool lastWasHyphen = true;
            for (int i = 0; i < name.Length; i++)
            {
                char character = name[i];
                if (character == '-')
                {
                    if (lastWasHyphen)
                    {
                        return false;
                    }

                    lastWasHyphen = true;
                    continue;
                }

                bool isLower = character >= 'a' && character <= 'z';
                bool isDigit = character >= '0' && character <= '9';
                if (!isLower && !isDigit)
                {
                    return false;
                }

                lastWasHyphen = false;
            }

            return !lastWasHyphen;
        }

        /// <summary>
        /// Checks a text and returns it, so a half-filled attribute fails where it is written rather than in the catalog.
        /// </summary>
        /// <param name="text">The text to check.</param>
        /// <param name="parameterName">The parameter name, used in the error message.</param>
        /// <returns>The text.</returns>
        /// <exception cref="ArgumentException">The text is null or white space.</exception>
        private static string Required(string text, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException("The algorithm description needs a " + parameterName + " text.", parameterName);
            }

            return text;
        }
    }
}
