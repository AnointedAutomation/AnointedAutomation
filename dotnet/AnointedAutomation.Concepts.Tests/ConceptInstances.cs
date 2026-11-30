// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
// Stewarded by Alexander Fields

using System;

namespace AnointedAutomation.Concepts.Tests
{
    /// <summary>
    /// Creates one instance of a concrete type found by reflection, failing the test when none is produced.
    /// </summary>
    internal static class ConceptInstances
    {
        /// <summary>
        /// Creates an instance through the type's public parameterless constructor.
        /// </summary>
        /// <typeparam name="T">The base type the instance is used as.</typeparam>
        /// <param name="type">The concrete type to create.</param>
        /// <returns>The new instance.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the activator produces no instance.</exception>
        internal static T Create<T>(Type type)
            where T : class
        {
            object? created = Activator.CreateInstance(type);
            if (created == null)
            {
                throw new InvalidOperationException("Activator returned no instance for " + type.FullName + ".");
            }

            return (T)created;
        }
    }
}
