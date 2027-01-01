// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System.Collections.Generic;
using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests
{
    public class CreedTests
    {

        [Fact]
        public void JsonAndPrompt_ContainEveryAttribute()
        {
            string json = Creed.ToJson();
            string prompt = Creed.ToPrompt();
            List<System.Type> types = ConcreteTypes(typeof(DivineAttribute));

            Assert.Equal(types.Count, Creed.Attributes().Count);
            foreach (System.Type type in types)
            {
                DivineAttribute attribute = ConceptInstances.Create<DivineAttribute>(type);
                Assert.Contains("\"" + attribute.Name + "\"", json);
                Assert.Contains(attribute.Name, prompt);
            }
        }

        [Fact]
        public void Json_ContainsEveryMoralConcept()
        {
            string json = Creed.ToJson();
            List<System.Type> types = ConcreteTypes(typeof(MoralConcept));

            Assert.True(Creed.MoralConcepts().Count > 100);
            Assert.Equal(types.Count + VirtueCatalog.All.Count - 1, Creed.MoralConcepts().Count);
            foreach (System.Type type in types)
            {
                MoralConcept concept = ConceptInstances.Create<MoralConcept>(type);
                Assert.Contains("\"name\": \"" + concept.Name + "\"", json);
                Assert.Contains("\"scripture\": \"" + concept.Scripture + "\"", json);
            }
        }

        [Fact]
        public void Json_IsDeterministicAndValid()
        {
            string first = Creed.ToJson();
            string second = Creed.ToJson();

            Assert.Equal(first, second);
            using (System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse(first))
            {
                System.Text.Json.JsonElement god = document.RootElement.GetProperty("god");
                Assert.Equal(3, god.GetProperty("persons").GetArrayLength());
                Assert.True(god.GetProperty("oneEssence").GetBoolean());
                Assert.True(god.GetProperty("personsDistinct").GetBoolean());
                Assert.Equal(Love.MaxCompleteness, document.RootElement.GetProperty("love").GetProperty("properties").GetArrayLength());
                Assert.Equal(Creed.DecisionRules.Count, document.RootElement.GetProperty("decisionRules").GetArrayLength());
            }
        }

        [Fact]
        public void KindOf_ClassifiesConcepts()
        {
            Assert.Equal("virtue", Creed.KindOf(VirtueCatalog.Concept(VirtueId.Compassion)));
            Assert.Equal("sin", Creed.KindOf(new Idolatry()));
            Assert.Equal("mystery", Creed.KindOf(new Incarnation()));
            Assert.Throws<System.ArgumentNullException>(() => { Creed.KindOf(NullArgument.Of<MoralConcept>()); });
        }

        [Fact]
        public void Output_HasNoLongDashes()
        {
            string all = Creed.ToJson() + Creed.ToPrompt();

            Assert.DoesNotContain("\u2014", all);
            Assert.DoesNotContain("\u2013", all);
        }

        [Fact]
        public void Prompt_ContainsEveryMoralConceptRow()
        {
            string prompt = Creed.ToPrompt();

            foreach (MoralConcept concept in Creed.MoralConcepts())
            {
                Assert.Contains("| " + concept.Name + " | ", prompt);
            }
        }

        [Fact]
        public void Prompt_IsDeterministic_AndNamesTheTrinityAndGate()
        {
            string prompt = Creed.ToPrompt();

            Assert.Equal(prompt, Creed.ToPrompt());
            Assert.Contains("the Father", prompt);
            Assert.Contains("the Son, the Word", prompt);
            Assert.Contains("the Holy Spirit", prompt);
            Assert.Contains("Deuteronomy 30:19", prompt);
            Assert.Contains("condilectio", prompt);
        }
        private static List<System.Type> ConcreteTypes(System.Type baseType)
        {
            List<System.Type> types = new List<System.Type>();
            foreach (System.Type type in baseType.Assembly.GetTypes())
            {
                if (!type.IsAbstract && baseType.IsAssignableFrom(type) && type.GetConstructor(System.Type.EmptyTypes) != null)
                {
                    // The concrete fruit leaves mirror catalog entries, which the creed lists once.
                    if (typeof(FruitOfTheSpirit).IsAssignableFrom(type))
                    {
                        continue;
                    }

                    types.Add(type);
                }
            }

            return types;
        }
    }
}
