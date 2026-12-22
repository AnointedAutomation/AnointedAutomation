// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Optimization;
using AnointedAutomation.Logging;
using MongoDB.Bson;
using Xunit;

#if AA_OPTIMIZATION
namespace AnointedAutomation.Optimization.Tests
#else
namespace AnointedAutomation.Repository.Mongo.Tests
#endif
{
#if AA_OPTIMIZATION
    public partial class BsonMapTests
#else
    public partial class BsonValueExtensionsTests
#endif
    {
        /// <summary>
        /// Proves GetLongOr logs a Warning and uses the fallback for a Decimal128 outside the decimal range, the
        /// behaviour the Repository.Mongo suite pinned.
        /// </summary>
        [Fact]
        public void GetLongOr_Decimal128OutsideTheDecimalRange_LogsAWarningAndUsesTheFallback()
        {
            BsonDocument doc = new BsonDocument { { "huge", Decimal128.Parse("1E+100") } };

            using (LogStoreCapture logs = LogStoreCapture.Start())
            {
                Assert.Equal(5L, doc.GetLongOr("huge", 5L));

                LogMessage log = Assert.Single(logs.OfLevel(MessageType.Warning));
                Assert.Equal(typeof(OverflowException).FullName, log.ExceptionType);
            }
        }
    }
}
