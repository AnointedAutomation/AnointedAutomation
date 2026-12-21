// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Runtime.Serialization;
using AnointedAutomation.Serialization.Newtonsoft;
using Newtonsoft.Json;
using Xunit;

namespace AnointedAutomation.Serialization.Tests
{
    public enum Status
    {
        Unknown = 0,

        [EnumMember(Value = "in-progress")]
        InProgress = 1,

        [EnumMember(Value = "done/ok")]
        Done = 2,

        Pending = 3,
    }

    public class EnumHolder
    {
        [JsonProperty(Order = 1)]
        [JsonConverter(typeof(TolerantEnumConverter))]
        public Status? Maybe { get; set; }

        [JsonProperty(Order = 0)]
        [JsonConverter(typeof(TolerantEnumConverter))]
        public Status Plain { get; set; }
    }

    public class BoolHolder
    {
        [JsonConverter(typeof(StringOrBoolConverter))]
        public bool? Flag { get; set; }
    }

    public class DateHolder
    {
        [JsonConverter(typeof(DateFormatConverter), "yyyy-MM-dd")]
        public DateTime? Expires { get; set; }
    }

    public class ErrorHolder
    {
        [JsonProperty(Order = 0)]
        [JsonConverter(typeof(NullOnErrorConverter))]
        public DateTimeOffset? At { get; set; }

        [JsonProperty(Order = 2)]
        [JsonConverter(typeof(NullOnErrorConverter))]
        public int? Number { get; set; }

        [JsonProperty(Order = 3)]
        [JsonConverter(typeof(NullOnErrorConverter))]
        public string? Text { get; set; }

        [JsonProperty(Order = 1)]
        [JsonConverter(typeof(NullOnErrorConverter))]
        public DateTime? When { get; set; }
    }

    public class NewtonsoftConverterTests
    {

        [Fact]
        public void DateFormat_WritesFormat()
        {
            Assert.Equal("{\"Expires\":\"2026-02-03\"}", JsonConvert.SerializeObject(new DateHolder { Expires = new DateTime(2026, 2, 3, 4, 5, 6, DateTimeKind.Unspecified) }));
            DateHolder? read = JsonConvert.DeserializeObject<DateHolder>("{\"Expires\":\"2026-02-03\"}");
            Assert.NotNull(read);
            Assert.Equal(new DateTime(2026, 2, 3, 0, 0, 0, DateTimeKind.Unspecified), read.Expires);
        }
        [Theory]
        [InlineData("\"in-progress\"", Status.InProgress, Status.InProgress)]
        [InlineData("\"done/ok\"", Status.Done, Status.Done)]
        [InlineData("\"Pending\"", Status.Pending, Status.Pending)]
        [InlineData("\"pending\"", Status.Pending, Status.Pending)]
        [InlineData("2", Status.Done, Status.Done)]
        public void Enum_ReadsKnownValues(string wire, Status plain, Status maybe)
        {
            EnumHolder? h = JsonConvert.DeserializeObject<EnumHolder>("{\"Plain\":" + wire + ",\"Maybe\":" + wire + "}");
            Assert.NotNull(h);
            Assert.Equal(plain, h.Plain);
            Assert.Equal(maybe, h.Maybe);
        }

        [Theory]
        [InlineData("\"brand-new\"")]
        [InlineData("\"IN-PROGRESS\"")]
        [InlineData("\"\"")]
        [InlineData("null")]
        [InlineData("99")]
        [InlineData("true")]
        [InlineData("\"5\"")]
        public void Enum_UnknownIsDefaultOrNull(string wire)
        {
            EnumHolder? h = JsonConvert.DeserializeObject<EnumHolder>("{\"Plain\":" + wire + ",\"Maybe\":" + wire + "}");
            Assert.NotNull(h);
            Assert.Equal(Status.Unknown, h.Plain);
            Assert.Null(h.Maybe);
        }

