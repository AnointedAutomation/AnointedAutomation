// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Units
{
    /// <summary>
    /// Built-in units for length, mass, duration and temperature.
    /// </summary>
    public static class Units
    {
        /// <summary>Celsius: 1 kelvin per degree, offset 273.15 kelvins.</summary>
        public static readonly Unit Celsius = new Unit("°C", Dimension.Temperature, 1.0, 273.15, TemperatureKind.Absolute);

        /// <summary>Celsius delta: a temperature difference of one degree Celsius.</summary>
        public static readonly Unit CelsiusDelta = new Unit("Δ°C", Dimension.Temperature, 1.0, 0.0, TemperatureKind.Difference);

        /// <summary>Centimeter: 0.01 meters.</summary>
        public static readonly Unit Centimeter = new Unit("cm", Dimension.Length, 0.01, 0.0, TemperatureKind.None);

        /// <summary>Day: 86400 seconds.</summary>
        public static readonly Unit Day = new Unit("d", Dimension.Time, 86400.0, 0.0, TemperatureKind.None);

        /// <summary>Fahrenheit: 5/9 kelvin per degree, offset 459.67 * 5/9 kelvins.</summary>
        public static readonly Unit Fahrenheit = new Unit("°F", Dimension.Temperature, 5.0 / 9.0, 459.67 * 5.0 / 9.0, TemperatureKind.Absolute);

        /// <summary>Fahrenheit delta: a temperature difference of one degree Fahrenheit.</summary>
        public static readonly Unit FahrenheitDelta = new Unit("Δ°F", Dimension.Temperature, 5.0 / 9.0, 0.0, TemperatureKind.Difference);

        /// <summary>Foot: 0.3048 meters.</summary>
        public static readonly Unit Foot = new Unit("ft", Dimension.Length, 0.3048, 0.0, TemperatureKind.None);

        /// <summary>Gram: 0.001 kilograms.</summary>
        public static readonly Unit Gram = new Unit("g", Dimension.Mass, 0.001, 0.0, TemperatureKind.None);

        /// <summary>Hour: 3600 seconds.</summary>
        public static readonly Unit Hour = new Unit("h", Dimension.Time, 3600.0, 0.0, TemperatureKind.None);

        /// <summary>Inch: 0.0254 meters.</summary>
        public static readonly Unit Inch = new Unit("in", Dimension.Length, 0.0254, 0.0, TemperatureKind.None);

        /// <summary>Kelvin, the SI unit of absolute temperature.</summary>
        public static readonly Unit Kelvin = new Unit("K", Dimension.Temperature, 1.0, 0.0, TemperatureKind.Absolute);

        /// <summary>Kelvin delta: a temperature difference of one kelvin.</summary>
        public static readonly Unit KelvinDelta = new Unit("ΔK", Dimension.Temperature, 1.0, 0.0, TemperatureKind.Difference);

        /// <summary>Kilogram, the SI unit of mass.</summary>
        public static readonly Unit Kilogram = new Unit("kg", Dimension.Mass, 1.0, 0.0, TemperatureKind.None);

        /// <summary>Kilometer: 1000 meters.</summary>
        public static readonly Unit Kilometer = new Unit("km", Dimension.Length, 1000.0, 0.0, TemperatureKind.None);

        /// <summary>Meter, the SI unit of length.</summary>
        public static readonly Unit Meter = new Unit("m", Dimension.Length, 1.0, 0.0, TemperatureKind.None);

        /// <summary>Mile: 1609.344 meters.</summary>
        public static readonly Unit Mile = new Unit("mi", Dimension.Length, 1609.344, 0.0, TemperatureKind.None);

        /// <summary>Millimeter: 0.001 meters.</summary>
        public static readonly Unit Millimeter = new Unit("mm", Dimension.Length, 0.001, 0.0, TemperatureKind.None);

        /// <summary>Millisecond: 0.001 seconds.</summary>
        public static readonly Unit Millisecond = new Unit("ms", Dimension.Time, 0.001, 0.0, TemperatureKind.None);

        /// <summary>Minute: 60 seconds.</summary>
        public static readonly Unit Minute = new Unit("min", Dimension.Time, 60.0, 0.0, TemperatureKind.None);

        /// <summary>Ounce: 0.028349523125 kilograms.</summary>
        public static readonly Unit Ounce = new Unit("oz", Dimension.Mass, 0.028349523125, 0.0, TemperatureKind.None);

        /// <summary>Pound: 0.45359237 kilograms.</summary>
        public static readonly Unit Pound = new Unit("lb", Dimension.Mass, 0.45359237, 0.0, TemperatureKind.None);

        /// <summary>Second, the SI unit of duration.</summary>
        public static readonly Unit Second = new Unit("s", Dimension.Time, 1.0, 0.0, TemperatureKind.None);
    }
}
