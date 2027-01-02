// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using MongoDB.Driver;
using Xunit;
using Moq;


namespace AnointedAutomation.Repository.Mongo.Tests
{
    /// <summary>
    /// Tests for MongoHelper async CRUD operations using mocked MongoDB.
    /// </summary>
    public class MongoHelperAsyncCrudTests
    {
        [Fact]
        public async Task CreateDocumentAsync_InsertsDocument()
        {
            // Arrange
            Mock<IMongoCollection<MongoTestDoc>> mockCollection = new Mock<IMongoCollection<MongoTestDoc>>();
            mockCollection.Setup(c => c.InsertOneAsync(
                It.IsAny<MongoTestDoc>(),
                It.IsAny<InsertOneOptions>(),
                It.IsAny<System.Threading.CancellationToken>()))
                .Returns(Task.CompletedTask);

            Mock<IMongoDatabase> mockDb = new Mock<IMongoDatabase>();
            mockDb.Setup(d => d.GetCollection<MongoTestDoc>(It.IsAny<string>(), It.IsAny<MongoCollectionSettings>()))
                .Returns(mockCollection.Object);

            MongoHelper helper = new MongoHelper();
            helper.Database = mockDb.Object;

            MongoTestDoc doc = new MongoTestDoc { _id = "test-id", Name = "Test" };

            // Act
            await helper.CreateDocumentAsync("testCollection", doc);

            // Assert
            mockCollection.Verify(c => c.InsertOneAsync(
                doc,
                It.IsAny<InsertOneOptions>(),
                It.IsAny<System.Threading.CancellationToken>()), Times.Once);
        }


        [Fact]
        public async Task CreateDocumentAsync_ThrowsException_WhenDatabaseFails()
        {
            // Arrange
            Mock<IMongoCollection<MongoTestDoc>> mockCollection = new Mock<IMongoCollection<MongoTestDoc>>();
            mockCollection.Setup(c => c.InsertOneAsync(
                It.IsAny<MongoTestDoc>(),
                It.IsAny<InsertOneOptions>(),
                It.IsAny<System.Threading.CancellationToken>()))
                .ThrowsAsync(new MongoException("Database error"));

            Mock<IMongoDatabase> mockDb = new Mock<IMongoDatabase>();
            mockDb.Setup(d => d.GetCollection<MongoTestDoc>(It.IsAny<string>(), It.IsAny<MongoCollectionSettings>()))
                .Returns(mockCollection.Object);

            MongoHelper helper = new MongoHelper();
            helper.Database = mockDb.Object;

            MongoTestDoc doc = new MongoTestDoc { _id = "test-id", Name = "Test" };

            // Act & Assert
            await Assert.ThrowsAsync<MongoException>(() =>
                helper.CreateDocumentAsync("testCollection", doc));
        }

        [Fact]
        public async Task DeleteDocumentAsync_DeletesDocument()
        {
            // Arrange
            DeleteResult deleteResult = new DeleteResult.Acknowledged(1);
            MongoHelper helper = ForDelete(deleteResult);

            FilterDefinition<MongoTestDoc> filter = Builders<MongoTestDoc>.Filter.Eq(d => d._id, "test-id");

            // Act
            DeleteResult result = await helper.DeleteDocumentAsync("testCollection", filter);

            // Assert
            Assert.Equal(1, result.DeletedCount);
        }

        [Fact]
        public async Task DeleteDocumentAsync_ReturnsZeroDeleted_WhenDocumentNotFound()
        {
            // Arrange
            DeleteResult deleteResult = new DeleteResult.Acknowledged(0);
            MongoHelper helper = ForDelete(deleteResult);

            FilterDefinition<MongoTestDoc> filter = Builders<MongoTestDoc>.Filter.Eq(d => d._id, "nonexistent");

            // Act
            DeleteResult result = await helper.DeleteDocumentAsync("testCollection", filter);

            // Assert
            Assert.Equal(0, result.DeletedCount);
        }

