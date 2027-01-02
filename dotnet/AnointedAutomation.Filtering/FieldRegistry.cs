// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq.Expressions;

namespace AnointedAutomation.Filtering
{
    /// <summary>
    /// Registers the fields callers may sort or filter on, each with a selector expression.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    public sealed class FieldRegistry<T>
    {
        private readonly Dictionary<string, LambdaExpression> _fields = new(StringComparer.Ordinal);

        /// <summary>
        /// Gets the registered selector for <paramref name="name"/>.
        /// </summary>
        /// <param name="name">The field name; ordinal, case-sensitive.</param>
        /// <returns>The registered selector.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.</exception>
        /// <exception cref="KeyNotFoundException">The field is not registered.</exception>
        public LambdaExpression GetField(string name)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name), "The field name must not be null.");
            }

            if (_fields.TryGetValue(name, out LambdaExpression? selector) && selector != null)
            {
                return selector;
            }

            throw new KeyNotFoundException("The field '" + name + "' is not registered.");
        }

        /// <summary>
        /// Registers a field by name with its selector expression.
        /// </summary>
        /// <param name="name">The field name; ordinal, case-sensitive, unique.</param>
        /// <param name="selector">The selector that extracts the field value from an item.</param>
        /// <typeparam name="TField">The field value type; one of string, int, long, decimal, double, bool, DateTime, DateTimeOffset, Guid, any enum, or Nullable&lt;T&gt; of one of those.</typeparam>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> or <paramref name="selector"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="name"/> is white space, or <paramref name="name"/> is already registered, or <typeparamref name="TField"/> is not a supported type.</exception>
        public void Register<TField>(string name, Expression<Func<T, TField>> selector)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name), "The field name must not be null.");
            }

            if (name.Length == 0 || name.Trim().Length == 0)
            {
                throw new ArgumentException("The field name must not be white space.", nameof(name));
            }

            if (selector == null)
            {
                throw new ArgumentNullException(nameof(selector), "The field selector must not be null.");
            }

            if (_fields.ContainsKey(name))
            {
                throw new ArgumentException("The field '" + name + "' is already registered.", nameof(name));
            }

            if (!IsSupportedType(typeof(TField)))
            {
                throw new ArgumentException("The field type '" + typeof(TField).FullName + "' is not supported.", nameof(selector));
            }

            _fields[name] = selector;
        }

        /// <summary>
        /// Tries to get the registered selector for <paramref name="name"/>.
        /// </summary>
        /// <param name="name">The field name; ordinal, case-sensitive.</param>
        /// <param name="selector">The registered selector, when found.</param>
        /// <returns>True when the field is registered.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.</exception>
        public bool TryGetField(string name, out LambdaExpression? selector)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name), "The field name must not be null.");
            }

            return _fields.TryGetValue(name, out selector);
        }

        private static bool IsBoolean(Type type)
        {
            return type == typeof(bool);
        }

        private static bool IsDateTime(Type type)
        {
            return type == typeof(DateTime) || type == typeof(DateTimeOffset);
        }

        private static bool IsFloating(Type type)
        {
            return type == typeof(decimal) || type == typeof(double);
        }

        private static bool IsGuid(Type type)
        {
            return type == typeof(Guid);
        }

        private static bool IsInteger(Type type)
        {
            return type == typeof(int) || type == typeof(long);
        }

        private static bool IsString(Type type)
        {
            return type == typeof(string);
        }

        private static bool IsSupportedType(Type type)
        {
            Type? underlying = Nullable.GetUnderlyingType(type);
            if (underlying == null)
            {
                underlying = type;
            }

            return IsSupportedUnderlying(underlying);
        }

        private static bool IsSupportedUnderlying(Type underlying)
        {
            return IsString(underlying)
                || IsInteger(underlying)
                || IsFloating(underlying)
                || IsBoolean(underlying)
                || IsDateTime(underlying)
                || IsGuid(underlying)
                || underlying.IsEnum;
        }
    }
}
