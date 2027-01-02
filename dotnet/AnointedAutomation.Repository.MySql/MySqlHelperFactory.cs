// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Copyright 2024 Anointed Automation Corporation. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me
// Stewarded by Alexander Fields

using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
#pragma warning disable AA0011, AA0013, AA0014
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.MySql
{
    /// <summary>
    /// Interface for factory creating MySQL helper instances.
    /// </summary>
    public interface IMySqlHelperFactory
    {
        /// <summary>
        /// Clears all cached MySQL helper instances.
        /// </summary>
        void ClearCache();

        /// <summary>
        /// Creates or retrieves a cached MySQL helper instance for the specified connection string.
        /// </summary>
        /// <param name="connectionString">The MySQL connection string.</param>
        /// <returns>A MySQL helper instance.</returns>
        IMySqlHelper Create(string connectionString);

        /// <summary>
        /// Removes a cached MySQL helper instance.
        /// </summary>
        /// <param name="connectionString">The MySQL connection string used as cache key.</param>
        /// <returns>True if the instance was removed, false if not found.</returns>
        bool Remove(string connectionString);
    }

    /// <summary>
    /// Factory class for creating and caching MySQL helper instances.
    /// Ensures only one helper instance exists per database connection string.
    /// Uses ConcurrentDictionary for thread-safe caching.
    /// </summary>
    public class MySqlHelperFactory : IMySqlHelperFactory, IDisposable
    {
        /// <summary>
        /// Cache storing MySQL helper instances keyed by connection string.
        /// </summary>
        private readonly ConcurrentDictionary<string, IMySqlHelper> _cache =
            new ConcurrentDictionary<string, IMySqlHelper>();

        /// <summary>
        /// Single-flight initializers keyed by connection string.
        /// </summary>
        private readonly ConcurrentDictionary<string, Lazy<IMySqlHelper>> _initializers =
            new ConcurrentDictionary<string, Lazy<IMySqlHelper>>();

        /// <summary>
        /// Clears all cached MySQL helper instances.
        /// </summary>
        public void ClearCache()
        {
            foreach (string key in _cache.Keys.ToArray())
            {
                if (_cache.TryRemove(key, out IMySqlHelper? helper) && helper is IDisposable disposable)
                {
                    disposable.Dispose();
                }
            }

            foreach (string key in _initializers.Keys.ToArray())
            {
                if (_initializers.TryRemove(key, out Lazy<IMySqlHelper>? lazy) && lazy.IsValueCreated
                    && lazy.Value is IDisposable disposableInitializer)
                {
                    disposableInitializer.Dispose();
                }
            }
        }

        /// <summary>
        /// Creates or retrieves a cached IMySqlHelper instance for the specified connection string.
        /// </summary>
        /// <param name="connectionString">The MySQL connection string.</param>
        /// <returns>A new or cached MySQL helper instance.</returns>
        public IMySqlHelper Create(string connectionString)
        {
            ArgumentNullException.ThrowIfNull(connectionString);

            if (_cache.TryGetValue(connectionString, out IMySqlHelper? cachedHelper))
            {
                return cachedHelper;
            }

            Lazy<IMySqlHelper> lazy = _initializers.GetOrAdd(connectionString, key =>
                new Lazy<IMySqlHelper>(() =>
                {
                    MySqlHelper helper = new MySqlHelper(key);
                    helper.OwnsDatabase = true;
                    return helper;
                }, LazyThreadSafetyMode.ExecutionAndPublication));

            IMySqlHelper helper;
            try
            {
                helper = lazy.Value;
            }
            catch
            {
                _initializers.TryRemove(connectionString, out _);
                throw;
            }

            if (_cache.TryAdd(connectionString, helper))
            {
                _initializers.TryRemove(connectionString, out _);
                return helper;
            }

            if (_cache.TryGetValue(connectionString, out IMySqlHelper? existingHelper))
            {
                if (helper is IDisposable disposableHelper && !ReferenceEquals(helper, existingHelper))
                {
                    disposableHelper.Dispose();
                }
                _initializers.TryRemove(connectionString, out _);
                return existingHelper;
            }

            return helper;
        }

        /// <summary>
        /// Removes a cached MySQL helper instance.
        /// </summary>
        /// <param name="connectionString">The MySQL connection string used as cache key.</param>
        /// <returns>True if the instance was removed, false if not found.</returns>
        public bool Remove(string connectionString)
        {
            ArgumentNullException.ThrowIfNull(connectionString);

            bool removed = false;
            if (_cache.TryRemove(connectionString, out IMySqlHelper? helper))
            {
                removed = true;
                if (helper is IDisposable disposable)
                {
                    disposable.Dispose();
                }
            }

            if (_initializers.TryRemove(connectionString, out Lazy<IMySqlHelper>? lazy) && lazy.IsValueCreated)
            {
                removed = true;
                if (lazy.Value is IDisposable disposableInitializer)
                {
                    disposableInitializer.Dispose();
                }
            }

            return removed;
        }

        /// <summary>
        /// Disposes all cached helpers.
        /// </summary>
        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                ClearCache();
            }
        }

        /// <summary>
        /// Disposes the factory and all cached helpers.
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
    }
}
