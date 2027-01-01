// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️


using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace AnointedAutomation.Algorithms
{
    /// <summary>
    /// Every algorithm in this assembly, read from the <see cref="AlgorithmAttribute"/> on each public static method.
    /// </summary>
    /// <remarks>
    /// The catalog and the <c>anointed-algo</c> calculator are optional layers on top of the library: every algorithm
    /// stays a plain public static method that any .NET code can call directly.
    /// </remarks>
    public static class AlgorithmCatalog
    {
        /// <summary>
        /// The catalog of this assembly, read once on first use.
        /// </summary>
        private static readonly Lazy<IReadOnlyList<AlgorithmInfo>> LoadedAll =
            new Lazy<IReadOnlyList<AlgorithmInfo>>(LoadAll);

        /// <summary>Gets every algorithm, sorted by <see cref="AlgorithmInfo.Name"/> (ordinal).</summary>
        public static IReadOnlyList<AlgorithmInfo> All
        {
            get { return LoadedAll.Value; }
        }

        /// <summary>
        /// Gets every algorithm with the given evidence level, in name order (ordinal).
        /// </summary>
        /// <param name="evidence">The evidence level to match.</param>
        /// <returns>The algorithms at that evidence level, possibly empty.</returns>
        /// <exception cref="ArgumentException"><paramref name="evidence"/> is not a defined value.</exception>
        public static IReadOnlyList<AlgorithmInfo> FindByEvidence(Evidence evidence)
        {
            if (!Enum.IsDefined(typeof(Evidence), evidence))
            {
                throw new ArgumentException(
                    "The evidence must be one of Proven, Empirical, Approximation, Folklore, DesignTool.",
                    nameof(evidence));
            }

            return All.Where(info => info.Evidence == evidence).ToList();
        }

        /// <summary>
        /// Gets every algorithm whose foundation is the given theory id, in name order (ordinal).
        /// </summary>
        /// <param name="foundation">The theory id, for example <c>linear-interpolation</c>.</param>
        /// <returns>The algorithms of that foundation, possibly empty.</returns>
        /// <exception cref="ArgumentException"><paramref name="foundation"/> is null or white space.</exception>
        public static IReadOnlyList<AlgorithmInfo> FindByFoundation(string foundation)
        {
            if (string.IsNullOrWhiteSpace(foundation))
            {
                throw new ArgumentException("A foundation is required.", nameof(foundation));
            }

            return All.Where(info => string.Equals(info.Foundation, foundation, StringComparison.Ordinal)).ToList();
        }

        /// <summary>
        /// Gets every algorithm whose real-world analog is exactly the given text, in name order (ordinal).
        /// </summary>
        /// <param name="realWorldAnalog">The analog text, for example <c>clock arithmetic</c>.</param>
        /// <returns>The algorithms with that analog, possibly empty.</returns>
        /// <exception cref="ArgumentException"><paramref name="realWorldAnalog"/> is null or white space.</exception>
        public static IReadOnlyList<AlgorithmInfo> FindByRealWorldAnalog(string realWorldAnalog)
        {
            if (string.IsNullOrWhiteSpace(realWorldAnalog))
            {
                throw new ArgumentException("A real-world analog is required.", nameof(realWorldAnalog));
            }

            return All.Where(info => string.Equals(info.RealWorldAnalog, realWorldAnalog, StringComparison.Ordinal)).ToList();
        }

        /// <summary>
        /// Finds one algorithm by its name. The match is ordinal and case-sensitive.
        /// </summary>
        /// <param name="name">The kebab-case name, for example <c>wrap-add</c>.</param>
        /// <param name="info">The algorithm, or null when no algorithm has that name.</param>
        /// <returns>True when the name is in the catalog.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.</exception>
        public static bool TryFind(string name, out AlgorithmInfo? info)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            IReadOnlyList<AlgorithmInfo> all = All;
            for (int i = 0; i < all.Count; i++)
            {
                if (string.Equals(all[i].Name, name, StringComparison.Ordinal))
                {
                    info = all[i];
                    return true;
                }
            }

            info = null;
            return false;
        }

        /// <summary>
        /// Builds a catalog from the given types. The public <see cref="All"/> uses this method over this assembly, and the
        /// tests use it as their seam to prove what a malformed algorithm does, so it stays inside the assembly.
        /// </summary>
        /// <param name="types">The types to scan for public static methods carrying [Algorithm].</param>
        /// <returns>The algorithms, sorted by name (ordinal).</returns>
        /// <exception cref="ArgumentNullException"><paramref name="types"/> is null.</exception>
        /// <exception cref="InvalidOperationException">
        /// Two algorithms share a name, an attributed method is not public static, or a parameter or the return type
        /// is not one of long, int, double, decimal, bool or string.
        /// </exception>
        internal static IReadOnlyList<AlgorithmInfo> Build(IEnumerable<Type> types)
        {
            if (types == null)
            {
                throw new ArgumentNullException(nameof(types));
            }

            List<AlgorithmInfo> found = new List<AlgorithmInfo>();
            Dictionary<string, AlgorithmInfo> byName = new Dictionary<string, AlgorithmInfo>(StringComparer.Ordinal);
            foreach (Type type in types)
            {
                // Inspect metadata for all declared methods so invalid private declarations are rejected.
                foreach (MethodInfo method in type.GetTypeInfo().DeclaredMethods)
                {
                    AlgorithmAttribute? attribute = method.GetCustomAttribute<AlgorithmAttribute>();
                    if (attribute == null)
                    {
                        continue;
                    }

                    ParameterInfo[] parameters = ValidateSignature(type, method, attribute);
                    if (byName.ContainsKey(attribute.Name))
                    {
                        throw new InvalidOperationException(
                            "Two algorithms share the name '" + attribute.Name + "', so a caller cannot say which one it wants.");
                    }

                    AlgorithmInfo info = new AlgorithmInfo(attribute, method, Array.AsReadOnly(parameters));
                    found.Add(info);
                    byName.Add(attribute.Name, info);
                }
            }

            found.Sort(CompareByName);
            return found.AsReadOnly();
        }

        /// <summary>
        /// Tells whether a type is accepted by the catalog: the six scalar types every algorithm may use, an
        /// <c>int[]</c> or <c>out int[]</c> parameter such as the one topological-sort needs, or a generic list or comparer
        /// such as the ones the generic Myers diff needs.
        /// </summary>
        /// <param name="type">The type to check.</param>
        /// <returns>True when the type is long, int, double, decimal, bool, string, int[], a by-reference int[], IReadOnlyList&lt;&gt; or IEqualityComparer&lt;&gt;.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="type"/> is null.</exception>
        internal static bool IsSupported(Type type)
        {
            if (type == null)
            {
                throw new ArgumentNullException(nameof(type));
            }

            Type checkType = type;
            if (checkType.IsByRef)
            {
                Type? elementType = checkType.GetElementType();
                if (elementType == null)
                {
                    return false;
                }

                checkType = elementType;
            }

            if (IsScalarOrIntArray(checkType))
            {
                return true;
            }

            if (!checkType.IsGenericType)
            {
                return false;
            }

            Type definition = checkType.GetGenericTypeDefinition();
            return definition == typeof(IReadOnlyList<>)
                || definition == typeof(IEqualityComparer<>);
        }

        /// <summary>
        /// Orders two algorithms by name, so the catalog reads the same on every run and every machine.
        /// </summary>
        /// <param name="left">One algorithm.</param>
        /// <param name="right">The other algorithm.</param>
        /// <returns>A negative number, zero or a positive number, as for any comparison.</returns>
        private static int CompareByName(AlgorithmInfo left, AlgorithmInfo right)
        {
            return string.CompareOrdinal(left.Name, right.Name);
        }

        private static bool IsScalarOrIntArray(Type type)
        {
            return type == typeof(long)
                || type == typeof(int)
                || type == typeof(double)
                || type == typeof(decimal)
                || type == typeof(bool)
                || type == typeof(string)
                || type == typeof(int[]);
        }

        /// <summary>
        /// Reads the catalog of this assembly.
        /// </summary>
        /// <returns>Every algorithm, sorted by name (ordinal).</returns>
        private static IReadOnlyList<AlgorithmInfo> LoadAll()
        {
            return Build(typeof(AlgorithmCatalog).Assembly.GetTypes());
        }

        private static ParameterInfo[] ValidateSignature(Type type, MethodInfo method, AlgorithmAttribute attribute)
        {
            if (!method.IsPublic || !method.IsStatic)
            {
                throw new InvalidOperationException(
                    "The algorithm '" + attribute.Name + "' is on " + type.FullName + "." + method.Name
                    + ", which must be a public static method so a caller can run it.");
            }

            if (attribute.inProcessOnly)
            {
                return method.GetParameters();
            }

            if (!IsSupported(method.ReturnType))
            {
                throw new InvalidOperationException(
                    "The algorithm '" + attribute.Name + "' returns " + method.ReturnType.Name
                    + ", which cannot cross a command line. Use long, int, double, decimal, bool, string, int[], IReadOnlyList<> or IEqualityComparer<>.");
            }

            ParameterInfo[] parameters = method.GetParameters();
            for (int p = 0; p < parameters.Length; p++)
            {
                if (!IsSupported(parameters[p].ParameterType))
                {
                    throw new InvalidOperationException(
                        "The algorithm '" + attribute.Name + "' takes a parameter of type "
                        + parameters[p].ParameterType.Name
                        + ", which cannot cross a command line. Use long, int, double, decimal, bool, string, int[], IReadOnlyList<> or IEqualityComparer<>.");
                }
            }

            return parameters;
        }
    }
}