        [Fact]
        public void Enum_WritesMemberValueOrName()
        {
            Assert.Equal("{\"Plain\":\"in-progress\",\"Maybe\":null}", JsonConvert.SerializeObject(new EnumHolder { Plain = Status.InProgress }));
            Assert.Equal("{\"Plain\":\"Pending\",\"Maybe\":\"done/ok\"}", JsonConvert.SerializeObject(new EnumHolder { Plain = Status.Pending, Maybe = Status.Done }));
            Assert.Equal("in-progress", TolerantEnumConverter.ToWire(Status.InProgress));
            Assert.Equal(Status.Done, TolerantEnumConverter.Parse<Status>("done/ok"));
            Assert.Null(TolerantEnumConverter.Parse<Status>("nope"));
            Assert.Null(TolerantEnumConverter.Parse<Status>(null));
            Assert.True(new TolerantEnumConverter().CanConvert(typeof(Status?)));
            Assert.False(new TolerantEnumConverter().CanConvert(typeof(int)));
        }

        [Fact]
        public void NullOnError_LogsEachDroppedValueWithItsPath_ButNotShopifyZeroDates()
        {
            System.Collections.Generic.List<AnointedAutomation.Optimization.Logging.LogMessage> seen = new System.Collections.Generic.List<AnointedAutomation.Optimization.Logging.LogMessage>();
            AnointedAutomation.Optimization.Logging.LogMessage.LogAddedEventHandler handler = (sender, e) =>
            {
                if (e.Log.Message != null && e.Log.Message.StartsWith("NullOnErrorConverter:", StringComparison.Ordinal))
                {
                    lock (seen)
                    {
                        seen.Add(e.Log);
                    }
                }
            };
            AnointedAutomation.Optimization.Logging.LogMessage.LogAdded += handler;
            try
            {
                JsonConvert.DeserializeObject<ErrorHolder>("{\"At\":\"0000-12-31T18:09:24-05:50\",\"Number\":\"xyz-dropped\",\"Text\":\"ok\"}");

                AnointedAutomation.Optimization.Logging.LogMessage only = Assert.Single(seen, l => l.Message != null && l.Message.Contains("'Number'", StringComparison.Ordinal));
                Assert.Equal(AnointedAutomation.Optimization.Logging.MessageType.Warning, only.messageType);
                Assert.Contains("Int32 at path 'Number'", only.Message);
                Assert.DoesNotContain(seen, l => l.Message != null && l.Message.Contains("'At'", StringComparison.Ordinal));
            }
            finally
            {
                AnointedAutomation.Optimization.Logging.LogMessage.LogAdded -= handler;
            }
        }

        [Fact]
        public void NullOnError_SwallowsBadValues_AndInvalidShopifyDates()
        {
            ErrorHolder? h = JsonConvert.DeserializeObject<ErrorHolder>(
                "{\"At\":\"0000-12-31T18:09:24-05:50\",\"When\":\"0000-01-01T00:00:00Z\",\"Number\":\"abc\",\"Text\":\"ok\"}");
            Assert.NotNull(h);
            Assert.Null(h.At);
            Assert.Null(h.When);
            Assert.Null(h.Number);
            Assert.Equal("ok", h.Text);

            ErrorHolder? good = JsonConvert.DeserializeObject<ErrorHolder>("{\"At\":\"2026-01-01T00:00:00+00:00\",\"Number\":4}");
            Assert.NotNull(good);
            Assert.Equal(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), good.At);
            Assert.Equal(4, good.Number);
            Assert.False(new NullOnErrorConverter().CanWrite);
        }

        [Theory]
        [InlineData("true", true)]
        [InlineData("false", false)]
        [InlineData("\"true\"", true)]
        [InlineData("\" FALSE \"", false)]
        [InlineData("\"yes\"", null)]
        [InlineData("\"\"", null)]
        [InlineData("null", null)]
        public void StringOrBool_Reads(string wire, bool? expected)
        {
            BoolHolder? holder = JsonConvert.DeserializeObject<BoolHolder>("{\"Flag\":" + wire + "}");
            Assert.NotNull(holder);
            Assert.Equal(expected, holder.Flag);
        }

        [Fact]
        public void StringOrBool_RejectsNumbers_AndWritesBool()
        {
            Assert.Throws<JsonSerializationException>(() => JsonConvert.DeserializeObject<BoolHolder>("{\"Flag\":1}"));
            Assert.Equal("{\"Flag\":true}", JsonConvert.SerializeObject(new BoolHolder { Flag = true }));
            Assert.Equal("{\"Flag\":null}", JsonConvert.SerializeObject(new BoolHolder()));
        }
    }
}
