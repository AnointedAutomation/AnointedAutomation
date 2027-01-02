// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from the Anointed API (Tests/Services/Setup/LenientStringSerializerTests.cs).

using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Attributes;
using Xunit;


namespace LenientStringProbe
{
    public sealed class ImageHashEntryProbe
    {
        [BsonSerializer(typeof(AnointedAutomation.Repository.Mongo.Bson.LenientStringSerializer))]
        public string? ProductId { get; set; }
    }
}
