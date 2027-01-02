// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.ETL
{
    /// <summary>Verification of source/target key sets and record content using readback and canonical checksums.</summary>
    public sealed class KeySetVerificationReport
    {
        /// <summary>Creates a report.</summary>
        public KeySetVerificationReport(int sourceRecordCount, int matchedCount, int missingFromTargetCount, int missingSourceKeyCount, int checksumMismatchCount, int mappingFailedCount, bool readBackSupported, int unverifiableCount, IReadOnlyList<string> missingKeysSample, IReadOnlyList<string> missingSourceKeysSample, IReadOnlyList<string> mismatchedKeysSample)
        {
            if (missingKeysSample == null) { throw new ArgumentNullException(nameof(missingKeysSample)); }
            if (missingSourceKeysSample == null) { throw new ArgumentNullException(nameof(missingSourceKeysSample)); }
            if (mismatchedKeysSample == null) { throw new ArgumentNullException(nameof(mismatchedKeysSample)); }
            SourceRecordCount = sourceRecordCount;
            MatchedCount = matchedCount;
            MissingFromTargetCount = missingFromTargetCount;
            MissingSourceKeyCount = missingSourceKeyCount;
            ChecksumMismatchCount = checksumMismatchCount;
            MappingFailedCount = mappingFailedCount;
            ReadBackSupported = readBackSupported;
            MissingKeysSample = missingKeysSample;
            MissingSourceKeysSample = missingSourceKeysSample;
            MismatchedKeysSample = mismatchedKeysSample;
            UnverifiableCount = unverifiableCount;
            KeySetsMatch = MissingFromTargetCount == 0 && missingSourceKeyCount == 0 && mappingFailedCount == 0 && unverifiableCount == 0;
            ContentMatches = MatchedCount == SourceRecordCount;
        }
    
        /// <summary>Gets checksum mismatch count.</summary>
        public int ChecksumMismatchCount { get; }
        /// <summary>Gets whether every source record's content matched its target readback.</summary>
        public bool ContentMatches { get; }
        /// <summary>Gets whether every source record was mapped and its key is present in the target.</summary>
        public bool KeySetsMatch { get; }
        /// <summary>Gets matched count.</summary>
        public int MatchedCount { get; }
        /// <summary>Gets mapping failed count.</summary>
        public int MappingFailedCount { get; }
        /// <summary>Gets missing key sample.</summary>
        public IReadOnlyList<string> MissingKeysSample { get; }
        /// <summary>Gets missing from target count.</summary>
        public int MissingFromTargetCount { get; }
        /// <summary>Gets source records that have no source key and therefore cannot be matched to a target key.</summary>
        public int MissingSourceKeyCount { get; }
        /// <summary>Gets source ids of records that have no source key (capped at 20).</summary>
        public IReadOnlyList<string> MissingSourceKeysSample { get; }
        /// <summary>Gets whether readback was supported.</summary>
        public bool ReadBackSupported { get; }
        /// <summary>Gets source record count.</summary>
        public int SourceRecordCount { get; }
        /// <summary>Gets source records that could not be verified because the target does not support readback.</summary>
        public int UnverifiableCount { get; }
        /// <summary>Gets mismatched key sample.</summary>
        public IReadOnlyList<string> MismatchedKeysSample { get; }
    }
}
