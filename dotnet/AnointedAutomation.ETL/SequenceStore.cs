// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{

    /// <summary>A spillable store of sequenced rows, written as "sequence TAB json" lines.</summary>
    internal sealed class SequenceStore : IDisposable
    {
        private int count;
        private readonly int maxInMemoryRows;
        private readonly List<RowSequence> memory = new List<RowSequence>();
        private readonly SpillDirectory spill;
        private string? spillPath;
        private StreamWriter? writer;

        public SequenceStore(SpillDirectory spill, int maxInMemoryRows)
        {
            if (spill == null)
            {
                throw new ArgumentNullException(nameof(spill));
            }

            if (maxInMemoryRows < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxInMemoryRows), "The in-memory row limit must be at least 1.");
            }

            this.spill = spill;
            this.maxInMemoryRows = maxInMemoryRows;
        }

        public int Count
        {
            get { return count; }
        }

        public void Add(RowSequence entry)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }

            if (writer == null && memory.Count >= maxInMemoryRows)
            {
                BeginSpill();
            }

            if (writer != null)
            {
                WriteEntry(writer, entry);
            }
            else
            {
                memory.Add(entry);
            }

            count++;
        }

        public IEnumerable<RowSequence> ReadAll(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (spillPath == null)
            {
                for (int index = 0; index < memory.Count; index++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    yield return memory[index];
                }

                yield break;
            }

            if (writer != null)
            {
                writer.Flush();
            }

            using (StreamReader reader = new StreamReader(spillPath, Encoding.UTF8))
            {
                string? line;
                while ((line = reader.ReadLine()) != null)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    yield return ParseEntry(line);
                }
            }
        }

        public void Dispose()
        {
            if (writer != null)
            {
                writer.Dispose();
                writer = null;
            }
        }

        internal static void WriteEntry(TextWriter target, RowSequence entry)
        {
            target.Write(entry.Sequence.ToString(CultureInfo.InvariantCulture));
            target.Write('\t');
            target.WriteLine(entry.Row.ToJsonString());
        }

        internal static RowSequence ParseEntry(string line)
        {
            int tabIndex = line.IndexOf('\t', StringComparison.Ordinal);
            if (tabIndex <= 0)
            {
                throw new InvalidOperationException("A spill entry does not have a sequence separator.");
            }

            long sequence = long.Parse(line.Substring(0, tabIndex), NumberStyles.Integer, CultureInfo.InvariantCulture);
            JsonNode? node = JsonNode.Parse(line.Substring(tabIndex + 1));
            JsonObject? row = node as JsonObject;
            if (row == null)
            {
                throw new InvalidOperationException("A spill entry is not a JSON object.");
            }

            return new RowSequence(sequence, row);
        }

        private void BeginSpill()
        {
            spillPath = spill.NewFilePath("sequence");
            writer = new StreamWriter(spillPath, false, new UTF8Encoding(false));
            for (int index = 0; index < memory.Count; index++)
            {
                WriteEntry(writer, memory[index]);
            }

            memory.Clear();
        }
    }
}
