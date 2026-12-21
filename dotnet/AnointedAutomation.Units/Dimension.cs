// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Units
{
    /// <summary>
    /// The dimension of a quantity, as four sbyte exponents over length, mass, time and temperature.
    /// </summary>
    public readonly struct Dimension : IEquatable<Dimension>
    {
        /// <summary>No dimension: a pure number.</summary>
        public static readonly Dimension Dimensionless = new(0, 0, 0, 0);

        /// <summary>Length: meters.</summary>
        public static readonly Dimension Length = new(1, 0, 0, 0);

        /// <summary>Mass: kilograms.</summary>
        public static readonly Dimension Mass = new(0, 1, 0, 0);

        /// <summary>Temperature: kelvins.</summary>
        public static readonly Dimension Temperature = new(0, 0, 0, 1);

        /// <summary>Time: seconds.</summary>
        public static readonly Dimension Time = new(0, 0, 1, 0);

        /// <summary>
        /// Creates a dimension from the four base exponents.
        /// </summary>
        /// <param name="length">The exponent of the length dimension.</param>
        /// <param name="mass">The exponent of the mass dimension.</param>
        /// <param name="time">The exponent of the time dimension.</param>
        /// <param name="temperature">The exponent of the temperature dimension.</param>
        public Dimension(sbyte length, sbyte mass, sbyte time, sbyte temperature)
        {
            LengthExponent = length;
            MassExponent = mass;
            TimeExponent = time;
            TemperatureExponent = temperature;
        }

        /// <summary>The exponent of the length dimension (meters).</summary>
        public sbyte LengthExponent { get; }

        /// <summary>The exponent of the mass dimension (kilograms).</summary>
        public sbyte MassExponent { get; }

        /// <summary>The exponent of the temperature dimension (kelvins).</summary>
        public sbyte TemperatureExponent { get; }

        /// <summary>The exponent of the time dimension (seconds).</summary>
        public sbyte TimeExponent { get; }

        /// <summary>
        /// Multiplies two dimensions by adding their exponents.
        /// </summary>
        /// <param name="left">The left-hand dimension.</param>
        /// <param name="right">The right-hand dimension.</param>
        /// <returns>The combined dimension.</returns>
        /// <exception cref="OverflowException">A combined exponent does not fit in an <see cref="sbyte"/>.</exception>
        public static Dimension operator *(Dimension left, Dimension right) =>
            new Dimension(
                checked((sbyte)(left.LengthExponent + right.LengthExponent)),
                checked((sbyte)(left.MassExponent + right.MassExponent)),
                checked((sbyte)(left.TimeExponent + right.TimeExponent)),
                checked((sbyte)(left.TemperatureExponent + right.TemperatureExponent)));

        /// <summary>
        /// Divides two dimensions by subtracting the right-hand exponents.
        /// </summary>
        /// <param name="left">The dividend dimension.</param>
        /// <param name="right">The divisor dimension.</param>
        /// <returns>The resulting dimension.</returns>
        /// <exception cref="OverflowException">A resulting exponent does not fit in an <see cref="sbyte"/>.</exception>
        public static Dimension operator /(Dimension left, Dimension right) =>
            new Dimension(
                checked((sbyte)(left.LengthExponent - right.LengthExponent)),
                checked((sbyte)(left.MassExponent - right.MassExponent)),
                checked((sbyte)(left.TimeExponent - right.TimeExponent)),
                checked((sbyte)(left.TemperatureExponent - right.TemperatureExponent)));

        /// <summary>
        /// Determines whether two dimensions are equal.
        /// </summary>
        /// <param name="left">The left-hand dimension.</param>
        /// <param name="right">The right-hand dimension.</param>
        /// <returns><c>true</c> when all four exponents match, otherwise <c>false</c>.</returns>
        public static bool operator ==(Dimension left, Dimension right) => left.Equals(right);

        /// <summary>
        /// Determines whether two dimensions differ.
        /// </summary>
        /// <param name="left">The left-hand dimension.</param>
        /// <param name="right">The right-hand dimension.</param>
        /// <returns><c>true</c> when any exponent differs, otherwise <c>false</c>.</returns>
        public static bool operator !=(Dimension left, Dimension right) => !left.Equals(right);

        /// <summary>
        /// Determines whether this dimension equals another dimension.
        /// </summary>
        /// <param name="other">The dimension to compare.</param>
        /// <returns><c>true</c> when all four exponents match, otherwise <c>false</c>.</returns>
        public bool Equals(Dimension other) =>
            LengthExponent == other.LengthExponent && MassExponent == other.MassExponent && TimeExponent == other.TimeExponent && TemperatureExponent == other.TemperatureExponent;

        /// <summary>
        /// Determines whether this dimension equals an object.
        /// </summary>
        /// <param name="obj">The object to compare.</param>
        /// <returns><c>true</c> when <paramref name="obj"/> is a dimension with the same exponents.</returns>
        public override bool Equals(object? obj)
        {
            Dimension? other = obj as Dimension?;
            if (other == null)
            {
                return false;
            }

            return Equals(other.Value);
        }

        /// <summary>
        /// The hash code of this dimension.
        /// </summary>
        /// <returns>A hash code computed from the four exponents.</returns>
        public override int GetHashCode() => HashCode.Combine(LengthExponent, MassExponent, TimeExponent, TemperatureExponent);

        /// <summary>
        /// The dimension as text, for debugging.
        /// </summary>
        /// <returns>The four exponents, comma-separated.</returns>
        public override string ToString() => LengthExponent + "," + MassExponent + "," + TimeExponent + "," + TemperatureExponent;
    }
}
