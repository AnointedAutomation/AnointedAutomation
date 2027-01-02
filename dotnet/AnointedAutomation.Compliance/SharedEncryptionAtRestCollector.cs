// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.EvidenceFindingLimits;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Passes when the checkout encrypts its data stores at rest, fails when a store is configured without any
    /// encryption setting, and does not apply when the checkout stores no data locally.
    /// </summary>
    internal sealed class SharedEncryptionAtRestCollector : SharedCollector
    {
        /// <summary>
        /// The markers that prove encryption at rest is configured.
        /// </summary>
        private static readonly string[] EncryptionTokens =
        {
            "encryption", "encrypted", "encrypt(", "encrypting", "aes", "kms", "transparentdataencryption", "tde",
            "serversideencryption", "diskencryption", "at rest", "envelopeencryption"
        };

        /// <summary>
        /// The markers that show the checkout owns a data store.
        /// </summary>
        private static readonly string[] StoreTokens =
        {
            "dbcontext", "sqlconnection", "npgsql", "mongoclient", "mongoose", "sqlalchemy", "jdbc", "entityframework",
            "bucket", "blobcontainer", "connectionstring", "postgres", "mysql", "mongodb", "redis", "elasticsearch",
            "dynamodb", "firestore", "bigquery", "snowflake", "parquet", "sqlite"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public SharedEncryptionAtRestCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on an encryption setting, fails on a data store with none, and is not applicable otherwise.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            foreach (string token in EncryptionTokens)
            {
                ScannedFile? file = Scan.FirstCodeOrConfigContaining(token);
                if (file != null)
                {
                    Pass(result, "An encryption-at-rest setting was found ('" + token + "').", file.Path, file.LineOf(token));
                    return;
                }
            }

            foreach (string token in StoreTokens)
            {
                ScannedFile? file = Scan.FirstCodeOrConfigContaining(token);
                if (file != null)
                {
                    Fail(result, InFile(
                        file.Path,
                        file.LineOf(token),
                        FindingSeverity.High,
                        "A data store is configured ('" + token + "') but no encryption-at-rest setting was found in the checkout."));
                    return;
                }
            }

            NotApplicable(result, "The checkout configures no data store, so encryption at rest does not apply to its code.");
        }
    }
}
