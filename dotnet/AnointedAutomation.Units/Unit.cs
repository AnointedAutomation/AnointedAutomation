// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;

namespace AnointedAutomation.Units
{
    /// <summary>
    /// One unit of measure: its symbol, dimension, SI scale and offset, and temperature kind.
    /// </summary>
    public sealed class Unit
    {
        /// <summary>
        /// Creates a unit and validates its inputs.
        /// </summary>
        /// <param name="symbol">The unit symbol, non-whitespace.</param>
        /// <param name="dimension">The dimension of the unit.</param>
        /// <param name="scaleToSi">The SI scale, finite and greater than zero.</param>
        /// <param name="offsetToSi">The SI offset, finite.</param>
        /// <param name="temperatureKind">The temperature kind of the unit.</param>
        /// <exception cref="ArgumentException"><paramref name="symbol"/> is null or whitespace.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="scaleToSi"/> is not finite or not greater than zero, or <paramref name="offsetToSi"/> is not finite.</exception>
        public Unit(string symbol, Dimension dimension, double scaleToSi, double offsetToSi, TemperatureKind temperatureKind)
        {
            Symbol = RequiredSymbol(symbol, nameof(symbol));
            Dimension = dimension;
            ScaleToSi = RequiredScale(scaleToSi, nameof(scaleToSi));
            OffsetToSi = RequiredOffset(offsetToSi, nameof(offsetToSi));
            TemperatureKind = temperatureKind;
        }

        /// <summary>The dimension of the unit.</summary>
        public Dimension Dimension { get; }

        /// <summary>Added to the scaled value to obtain the SI value.</summary>
        public double OffsetToSi { get; }

        /// <summary>Multiplies a value in this unit to obtain the SI value.</summary>
        public double ScaleToSi { get; }

        /// <summary>The unit symbol, for example <c>m</c> or <c>°C</c>.</summary>
        public string Symbol { get; }

        /// <summary>Whether the unit measures an absolute temperature or a temperature difference.</summary>
        public TemperatureKind TemperatureKind { get; }

        /// <summary>
        /// Creates a derived unit for a dimension, with unit scale and no offset.
        /// </summary>
        /// <param name="dimension">The derived dimension.</param>
        /// <returns>A unit whose symbol is built from the base symbols in the fixed order m, kg, s, K.</returns>
        internal static Unit Derived(Dimension dimension)
        {
            List<(string Symbol, sbyte Exponent)> parts = [];
            Append(parts, "m", dimension.LengthExponent);
            Append(parts, "kg", dimension.MassExponent);
            Append(parts, "s", dimension.TimeExponent);
            Append(parts, "K", dimension.TemperatureExponent);

            string symbol;
            if (parts.Count == 0)
            {
                symbol = "1";
            }
            else
            {
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < parts.Count; i++)
                {
                    if (i > 0)
                    {
                        builder.Append('*');
                    }

                    builder.Append(parts[i].Symbol);
                    if (parts[i].Exponent != 1)
                    {
                        builder.Append('^');
                        builder.Append(parts[i].Exponent);
                    }
                }

                symbol = builder.ToString();
            }

            return new Unit(symbol, dimension, 1.0, 0.0, TemperatureKind.None);
        }

        /// <summary>Adds a symbol and exponent to a unit name when the exponent is not zero.</summary>
        /// <param name="parts">The parts collected so far.</param>
        /// <param name="symbol">The base symbol.</param>
        /// <param name="exponent">The exponent.</param>
        private static void Append(List<(string Symbol, sbyte Exponent)> parts, string symbol, sbyte exponent)
        {
            if (exponent != 0)
            {
                parts.Add((symbol, exponent));
            }
        }

        /// <summary>Validates that an SI offset is finite.</summary>
        /// <param name="offsetToSi">The offset.</param>
        /// <param name="paramName">The name of the argument.</param>
        /// <returns>The offset.</returns>
        private static double RequiredOffset(double offsetToSi, string paramName)
        {
            if (double.IsNaN(offsetToSi) || double.IsInfinity(offsetToSi))
            {
                throw new ArgumentOutOfRangeException(paramName, offsetToSi, "The SI offset must be finite.");
            }

            return offsetToSi;
        }

        /// <summary>Validates that an SI scale is finite and positive.</summary>
        /// <param name="scaleToSi">The scale.</param>
        /// <param name="paramName">The name of the argument.</param>
        /// <returns>The scale.</returns>
        private static double RequiredScale(double scaleToSi, string paramName)
        {
            if (double.IsNaN(scaleToSi) || double.IsInfinity(scaleToSi) || scaleToSi <= 0.0)
            {
                throw new ArgumentOutOfRangeException(paramName, scaleToSi, "The SI scale must be finite and greater than zero.");
            }

            return scaleToSi;
        }

        /// <summary>Validates that a unit symbol is not blank.</summary>
        /// <param name="symbol">The symbol.</param>
        /// <param name="paramName">The name of the argument.</param>
        /// <returns>The symbol.</returns>
        private static string RequiredSymbol(string symbol, string paramName)
        {
            if (string.IsNullOrWhiteSpace(symbol))
            {
                throw new ArgumentException("The unit symbol must not be null or whitespace.", paramName);
            }

            return symbol;
        }
    }
}
