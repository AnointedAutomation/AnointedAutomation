# AnointedAutomation.Units

Jesus is King ✝️

Typed quantities with explicit units for length, mass, duration and temperature, with unit conversion, dimensional arithmetic checks, absolute temperature versus temperature difference, and derived dimensions through multiplication and division. No dependencies.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Units.svg)](https://www.nuget.org/packages/AnointedAutomation.Units) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.Units.svg)](https://www.nuget.org/packages/AnointedAutomation.Units)

## Installation

```bash
dotnet add package AnointedAutomation.Units
```

- Target framework: `net10.0`
- Dependencies: none

## Public contract

All types live in the `AnointedAutomation.Units` namespace.

### Units

`Units` exposes static built-in units:

| Unit | Symbol | Dimension | Scale to SI | Offset to SI | Temperature kind |
| --- | --- | --- | --- | --- | --- |
| `Meter` | `m` | Length | 1 | 0 | None |
| `Kilometer` | `km` | Length | 1000 | 0 | None |
| `Centimeter` | `cm` | Length | 0.01 | 0 | None |
| `Millimeter` | `mm` | Length | 0.001 | 0 | None |
| `Inch` | `in` | Length | 0.0254 | 0 | None |
| `Foot` | `ft` | Length | 0.3048 | 0 | None |
| `Mile` | `mi` | Length | 1609.344 | 0 | None |
| `Kilogram` | `kg` | Mass | 1 | 0 | None |
| `Gram` | `g` | Mass | 0.001 | 0 | None |
| `Pound` | `lb` | Mass | 0.45359237 | 0 | None |
| `Ounce` | `oz` | Mass | 0.028349523125 | 0 | None |
| `Second` | `s` | Time | 1 | 0 | None |
| `Millisecond` | `ms` | Time | 0.001 | 0 | None |
| `Minute` | `min` | Time | 60 | 0 | None |
| `Hour` | `h` | Time | 3600 | 0 | None |
| `Day` | `d` | Time | 86400 | 0 | None |
| `Kelvin` | `K` | Temperature | 1 | 0 | Absolute |
| `Celsius` | `°C` | Temperature | 1 | 273.15 | Absolute |
| `Fahrenheit` | `°F` | Temperature | 5/9 | 459.67 * 5/9 | Absolute |
| `KelvinDelta` | `ΔK` | Temperature | 1 | 0 | Difference |
| `CelsiusDelta` | `Δ°C` | Temperature | 1 | 0 | Difference |
| `FahrenheitDelta` | `Δ°F` | Temperature | 5/9 | 0 | Difference |

A unit converts to SI as `value * ScaleToSi + OffsetToSi`.

### Dimension

`Dimension` is a readonly struct of four `sbyte` exponents (Length, Mass, Time, Temperature), with `Dimensionless`, `Length`, `Mass`, `Time` and `Temperature`, and `*`/`/` operators that add and subtract exponents.

### Quantity

`Quantity` is a readonly struct with a `double Value` and a `Unit Unit`. The constructor rejects null units and non-finite values (NaN or infinity) immediately.

- `ConvertTo(Unit target)` converts between compatible units: `(value * scale + offset - target.OffsetToSi) / target.ScaleToSi`.
- `+` and `-` require equal dimensions and return the left operand's unit, except temperature sums and differences follow the rules below.
- `*` and `/` compute in SI and return a derived unit whose symbol is built from `m`, `kg`, `s`, `K` in that order, for example `m*s^-1`; dimensionless results use the symbol `1`.

## Temperature

`Kelvin`, `Celsius` and `Fahrenheit` are absolute temperatures. `KelvinDelta`, `CelsiusDelta` and `FahrenheitDelta` are temperature differences (offset zero).

| Operation | Rule |
| --- | --- |
| Absolute + Difference | Absolute, in the absolute operand's unit |
| Difference + Absolute | Absolute, in the absolute operand's unit |
| Difference + Difference | Difference, in the left operand's unit |
| Absolute + Absolute | throws `InvalidOperationException` |
| Absolute - Absolute | Difference, in the left operand's delta unit (the built-in delta unit, or a derived `Δ<symbol>` unit with the same scale for a custom absolute unit) |
| Difference - Difference | Difference, in the left operand's unit |
| Difference - Absolute | throws `InvalidOperationException` |
| Absolute <-> Difference conversion | throws `InvalidOperationException` |

Converting an absolute temperature to a temperature difference, or vice versa, throws `InvalidOperationException`.

## Tolerance

Equality in tests uses a relative tolerance of `1e-12`, for example `1 km` converts to `1000 m` and a round trip through miles returns within `1e-12` relative error. The conversion `32 °F` to `0 °C` is expected within `1e-12` absolute error.

## Failure behavior

| Exception | When it is thrown |
| --- | --- |
| `ArgumentNullException` | A `Quantity` or `ConvertTo`/`operator` unit argument is null. |
| `ArgumentException` | A `Unit` symbol is null or whitespace. |
| `ArgumentOutOfRangeException` | A `Quantity` value is NaN or infinite; a `Unit` scale is not finite or not greater than zero; a `Unit` offset is not finite. |
| `InvalidOperationException` | Adding or converting quantities with different dimensions; adding two absolute temperatures; subtracting an absolute temperature from a temperature difference; converting between an absolute temperature and a temperature difference; multiplying or dividing a quantity in Celsius or Fahrenheit (nonzero offset). |
| `OverflowException` | Multiplying or dividing `Dimension` values whose exponent sum or difference does not fit in an `sbyte`. |
| `DivideByZeroException` | Dividing by a quantity whose value is zero. |

All validation happens up front: there are no fallbacks, no default values and no `try`/`catch` in the package.

## Usage example

```csharp
using AnointedAutomation.Units;

Quantity length = new Quantity(1.0, Units.Kilometer);
Quantity meters = length.ConvertTo(Units.Meter);          // 1000 m

Quantity speed = new Quantity(100.0, Units.Meter) / new Quantity(10.0, Units.Second); // 10 m*s^-1

Quantity temperature = new Quantity(20.0, Units.Celsius) + new Quantity(5.0, Units.CelsiusDelta); // 25 °C
Quantity difference = new Quantity(30.0, Units.Celsius) - new Quantity(20.0, Units.Celsius); // 10 Δ°C
```

Source: https://github.com/AnointedAutomation/AnointedAutomation/tree/master/dotnet/AnointedAutomation.Units
