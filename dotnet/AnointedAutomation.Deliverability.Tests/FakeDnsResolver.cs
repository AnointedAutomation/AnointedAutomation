// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dns;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>
    /// An <see cref="IDnsResolver"/> that answers from a table, so a test never touches DNS. Names are matched after
    /// trimming one trailing dot, ignoring case; a name with no answer set returns <see cref="DnsStatus.NxDomain"/>
    /// rather than inventing records, and a name that is known but has no record of the asked type returns
    /// <see cref="DnsStatus.NoData"/>. Every query is counted, so a test can prove a check did not repeat a lookup.
    /// </summary>
    internal sealed class FakeDnsResolver : IDnsResolver
    {
        private static int _created;
        private readonly Dictionary<string, DnsResult> _answers = new Dictionary<string, DnsResult>(StringComparer.Ordinal);
        private readonly HashSet<string> _knownNames = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _queries = new Dictionary<string, int>(StringComparer.Ordinal);

        /// <summary>Creates an empty resolver and counts it, so a test can prove a fixture built one.</summary>
        internal FakeDnsResolver()
        {
            Interlocked.Increment(ref _created);
        }

        /// <summary>
        /// How many fake resolvers this process has constructed. The counter is atomic because checker tests in other
        /// collections build fakes at the same time; only a test in the non-parallel parity collection may assert on
        /// its value.
        /// </summary>
        internal static int Created
        {
            get { return Volatile.Read(ref _created); }
        }

        /// <summary>
        /// Builds a resolver from a parity fixture's <c>records</c> object, the shape the shared fixtures use: a map of
        /// name to a map of record type to either the list of records or one status word. A name that is absent answers
        /// <see cref="DnsStatus.NxDomain"/>, and a listed name with no record of the asked type answers
        /// <see cref="DnsStatus.NoData"/>.
        /// </summary>
        /// <param name="records">
        /// A JSON object such as <c>{"example.com":{"TXT":["v=spf1 -all"]}}</c>. A value may be an array of record
        /// strings, or one of the words <c>nxdomain</c>, <c>nodata</c>, <c>timeout</c> and <c>servfail</c>.
        /// </param>
        /// <returns>A resolver that answers every query from the fixture.</returns>
        /// <exception cref="ArgumentException">
        /// The value is not an object, a name or type is not an object, a type is not TXT, A, AAAA, MX, PTR or CNAME, a
        /// record is not a string, or a status word names no status.
        /// </exception>
        public static FakeDnsResolver FromFixture(JsonElement records)
        {
            if (records.ValueKind != JsonValueKind.Object)
            {
                throw new ArgumentException("The fixture records must be a JSON object.", nameof(records));
            }

            FakeDnsResolver resolver = new FakeDnsResolver();
            foreach (JsonProperty name in records.EnumerateObject())
            {
                resolver.AddFixtureName(name, nameof(records));
            }
            return resolver;
        }

        /// <summary>Reads the AAAA answer at a name.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer set with <see cref="Set"/>, or NxDomain.</returns>
        public Task<DnsResult> QueryAaaaAsync(string name, CancellationToken ct = default)
        {
            return Task.FromResult(Answer("AAAA", name));
        }

        /// <summary>Reads the A answer at a name.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer set with <see cref="Set"/>, or NxDomain.</returns>
        public Task<DnsResult> QueryAAsync(string name, CancellationToken ct = default)
        {
            return Task.FromResult(Answer("A", name));
        }

        /// <summary>Reads the CNAME answer at a name.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer set with <see cref="Set"/>, or NxDomain.</returns>
        public Task<DnsResult> QueryCnameAsync(string name, CancellationToken ct = default)
        {
            return Task.FromResult(Answer("CNAME", name));
        }

        /// <summary>Counts the queries made for one type and name.</summary>
        /// <param name="type">The record type.</param>
        /// <param name="name">The name or address queried.</param>
        /// <returns>The number of queries, 0 when the pair was never queried.</returns>
        public int QueryCount(string type, string name)
        {
            int count;
            if (!_queries.TryGetValue(Key(type, name), out count))
            {
                return 0;
            }
            return count;
        }

        /// <summary>Reads the MX answer at a name.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer set with <see cref="Set"/>, or NxDomain.</returns>
        public Task<DnsResult> QueryMxAsync(string name, CancellationToken ct = default)
        {
            return Task.FromResult(Answer("MX", name));
        }

        /// <summary>Reads the PTR answer for an address.</summary>
        /// <param name="ipAddress">The address to reverse.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer set with <see cref="Set"/>, or NxDomain.</returns>
        public Task<DnsResult> QueryPtrAsync(string ipAddress, CancellationToken ct = default)
        {
            return Task.FromResult(Answer("PTR", ipAddress));
        }

        /// <summary>Reads the TXT answer at a name.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer set with <see cref="Set"/>, or NxDomain.</returns>
        public Task<DnsResult> QueryTxtAsync(string name, CancellationToken ct = default)
        {
            return Task.FromResult(Answer("TXT", name));
        }

        /// <summary>
        /// Reverses every record list of a fixture <c>records</c> object, so a test can prove the record order never
        /// changes the output.
        /// </summary>
        /// <param name="records">The <c>records</c> object of a parity fixture.</param>
        /// <returns>The same object with every array in reverse order.</returns>
        /// <exception cref="ArgumentException">The value is not the object shape <see cref="FromFixture"/> accepts.</exception>
        public static JsonElement Reversed(JsonElement records)
        {
            if (records.ValueKind != JsonValueKind.Object)
            {
                throw new ArgumentException("The fixture records must be a JSON object.", nameof(records));
            }

            StringBuilder text = new StringBuilder();
            text.Append('{');
            bool first = true;
            foreach (JsonProperty name in records.EnumerateObject())
            {
                if (!first)
                {
                    text.Append(',');
                }
                first = false;
                text.Append(JsonSerializer.Serialize(name.Name));
                text.Append(':');
                AppendReversed(text, name.Name, name.Value, nameof(records));
            }
            text.Append('}');

            using (JsonDocument document = JsonDocument.Parse(text.ToString()))
            {
                return document.RootElement.Clone();
            }
        }

        /// <summary>Sets the answer for one query type and name.</summary>
        /// <param name="type">The record type: <c>TXT</c>, <c>A</c>, <c>AAAA</c>, <c>MX</c>, <c>PTR</c> or <c>CNAME</c>.</param>
        /// <param name="name">The name or address queried, with or without one trailing dot.</param>
        /// <param name="result">The answer to return.</param>
        /// <exception cref="ArgumentException">The type or name is missing.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="result"/> is null.</exception>
        public void Set(string type, string name, DnsResult result)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }
            _answers[Key(type, name)] = result;
        }

        private void AddFixtureName(JsonProperty name, string paramName)
        {
            if (name.Value.ValueKind != JsonValueKind.Object)
            {
                throw new ArgumentException(
                    "The fixture records for " + name.Name + " must be a JSON object of record types.",
                    paramName);
            }

            _knownNames.Add(NameKey(name.Name));
            foreach (JsonProperty type in name.Value.EnumerateObject())
            {
                AddFixtureType(name.Name, type, paramName);
            }
        }

        private void AddFixtureType(string name, JsonProperty type, string paramName)
        {
            string recordType = TypeOf(type.Name, paramName);
            if (type.Value.ValueKind == JsonValueKind.Array)
            {
                List<string> values = ReadFixtureRecords(name, recordType, type.Value, paramName);
                Set(recordType, name, new DnsResult(DnsStatus.Ok, values));
                return;
            }

            if (type.Value.ValueKind != JsonValueKind.String)
            {
                throw new ArgumentException(
                    "The fixture record for " + name + " " + recordType
                    + " must be a list of records or a status word.",
                    paramName);
            }

            string? statusWord = type.Value.GetString();
            if (statusWord == null)
            {
                throw new ArgumentException(
                    "The fixture status for " + name + " " + recordType + " must not be null.",
                    paramName);
            }
            Set(recordType, name, new DnsResult(StatusOf(statusWord, name, paramName), Array.Empty<string>()));
        }

        private DnsResult Answer(string type, string name)
        {
            string key = Key(type, name);

            int count;
            if (!_queries.TryGetValue(key, out count))
            {
                count = 0;
            }
            _queries[key] = count + 1;

            DnsResult? answer;
            if (_answers.TryGetValue(key, out answer) && answer != null)
            {
                return answer;
            }
            if (_knownNames.Contains(NameKey(name)))
            {
                return new DnsResult(DnsStatus.NoData, Array.Empty<string>());
            }
            return new DnsResult(DnsStatus.NxDomain, Array.Empty<string>());
        }

        /// <summary>Writes one name and its reversed types.</summary>
        /// <param name="text">The JSON text so far.</param>
        /// <param name="name">The name.</param>
        /// <param name="value">The type map of that name.</param>
        /// <param name="paramName">The parameter name for argument errors.</param>
        private static void AppendReversed(StringBuilder text, string name, JsonElement value, string paramName)
        {
            if (value.ValueKind != JsonValueKind.Object)
            {
                throw new ArgumentException(
                    "The fixture records for " + name + " must be a JSON object of record types.",
                    paramName);
            }

            text.Append('{');
            bool firstType = true;
            foreach (JsonProperty type in value.EnumerateObject())
            {
                if (!firstType)
                {
                    text.Append(',');
                }
                firstType = false;
                text.Append(JsonSerializer.Serialize(type.Name));
                text.Append(':');
                if (type.Value.ValueKind != JsonValueKind.Array)
                {
                    text.Append(type.Value.GetRawText());
                    continue;
                }

                List<string> raw = new List<string>();
                foreach (JsonElement item in type.Value.EnumerateArray())
                {
                    raw.Add(item.GetRawText());
                }
                raw.Reverse();
                text.Append('[');
                for (int i = 0; i < raw.Count; i++)
                {
                    if (i > 0)
                    {
                        text.Append(',');
                    }
                    text.Append(raw[i]);
                }
                text.Append(']');
            }
            text.Append('}');
        }

        private static string Key(string type, string name)
        {
            if (string.IsNullOrWhiteSpace(type))
            {
                throw new ArgumentException("A DNS query needs a record type.", nameof(type));
            }
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A DNS query needs a name.", nameof(name));
            }
            return type.ToUpperInvariant() + "|" + NameKey(name);
        }

        private static string NameKey(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A DNS query needs a name.", nameof(name));
            }

            string trimmed = name;
            if (trimmed.EndsWith(".", StringComparison.Ordinal))
            {
                trimmed = trimmed.Substring(0, trimmed.Length - 1);
            }
            return trimmed.ToLowerInvariant();
        }

        private static List<string> ReadFixtureRecords(string name, string recordType, JsonElement value, string paramName)
        {
            List<string> values = new List<string>();
            foreach (JsonElement item in value.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.String)
                {
                    throw new ArgumentException(
                        "The fixture record for " + name + " " + recordType + " must be a string.",
                        paramName);
                }
                string? text = item.GetString();
                if (text == null)
                {
                    throw new ArgumentException(
                        "The fixture record for " + name + " " + recordType + " must not be null.",
                        paramName);
                }
                values.Add(text);
            }
            return values;
        }

        /// <summary>Reads a fixture status word.</summary>
        /// <param name="word">The word in the fixture.</param>
        /// <param name="name">The name it belongs to, for the message.</param>
        /// <param name="paramName">The parameter name for argument errors.</param>
        /// <returns>The status.</returns>
        /// <exception cref="ArgumentException">The word names no status.</exception>
        private static DnsStatus StatusOf(string word, string name, string paramName)
        {
            if (string.Equals(word, "nxdomain", StringComparison.OrdinalIgnoreCase))
            {
                return DnsStatus.NxDomain;
            }
            if (string.Equals(word, "nodata", StringComparison.OrdinalIgnoreCase))
            {
                return DnsStatus.NoData;
            }
            if (string.Equals(word, "timeout", StringComparison.OrdinalIgnoreCase))
            {
                return DnsStatus.Timeout;
            }
            if (string.Equals(word, "servfail", StringComparison.OrdinalIgnoreCase))
            {
                return DnsStatus.ServerFail;
            }
            throw new ArgumentException(
                "The fixture status " + word + " for " + name + " is not nxdomain, nodata, timeout or servfail.",
                paramName);
        }

        /// <summary>Reads the record type of a fixture key.</summary>
        /// <param name="type">The key in the fixture.</param>
        /// <param name="paramName">The parameter name for argument errors.</param>
        /// <returns>The upper-case record type.</returns>
        /// <exception cref="ArgumentException">The key names no record type the resolver answers.</exception>
        private static string TypeOf(string type, string paramName)
        {
            string upper = type.ToUpperInvariant();
            if (string.Equals(upper, "TXT", StringComparison.Ordinal)
                || string.Equals(upper, "A", StringComparison.Ordinal)
                || string.Equals(upper, "AAAA", StringComparison.Ordinal)
                || string.Equals(upper, "MX", StringComparison.Ordinal)
                || string.Equals(upper, "PTR", StringComparison.Ordinal)
                || string.Equals(upper, "CNAME", StringComparison.Ordinal))
            {
                return upper;
            }
            throw new ArgumentException(
                "The fixture record type " + type + " is not TXT, A, AAAA, MX, PTR or CNAME.",
                paramName);
        }
    }
}
