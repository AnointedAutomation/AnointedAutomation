// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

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
            ArgumentNullException.ThrowIfNull(donors);
            ArgumentNullException.ThrowIfNull(options);

            List<Donor> ordered = OrderDonors(donors);
            Dictionary<string, int> indexById = IndexDonors(ordered);
            List<ReceiptFinding> findings = new List<ReceiptFinding>();
            HouseholdGroups groups = new HouseholdGroups(ordered, BuildBlockedPairs(options.DoNotMerge, indexById), findings);
            List<EmailJoin> emailJoins = new List<EmailJoin>();

            JoinByHouseholdId(ordered, groups);
            if (options.MergeBySharedEmail)
            {
                JoinByEmail(ordered, groups, options, emailJoins);
            }
            if (options.GroupByAddress)
            {
                JoinByAddress(ordered, groups);
            }

            return BuildResult(ordered, groups, emailJoins, findings);
        }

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

        private static HouseholdResult BuildResult(IReadOnlyList<Donor> ordered, HouseholdGroups groups,
            List<EmailJoin> emailJoins, List<ReceiptFinding> findings)
        {
            int count = ordered.Count;
            int[] finalRoot = new int[count];
            for (int i = 0; i < count; i++)
            {
                finalRoot[i] = groups.Find(i);
            }

            Dictionary<int, string> idByRoot = HouseholdIds(ordered, finalRoot);
            Dictionary<int, List<HouseholdMember>> membersByRoot = Members(ordered, finalRoot, groups);
            List<Household> households = new List<Household>(idByRoot.Count);
            for (int i = 0; i < count; i++)
            {
                if (finalRoot[i] != i)
                {
                    continue;
                }

                households.Add(new Household(idByRoot[i], ordered[i], membersByRoot[i]));
            }

            households.Sort(CompareHouseholds);

            for (int i = 0; i < emailJoins.Count; i++)
            {
                EmailJoin join = emailJoins[i];
                string id = idByRoot[finalRoot[join.Joining]];
                findings.Add(new ReceiptFinding(
                    "household.shared-email",
                    ReceiptSeverity.Warning,
                    "Donors " + ordered[join.First].Id + " and " + ordered[join.Joining].Id
                        + " share the email " + join.Email + "; review the household.",
                    id));
            }

            findings.Sort(CompareFindings);

            return new HouseholdResult(households, findings);
        }

        private static int CompareDonors(Donor left, Donor right)
        {
            return string.CompareOrdinal(left.Id, right.Id);
        }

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

        private static int CompareHouseholds(Household left, Household right)
        {
            return string.CompareOrdinal(left.Primary.Id, right.Primary.Id);
        }

        private static Dictionary<int, string> HouseholdIds(IReadOnlyList<Donor> ordered, int[] finalRoot)
        {
            Dictionary<int, string> idByRoot = new Dictionary<int, string>();
            for (int i = 0; i < ordered.Count; i++)
            {
                if (finalRoot[i] != i)
                {
                    continue;
                }

                Donor primary = ordered[i];
                string? explicitId = primary.HouseholdId;
                string id = string.IsNullOrWhiteSpace(explicitId) ? "hh-" + primary.Id : explicitId;
                idByRoot.Add(i, id);
            }
            return idByRoot;
        }

        private static Dictionary<string, int> IndexDonors(IReadOnlyList<Donor> ordered)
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

        private static void JoinByAddress(IReadOnlyList<Donor> ordered, HouseholdGroups groups)
        {
            Dictionary<string, int> firstByAddress = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < ordered.Count; i++)
            {
                string? address = NormalizeAddress(ordered[i].Address);
                if (address == null)
                {
                    continue;
                }

                string key = address + "|" + NormalizeFamilyName(ordered[i].FamilyName);
                int first;
                if (!firstByAddress.TryGetValue(key, out first))
                {
                    firstByAddress.Add(key, i);
                    continue;
                }

                groups.Join(first, i, HouseholdJoinReason.AddressAndFamilyName);
            }
        }

        private static void JoinByEmail(IReadOnlyList<Donor> ordered, HouseholdGroups groups, HouseholdOptions options, List<EmailJoin> emailJoins)
        {
            Dictionary<string, int> firstByEmail = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < ordered.Count; i++)
            {
                IReadOnlyList<string> emails = ordered[i].Emails;
                for (int e = 0; e < emails.Count; e++)
                {
                    string email = NormalizeEmail(emails[e], options.StripPlusTag);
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

                    if (groups.Join(first, i, HouseholdJoinReason.SharedEmail))
                    {
                        emailJoins.Add(new EmailJoin(first, i, email));
                    }
                }
            }
        }

        private static void JoinByHouseholdId(IReadOnlyList<Donor> ordered, HouseholdGroups groups)
        {
            Dictionary<string, int> firstByHouseholdId = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < ordered.Count; i++)
            {
                string? householdId = ordered[i].HouseholdId;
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

                groups.Join(first, i, HouseholdJoinReason.HouseholdId);
            }
        }

        private static Dictionary<int, List<HouseholdMember>> Members(IReadOnlyList<Donor> ordered, int[] finalRoot, HouseholdGroups groups)
        {
            Dictionary<int, List<HouseholdMember>> membersByRoot = new Dictionary<int, List<HouseholdMember>>();
            for (int i = 0; i < ordered.Count; i++)
            {
                int root = finalRoot[i];
                HouseholdJoinReason reason = root == i ? HouseholdJoinReason.Primary : groups.Reasons[i];
                HouseholdMember member = new HouseholdMember(ordered[i], reason);
                if (!membersByRoot.TryGetValue(root, out List<HouseholdMember>? members))
                {
                    members = new List<HouseholdMember>();
                    membersByRoot.Add(root, members);
                }

                members.Add(member);
            }
            return membersByRoot;
        }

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

        private static string NormalizeAddressPart(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            return string.Join(" ", value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
        }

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

        private static string NormalizeFamilyName(string familyName)
        {
            return familyName.Trim().ToUpperInvariant();
        }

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

        private readonly struct EmailJoin
        {
            internal EmailJoin(int first, int joining, string email)
            {
                First = first;
                Joining = joining;
                Email = email;
            }

            internal string Email { get; }

            internal int First { get; }

            internal int Joining { get; }
        }

        private sealed class HouseholdGroups
        {
            private readonly List<(int Left, int Right)> _blockedPairs;
            private readonly HashSet<(int, int)> _blockedPairsReported = new HashSet<(int, int)>();
            private readonly List<ReceiptFinding> _findings;
            private readonly IReadOnlyList<Donor> _ordered;
            private readonly int[] _parent;

            internal HouseholdGroups(IReadOnlyList<Donor> ordered, List<(int Left, int Right)> blockedPairs, List<ReceiptFinding> findings)
            {
                _ordered = ordered;
                _blockedPairs = blockedPairs;
                _findings = findings;
                _parent = new int[ordered.Count];
                Reasons = new HouseholdJoinReason[ordered.Count];
                for (int i = 0; i < ordered.Count; i++)
                {
                    _parent[i] = i;
                }
            }

            internal HouseholdJoinReason[] Reasons { get; }

            internal int Find(int index)
            {
                int root = index;
                while (_parent[root] != root)
                {
                    root = _parent[root];
                }

                while (_parent[index] != index)
                {
                    int next = _parent[index];
                    _parent[index] = root;
                    index = next;
                }

                return root;
            }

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
                    if (_blockedPairsReported.Add(pair))
                    {
                        _findings.Add(new ReceiptFinding(
                            "household.do-not-merge-honored",
                            ReceiptSeverity.Info,
                            "Donors " + _ordered[pair.Left].Id + " and " + _ordered[pair.Right].Id
                                + " were kept in separate households because doNotMerge lists them.",
                            null));
                    }

                    return false;
                }

                int root = firstRoot < joiningRoot ? firstRoot : joiningRoot;
                int child = firstRoot < joiningRoot ? joiningRoot : firstRoot;
                _parent[child] = root;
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

            private bool IsBlocked(int leftRoot, int rightRoot, out (int Left, int Right) pair)
            {
                for (int i = 0; i < _blockedPairs.Count; i++)
                {
                    (int left, int right) = _blockedPairs[i];
                    int leftPairRoot = Find(left);
                    int rightPairRoot = Find(right);
                    if (leftPairRoot == rightPairRoot)
                    {
                        continue;
                    }
                    if ((leftPairRoot == leftRoot && rightPairRoot == rightRoot)
                        || (leftPairRoot == rightRoot && rightPairRoot == leftRoot))
                    {
                        pair = _blockedPairs[i];
                        return true;
                    }
                }

                pair = (-1, -1);
                return false;
            }
        }
    }
}
