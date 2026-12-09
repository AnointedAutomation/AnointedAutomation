// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Diagnostics;
using Xunit;
using Xunit.Abstractions;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// The timing smoke test: 2000 interleaved agreements with two very different private keys must not produce a
    /// Welch t-statistic of 10 or more. A failure is retried once; a second failure is a bug in the ladder.
    /// </summary>
    public class TimingSmokeTests
    {
        private const int Samples = 2000;
        private const double Limit = 10.0;
        private readonly ITestOutputHelper testOutput;

        /// <summary>
        /// Creates the test with the xunit output channel used to print the measured statistic.
        /// </summary>
        /// <param name="output">The xunit output channel.</param>
        public TimingSmokeTests(ITestOutputHelper output)
        {
            testOutput = output;
        }

        /// <summary>
        /// Proves that <see cref="X25519.TryAgree"/> takes statistically the same time for a private key of mostly zero
        /// bits and one of mostly one bits, printed as the absolute Welch t-statistic.
        /// </summary>
        [Fact]
        [Trait("Category", "Timing")]
        public void TryAgree_TwoDifferentPrivateKeys_HasWelchTBelowTen()
        {
            // Arrange
            byte[] zeroBits = new byte[32];
            byte[] oneBits = new byte[32];
            for (int index = 0; index < oneBits.Length; index++)
            {
                oneBits[index] = 0xff;
            }

            byte[] peerPublic = new byte[32];
            byte[] peerPrivate = new byte[32];
            peerPrivate[0] = 2;
            X25519.PublicKeyFromPrivate(peerPrivate, peerPublic);
            byte[] output = new byte[32];
            for (int index = 0; index < 200; index++)
            {
                X25519.TryAgree(zeroBits, peerPublic, output);
                X25519.TryAgree(oneBits, peerPublic, output);
            }

            // Act
            double statistic = Measure(zeroBits, oneBits, peerPublic, output);
            if (statistic >= Limit)
            {
                statistic = Measure(zeroBits, oneBits, peerPublic, output);
            }

            // Assert
            testOutput.WriteLine("Welch t-statistic: " + statistic.ToString("F3", System.Globalization.CultureInfo.InvariantCulture));
            Assert.True(statistic < Limit, "The Welch t-statistic was " + statistic.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + ".");
        }

        private static double Measure(byte[] zeroBits, byte[] oneBits, byte[] peerPublic, byte[] output)
        {
            double[] zeroSamples = new double[Samples];
            double[] oneSamples = new double[Samples];
            for (int index = 0; index < Samples; index++)
            {
                long start = Stopwatch.GetTimestamp();
                X25519.TryAgree(zeroBits, peerPublic, output);
                long middle = Stopwatch.GetTimestamp();
                X25519.TryAgree(oneBits, peerPublic, output);
                long end = Stopwatch.GetTimestamp();
                zeroSamples[index] = middle - start;
                oneSamples[index] = end - middle;
            }

            double zeroMean = Mean(zeroSamples);
            double oneMean = Mean(oneSamples);
            double zeroVariance = Variance(zeroSamples, zeroMean);
            double oneVariance = Variance(oneSamples, oneMean);
            double denominator = Math.Sqrt((zeroVariance / Samples) + (oneVariance / Samples));
            if (denominator == 0)
            {
                return 0;
            }

            return Math.Abs(zeroMean - oneMean) / denominator;
        }

        private static double Mean(double[] samples)
        {
            double total = 0;
            for (int index = 0; index < samples.Length; index++)
            {
                total += samples[index];
            }

            return total / samples.Length;
        }

        private static double Variance(double[] samples, double mean)
        {
            double total = 0;
            for (int index = 0; index < samples.Length; index++)
            {
                double difference = samples[index] - mean;
                total += difference * difference;
            }

            return total / (samples.Length - 1);
        }
    }
}
