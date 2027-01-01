// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;

namespace AnointedAutomation.Units
{
    /// <summary>
    /// A typed quantity: a double value in an explicit unit.
    /// </summary>
    public readonly struct Quantity
    {
        /// <summary>
        /// Creates a quantity and validates its inputs.
        /// </summary>
        /// <param name="value">The value, must be finite.</param>
        /// <param name="unit">The unit, must not be null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="unit"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is NaN or infinite.</exception>
        public Quantity(double value, Unit unit)
        {
            if (unit == null)
            {
                throw new ArgumentNullException(nameof(unit), "The unit must not be null.");
            }

            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "The value must be finite.");
            }

            Value = value;
            Unit = unit;
        }

        /// <summary>The unit of the quantity.</summary>
        public Unit Unit { get; }

        /// <summary>The value of the quantity, in its unit.</summary>
        public double Value { get; }

        /// <summary>
        /// Converts the quantity to a target unit.
        /// </summary>
        /// <param name="target">The target unit.</param>
        /// <returns>The same quantity expressed in the target unit.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="target"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The units have different dimensions or different temperature kinds.</exception>
        public Quantity ConvertTo(Unit target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target), "The target unit must not be null.");
            }

            if (!Unit.Dimension.Equals(target.Dimension))
            {
                throw new InvalidOperationException(
                    "Cannot convert from " + Unit.Symbol + " to " + target.Symbol +
                    ": the dimensions differ (" + Unit.Dimension + " versus " + target.Dimension + ").");
            }

            if (Unit.TemperatureKind != target.TemperatureKind)
            {
                throw new InvalidOperationException(
                    "Cannot convert from " + Unit.Symbol + " to " + target.Symbol +
                    ": absolute temperatures and temperature differences cannot be converted into each other.");
            }

            double si = ToSi(this);
            double result = FromSi(si, target);
            return new Quantity(result, target);
        }

        /// <summary>
        /// Adds two quantities.
        /// </summary>
        /// <param name="left">The left-hand quantity.</param>
        /// <param name="right">The right-hand quantity.</param>
        /// <returns>The sum, in the unit of the absolute operand when one operand is an absolute temperature,
        /// otherwise in the left operand's unit.</returns>
        /// <exception cref="ArgumentNullException">Either unit is null.</exception>
        /// <exception cref="InvalidOperationException">The dimensions differ, or both operands are absolute temperatures.</exception>
        public static Quantity operator +(Quantity left, Quantity right)
        {
            RequireUnit(left.Unit, nameof(left));
            RequireUnit(right.Unit, nameof(right));

            if (!left.Unit.Dimension.Equals(right.Unit.Dimension))
            {
                throw new InvalidOperationException(
                    "Cannot add " + left.Unit.Symbol + " and " + right.Unit.Symbol +
                    ": the dimensions differ (" + left.Unit.Dimension + " versus " + right.Unit.Dimension + ").");
            }

            if (left.Unit.TemperatureKind == TemperatureKind.Absolute && right.Unit.TemperatureKind == TemperatureKind.Absolute)
            {
                throw new InvalidOperationException(
                    "Cannot add " + left.Unit.Symbol + " and " + right.Unit.Symbol +
                    ": two absolute temperatures cannot be added.");
            }

            double resultSi = ToSi(left) + ToSi(right);
            Unit resultUnit = AdditionResultUnit(left, right);
            return new Quantity(FromSi(resultSi, resultUnit), resultUnit);
        }

        /// <summary>
        /// Subtracts two quantities.
        /// </summary>
        /// <param name="left">The left-hand quantity.</param>
        /// <param name="right">The right-hand quantity.</param>
        /// <returns>The difference: a temperature difference when both operands are absolute temperatures,
        /// otherwise in the left operand's unit.</returns>
        /// <exception cref="ArgumentNullException">Either unit is null.</exception>
        /// <exception cref="InvalidOperationException">The dimensions differ, or a temperature difference is subtracted from an absolute temperature.</exception>
        public static Quantity operator -(Quantity left, Quantity right)
        {
            RequireUnit(left.Unit, nameof(left));
            RequireUnit(right.Unit, nameof(right));

            if (!left.Unit.Dimension.Equals(right.Unit.Dimension))
            {
                throw new InvalidOperationException(
                    "Cannot subtract " + right.Unit.Symbol + " from " + left.Unit.Symbol +
                    ": the dimensions differ (" + left.Unit.Dimension + " versus " + right.Unit.Dimension + ").");
            }

            double differenceSi = ToSi(left) - ToSi(right);
            if (left.Unit.TemperatureKind == TemperatureKind.Absolute && right.Unit.TemperatureKind == TemperatureKind.Absolute)
            {
                Unit deltaUnit = DeltaUnitOf(left.Unit);
                return new Quantity(FromSi(differenceSi, deltaUnit), deltaUnit);
            }

            if (left.Unit.TemperatureKind == TemperatureKind.Difference && right.Unit.TemperatureKind == TemperatureKind.Absolute)
            {
                throw new InvalidOperationException(
                    "Cannot subtract " + right.Unit.Symbol + " from " + left.Unit.Symbol +
                    ": a temperature difference minus an absolute temperature is undefined.");
            }

            return new Quantity(FromSi(differenceSi, left.Unit), left.Unit);
        }

        /// <summary>
        /// Multiplies two quantities.
        /// </summary>
        /// <param name="left">The left-hand quantity.</param>
        /// <param name="right">The right-hand quantity.</param>
        /// <returns>The product, computed in SI and expressed in a derived unit.</returns>
        /// <exception cref="ArgumentNullException">Either unit is null.</exception>
        /// <exception cref="InvalidOperationException">Either operand has a nonzero offset, for example Celsius or Fahrenheit.</exception>
        public static Quantity operator *(Quantity left, Quantity right)
        {
            RequireUnit(left.Unit, nameof(left));
            RequireUnit(right.Unit, nameof(right));

            if (left.Unit.OffsetToSi != 0.0 || right.Unit.OffsetToSi != 0.0)
            {
                throw new InvalidOperationException(
                    "Cannot multiply " + left.Unit.Symbol + " by " + right.Unit.Symbol +
                    ": units with a nonzero offset, for example Celsius or Fahrenheit, cannot be multiplied.");
            }

            Dimension dimension = left.Unit.Dimension * right.Unit.Dimension;
            Unit resultUnit = Unit.Derived(dimension);
            double resultSi = ToSi(left) * ToSi(right);
            return new Quantity(resultSi, resultUnit);
        }

        /// <summary>
        /// Divides two quantities.
        /// </summary>
        /// <param name="left">The dividend quantity.</param>
        /// <param name="right">The divisor quantity.</param>
        /// <returns>The quotient, computed in SI and expressed in a derived unit.</returns>
        /// <exception cref="ArgumentNullException">Either unit is null.</exception>
        /// <exception cref="DivideByZeroException">The divisor quantity's value is zero.</exception>
        /// <exception cref="InvalidOperationException">Either operand has a nonzero offset, for example Celsius or Fahrenheit.</exception>
        public static Quantity operator /(Quantity left, Quantity right)
        {
            RequireUnit(left.Unit, nameof(left));
            RequireUnit(right.Unit, nameof(right));

            if (left.Unit.OffsetToSi != 0.0 || right.Unit.OffsetToSi != 0.0)
            {
                throw new InvalidOperationException(
                    "Cannot divide " + left.Unit.Symbol + " by " + right.Unit.Symbol +
                    ": units with a nonzero offset, for example Celsius or Fahrenheit, cannot be divided.");
            }

            if (right.Value == 0.0)
            {
                throw new DivideByZeroException("Cannot divide " + left.Unit.Symbol + " by " + right.Unit.Symbol + ": the divisor quantity's value is zero.");
            }

            Dimension dimension = left.Unit.Dimension / right.Unit.Dimension;
            Unit resultUnit = Unit.Derived(dimension);
            double resultSi = ToSi(left) / ToSi(right);
            return new Quantity(resultSi, resultUnit);
        }

        /// <summary>
        /// The quantity as text in the invariant culture, for example <c>3.5 km</c>.
        /// </summary>
        /// <returns>The value and the unit symbol.</returns>
        public override string ToString() => Value.ToString(CultureInfo.InvariantCulture) + " " + Unit.Symbol;

        /// <summary>Chooses the unit of a sum, keeping the absolute temperature unit when one operand is absolute.</summary>
        /// <param name="left">The left operand.</param>
        /// <param name="right">The right operand.</param>
        /// <returns>The unit of the result.</returns>
        private static Unit AdditionResultUnit(Quantity left, Quantity right)
        {
            if (left.Unit.TemperatureKind == TemperatureKind.Absolute)
            {
                return left.Unit;
            }

            if (right.Unit.TemperatureKind == TemperatureKind.Absolute)
            {
                return right.Unit;
            }

            return left.Unit;
        }

        /// <summary>Gets the temperature difference unit that matches an absolute temperature unit.</summary>
        /// <param name="absolute">The absolute temperature unit.</param>
        /// <returns>The matching delta unit.</returns>
        private static Unit DeltaUnitOf(Unit absolute)
        {
            if (ReferenceEquals(absolute, Units.Kelvin))
            {
                return Units.KelvinDelta;
            }

            if (ReferenceEquals(absolute, Units.Celsius))
            {
                return Units.CelsiusDelta;
            }

            if (ReferenceEquals(absolute, Units.Fahrenheit))
            {
                return Units.FahrenheitDelta;
            }

            return new Unit("Δ" + absolute.Symbol, absolute.Dimension, absolute.ScaleToSi, 0.0, TemperatureKind.Difference);
        }

        /// <summary>Converts a value in SI units to a unit.</summary>
        /// <param name="si">The SI value.</param>
        /// <param name="unit">The target unit.</param>
        /// <returns>The value in the unit.</returns>
        private static double FromSi(double si, Unit unit) => (si - unit.OffsetToSi) / unit.ScaleToSi;

        /// <summary>Throws when a unit argument is null.</summary>
        /// <param name="unit">The unit to check.</param>
        /// <param name="paramName">The name of the argument.</param>
        private static void RequireUnit(Unit? unit, string paramName)
        {
            if (unit == null)
            {
                throw new ArgumentNullException(paramName, "The unit must not be null.");
            }
        }

        /// <summary>Converts a quantity to its SI value.</summary>
        /// <param name="quantity">The quantity.</param>
        /// <returns>The value in SI units.</returns>
        private static double ToSi(Quantity quantity) => quantity.Value * quantity.Unit.ScaleToSi + quantity.Unit.OffsetToSi;
    }
}
