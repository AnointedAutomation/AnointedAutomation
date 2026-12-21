// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
// LogMessage follows the Anointed hybrid casing rule since AnointedAutomation.Logging 3.0.0: reference-type members are
// PascalCase (Message, MessageSource, ...) and value-type members are camelCase (id, messageType, ...). Nothing pins any
// other serialized name, so every serializer writes those names as they are, or through the hybrid convention, which
// gives the same result. These tests assert the exact names for System.Text.Json (plain, camelCase policy, hybrid
// JsonCasingConvention), Newtonsoft.Json (default and camelCase resolver) and MongoDB BSON (driver defaults and the
// HybridElementNameConvention), plus round trips. The BSON maps are built in isolation, so a convention registered
// globally by another test cannot change the result.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using AnointedAutomation.Optimization.Logging;
using AnointedAutomation.Serialization.SystemTextJson;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Xunit;

namespace AnointedAutomation.Repository.Mongo.Tests
{
    public class LogMessageWireNamesTests
    {
        private static readonly string[] ReferenceNames =
        {
            "LocalOperationName", "Message", "MessageSource", "ExceptionType", "CallerMemberName",
            "CallerFilePath", "Category", "StoreSlug", "Properties",
        };

        private static readonly string[] ValueNames = { "id", "messageType", "timeStamp", "callerLineNumber" };

        private static readonly string[] CamelCasedReferenceNames =
        {
            "localOperationName", "message", "messageSource", "exceptionType", "callerMemberName",
            "callerFilePath", "category", "storeSlug", "properties",
        };

        // The in-memory StructuredProperties (internal setter) is ignored by System.Text.Json but written by Newtonsoft.Json and the driver.
        private static readonly string[] StructuredName = { "StructuredProperties" };

        private static readonly string[] CamelCasedStructuredName = { "structuredProperties" };

        private static readonly string[] BsonValueNames = { "_id", "messageType", "timeStamp", "callerLineNumber" };

        private static LogMessage FullySet()
        {
            LogMessage log = LogMessage.Error("boom", new InvalidOperationException("x"), new (string Key, object? Value)[] { ("orderId", 5) });
            log.StoreSlug = "shop";
            return log;
        }

        private static string[] Sorted(IEnumerable<string> names)
        {
            return names.OrderBy(n => n, StringComparer.Ordinal).ToArray();
        }

        private static string[] Expected(params IEnumerable<string>[] groups)
        {
            return Sorted(groups.SelectMany(g => g));
        }

        private static string[] JsonNames(string json)
        {
            using (JsonDocument document = JsonDocument.Parse(json))
            {
                return Sorted(document.RootElement.EnumerateObject().Select(p => p.Name));
            }
        }

        private static void AssertSameMembers(LogMessage original, LogMessage? copy)
        {
            Assert.NotNull(copy);
            Assert.Equal(original.id, copy.id);
            Assert.Equal(original.messageType, copy.messageType);
            Assert.Equal(original.Message, copy.Message);
            Assert.Equal(original.MessageSource, copy.MessageSource);
            Assert.Equal(original.LocalOperationName, copy.LocalOperationName);
            Assert.Equal(original.ExceptionType, copy.ExceptionType);
            Assert.Equal(original.CallerMemberName, copy.CallerMemberName);
            Assert.Equal(original.CallerFilePath, copy.CallerFilePath);
            Assert.Equal(original.callerLineNumber, copy.callerLineNumber);
            Assert.Equal(original.Category, copy.Category);
            Assert.Equal(original.StoreSlug, copy.StoreSlug);
            Assert.Equal(original.Properties, copy.Properties);
        }

        private static BsonClassMapSerializer<LogMessage> BsonSerializerFor(bool hybrid)
        {
            ConventionPack pack = new ConventionPack();
            pack.AddRange(DefaultConventionPack.Instance.Conventions);
            if (hybrid)
            {
                pack.Add(new HybridElementNameConvention());
            }
            BsonClassMap map = new BsonClassMap(typeof(LogMessage));
            new ConventionRunner(pack).Apply(map);
            map.Freeze();
            return new BsonClassMapSerializer<LogMessage>(map);
        }

        private static BsonDocument ToBson(LogMessage log, bool hybrid)
        {
            BsonDocument document = new BsonDocument();
            using (MongoDB.Bson.IO.BsonDocumentWriter writer = new MongoDB.Bson.IO.BsonDocumentWriter(document))
            {
                BsonSerializerFor(hybrid).Serialize(BsonSerializationContext.CreateRoot(writer), log);
            }
            return document;
        }

        private static LogMessage FromBson(BsonDocument document, bool hybrid)
        {
            using (MongoDB.Bson.IO.BsonDocumentReader reader = new MongoDB.Bson.IO.BsonDocumentReader(document))
            {
                return BsonSerializerFor(hybrid).Deserialize(BsonDeserializationContext.CreateRoot(reader));
            }
        }

        [Fact]
        public void SystemTextJson_Plain_WritesPascalReferenceAndCamelValueNames()
        {
            string json = System.Text.Json.JsonSerializer.Serialize(FullySet());

            Assert.Equal(Expected(ValueNames, ReferenceNames), JsonNames(json));
        }

