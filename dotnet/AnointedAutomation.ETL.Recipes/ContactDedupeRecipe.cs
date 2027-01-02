// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Matching;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>
    /// Deduplicates contacts by normalized email and phone, keeping the lowest contact id as the survivor,
    /// and lists every duplicate with the reason it matched.
    /// </summary>
    public sealed class ContactDedupeRecipe : IRecipe
    {
        private const string ContactIdColumn = "contactId";
        private const string EmailColumn = "email";
        private const string LinkedReason = "linked";
        private const string LinkedToColumn = "linkedTo";
        private const string PhoneColumn = "phone";

        private readonly RecipeSpec spec;

        /// <summary>
        /// Creates a contact deduplication recipe.
        /// </summary>
        /// <param name="spec">The recipe spec.</param>
        public ContactDedupeRecipe(RecipeSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            this.spec = spec;
        }

        /// <summary>
        /// Gets the spec this implementation serves.
        /// </summary>
        public RecipeSpec Spec => spec;

        /// <summary>
        /// Executes the recipe over the supplied inputs and parameters.
        /// </summary>
        /// <param name="context">The inputs, parameters and optional watermark.</param>
        /// <param name="cancellationToken">The caller cancellation token.</param>
        /// <returns>The output rows and counts.</returns>
        public Task<RecipeExecutionResult> ExecuteAsync(RecipeExecutionContext context, CancellationToken cancellationToken)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            cancellationToken.ThrowIfCancellationRequested();
            Table contacts = RecipeSupport.RequireInput(context, "contacts");
            RecipeSupport.RequireColumns(contacts, "contacts", ContactIdColumn, EmailColumn, PhoneColumn, "firstName", "lastName");
            RecipeOutput uniqueOutput = RecipeSupport.RequireOutput(context, "unique");
            RecipeOutput duplicateOutput = RecipeSupport.RequireOutput(context, "duplicates");
            RecipeOutput quarantineOutput = RecipeSupport.RequireOutput(context, "quarantine");
            List<IReadOnlyDictionary<string, object?>> quarantineRows = new List<IReadOnlyDictionary<string, object?>>();
            List<ContactCandidate> candidates = ReadCandidates(contacts, quarantineOutput, quarantineRows, out long total, cancellationToken);
            candidates.Sort(CompareCandidates);
            SortedDictionary<int, List<int>> groups = GroupCandidates(candidates);
            List<IReadOnlyDictionary<string, object?>> uniqueRows = new List<IReadOnlyDictionary<string, object?>>();
            List<IReadOnlyDictionary<string, object?>> duplicateRows = new List<IReadOnlyDictionary<string, object?>>();
            BuildOutputRows(candidates, groups, uniqueOutput, duplicateOutput, uniqueRows, duplicateRows, out long matchedByEmail, out long matchedByPhone, out long linkedCount, cancellationToken);
            Dictionary<string, long> counts = new Dictionary<string, long>(StringComparer.Ordinal)
            {
                ["duplicates"] = duplicateRows.Count,
                ["matchedByEmail"] = matchedByEmail,
                ["matchedByPhone"] = matchedByPhone,
                ["quarantine"] = quarantineRows.Count,
                ["linked"] = linkedCount,
                ["total"] = total,
                ["unique"] = uniqueRows.Count
            };
            Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>> outputs = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>>(StringComparer.Ordinal)
            {
                [uniqueOutput.Id] = uniqueRows,
                [duplicateOutput.Id] = duplicateRows,
                [quarantineOutput.Id] = quarantineRows
            };
            return Task.FromResult(new RecipeExecutionResult(outputs, counts, null));
        }

        private static void AddDuplicateRows(
            List<ContactCandidate> candidates,
            List<int> members,
            ContactCandidate survivor,
            string survivorEmail,
            string survivorPhone,
            RecipeOutput duplicateOutput,
            List<IReadOnlyDictionary<string, object?>> duplicateRows,
            ref long matchedByEmail,
            ref long matchedByPhone,
            ref long linkedCount,
            CancellationToken cancellationToken)
        {
            for (int memberIndex = 1; memberIndex < members.Count; memberIndex++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                ContactCandidate duplicate = candidates[members[memberIndex]];
                DuplicateMatch match = ClassifyDuplicate(duplicate, survivor, survivorEmail, survivorPhone, candidates, members);
                if (match.EmailMatches)
                {
                    matchedByEmail++;
                }

                if (match.PhoneMatches)
                {
                    matchedByPhone++;
                }

                if (!match.EmailMatches && !match.PhoneMatches)
                {
                    linkedCount++;
                }

                duplicateRows.Add(DuplicateRow(duplicateOutput, duplicate, survivor.ContactId, match.MatchedBy, match.LinkedTo));
            }
        }

        private static void BuildGroups(int[] parent, SortedDictionary<int, List<int>> groups, int index)
        {
            int root = Find(parent, index);
            if (!groups.TryGetValue(root, out List<int>? group))
            {
                group = new List<int>();
                groups[root] = group;
            }

            group.Add(index);
        }

        private static void BuildOutputRows(
            List<ContactCandidate> candidates,
            SortedDictionary<int, List<int>> groups,
            RecipeOutput uniqueOutput,
            RecipeOutput duplicateOutput,
            List<IReadOnlyDictionary<string, object?>> uniqueRows,
            List<IReadOnlyDictionary<string, object?>> duplicateRows,
            out long matchedByEmail,
            out long matchedByPhone,
            out long linkedCount,
            CancellationToken cancellationToken)
        {
            matchedByEmail = 0;
            matchedByPhone = 0;
            linkedCount = 0;
            foreach (List<int> members in groups.Values)
            {
                members.Sort();
                ContactCandidate survivor = candidates[members[0]];
                string survivorEmail = RecipeSupport.NormalizeEmail(survivor.Email);
                string survivorPhone = RecipeSupport.NormalizePhone(survivor.Phone);
                uniqueRows.Add(UniqueRow(uniqueOutput, survivor, members.Count - 1));
                AddDuplicateRows(
                    candidates,
                    members,
                    survivor,
                    survivorEmail,
                    survivorPhone,
                    duplicateOutput,
                    duplicateRows,
                    ref matchedByEmail,
                    ref matchedByPhone,
                    ref linkedCount,
                    cancellationToken);
            }
        }

        private static DuplicateMatch ClassifyDuplicate(
            ContactCandidate duplicate,
            ContactCandidate survivor,
            string survivorEmail,
            string survivorPhone,
            List<ContactCandidate> candidates,
            List<int> members)
        {
            bool emailMatches = survivorEmail.Length > 0 &&
                string.Equals(RecipeSupport.NormalizeEmail(duplicate.Email), survivorEmail, StringComparison.Ordinal);
            bool phoneMatches = survivorPhone.Length > 0 &&
                string.Equals(RecipeSupport.NormalizePhone(duplicate.Phone), survivorPhone, StringComparison.Ordinal);
            if (emailMatches || phoneMatches)
            {
                return new DuplicateMatch
                {
                    EmailMatches = emailMatches,
                    PhoneMatches = phoneMatches,
                    MatchedBy = MatchReason(emailMatches, phoneMatches),
                    LinkedTo = survivor.ContactId
                };
            }

            ContactCandidate? linking = FindLinkingContact(candidates, members, duplicate);
            if (linking == null)
            {
                throw new RecipeDataException("Contact '" + duplicate.ContactId + "' is linked to '" + survivor.ContactId + "' but no linking contact was found.");
            }

            return new DuplicateMatch
            {
                MatchedBy = LinkedReason,
                LinkedTo = linking.ContactId
            };
        }

        private static int CompareCandidates(ContactCandidate left, ContactCandidate right)
        {
            int idComparison = string.CompareOrdinal(left.ContactId, right.ContactId);
            if (idComparison != 0)
            {
                return idComparison;
            }

            return left.RowNumber.CompareTo(right.RowNumber);
        }

        private static int[] CreateParent(int count)
        {
            int[] parent = new int[count];
            for (int index = 0; index < count; index++)
            {
                parent[index] = index;
            }

            return parent;
        }

        private static MatchScorer<ContactCandidate> CreateScorer()
        {
            return new MatchScorer<ContactCandidate>(
                new MatchField<ContactCandidate>[]
                {
                    new MatchField<ContactCandidate>("email", 1.0, candidate => NormalizeEmailOrNull(candidate.Email)),
                    new MatchField<ContactCandidate>("phone", 1.0, candidate => NormalizePhoneOrNull(candidate.Phone))
                },
                candidate => candidate.ContactId,
                0.0,
                0.0,
                true);
        }

        private static IReadOnlyDictionary<string, object?> DuplicateRow(
            RecipeOutput output,
            ContactCandidate duplicate,
            string duplicateOf,
            string matchedBy,
            string linkedTo)
        {
            Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                [ContactIdColumn] = duplicate.ContactId,
                ["duplicateOf"] = duplicateOf,
                ["matchedBy"] = matchedBy,
                [LinkedToColumn] = linkedTo,
                [EmailColumn] = duplicate.Email,
                [PhoneColumn] = duplicate.Phone
            };
            return RecipeSupport.CreateRow(output.Columns, values);
        }

        private static int Find(int[] parent, int index)
        {
            int current = index;
            while (parent[current] != current)
            {
                parent[current] = parent[parent[current]];
                current = parent[current];
            }

            return current;
        }

        private static ContactCandidate? FindLinkingContact(
            List<ContactCandidate> candidates,
            List<int> members,
            ContactCandidate duplicate)
        {
            MatchScorer<ContactCandidate> scorer = CreateScorer();
            ContactCandidate? best = null;
            double bestScore = -1.0;
            foreach (int memberIndex in members)
            {
                ContactCandidate candidate = candidates[memberIndex];
                if (ReferenceEquals(candidate, duplicate))
                {
                    continue;
                }

                bool sharesEmail = RecipeSupport.NormalizeEmail(duplicate.Email).Length > 0 &&
                    string.Equals(RecipeSupport.NormalizeEmail(duplicate.Email), RecipeSupport.NormalizeEmail(candidate.Email), StringComparison.Ordinal);
                bool sharesPhone = RecipeSupport.NormalizePhone(duplicate.Phone).Length > 0 &&
                    string.Equals(RecipeSupport.NormalizePhone(duplicate.Phone), RecipeSupport.NormalizePhone(candidate.Phone), StringComparison.Ordinal);
                if (!sharesEmail && !sharesPhone)
                {
                    continue;
                }

                MatchCandidate<ContactCandidate> scored = scorer.Score(duplicate, candidate);
                if (!scored.Score.HasValue)
                {
                    continue;
                }

                if (best == null || IsBetterCandidate(scored.Score.Value, candidate, best, bestScore))
                {
                    best = candidate;
                    bestScore = scored.Score.Value;
                }
            }

            return best;
        }

        private static SortedDictionary<int, List<int>> GroupCandidates(List<ContactCandidate> candidates)
        {
            int count = candidates.Count;
            int[] parent = CreateParent(count);
            Dictionary<string, int> emailFirst = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, int> phoneFirst = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int index = 0; index < count; index++)
            {
                ContactCandidate candidate = candidates[index];
                UnionByKey(parent, emailFirst, RecipeSupport.NormalizeEmail(candidate.Email), index);
                UnionByKey(parent, phoneFirst, RecipeSupport.NormalizePhone(candidate.Phone), index);
            }

            SortedDictionary<int, List<int>> groups = new SortedDictionary<int, List<int>>();
            for (int index = 0; index < count; index++)
            {
                BuildGroups(parent, groups, index);
            }

            return groups;
        }

        private static bool IsBetterCandidate(
            double score,
            ContactCandidate candidate,
            ContactCandidate best,
            double bestScore)
        {
            if (score > bestScore)
            {
                return true;
            }

            return Math.Abs(score - bestScore) < 0.0000001
                && string.CompareOrdinal(candidate.ContactId, best.ContactId) < 0;
        }

        private static string MatchReason(bool emailMatches, bool phoneMatches)
        {
            if (emailMatches && phoneMatches)
            {
                return "email+phone";
            }

            if (emailMatches)
            {
                return "email";
            }

            return "phone";
        }

        private static string? NormalizeEmailOrNull(string email)
        {
            string value = RecipeSupport.NormalizeEmail(email);
            return value.Length == 0 ? null : value;
        }

        private static string? NormalizePhoneOrNull(string phone)
        {
            string value = RecipeSupport.NormalizePhone(phone);
            return value.Length == 0 ? null : value;
        }

        private static IReadOnlyDictionary<string, object?> QuarantineRow(
            RecipeOutput output,
            int rowNumber,
            string reason,
            string email,
            string phone)
        {
            Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["rowNumber"] = rowNumber,
                ["reason"] = reason,
                [EmailColumn] = email,
                [PhoneColumn] = phone
            };
            return RecipeSupport.CreateRow(output.Columns, values);
        }

        private static List<ContactCandidate> ReadCandidates(
            Table contacts,
            RecipeOutput quarantineOutput,
            List<IReadOnlyDictionary<string, object?>> quarantineRows,
            out long total,
            CancellationToken cancellationToken)
        {
            List<ContactCandidate> candidates = new List<ContactCandidate>();
            total = 0;
            for (int index = 0; index < contacts.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                total++;
                IReadOnlyDictionary<string, string?> row = contacts.Rows[index];
                string contactId = Trim(Table.Get(row, ContactIdColumn));
                string email = Trim(Table.Get(row, EmailColumn));
                string phone = Trim(Table.Get(row, PhoneColumn));
                if (contactId.Length == 0)
                {
                    quarantineRows.Add(QuarantineRow(quarantineOutput, index + 1, "missing-contact-id", email, phone));
                    continue;
                }

                if (email.Length == 0 && RecipeSupport.NormalizePhone(phone).Length == 0)
                {
                    quarantineRows.Add(QuarantineRow(quarantineOutput, index + 1, "missing-contact-key", email, phone));
                    continue;
                }

                candidates.Add(new ContactCandidate(
                    contactId,
                    email,
                    phone,
                    Trim(Table.Get(row, "firstName")),
                    Trim(Table.Get(row, "lastName")),
                    index + 1));
            }

            return candidates;
        }

        private static string Trim(string? value)
        {
            if (value == null)
            {
                return string.Empty;
            }

            return value.Trim();
        }

        private static void Union(int[] parent, int first, int second)
        {
            int rootFirst = Find(parent, first);
            int rootSecond = Find(parent, second);
            if (rootFirst == rootSecond)
            {
                return;
            }

            int lower = Math.Min(rootFirst, rootSecond);
            int higher = Math.Max(rootFirst, rootSecond);
            parent[higher] = lower;
        }

        private static void UnionByKey(int[] parent, Dictionary<string, int> firstByKey, string key, int index)
        {
            if (key.Length == 0)
            {
                return;
            }

            if (firstByKey.TryGetValue(key, out int existing))
            {
                Union(parent, existing, index);
            }
            else
            {
                firstByKey[key] = index;
            }
        }

        private static IReadOnlyDictionary<string, object?> UniqueRow(RecipeOutput output, ContactCandidate survivor, int duplicateCount)
        {
            Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                [ContactIdColumn] = survivor.ContactId,
                [EmailColumn] = survivor.Email,
                [PhoneColumn] = survivor.Phone,
                ["firstName"] = survivor.FirstName,
                ["lastName"] = survivor.LastName,
                ["duplicates"] = duplicateCount
            };
            return RecipeSupport.CreateRow(output.Columns, values);
        }

        private sealed class ContactCandidate
        {
            public ContactCandidate(
                string contactId,
                string email,
                string phone,
                string firstName,
                string lastName,
                int rowNumber)
            {
                ContactId = contactId;
                Email = email;
                Phone = phone;
                FirstName = firstName;
                LastName = lastName;
                RowNumber = rowNumber;
            }

            public string ContactId { get; }

            public string Email { get; }

            public string FirstName { get; }

            public string LastName { get; }

            public string Phone { get; }

            public int RowNumber { get; }
        }

        private sealed class DuplicateMatch
        {
            public bool EmailMatches { get; set; }

            public string LinkedTo { get; set; } = string.Empty;

            public string MatchedBy { get; set; } = string.Empty;

            public bool PhoneMatches { get; set; }
        }
    }
}
