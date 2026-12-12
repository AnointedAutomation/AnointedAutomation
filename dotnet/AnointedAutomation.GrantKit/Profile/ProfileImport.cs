// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.GrantKit.Mapping;

namespace AnointedAutomation.GrantKit.Profile
{
    /// <summary>
    /// The result of one profile import: the profile when it could be built, and every finding the import reported.
    /// A missing name or an invalid employer identification number is a finding, never an exception.
    /// </summary>
    public sealed class ProfileImport
    {
        /// <summary>Creates an import result.</summary>
        /// <param name="Profile">The profile, or null when the data cannot make one.</param>
        /// <param name="Findings">The findings of the import, in the order they were found. Not null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="Findings"/> is null.</exception>
        public ProfileImport(OrganizationProfile? Profile, IReadOnlyList<MappingFinding> Findings)
        {
            if (Findings == null)
            {
                throw new ArgumentNullException(nameof(Findings));
            }

            List<MappingFinding> copy = new List<MappingFinding>(Findings.Count);
            for (int i = 0; i < Findings.Count; i++)
            {
                MappingFinding finding = Findings[i];
                if (finding == null)
                {
                    throw new ArgumentException("A finding must not be null.", nameof(Findings));
                }
                copy.Add(finding);
            }

            this.Profile = Profile;
            this.Findings = copy.AsReadOnly();
        }

        /// <summary>The profile, or null when the data cannot make one.</summary>
        public OrganizationProfile? Profile { get; }

        /// <summary>The findings of the import, in the order they were found.</summary>
        public IReadOnlyList<MappingFinding> Findings { get; }
    }
}
