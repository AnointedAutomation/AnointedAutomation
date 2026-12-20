// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Optimization.Logging;
using Xunit;

namespace AnointedAutomation.Logging.Tests
{
    public class LogPropsTests
    {
        [Fact]
        public void ImplicitTuple_OneItem_Packs()
        {
            LogProps properties = ("order", 42);
            LogMessage message = LogMessage.Info("received", properties);
            Assert.NotNull(message.StructuredProperties);
            Assert.Equal(42, Assert.Single(message.StructuredProperties).Value);
            Assert.True(message.StructuredProperties.ContainsKey("order"));
        }

        [Fact]
        public void Of_DuplicateKeys_LastValueWins()
        {
            LogProps properties = LogProps.Of(("key", 1), ("key", 2));
            LogMessage message = LogMessage.Info("updated", properties);
            Assert.NotNull(message.StructuredProperties);
            Assert.Equal(2, message.StructuredProperties["key"]);
        }

        [Fact]
        public void Of_ManyItems_SkipsEmptyKeysAndCopiesInput()
        {
            (string Key, object? Value)[] input = { ("a", 1), ("b", 2), ("c", 3), ("d", 4), ("e", 5), ("", 6), default };
            LogProps properties = LogProps.Of(input);
            input[0] = ("changed", 99);
            LogMessage message = LogMessage.Info("snapshot", properties);
            Assert.NotNull(message.StructuredProperties);
            Assert.Equal(new[] { "a", "b", "c", "d", "e" }, message.StructuredProperties.Keys);
        }

        [Fact]
        public void Of_ThreeItems_KeepsOrder()
        {
            LogProps properties = LogProps.Of(("z", 1), ("a", 2), ("m", 3));
            LogMessage message = LogMessage.Info("ordered", properties);
            Assert.NotNull(message.StructuredProperties);
            Assert.Equal(new[] { "z", "a", "m" }, message.StructuredProperties.Keys);
        }
    }
}
