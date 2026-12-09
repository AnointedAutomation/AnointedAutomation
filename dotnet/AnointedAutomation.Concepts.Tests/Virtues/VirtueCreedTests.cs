// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Text.Json;
using AnointedAutomation.Concepts;
using Xunit;

namespace AnointedAutomation.Concepts.Tests.Virtues
{
    public class VirtueCreedTests
    {
        /// <summary>
        /// Proves the creed JSON carries every catalogued virtue with its category, Scripture and terms.
        /// </summary>
        [Fact]
        public void Json_IncludesTheWholeVirtueCatalog()
        {
            // Arrange
            string json = Creed.ToJson();

            // Act
            using (JsonDocument document = JsonDocument.Parse(json))
            {
                JsonElement virtues = document.RootElement.GetProperty("virtues");

                // Assert
                Assert.Equal(VirtueCatalog.All.Count, virtues.GetArrayLength());
                int index = 0;
                foreach (VirtueEntry entry in VirtueCatalog.All)
                {
                    JsonElement written = virtues[index];
                    Assert.Equal((uint)entry.Id, written.GetProperty("id").GetUInt32());
                    Assert.Equal(entry.Name, written.GetProperty("name").GetString());
                    Assert.Equal(entry.Category.ToString(), written.GetProperty("category").GetString());
                    Assert.Equal(entry.Scripture, written.GetProperty("scripture").GetString());
                    Assert.Equal(entry.Greek, written.GetProperty("greek").GetString());
                    Assert.Equal(entry.Hebrew, written.GetProperty("hebrew").GetString());
                    index++;
                }
            }
        }

        /// <summary>
        /// Proves the creed prompt renders a row for every catalogued virtue, so an AI sees the whole catalogue.
        /// </summary>
        [Fact]
        public void Prompt_IncludesEveryVirtueRow()
        {
            // Arrange
            string prompt = Creed.ToPrompt();

            // Act and Assert
            Assert.Contains("## Virtue catalog", prompt, System.StringComparison.Ordinal);
            foreach (VirtueEntry entry in VirtueCatalog.All)
            {
                Assert.Contains("| " + entry.Name + " | " + entry.Category + " | " + entry.Scripture + " | ", prompt, System.StringComparison.Ordinal);
            }
        }

        /// <summary>
        /// Proves the widened creed stays deterministic and free of long dashes.
        /// </summary>
        [Fact]
        public void Output_StaysDeterministic_AndHasNoLongDashes()
        {
            // Act
            string first = Creed.ToJson() + Creed.ToPrompt();
            string second = Creed.ToJson() + Creed.ToPrompt();

            // Assert
            Assert.Equal(first, second);
            Assert.DoesNotContain("\u2014", first);
            Assert.DoesNotContain("\u2013", first);
        }
    }
}
