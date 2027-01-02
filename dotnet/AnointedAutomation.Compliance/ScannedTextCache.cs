// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// Holds recently read file text up to a byte budget and drops the least recently used text beyond it, so an audit
    /// of a large checkout never holds every file in memory.
    /// </summary>
    internal sealed class ScannedTextCache
    {
        /// <summary>
        /// The budget in bytes, counting two bytes per character.
        /// </summary>
        private readonly long budgetBytes;

        /// <summary>
        /// The cached text by path.
        /// </summary>
        private readonly Dictionary<string, LinkedListNode<KeyValuePair<string, string>>> entries =
            new Dictionary<string, LinkedListNode<KeyValuePair<string, string>>>(StringComparer.Ordinal);

        /// <summary>
        /// Guards the cache.
        /// </summary>
        private readonly System.Threading.Lock gate = new System.Threading.Lock();

        /// <summary>
        /// The cached text, most recently used first.
        /// </summary>
        private readonly LinkedList<KeyValuePair<string, string>> order = new LinkedList<KeyValuePair<string, string>>();

        /// <summary>
        /// Reads the text of one repository relative path.
        /// </summary>
        private readonly Func<string, string> reader;

        /// <summary>
        /// Creates a cache.
        /// </summary>
        /// <param name="reader">Reads the text of a path.</param>
        /// <param name="budgetBytes">The budget in bytes.</param>
        /// <exception cref="ArgumentNullException"><paramref name="reader"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="budgetBytes"/> is not positive.</exception>
        public ScannedTextCache(Func<string, string> reader, long budgetBytes)
        {
            if (budgetBytes < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(budgetBytes), "The text cache budget must be positive.");
            }

            if (reader == null)
            {
                throw new ArgumentNullException(nameof(reader));
            }

            this.reader = reader;
            this.budgetBytes = budgetBytes;
        }

        /// <summary>
        /// The bytes of text held now.
        /// </summary>
        public long HeldBytes { get; private set; }

        /// <summary>
        /// The number of reads from the underlying reader.
        /// </summary>
        public int Reads { get; private set; }

        /// <summary>
        /// Gets the text of a path, reading it when it is not held.
        /// </summary>
        /// <param name="path">The repository relative path.</param>
        /// <returns>The text.</returns>
        public string Get(string path)
        {
            lock (gate)
            {
                if (entries.TryGetValue(path, out LinkedListNode<KeyValuePair<string, string>>? node))
                {
                    order.Remove(node);
                    order.AddFirst(node);
                    return node.Value.Value;
                }

                string text = reader(path);
                Reads++;
                long size = (long)text.Length * 2L;
                if (size > budgetBytes)
                {
                    return text;
                }

                while (HeldBytes + size > budgetBytes && order.Last != null)
                {
                    LinkedListNode<KeyValuePair<string, string>> last = order.Last;
                    order.RemoveLast();
                    entries.Remove(last.Value.Key);
                    HeldBytes -= (long)last.Value.Value.Length * 2L;
                }

                LinkedListNode<KeyValuePair<string, string>> added = order.AddFirst(new KeyValuePair<string, string>(path, text));
                entries[path] = added;
                HeldBytes += size;
                return text;
            }
        }
    }
}
