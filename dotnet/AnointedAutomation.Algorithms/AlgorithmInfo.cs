// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Reflection;

namespace AnointedAutomation.Algorithms
{
    /// <summary>
    /// One algorithm in the catalog: what its <see cref="AlgorithmAttribute"/> says, plus the method that runs it.
    /// </summary>
    public sealed class AlgorithmInfo
    {
        /// <summary>
        /// Creates the entry for one attributed method.
        /// </summary>
        /// <param name="attribute">The description the method carries.</param>
        /// <param name="method">The public static method that runs the algorithm.</param>
        /// <param name="parameters">The parameters of the method, in declaration order.</param>
        internal AlgorithmInfo(AlgorithmAttribute attribute, MethodInfo method, IReadOnlyList<ParameterInfo> parameters)
        {
            Name = attribute.Name;
            Pattern = attribute.Pattern;
            Inputs = attribute.Inputs;
            Output = attribute.Output;
            Example = attribute.Example;
            inProcessOnly = attribute.inProcessOnly;
            Method = method;
            Parameters = parameters;
        }

        /// <summary>Gets one worked example.</summary>
        public string Example { get; }

        /// <summary>
        /// Gets whether the algorithm runs only inside a .NET process (its types cannot cross a command line), so a
        /// command-line tool must not list or run it.
        /// </summary>
        public bool inProcessOnly { get; }

        /// <summary>Gets the parameters, with their types and limits, in plain words.</summary>
        public string Inputs { get; }

        /// <summary>Gets the public static method that runs the algorithm.</summary>
        public MethodInfo Method { get; }

        /// <summary>Gets the kebab-case name, for example <c>wrap-add</c>.</summary>
        public string Name { get; }

        /// <summary>Gets the result and its range, in plain words.</summary>
        public string Output { get; }

        /// <summary>Gets the parameters of <see cref="Method"/>, in declaration order.</summary>
        public IReadOnlyList<ParameterInfo> Parameters { get; }

        /// <summary>Gets the real-world pattern the algorithm solves, in plain words.</summary>
        public string Pattern { get; }
    }
}