        [Fact]
        public void SystemTextJson_CamelCasePolicy_WritesAllCamelCaseNames()
        {
            JsonSerializerOptions options = new JsonSerializerOptions(JsonSerializerDefaults.Web);

            string json = System.Text.Json.JsonSerializer.Serialize(FullySet(), options);

            Assert.Equal(Expected(ValueNames, CamelCasedReferenceNames), JsonNames(json));
        }

        [Fact]
        public void SystemTextJson_HybridConvention_WritesPascalReferenceAndCamelValueNames()
        {
            string json = System.Text.Json.JsonSerializer.Serialize(FullySet(), JsonCasingConvention.Options);

            Assert.Equal(Expected(ValueNames, ReferenceNames), JsonNames(json));
        }

        [Fact]
        public void SystemTextJson_Plain_DoesNotWriteTheOldLowercaseReferenceNames()
        {
            string json = System.Text.Json.JsonSerializer.Serialize(FullySet());

            string[] names = JsonNames(json);
            Assert.DoesNotContain("message", names);
            Assert.DoesNotContain("messageSource", names);
            Assert.DoesNotContain("localOperationName", names);
        }

        [Fact]
        public void SystemTextJson_Plain_RoundTrips()
        {
            LogMessage original = FullySet();

            LogMessage? copy = System.Text.Json.JsonSerializer.Deserialize<LogMessage>(System.Text.Json.JsonSerializer.Serialize(original));

            AssertSameMembers(original, copy);
        }

        [Fact]
        public void SystemTextJson_HybridConvention_RoundTrips()
        {
            LogMessage original = FullySet();

            LogMessage? copy = System.Text.Json.JsonSerializer.Deserialize<LogMessage>(System.Text.Json.JsonSerializer.Serialize(original, JsonCasingConvention.Options), JsonCasingConvention.Options);

            AssertSameMembers(original, copy);
        }

        [Fact]
        public void SystemTextJson_StructuredPropertiesStayOutOfTheWire()
        {
            LogMessage log = FullySet();
            Assert.NotNull(log.StructuredProperties);

            string json = System.Text.Json.JsonSerializer.Serialize(log);

            Assert.DoesNotContain("tructuredProperties", json, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Newtonsoft_Default_WritesPascalReferenceAndCamelValueNames()
        {
            string json = JsonConvert.SerializeObject(FullySet(), new JsonSerializerSettings { ContractResolver = new DefaultContractResolver() });

            Assert.Equal(Expected(ValueNames, ReferenceNames, StructuredName), JsonNames(json));
        }

        [Fact]
        public void Newtonsoft_CamelCaseResolver_WritesAllCamelCaseNames()
        {
            string json = JsonConvert.SerializeObject(FullySet(), new JsonSerializerSettings { ContractResolver = new CamelCasePropertyNamesContractResolver() });

            Assert.Equal(Expected(ValueNames, CamelCasedReferenceNames, CamelCasedStructuredName), JsonNames(json));
        }

        [Fact]
        public void Newtonsoft_Default_RoundTrips()
        {
            LogMessage original = FullySet();

            LogMessage? copy = JsonConvert.DeserializeObject<LogMessage>(JsonConvert.SerializeObject(original));

            AssertSameMembers(original, copy);
        }

        [Fact]
        public void Newtonsoft_ReadsThePascalReferenceNames()
        {
            string json = "{\"id\":3,\"Message\":\"m\",\"MessageSource\":\"s\",\"LocalOperationName\":\"o\",\"messageType\":1,\"ExceptionType\":\"e\",\"StoreSlug\":\"x\"}";

            LogMessage? log = JsonConvert.DeserializeObject<LogMessage>(json);

            Assert.NotNull(log);
            Assert.Equal(3, log.id);
            Assert.Equal("m", log.Message);
            Assert.Equal("s", log.MessageSource);
            Assert.Equal("o", log.LocalOperationName);
            Assert.Equal(MessageType.Warning, log.messageType);
            Assert.Equal("e", log.ExceptionType);
            Assert.Equal("x", log.StoreSlug);
        }

        [Fact]
        public void Bson_DriverDefaults_WritePascalReferenceAndCamelValueNames()
        {
            BsonDocument document = ToBson(FullySet(), false);

            Assert.Equal(Expected(BsonValueNames, ReferenceNames, StructuredName), Sorted(document.Names));
        }

        [Fact]
        public void Bson_HybridConvention_WritesPascalReferenceAndCamelValueNames()
        {
            BsonDocument document = ToBson(FullySet(), true);

            Assert.Equal(Expected(BsonValueNames, ReferenceNames, StructuredName), Sorted(document.Names));
            Assert.StartsWith("boom", document["Message"].AsString, StringComparison.Ordinal);
        }

        [Fact]
        public void Bson_HybridConvention_DoesNotWriteTheOldLowercaseReferenceNames()
        {
            BsonDocument document = ToBson(FullySet(), true);

            Assert.False(document.Contains("message"));
            Assert.False(document.Contains("messageSource"));
            Assert.False(document.Contains("localOperationName"));
        }

        [Fact]
        public void Bson_HybridConvention_RoundTrips()
        {
            LogMessage original = FullySet();

            LogMessage copy = FromBson(ToBson(original, true), true);

            AssertSameMembers(original, copy);
        }
    }
}
