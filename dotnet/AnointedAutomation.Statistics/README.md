# AnointedAutomation.Statistics

Jesus is King ✝️

Numerically stable descriptive statistics and probability distributions with no dependencies: mean, median, sample and
population variance and standard deviation, plus the binomial and normal distributions.

[![NuGet](https://img.shields.io/nuget/v/AnointedAutomation.Statistics.svg)](https://www.nuget.org/packages/AnointedAutomation.Statistics) [![Downloads](https://img.shields.io/nuget/dt/AnointedAutomation.Statistics.svg)](https://www.nuget.org/packages/AnointedAutomation.Statistics)

## Installation

```bash
dotnet add package AnointedAutomation.Statistics
```

- Target framework: `net10.0`
- Dependencies: none

## Quick start

```csharp
using System;
using AnointedAutomation.Statistics;

double[] values = new double[] { 2, 4, 4, 4, 5, 5, 7, 9 };
double mean = Descriptive.Mean(values);                      // 5
double sampleVariance = Descriptive.SampleVariance(values);  // 32 / 7
double median = Descriptive.Median(values);                  // 4.5

BinomialDistribution binomial = new BinomialDistribution(10, 0.5);
double exactlyFive = binomial.Pmf(5);                        // 0.24609375
double atMostFive = binomial.Cdf(5);                         // 0.623046875

NormalDistribution normal = new NormalDistribution(0.0, 1.0);
double densityAtMean = normal.Pdf(0.0);                      // 0.3989422804014327
double belowOnePoint96 = normal.Cdf(1.96);                   // 0.9750021048517795
```

## Public contract

### `Descriptive` (static methods over `ReadOnlySpan<double>`)

| Method | Result |
|---|---|
| `Mean(values)` | Arithmetic mean |
| `Median(values)` | Middle value; for an even count, `a + (b - a) / 2` of the two middle values |
| `SampleVariance(values)` | Variance with divisor n - 1 |
| `PopulationVariance(values)` | Variance with divisor n |
| `SampleStandardDeviation(values)` | Square root of the sample variance |
| `PopulationStandardDeviation(values)` | Square root of the population variance |

Mean and variance use Welford's one-pass algorithm. The median sorts a copy of the input, O(n log n), and does not
change the caller's data.

### `BinomialDistribution(int trials, double probability)`

- `Pmf(int successes)`: probability of exactly that many successes. It is 0 for a count below 0 or above `trials`.
- `Cdf(int successes)`: probability of at most that many successes. It is 0 for a count below 0 and 1 at or above
  `trials`.
- The probability is 0 or 1 handled exactly. Otherwise the PMF is
  `exp(logChoose(n, k) + k * log(p) + (n - k) * log(1 - p))`, so large trial counts do not overflow factorials.
- `logChoose` uses `LogGamma`, the Lanczos approximation with g = 7 and 9 coefficients.

### `NormalDistribution(double mean, double standardDeviation)`

- `Pdf(double x)`: density at `x`.
- `Cdf(double x)`: probability of an outcome at or below `x`, through
  `0.5 * Erfc(-(x - mean) / (standardDeviation * sqrt(2)))`.
- `Erfc` uses W. J. Cody's rational Chebyshev approximation (netlib SPECFUN `CALERF`, public domain). See
  `THIRD-PARTY-NOTICES.md`.

## Empty, singleton and invalid input

| Input | Behavior |
|---|---|
| Empty span | `ArgumentException` for all six `Descriptive` methods |
| `NaN` or infinity in a span | `ArgumentOutOfRangeException` naming the index and the value |
| One observation, sample variance or standard deviation | `ArgumentException` (needs two or more) |
| One observation, population variance or standard deviation | `0` |
| `trials < 0`, or probability `NaN`, infinite, below 0 or above 1 | `ArgumentOutOfRangeException` |
| Normal `mean` not finite | `ArgumentOutOfRangeException` |
| Normal `standardDeviation` not finite or not greater than 0 | `ArgumentOutOfRangeException` |
| `NaN` or infinity passed to `Pdf` or `Cdf` | `ArgumentOutOfRangeException` |
| `Pmf` or `Cdf` success count outside `[0, trials]` | `0` or `1` as described above; not an error |

All checks run before any calculation. No method returns a default value for bad input.

## Numerical tolerance

| Quantity | Tolerance |
|---|---|
| Descriptive results (mean, median, variance, standard deviation) | Within `1e-12` relative of the exact value on the documented test vectors |
| Binomial PMF and CDF | Within `1e-12` relative |
| Normal CDF | Within `1e-14` absolute |
| Normal PDF | Within full double precision (about `1e-15` relative) |

Large-offset test vector: `1e9 + [4, 7, 13, 16]` gives a sample variance of `30` within `1e-9`, which shows the
one-pass algorithm does not lose the small variance to the large mean.
