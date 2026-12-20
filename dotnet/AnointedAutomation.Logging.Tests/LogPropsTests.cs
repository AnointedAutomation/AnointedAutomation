// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Optimization.Logging;
using Xunit;

namespace AnointedAutomation.Logging.Tests
{
    /// <summary>
    /// Tests for <see cref="LogProps"/>.
    /// </summary>
    public class LogPropsTests
    {
        [Fact]
        /// <summary>
        /// Verifies that a default LogProps value has no items.
        /// </summary>
        public void Default_HasNoItems()
        {
            LogProps props = default;

            Assert.Empty(props.Items);
        }

        [Fact]
        /// <summary>
        /// Verifies that one tuple converts implicitly to a one-item LogProps value.
        /// </summary>
        public void ImplicitTuple_OneItem_Packs()
        {
            LogProps props = ("orderId", 42);

            (string Key, object? Value)[] items = props.Items;

            (string Key, object? Value) item = Assert.Single(items);
            Assert.Equal("orderId", item.Key);
            Assert.Equal(42, item.Value);
        }

        [Fact]
        /// <summary>
        /// Verifies that LogProps.Of keeps every property in call order.
        /// </summary>
        public void Of_ThreeItems_KeepsOrder()
        {
            LogProps props = LogProps.Of(("first", 1), ("second", 2), ("third", 3));

            (string Key, object? Value)[] items = props.Items;

            Assert.Equal(3, items.Length);
            Assert.Equal("first", items[0].Key);
            Assert.Equal("second", items[1].Key);
            Assert.Equal("third", items[2].Key);
        }
    }
}
