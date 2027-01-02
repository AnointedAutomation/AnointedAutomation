// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.AuditFindingLimits;
using static AnointedAutomation.Utility.Text.TextSegments;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Passes when key or credential material is rotated by a recorded mechanism, fails when it is not, and does not
    /// apply when the checkout holds no key or credential material.
    /// </summary>
    internal sealed class Soc2KeyRotationCollector : Soc2Collector
    {
        /// <summary>
        /// The markers that show key or credential material exists.
        /// </summary>
        private static readonly string[] KeyTokens =
        {
            "encryption", "secret", "password", "api key", "apikey", "certificate", "private key", "credential"
        };

        /// <summary>
        /// The markers that show a rotation mechanism or procedure exists.
        /// </summary>
        private static readonly string[] RotationTokens =
        {
            "key rotation", "key-rotation", "rotate key", "rotate the key", "rotatekey", "rotation schedule",
            "rotation period", "rotation_period", "rotationperiod", "enable_key_rotation", "enablekeyrotation",
            "secret rotation", "rotate secret", "rotatesecret", "credential rotation", "rekey", "kms", "key vault",
            "keyvault", "secrets manager", "secretsmanager", "envelope encryption"
        };

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public Soc2KeyRotationCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Passes on a rotation mechanism, fails on key material without one and is not applicable without key material.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            ScannedFile? key = FirstCodeOrConfigWith(KeyTokens, out string? keyToken);
            if (key == null || keyToken == null)
            {
                NotApplicable(result, "The checkout holds no key or credential material, so key rotation does not apply to its code.");
                return;
            }

            ScannedFile? rotation = FirstFileWith(RotationTokens, out string? rotationToken);
            if (rotation != null && rotationToken != null)
            {
                Pass(
                    result,
                    "Key or credential material is rotated ('" + rotationToken + "').",
                    rotation.Path,
                    rotation.LineOf(rotationToken));
                return;
            }

            Fail(result, InFile(
                key.Path,
                key.LineOf(keyToken),
                FindingSeverity.High,
                "The checkout holds key or credential material but no rotation mechanism or procedure (KMS rotation, a key vault, a secrets manager or a documented rotation schedule) was found."));
        }
    }
}
