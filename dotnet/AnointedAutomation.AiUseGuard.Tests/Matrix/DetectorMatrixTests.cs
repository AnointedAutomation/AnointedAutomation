// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Detectors;
using AnointedAutomation.AiUseGuard.Redaction;
using Xunit;
using Xunit.Abstractions;

namespace AnointedAutomation.AiUseGuard.Tests.Matrix
{
    /// <summary>
    /// Runs the cross-detector matrix: one policy with every detector (both example packs included) over the shared
    /// fixtures, and the exact set of categories each row must report. A row that the heuristics miss reports no
    /// category, and its note says why, so a documented limit is a tested limit.
    /// </summary>
    public class DetectorMatrixTests
    {
        private readonly ITestOutputHelper _output;

        /// <summary>Creates the test and its output, so a failed row prints the prompt it used.</summary>
        /// <param name="output">The xunit output of this test.</param>
        public DetectorMatrixTests(ITestOutputHelper output)
        {
            _output = output;
        }

        /// <summary>
        /// Proves one matrix row reports exactly its expected categories, and that a row with no expected category is
        /// one the notes mark as a known miss.
        /// </summary>
        /// <param name="text">The prompt of the row.</param>
        /// <param name="expectedCategories">The categories the row must report.</param>
        /// <param name="note">Why the row expects them, or why the heuristics miss it.</param>
        [Theory]
        [MemberData(nameof(DetectorMatrixFixtures.Rows), MemberType = typeof(DetectorMatrixFixtures))]
        public void Redact_MatrixRow_DetectsExpectedCategories(
            string text,
            RedactionCategory[] expectedCategories,
            string note)
        {
            bool knownMiss = note.StartsWith("Known miss:", StringComparison.Ordinal);
            Assert.Equal(knownMiss, expectedCategories.Length == 0);

            RedactionResult result = new RedactionEngine().Redact(text, MatrixPolicy());
            RedactionCategory[] expected = Sorted(expectedCategories);
            RedactionCategory[] actual = Sorted(ReportedCategories(result));

            _output.WriteLine("text: " + text);
            _output.WriteLine("expected: " + Describe(expected));
            _output.WriteLine("actual: " + Describe(actual));
            Assert.Equal(expected, actual);
        }

        /// <summary>Writes a category list for the test output.</summary>
        /// <param name="categories">The categories.</param>
        /// <returns>The names, separated by commas.</returns>
        private static string Describe(IReadOnlyList<RedactionCategory> categories)
        {
            if (categories.Count == 0)
            {
                return "(none)";
            }

            string described = string.Empty;
            for (int i = 0; i < categories.Count; i++)
            {
                if (i > 0)
                {
                    described = described + ", ";
                }

                described = described + categories[i].ToString();
            }

            return described;
        }

        /// <summary>
        /// The one policy of the matrix: every built-in detector, both example packs, no minimum confidence, and an email
        /// detector that also finds the obfuscated form, so one run covers every rule the package ships.
        /// </summary>
        /// <returns>The policy.</returns>
        private static RedactionPolicy MatrixPolicy()
        {
            List<IDetector> detectors = new List<IDetector>();
            detectors.Add(new EmailDetector(new EmailDetectorOptions(detectObfuscated: true)));
            detectors.Add(new PhoneDetector());
            detectors.Add(new SsnDetector(new SsnDetectorOptions(allowUndashed: false, useContextKeywords: true)));
            detectors.Add(new NameDetector(
                new string[] { "Mary Okafor", "John Mills" },
                detectCueNames: true,
                detectCapitalisedSequences: false));
            detectors.Add(new AddressDetector());
            detectors.Add(new CategoryDetector(CategoryPackLoader.LoadExample(CategoryPackLoader.PastoralCounseling)));
            detectors.Add(new CategoryDetector(CategoryPackLoader.LoadExample(CategoryPackLoader.Medical)));

            return new RedactionPolicy(detectors, MaskingKind.Label, 0.0);
        }

        /// <summary>The categories the result reports, one entry per detection, in document order.</summary>
        /// <param name="result">The result of the run.</param>
        /// <returns>The reported categories.</returns>
        private static List<RedactionCategory> ReportedCategories(RedactionResult result)
        {
            List<RedactionCategory> categories = new List<RedactionCategory>();
            for (int i = 0; i < result.Detections.Count; i++)
            {
                categories.Add(result.Detections[i].category);
            }

            return categories;
        }

        /// <summary>The distinct categories of a list, in enum order.</summary>
        /// <param name="categories">The categories, with duplicates possible.</param>
        /// <returns>The distinct categories, sorted.</returns>
        private static RedactionCategory[] Sorted(IReadOnlyList<RedactionCategory> categories)
        {
            List<RedactionCategory> distinct = new List<RedactionCategory>();
            for (int i = 0; i < categories.Count; i++)
            {
                if (!distinct.Contains(categories[i]))
                {
                    distinct.Add(categories[i]);
                }
            }

            distinct.Sort();
            return distinct.ToArray();
        }
    }
}
