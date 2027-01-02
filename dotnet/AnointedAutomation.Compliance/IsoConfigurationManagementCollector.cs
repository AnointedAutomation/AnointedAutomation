// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

using static AnointedAutomation.Compliance.AuditFindingLimits;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// Fails on an insecure configuration default, passes when a configuration baseline exists, and does not apply when
    /// the checkout carries no configuration.
    /// </summary>
    internal sealed class IsoConfigurationManagementCollector : SharedCollector
    {

        /// <summary>
        /// Creates the collector.
        /// </summary>
        /// <param name="scan">The checkout scan.</param>
        /// <param name="definition">The catalog definition.</param>
        public IsoConfigurationManagementCollector(SharedEvidenceScan scan, FrameworkControlDefinition definition)
            : base(scan, definition)
        {
        }

        /// <summary>
        /// Reports insecure defaults, passes on a configuration baseline and is not applicable otherwise.
        /// </summary>
        /// <param name="result">The result to fill.</param>
        protected override void CollectCore(ControlResult result)
        {
            CheckDefaults(result);

            if (result.Findings.Count > 0)
            {
                return;
            }

            ScannedFile? configuration = FindConfiguration();
            if (configuration != null)
            {
                Pass(result, "A configuration baseline is committed and carries no insecure default.", configuration.Path, 1);
                return;
            }

            NotApplicable(result, "The checkout declares no configuration file, so configuration management does not apply to its code.");
        }

        private void CheckDefaults(ControlResult result)
        {
            int reported = 0;
            foreach (ScannedFile file in Scan.CodeOrConfigFiles())
            {
                if (IsTestSource(file.Path))
                {
                    continue;
                }

                // A configuration file states a default a hardened baseline would not ship. In code, a named argument
                // such as httpOnly: false is a call argument, so only the settings that are insecure wherever they
                // appear are read here.
                Regex insecureDefault = IsConfigurationFile(file.Path)
                    ? IsoPracticeMarkers.InsecureConfigurationDefault
                    : IsoPracticeMarkers.InsecureCodeDefault;
                string[] lines = file.Text.Split('\n');
                for (int i = 0; i < lines.Length && reported < MaxFindings; i++)
                {
                    if (IsComment(lines[i]))
                    {
                        continue;
                    }

                    if (!insecureDefault.CheckedIsMatch(lines[i]))
                    {
                        continue;
                    }

                    result.status = ControlStatus.Fail;
                    result.Findings.Add(InFile(
                        file.Path,
                        i + 1,
                        FindingSeverity.High,
                        "An insecure configuration default is enabled, so a hardened baseline is not in place."));
                    reported++;
                }
            }
        }

        /// <summary>
        /// Finds a configuration file or a container build file.
        /// </summary>
        /// <returns>The file, or null.</returns>
        private ScannedFile? FindConfiguration()
        {
            return Scan.Files.FirstOrDefault(file => IsConfigurationFile(file.Path));
        }

        /// <summary>
        /// Tells whether a path is a configuration baseline rather than code, so a configuration key and a named
        /// argument are told apart.
        /// </summary>
        /// <param name="path">The repository relative path.</param>
        /// <returns>True when the path is a configuration file.</returns>
        private static bool IsConfigurationFile(string path)
        {
            if (string.Equals(Path.GetFileName(path), "Dockerfile", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            string extension = Path.GetExtension(path);
            return IsoPracticeMarkers.ConfigurationExtensions.Any(candidate => string.Equals(extension, candidate, StringComparison.OrdinalIgnoreCase));
        }
    }
}
