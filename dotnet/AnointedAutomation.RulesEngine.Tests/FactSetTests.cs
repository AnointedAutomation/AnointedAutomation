// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.RulesEngine.Tests
{
    /// <summary>
    /// Unit tests for the fact set: it copies the caller's facts under ordinal keys, so lookups are case sensitive
    /// and later changes to the caller's dictionary cannot change a run.
    /// </summary>
    public sealed class FactSetTests
    {
        private const string Country = "country";

        /// <summary>
        /// Proves the fact set is a copy: changing the caller's dictionary after construction does not change what a
        /// later evaluation reads.
        /// </summary>
        [Fact]
        public void Ctor_CopiesSource_LaterChangesDoNotShow()
        {
            Dictionary<string, object?> source = new Dictionary<string, object?> { { Country, "US" } };
            FactSet facts = new FactSet(source);
            source[Country] = "CA";
            source.Add("age", 30L);

            Assert.True(facts.TryGet(Country, out object? country));
            Assert.Equal("US", country);
            Assert.False(facts.TryGet("age", out object? age));
            Assert.Null(age);
        }

        /// <summary>
        /// Proves a null fact dictionary is refused at the public boundary.
        /// </summary>
        [Fact]
        public void Ctor_NullFacts_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new FactSet(null!));
        }
        /// <summary>
        /// Proves keys are ordinal: a lookup finds the exact name only, so "Age" is not "age".
        /// </summary>
        [Fact]
        public void TryGet_OrdinalKeys_ExactNameOnly()
        {
            Dictionary<string, object?> source = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                { "age", 30L },
            };
            FactSet facts = new FactSet(source);

            Assert.True(facts.TryGet("age", out object? value));
            Assert.Equal(30L, value);
            Assert.False(facts.TryGet("Age", out object? wrongCase));
            Assert.Null(wrongCase);
        }

        /// <summary>
        /// Proves a fact present with an explicit null value is found (true) with a null value, so a NullCheck can
        /// tell it apart from a fact that is absent.
        /// </summary>
        [Fact]
        public void TryGet_PresentNullValue_ReturnsTrueWithNull()
        {
            FactSet facts = new FactSet(new Dictionary<string, object?> { { "nickname", null } });

            Assert.True(facts.TryGet("nickname", out object? value));
            Assert.Null(value);
        }
    }
}
