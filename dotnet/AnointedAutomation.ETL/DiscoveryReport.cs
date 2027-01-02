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

    /// <summary>Discovery report for CLI/GUI.</summary>
    public sealed class DiscoveryReport
    {
        /// <summary>Creates report.</summary>
        public DiscoveryReport(string sourceName, ProviderCapabilities sourceCapabilities, DataSchema sourceSchema, string targetName, ProviderCapabilities targetCapabilities, DataSchema targetSchema, string sourceFingerprint)
        {
            SourceName = sourceName ?? throw new ArgumentNullException(nameof(sourceName));
            SourceCapabilities = sourceCapabilities ?? throw new ArgumentNullException(nameof(sourceCapabilities));
            SourceSchema = sourceSchema ?? throw new ArgumentNullException(nameof(sourceSchema));
            TargetName = targetName ?? throw new ArgumentNullException(nameof(targetName));
            TargetCapabilities = targetCapabilities ?? throw new ArgumentNullException(nameof(targetCapabilities));
            TargetSchema = targetSchema ?? throw new ArgumentNullException(nameof(targetSchema));
            SourceFingerprint = sourceFingerprint ?? throw new ArgumentNullException(nameof(sourceFingerprint));
        }

        /// <summary>Gets source capabilities.</summary>
        public ProviderCapabilities SourceCapabilities { get; }
        /// <summary>Gets source fingerprint.</summary>
        public string SourceFingerprint { get; }
        /// <summary>Gets source name.</summary>
        public string SourceName { get; }
        /// <summary>Gets source schema.</summary>
        public DataSchema SourceSchema { get; }
        /// <summary>Gets target capabilities.</summary>
        public ProviderCapabilities TargetCapabilities { get; }
        /// <summary>Gets target name.</summary>
        public string TargetName { get; }
        /// <summary>Gets target schema.</summary>
        public DataSchema TargetSchema { get; }
    }
}
