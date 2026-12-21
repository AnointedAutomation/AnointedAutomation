// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.DonationReceipts
{
    /// <summary>
    /// The rules <see cref="HouseholdResolver"/> applies: which donors may be grouped and which pairs must stay
    /// apart. Every setting is a required constructor argument, so no grouping happens by accident.
    /// </summary>
    public sealed class HouseholdOptions
    {
        private readonly IReadOnlyList<(string, string)> _doNotMerge;

        /// <summary>Creates household options.</summary>
        /// <param name="groupByAddress">
        /// True to group donors with the same normalized postal address and the same family name.
        /// </param>
        /// <param name="mergeBySharedEmail">True to group donors that share an email address.</param>
        /// <param name="stripPlusTag">
        /// True to ignore a plus tag in the local part of an email address, so <c>a+x@example.com</c> matches
        /// <c>a@example.com</c>.
        /// </param>
        /// <param name="doNotMerge">Pairs of donor ids that must stay in separate households. The list is copied.</param>
        /// <exception cref="ArgumentNullException"><paramref name="doNotMerge"/> is null.</exception>
        /// <exception cref="ArgumentException">A pair is missing an id, or names the same donor twice.</exception>
        public HouseholdOptions(bool groupByAddress, bool mergeBySharedEmail, bool stripPlusTag, IReadOnlyList<(string, string)> doNotMerge)
        {
            if (doNotMerge == null)
            {
                throw new ArgumentNullException(nameof(doNotMerge));
            }

            (string, string)[] copy = new (string, string)[doNotMerge.Count];
            for (int i = 0; i < doNotMerge.Count; i++)
            {
                (string left, string right) = doNotMerge[i];
                if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right))
                {
                    throw new ArgumentException("A doNotMerge pair needs two donor ids.", nameof(doNotMerge));
                }
                if (string.Equals(left, right, StringComparison.Ordinal))
                {
                    throw new ArgumentException("A doNotMerge pair needs two different donor ids.", nameof(doNotMerge));
                }

                copy[i] = (left, right);
            }

            GroupByAddress = groupByAddress;
            MergeBySharedEmail = mergeBySharedEmail;
            StripPlusTag = stripPlusTag;
            _doNotMerge = Array.AsReadOnly(copy);
        }

        /// <summary>Pairs of donor ids that must stay in separate households.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public IReadOnlyList<(string, string)> DoNotMerge { get { return _doNotMerge; } }

        /// <summary>True to group donors with the same normalized postal address and the same family name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public bool GroupByAddress { get; }

        /// <summary>True to group donors that share an email address.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool MergeBySharedEmail { get; }

        /// <summary>True to ignore a plus tag in the local part of an email address.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool StripPlusTag { get; }
    }
}
