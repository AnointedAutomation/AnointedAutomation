// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;

namespace AnointedAutomation.GrantKit.Profile
{
    /// <summary>
    /// The organization facts that funder applications ask for again and again, in the shape Candid documents publicly.
    /// Immutable. The raw document is kept as <see cref="Json"/>, so a template can read any documented field with a
    /// <c>profile.</c> path, and fields the kit does not model are kept in <see cref="Extra"/> instead of being dropped.
    /// </summary>
    public sealed class OrgProfile
    {
        internal OrgProfile(
            string Ein,
            bool einValid,
            string Name,
            string AddressLine1,
            string City,
            string State,
            string Zip,
            string WebsiteUrl,
            string YearFounded,
            string Mission,
            string NteeCode,
            string SubsectionCode,
            IReadOnlyList<OrgProgram> Programs,
            decimal totalRevenue,
            decimal expensesTotal,
            string BoardChairName,
            IReadOnlyList<string> BoardOfDirectors,
            IReadOnlyDictionary<string, string> Extra,
            JsonElement Json)
        {
            this.Ein = Ein;
            this.einValid = einValid;
            this.Name = Name;
            this.AddressLine1 = AddressLine1;
            this.City = City;
            this.State = State;
            this.Zip = Zip;
            this.WebsiteUrl = WebsiteUrl;
            this.YearFounded = YearFounded;
            this.Mission = Mission;
            this.NteeCode = NteeCode;
            this.SubsectionCode = SubsectionCode;
            this.Programs = Programs;
            this.totalRevenue = totalRevenue;
            this.expensesTotal = expensesTotal;
            this.BoardChairName = BoardChairName;
            this.BoardOfDirectors = BoardOfDirectors;
            this.Extra = Extra;
            this.Json = Json;
        }

        /// <summary>The employer identification number as the file writes it, or an empty string.</summary>
        public string Ein { get; }

        /// <summary>True when <see cref="Ein"/> is nine digits with an optional dash after the second.</summary>
        public bool einValid { get; }

        /// <summary>The organization name, from <c>organization_name</c>.</summary>
        public string Name { get; }

        /// <summary>The first address line, from <c>address_line_1</c>.</summary>
        public string AddressLine1 { get; }

        /// <summary>The city.</summary>
        public string City { get; }

        /// <summary>The state code.</summary>
        public string State { get; }

        /// <summary>The ZIP code.</summary>
        public string Zip { get; }

        /// <summary>The website URL, or an empty string.</summary>
        public string WebsiteUrl { get; }

        /// <summary>The year the organization was founded, as text, or an empty string.</summary>
        public string YearFounded { get; }

        /// <summary>The mission statement, or an empty string.</summary>
        public string Mission { get; }

        /// <summary>The NTEE code, or an empty string.</summary>
        public string NteeCode { get; }

        /// <summary>The subsection code, or an empty string.</summary>
        public string SubsectionCode { get; }

        /// <summary>The programs, in file order.</summary>
        public IReadOnlyList<OrgProgram> Programs { get; }

        /// <summary>The total revenue, from <c>total_revenue</c>.</summary>
        public decimal totalRevenue { get; }

        /// <summary>The total expenses, from <c>expenses_total</c>.</summary>
        public decimal expensesTotal { get; }

        /// <summary>The board chair name, or an empty string.</summary>
        public string BoardChairName { get; }

        /// <summary>The board members, in file order.</summary>
        public IReadOnlyList<string> BoardOfDirectors { get; }

        /// <summary>The top-level fields the kit does not model, as name and raw JSON text, in ordinal name order.</summary>
        public IReadOnlyDictionary<string, string> Extra { get; }

        /// <summary>The whole profile document, for <c>profile.</c> paths.</summary>
        public JsonElement Json { get; }
    }

    /// <summary>One program of an organization profile. Immutable.</summary>
    public sealed class OrgProgram
    {
        internal OrgProgram(
            string Name,
            string Description,
            string TargetPopulation,
            IReadOnlyList<string> AreasServed)
        {
            this.Name = Name;
            this.Description = Description;
            this.TargetPopulation = TargetPopulation;
            this.AreasServed = AreasServed;
        }

        /// <summary>The program name.</summary>
        public string Name { get; }

        /// <summary>The program description, or an empty string.</summary>
        public string Description { get; }

        /// <summary>The people the program serves, or an empty string.</summary>
        public string TargetPopulation { get; }

        /// <summary>The areas the program serves, in file order.</summary>
        public IReadOnlyList<string> AreasServed { get; }
    }
}
