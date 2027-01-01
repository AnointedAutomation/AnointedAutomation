// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq.Expressions;

namespace AnointedAutomation.Filtering
{
    /// <summary>
    /// Information about a registered filterable field.
    /// </summary>
    public sealed class RegisteredField
    {
        /// <summary>
        /// Creates a new RegisteredField.
        /// </summary>
        /// <param name="name">The field name.</param>
        /// <param name="valueType">The type of the field value.</param>
        /// <param name="selector">The selector expression for the field.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="name"/> or <paramref name="selector"/> == null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is whitespace.</exception>
        public RegisteredField(string name, Type valueType, LambdaExpression selector)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Field name must not be whitespace.", nameof(name));
            }

            if (valueType == null)
            {
                throw new ArgumentNullException(nameof(valueType));
            }

            if (selector == null)
            {
                throw new ArgumentNullException(nameof(selector));
            }

            Name = name;
            ValueType = valueType;
            Selector = selector;
        }

        /// <summary>
        /// Gets the field name.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets the selector expression for the field.
        /// </summary>
        public LambdaExpression Selector { get; }

        /// <summary>
        /// Gets the type of the field value.
        /// </summary>
        public Type ValueType { get; }
    }
}