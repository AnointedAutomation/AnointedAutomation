// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace AnointedAutomation.ETL.Recipes.Tests
{
    /// <summary>Verifies that recipe types can be instantiated and basic properties are correct.</summary>
    public sealed class RecipeSpecTests
    {
        [Fact]
        public void RecipeResult_Constructor_SetsProperties()
        {
            // Act
            var result = new RecipeResult("test-id", "csv", new[] { "col1", "col2" });

            // Assert
            Assert.Equal("test-id", result.Id);
            Assert.Equal("csv", result.Kind);
            Assert.Equal(new[] { "col1", "col2" }, result.Columns.ToArray());
        }

        [Fact]
        public void RecipeResult_EmptyColumns_Throws()
        {
            // Act & Assert
            Assert.Throws<ArgumentException>(() => new RecipeResult("test-id", "csv", Array.Empty<string>()));
        }

        [Fact]
        public void RecipeRunner_CanBeCreated()
        {
            // Act
            var runner = new RecipeRunner();

            // Assert
            Assert.NotNull(runner);
        }
    }
}