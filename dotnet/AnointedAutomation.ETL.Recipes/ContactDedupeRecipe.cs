// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>
    /// Deduplicates contacts by normalized email and phone, keeping the lowest contact id as the survivor,
    /// and lists every duplicate with the reason it matched.
    /// </summary>
    public sealed class ContactDedupeRecipe : IRecipe
    {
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
            RecipeSupport.RequireColumns(contacts, "contacts", "contactId", "email", "phone", "firstName", "lastName");
            RecipeOutput uniqueOutput = RecipeSupport.RequireOutput(context, "unique");
            RecipeOutput duplicateOutput = RecipeSupport.RequireOutput(context, "duplicates");
            RecipeOutput quarantineOutput = RecipeSupport.RequireOutput(context, "quarantine");

            List<ContactCandidate> candidates = new List<ContactCandidate>();
            List<IReadOnlyDictionary<string, object?>> quarantineRows = new List<IReadOnlyDictionary<string, object?>>();
            long total = 0;
            for (int index = 0; index < contacts.Count; index++)
            {
                total++;
                IReadOnlyDictionary<string, string?> row = contacts.Rows[index];
                string contactId = Trim(Table.Get(row, "contactId"));
                string email = Trim(Table.Get(row, "email"));
                string phone = Trim(Table.Get(row, "phone"));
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

            candidates.Sort(CompareCandidates);
            int count = candidates.Count;
            int[] parent = new int[count];
            for (int index = 0; index < count; index++)
            {
                parent[index] = index;
            }

            Dictionary<string, int> emailFirst = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, int> phoneFirst = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int index = 0; index < count; index++)
            {
                ContactCandidate candidate = candidates[index];
                string email = RecipeSupport.NormalizeEmail(candidate.Email);
                if (email.Length > 0)
                {
                    if (emailFirst.TryGetValue(email, out int existingEmail))
                    {
                        Union(parent, existingEmail, index);
                    }
                    else
                    {
                        emailFirst[email] = index;
                    }
                }

                string phone = RecipeSupport.NormalizePhone(candidate.Phone);
                if (phone.Length > 0)
                {
                    if (phoneFirst.TryGetValue(phone, out int existingPhone))
                    {
                        Union(parent, existingPhone, index);
                    }
                    else
                    {
                        phoneFirst[phone] = index;
                    }
                }
            }

            SortedDictionary<int, List<int>> groups = new SortedDictionary<int, List<int>>();
            for (int index = 0; index < count; index++)
            {
                int root = Find(parent, index);
                if (!groups.TryGetValue(root, out List<int>? group))
                {
                    group = new List<int>();
                    groups[root] = group;
                }

                group.Add(index);
            }

            List<IReadOnlyDictionary<string, object?>> uniqueRows = new List<IReadOnlyDictionary<string, object?>>();
            List<IReadOnlyDictionary<string, object?>> duplicateRows = new List<IReadOnlyDictionary<string, object?>>();
            long matchedByEmail = 0;
            long matchedByPhone = 0;
            foreach (KeyValuePair<int, List<int>> entry in groups)
            {
                List<int> members = entry.Value;
                members.Sort();
                int survivorIndex = members[0];
                ContactCandidate survivor = candidates[survivorIndex];
                string survivorEmail = RecipeSupport.NormalizeEmail(survivor.Email);
                string survivorPhone = RecipeSupport.NormalizePhone(survivor.Phone);
                uniqueRows.Add(UniqueRow(uniqueOutput, survivor, members.Count - 1));
                for (int memberIndex = 1; memberIndex < members.Count; memberIndex++)
                {
                    ContactCandidate duplicate = candidates[members[memberIndex]];
                    bool emailMatches = survivorEmail.Length > 0 && string.Equals(RecipeSupport.NormalizeEmail(duplicate.Email), survivorEmail, StringComparison.Ordinal);
                    bool phoneMatches = survivorPhone.Length > 0 && string.Equals(RecipeSupport.NormalizePhone(duplicate.Phone), survivorPhone, StringComparison.Ordinal);
                    string matchedBy;
                    if (emailMatches && phoneMatches)
                    {
                        matchedBy = "email+phone";
                    }
                    else if (emailMatches)
                    {
                        matchedBy = "email";
                    }
                    else
                    {
                        matchedBy = "phone";
                    }

                    if (emailMatches)
                    {
                        matchedByEmail++;
                    }

                    if (phoneMatches)
                    {
                        matchedByPhone++;
                    }

                    duplicateRows.Add(DuplicateRow(duplicateOutput, duplicate, survivor.ContactId, matchedBy));
                }
            }

            Dictionary<string, long> counts = new Dictionary<string, long>(StringComparer.Ordinal)
            {
                ["duplicates"] = duplicateRows.Count,
                ["matchedByEmail"] = matchedByEmail,
                ["matchedByPhone"] = matchedByPhone,
                ["quarantine"] = quarantineRows.Count,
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

        private static int CompareCandidates(ContactCandidate left, ContactCandidate right)
        {
            int idComparison = string.CompareOrdinal(left.ContactId, right.ContactId);
            if (idComparison != 0)
            {
                return idComparison;
            }

            return left.RowNumber.CompareTo(right.RowNumber);
        }

        private static IReadOnlyDictionary<string, object?> DuplicateRow(
            RecipeOutput output,
            ContactCandidate duplicate,
            string duplicateOf,
            string matchedBy)
        {
            Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["contactId"] = duplicate.ContactId,
                ["duplicateOf"] = duplicateOf,
                ["matchedBy"] = matchedBy,
                ["email"] = duplicate.Email,
                ["phone"] = duplicate.Phone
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
                ["email"] = email,
                ["phone"] = phone
            };
            return RecipeSupport.CreateRow(output.Columns, values);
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

        private static IReadOnlyDictionary<string, object?> UniqueRow(RecipeOutput output, ContactCandidate survivor, int duplicateCount)
        {
            Dictionary<string, object?> values = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["contactId"] = survivor.ContactId,
                ["email"] = survivor.Email,
                ["phone"] = survivor.Phone,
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
    }
}
