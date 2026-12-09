// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Enums;

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// A catalogued virtue as a first-class <see cref="MoralConcept"/>, so it can be part of an
    /// <see cref="Act"/> that <see cref="Reality.Witness(Act)"/> reads against God's character. It
    /// answers to the entry's own Scripture. Virtues that already have a hand-written concept keep
    /// their richer behavior; <see cref="VirtueCatalog.Concept(VirtueId)"/> returns that concept for
    /// them and a <see cref="CataloguedVirtue"/> only for a catalogued virtue that has no concept class.
    /// </summary>
    public sealed class CataloguedVirtue : MoralConcept
    {
        /// <summary>
        /// Creates the concept for a catalogued virtue.
        /// </summary>
        /// <param name="entry">The entry.</param>
        /// <exception cref="ArgumentNullException">Thrown when the entry is null.</exception>
        public CataloguedVirtue(VirtueEntry entry)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }

            Entry = entry;
        }

        /// <summary>The catalog entry.</summary>
        public VirtueEntry Entry { get; }

        /// <summary>The stable id's name.</summary>
        public override string Name
        {
            get
            {
                return Entry.Id.ToString();
            }
        }

        /// <summary>The entry's first Scripture reference; all of them are on <see cref="VirtueEntry.References"/>.</summary>
        public override string Scripture
        {
            get
            {
                return Entry.Scripture;
            }
        }

        /// <summary>A virtue carries no gravity of its own.</summary>
        public override Gravity Gravity
        {
            get
            {
                return Gravity.None;
            }
        }
    }
}
