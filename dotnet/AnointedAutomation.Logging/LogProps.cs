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

        /// <summary>Groups up to four properties. Later values override earlier keys.</summary>
        public static LogProps Of((string Key, object? Value) first, (string Key, object? Value) second = default,
            (string Key, object? Value) third = default, (string Key, object? Value) fourth = default)
        {
            return new LogProps(LogMessage.Pack(first, second, third, fourth));
        }

        /// <summary>Accepts a single inline property without an explicit group.</summary>
        public static implicit operator LogProps((string Key, object? Value) property)
        {
            return Of(property);
        }
    }
}
