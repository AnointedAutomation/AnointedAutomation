// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.AiUseGuard;
using AnointedAutomation.AiUseGuard.Detectors;
using AnointedAutomation.Concepts.Reasoning.Language;

namespace AnointedAutomation.AiUseGuard.Tests
{

    /// <summary>The shared values and option builders of the tests.</summary>
    internal static class TestGuards
    {

        internal static readonly byte[] AuditKey = new byte[]
        {
            0x00, 0x11, 0x22, 0x33, 0x44, 0x55, 0x66, 0x77,
            0x88, 0x99, 0xaa, 0xbb, 0xcc, 0xdd, 0xee, 0xff,
            0x01, 0x23, 0x45, 0x67, 0x89, 0xab, 0xcd, 0xef,
            0xfe, 0xdc, 0xba, 0x98, 0x76, 0x54, 0x32, 0x10
        };
        internal static readonly DateTimeOffset Now = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        internal static RedactionOptions Default()
        {
            return Options(BuiltInDetectors.All(), MaskingKind.Label);
        }

        internal static RedactionOptions Options(IReadOnlyList<IDetector> detectors, MaskingKind style)
        {
            return new RedactionOptions(detectors, style);
        }

        /// <summary>
        /// A category detector for the phrase <c>pastoral visit</c> that masks its whole sentence, so the engine tests
        /// run one decided pack instead of the example packs' wider vocabulary.
        /// </summary>
        /// <returns>The detector.</returns>
        internal static CategoryDetector PastoralVisit()
        {
            return new CategoryDetector(CategoryPackLoader.FromJson(
                "{ \"category\": \"pastoral-care\", \"action\": \"mask-sentence\", \"phrases\": [\"pastoral visit\"], \"patterns\": [], \"minHits\": 1 }"));
        }
    }
}
