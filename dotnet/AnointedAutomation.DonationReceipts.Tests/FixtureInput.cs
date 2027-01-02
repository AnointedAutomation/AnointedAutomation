// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;
using AnointedAutomation.DonationReceipts.Abstractions;
using AnointedAutomation.DonationReceipts.Receipts;
using AnointedAutomation.DonationReceipts.Rules;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>
    /// One fixture case: the models read from <c>input.json</c> and the output files the stack must produce for them.
    /// Every render builds fresh options, so a second render is a second build from the same inputs.
    /// </summary>
    internal abstract class FixtureInput
    {
        /// <summary>Creates a fixture case.</summary>
        /// <param name="caseName">The case folder name.</param>
        /// <param name="donors">The donors of the case.</param>
        /// <param name="gifts">The gifts of the case.</param>
        protected FixtureInput(string caseName, IReadOnlyList<Donor> donors, IReadOnlyList<Gift> gifts)
        {
            CaseName = caseName;
            Donors = donors;
            Gifts = gifts;
        }

        /// <summary>The case folder name.</summary>
        internal string CaseName { get; }

        /// <summary>The donors of the case, in the order the file lists them.</summary>
        internal IReadOnlyList<Donor> Donors { get; }

        /// <summary>The gifts of the case, in the order the file lists them.</summary>
        internal IReadOnlyList<Gift> Gifts { get; }

        /// <summary>
        /// The expected output files this stack produces today, in the order they must be produced. A case whose
        /// expected file lands with a later issue has none here.
        /// </summary>
        internal abstract IReadOnlyList<string> OutputFileNames { get; }

        /// <summary>
        /// The expected output files that are stored for a later issue and are not produced by this stack yet: the
        /// template files wait for #830 and the statement files wait for #831. They are checked for presence only until
        /// the code that produces them lands.
        /// </summary>
        internal abstract IReadOnlyList<string> PendingOutputFileNames { get; }

        /// <summary>Copies a list in a seeded random order.</summary>
        /// <param name="items">The items to shuffle.</param>
        /// <param name="random">The seeded shuffle source.</param>
        /// <returns>A new list with the same items.</returns>
        protected static IReadOnlyList<TItem> Shuffle<TItem>(IReadOnlyList<TItem> items, Random random)
        {
            List<TItem> copy = new List<TItem>(items);
            for (int i = copy.Count - 1; i > 0; i--)
            {
                int swapWith = random.Next(i + 1);
                TItem held = copy[i];
                copy[i] = copy[swapWith];
                copy[swapWith] = held;
            }

            return copy;
        }

        /// <summary>Builds one output file the stack produces today.</summary>
        /// <param name="fileName">The output file name, one of <see cref="OutputFileNames"/>.</param>
        /// <returns>The exact text the stack must produce.</returns>
        internal abstract string Render(string fileName);

        /// <summary>Copies the case with its donor and gift lists in another order.</summary>
        /// <param name="random">The seeded shuffle source.</param>
        /// <returns>The same case with shuffled input.</returns>
        internal abstract FixtureInput Shuffled(Random random);
    }
}
