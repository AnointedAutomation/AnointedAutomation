// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.DataMapper;
using AnointedAutomation.DataQuality;
using AnointedAutomation.Matching;

namespace AnointedAutomation.ETL
{

    /// <summary>Verification report.</summary>
    public sealed class VerificationReport
    {
        /// <summary>Creates report.</summary>
        public VerificationReport(int writtenCount, int verifiedPresentCount, int missingCount, IReadOnlyList<string> missingKeysSample, bool readBackSupported)
        {
            if (missingKeysSample == null) { throw new ArgumentNullException(nameof(missingKeysSample)); }
            WrittenCount = writtenCount;
            VerifiedPresentCount = verifiedPresentCount;
            MissingCount = missingCount;
            MissingKeysSample = missingKeysSample;
            ReadBackSupported = readBackSupported;
        }

        /// <summary>Gets missing count.</summary>
        public int MissingCount { get; }
        /// <summary>Gets missing key sample.</summary>
        public IReadOnlyList<string> MissingKeysSample { get; }
        /// <summary>Gets whether readback was supported.</summary>
        public bool ReadBackSupported { get; }
        /// <summary>Gets verified present count.</summary>
        public int VerifiedPresentCount { get; }
        /// <summary>Gets written count.</summary>
        public int WrittenCount { get; }
    }
}
