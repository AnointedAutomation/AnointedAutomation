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

    /// <summary>A row store that keeps rows in memory up to a limit and then spills JSON lines to the spill directory.</summary>
    internal sealed class RowStore : IDisposable
    {
        private int count;
        private readonly int maxInMemoryRows;
        private readonly List<JsonObject> memory = new List<JsonObject>();
        private readonly SpillDirectory spill;
        private string? spillPath;
        private StreamWriter? writer;

        public RowStore(SpillDirectory spill, int maxInMemoryRows)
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

        public bool Spilled
        {
            get { return spillPath != null; }
        }

        public void Add(JsonObject row)
        {
            if (row == null)
            {
                throw new ArgumentNullException(nameof(row));
            }

            if (writer == null && memory.Count >= maxInMemoryRows)
            {
                BeginSpill();
            }

            if (writer != null)
            {
                writer.WriteLine(row.ToJsonString());
            }
            else
            {
                memory.Add(row);
            }

            count++;
        }

        public IEnumerable<JsonObject> ReadRows(CancellationToken cancellationToken)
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
                    yield return ParseRow(line);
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

        private void BeginSpill()
        {
            spillPath = spill.NewFilePath("rows");
            writer = new StreamWriter(spillPath, false, new UTF8Encoding(false));
            for (int index = 0; index < memory.Count; index++)
            {
                writer.WriteLine(memory[index].ToJsonString());
            }

            memory.Clear();
        }

        private static JsonObject ParseRow(string line)
        {
            JsonNode? node = JsonNode.Parse(line);
            JsonObject? row = node as JsonObject;
            if (row == null)
            {
                throw new InvalidOperationException("A spill row is not a JSON object.");
            }

            return row;
        }
    }
}
