// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Units;
using Xunit;

namespace AnointedAutomation.Units.Tests
{
    /// <summary>Tests for quantity arithmetic and unit conversion.</summary>
    public class QuantityTests
    {
        /// <summary>
        /// Proves that adding 20 degrees Celsius and 5 degrees Celsius delta yields 25 degrees Celsius.
        /// </summary>
        [Fact]
        public void Add_CelsiusPlusCelsiusDelta_IsCelsius()
        {
            Quantity sum = new Quantity(20.0, Units.Celsius) + new Quantity(5.0, Units.CelsiusDelta);
            Assert.Same(Units.Celsius, sum.Unit);
            AssertRelative(25.0, sum.Value);
        }

        /// <summary>
        /// Proves that adding two absolute temperatures throws InvalidOperationException.
        /// </summary>
        [Fact]
        public void Add_CelsiusPlusCelsius_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => new Quantity(20.0, Units.Celsius) + new Quantity(20.0, Units.Celsius));
        }

        /// <summary>
        /// Proves that adding one meter and one foot yields 1.3048 meters.
        /// </summary>
        [Fact]
        public void Add_MetersPlusFeet_InMeters()
        {
            Quantity sum = new Quantity(1.0, Units.Meter) + new Quantity(1.0, Units.Foot);
            Assert.Same(Units.Meter, sum.Unit);
            AssertRelative(1.3048, sum.Value);
        }

        /// <summary>
        /// Proves that adding meters and seconds throws InvalidOperationException.
        /// </summary>
        [Fact]
        public void Add_MetersPlusSeconds_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => new Quantity(1.0, Units.Meter) + new Quantity(1.0, Units.Second));
        }

        /// <summary>
        /// Proves that converting 100 degrees Celsius to Fahrenheit yields 212 degrees Fahrenheit.
        /// </summary>
        [Fact]
        public void Convert_100Celsius_Is212Fahrenheit()
        {
            Quantity temperature = new Quantity(100.0, Units.Celsius);
            Quantity fahrenheit = temperature.ConvertTo(Units.Fahrenheit);
            Assert.Same(Units.Fahrenheit, fahrenheit.Unit);
            AssertRelative(212.0, fahrenheit.Value);
        }

        /// <summary>
        /// Proves that converting 32 degrees Fahrenheit to Celsius yields 0 degrees Celsius.
        /// </summary>
        [Fact]
        public void Convert_32Fahrenheit_Is0Celsius()
        {
            Quantity temperature = new Quantity(32.0, Units.Fahrenheit);
            Quantity celsius = temperature.ConvertTo(Units.Celsius);
            Assert.Same(Units.Celsius, celsius.Unit);
            AssertRelative(0.0, celsius.Value);
        }

        /// <summary>
        /// Proves that converting an absolute temperature to a temperature difference throws InvalidOperationException.
        /// </summary>
        [Fact]
        public void Convert_CelsiusToCelsiusDelta_Throws()
        {
            Quantity temperature = new Quantity(20.0, Units.Celsius);
            Assert.Throws<InvalidOperationException>(() => temperature.ConvertTo(Units.CelsiusDelta));
        }

        /// <summary>
        /// Proves that converting between incompatible dimensions throws InvalidOperationException.
        /// </summary>
        [Fact]
        public void Convert_LengthToMass_Throws()
        {
            Quantity length = new Quantity(1.0, Units.Meter);
            Assert.Throws<InvalidOperationException>(() => length.ConvertTo(Units.Kilogram));
        }

        /// <summary>
        /// Proves that converting one kilometer to meters yields exactly 1000 meters.
        /// </summary>
        [Fact]
        public void Convert_OneKilometer_Is1000Meters()
        {
            Quantity length = new Quantity(1.0, Units.Kilometer);
            Quantity meters = length.ConvertTo(Units.Meter);
            Assert.Same(Units.Meter, meters.Unit);
            AssertRelative(1000.0, meters.Value);
        }

        /// <summary>
        /// Proves that converting one kilometer to miles and back is unchanged within the documented tolerance.
        /// </summary>
        [Fact]
        public void Convert_RoundTripKmToMileToKm_Unchanged()
        {
            Quantity length = new Quantity(1.0, Units.Kilometer);
            Quantity roundTrip = length.ConvertTo(Units.Mile).ConvertTo(Units.Kilometer);
            Assert.Same(Units.Kilometer, roundTrip.Unit);
            AssertRelative(1.0, roundTrip.Value);
        }

        /// <summary>
        /// Proves that constructing a quantity with infinity throws ArgumentOutOfRangeException.
        /// </summary>
        [Fact]
        public void Ctor_Infinity_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Quantity(double.PositiveInfinity, Units.Meter));
        }

        /// <summary>
        /// Proves that constructing a quantity with NaN throws ArgumentOutOfRangeException.
        /// </summary>
        [Fact]
        public void Ctor_NaN_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Quantity(double.NaN, Units.Meter));
        }

        /// <summary>
        /// Proves that dividing by a quantity whose value is zero throws DivideByZeroException.
        /// </summary>
        [Fact]
        public void Divide_ByZeroQuantity_Throws()
        {
            Assert.Throws<DivideByZeroException>(() => new Quantity(10.0, Units.Meter) / new Quantity(0.0, Units.Second));
        }

        /// <summary>
        /// Proves that dividing 100 meters by 10 seconds yields 10 with dimension m*s^-1.
        /// </summary>
        [Fact]
        public void Divide_DistanceByDuration_IsVelocity()
        {
            Quantity speed = new Quantity(100.0, Units.Meter) / new Quantity(10.0, Units.Second);
            Assert.Equal(10.0, speed.Value);
            Assert.Equal(new Dimension(1, 0, -1, 0), speed.Unit.Dimension);
            Assert.Equal("m*s^-1", speed.Unit.Symbol);
        }

        /// <summary>
        /// Proves that multiplying by a quantity in Celsius throws InvalidOperationException.
        /// </summary>
        [Fact]
        public void Multiply_Celsius_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => new Quantity(20.0, Units.Celsius) * new Quantity(2.0, Units.Second));
        }

        /// <summary>
        /// Proves that multiplying then dividing by the same duration round-trips to the original length in SI.
        /// </summary>
        [Fact]
        public void Multiply_ThenDivide_RoundTrips()
        {
            Quantity roundTrip = (new Quantity(5.0, Units.Meter) * new Quantity(2.0, Units.Second)) / new Quantity(2.0, Units.Second);
            Assert.Equal("m", roundTrip.Unit.Symbol);
            Assert.Equal(new Dimension(1, 0, 0, 0), roundTrip.Unit.Dimension);
            AssertRelative(5.0, roundTrip.Value);
        }

        /// <summary>
        /// Proves that subtracting 20 degrees Celsius from 30 degrees Celsius yields 10 degrees Celsius delta.
        /// </summary>
        [Fact]
        public void Subtract_CelsiusMinusCelsius_IsDelta()
        {
            Quantity difference = new Quantity(30.0, Units.Celsius) - new Quantity(20.0, Units.Celsius);
            Assert.Same(Units.CelsiusDelta, difference.Unit);
            AssertRelative(10.0, difference.Value);
        }

        /// <summary>
        /// Proves that subtracting two quantities in a custom absolute unit derives a delta unit with the same scale
        /// and no offset instead of matching the display symbol.
        /// </summary>
        [Fact]
        public void Subtract_CustomAbsoluteMinusCustomAbsolute_IsDerivedDelta()
        {
            Unit customKelvin = new Unit("K", Dimension.Temperature, 2.0, 0.0, TemperatureKind.Absolute);
            Quantity difference = new Quantity(10.0, customKelvin) - new Quantity(4.0, customKelvin);
            Assert.Equal(TemperatureKind.Difference, difference.Unit.TemperatureKind);
            Assert.Equal("ΔK", difference.Unit.Symbol);
            Assert.Equal(2.0, difference.Unit.ScaleToSi);
            Assert.Equal(0.0, difference.Unit.OffsetToSi);
            Assert.Equal(6.0, difference.Value);
        }

        /// <summary>Asserts that two values agree within a relative tolerance of one part in a trillion.</summary>
        /// <param name="expected">The expected value.</param>
        /// <param name="actual">The actual value.</param>
        private static void AssertRelative(double expected, double actual)
        {
            double tolerance = 1e-12 * Math.Max(Math.Abs(expected), Math.Abs(actual));
            if (Math.Abs(actual - expected) > tolerance)
            {
                throw new Exception("Expected " + expected + " but was " + actual + ".");
            }
        }
    }
}
