// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;

namespace AnointedAutomation.Algorithms.QrCode
{
    /// <summary>
    /// Describes the Reed–Solomon block layout for one (version, error-correction level):
    /// how many blocks of each group there are and how many data codewords each holds, plus
    /// the per-block EC codeword count (ISO/IEC 18004 Table 9).
    /// </summary>
    internal sealed class QrEcBlocks
    {

        public QrEcBlocks(int ecPerBlock, int g1Blocks, int g1Data, int g2Blocks, int g2Data)
        {
            EcCodewordsPerBlock = ecPerBlock;
            Group1Blocks = g1Blocks;
            Group1DataCodewords = g1Data;
            Group2Blocks = g2Blocks;
            Group2DataCodewords = g2Data;
        }
        public int EcCodewordsPerBlock { get; }
        public int Group1Blocks { get; }
        public int Group1DataCodewords { get; }
        public int Group2Blocks { get; }
        public int Group2DataCodewords { get; }

        /// <summary>Total blocks across both groups.</summary>
        public int TotalBlocks => Group1Blocks + Group2Blocks;

        /// <summary>Total data codewords across both groups.</summary>
        public int TotalDataCodewords => (Group1Blocks * Group1DataCodewords) + (Group2Blocks * Group2DataCodewords);
    }
}
