// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Optimization.Logging
{
    /// <summary>
    /// The structured properties of a log message. Pass one tuple directly (<c>("orderId", id)</c>) or several with
    /// <see cref="Of"/> (<c>LogProps.Of(("orderId", id), ("store", storeSlug))</c>).
    /// </summary>
    public readonly struct LogProps
    {
        private readonly (string Key, object? Value)[]? items;

        private LogProps((string Key, object? Value)[] items)
        {
            this.items = items;
        }

        internal (string Key, object? Value)[] Items
        {
            get
            {
                if (items == null)
                {
                    return Array.Empty<(string Key, object? Value)>();
                }
                return items;
            }
        }

        /// <summary>
        /// Creates a structured property set from key/value pairs; a null or empty key is ignored.
        /// </summary>
        /// <param name="items">The property pairs.</param>
        /// <returns>The property set.</returns>
        public static LogProps Of(params (string Key, object? Value)[] items)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }
            return new LogProps((ValueTuple<string, object?>[])items.Clone());
        }

        /// <summary>
        /// Packs a single call-site property pair.
        /// </summary>
        /// <param name="item">The property pair.</param>
        public static implicit operator LogProps((string Key, object? Value) item)
        {
            return Of(item);
        }
    }
}
