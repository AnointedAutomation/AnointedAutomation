// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests
{
    public class ResolutionTests
    {
        [Fact]
        public void Coherence_IsClampedIntoUnitRange()
        {
            // Reality cannot be more than fully coherent, nor less than fully incoherent.
            Resolution tooHigh = new Resolution(1.5, 0.0);
            Resolution tooLow = new Resolution(-0.5, 0.0);

            Assert.Equal(1.0, tooHigh.Coherence);
            Assert.Equal(0.0, tooLow.Coherence);
        }

        [Fact]
        public void Disorder_IsClampedIntoUnitRange()
        {
            // An act cannot introduce more than total disorder, nor negative disorder.
            Resolution tooHigh = new Resolution(0.0, 1.5);
            Resolution tooLow = new Resolution(1.0, -0.5);

            Assert.Equal(1.0, tooHigh.Disorder);
            Assert.Equal(0.0, tooLow.Disorder);
        }

        [Fact]
        public void Resolution_ExposesTheValuesItWitnessed()
        {
            // A faithful act: highly coherent, introducing no disorder.
            Resolution faithful = new Resolution(0.9, 0.0);

            Assert.Equal(0.9, faithful.Coherence);
            Assert.Equal(0.0, faithful.Disorder);
        }
    }
}
