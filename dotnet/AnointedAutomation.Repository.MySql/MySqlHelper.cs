// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️
#pragma warning disable AA0011, AA0013, AA0014

// Edited by Takeria Thompson
// Copyright 2024 Anointed Automation Corporation. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me
// Stewarded by Alexander Fields

using AnointedAutomation.Logging;
using AnointedAutomation.Logging.Buffers;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using System;
using System.Threading;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.MySql
{
    /// <summary>
    /// Helper class for MySQL operations using Entity Framework Core.
    /// Provides generic CRUD operations and connection management.
    /// </summary>
    public class MySqlHelper : BufferedLogSource, IMySqlHelper, IDisposable
    {

        private static readonly ConcurrentQueue<LogMessage> mysqlLogs = new ConcurrentQueue<LogMessage>();

        private DbContext? _database;

        /// <summary>
        /// Default constructor.
        /// </summary>
        public MySqlHelper()
        {
        }

        /// <summary>
        /// Constructor that initializes with a connection string.
        /// </summary>
        /// <param name="connectionString">The MySQL connection string.</param>
        public MySqlHelper(string connectionString)
        {
            ArgumentNullException.ThrowIfNull(connectionString);
            ConnectionString = connectionString;
            Database = CreateDbContext(connectionString);
            OwnsDatabase = true;
        }

        /// <summary>
        /// Gets or sets the pooled MySQL data source backing this helper (shared by profile, not by context).
        /// </summary>
        public MySqlDataSource? DataSource { get; set; }

        /// <summary>
        /// Gets or sets the profile key this helper was created from (connection string plus optional tenant).
        /// </summary>
        public string? ProfileKey { get; set; }

        /// <summary>
        /// Gets or sets the generation of the profile this helper was created from.
        /// </summary>
        public long Generation { get; set; }

        /// <summary>
        /// Gets or sets whether this helper owns its <see cref="Database"/> and disposes it on disposal.
        /// </summary>
        public bool OwnsDatabase { get; set; }

        /// <summary>
        /// Gets or sets the connection string.
        /// </summary>
        public string? ConnectionString { get; set; }

        /// <summary>
        /// Gets or sets the Entity Framework DbContext instance.
        /// </summary>
        /// <exception cref="InvalidOperationException">Reading it before a constructor or the caller set it.</exception>
        /// <exception cref="ArgumentNullException">Setting it to null.</exception>
        public DbContext Database
        {
            get => _database ?? throw new InvalidOperationException("MySqlHelper.Database has not been set. Use the MySqlHelper(connectionString) constructor or assign Database before using the helper.");
            set => _database = value ?? throw new ArgumentNullException(nameof(value));
        }

        /// <summary>
        /// Gets or sets the name of the database.
        /// </summary>
        public string? DbName { get; set; }

        /// <summary>
        /// Event triggered when a log message is added.
        /// </summary>
        public static event EventHandler<LogMessageEventArgs>? LogAdded;

        /// <summary>
        /// Event triggered when logs are cleared.
        /// </summary>
        public static event EventHandler? LogCleared;

        /// <summary>
        /// Returns true if any entity exists (optionally matching the predicate).
        /// </summary>
        public async Task<bool> AnyAsync<T>(Expression<Func<T, bool>>? predicate = null) where T : class
        {
            if (predicate == null)
            {
                return await Database.Set<T>().AnyAsync();
            }
            return await Database.Set<T>().AnyAsync(predicate);
        }

        /// <summary>
        /// Clears all MySQL operation logs and triggers the LogCleared event.
        /// </summary>
        public static void ClearLogs()
        {
            mysqlLogs.Clear();
            LogCleared?.Invoke(null, EventArgs.Empty);
        }

        /// <summary>
        /// Builds a MySQL connection string from components.
        /// </summary>
        /// <param name="server">The server hostname or IP.</param>
        /// <param name="database">The database name.</param>
        /// <param name="username">The username.</param>
        /// <param name="password">The password.</param>
        /// <param name="port">The port (default 3306).</param>
        /// <returns>A MySQL connection string.</returns>
        public static string ConnectionStringBuilder(
            string server,
            string database,
            string username,
            string password,
            int port = 3306
        )
        {
            MySqlConnectionStringBuilder builder = new MySqlConnectionStringBuilder
            {
                Server = server,
                Port = (uint)port,
                Database = database,
                UserID = username,
                Password = password
            };
            return builder.ConnectionString;
        }

        /// <summary>
        /// Counts entities that match the predicate.
        /// </summary>
        public async Task<int> CountAsync<T>(Expression<Func<T, bool>>? predicate = null) where T : class
        {
            if (predicate == null)
            {
                return await Database.Set<T>().CountAsync();
            }
            return await Database.Set<T>().CountAsync(predicate);
        }

        /// <summary>
        /// Creates a new entity in the database.
        /// </summary>
        public async Task<T> CreateAsync<T>(T entity) where T : class
        {
            Database.Set<T>().Add(entity);
            await Database.SaveChangesAsync();
            return entity;
        }

        /// <summary>
        /// Creates a new DbContext for MySQL.
        /// </summary>
        public DbContext CreateDbContext(string connectionString)
        {
            return CreateDbContext(connectionString, new MySqlServerVersion(new Version(8, 0, 0)));
        }

        /// <summary>
        /// Creates a new DbContext for MySQL using an explicit server version (no auto-detection unless requested).
        /// </summary>
        public DbContext CreateDbContext(string connectionString, ServerVersion serverVersion)
        {
            ArgumentNullException.ThrowIfNull(connectionString);
            ArgumentNullException.ThrowIfNull(serverVersion);

            MySqlDataSource dataSource = new MySqlDataSource(connectionString);
            DbContextOptionsBuilder<DynamicDbContext> optionsBuilder = new DbContextOptionsBuilder<DynamicDbContext>();
            optionsBuilder.UseMySql(dataSource, serverVersion);

            DynamicDbContext context = new DynamicDbContext(optionsBuilder.Options);
            return context;
        }

        /// <summary>
        /// Asynchronously creates a new DbContext for MySQL.
        /// </summary>
        public async Task<DbContext> CreateDbContextAsync(string connectionString, ServerVersion serverVersion, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(connectionString);
            ArgumentNullException.ThrowIfNull(serverVersion);
            cancellationToken.ThrowIfCancellationRequested();
            return CreateDbContext(connectionString, serverVersion);
        }

        /// <summary>
        /// Deletes an entity by its primary key.
        /// </summary>
        public async Task<bool> DeleteAsync<T>(object id) where T : class
        {
            T? entity = await Database.Set<T>().FindAsync(id);
            if (entity == null)
            {
                return false;
            }

            Database.Set<T>().Remove(entity);
            await Database.SaveChangesAsync();
            return true;
        }

        /// <summary>
        /// Runs the supplied work inside a single database transaction, committing on success and
        /// rolling back if it throws.
        /// </summary>
        public async Task ExecuteInTransactionAsync(Func<Task> action)
        {
            using (Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction =
                await Database.Database.BeginTransactionAsync())
            {
                try
                {
                    await action();
                    await transaction.CommitAsync();
                }
                catch (OperationCanceledException)
                {
                    // Cancellation (shutdown) is the one quiet case: roll back and rethrow without an error log.
                    await transaction.RollbackAsync();
                    throw;
                }
                catch (Exception ex)
                {
                    LogMessage.Error("MySqlHelper.ExecuteInTransactionAsync: the transaction work failed; rolling back.", ex);
                    await transaction.RollbackAsync();
                    throw;
                }
            }
        }

        /// <summary>
        /// Executes a raw, parameterized non-query SQL statement (INSERT/UPDATE/DELETE/DDL).
        /// </summary>
        public async Task<int> ExecuteRawSqlAsync(string sql, params object[] parameters)
        {
            return await Database.Database.ExecuteSqlRawAsync(sql, parameters);
        }

        /// <summary>
        /// Checks if any entity matches the specified predicate.
        /// </summary>
        public async Task<bool> ExistsAsync<T>(Expression<Func<T, bool>> predicate) where T : class
        {
            return await Database.Set<T>().AnyAsync(predicate);
        }

        /// <summary>
        /// Gets the first entity matching the predicate, or null if none matches.
        /// </summary>
        public async Task<T?> FirstOrDefaultAsync<T>(Expression<Func<T, bool>> predicate) where T : class
        {
            return await Database.Set<T>().FirstOrDefaultAsync(predicate);
        }

        /// <summary>
        /// Gets all entities of the specified type.
        /// </summary>
        public async Task<List<T>> GetAllAsync<T>() where T : class
        {
            return await Database.Set<T>().ToListAsync();
        }

        /// <summary>
        /// Gets an entity by its primary key.
        /// </summary>
        public async Task<T?> GetByIdAsync<T>(object id) where T : class
        {
            return await Database.Set<T>().FindAsync(id);
        }

        /// <summary>
        /// Gets entities that match the specified predicate.
        /// </summary>
        public async Task<List<T>> GetFilteredAsync<T>(Expression<Func<T, bool>> predicate) where T : class
        {
            return await Database.Set<T>().Where(predicate).ToListAsync();
        }

        /// <summary>
        /// Gets all MySQL operation logs.
        /// </summary>
        /// <returns>A list of all log messages.</returns>
        public static IList<LogMessage> GetLogs()
        {
            return mysqlLogs.ToArray();
        }

        /// <summary>
        /// Gets entities (optionally filtered) ordered by a key.
        /// </summary>
        public async Task<List<T>> GetOrderedAsync<T, TKey>(Expression<Func<T, TKey>> orderBy, bool descending, Expression<Func<T, bool>>? predicate = null) where T : class
        {
            IQueryable<T> query = Database.Set<T>();
            if (predicate != null)
            {
                query = query.Where(predicate);
            }
            query = descending ? query.OrderByDescending(orderBy) : query.OrderBy(orderBy);
            return await query.ToListAsync();
        }

        /// <summary>
        /// Gets a page of entities: filter (optional), order by a key, then skip/take.
        /// </summary>
        public async Task<List<T>> GetPagedAsync<T, TKey>(Expression<Func<T, bool>>? predicate, Expression<Func<T, TKey>> orderBy, bool descending, int skip, int take) where T : class
        {
            IQueryable<T> query = Database.Set<T>();
            if (predicate != null)
            {
                query = query.Where(predicate);
            }
            query = descending ? query.OrderByDescending(orderBy) : query.OrderBy(orderBy);
            return await query.Skip(skip).Take(take).ToListAsync();
        }

        /// <summary>
        /// Gets a list of all table names in the database.
        /// </summary>
        public List<string>? GetTableNames()
        {
            try
            {
                // Query MySQL information_schema for table names
                List<string> tableNames = new List<string>();
                Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade db = Database.Database;

                using (System.Data.Common.DbCommand command = db.GetDbConnection().CreateCommand())
                {
                    command.CommandText = "SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = DATABASE()";
                    db.OpenConnection();

                    using (System.Data.Common.DbDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            tableNames.Add(reader.GetString(0));
                        }
                    }
                }

                return tableNames;
            }
            catch (Exception ex) when (!IsFatal(ex))
            {
                AddLog(LogMessage.Error("Failed to get table names: " + ex.ToString()));
                return null;
            }
        }

        /// <summary>
        /// Helper for connecting to database.
        /// </summary>
        /// <param name="mySqlHelper">Instance of the MySQL helper that will connect.</param>
        /// <param name="connectionString">The MySQL connection string.</param>
        /// <returns>The configured MySQL helper.</returns>
        public static IMySqlHelper MySqlHelperConnector(IMySqlHelper mySqlHelper, string connectionString)
        {
            ArgumentNullException.ThrowIfNull(mySqlHelper);
            mySqlHelper.Database = mySqlHelper.CreateDbContext(connectionString);
            mySqlHelper.ConnectionString = connectionString;

            try
            {
                bool connected = mySqlHelper.TestConnection();
                if (!connected)
                {
                    AddLog(LogMessage.Error($"MySqlHelper.MySqlHelperConnector: could not connect to {DescribeTarget(connectionString)}"));
                }
            }
            catch (Exception ex) when (!IsFatal(ex))
            {
                LogConnectorFailure(connectionString, ex);
            }

            return mySqlHelper;
        }

        /// <summary>
        /// Projects matching entities to a smaller shape, selecting only what you need.
        /// </summary>
        public async Task<List<TResult>> SelectAsync<T, TResult>(Expression<Func<T, bool>>? predicate, Expression<Func<T, TResult>> selector) where T : class
        {
            IQueryable<T> query = Database.Set<T>();
            if (predicate != null)
            {
                query = query.Where(predicate);
            }
            return await query.Select(selector).ToListAsync();
        }

        /// <summary>
        /// Tests the connection to the database.
        /// </summary>
        public bool TestConnection()
        {
            try
            {
                bool canConnect = Database.Database.CanConnect();
                if (canConnect)
                {
                    AddLog(LogMessage.Info("Successfully connected to MySQL database"));
                }
                return canConnect;
            }
            catch (Exception ex) when (!IsFatal(ex))
            {
                AddLog(LogMessage.Error($"MySqlHelper.TestConnection: could not connect to {DescribeTarget(ConnectionString)}", ex));
                return false;
            }
        }

        /// <summary>
        /// Asynchronously tests the connection to the database.
        /// </summary>
        public async Task<bool> TestConnectionAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                bool canConnect = await Database.Database.CanConnectAsync(cancellationToken);
                if (canConnect)
                {
                    AddLog(LogMessage.Info("Successfully connected to MySQL database"));
                }
                return canConnect;
            }
            catch (Exception ex) when (!IsFatal(ex))
            {
                AddLog(LogMessage.Error($"MySqlHelper.TestConnectionAsync: could not connect to {DescribeTarget(ConnectionString)}", ex));
                return false;
            }
        }

        /// <summary>
        /// Updates an existing entity in the database.
        /// </summary>
        public async Task<T> UpdateAsync<T>(T entity) where T : class
        {
            Database.Set<T>().Update(entity);
            await Database.SaveChangesAsync();
            return entity;
        }

        /// <summary>
        /// Adds a log message to the MySQL operation logs.
        /// </summary>
        protected static void AddLog(LogMessage logMessage)
        {
            AppendLog(mysqlLogs, logMessage);
            LogAdded?.Invoke(null, new LogMessageEventArgs(logMessage));
        }

        /// <summary>
        /// "database 'x' on server 'y:port'" for log lines, read from a connection string WITHOUT the user or password.
        /// Never throws.
        /// </summary>
        /// <param name="connectionString">The connection string, or null.</param>
        /// <returns>The description.</returns>
        internal static string DescribeTarget(string? connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return "(no connection string)";
            }
            try
            {
                System.Data.Common.DbConnectionStringBuilder builder = new System.Data.Common.DbConnectionStringBuilder { ConnectionString = connectionString };
                string? database = builder.TryGetValue("Database", out object? db) ? Convert.ToString(db, System.Globalization.CultureInfo.InvariantCulture) : "(unset)";
                string? server = builder.TryGetValue("Server", out object? srv) ? Convert.ToString(srv, System.Globalization.CultureInfo.InvariantCulture) : "(unset)";
                string port = builder.TryGetValue("Port", out object? prt) ? ":" + Convert.ToString(prt, System.Globalization.CultureInfo.InvariantCulture) : string.Empty;
                return $"database '{database}' on server '{server}{port}'";
            }
            catch (ArgumentException ex)
            {
                // The connection string itself is never logged: it holds the user and password.
                LogMessage.Warning("MySqlHelper.DescribeTarget: the connection string could not be parsed.", ex);
                return "(unparseable connection string)";
            }
        }

        /// <summary>
        /// Disposes the helper, disposing its database context only when it owns it.
        /// </summary>
        protected virtual void Dispose(bool disposing)
        {
            if (disposing && OwnsDatabase && _database != null)
            {
                _database.Dispose();
                _database = null;
            }
        }

        /// <summary>
        /// Disposes the helper and its owned resources.
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }



        /// <summary>
        /// Reports whether an exception is fatal and must propagate instead of being caught and logged.
        /// </summary>
        /// <param name="ex">The exception to classify.</param>
        /// <returns>True for process-corrupting exceptions.</returns>
        private static bool IsFatal(Exception ex)
        {
            return ex.GetType() == typeof(OutOfMemoryException)
                || ex.GetType() == typeof(StackOverflowException);
        }

        /// <summary>
        /// Logs a connector failure for the original catch-and-log contract.
        /// </summary>
        /// <param name="connectionString">The connection string being used.</param>
        /// <param name="ex">The exception that terminated the connection attempt.</param>
        private static void LogConnectorFailure(string connectionString, Exception ex)
        {
            AddLog(LogMessage.Error($"MySqlHelper.MySqlHelperConnector: connect to {DescribeTarget(connectionString)} failed", ex));
        }
    }

    /// <summary>
    /// Dynamic DbContext that can be used without predefined entity configurations.
    /// For production use, inherit from this class and add your DbSet properties.
    /// </summary>
    public class DynamicDbContext : DbContext
    {
        /// <summary>
        /// Constructor with options.
        /// </summary>
        public DynamicDbContext(DbContextOptions<DynamicDbContext> options) : base(options)
        {
        }

        /// <summary>
        /// Override to configure the model.
        /// </summary>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
        }
    }
}
