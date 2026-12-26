// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using AnointedAutomation.Objects.Account;
using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Bson.Serialization;
using Xunit;

namespace AnointedAutomation.Repository.Mongo.Tests
{
    /// <summary>
    /// Tests for the BsonClassMapRegistrar class.
    /// Note: These tests work with static state that persists across test runs.
    /// The registrar is designed to be idempotent, so calling it multiple times is safe.
    /// </summary>
    public class BsonClassMapRegistrarTests
    {
        [Fact]
        public void IPInfo_TimeOnline_SerializesAsInt64Seconds()
        {
            // The IPInfo class map stores timeOnline as a BSON int64 of whole seconds.
            // Arrange
            BsonClassMapRegistrar.RegisterClassMaps();
            IPInfo ipInfo = new IPInfo
            {
                IpAddress = "1.2.3.4",
                timeOnline = TimeSpan.FromSeconds(3723),
            };

            // Act
            BsonDocument document = ipInfo.ToBsonDocument();

            // Assert
            BsonValue timeOnline = document["timeOnline"];
            Assert.Equal(BsonType.Int64, timeOnline.BsonType);
            Assert.Equal(3723L, timeOnline.AsInt64);
        }

        [Fact]
        public void RegisterClassMaps_CanBeCalledMultipleTimes_WithoutException()
        {
            // Arrange & Act - Call multiple times
            Exception exception = Record.Exception(() =>
            {
                BsonClassMapRegistrar.RegisterClassMaps();
                BsonClassMapRegistrar.RegisterClassMaps();
                BsonClassMapRegistrar.RegisterClassMaps();
            });

            // Assert
            Assert.Null(exception);
        }

        [Fact]
        public void RegisterClassMaps_IsIdempotent()
        {
            // Arrange
            BsonClassMapRegistrar.RegisterClassMaps();
            bool firstCallRegistered = BsonClassMap.IsClassMapRegistered(typeof(User));

            // Act - Call again
            BsonClassMapRegistrar.RegisterClassMaps();
            bool secondCallRegistered = BsonClassMap.IsClassMapRegistered(typeof(User));

            // Assert - Should still be registered
            Assert.True(firstCallRegistered);
            Assert.True(secondCallRegistered);
        }

        [Fact]
        public void RegisterClassMaps_IsThreadSafe()
        {
            // Arrange
            System.Threading.Tasks.Task[] tasks = new System.Threading.Tasks.Task[10];

            // Act - Call from multiple threads simultaneously
            for (int i = 0; i < tasks.Length; i++)
            {
                tasks[i] = System.Threading.Tasks.Task.Run(() =>
                {
                    BsonClassMapRegistrar.RegisterClassMaps();
                });
            }

            Exception exception = Record.Exception(() =>
            {
                System.Threading.Tasks.Task.WaitAll(tasks);
            });

            // Assert - No exceptions from race conditions
            Assert.Null(exception);
        }

        [Fact]
        public void RegisterClassMaps_RegistersUserClassMap()
        {
            // Arrange & Act
            BsonClassMapRegistrar.RegisterClassMaps();

            // Assert
            Assert.True(BsonClassMap.IsClassMapRegistered(typeof(User)));
        }

        [Fact]
        public void RegisterDerivedUser_CanBeCalledWithDerivedType()
        {
            // Arrange - Ensure base registration is done first
            BsonClassMapRegistrar.RegisterClassMaps();

            // Act
            Exception exception = Record.Exception(() =>
            {
                BsonClassMapRegistrar.RegisterDerivedUser<TestDerivedUser>();
            });

            // Assert
            Assert.Null(exception);
            Assert.NotNull(BsonClassMap.LookupClassMap(typeof(TestDerivedUser)).GetMemberMap(nameof(TestDerivedUser.TestProperty)));
        }

        [Fact]
        public void RegisterDerivedUser_IsIdempotent()
        {
            // Arrange
            BsonClassMapRegistrar.RegisterClassMaps();

            // Act - Call multiple times
            Exception exception = Record.Exception(() =>
            {
                BsonClassMapRegistrar.RegisterDerivedUser<TestDerivedUser>();
                BsonClassMapRegistrar.RegisterDerivedUser<TestDerivedUser>();
            });

            // Assert
            Assert.Null(exception);
        }

        [Fact]
        public void RegisterDerivedUser_RegistersClassMap()
        {
            // Arrange
            BsonClassMapRegistrar.RegisterClassMaps();

            // Act
            BsonClassMapRegistrar.RegisterDerivedUser<AnotherDerivedUser>();

            // Assert
            Assert.True(BsonClassMap.IsClassMapRegistered(typeof(AnotherDerivedUser)));
            Assert.NotNull(BsonClassMap.LookupClassMap(typeof(AnotherDerivedUser)).GetMemberMap(nameof(AnotherDerivedUser.AnotherProperty)));
        }

        [Fact]
        public void User_TimeOnline_ReadsLegacyString()
        {
            // Legacy timeOnline values written as "hh:mm:ss" strings still deserialize to whole seconds.
            // Arrange
            BsonClassMapRegistrar.RegisterClassMaps();
            BsonDocument document = new BsonDocument { { "timeOnline", "01:02:03" } };

            // Act
            User user;
            using (BsonDocumentReader reader = new BsonDocumentReader(document))
            {
                user = BsonSerializer.Deserialize<User>(reader);
            }

            // Assert - 01:02:03 is 3723 seconds
            Assert.Equal(TimeSpan.FromSeconds(3723), user.timeOnline);
        }

        [Fact]
        public void User_TimeOnline_SerializesAsInt64Seconds()
        {
            // The User class map stores timeOnline as a BSON int64 of whole seconds.
            // Arrange
            BsonClassMapRegistrar.RegisterClassMaps();
            User user = new User
            {
                UserId = "u1",
                Email = "a@x.com",
                timeOnline = TimeSpan.FromSeconds(3723),
            };

            // Act
            BsonDocument document = user.ToBsonDocument();

            // Assert
            BsonValue timeOnline = document["timeOnline"];
            Assert.Equal(BsonType.Int64, timeOnline.BsonType);
            Assert.Equal(3723L, timeOnline.AsInt64);
        }

        /// <summary>
        /// Another test class derived from User for testing RegisterDerivedUser.
        /// </summary>
        private class AnotherDerivedUser : User
        {
            public int AnotherProperty { get; set; }
        }

        /// <summary>
        /// Test class derived from User for testing RegisterDerivedUser.
        /// </summary>
        private class TestDerivedUser : User
        {
            public string? TestProperty { get; set; }
        }
    }
}
