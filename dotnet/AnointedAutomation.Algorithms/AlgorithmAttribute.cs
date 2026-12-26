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
        /// Creates the attribute and checks every text it carries.
        /// </summary>
        /// <param name="name">The kebab-case name, unique in the assembly, for example <c>wrap-add</c>.</param>
        /// <param name="pattern">When to use the algorithm, in plain words.</param>
        /// <param name="inputs">The parameters, for example <c>value (long), step (long), size (long &gt; 0)</c>.</param>
        /// <param name="output">The result, for example <c>long in [0, size)</c>.</param>
        /// <param name="example">One worked example, for example <c>wrap-add 11 3 12 =&gt; 2</c>.</param>
        /// <exception cref="ArgumentException">A text is null or whitespace, or the name is not kebab-case.</exception>
        public AlgorithmAttribute(string name, string pattern, string inputs, string output, string example)
        {
            Name = Required(name, nameof(name));
            Pattern = Required(pattern, nameof(pattern));
            Inputs = Required(inputs, nameof(inputs));
            Output = Required(output, nameof(output));
            Example = Required(example, nameof(example));
            if (!IsKebabCase(Name))
            {
                throw new ArgumentException(
                    "The algorithm name must be kebab-case, for example wrap-add, but it is '" + Name + "'.",
                    nameof(name));
            }
        }

        /// <summary>Gets one worked example.</summary>
        public string Example { get; }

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
