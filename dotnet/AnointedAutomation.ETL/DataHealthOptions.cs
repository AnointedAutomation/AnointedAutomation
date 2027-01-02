// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.DataMigration;
using AnointedAutomation.DataQuality;
using AnointedAutomation.Matching;


namespace AnointedAutomation.ETL
{

    /// <summary>Run limits and sample masking for a data health run.</summary>
    public sealed class DataHealthOptions
    {
        /// <summary>The default record bound.</summary>
        public const int DefaultMaxRecords = 100000;

        /// <summary>The default sample size per finding.</summary>
        public const int DefaultSampleLimit = 3;

        /// <summary>The largest sample size a caller may ask for.</summary>
        public const int MaximumSampleLimit = 20;

        /// <summary>Creates options with defaults: a bounded read, masked samples, three samples per finding and the MatchingConfiguration block bounds.</summary>
        public DataHealthOptions() : this(DefaultMaxRecords, false, DefaultSampleLimit, MatchingConfiguration.DefaultMaxCandidatesPerBlock, MatchingConfiguration.DefaultMaxComparisonsPerBlock)
        {
        }

        /// <summary>Creates options with the default per-block candidate and comparison caps.</summary>
        /// <param name="maxRecords">Read bound from 1 to <see cref="SchemaSampler.MaximumRecordBound"/>.</param>
        /// <param name="includeUnmaskedSamples">True only when the caller explicitly wants raw sample values.</param>
        /// <param name="sampleLimit">Sample count per finding from 0 to <see cref="MaximumSampleLimit"/>.</param>
        public DataHealthOptions(int maxRecords, bool includeUnmaskedSamples, int sampleLimit)
            : this(maxRecords, includeUnmaskedSamples, sampleLimit, MatchingConfiguration.DefaultMaxCandidatesPerBlock, MatchingConfiguration.DefaultMaxComparisonsPerBlock)
        {
        }

        /// <summary>Creates options.</summary>
        /// <param name="maxRecords">Read bound from 1 to <see cref="SchemaSampler.MaximumRecordBound"/>.</param>
        /// <param name="includeUnmaskedSamples">True only when the caller explicitly wants raw sample values.</param>
        /// <param name="sampleLimit">Sample count per finding from 0 to <see cref="MaximumSampleLimit"/>.</param>
        /// <param name="maxCandidatesPerBlock">Maximum candidates scored in one probable-duplicate block, greater than 0.</param>
        /// <param name="maxComparisonsPerBlock">Maximum pair comparisons scored in one probable-duplicate block, greater than 0.</param>
        public DataHealthOptions(int maxRecords, bool includeUnmaskedSamples, int sampleLimit, int maxCandidatesPerBlock, int maxComparisonsPerBlock)
        {
            if (maxRecords < 1 || maxRecords > SchemaSampler.MaximumRecordBound)
            {
                throw new ArgumentOutOfRangeException(nameof(maxRecords), "The record bound must be from 1 to " + SchemaSampler.MaximumRecordBound + ".");
            }

            if (sampleLimit < 0 || sampleLimit > MaximumSampleLimit)
            {
                throw new ArgumentOutOfRangeException(nameof(sampleLimit), "The sample limit must be from 0 to " + MaximumSampleLimit + ".");
            }

            if (maxCandidatesPerBlock < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxCandidatesPerBlock), "The per-block candidate bound must be greater than 0.");
            }

            if (maxComparisonsPerBlock < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxComparisonsPerBlock), "The per-block comparison bound must be greater than 0.");
            }

            IncludeUnmaskedSamples = includeUnmaskedSamples;
            MaxCandidatesPerBlock = maxCandidatesPerBlock;
            MaxComparisonsPerBlock = maxComparisonsPerBlock;
            MaxRecords = maxRecords;
            SampleLimit = sampleLimit;
        }

        /// <summary>Gets whether raw sample values are included; false by default.</summary>
        public bool IncludeUnmaskedSamples { get; }

        /// <summary>Gets the maximum candidates scored in one probable-duplicate block.</summary>
        public int MaxCandidatesPerBlock { get; }

        /// <summary>Gets the maximum pair comparisons scored in one probable-duplicate block.</summary>
        public int MaxComparisonsPerBlock { get; }

        /// <summary>Gets the record bound.</summary>
        public int MaxRecords { get; }

        /// <summary>Gets the sample count per finding.</summary>
        public int SampleLimit { get; }
    }

}
