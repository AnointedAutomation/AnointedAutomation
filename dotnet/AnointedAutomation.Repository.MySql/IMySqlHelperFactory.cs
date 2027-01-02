// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Copyright 2024 Anointed Automation Corporation. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me
// Stewarded by Alexander Fields

using System.Collections.Concurrent;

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
}
