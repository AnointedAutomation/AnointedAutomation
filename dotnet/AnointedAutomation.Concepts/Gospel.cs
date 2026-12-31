// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System.Collections.Generic;

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// The gospel in Scripture's own words, New American Standard Bible, 1995 edition (NASB 1995): who Jesus is, that He
    /// died for our sins and rose again, and how a person is saved. <see cref="Creed"/> states it right
    /// after God. Adding, removing or changing a verse needs an owner decision.
    /// </summary>
    public static class Gospel
    {
        /// <summary>
        /// The gospel verses, in order.
        /// </summary>
        public static readonly IReadOnlyList<GospelVerse> Verses = new[]
        {
            new GospelVerse(
                "The Word was made flesh",
                new ScriptureReference(BibleBook.John, 1, 14, 0),
                "And the Word became flesh, and dwelt among us, and we saw His glory, glory as of the only begotten from the Father, full of grace and truth."),
            new GospelVerse(
                "Christ died for our sins and rose again",
                new ScriptureReference(BibleBook.FirstCorinthians, 15, 3, 4),
                "For I delivered to you as of first importance what I also received, that Christ died for our sins according to the Scriptures, and that He was buried, and that He was raised on the third day according to the Scriptures,"),
            new GospelVerse(
                "Saved by grace through faith",
                new ScriptureReference(BibleBook.Ephesians, 2, 8, 9),
                "For by grace you have been saved through faith; and that not of yourselves, it is the gift of God; not as a result of works, so that no one may boast."),
            new GospelVerse(
                "Confess and believe",
                new ScriptureReference(BibleBook.Romans, 10, 9, 0),
                "that if you confess with your mouth Jesus as Lord, and believe in your heart that God raised Him from the dead, you will be saved;"),
            new GospelVerse(
                "The only way to the Father",
                new ScriptureReference(BibleBook.John, 14, 6, 0),
                "Jesus said to him, “I am the way, and the truth, and the life; no one comes to the Father but through Me.”")
        };
    }
}
