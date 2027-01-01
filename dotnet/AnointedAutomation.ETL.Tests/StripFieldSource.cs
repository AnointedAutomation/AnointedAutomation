// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Wraps an <see cref="IRecordSource"/> and drops one named field from every record, used to strip Mongo's auto-generated _id.</summary>
    internal sealed class StripFieldSource : IRecordSource
    {
        private readonly string _field;
        private readonly IRecordSource _inner;

        public StripFieldSource(IRecordSource inner, string field)
        {
            _inner = inner;
            _field = field;
        }

        public AdapterCapabilities Capabilities => _inner.Capabilities;

        public ValueTask DisposeAsync() => _inner.DisposeAsync();

        public async IAsyncEnumerable<MigrationRecord> ReadAsync([EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await foreach (MigrationRecord record in _inner.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                Dictionary<string, FieldValue> fields = new Dictionary<string, FieldValue>(StringComparer.Ordinal);
                foreach (KeyValuePair<string, FieldValue> pair in record.Fields)
                {
                    if (string.Equals(pair.Key, _field, StringComparison.Ordinal)) { continue; }
                    fields[pair.Key] = pair.Value;
                }
                yield return new MigrationRecord(record.SourceKey, fields, record.SourceLineNumber);
            }
        }
    }
}
