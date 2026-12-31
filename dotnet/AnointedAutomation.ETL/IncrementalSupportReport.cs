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
    /// <summary>Result of checking whether incremental extraction is supported.</summary>
    public sealed class IncrementalSupportReport
    {
        /// <summary>Creates a report.</summary>
        /// <param name="isSupported">True when incremental extraction is supported.</param>
        /// <param name="reasons">Reasons the source is unsupported; empty when supported.</param>
        public IncrementalSupportReport(bool isSupported, IReadOnlyList<string> reasons)
        {
            if (reasons == null)
            {
                throw new ArgumentNullException(nameof(reasons));
            }

            List<string> copy = new List<string>(reasons.Count);
            for (int i = 0; i < reasons.Count; i++)
            {
                string reason = reasons[i];
                if (reason == null)
                {
                    throw new ArgumentException("The support reasons contain a null entry.", nameof(reasons));
                }

                copy.Add(reason);
            }

            IsSupported = isSupported;
            Reasons = new ReadOnlyCollection<string>(copy);
        }

        /// <summary>Gets whether incremental extraction is supported.</summary>
        public bool IsSupported { get; }

        /// <summary>Gets the unsupported reasons; empty when supported.</summary>
        public IReadOnlyList<string> Reasons { get; }
    }

}
