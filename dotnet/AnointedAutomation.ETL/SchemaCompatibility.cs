// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using AnointedAutomation.DataMapper;

namespace AnointedAutomation.ETL
{

    /// <summary>Result of schema compatibility validation between source and target.</summary>
    public sealed class SchemaCompatibility
    {
        /// <summary>Creates a compatibility report.</summary>
        /// <param name="isCompatible">True when no compatibility issue was found.</param>
        /// <param name="issues">Compatibility issues; empty when compatible.</param>
        /// <param name="sourceSchemaName">Source schema name that was validated.</param>
        /// <param name="targetSchemaName">Target schema name that was validated.</param>
        public SchemaCompatibility(bool isCompatible, IReadOnlyList<string> issues, string sourceSchemaName, string targetSchemaName)
        {
            if (issues == null) { throw new ArgumentNullException(nameof(issues)); }
            if (string.IsNullOrWhiteSpace(sourceSchemaName)) { throw new ArgumentException("The source schema name must not be empty.", nameof(sourceSchemaName)); }
            if (string.IsNullOrWhiteSpace(targetSchemaName)) { throw new ArgumentException("The target schema name must not be empty.", nameof(targetSchemaName)); }
            List<string> copy = new List<string>(issues.Count);
            for (int i = 0; i < issues.Count; i++)
            {
                string issue = issues[i];
                if (issue == null) { throw new ArgumentException("The issue list contains a null issue.", nameof(issues)); }
                copy.Add(issue);
            }

            IsCompatible = isCompatible;
            Issues = new ReadOnlyCollection<string>(copy);
            SourceSchemaName = sourceSchemaName;
            TargetSchemaName = targetSchemaName;
        }

        /// <summary>Gets whether the schemas are compatible.</summary>
        public bool IsCompatible { get; }

        /// <summary>Gets the compatibility issues.</summary>
        public IReadOnlyList<string> Issues { get; }

        /// <summary>Gets the source schema name.</summary>
        public string SourceSchemaName { get; }

        /// <summary>Gets the target schema name.</summary>
        public string TargetSchemaName { get; }
    }
}
