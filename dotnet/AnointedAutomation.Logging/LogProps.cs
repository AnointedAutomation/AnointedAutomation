// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Optimization.Logging
{
    /// <summary>Structured properties supplied together at one logging call site.</summary>
    public readonly struct LogProps
    {
        private LogProps((string Key, object? Value)[] values)
        {
            Values = values;
        }

        internal (string Key, object? Value)[]? Values { get; }

        /// <summary>Groups properties in order. Later values override earlier keys when logged.</summary>
        public static LogProps Of(params (string Key, object? Value)[] items)
        {
            if (items == null) throw new System.ArgumentNullException(nameof(items));
            return new LogProps(System.Array.FindAll(items, item => !string.IsNullOrEmpty(item.Key)));
        }

        /// <summary>Accepts a single inline property without an explicit group.</summary>
        public static implicit operator LogProps((string Key, object? Value) property)
        {
            return Of(property);
        }
    }
}
