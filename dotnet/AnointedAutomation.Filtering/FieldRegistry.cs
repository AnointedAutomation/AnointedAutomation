// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq.Expressions;

namespace AnointedAutomation.Filtering
{
    /// <summary>
    /// Registry of explicitly filterable fields for a type T.
    /// </summary>
    public sealed class FieldRegistry<T>
    {
        private readonly Dictionary<string, RegisteredField> _fields = new Dictionary<string, RegisteredField>(StringComparer.Ordinal);

        /// <summary>
        /// Registers a field selector expression for filtering.
        /// </summary>
        /// <typeparam name="TValue">The type of the field value.</typeparam>
        /// <param name="name">The ordinal, case-sensitive field name.</param>
        /// <param name="selector">An expression selecting the field from an instance of T.</param>
        /// <returns>This FieldRegistry instance, for fluent configuration.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="name"/> == null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is whitespace, or when <paramref name="selector"/> == null, or when the field type is not supported.</exception>
        public FieldRegistry<T> Register<TValue>(string name, Expression<Func<T, TValue>> selector)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Field name must not be whitespace.", nameof(name));
            }

            if (selector == null)
            {
                throw new ArgumentNullException(nameof(selector));
            }

            Type? underlyingType = Nullable.GetUnderlyingType(typeof(TValue));
            Type effectiveType;
            if (underlyingType != null)
            {
                effectiveType = underlyingType;
            }
            else
            {
                effectiveType = typeof(TValue);
            }

            if (!IsSupportedType(effectiveType))
            {
                throw new ArgumentException("Unsupported field type '" + effectiveType.Name + "'. Supported types: string, int, long, decimal, double, bool, DateTime, DateTimeOffset, Guid, and any enum.",
                    nameof(selector));
            }

            if (_fields.ContainsKey(name))
            {
                throw new ArgumentException("A field with the name '" + name + "' is already registered.", nameof(name));
            }

            RegisteredField registered = new RegisteredField(name, effectiveType, selector);
            _fields[name] = registered;
            return this;
        }

        /// <summary>
        /// Attempts to retrieve a registered field by name.
        /// </summary>
        /// <param name="name">The ordinal, case-sensitive field name.</param>
        /// <param name="field">When this method returns true, the registered field information; otherwise null.</param>
        /// <returns>true when the field is registered; false otherwise.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="name"/> == null.</exception>
        public bool TryGetField(string name, out RegisteredField? field)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            return _fields.TryGetValue(name, out field);
        }

        private static bool IsSupportedType(Type type)
        {
            if (type == typeof(string))
            {
                return true;
            }

            if (type == typeof(int) || type == typeof(long) || type == typeof(decimal) || type == typeof(double) || type == typeof(bool))
            {
                return true;
            }

            if (type == typeof(Guid))
            {
                return true;
            }

            if (type.IsEnum)
            {
                return true;
            }

            Type? underlying = Nullable.GetUnderlyingType(type);
            if (underlying != null)
            {
                return IsSupportedType(underlying);
            }

            return false;
        }
    }
}