        [Fact]
        public async Task GetAllDocumentIdsAsync_ReturnsAllIds()
        {
            // Arrange
            List<MongoDB.Bson.BsonDocument> docs = new List<MongoDB.Bson.BsonDocument>
            {
                new MongoDB.Bson.BsonDocument { { "_id", "id1" } },
                new MongoDB.Bson.BsonDocument { { "_id", "id2" } },
                new MongoDB.Bson.BsonDocument { { "_id", "id3" } }
            };

            Mock<IAsyncCursor<MongoDB.Bson.BsonDocument>> mockCursor = new Mock<IAsyncCursor<MongoDB.Bson.BsonDocument>>();
            mockCursor.SetupSequence(c => c.MoveNextAsync(It.IsAny<System.Threading.CancellationToken>()))
                .ReturnsAsync(true)
                .ReturnsAsync(false);
            mockCursor.Setup(c => c.Current).Returns(docs);

            Mock<IFindFluent<MongoDB.Bson.BsonDocument, MongoDB.Bson.BsonDocument>> mockFindFluent =
                new Mock<IFindFluent<MongoDB.Bson.BsonDocument, MongoDB.Bson.BsonDocument>>();
            mockFindFluent.Setup(f => f.Project(It.IsAny<ProjectionDefinition<MongoDB.Bson.BsonDocument, MongoDB.Bson.BsonDocument>>()))
                .Returns(mockFindFluent.Object);
            mockFindFluent.Setup(f => f.ToCursorAsync(It.IsAny<System.Threading.CancellationToken>()))
                .ReturnsAsync(mockCursor.Object);

            MongoHelper helper = ForCursor(mockCursor.Object);

            // Act
            List<string> result = await helper.GetAllDocumentIdsAsync("testCollection");

            // Assert
            Assert.Equal(3, result.Count);
            Assert.Contains("id1", result);
            Assert.Contains("id2", result);
            Assert.Contains("id3", result);
        }

        [Fact]
        public async Task GetAllDocumentIdsAsync_ReturnsEmptyList_WhenCollectionIsEmpty()
        {
            // Arrange
            List<MongoDB.Bson.BsonDocument> emptyDocs = new List<MongoDB.Bson.BsonDocument>();

            Mock<IAsyncCursor<MongoDB.Bson.BsonDocument>> mockCursor = new Mock<IAsyncCursor<MongoDB.Bson.BsonDocument>>();
            mockCursor.SetupSequence(c => c.MoveNextAsync(It.IsAny<System.Threading.CancellationToken>()))
                .ReturnsAsync(true)
                .ReturnsAsync(false);
            mockCursor.Setup(c => c.Current).Returns(emptyDocs);

            MongoHelper helper = ForCursor(mockCursor.Object);

            // Act
            List<string> result = await helper.GetAllDocumentIdsAsync("testCollection");

            // Assert
            Assert.NotNull(result);
            Assert.Empty(result);
        }

        [Fact]
        public async Task GetFilteredDocumentsAsync_ReturnsEmptyList_WhenNoMatches()
        {
            // Arrange
            List<MongoTestDoc> emptyDocs = new List<MongoTestDoc>();

            MongoHelper helper = ForDocuments(emptyDocs);

            FilterDefinition<MongoTestDoc> filter = Builders<MongoTestDoc>.Filter.Eq(d => d.Name, "NonExistent");

            // Act
            List<MongoTestDoc> result = await helper.GetFilteredDocumentsAsync("testCollection", filter);

            // Assert
            Assert.NotNull(result);
            Assert.Empty(result);
        }

        [Fact]
        public async Task GetFilteredDocumentsAsync_ReturnsFilteredDocuments()
        {
            // Arrange
            List<MongoTestDoc> docs = new List<MongoTestDoc>
            {
                new MongoTestDoc { _id = "1", Name = "Alpha" }
            };

            MongoHelper helper = ForDocuments(docs);

            FilterDefinition<MongoTestDoc> filter = Builders<MongoTestDoc>.Filter.Eq(d => d.Name, "Alpha");

            // Act
            List<MongoTestDoc> result = await helper.GetFilteredDocumentsAsync("testCollection", filter);

            // Assert
            Assert.Single(result);
            Assert.Equal("Alpha", result[0].Name);
        }



        [Fact]
        public async Task GetPagedAsync_ReturnsEmptyList_WhenCollectionIsEmpty()
        {
            // Arrange
            List<MongoTestDoc> emptyDocs = new List<MongoTestDoc>();

            MongoHelper helper = ForDocuments(emptyDocs);

            // Act
            List<MongoTestDoc> result = await helper.GetPagedAsync("testCollection", FilterDefinition<MongoTestDoc>.Empty, null, 0, 10);

            // Assert
            Assert.NotNull(result);
            Assert.Empty(result);
        }

