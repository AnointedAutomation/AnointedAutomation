// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using AnointedAutomation.Concepts;
using Xunit;

namespace AnointedAutomation.Concepts.Tests.Virtues.Fruits
{
    /// <summary>
    /// The fruits of the Spirit as typed classes: the eight abstract fruits and their sealed leaves
    /// read their data from the virtue catalog, and love alone among the loves is a fruit.
    /// </summary>
    public class FruitOfTheSpiritTests
    {
        /// <summary>
        /// Proves Agape and SacrificialLove are fruits, both naming Love, while SelfSeekingLove and
        /// the Love base are not fruits (the interface is implemented explicitly, not on Love).
        /// </summary>
        [Fact]
        public void Agape_AndSacrificialLove_AreFruits_AndSelfSeekingLoveIsNot()
        {
            Assert.Equal(VirtueId.Love, ((IFruitOfTheSpirit)new Agape()).Fruit);
            Assert.Equal(VirtueId.Love, ((IFruitOfTheSpirit)new SacrificialLove()).Fruit);
            Assert.IsAssignableFrom<IFruitOfTheSpirit>(new Agape());
            Assert.IsAssignableFrom<IFruitOfTheSpirit>(new SacrificialLove());
            Assert.False(new SelfSeekingLove() is IFruitOfTheSpirit);
            Assert.False(typeof(IFruitOfTheSpirit).IsAssignableFrom(typeof(Love)));
        }

        /// <summary>
        /// Proves every sealed leaf is named after its VirtueId and returns exactly the Name,
        /// Restoration, Scripture and facet answers that VirtueCatalog.Concept gives for that id.
        /// </summary>
        [Fact]
        public void EveryLeaf_MatchesItsCataloguedVirtue()
        {
            DivineAttribute[] facets = { new LoveFacet(), new Mercy(), new Justice(), new Faithfulness() };
            List<FruitOfTheSpirit> leaves = Leaves();
            Assert.Equal(22, leaves.Count);

            foreach (FruitOfTheSpirit leaf in leaves)
            {
                VirtueId id = (VirtueId)Enum.Parse(typeof(VirtueId), leaf.GetType().Name);
                CataloguedVirtue concept = VirtueCatalog.Concept(id);
                Assert.Equal(concept.Name, leaf.Name);
                Assert.Equal(concept.Restoration, leaf.Restoration);
                Assert.Equal(concept.Scripture, leaf.Scripture);
                foreach (DivineAttribute facet in facets)
                {
                    Assert.Equal(concept.Upholds(facet), leaf.Upholds(facet));
                }
            }
        }

        /// <summary>
        /// Proves exactly eight abstract classes derive directly from FruitOfTheSpirit, each with at
        /// least one leaf that fixes Fruit to that fruit, and with Agape they cover ids 1 to 9 once
        /// each.
        /// </summary>
        [Fact]
        public void FruitClasses_AreEightAbstractFruitsAndAgape_ThatCoverIdsOneToNine()
        {
            Type[] abstractFruits = typeof(FruitOfTheSpirit).Assembly.GetTypes()
                .Where(type => type.IsAbstract && type.BaseType == typeof(FruitOfTheSpirit))
                .ToArray();
            Assert.Equal(8, abstractFruits.Length);

            List<VirtueId> ids = new List<VirtueId>();
            foreach (Type abstractFruit in abstractFruits)
            {
                Type[] leafTypes = typeof(FruitOfTheSpirit).Assembly.GetTypes()
                    .Where(type => !type.IsAbstract && type.BaseType == abstractFruit && type.GetConstructor(Type.EmptyTypes) != null)
                    .ToArray();
                Assert.NotEmpty(leafTypes);
                foreach (Type leafType in leafTypes)
                {
                    FruitOfTheSpirit leaf = ConceptInstances.Create<FruitOfTheSpirit>(leafType);
                    Assert.Equal(abstractFruit.Name, leaf.Fruit.ToString());
                    ids.Add(leaf.Fruit);
                }
            }

            ids.Add(((IFruitOfTheSpirit)new Agape()).Fruit);
            Assert.Equal(
                Enumerable.Range(1, 9).Select(number => (VirtueId)(uint)number).OrderBy(id => (uint)id),
                ids.Distinct().OrderBy(id => (uint)id));
        }

        private static List<FruitOfTheSpirit> Leaves()
        {
            Type baseType = typeof(FruitOfTheSpirit);
            return baseType.Assembly.GetTypes()
                .Where(type => !type.IsAbstract && type.IsSealed && baseType.IsAssignableFrom(type) && type.GetConstructor(Type.EmptyTypes) != null)
                .OrderBy(type => type.Name, StringComparer.Ordinal)
                .Select(type => ConceptInstances.Create<FruitOfTheSpirit>(type))
                .ToList();
        }
    }
}
