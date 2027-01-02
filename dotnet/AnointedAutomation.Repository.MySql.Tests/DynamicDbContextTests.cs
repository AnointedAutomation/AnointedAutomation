// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Copyright 2024 Anointed Automation Corporation. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me
// Stewarded by Alexander Fields

using AnointedAutomation.Logging;
using AnointedAutomation.Repository.MySql;
using Microsoft.EntityFrameworkCore;
using Moq;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Repository.MySql.Tests
{

    /// <summary>
    /// Unit tests for the DynamicDbContext class.
    /// </summary>
    [Collection("MySqlHelperLogs")]
    public class DynamicDbContextTests
    {
        [Fact]
        public void Constructor_WithOptions_CreatesInstance()
        {
            // Arrange
            DbContextOptions<DynamicDbContext> options = new DbContextOptionsBuilder<DynamicDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            // Act
            using DynamicDbContext context = new DynamicDbContext(options);

            // Assert
            Assert.NotNull(context);
        }

        [Fact]
        public void DbContext_InheritsFromEntityFrameworkDbContext()
        {
            // Arrange
            DbContextOptions<DynamicDbContext> options = new DbContextOptionsBuilder<DynamicDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            // Act
            using DynamicDbContext context = new DynamicDbContext(options);

            // Assert
            Assert.IsAssignableFrom<DbContext>(context);
        }

        [Fact]
        public void DynamicDbContext_CanAccessGenericSet_WithInMemoryProvider()
        {
            // Arrange
            DbContextOptions<DynamicDbContext> options = new DbContextOptionsBuilder<DynamicDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            using DynamicDbContext context = new DynamicDbContext(options);

            // Act - Attempt to get a generic DbSet
            // InMemory provider allows Set<T>() for any entity type
            DbSet<TestEntity> set = context.Set<TestEntity>();

            // Assert - Set should be returned (InMemory provider allows this)
            Assert.NotNull(set);
        }

        [Fact]
        public void OnModelCreating_IsCalledDuringInitialization()
        {
            // Arrange
            DbContextOptions<DynamicDbContext> options = new DbContextOptionsBuilder<DynamicDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            // Act & Assert - No exception thrown during creation
            using DynamicDbContext context = new DynamicDbContext(options);
            Exception ex = Record.Exception(() => context.Database.EnsureCreated());
            Assert.Null(ex);
        }
    }
}
