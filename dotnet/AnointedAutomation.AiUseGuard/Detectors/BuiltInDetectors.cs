// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AiUseGuard.Detectors
{
    /// <summary>
    /// The detectors a guard runs when the application has no opinion: email, phone, Social Security number, a name after a
    /// title or a role cue, a street address or a PO box, and the pastoral and counseling note packs. Add your own
    /// detectors beside them with the list you give to <see cref="RedactionOptions"/>.
    /// </summary>
    public static class BuiltInDetectors
    {
        /// <summary>Lists the default detectors, in the order they run.</summary>
        /// <returns>A new read-only list; a detector instance holds no state.</returns>
        public static IReadOnlyList<IPiiDetector> All()
        {
            return Array.AsReadOnly<IPiiDetector>(new IPiiDetector[]
            {
                new EmailDetector(new EmailDetectorOptions(detectObfuscated: false)),
                new PhoneDetector(),
                new SsnDetector(new SsnDetectorOptions(allowUndashed: false, useContextKeywords: true)),
                new NameDetector(Array.Empty<string>(), detectCueNames: true, detectCapitalisedSequences: false),
                new AddressDetector(),
                new SensitiveCategoryDetector(SensitiveCategoryPack.PastoralNotes),
                new SensitiveCategoryDetector(SensitiveCategoryPack.CounselingNotes)
            });
        }
    }
}
