// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System.Collections.Generic;
using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests
{
    public class GospelTests
    {
        private static readonly string[][] Approved =
        {
            new[] { "The Word was made flesh", "John 1:14", "And the Word became flesh, and dwelt among us, and we saw His glory, glory as of the only begotten from the Father, full of grace and truth." },
            new[] { "Christ died for our sins and rose again", "1 Corinthians 15:3-4", "For I delivered to you as of first importance what I also received, that Christ died for our sins according to the Scriptures, and that He was buried, and that He was raised on the third day according to the Scriptures," },
            new[] { "Saved by grace through faith", "Ephesians 2:8-9", "For by grace you have been saved through faith; and that not of yourselves, it is the gift of God; not as a result of works, so that no one may boast." },
            new[] { "Confess and believe", "Romans 10:9", "that if you confess with your mouth Jesus as Lord, and believe in your heart that God raised Him from the dead, you will be saved;" },
            new[] { "The only way to the Father", "John 14:6", "Jesus said to him, “I am the way, and the truth, and the life; no one comes to the Father but through Me.”" },
        };

        [Fact]
        public void Json_HasGospelAfterGod()
        {
            using (System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse(Creed.ToJson()))
            {
                List<string> names = new List<string>();
                foreach (System.Text.Json.JsonProperty property in document.RootElement.EnumerateObject())
                {
                    names.Add(property.Name);
                }

                Assert.Equal(names.IndexOf("god") + 1, names.IndexOf("gospel"));
                System.Text.Json.JsonElement gospel = document.RootElement.GetProperty("gospel");
                Assert.Equal(Approved.Length, gospel.GetArrayLength());
                for (int i = 0; i < Approved.Length; i++)
                {
                    System.Text.Json.JsonElement verse = gospel[i];
                    Assert.Equal(Approved[i][0], verse.GetProperty("heading").GetString());
                    Assert.Equal(Approved[i][1], verse.GetProperty("reference").GetString());
                    Assert.Equal(Approved[i][2], verse.GetProperty("text").GetString());
                }
            }
        }

        [Fact]
        public void Prompt_HasGospelAfterGodAndBeforeLove()
        {
            string prompt = Creed.ToPrompt();
            int god = prompt.IndexOf("\n## God\n", System.StringComparison.Ordinal);
            int gospel = prompt.IndexOf("\n## The gospel\n", System.StringComparison.Ordinal);
            int love = prompt.IndexOf("\n## Love\n", System.StringComparison.Ordinal);

            Assert.True(god >= 0);
            Assert.True(gospel > god);
            Assert.True(love > gospel);
            string section = prompt.Substring(gospel, love - gospel);
            foreach (string[] verse in Approved)
            {
                Assert.Contains("- **" + verse[0] + "** (" + verse[1] + "): " + verse[2] + "\n", section);
            }
        }

        [Fact]
        public void Verses_MatchTheApprovedNasb1995TextExactly()
        {
            Assert.Equal(Approved.Length, Gospel.Verses.Count);
            for (int i = 0; i < Approved.Length; i++)
            {
                Assert.Equal(Approved[i][0], Gospel.Verses[i].Heading);
                Assert.Equal(Approved[i][1], Gospel.Verses[i].Reference.ToString());
                Assert.Equal(Approved[i][2], Gospel.Verses[i].Text);
            }
        }
    }
}
