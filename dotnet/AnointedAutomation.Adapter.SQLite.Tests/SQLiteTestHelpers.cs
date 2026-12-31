// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Adapter.SQLite;
using AnointedAutomation.DataMapper;
using AnointedAutomation.ETL;
using Microsoft.Data.Sqlite;
using Xunit;

namespace AnointedAutomation.Adapter.SQLite.Tests
{
    /// <summary>Shared test helpers for SQLite adapter tests.</summary>
    public static class SQLiteTestHelpers
    {
        /// <summary>Asserts a schema field has the expected name, type, required flag, and scale.</summary>
        public static void AssertSqliteField(DataSchema schema, string name, FieldType type, bool required, int? scale)
        {
            FieldSchema field = schema.Fields.Single(f => string.Equals(f.Name, name, StringComparison.Ordinal));
            Assert.Equal(type, field.Type);
            Assert.Equal(required, field.Required);
            Assert.Equal(scale, field.Scale);
        }

        /// <summary>Asserts a target row has the expected key, name and score.</summary>
        public static async Task<JsonObject> AssertSqliteTargetRow(ITargetAdapter target, string key, string name, long score)
        {
            JsonObject? found = await target.FindByKeyAsync(key, CancellationToken.None);
            Assert.NotNull(found);
            if (found == null)
            {
                throw new InvalidOperationException("The target key '" + key + "' was not found.");
            }

            Assert.Equal(key, found["Id"]!.GetValue<string>());
            Assert.Equal(name, found["Name"]!.GetValue<string>());
            Assert.Equal(score, found["Score"]!.GetValue<long>());
            return found;
        }

        /// <summary>Builds a migration plan for SQLite-to-SQLite acceptance tests.</summary>
        public static MigrationPlan BuildSqliteMigrationPlan(string sourceSchemaName, string targetSchemaName, string sourceKeyField, string targetKeyField)
        {
            return new MigrationPlan(new MigrationPlanSpec
            {
                PlanVersion = "1.0",
                Name = "acceptance-plan",
                SourceSchemaName = sourceSchemaName,
                TargetSchemaName = targetSchemaName,
                SourceKeyField = sourceKeyField,
                TargetKeyField = targetKeyField,
                ApplyMode = ApplyMode.Upsert,
                DuplicatePolicy = DuplicatePolicy.Error,
                BatchSize = 10,
                Mappings = new FieldMapping[]
                {
                    FieldMapping.Create("Id", "Id").Required(),
                    FieldMapping.Create("Name", "Name").Required(),
                    FieldMapping.Create("Score", "Score").Required()
                },
                TargetSchema = new FieldSchema[]
                {
                    new FieldSchema("Id", FieldType.String, true, null),
                    new FieldSchema("Name", FieldType.String, true, null),
                    new FieldSchema("Score", FieldType.Integer, true, null)
                }
            });
        }

        /// <summary>Creates a SQLite table with Id, Name and Score columns.</summary>
        public static void CreateSqliteTestTable(string dbPath, string tableName)
        {
            using SqliteConnection connection = new SqliteConnection("Data Source=" + dbPath);
            connection.Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "CREATE TABLE IF NOT EXISTS " + tableName + "(Id TEXT PRIMARY KEY, Name TEXT, Score INTEGER)";
            command.ExecuteNonQuery();
        }

        /// <summary>Inserts two sample rows (Ada, Bob) into a SQLite table.</summary>
        public static void InsertSqliteTestRows(string dbPath, string tableName)
        {
            using SqliteConnection connection = new SqliteConnection("Data Source=" + dbPath);
            connection.Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "INSERT INTO " + tableName + "(Id, Name, Score) VALUES (@id, @name, @score)";
            command.Parameters.Add(new SqliteParameter("@id", "1"));
            command.Parameters.Add(new SqliteParameter("@name", "Ada"));
            command.Parameters.Add(new SqliteParameter("@score", 100L));
            command.ExecuteNonQuery();
            command.Parameters.Clear();
            command.Parameters.Add(new SqliteParameter("@id", "2"));
            command.Parameters.Add(new SqliteParameter("@name", "Bob"));
            command.Parameters.Add(new SqliteParameter("@score", 200L));
            command.ExecuteNonQuery();
        }
    }
}
