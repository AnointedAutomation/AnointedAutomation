// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.AiUseGuard.Detectors
{
    /// <summary>
    /// The stable ids of the built-in detectors. An id names the detector in an audit entry and in a match, so it is
    /// part of the public contract and never changes.
    /// </summary>
    public static class DetectorIds
    {
        /// <summary>An email address, plain or obfuscated.</summary>
        public const string Email = "pii.email";

        /// <summary>A US phone number or an E.164 number.</summary>
        public const string Phone = "pii.phone";

        /// <summary>A US Social Security number.</summary>
        public const string Ssn = "pii.ssn";

        /// <summary>A person name found by a title, a role cue or a capitalised sequence.</summary>
        public const string Name = "pii.name";

        /// <summary>A person name found because the caller listed it in the gazetteer.</summary>
        public const string NameGazetteer = "pii.name.gazetteer";

        /// <summary>A US-style street address or a PO box.</summary>
        public const string Address = "pii.address";
    }
}
