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
    /// <summary>A working row with its stable sequence number.</summary>
    internal sealed class RowSequence
    {
        public RowSequence(long sequence, JsonObject row)
        {
            Sequence = sequence;
            Row = row;
        }

        public JsonObject Row { get; }

        public long Sequence { get; }
    }

    /// <summary>A protected local spill directory owned by one run; deleted on dispose, including after cancellation.</summary>
    internal sealed class SpillDirectory : IDisposable
    {
        private bool disposed;
        private readonly string directoryPath;

        public SpillDirectory(string? rootDirectory)
        {
            string parent = rootDirectory == null ? Path.GetTempPath() : Path.GetFullPath(rootDirectory);
            Directory.CreateDirectory(parent);
            directoryPath = Path.Combine(parent, "anointed-etl-" + Guid.NewGuid().ToString("N"));
            if (OperatingSystem.IsWindows())
            {
                Directory.CreateDirectory(directoryPath);
            }
            else
            {
                Directory.CreateDirectory(directoryPath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }
        }

        public string DirectoryPath
        {
            get { return directoryPath; }
        }

        public int FilesCreated { get; private set; }

        public string NewFilePath(string prefix)
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(SpillDirectory));
            }

            FilesCreated++;
            return Path.Combine(directoryPath, prefix + "-" + FilesCreated.ToString(CultureInfo.InvariantCulture) + ".jsonl");
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            try
            {
                if (Directory.Exists(directoryPath))
                {
                    Directory.Delete(directoryPath, true);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                LogMessage.Warning("Could not clean up the transformation spill directory: " + ex.GetType().Name + ": " + ex.Message, ("spillDirectory", directoryPath));
            }
        }
    }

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

    /// <summary>A deterministic FNV-1a hash used to partition rows; unlike string.GetHashCode it is stable across processes.</summary>
    internal static class StableHash
    {
        public static int Bucket(string value, int buckets)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            if (buckets < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(buckets), "The bucket count must be at least 1.");
            }

            ulong hash = 14695981039346656037UL;
            for (int index = 0; index < value.Length; index++)
            {
                hash ^= value[index];
                hash *= 1099511628211UL;
            }

            return (int)(hash % (ulong)buckets);
        }
    }
}