        [Fact]
        public async Task GetPagedAsync_ReturnsTheCursorDocuments()
        {
            // Arrange
            List<MongoTestDoc> docs = new List<MongoTestDoc>
            {
                new MongoTestDoc { _id = "1", Name = "Doc1" },
                new MongoTestDoc { _id = "2", Name = "Doc2" }
            };

            MongoHelper helper = ForDocuments(docs);

            // Act
            List<MongoTestDoc> result = await helper.GetPagedAsync("testCollection", FilterDefinition<MongoTestDoc>.Empty, null, 0, 10);

            // Assert
            Assert.Equal(2, result.Count);
        }

        [Fact]
        public async Task ReplaceDocumentAsync_ReplacesDocument()
        {
            // Arrange
            ReplaceOneResult replaceResult = new ReplaceOneResult.Acknowledged(1, 1, null);
            MongoHelper helper = ForReplaceOne(replaceResult);

            MongoTestDoc doc = new MongoTestDoc { _id = "test-id", Name = "Updated" };
            FilterDefinition<MongoTestDoc> filter = Builders<MongoTestDoc>.Filter.Eq(d => d._id, "test-id");

            // Act
            ReplaceOneResult result = await helper.ReplaceDocumentAsync("testCollection", filter, doc);

            // Assert
            Assert.Equal(1, result.ModifiedCount);
        }

        [Fact]
        public async Task ReplaceDocumentAsync_ReturnsZeroModified_WhenDocumentNotFound()
        {
            // Arrange
            ReplaceOneResult replaceResult = new ReplaceOneResult.Acknowledged(0, 0, null);
            MongoHelper helper = ForReplaceOne(replaceResult);

            MongoTestDoc doc = new MongoTestDoc { _id = "nonexistent", Name = "Updated" };
            FilterDefinition<MongoTestDoc> filter = Builders<MongoTestDoc>.Filter.Eq(d => d._id, "nonexistent");

            // Act
            ReplaceOneResult result = await helper.ReplaceDocumentAsync("testCollection", filter, doc);

            // Assert
            Assert.Equal(0, result.ModifiedCount);
        }

        [Fact]
        public void TestConnection_ReturnsCollectionNames_WhenSuccessful()
        {
            // Arrange
            List<string> collectionNames = new List<string> { "collection1", "collection2" };

            Mock<IAsyncCursor<string>> mockCursor = new Mock<IAsyncCursor<string>>();
            mockCursor.SetupSequence(c => c.MoveNext(It.IsAny<System.Threading.CancellationToken>()))
                .Returns(true)
                .Returns(false);
            mockCursor.Setup(c => c.Current).Returns(collectionNames);

            Mock<IMongoDatabase> mockDb = new Mock<IMongoDatabase>();
            mockDb.Setup(d => d.ListCollectionNames(It.IsAny<ListCollectionNamesOptions>(), It.IsAny<System.Threading.CancellationToken>()))
                .Returns(mockCursor.Object);

            MongoHelper helper = new MongoHelper();
            helper.Database = mockDb.Object;

            // Act
            List<string>? result = helper.TestConnection();

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.Count);
        }

        [Fact]
        public async Task UpdateDocumentAsync_ReturnsZeroModified_WhenDocumentNotFound()
        {
            // Arrange
            UpdateResult updateResult = new UpdateResult.Acknowledged(0, 0, null);
            MongoHelper helper = ForUpdate(updateResult);

            FilterDefinition<MongoTestDoc> filter = Builders<MongoTestDoc>.Filter.Eq(d => d._id, "nonexistent");
            UpdateDefinition<MongoTestDoc> update = Builders<MongoTestDoc>.Update.Set(d => d.Name, "NewName");

            // Act
            UpdateResult result = await helper.UpdateDocumentAsync("testCollection", filter, update);

            // Assert
            Assert.Equal(0, result.ModifiedCount);
        }

        [Fact]
        public async Task UpdateDocumentAsync_UpdatesDocument()
        {
            // Arrange
            UpdateResult updateResult = new UpdateResult.Acknowledged(1, 1, null);
            MongoHelper helper = ForUpdate(updateResult);

            FilterDefinition<MongoTestDoc> filter = Builders<MongoTestDoc>.Filter.Eq(d => d._id, "test-id");
            UpdateDefinition<MongoTestDoc> update = Builders<MongoTestDoc>.Update.Set(d => d.Name, "NewName");

            // Act
            UpdateResult result = await helper.UpdateDocumentAsync("testCollection", filter, update);

            // Assert
            Assert.Equal(1, result.ModifiedCount);
        }

