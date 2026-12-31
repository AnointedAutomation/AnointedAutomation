// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Filtering
{
    /// <summary>
    /// Applies registered sort keys to an <see cref="IQueryable{T}"/> using LINQ <c>OrderBy</c>/<c>ThenBy</c> expression trees.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    public sealed class SortApplier<T>
    {
        private readonly FieldRegistry<T> _registry;

        /// <summary>
        /// Creates the applier for <paramref name="registry"/>.
        /// </summary>
        /// <param name="registry">The field registry; must not be null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="registry"/> is null.</exception>
        public SortApplier(FieldRegistry<T> registry)
        {
            if (registry == null)
            {
                throw new ArgumentNullException(nameof(registry), "The field registry must not be null.");
            }

            _registry = registry;
        }

        /// <summary>
        /// Orders <paramref name="source"/> by <paramref name="keys"/> in key order.
        /// </summary>
        /// <param name="source">The query to order; must not be null.</param>
        /// <param name="keys">The sort keys; must not be null or empty.</param>
        /// <returns>An ordered queryable; ties keep source order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="keys"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="keys"/> is empty, or a field is duplicated.</exception>
        /// <exception cref="FilterValidationException">A field is not registered.</exception>
        public IOrderedQueryable<T> Apply(IQueryable<T> source, IReadOnlyList<SortKey> keys)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source), "The source query must not be null.");
            }

            if (keys == null)
            {
                throw new ArgumentNullException(nameof(keys), "The sort keys must not be null.");
            }

            if (keys.Count == 0)
            {
                throw new ArgumentException("At least one sort key is required.", nameof(keys));
            }

            HashSet<string> seen = new(StringComparer.Ordinal);
            foreach (SortKey key in keys)
            {
                if (key == null)
                {
                    throw new ArgumentNullException(nameof(keys), "A sort key must not be null.");
                }

                if (!seen.Add(key.Field))
                {
                    throw new ArgumentException("The sort field '" + key.Field + "' is registered more than once.", nameof(keys));
                }

                if (!_registry.TryGetField(key.Field, out _))
                {
                    throw new FilterValidationException(new List<ValidationError>
                    {
                        new ValidationError("root", key.Field, "UnknownField", "The field '" + key.Field + "' is not registered.")
                    });
                }
            }

            IQueryable<T> query = source;
            bool first = true;
            foreach (SortKey key in keys)
            {
                LambdaExpression selector = _registry.GetField(key.Field);
                Type fieldType = selector.ReturnType;

                MethodInfo method = FindOrderMethod(key.Direction, first).MakeGenericMethod(typeof(T), fieldType);
                object? result = method.Invoke(null, new object?[] { query, selector });
                query = (IQueryable<T>)result!;
                first = false;
            }

            return (IOrderedQueryable<T>)query;
        }

        private static MethodInfo FindOrderMethod(SortDirection direction, bool first)
        {
            string name = first ? "OrderBy" : "ThenBy";
            if (direction == SortDirection.Descending)
            {
                name += "Descending";
            }

            return typeof(Queryable)
                .GetMethods()
                .First(m => m.Name != null && string.Equals(m.Name, name, StringComparison.Ordinal) && m.IsGenericMethodDefinition && m.GetParameters().Length == 2);
        }
    }
}
