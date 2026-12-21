// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AnointedAutomation.DonationReceipts
{
    /// <summary>
    /// Groups donors into <see cref="Household"/>s so a family or a shared email receives one statement instead of
    /// several. Grouping runs in a fixed order over donor ids sorted ordinally: an explicit household id first, then a
    /// shared email when <see cref="HouseholdOptions.MergeBySharedEmail"/> is on, then an identical normalized postal
    /// address plus the same family name when <see cref="HouseholdOptions.GroupByAddress"/> is on. A name alone never
    /// merges donors, and the pairs in <see cref="HouseholdOptions.DoNotMerge"/> are always kept apart.
    /// </summary>
    public static class HouseholdResolver
    {
        /// <summary>
        /// Groups the donors without changing them. The result is deterministic: the same donors and options produce
        /// the same households, members and findings in the same order, whatever order the input arrives in.
        /// </summary>
        /// <param name="donors">The donors to group.</param>
        /// <param name="options">The grouping rules.</param>
        /// <returns>The households and the findings staff should review.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="donors"/> or <paramref name="options"/> is null.</exception>
        /// <exception cref="ArgumentException">An element of <paramref name="donors"/> is null, or a donor id repeats.</exception>
        public static HouseholdResult Resolve(IEnumerable<Donor> donors, HouseholdOptions options)
        {
            if (donors == null)
            {
                throw new ArgumentNullException(nameof(donors));
            }
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            List<Donor> ordered = OrderDonors(donors);
            Dictionary<string, int> indexById = IndexDonors(ordered);
            HouseholdState state = new HouseholdState(ordered, options, indexById);

            state.JoinByHouseholdId();
            if (options.MergeBySharedEmail)
            {
                state.JoinByEmail(options.StripPlusTag);
            }
            if (options.GroupByAddress)
            {
                state.JoinByAddress();
            }

            return state.BuildResult();
        }

        /// <summary>Orders donors by id so every later pass sees the same sequence.</summary>
        private static int CompareDonors(Donor left, Donor right)
        {
            return string.CompareOrdinal(left.Id, right.Id);
        }

        /// <summary>Indexes donor ids, rejecting duplicates before any join can use them.</summary>
        private static Dictionary<string, int> IndexDonors(List<Donor> ordered)
        {
            Dictionary<string, int> indexById = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < ordered.Count; i++)
            {
                if (!indexById.TryAdd(ordered[i].Id, i))
                {
                    throw new ArgumentException("Donor id " + ordered[i].Id + " appears more than once.");
                }
            }

            return indexById;
        }

        /// <summary>Copies and sorts the donors, rejecting null elements before any grouping.</summary>
        private static List<Donor> OrderDonors(IEnumerable<Donor> donors)
        {
            List<Donor> ordered = new List<Donor>();
            foreach (Donor donor in donors)
            {
                if (donor == null)
                {
                    throw new ArgumentException("A donor must not be null.", nameof(donors));
                }

                ordered.Add(donor);
            }

            ordered.Sort(CompareDonors);
            return ordered;
        }

        /// <summary>One email join, kept until the household ids are known so the finding can name the household.</summary>
        private readonly struct EmailJoin
        {
            internal EmailJoin(int first, int joining, string email)
            {
                Email = email;
                First = first;
                Joining = joining;
            }

            internal string Email { get; }

            internal int First { get; }

            internal int Joining { get; }
        }

        /// <summary>The mutable union-find state of one grouping run, from the first join to the final findings.</summary>
        private sealed class HouseholdState
        {
            private static readonly Regex Whitespace = new Regex("\\s+", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

            internal readonly List<(int Left, int Right)> BlockedPairs;

            internal readonly HashSet<(int, int)> BlockedPairsReported;

            internal readonly List<EmailJoin> EmailJoins;

            internal readonly List<ReceiptFinding> Findings;

            internal readonly List<Donor> Ordered;

            internal readonly int[] Parent;

            internal readonly HouseholdJoinReason[] Reasons;

            internal HouseholdState(List<Donor> ordered, HouseholdOptions options, Dictionary<string, int> indexById)
            {
                Ordered = ordered;
                Parent = new int[ordered.Count];
                for (int i = 0; i < Parent.Length; i++)
                {
                    Parent[i] = i;
                }

                Reasons = new HouseholdJoinReason[ordered.Count];
                BlockedPairs = BuildBlockedPairs(options.DoNotMerge, indexById);
                BlockedPairsReported = new HashSet<(int, int)>();
                Findings = new List<ReceiptFinding>();
                EmailJoins = new List<EmailJoin>();
            }

            /// <summary>Turns the completed joins into households and sorted findings.</summary>
            internal HouseholdResult BuildResult()
            {
                int[] finalRoot = new int[Ordered.Count];
                for (int i = 0; i < finalRoot.Length; i++)
                {
                    finalRoot[i] = Find(i);
                }

                Dictionary<int, string> idByRoot = BuildIdsByRoot(finalRoot);
                Dictionary<int, List<HouseholdMember>> membersByRoot = BuildMembersByRoot(finalRoot);
                List<Household> households = BuildHouseholds(finalRoot, idByRoot, membersByRoot);
                AddEmailFindings(finalRoot, idByRoot);
                Findings.Sort(CompareFindings);
                return new HouseholdResult(households, Findings);
            }

            /// <summary>The root of a donor, compressing the path on the way so later joins stay cheap.</summary>
            internal int Find(int index)
            {
                int root = index;
                while (Parent[root] != root)
                {
                    root = Parent[root];
                }

                while (Parent[index] != index)
                {
                    int next = Parent[index];
                    Parent[index] = root;
                    index = next;
                }

                return root;
            }

            /// <summary>True when the two roots are the ends of a doNotMerge pair whose donors are still apart.</summary>
            internal bool IsBlocked(int leftRoot, int rightRoot, out (int Left, int Right) pair)
            {
                for (int i = 0; i < BlockedPairs.Count; i++)
                {
                    (int left, int right) = BlockedPairs[i];
                    int leftPairRoot = Find(left);
                    int rightPairRoot = Find(right);
                    if (leftPairRoot == rightPairRoot)
                    {
                        continue;
                    }
                    if ((leftPairRoot == leftRoot && rightPairRoot == rightRoot)
                        || (leftPairRoot == rightRoot && rightPairRoot == leftRoot))
                    {
                        pair = BlockedPairs[i];
                        return true;
                    }
                }

                pair = (-1, -1);
                return false;
            }

            /// <summary>Joins two donors, honoring doNotMerge and recording the reason on both.</summary>
            internal bool Join(int first, int joining, HouseholdJoinReason reason)
            {
                int firstRoot = Find(first);
                int joiningRoot = Find(joining);
                if (firstRoot == joiningRoot)
                {
                    return false;
                }
                if (IsBlocked(firstRoot, joiningRoot, out (int Left, int Right) pair))
                {
                    if (BlockedPairsReported.Add(pair))
                    {
                        Findings.Add(new ReceiptFinding(
                            "household.do-not-merge-honored",
                            ReceiptSeverity.Info,
                            "Donors " + Ordered[pair.Left].Id + " and " + Ordered[pair.Right].Id
                                + " were kept in separate households because doNotMerge lists them.",
                            null));
                    }

                    return false;
                }

                int root = firstRoot < joiningRoot ? firstRoot : joiningRoot;
                int child = firstRoot < joiningRoot ? joiningRoot : firstRoot;
                Parent[child] = root;
                if (Reasons[first] == HouseholdJoinReason.None)
                {
                    Reasons[first] = reason;
                }
                if (Reasons[joining] == HouseholdJoinReason.None)
                {
                    Reasons[joining] = reason;
                }

                return true;
            }

            /// <summary>Joins donors that share a postal address and a family name.</summary>
            internal void JoinByAddress()
            {
                Dictionary<string, int> firstByAddress = new Dictionary<string, int>(StringComparer.Ordinal);
                for (int i = 0; i < Ordered.Count; i++)
                {
                    string? address = NormalizeAddress(Ordered[i].Address);
                    if (address == null)
                    {
                        continue;
                    }

                    string key = address + "|" + NormalizeFamilyName(Ordered[i].FamilyName);
                    int first;
                    if (!firstByAddress.TryGetValue(key, out first))
                    {
                        firstByAddress.Add(key, i);
                        continue;
                    }

                    Join(first, i, HouseholdJoinReason.AddressAndFamilyName);
                }
            }

            /// <summary>Joins donors that share a normalized email and remembers each join for a finding.</summary>
            internal void JoinByEmail(bool stripPlusTag)
            {
                Dictionary<string, int> firstByEmail = new Dictionary<string, int>(StringComparer.Ordinal);
                for (int i = 0; i < Ordered.Count; i++)
                {
                    IReadOnlyList<string> emails = Ordered[i].Emails;
                    for (int e = 0; e < emails.Count; e++)
                    {
                        string email = NormalizeEmail(emails[e], stripPlusTag);
                        if (email.Length == 0)
                        {
                            continue;
                        }

                        int first;
                        if (!firstByEmail.TryGetValue(email, out first))
                        {
                            firstByEmail.Add(email, i);
                            continue;
                        }

                        if (Join(first, i, HouseholdJoinReason.SharedEmail))
                        {
                            EmailJoins.Add(new EmailJoin(first, i, email));
                        }
                    }
                }
            }

            /// <summary>Joins donors that state the same explicit household id.</summary>
            internal void JoinByHouseholdId()
            {
                Dictionary<string, int> firstByHouseholdId = new Dictionary<string, int>(StringComparer.Ordinal);
                for (int i = 0; i < Ordered.Count; i++)
                {
                    string? householdId = Ordered[i].HouseholdId;
                    if (string.IsNullOrWhiteSpace(householdId))
                    {
                        continue;
                    }

                    int first;
                    if (!firstByHouseholdId.TryGetValue(householdId, out first))
                    {
                        firstByHouseholdId.Add(householdId, i);
                        continue;
                    }

                    Join(first, i, HouseholdJoinReason.HouseholdId);
                }
            }

            /// <summary>Reports each remembered email join against the household it ended in.</summary>
            private void AddEmailFindings(int[] finalRoot, Dictionary<int, string> idByRoot)
            {
                for (int i = 0; i < EmailJoins.Count; i++)
                {
                    EmailJoin join = EmailJoins[i];
                    string id = idByRoot[finalRoot[join.Joining]];
                    Findings.Add(new ReceiptFinding(
                        "household.shared-email",
                        ReceiptSeverity.Warning,
                        "Donors " + Ordered[join.First].Id + " and " + Ordered[join.Joining].Id
                            + " share the email " + join.Email + "; review the household.",
                        id));
                }
            }

            /// <summary>Maps each doNotMerge pair to donor indexes, dropping pairs whose ids are absent.</summary>
            private static List<(int Left, int Right)> BuildBlockedPairs(IReadOnlyList<(string, string)> pairs, Dictionary<string, int> indexById)
            {
                List<(int Left, int Right)> blocked = new List<(int Left, int Right)>();
                for (int i = 0; i < pairs.Count; i++)
                {
                    (string leftId, string rightId) = pairs[i];
                    int left;
                    int right;
                    if (!indexById.TryGetValue(leftId, out left) || !indexById.TryGetValue(rightId, out right))
                    {
                        continue;
                    }

                    blocked.Add(left < right ? (left, right) : (right, left));
                }

                return blocked;
            }

            /// <summary>Builds the households from the root indexes, then sorts them by primary donor id.</summary>
            private List<Household> BuildHouseholds(int[] finalRoot, Dictionary<int, string> idByRoot, Dictionary<int, List<HouseholdMember>> membersByRoot)
            {
                List<Household> households = new List<Household>(idByRoot.Count);
                for (int i = 0; i < Ordered.Count; i++)
                {
                    if (finalRoot[i] != i)
                    {
                        continue;
                    }

                    households.Add(new Household(idByRoot[i], Ordered[i], membersByRoot[i]));
                }

                households.Sort(CompareHouseholds);
                return households;
            }

            /// <summary>Gives each root a stable household id, explicit when the primary donor has one.</summary>
            private Dictionary<int, string> BuildIdsByRoot(int[] finalRoot)
            {
                Dictionary<int, string> idByRoot = new Dictionary<int, string>();
                for (int i = 0; i < Ordered.Count; i++)
                {
                    if (finalRoot[i] != i)
                    {
                        continue;
                    }

                    Donor primary = Ordered[i];
                    string? explicitId = primary.HouseholdId;
                    string id = string.IsNullOrWhiteSpace(explicitId) ? "hh-" + primary.Id : explicitId;
                    idByRoot.Add(i, id);
                }

                return idByRoot;
            }

            /// <summary>Collects the members and their join reasons under each root.</summary>
            private Dictionary<int, List<HouseholdMember>> BuildMembersByRoot(int[] finalRoot)
            {
                Dictionary<int, List<HouseholdMember>> membersByRoot = new Dictionary<int, List<HouseholdMember>>();
                for (int i = 0; i < Ordered.Count; i++)
                {
                    int root = finalRoot[i];
                    HouseholdJoinReason reason = root == i ? HouseholdJoinReason.Primary : Reasons[i];
                    HouseholdMember member = new HouseholdMember(Ordered[i], reason);
                    if (!membersByRoot.TryGetValue(root, out List<HouseholdMember>? members))
                    {
                        members = new List<HouseholdMember>();
                        membersByRoot.Add(root, members);
                    }

                    members.Add(member);
                }

                return membersByRoot;
            }

            /// <summary>Orders findings by code, then subject, then message.</summary>
            private static int CompareFindings(ReceiptFinding left, ReceiptFinding right)
            {
                int byCode = string.CompareOrdinal(left.Code, right.Code);
                if (byCode != 0)
                {
                    return byCode;
                }

                string leftSubject = string.IsNullOrWhiteSpace(left.SubjectId) ? string.Empty : left.SubjectId;
                string rightSubject = string.IsNullOrWhiteSpace(right.SubjectId) ? string.Empty : right.SubjectId;
                int bySubject = string.CompareOrdinal(leftSubject, rightSubject);
                if (bySubject != 0)
                {
                    return bySubject;
                }

                return string.CompareOrdinal(left.Message, right.Message);
            }

            /// <summary>Orders households by their primary donor id.</summary>
            private static int CompareHouseholds(Household left, Household right)
            {
                return string.CompareOrdinal(left.Primary.Id, right.Primary.Id);
            }

            /// <summary>Normalizes a postal address into one comparable key, or null when it is empty.</summary>
            private static string? NormalizeAddress(PostalAddress address)
            {
                string line1 = NormalizeAddressPart(address.Line1);
                string line2 = NormalizeAddressPart(address.Line2);
                string city = NormalizeAddressPart(address.City);
                string region = NormalizeAddressPart(address.Region);
                string postalCode = NormalizeAddressPart(address.PostalCode);
                string countryCode = NormalizeAddressPart(address.CountryCode);
                if (line1.Length == 0 && line2.Length == 0 && city.Length == 0
                    && region.Length == 0 && postalCode.Length == 0 && countryCode.Length == 0)
                {
                    return null;
                }

                return string.Join("|", line1, line2, city, region, postalCode, countryCode);
            }

            /// <summary>Trims, collapses whitespace and upper-cases one address part.</summary>
            private static string NormalizeAddressPart(string? value)
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    return string.Empty;
                }

                return Whitespace.Replace(value.Trim(), " ").ToUpperInvariant();
            }

            /// <summary>Lower-cases an email, optionally dropping the plus tag before the domain.</summary>
            private static string NormalizeEmail(string email, bool stripPlusTag)
            {
                string normalized = email.Trim().ToLowerInvariant();
                if (!stripPlusTag)
                {
                    return normalized;
                }

                int at = normalized.IndexOf('@');
                if (at < 0)
                {
                    return normalized;
                }

                int plus = normalized.IndexOf('+', 0, at);
                if (plus < 0)
                {
                    return normalized;
                }

                return normalized.Substring(0, plus) + normalized.Substring(at);
            }

            /// <summary>Trims and upper-cases a family name for the address key.</summary>
            private static string NormalizeFamilyName(string familyName)
            {
                return familyName.Trim().ToUpperInvariant();
            }
        }
    }
}
