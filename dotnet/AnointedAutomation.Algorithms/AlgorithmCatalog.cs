// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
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
                AddType(found, byName, type);
            }

            found.Sort(CompareByName);
            return found.AsReadOnly();
        }

        /// <summary>
        /// Tells whether a type can cross a command line: the six scalar types every algorithm may use, plus an
        /// <c>int[]</c> or <c>out int[]</c> parameter such as the one topological-sort needs.
        /// </summary>
        /// <param name="type">The type to check.</param>
        /// <returns>True when the type is long, int, double, decimal, bool, string, int[] or a by-reference int[].</returns>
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

            return checkType == typeof(long)
                || checkType == typeof(int)
                || checkType == typeof(double)
                || checkType == typeof(decimal)
                || checkType == typeof(bool)
                || checkType == typeof(string)
                || checkType == typeof(int[]);
        }

        /// <summary>
        /// Adds every attributed method declared on one type to the catalog, refusing malformed algorithms.
        /// </summary>
        /// <param name="found">The catalog being built.</param>
        /// <param name="byName">The names already added.</param>
        /// <param name="type">The type to scan.</param>
        private static void AddType(List<AlgorithmInfo> found, Dictionary<string, AlgorithmInfo> byName, Type type)
        {
            foreach (MethodInfo method in type.GetTypeInfo().DeclaredMethods)
            {
                AlgorithmAttribute? attribute = method.GetCustomAttribute<AlgorithmAttribute>();
                if (attribute == null)
                {
                    continue;
                }
                ValidateMethod(type, method, attribute);
                ParameterInfo[] parameters = method.GetParameters();
                ValidateParameters(attribute, parameters);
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

        /// <summary>
        /// Reads the catalog of this assembly.
        /// </summary>
        /// <returns>Every algorithm, sorted by name (ordinal).</returns>
        private static IReadOnlyList<AlgorithmInfo> LoadAll()
        {
            return Build(typeof(AlgorithmCatalog).Assembly.GetTypes());
        }

        /// <summary>
        /// Checks that an attributed method is public and static and returns a type a command line can print.
        /// </summary>
        /// <param name="type">The type that declares the method.</param>
        /// <param name="method">The attributed method.</param>
        /// <param name="attribute">The algorithm description on the method.</param>
        private static void ValidateMethod(Type type, MethodInfo method, AlgorithmAttribute attribute)
        {
            if (!method.IsPublic || !method.IsStatic)
            {
                throw new InvalidOperationException(
                    "The algorithm '" + attribute.Name + "' is on " + type.FullName + "." + method.Name
                    + ", which must be a public static method so a caller can run it.");
            }
            if (!IsSupported(method.ReturnType))
            {
                throw new InvalidOperationException(
                    "The algorithm '" + attribute.Name + "' returns " + method.ReturnType.Name
                    + ", which cannot cross a command line. Use long, int, double, decimal, bool, string or int[].");
            }
        }

        /// <summary>
        /// Checks that every parameter type can cross a command line.
        /// </summary>
        /// <param name="attribute">The algorithm description on the method.</param>
        /// <param name="parameters">The method parameters.</param>
        private static void ValidateParameters(AlgorithmAttribute attribute, ParameterInfo[] parameters)
        {
            for (int p = 0; p < parameters.Length; p++)
            {
                if (!IsSupported(parameters[p].ParameterType))
                {
                    throw new InvalidOperationException(
                        "The algorithm '" + attribute.Name + "' takes a parameter of type "
                        + parameters[p].ParameterType.Name
                        + ", which cannot cross a command line. Use long, int, double, decimal, bool, string or int[].");
                }
            }
        }
    }
}
