// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{
    /// <summary>An approved historical backfill range. It never advances the live watermark.</summary>
    public sealed class IncrementalBackfillPlan
    {
        /// <summary>Creates a backfill plan.</summary>
        /// <param name="startExclusive">First excluded cursor.</param>
        /// <param name="endInclusive">Last included cursor.</param>
        /// <param name="partitionCount">Number of contiguous partitions; 1 through 10000.</param>
        /// <param name="approved">True when an operator approved this exact historical range.</param>
        public IncrementalBackfillPlan(IncrementalCursor startExclusive, IncrementalCursor endInclusive, int partitionCount, bool approved)
        {
            if (startExclusive == null)
            {
                throw new ArgumentNullException(nameof(startExclusive));
            }

            if (endInclusive == null)
            {
                throw new ArgumentNullException(nameof(endInclusive));
            }

            if (startExclusive.Kind != endInclusive.Kind)
            {
                throw new ArgumentException("The backfill bounds must use the same cursor policy.", nameof(endInclusive));
            }

            if (startExclusive.CompareTo(endInclusive) >= 0)
            {
                throw new ArgumentException("The backfill start must be before the end.", nameof(endInclusive));
            }

            if (partitionCount < 1 || partitionCount > 10000)
            {
                throw new ArgumentOutOfRangeException(nameof(partitionCount), "Partition count must be from 1 to 10000.");
            }

            StartExclusive = startExclusive;
            EndInclusive = endInclusive;
            PartitionCount = partitionCount;
            Approved = approved;
        }

        /// <summary>Gets the first excluded cursor.</summary>
        public IncrementalCursor StartExclusive { get; }

        /// <summary>Gets the last included cursor.</summary>
        public IncrementalCursor EndInclusive { get; }

        /// <summary>Gets the number of contiguous partitions.</summary>
        public int PartitionCount { get; }

        /// <summary>Gets whether an operator approved the range.</summary>
        public bool Approved { get; }

        /// <summary>Returns a stable hash for resume and revalidation.</summary>
        public string ComputeBackfillHash()
        {
            string material = StartExclusive.Canonical + "|" + EndInclusive.Canonical + "|" +
                PartitionCount.ToString(CultureInfo.InvariantCulture) + "|" + (Approved ? "1" : "0");
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(material)));
        }
    }

}
