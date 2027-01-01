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

        /// <summary>Turns the do-not-merge id pairs into index pairs.</summary>
        /// <param name="pairs">The donor id pairs.</param>
        /// <param name="indexById">The index of each donor id.</param>
        /// <returns>The blocked index pairs.</returns>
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

        /// <summary>Builds the households and findings from the joined groups.</summary>
        /// <param name="ordered">The donors in id order.</param>
        /// <param name="groups">The joined groups.</param>
        /// <param name="emailJoins">The joins made through shared emails.</param>
        /// <param name="findings">The findings collected so far.</param>
        /// <returns>The result.</returns>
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

        /// <summary>Orders donors by id.</summary>
        /// <param name="left">The first item.</param>
        /// <param name="right">The second item.</param>
        /// <returns>Negative, zero or positive as the first sorts before, with or after the second.</returns>
        private static int CompareDonors(Donor left, Donor right)
        {
            return string.CompareOrdinal(left.Id, right.Id);
        }

        /// <summary>Orders findings by code and then by their details.</summary>
        /// <param name="left">The first item.</param>
        /// <param name="right">The second item.</param>
        /// <returns>Negative, zero or positive as the first sorts before, with or after the second.</returns>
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
        /// <param name="left">The first item.</param>
        /// <param name="right">The second item.</param>
        /// <returns>Negative, zero or positive as the first sorts before, with or after the second.</returns>
        private static int CompareHouseholds(Household left, Household right)
        {
            return string.CompareOrdinal(left.Primary.Id, right.Primary.Id);
        }

        /// <summary>Assigns a household id to each group.</summary>
        /// <param name="ordered">The donors in id order.</param>
        /// <param name="finalRoot">The group root of each donor.</param>
        /// <returns>The household id of each root.</returns>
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

        /// <summary>Indexes donors by id.</summary>
        /// <param name="ordered">The donors in id order.</param>
        /// <returns>The index of each donor id.</returns>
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

        /// <summary>Joins donors who share a family name and a normalized address.</summary>
        /// <param name="ordered">The donors in id order.</param>
        /// <param name="groups">The household groups to join.</param>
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

        /// <summary>Joins donors who share a normalized email address.</summary>
        /// <param name="ordered">The donors in id order.</param>
        /// <param name="groups">The household groups to join.</param>
        /// <param name="options">The grouping options.</param>
        /// <param name="emailJoins">Receives the joins made.</param>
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

        /// <summary>Joins donors who carry the same household id.</summary>
        /// <param name="ordered">The donors in id order.</param>
        /// <param name="groups">The household groups to join.</param>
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

        /// <summary>Lists the members of each group with the reason they joined.</summary>
        /// <param name="ordered">The donors in id order.</param>
        /// <param name="finalRoot">The group root of each donor.</param>
        /// <param name="groups">The joined groups.</param>
        /// <returns>The members of each root.</returns>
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

        /// <summary>Builds a comparable key from a postal address.</summary>
        /// <param name="address">The address.</param>
        /// <returns>The key, or null when the address is too incomplete to compare.</returns>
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

        /// <summary>Normalizes one address field for comparison.</summary>
        /// <param name="value">The field value.</param>
        /// <returns>The normalized text, empty when blank.</returns>
        private static string NormalizeAddressPart(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            return string.Join(" ", value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
        }

        /// <summary>Normalizes an email address for comparison.</summary>
        /// <param name="email">The email address.</param>
        /// <param name="stripPlusTag">Whether to remove a plus tag.</param>
        /// <returns>The normalized address.</returns>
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

        /// <summary>Normalizes a family name for comparison.</summary>
        /// <param name="familyName">The family name.</param>
        /// <returns>The normalized name.</returns>
        private static string NormalizeFamilyName(string familyName)
        {
            return familyName.Trim().ToUpperInvariant();
        }

        /// <summary>Copies the donors into a list sorted by id.</summary>
        /// <param name="donors">The donors.</param>
        /// <returns>The sorted donors.</returns>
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

        /// <summary>A merge of two donors made because they share an email.</summary>
        private readonly struct EmailJoin
        {
            /// <summary>Records an email join.</summary>
            /// <param name="first">The index of the first donor.</param>
            /// <param name="joining">The index of the donor that joined.</param>
            /// <param name="email">The shared address.</param>
            internal EmailJoin(int first, int joining, string email)
            {
                First = first;
                Joining = joining;
                Email = email;
            }

            /// <summary>Gets the shared email address.</summary>
            internal string Email { get; }

            /// <summary>Gets the index of the first donor.</summary>
            internal int First { get; }

            /// <summary>Gets the index of the donor that joined.</summary>
            internal int Joining { get; }        }

        /// <summary>Union-find grouping of donors that respects the do-not-merge pairs.</summary>
        private sealed class HouseholdGroups
        {
            private readonly List<(int Left, int Right)> _blockedPairs;
            private readonly HashSet<(int, int)> _blockedPairsReported = new HashSet<(int, int)>();
            private readonly List<ReceiptFinding> _findings;
            private readonly IReadOnlyList<Donor> _ordered;
            private readonly int[] _parent;

            /// <summary>Creates one group for each donor.</summary>
            /// <param name="ordered">The donors in id order.</param>
            /// <param name="blockedPairs">Index pairs that must stay apart.</param>
            /// <param name="findings">Receives findings about refused joins.</param>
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

            /// <summary>Gets the reason each donor joined its household.</summary>
            internal HouseholdJoinReason[] Reasons { get; }

            /// <summary>Finds the root of the group holding a donor.</summary>
            /// <param name="index">The donor index.</param>
            /// <returns>The root index.</returns>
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

            /// <summary>Joins the groups of two donors unless a do-not-merge pair forbids it.</summary>
            /// <param name="first">The first donor index.</param>
            /// <param name="joining">The donor index joining it.</param>
            /// <param name="reason">Why they are joined.</param>
            /// <returns>True when the groups are joined by this call.</returns>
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

            /// <summary>Checks whether joining two groups would unite a do-not-merge pair.</summary>
            /// <param name="leftRoot">The root of the first group.</param>
            /// <param name="rightRoot">The root of the second group.</param>
            /// <param name="pair">Receives the blocking pair.</param>
            /// <returns>True when the join is blocked.</returns>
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
