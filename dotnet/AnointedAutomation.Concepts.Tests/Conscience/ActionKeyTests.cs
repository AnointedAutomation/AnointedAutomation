// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

using AnointedAutomation.Concepts.Conscience;
using Xunit;

namespace AnointedAutomation.Concepts.Tests
{
    /// <summary>
    /// Proves <see cref="ActionKey"/> names an action's content alone: the trait order does not matter,
    /// the id does not matter, and a different intent is a different key.
    /// </summary>
    public sealed class ActionKeyTests
    {
        /// <summary>Two actions that differ only in trait order have the same key, so the store never pays twice.</summary>
        [Fact]
        public void For_TraitOrderDoesNotMatter()
        {
            ConscienceAction left = ConscienceKit.Action(traits: new[] { "SpendsMoney", "WaitsPatiently" });
            ConscienceAction right = ConscienceKit.Action(traits: new[] { "WaitsPatiently", "SpendsMoney" });

            string key = ActionKey.For(left);

            Assert.Equal(key, ActionKey.For(right));
            Assert.Equal(64, key.Length);
        }

        /// <summary>A different intent is a different action, so it gets a different key.</summary>
        [Fact]
        public void For_DifferentIntent_DifferentKey()
        {
            ConscienceAction refundForTheCustomer = ConscienceKit.Action(intent: "Make the customer whole");
            ConscienceAction gainForTheCompany = ConscienceKit.Action(intent: "Avoid the chargeback");

            Assert.NotEqual(ActionKey.For(refundForTheCustomer), ActionKey.For(gainForTheCompany));
        }

        /// <summary>The id is not part of the key, so twoids on the same content share one judgment.</summary>
        [Fact]
        public void For_DifferentId_SameKey()
        {
            ConscienceAction first = ConscienceKit.Action(id: "action:1");
            ConscienceAction second = ConscienceKit.Action(id: "action:2");

            Assert.Equal(ActionKey.For(first), ActionKey.For(second));
        }

        /// <summary>An affect's direction is part of the key, so a direct and an indirect effect differ.</summary>
        [Fact]
        public void For_DifferentDirectness_DifferentKey()
        {
            Neighbor direct = new Neighbor(ConscienceKit.Agent("customer:1", "the customer"), "loses the fee", true);
            Neighbor indirect = new Neighbor(ConscienceKit.Agent("customer:1", "the customer"), "loses the fee", false);
            ConscienceAction left = ConscienceKit.Action(affects: new[] { direct });
            ConscienceAction right = ConscienceKit.Action(affects: new[] { indirect });

            Assert.NotEqual(ActionKey.For(left), ActionKey.For(right));
        }
    }
}
