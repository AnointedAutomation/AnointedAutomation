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
            new[] { "The Word was made flesh", "John 1:14", "And the Word was made flesh, and dwelt among us, (and we beheld his glory, the glory as of the only begotten of the Father,) full of grace and truth." },
            new[] { "Christ died for our sins and rose again", "1 Corinthians 15:3-4", "For I delivered unto you first of all that which I also received, how that Christ died for our sins according to the scriptures; And that he was buried, and that he rose again the third day according to the scriptures:" },
            new[] { "Saved by grace through faith", "Ephesians 2:8-9", "For by grace are ye saved through faith; and that not of yourselves: it is the gift of God: Not of works, lest any man should boast." },
            new[] { "Confess and believe", "Romans 10:9", "That if thou shalt confess with thy mouth the Lord Jesus, and shalt believe in thine heart that God hath raised him from the dead, thou shalt be saved." },
            new[] { "The only way to the Father", "John 14:6", "Jesus saith unto him, I am the way, the truth, and the life: no man cometh unto the Father, but by me." },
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
        public void Verses_MatchTheApprovedKjvTextExactly()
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
