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

    /// <summary>External merge sort over sequenced rows with a bounded in-memory run size and bounded open files.</summary>
    internal static class ExternalRowSorter
    {
        private const int MaxOpenRuns = 16;

        public static void SortInto(
            IEnumerable<RowSequence> entries,
            IComparer<RowSequence> comparer,
            SpillDirectory spill,
            int maxInMemoryRows,
            RowStore destination,
            CancellationToken cancellationToken)
        {
            List<RowSequence> chunk = new List<RowSequence>(maxInMemoryRows);
            List<string> runs = new List<string>();
            foreach (RowSequence entry in entries)
            {
                cancellationToken.ThrowIfCancellationRequested();
                chunk.Add(entry);
                if (chunk.Count >= maxInMemoryRows)
                {
                    runs.Add(WriteRun(chunk, comparer, spill));
                    chunk = new List<RowSequence>(maxInMemoryRows);
                }
            }

            if (runs.Count == 0)
            {
                chunk.Sort(comparer);
                CopyChunk(chunk, destination);
                return;
            }

            if (chunk.Count > 0)
            {
                runs.Add(WriteRun(chunk, comparer, spill));
            }

            string finalRun = MergeAllRuns(runs, comparer, spill, cancellationToken);
            CopyRun(finalRun, destination, cancellationToken);
        }

        private static void CopyChunk(List<RowSequence> chunk, RowStore destination)
        {
            for (int index = 0; index < chunk.Count; index++)
            {
                destination.Add(chunk[index].Row);
            }
        }

        private static string MergeAllRuns(List<string> runs, IComparer<RowSequence> comparer, SpillDirectory spill, CancellationToken cancellationToken)
        {
            List<string> current = runs;
            while (current.Count > 1)
            {
                List<string> merged = new List<string>();
                for (int index = 0; index < current.Count; index += MaxOpenRuns)
                {
                    int take = Math.Min(MaxOpenRuns, current.Count - index);
                    if (take == 1)
                    {
                        merged.Add(current[index]);
                        continue;
                    }

                    List<string> group = current.GetRange(index, take);
                    merged.Add(MergeRuns(group, comparer, spill, cancellationToken));
                }

                current = merged;
            }

            return current[0];
        }

        private static void CopyRun(string path, RowStore destination, CancellationToken cancellationToken)
        {
            using (StreamReader reader = new StreamReader(path, Encoding.UTF8))
            {
                string? line;
                while ((line = reader.ReadLine()) != null)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    RowSequence entry = SequenceStore.ParseEntry(line);
                    destination.Add(entry.Row);
                }
            }
        }

        private static string MergeRuns(
            List<string> runPaths,
            IComparer<RowSequence> comparer,
            SpillDirectory spill,
            CancellationToken cancellationToken)
        {
            List<StreamReader> readers = new List<StreamReader>();
            try
            {
                SortedSet<RunCursor> queue = new SortedSet<RunCursor>(new RunCursorComparer(comparer));
                for (int index = 0; index < runPaths.Count; index++)
                {
                    StreamReader reader = new StreamReader(runPaths[index], Encoding.UTF8);
                    readers.Add(reader);
                    string? line = reader.ReadLine();
                    if (line != null)
                    {
                        queue.Add(new RunCursor(index, reader, SequenceStore.ParseEntry(line)));
                    }
                }

                string outputPath = spill.NewFilePath("merge");
                using (StreamWriter writer = new StreamWriter(outputPath, false, new UTF8Encoding(false)))
                {
                    MergeQueueInto(writer, queue, cancellationToken);
                }

                return outputPath;
            }
            finally
            {
                for (int index = 0; index < readers.Count; index++)
                {
                    readers[index].Dispose();
                }
            }
        }

        private static void MergeQueueInto(StreamWriter writer, SortedSet<RunCursor> queue, CancellationToken cancellationToken)
        {
            while (queue.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                RunCursor minimum = queue.Min!;
                queue.Remove(minimum);
                SequenceStore.WriteEntry(writer, minimum.Entry);
                string? nextLine = minimum.Reader.ReadLine();
                if (nextLine != null)
                {
                    minimum.Entry = SequenceStore.ParseEntry(nextLine);
                    queue.Add(minimum);
                }
            }
        }

        private static string WriteRun(List<RowSequence> chunk, IComparer<RowSequence> comparer, SpillDirectory spill)
        {
            chunk.Sort(comparer);
            string path = spill.NewFilePath("run");
            using (StreamWriter writer = new StreamWriter(path, false, new UTF8Encoding(false)))
            {
                for (int index = 0; index < chunk.Count; index++)
                {
                    SequenceStore.WriteEntry(writer, chunk[index]);
                }
            }

            return path;
        }

        private sealed class RunCursor
        {
            public RunCursor(int id, StreamReader reader, RowSequence entry)
            {
                Id = id;
                Reader = reader;
                Entry = entry;
            }

            public RowSequence Entry { get; set; }

            public int Id { get; }

            public StreamReader Reader { get; }
        }

        private sealed class RunCursorComparer : IComparer<RunCursor>
        {
            private readonly IComparer<RowSequence> entryComparer;

            public RunCursorComparer(IComparer<RowSequence> entryComparer)
            {
                this.entryComparer = entryComparer;
            }

            public int Compare(RunCursor? x, RunCursor? y)
            {
                if (x == null || y == null)
                {
                    throw new ArgumentException("Run cursors must not be null.");
                }

                int result = entryComparer.Compare(x.Entry, y.Entry);
                if (result != 0)
                {
                    return result;
                }

                return x.Id.CompareTo(y.Id);
            }
        }
    }
}
