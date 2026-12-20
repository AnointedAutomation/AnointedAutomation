// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
using System;
using Xunit;
using AnointedAutomation.Optimization.Memory;

namespace AnointedAutomation.Memory.Tests
{
    /// <summary>
    /// Tests for the GarbageCollection class.
    /// </summary>
    public class GarbageCollectionTests
    {
        [Fact]
        /// <summary>
        /// Verifies that the GarbageCollection constructor creates a valid instance.
        /// </summary>
        public void Constructor_CreatesInstance()
        {
            // Act
            var gc = new GarbageCollection();

            // Assert
            Assert.NotNull(gc);
        }

        [Fact]
        /// <summary>
        /// Verifies that PerformGarbageCollection can be called multiple times without errors.
        /// </summary>
        public void PerformGarbageCollection_CanBeCalledMultipleTimes()
        {
            // Arrange
            var gc = new GarbageCollection();
            object? state = null;

            // Act & Assert
            var exception1 = Record.Exception(() => gc.PerformGarbageCollection(state));
            var exception2 = Record.Exception(() => gc.PerformGarbageCollection(state));
            var exception3 = Record.Exception(() => gc.PerformGarbageCollection(state));

            Assert.Null(exception1);
            Assert.Null(exception2);
            Assert.Null(exception3);
        }

        [Fact]
        /// <summary>
        /// Verifies that PerformGarbageCollection executes without throwing exceptions.
        /// </summary>
        public void PerformGarbageCollection_DoesNotThrowException()
        {
            // Arrange
            var gc = new GarbageCollection();
            object? state = null;

            // Act & Assert
            var exception = Record.Exception(() => gc.PerformGarbageCollection(state));
            Assert.Null(exception);
        }

        [Fact]
        /// <summary>
        /// Verifies that PerformGarbageCollection handles non-null state parameters correctly.
        /// </summary>
        public void PerformGarbageCollection_WithNonNullState_DoesNotThrowException()
        {
            // Arrange
            var gc = new GarbageCollection();
            object state = new object();

            // Act & Assert
            var exception = Record.Exception(() => gc.PerformGarbageCollection(state));
            Assert.Null(exception);
        }
    }
}
