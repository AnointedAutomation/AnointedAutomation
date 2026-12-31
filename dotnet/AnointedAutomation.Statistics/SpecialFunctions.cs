// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Statistics
{
    /// <summary>
    /// Internal special functions used by the probability distributions: the natural log of the gamma function
    /// through the Lanczos approximation (g = 7) and the complementary error function through W. J. Cody's rational
    /// Chebyshev approximation (netlib SPECFUN CALERF).
    /// </summary>
    internal static class SpecialFunctions
    {
        private const double LanczosG = 7.0;

        private static readonly double[] ErfcDenominators =
        {
            1.57449261107098347e01,
            1.17693950891312499e02,
            5.37181101862009858e02,
            1.62138957456669019e03,
            3.29079923573345963e03,
            4.36261909014324716e03,
            3.43936767414372164e03,
            1.23033935480374942e03,
        };

        private static readonly double[] ErfcNumerators =
        {
            5.64188496988670089e-1,
            8.88314979438837594e00,
            6.61191906371416295e01,
            2.98635138197400131e02,
            8.81952221241769090e02,
            1.71204761263407058e03,
            2.05107837782607147e03,
            1.23033935479799725e03,
            2.15311535474403846e-8,
        };

        private static readonly double[] ErfDenominators =
        {
            2.36012909523441209e01,
            2.44024637934444173e02,
            1.28261652607737228e03,
            2.84423683343917062e03,
        };

        private static readonly double[] ErfNumerators =
        {
            3.16112374387056560e00,
            1.13864154151050156e02,
            3.77485237685302021e02,
            3.20937758913846947e03,
            1.85777706184603153e-1,
        };

        private static readonly double[] LanczosCoefficients =
        {
            0.99999999999980993,
            676.5203681218851,
            -1259.1392167224028,
            771.32342877765313,
            -176.61502916214059,
            12.507343278686905,
            -0.13857109526572012,
            9.9843695780195716e-6,
            1.5056327351493116e-7,
        };

        private static readonly double[] TailDenominators =
        {
            2.56852019228982242e00,
            1.87295284992346047e00,
            5.27905102951428412e-1,
            6.05183413124413191e-2,
            2.33520497626869185e-3,
        };

        private static readonly double[] TailNumerators =
        {
            3.05326634961232344e-1,
            3.60344899949804439e-1,
            1.25781726111229246e-1,
            1.60837851487422766e-2,
            6.58749161529837803e-4,
            1.63153871373020978e-2,
        };

        /// <summary>
        /// Calculates the complementary error function erfc(x) = 1 - erf(x). W. J. Cody's rational Chebyshev
        /// approximation is evaluated in three ranges (|x| &lt;= 0.46875, up to 4, and above 4), with the exponent
        /// split at a 1/16 grid point so the tail stays accurate.
        /// </summary>
        /// <param name="x">A finite argument.</param>
        /// <returns>The complementary error function at x.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The argument is NaN or infinite.</exception>
        internal static double Erfc(double x)
        {
            if (double.IsNaN(x) || double.IsInfinity(x))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(x),
                    x,
                    "The complementary error function needs a finite argument, but it is " + x + ".");
            }

            double magnitude = Math.Abs(x);
            if (magnitude <= 0.46875)
            {
                double erf = EvaluateNearZero(x, magnitude);
                if (x < 0.0)
                {
                    return 1.0 + erf;
                }

                return 1.0 - erf;
            }

            double result;
            if (magnitude <= 4.0)
            {
                result = EvaluateMidRange(magnitude);
            }
            else
            {
                result = EvaluateTail(magnitude);
            }

            result *= ExponentialFactor(magnitude);
            if (x < 0.0)
            {
                return 2.0 - result;
            }

            return result;
        }

        /// <summary>
        /// Calculates the natural log of the gamma function for a positive argument. The reflection formula handles
        /// arguments below one half, and the Lanczos approximation (g = 7, 9 coefficients) handles the rest.
        /// </summary>
        /// <param name="x">A positive argument.</param>
        /// <returns>The natural log of gamma(x).</returns>
        /// <exception cref="ArgumentOutOfRangeException">The argument is not positive or not finite.</exception>
        internal static double LogGamma(double x)
        {
            if (double.IsNaN(x) || double.IsInfinity(x) || x <= 0.0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(x),
                    x,
                    "The log gamma function needs a finite positive argument, but it is " + x + ".");
            }

            if (x < 0.5)
            {
                return Math.Log(Math.PI / Math.Sin(Math.PI * x)) - LogGamma(1.0 - x);
            }

            double z = x - 1.0;
            double series = LanczosCoefficients[0];
            for (int i = 1; i < LanczosCoefficients.Length; i++)
            {
                series += LanczosCoefficients[i] / (z + i);
            }

            double t = z + LanczosG + 0.5;
            return (0.5 * Math.Log(2.0 * Math.PI)) + ((z + 0.5) * Math.Log(t)) - t + Math.Log(series);
        }

        private static double EvaluateMidRange(double magnitude)
        {
            double numerator = ErfcNumerators[8] * magnitude;
            double denominator = magnitude;
            for (int i = 0; i < 7; i++)
            {
                numerator = (numerator + ErfcNumerators[i]) * magnitude;
                denominator = (denominator + ErfcDenominators[i]) * magnitude;
            }

            return (numerator + ErfcNumerators[7]) / (denominator + ErfcDenominators[7]);
        }

        private static double EvaluateNearZero(double x, double magnitude)
        {
            double square = magnitude * magnitude;
            double numerator = ErfNumerators[4] * square;
            double denominator = square;
            for (int i = 0; i < 3; i++)
            {
                numerator = (numerator + ErfNumerators[i]) * square;
                denominator = (denominator + ErfDenominators[i]) * square;
            }

            return x * (numerator + ErfNumerators[3]) / (denominator + ErfDenominators[3]);
        }

        private static double EvaluateTail(double magnitude)
        {
            double square = 1.0 / (magnitude * magnitude);
            double numerator = TailNumerators[5] * square;
            double denominator = square;
            for (int i = 0; i < 4; i++)
            {
                numerator = (numerator + TailNumerators[i]) * square;
                denominator = (denominator + TailDenominators[i]) * square;
            }

            double rational = square * (numerator + TailNumerators[4]) / (denominator + TailDenominators[4]);
            return ((1.0 / Math.Sqrt(Math.PI)) - rational) / magnitude;
        }

        private static double ExponentialFactor(double magnitude)
        {
            double baseValue = Math.Floor(magnitude * 16.0) / 16.0;
            double difference = (magnitude - baseValue) * (magnitude + baseValue);
            return Math.Exp(-baseValue * baseValue) * Math.Exp(-difference);
        }
    }
}