        [Theory]
        [InlineData(typeof(IMongoHelper), "GetAllDocumentsAsync")]
        [InlineData(typeof(MongoHelper), "GetAllDocumentsAsync")]
        [InlineData(typeof(DelegatingMongoHelper), "GetAllDocumentsAsync")]
        [InlineData(typeof(MongoRepository<>), "GetAllAsync")]
        public void WholeCollectionReads_AreRemovedAndPagingRemains(Type type, string methodName)
        {
            System.Reflection.MethodInfo? method = type.GetMethod(methodName);
            Assert.Null(method);
            Assert.NotNull(typeof(IMongoHelper).GetMethod("GetDocumentIdsPageAsync"));
            Assert.Contains(typeof(IMongoHelper).GetMethods(), candidate =>
                string.Equals(candidate.Name, "GetPagedAsync", StringComparison.Ordinal));
        }

        private static MongoHelper ForCollection<T>(IMongoCollection<T> collection)
        {
            Mock<IMongoDatabase> mockDb = new Mock<IMongoDatabase>();
            mockDb.Setup(d => d.GetCollection<T>(It.IsAny<string>(), It.IsAny<MongoCollectionSettings>()))
                .Returns(collection);

            MongoHelper helper = new MongoHelper();
            helper.Database = mockDb.Object;
            return helper;
        }

        private static MongoHelper ForCursor<T>(IAsyncCursor<T> cursor)
        {
            Mock<IMongoCollection<T>> mockCollection = new Mock<IMongoCollection<T>>();
            mockCollection.Setup(c => c.FindAsync(
                It.IsAny<FilterDefinition<T>>(),
                It.IsAny<FindOptions<T, T>>(),
                It.IsAny<System.Threading.CancellationToken>()))
                .ReturnsAsync(cursor);
            return ForCollection(mockCollection.Object);
        }

        private static MongoHelper ForDelete(DeleteResult deleteResult)
        {
            Mock<IMongoCollection<MongoTestDoc>> mockCollection = new Mock<IMongoCollection<MongoTestDoc>>();
            mockCollection.Setup(c => c.DeleteOneAsync(
                It.IsAny<FilterDefinition<MongoTestDoc>>(),
                It.IsAny<System.Threading.CancellationToken>()))
                .ReturnsAsync(deleteResult);
            return ForCollection(mockCollection.Object);
        }

        private static MongoHelper ForDocuments(List<MongoTestDoc> docs)
        {
            Mock<IAsyncCursor<MongoTestDoc>> mockCursor = new Mock<IAsyncCursor<MongoTestDoc>>();
            mockCursor.SetupSequence(c => c.MoveNextAsync(It.IsAny<System.Threading.CancellationToken>()))
                .ReturnsAsync(true)
                .ReturnsAsync(false);
            mockCursor.Setup(c => c.Current).Returns(docs);
            return ForCursor(mockCursor.Object);
        }

        private static MongoHelper ForReplaceOne(ReplaceOneResult replaceResult)
        {
            Mock<IMongoCollection<MongoTestDoc>> mockCollection = new Mock<IMongoCollection<MongoTestDoc>>();
            mockCollection.Setup(c => c.ReplaceOneAsync(
                It.IsAny<FilterDefinition<MongoTestDoc>>(),
                It.IsAny<MongoTestDoc>(),
                It.IsAny<ReplaceOptions>(),
                It.IsAny<System.Threading.CancellationToken>()))
                .ReturnsAsync(replaceResult);
            return ForCollection(mockCollection.Object);
        }

        private static MongoHelper ForUpdate(UpdateResult updateResult)
        {
            Mock<IMongoCollection<MongoTestDoc>> mockCollection = new Mock<IMongoCollection<MongoTestDoc>>();
            mockCollection.Setup(c => c.UpdateOneAsync(
                It.IsAny<FilterDefinition<MongoTestDoc>>(),
                It.IsAny<UpdateDefinition<MongoTestDoc>>(),
                It.IsAny<UpdateOptions>(),
                It.IsAny<System.Threading.CancellationToken>()))
                .ReturnsAsync(updateResult);
            return ForCollection(mockCollection.Object);
        }
    }
}
