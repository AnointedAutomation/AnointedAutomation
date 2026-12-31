// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using AnointedAutomation.Logging;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// The answers already paid for, keyed by documentation comment id and content hash.
    /// </summary>
    public sealed class DocCache
    {
        /// <summary>The cached tag texts.</summary>
        private readonly Dictionary<string, Dictionary<string, string>> entries;

        /// <summary>The cache file.</summary>
        private readonly string path;

        /// <summary>
        /// Initializes a new instance of the <see cref="DocCache"/> class.
        /// </summary>
        /// <param name="path">The cache file.</param>
        /// <param name="entries">What it holds.</param>
        private DocCache(string path, Dictionary<string, Dictionary<string, string>> entries)
        {
            this.path = path;
            this.entries = entries;
        }

        /// <summary>
        /// Reads the cache file. A file that does not exist yet is an empty cache.
        /// </summary>
        /// <param name="path">The cache file.</param>
        /// <returns>The cache.</returns>
        /// <exception cref="DocFillConfigException">The file is not a cache; it is not overwritten.</exception>
        public static DocCache Load(string path)
        {
            if (!File.Exists(path))
            {
                return new DocCache(path, new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal));
            }

            try
            {
                Dictionary<string, Dictionary<string, string>>? entries =
                    JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(File.ReadAllText(path));
                if (entries == null)
                {
                    throw new DocFillConfigException("The cache '" + path + "' is empty.");
                }

                return new DocCache(path, entries);
            }
            catch (JsonException ex)
            {
                LogMessage.Warning("anointed-docfill: the cache '" + path + "' is not JSON.", ex);
                throw new DocFillConfigException("The cache '" + path + "' is not JSON.", ex);
            }
        }

        /// <summary>
        /// Stores the tag texts of one member.
        /// </summary>
        /// <param name="docId">The documentation comment id.</param>
        /// <param name="hash">The content hash.</param>
        /// <param name="tags">The tag texts.</param>
        public void Put(string docId, string hash, IReadOnlyDictionary<string, string> tags)
        {
            entries[Key(docId, hash)] = new Dictionary<string, string>(tags, StringComparer.Ordinal);
        }

        /// <summary>
        /// Writes the cache file, replacing it in one step.
        /// </summary>
        public void Save()
        {
            string temporary = AtomicFile.TemporaryPath(path);
            File.WriteAllText(temporary, JsonSerializer.Serialize(entries));
            File.Move(temporary, path, overwrite: true);
        }

        /// <summary>
        /// Looks up the tag texts of one member.
        /// </summary>
        /// <param name="docId">The documentation comment id.</param>
        /// <param name="hash">The content hash.</param>
        /// <param name="tags">The tag texts, empty when not cached.</param>
        /// <returns>True when cached.</returns>
        public bool TryGet(string docId, string hash, out IReadOnlyDictionary<string, string> tags)
        {
            Dictionary<string, string>? found;
            if (entries.TryGetValue(Key(docId, hash), out found))
            {
                tags = found;
                return true;
            }

            tags = new Dictionary<string, string>();
            return false;
        }

        /// <summary>Builds the key of one member.</summary>
        /// <param name="docId">The documentation comment id.</param>
        /// <param name="hash">The content hash.</param>
        /// <returns>The key.</returns>
        private static string Key(string docId, string hash)
        {
            return docId + "|" + hash;
        }
    }
}
