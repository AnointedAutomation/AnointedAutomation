// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL.Recipes
{
    /// <summary>Stores the keys that an apply run has already written, per exact plan hash.</summary>
    public interface IShopifyStoreCheckpointStore
    {
        /// <summary>Appends one completed key for the plan hash.</summary>
        Task AppendCompletedKeyAsync(string planHash, string key, CancellationToken cancellationToken = default);

        /// <summary>Loads the completed keys for the plan hash.</summary>
        Task<IReadOnlySet<string>> LoadCompletedKeysAsync(string planHash, CancellationToken cancellationToken = default);
    }

    /// <summary>An in-memory checkpoint store, useful for tests and a single process.</summary>
    public sealed class InMemoryShopifyStoreCheckpointStore : IShopifyStoreCheckpointStore
    {
        private readonly object gate = new object();
        private readonly Dictionary<string, HashSet<string>> keysByPlan = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        /// <summary>Appends one completed key for the plan hash.</summary>
        public Task AppendCompletedKeyAsync(string planHash, string key, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(planHash))
            {
                throw new ArgumentException("The plan hash must not be blank.", nameof(planHash));
            }

            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("The checkpoint key must not be blank.", nameof(key));
            }

            cancellationToken.ThrowIfCancellationRequested();
            lock (gate)
            {
                HashSet<string>? keys;
                if (!keysByPlan.TryGetValue(planHash, out keys))
                {
                    keys = new HashSet<string>(StringComparer.Ordinal);
                    keysByPlan.Add(planHash, keys);
                }

                keys.Add(key);
            }

            return Task.CompletedTask;
        }

        /// <summary>Loads the completed keys for the plan hash.</summary>
        public Task<IReadOnlySet<string>> LoadCompletedKeysAsync(string planHash, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(planHash))
            {
                throw new ArgumentException("The plan hash must not be blank.", nameof(planHash));
            }

            cancellationToken.ThrowIfCancellationRequested();
            lock (gate)
            {
                HashSet<string>? keys;
                if (!keysByPlan.TryGetValue(planHash, out keys))
                {
                    return Task.FromResult<IReadOnlySet<string>>(new HashSet<string>(StringComparer.Ordinal));
                }

                return Task.FromResult<IReadOnlySet<string>>(new HashSet<string>(keys, StringComparer.Ordinal));
            }
        }
    }

    /// <summary>An append-only JSON-lines checkpoint store that survives an interrupted process.</summary>
    public sealed class FileShopifyStoreCheckpointStore : IShopifyStoreCheckpointStore
    {
        private readonly SemaphoreSlim gate = new SemaphoreSlim(1, 1);
        private readonly string path;

        /// <summary>Creates a file checkpoint store.</summary>
        /// <param name="path">The JSON-lines file path.</param>
        public FileShopifyStoreCheckpointStore(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("The checkpoint path must not be blank.", nameof(path));
            }

            this.path = path;
        }

        /// <summary>Appends one completed key for the plan hash.</summary>
        public async Task AppendCompletedKeyAsync(string planHash, string key, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(planHash))
            {
                throw new ArgumentException("The plan hash must not be blank.", nameof(planHash));
            }

            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("The checkpoint key must not be blank.", nameof(key));
            }

            string line = JsonSerializer.Serialize(new CheckpointLine(planHash, key)) + "\n";
            await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                string? directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                await File.AppendAllTextAsync(path, line, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                gate.Release();
            }
        }

        /// <summary>Loads the completed keys for the plan hash.</summary>
        public async Task<IReadOnlySet<string>> LoadCompletedKeysAsync(string planHash, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(planHash))
            {
                throw new ArgumentException("The plan hash must not be blank.", nameof(planHash));
            }

            await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
                if (!File.Exists(path))
                {
                    return keys;
                }

                string text = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
                if (text.Length > 0 && text[text.Length - 1] != '\n')
                {
                    int lastNewline = text.LastIndexOf('\n');
                    string content = lastNewline >= 0 ? text.Substring(0, lastNewline + 1) : string.Empty;
                    LogMessage.Warning("The final checkpoint line of '" + path + "' is not terminated; it is truncated so an interrupted append can resume.");
                    await File.WriteAllTextAsync(path, content, cancellationToken).ConfigureAwait(false);
                    text = content;
                }

                LoadKeysFromText(text, planHash, path, keys);
                return keys;
            }
            finally
            {
                gate.Release();
            }
        }

        private static void LoadKeysFromText(string text, string planHash, string path, HashSet<string> keys)
        {
            string[] lines = text.Split('\n');
            for (int index = 0; index < lines.Length; index++)
            {
                string line = lines[index];
                if (line.Length > 0 && line[line.Length - 1] == '\r')
                {
                    line = line.Substring(0, line.Length - 1);
                }

                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                CheckpointLine? parsed;
                try
                {
                    parsed = JsonSerializer.Deserialize<CheckpointLine>(line);
                }
                catch (JsonException ex)
                {
                    LogMessage.Error(ex.Message, ex, ("path", path), ("line", index + 1));
                    throw new ShopifyStoreRecipeInputException("Checkpoint line " + (index + 1) + " is not valid JSON.", ex);
                }

                if (parsed == null || string.IsNullOrWhiteSpace(parsed.PlanHash) || string.IsNullOrWhiteSpace(parsed.Key))
                {
                    throw new ShopifyStoreRecipeInputException("Checkpoint line " + (index + 1) + " is missing its plan hash or key.");
                }

                if (string.Equals(parsed.PlanHash, planHash, StringComparison.Ordinal))
                {
                    keys.Add(parsed.Key);
                }
            }
        }
        private sealed class CheckpointLine
        {
            public CheckpointLine()
            {
                PlanHash = string.Empty;
                Key = string.Empty;
            }

            public CheckpointLine(string planHash, string key)
            {
                PlanHash = planHash;
                Key = key;
            }

            public string Key { get; set; }

            public string PlanHash { get; set; }
        }
    }
}
