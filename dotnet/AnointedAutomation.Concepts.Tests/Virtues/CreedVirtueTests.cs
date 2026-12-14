// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System.Text.Json;
using AnointedAutomation.Concepts;
using Xunit;

namespace AnointedAutomation.Concepts.Tests.Virtues
{
    public class CreedVirtueTests
    {
        [Fact]
        public void Json_ContainsTheWholeVirtueCatalog()
        {
            string json = Creed.ToJson();
            using (JsonDocument document = JsonDocument.Parse(json))
            {
                JsonElement virtues = document.RootElement.GetProperty("virtueCatalog");
                Assert.Equal(VirtueCatalog.All.Count, virtues.GetArrayLength());
                int index = 0;
                foreach (VirtueEntry entry in VirtueCatalog.All)
                {
                    JsonElement item = virtues[index];
                    Assert.Equal((uint)entry.Id, item.GetProperty("id").GetUInt32());
                    Assert.Equal(entry.Name, item.GetProperty("name").GetString());
                    Assert.Equal(entry.Category.ToString(), item.GetProperty("category").GetString());
                    Assert.Equal(entry.GreekTerm, item.GetProperty("greek").GetString());
                    Assert.Equal(entry.HebrewTerm, item.GetProperty("hebrew").GetString());
                    Assert.Equal(entry.Note, item.GetProperty("note").GetString());
                    Assert.Equal(entry.References.Count, item.GetProperty("scripture").GetArrayLength());
                    index++;
                }
            }
        }

        [Fact]
        public void Prompt_ContainsTheVirtuesTableWithEveryRow()
        {
            string prompt = Creed.ToPrompt();

            Assert.Contains("## Virtues", prompt);
            foreach (VirtueEntry entry in VirtueCatalog.All)
            {
                Assert.Contains("| " + entry.Name + " | ", prompt);
            }
        }

        [Fact]
        public void JsonAndPrompt_AreDeterministic()
        {
            Assert.Equal(Creed.ToJson(), Creed.ToJson());
            Assert.Equal(Creed.ToPrompt(), Creed.ToPrompt());
        }

        [Fact]
        public void VirtueOutput_HasNoLongDashes()
        {
            string all = Creed.ToJson() + Creed.ToPrompt();

            Assert.DoesNotContain("\u2014", all);
            Assert.DoesNotContain("\u2013", all);
        }
    }
}
