// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
using System.Collections.Concurrent;

//Stewarded by Alexander Fields
namespace AnointedAutomation.Repository.Mongo
{
    /// <summary>
    /// Interface for factory creating MongoDB helper instances.
    /// </summary>
    public interface IMongoHelperFactory
    {
        /// <summary>
        /// Creates a MongoDB helper instance for the specified database.
        /// </summary>
        /// <param name="dbName">The name of the database.</param>
        /// <param name="connectionString">The MongoDB connection string.</param>
        /// <returns>A MongoDB helper instance.</returns>
        IMongoHelper Create(string dbName, string connectionString);
    }
}
