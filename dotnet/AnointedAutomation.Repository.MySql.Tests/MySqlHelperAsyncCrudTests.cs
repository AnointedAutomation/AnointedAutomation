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
    /// Unit tests for MySqlHelper async CRUD operations.
    /// </summary>
    [Collection("MySqlHelperLogs")]
    public class MySqlHelperAsyncCrudTests
    {
        [Fact]
        public async Task CountAsync_HandlesNullPredicate_ReturnsAllCount()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            helper.Database = CreateInMemoryContext();
            await helper.CreateAsync(new TestEntity { Name = "Test1", Description = "Desc1", CreatedAt = DateTime.Now });
            await helper.CreateAsync(new TestEntity { Name = "Test2", Description = "Desc2", CreatedAt = DateTime.Now });

            // Act - CountAsync explicitly handles null predicate by returning total count
            int result = await helper.CountAsync<TestEntity>(null);

            // Assert
            Assert.Equal(2, result);
        }

        [Fact]
        public async Task CountAsync_ShouldReturnFilteredCount_WhenPredicateProvided()
        {
            // Arrange
            MySqlHelper helper = await SeedAsync("Alpha", "Beta", "Alpha2");

            // Act
            int result = await helper.CountAsync<TestEntity>(e => e.Name != null && e.Name.StartsWith("Alpha"));

            // Assert
            Assert.Equal(2, result);
        }

        [Fact]
        public async Task CountAsync_ShouldReturnTotalCount_WhenNoPredicateProvided()
        {
            // Arrange
            MySqlHelper helper = await SeedAsync("Test1", "Test2", "Test3");

            // Act
            int result = await helper.CountAsync<TestEntity>();

            // Assert
            Assert.Equal(3, result);
        }

        [Fact]
        public async Task CountAsync_ShouldReturnZero_WhenNoEntities()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            helper.Database = CreateInMemoryContext();

            // Act
            int result = await helper.CountAsync<TestEntity>();

            // Assert
            Assert.Equal(0, result);
        }

        [Fact]
        public Task CountAsync_ThrowsException_WhenDatabaseIsNull()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            // Database is not set (null)

            // Act & Assert - Throws InvalidOperationException when the Database property was never set
            return Assert.ThrowsAsync<InvalidOperationException>(() =>
                helper.CountAsync<TestEntity>());
        }

        [Fact]
        public async Task CreateAsync_ShouldAddEntityAndReturnIt()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            helper.Database = CreateInMemoryContext();
            TestEntity entity = new TestEntity { Name = "Test", Description = "Description", CreatedAt = DateTime.Now };

            // Act
            TestEntity result = await helper.CreateAsync(entity);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.Id > 0);
            Assert.Equal("Test", result.Name);
        }

        [Fact]
        public Task CreateAsync_ThrowsException_WhenDatabaseIsNull()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            // Database is not set (null)
            TestEntity entity = new TestEntity { Name = "Test", Description = "Desc", CreatedAt = DateTime.Now };

            // Act & Assert - Throws InvalidOperationException when the Database property was never set
            return Assert.ThrowsAsync<InvalidOperationException>(() => helper.CreateAsync(entity));
        }

        [Fact]
        public Task CreateAsync_ThrowsException_WhenEntityIsNull()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            helper.Database = CreateInMemoryContext();
            TestEntity entity = NullArgument.Of<TestEntity>();

            // Act & Assert - EF Core throws NullReferenceException for null entities
            return Assert.ThrowsAsync<NullReferenceException>(() => helper.CreateAsync(entity));
        }

        [Fact]
        public async Task DeleteAsync_ShouldReturnFalse_WhenEntityNotExists()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            helper.Database = CreateInMemoryContext();

            // Act
            bool result = await helper.DeleteAsync<TestEntity>(999);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task DeleteAsync_ShouldReturnTrue_WhenEntityExists()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            helper.Database = CreateInMemoryContext();
            TestEntity entity = new TestEntity { Name = "ToDelete", Description = "Desc", CreatedAt = DateTime.Now };
            await helper.CreateAsync(entity);

            // Act
            bool result = await helper.DeleteAsync<TestEntity>(entity.Id);

            // Assert
            Assert.True(result);

            // Verify deletion
            TestEntity? fromDb = await helper.GetByIdAsync<TestEntity>(entity.Id);
            Assert.Null(fromDb);
        }

        [Fact]
        public Task DeleteAsync_ThrowsException_WhenDatabaseIsNull()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            // Database is not set (null)

            // Act & Assert - Throws InvalidOperationException when the Database property was never set
            return Assert.ThrowsAsync<InvalidOperationException>(() =>
                helper.DeleteAsync<TestEntity>(1));
        }

        [Fact]
        public async Task ExistsAsync_ShouldReturnFalse_WhenEntityNotExists()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            helper.Database = CreateInMemoryContext();

            // Act
            bool result = await helper.ExistsAsync<TestEntity>(e => e.Name != null && e.Name.Equals("DoesNotExist"));

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task ExistsAsync_ShouldReturnTrue_WhenEntityExists()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            helper.Database = CreateInMemoryContext();
            await helper.CreateAsync(new TestEntity { Name = "Exists", Description = "Desc", CreatedAt = DateTime.Now });

            // Act
            bool result = await helper.ExistsAsync<TestEntity>(e => e.Name != null && e.Name.Equals("Exists"));

            // Assert
            Assert.True(result);
        }

        [Fact]
        public Task ExistsAsync_ThrowsException_WhenDatabaseIsNull()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            // Database is not set (null)

            // Act & Assert - Throws InvalidOperationException when the Database property was never set
            return Assert.ThrowsAsync<InvalidOperationException>(() =>
                helper.ExistsAsync<TestEntity>(e => e.Name != null && e.Name.Equals("Test")));
        }

        [Fact]
        public Task ExistsAsync_ThrowsException_WhenPredicateIsNull()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            helper.Database = CreateInMemoryContext();

            // Act & Assert - EF Core throws ArgumentNullException for null predicate in AnyAsync
            return Assert.ThrowsAsync<ArgumentNullException>(() =>
                helper.ExistsAsync<TestEntity>(NullArgument.Of<System.Linq.Expressions.Expression<Func<TestEntity, bool>>>()));
        }

        [Fact]
        public async Task GetAllAsync_ShouldReturnAllEntities()
        {
            // Arrange
            MySqlHelper helper = await SeedAsync("Test1", "Test2", "Test3");

            // Act
            List<TestEntity> result = await helper.GetAllAsync<TestEntity>();

            // Assert
            Assert.NotNull(result);
            Assert.Equal(3, result.Count);
        }

        [Fact]
        public async Task GetAllAsync_ShouldReturnEmptyList_WhenNoEntities()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            helper.Database = CreateInMemoryContext();

            // Act
            List<TestEntity> result = await helper.GetAllAsync<TestEntity>();

            // Assert
            Assert.NotNull(result);
            Assert.Empty(result);
        }

        [Fact]
        public Task GetAllAsync_ThrowsException_WhenDatabaseIsNull()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            // Database is not set (null)

            // Act & Assert - Throws InvalidOperationException when the Database property was never set
            return Assert.ThrowsAsync<InvalidOperationException>(() =>
                helper.GetAllAsync<TestEntity>());
        }

        [Fact]
        public async Task GetByIdAsync_ShouldReturnEntity_WhenExists()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            helper.Database = CreateInMemoryContext();
            TestEntity entity = new TestEntity { Name = "Test", Description = "Description", CreatedAt = DateTime.Now };
            await helper.CreateAsync(entity);

            // Act
            TestEntity? result = await helper.GetByIdAsync<TestEntity>(entity.Id);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Test", result.Name);
        }

        [Fact]
        public async Task GetByIdAsync_ShouldReturnNull_WhenNotExists()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            helper.Database = CreateInMemoryContext();

            // Act
            TestEntity? result = await helper.GetByIdAsync<TestEntity>(999);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public Task GetByIdAsync_ThrowsException_WhenDatabaseIsNull()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            // Database is not set (null)

            // Act & Assert - Throws InvalidOperationException when the Database property was never set
            return Assert.ThrowsAsync<InvalidOperationException>(() =>
                helper.GetByIdAsync<TestEntity>(1));
        }

        [Fact]
        public async Task GetFilteredAsync_ShouldReturnEmptyList_WhenNoMatches()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            helper.Database = CreateInMemoryContext();
            await helper.CreateAsync(new TestEntity { Name = "Alpha", Description = "Desc1", CreatedAt = DateTime.Now });

            // Act
            List<TestEntity> result = await helper.GetFilteredAsync<TestEntity>(e => e.Name != null && e.Name.StartsWith("Beta"));

            // Assert
            Assert.NotNull(result);
            Assert.Empty(result);
        }

        [Fact]
        public async Task GetFilteredAsync_ShouldReturnMatchingEntities()
        {
            // Arrange
            MySqlHelper helper = await SeedAsync("Alpha", "Beta", "Alpha2");

            // Act
            List<TestEntity> result = await helper.GetFilteredAsync<TestEntity>(e => e.Name != null && e.Name.StartsWith("Alpha"));

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.Count);
        }

        [Fact]
        public Task GetFilteredAsync_ThrowsException_WhenDatabaseIsNull()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            // Database is not set (null)

            // Act & Assert - Throws InvalidOperationException when the Database property was never set
            return Assert.ThrowsAsync<InvalidOperationException>(() =>
                helper.GetFilteredAsync<TestEntity>(e => e.Name != null && e.Name.Equals("Test")));
        }

        [Fact]
        public Task GetFilteredAsync_ThrowsException_WhenPredicateIsNull()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            helper.Database = CreateInMemoryContext();

            // Act & Assert - EF Core throws ArgumentNullException for null predicate in Where
            return Assert.ThrowsAsync<ArgumentNullException>(() =>
                helper.GetFilteredAsync<TestEntity>(NullArgument.Of<System.Linq.Expressions.Expression<Func<TestEntity, bool>>>()));
        }

        [Fact]
        public async Task UpdateAsync_ShouldUpdateAndReturnEntity()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            helper.Database = CreateInMemoryContext();
            TestEntity entity = new TestEntity { Name = "Original", Description = "Desc", CreatedAt = DateTime.Now };
            await helper.CreateAsync(entity);

            // Act
            entity.Name = "Updated";
            TestEntity result = await helper.UpdateAsync(entity);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Updated", result.Name);

            // Verify in database
            TestEntity? fromDb = await helper.GetByIdAsync<TestEntity>(entity.Id);
            Assert.NotNull(fromDb);
            Assert.Equal("Updated", fromDb.Name);
        }

        [Fact]
        public Task UpdateAsync_ThrowsException_WhenDatabaseIsNull()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            // Database is not set (null)
            TestEntity entity = new TestEntity { Id = 1, Name = "Test", Description = "Desc", CreatedAt = DateTime.Now };

            // Act & Assert - Throws InvalidOperationException when the Database property was never set
            return Assert.ThrowsAsync<InvalidOperationException>(() => helper.UpdateAsync(entity));
        }

        [Fact]
        public Task UpdateAsync_ThrowsException_WhenEntityIsNull()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            helper.Database = CreateInMemoryContext();
            TestEntity entity = NullArgument.Of<TestEntity>();

            // Act & Assert - EF Core throws NullReferenceException for null entities
            return Assert.ThrowsAsync<NullReferenceException>(() => helper.UpdateAsync(entity));
        }

        /// <summary>
        /// Creates an InMemory DbContext that can be used with MySqlHelper.
        /// </summary>
        private static DbContext CreateInMemoryContext()
        {
            DbContextOptions<TestDbContext> options = new DbContextOptionsBuilder<TestDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new TestDbContext(options);
        }

        private static async Task<MySqlHelper> SeedAsync(string first, string second, string third)
        {
            MySqlHelper helper = new MySqlHelper();
            helper.Database = CreateInMemoryContext();
            await helper.CreateAsync(new TestEntity { Name = first, Description = "Desc1", CreatedAt = DateTime.Now });
            await helper.CreateAsync(new TestEntity { Name = second, Description = "Desc2", CreatedAt = DateTime.Now });
            await helper.CreateAsync(new TestEntity { Name = third, Description = "Desc3", CreatedAt = DateTime.Now });
            return helper;
        }
    }
}
