// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Xunit;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>
    /// Covers #833: the output path reads no wall clock, no randomness and no generated id, and it does not depend on
    /// the order the caller hands over donors and gifts. Each case is built twice and once more from shuffled input, and
    /// every byte must match.
    /// </summary>
    public class DeterminismTests
    {
        /// <summary>Every case, including the generated 2,000-gift one.</summary>
        /// <returns>The case names.</returns>
        public static IEnumerable<object[]> Cases()
        {
            IReadOnlyList<string> names = FixtureLoader.CaseNames();
            for (int i = 0; i < names.Count; i++)
            {
                yield return new object[] { names[i] };
            }
        }

        /// <summary>Proves building the same case twice produces the same bytes.</summary>
        /// <param name="caseName">The case folder name.</param>
        [Theory]
        [MemberData(nameof(Cases))]
        public void AllCases_BuiltTwice_Identical(string caseName)
        {
            JsonObject input = Input(caseName);

            IReadOnlyDictionary<string, string> first = FixtureRunner.Outputs(input);
            IReadOnlyDictionary<string, string> second = FixtureRunner.Outputs(input.DeepClone().AsObject());

            AssertSame(first, second);
        }

        /// <summary>Proves reversing the donors and the gifts changes no byte.</summary>
        /// <param name="caseName">The case folder name.</param>
        [Theory]
        [MemberData(nameof(Cases))]
        public void AllCases_ShuffledGifts_Identical(string caseName)
        {
            JsonObject input = Input(caseName);
            JsonObject shuffled = input.DeepClone().AsObject();
            Random random = new Random(42);
            shuffled["donors"] = Shuffled(shuffled["donors"]!.AsArray(), random);
            shuffled["gifts"] = Shuffled(shuffled["gifts"]!.AsArray(), random);

            IReadOnlyDictionary<string, string> original = FixtureRunner.Outputs(input);
            IReadOnlyDictionary<string, string> reversed = FixtureRunner.Outputs(shuffled);

            AssertSame(original, reversed);
        }

        /// <summary>The input of one case: a stored file, or the fixed loop the 2,000-gift case names.</summary>
        /// <param name="caseName">The case folder name.</param>
        /// <returns>The parsed input.</returns>
        private static JsonObject Input(string caseName)
        {
            if (string.Equals(caseName, FixtureLoader.GeneratedCase, System.StringComparison.Ordinal))
            {
                return GeneratedInput.TwoThousandGifts();
            }

            return FixtureLoader.Load(caseName).Root;
        }

        /// <summary>Returns a new array with the items of one array shuffled by a seeded generator.</summary>
        /// <param name="array">The array to shuffle.</param>
        /// <param name="random">The seeded generator, so the shuffle is the same on every run.</param>
        /// <returns>The shuffled copy.</returns>
        private static JsonArray Shuffled(JsonArray array, Random random)
        {
            List<JsonNode?> items = new List<JsonNode?>(array.Count);
            for (int i = 0; i < array.Count; i++)
            {
                items.Add(array[i]);
            }

            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                JsonNode? item = items[i];
                items[i] = items[j];
                items[j] = item;
            }

            JsonArray shuffled = new JsonArray();
            for (int i = 0; i < items.Count; i++)
            {
                shuffled.Add(items[i]!.DeepClone());
            }

            return shuffled;
        }

        /// <summary>Asserts two result sets hold the same file names and the same text.</summary>
        /// <param name="expected">The first set.</param>
        /// <param name="actual">The second set.</param>
        private static void AssertSame(IReadOnlyDictionary<string, string> expected, IReadOnlyDictionary<string, string> actual)
        {
            Assert.Equal(expected.Count, actual.Count);
            foreach (KeyValuePair<string, string> entry in expected)
            {
                Assert.True(actual.ContainsKey(entry.Key), "The result has no " + entry.Key + ".");
                Assert.Equal(entry.Value, actual[entry.Key]);
            }
        }
    }
}
