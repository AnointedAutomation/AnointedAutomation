// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.GrantKit.Profile
{
    /// <summary>
    /// One program of an organization, named the way the public Candid organization data names it: a name, a
    /// description, the population it targets and the areas it serves.
    /// </summary>
    public sealed class OrgProgram
    {
        /// <summary>Creates one program.</summary>
        /// <param name="Name">The program name, or null.</param>
        /// <param name="Description">The program description, or null.</param>
        /// <param name="TargetPopulation">The population the program targets, or null.</param>
        /// <param name="AreasServed">The areas the program serves, in order. Not null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="AreasServed"/> is null.</exception>
        internal OrgProgram(
            string? Name,
            string? Description,
            string? TargetPopulation,
            IReadOnlyList<string> AreasServed)
        {
            if (AreasServed == null)
            {
                throw new ArgumentNullException(nameof(AreasServed));
            }

            List<string> areas = new List<string>(AreasServed.Count);
            for (int i = 0; i < AreasServed.Count; i++)
            {
                areas.Add(AreasServed[i]);
            }

            this.Name = Name;
            this.Description = Description;
            this.TargetPopulation = TargetPopulation;
            this.AreasServed = areas.AsReadOnly();
        }

        /// <summary>The program name, or null.</summary>
        public string? Name { get; }

        /// <summary>The program description, or null.</summary>
        public string? Description { get; }

        /// <summary>The population the program targets, or null.</summary>
        public string? TargetPopulation { get; }

        /// <summary>The areas the program serves, in order.</summary>
        public IReadOnlyList<string> AreasServed { get; }
    }
}
