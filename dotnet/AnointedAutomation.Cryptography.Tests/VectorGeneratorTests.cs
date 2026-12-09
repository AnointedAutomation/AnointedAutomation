// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Proves that a normal test run never changes the committed corpus: the generator stays disabled unless the
    /// person running the tests opts in.
    /// </summary>
    public class VectorGeneratorTests
    {
        /// <summary>
        /// Proves that <c>Write</c> leaves the source tree untouched while the generator is disabled, so comparing
        /// against a committed vector can never rewrite it.
        /// </summary>
        [Fact]
        public void Write_WhenNotEnabled_WritesNothing()
        {
            // Arrange
            string file = "write_when_not_enabled_probe.json";
            string target = System.IO.Path.Combine(VectorGenerator.OwnDirectory(), file);
            Assert.False(VectorGenerator.Enabled, "GENERATE_VECTORS must not be 1 while this test runs.");

            // Act
            VectorGenerator.Write(file, "{}");

            // Assert
            Assert.False(File.Exists(target), "The disabled generator wrote " + target + ".");
        }
    }
}
