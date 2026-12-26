// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// One audit profile a caller can ask <see cref="AuditRunner"/> for: a stable id, the framework behind it and the
    /// optional artifacts it can produce.
    /// </summary>
    public sealed class AuditProfileInfo
    {
        /// <summary>
        /// Other names accepted for this profile, lower case.
        /// </summary>
        public List<string> Aliases { get; set; } = new List<string>();

        /// <summary>
        /// The artifact names a run of this profile can return, such as <c>json</c>, <c>sarif</c> or <c>soa</c>.
        /// </summary>
        public List<string> Artifacts { get; set; } = new List<string>();

        /// <summary>
        /// The framework the profile audits.
        /// </summary>
        public ComplianceFramework framework { get; set; }

        /// <summary>
        /// The stable profile id, lower case, such as <c>soc2</c> or <c>appstore-apple</c>.
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// A short human title.
        /// </summary>
        public string Title { get; set; } = string.Empty;
    }

    /// <summary>
    /// The stable list of audit profiles. Ids never change once published; new profiles are only added.
    /// </summary>
    public static class AuditProfiles
    {
        /// <summary>The Apple App Store readiness profile id.</summary>
        public const string AppStoreApple = "appstore-apple";

        /// <summary>The Google Play readiness profile id.</summary>
        public const string AppStoreGoogle = "appstore-google";

        /// <summary>The GDPR profile id.</summary>
        public const string Gdpr = "gdpr";

        /// <summary>The HIPAA profile id.</summary>
        public const string Hipaa = "hipaa";

        /// <summary>The ISO/IEC 27001 profile id.</summary>
        public const string Iso27001 = "iso27001";

        private const string JsonArtifact = "json";

        private const string SarifArtifact = "sarif";

        /// <summary>The SOC 2 profile id.</summary>
        public const string Soc2 = "soc2";

        /// <summary>
        /// Lists every profile, in a fixed order. Each call returns new objects, so a caller cannot change the catalog.
        /// </summary>
        /// <returns>The profiles.</returns>
        public static List<AuditProfileInfo> List()
        {
            return new List<AuditProfileInfo>
            {
                Profile(Soc2, ComplianceFramework.Soc2, "SOC 2 readiness", new[] { "soc-2" }, new[] { JsonArtifact, SarifArtifact }),
                Profile(Iso27001, ComplianceFramework.Iso27001, "ISO/IEC 27001 readiness", new[] { "iso-27001" }, new[] { JsonArtifact, SarifArtifact, "soa" }),
                Profile(Hipaa, ComplianceFramework.Hipaa, "HIPAA readiness", Array.Empty<string>(), new[] { JsonArtifact, SarifArtifact }),
                Profile(Gdpr, ComplianceFramework.Gdpr, "GDPR readiness", Array.Empty<string>(), new[] { JsonArtifact, SarifArtifact }),
                Profile(AppStoreApple, ComplianceFramework.AppStores, "Apple App Store readiness", new[] { "apple", "appstore" }, new[] { JsonArtifact, SarifArtifact, "apple-privacy-label" }),
                Profile(AppStoreGoogle, ComplianceFramework.AppStores, "Google Play readiness", new[] { "google", "googleplay", "google-play" }, new[] { JsonArtifact, SarifArtifact, "google-data-safety" })
            };
        }

        /// <summary>
        /// Finds a profile by its id or an alias, ignoring case.
        /// </summary>
        /// <param name="name">The id or alias.</param>
        /// <param name="profile">The profile, or null when the name is unknown.</param>
        /// <returns>True when the name is known.</returns>
        public static bool TryResolve(string? name, out AuditProfileInfo? profile)
        {
            profile = null;
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            string wanted = name.Trim();
            profile = List().Find(candidate => string.Equals(candidate.Id, wanted, StringComparison.OrdinalIgnoreCase)
                || candidate.Aliases.Exists(alias => string.Equals(alias, wanted, StringComparison.OrdinalIgnoreCase)));
            return profile != null;
        }

        private static AuditProfileInfo Profile(string id, ComplianceFramework framework, string title, string[] aliases, string[] artifacts)
        {
            return new AuditProfileInfo
            {
                Id = id,
                framework = framework,
                Title = title,
                Aliases = new List<string>(aliases),
                Artifacts = new List<string>(artifacts)
            };
        }
    }
}
