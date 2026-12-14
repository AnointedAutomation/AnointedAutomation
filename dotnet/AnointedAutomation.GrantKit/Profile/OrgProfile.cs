// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using AnointedAutomation.GrantKit.Mapping;

namespace AnointedAutomation.GrantKit.Profile
{
    /// <summary>
    /// The organization facts a grant application asks for again and again, named the way the public Candid
    /// organization data names them so a profile can be filled from data the organization already has. The kit never
    /// calls Candid: <see cref="OrgProfileJson.Load"/> reads one JSON object. Candid publishes no national common
    /// application form; it publishes the organization data it can prepopulate into an application.
    /// </summary>
    /// <remarks>
    /// Demographic data loads into <see cref="Sensitive"/> and stays out of every mapped report unless a template
    /// field names one value inside it by path.
    /// </remarks>
    public sealed class OrgProfile
    {
        /// <summary>Creates a profile.</summary>
        /// <param name="Ein">The employer identification number as written, or null.</param>
        /// <param name="OrganizationName">The organization name, or null.</param>
        /// <param name="AddressLine1">The first address line, or null.</param>
        /// <param name="City">The city, or null.</param>
        /// <param name="State">The state, or null.</param>
        /// <param name="Zip">The postal code, or null.</param>
        /// <param name="WebsiteUrl">The web address, or null.</param>
        /// <param name="yearFounded">The year the organization was founded, or null.</param>
        /// <param name="Mission">The mission statement, or null.</param>
        /// <param name="NteeCode">The National Taxonomy of Exempt Entities code, or null.</param>
        /// <param name="SubsectionCode">The tax subsection code, or null.</param>
        /// <param name="Programs">The programs, in file order. Not null.</param>
        /// <param name="totalRevenue">The total revenue, or null when unknown.</param>
        /// <param name="expensesTotal">The total expenses, or null when unknown.</param>
        /// <param name="BoardChairName">The board chair, or null.</param>
        /// <param name="BoardOfDirectors">The board members, in file order. Not null.</param>
        /// <param name="Extra">The top-level keys the kit does not know, as one object. Not null.</param>
        /// <param name="Sensitive">The demographic keys, as one object. Not null.</param>
        /// <param name="MappingRoot">The one object a <c>profile.</c> template path resolves against. Not null.</param>
        /// <param name="MappingData">The resolver over <paramref name="MappingRoot"/>. Not null.</param>
        /// <param name="LoadFindings">The findings of the load, in order. Not null.</param>
        /// <exception cref="ArgumentNullException">A dependency is null.</exception>
        /// <exception cref="ArgumentException">A JSON element is not an object.</exception>
        internal OrgProfile(
            string? Ein,
            string? OrganizationName,
            string? AddressLine1,
            string? City,
            string? State,
            string? Zip,
            string? WebsiteUrl,
            int? yearFounded,
            string? Mission,
            string? NteeCode,
            string? SubsectionCode,
            IReadOnlyList<OrgProgram> Programs,
            decimal? totalRevenue,
            decimal? expensesTotal,
            string? BoardChairName,
            IReadOnlyList<string> BoardOfDirectors,
            JsonElement Extra,
            JsonElement Sensitive,
            JsonElement MappingRoot,
            ProgramData MappingData,
            IReadOnlyList<MappingFinding> LoadFindings)
        {
            if (Programs == null)
            {
                throw new ArgumentNullException(nameof(Programs));
            }
            if (BoardOfDirectors == null)
            {
                throw new ArgumentNullException(nameof(BoardOfDirectors));
            }
            if (MappingData == null)
            {
                throw new ArgumentNullException(nameof(MappingData));
            }
            if (LoadFindings == null)
            {
                throw new ArgumentNullException(nameof(LoadFindings));
            }
            RequireObject(Extra, nameof(Extra));
            RequireObject(Sensitive, nameof(Sensitive));
            RequireObject(MappingRoot, nameof(MappingRoot));

            List<OrgProgram> programs = new List<OrgProgram>(Programs.Count);
            for (int i = 0; i < Programs.Count; i++)
            {
                programs.Add(Programs[i]);
            }

            List<string> board = new List<string>(BoardOfDirectors.Count);
            for (int i = 0; i < BoardOfDirectors.Count; i++)
            {
                board.Add(BoardOfDirectors[i]);
            }

            List<MappingFinding> findings = new List<MappingFinding>(LoadFindings.Count);
            for (int i = 0; i < LoadFindings.Count; i++)
            {
                findings.Add(LoadFindings[i]);
            }

            this.Ein = Ein;
            this.OrganizationName = OrganizationName;
            this.AddressLine1 = AddressLine1;
            this.City = City;
            this.State = State;
            this.Zip = Zip;
            this.WebsiteUrl = WebsiteUrl;
            this.yearFounded = yearFounded;
            this.Mission = Mission;
            this.NteeCode = NteeCode;
            this.SubsectionCode = SubsectionCode;
            this.Programs = programs.AsReadOnly();
            this.totalRevenue = totalRevenue;
            this.expensesTotal = expensesTotal;
            this.BoardChairName = BoardChairName;
            this.BoardOfDirectors = board.AsReadOnly();
            this.Extra = Extra;
            this.Sensitive = Sensitive;
            this.MappingRoot = MappingRoot;
            this.MappingData = MappingData;
            this.LoadFindings = findings.AsReadOnly();
        }

        /// <summary>The employer identification number as written, or null.</summary>
        public string? Ein { get; }

        /// <summary>The organization name, or null.</summary>
        public string? OrganizationName { get; }

        /// <summary>The first address line, or null.</summary>
        public string? AddressLine1 { get; }

        /// <summary>The city, or null.</summary>
        public string? City { get; }

        /// <summary>The state, or null.</summary>
        public string? State { get; }

        /// <summary>The postal code, or null.</summary>
        public string? Zip { get; }

        /// <summary>The web address, or null.</summary>
        public string? WebsiteUrl { get; }

        /// <summary>The year the organization was founded, or null.</summary>
        public int? yearFounded { get; }

        /// <summary>The mission statement, or null.</summary>
        public string? Mission { get; }

        /// <summary>The National Taxonomy of Exempt Entities code, or null.</summary>
        public string? NteeCode { get; }

        /// <summary>The tax subsection code, or null.</summary>
        public string? SubsectionCode { get; }

        /// <summary>The programs, in file order.</summary>
        public IReadOnlyList<OrgProgram> Programs { get; }

        /// <summary>The total revenue, or null when unknown.</summary>
        public decimal? totalRevenue { get; }

        /// <summary>The total expenses, or null when unknown.</summary>
        public decimal? expensesTotal { get; }

        /// <summary>The board chair, or null.</summary>
        public string? BoardChairName { get; }

        /// <summary>The board members, in file order.</summary>
        public IReadOnlyList<string> BoardOfDirectors { get; }

        /// <summary>The top-level keys the kit does not know, as one object.</summary>
        public JsonElement Extra { get; }

        /// <summary>The demographic keys, as one object. A report leaves them out unless a field names one.</summary>
        public JsonElement Sensitive { get; }

        /// <summary>The one object a <c>profile.</c> template path resolves against.</summary>
        public JsonElement MappingRoot { get; }

        /// <summary>The findings of the load, in order.</summary>
        public IReadOnlyList<MappingFinding> LoadFindings { get; }

        /// <summary>The resolver over <see cref="MappingRoot"/>.</summary>
        internal ProgramData MappingData { get; }

        private static void RequireObject(JsonElement element, string name)
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                throw new ArgumentException(
                    "The profile element '" + name + "' must be a JSON object, not " + element.ValueKind + ".",
                    name);
            }
        }
    }
}
