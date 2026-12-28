// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System.Collections.Generic;

namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// The gospel in Scripture's own words, King James Version (public domain): who Jesus is, that He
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
                "And the Word was made flesh, and dwelt among us, (and we beheld his glory, the glory as of the only begotten of the Father,) full of grace and truth."),
            new GospelVerse(
                "Christ died for our sins and rose again",
                new ScriptureReference(BibleBook.FirstCorinthians, 15, 3, 4),
                "For I delivered unto you first of all that which I also received, how that Christ died for our sins according to the scriptures; And that he was buried, and that he rose again the third day according to the scriptures:"),
            new GospelVerse(
                "Saved by grace through faith",
                new ScriptureReference(BibleBook.Ephesians, 2, 8, 9),
                "For by grace are ye saved through faith; and that not of yourselves: it is the gift of God: Not of works, lest any man should boast."),
            new GospelVerse(
                "Confess and believe",
                new ScriptureReference(BibleBook.Romans, 10, 9, 0),
                "That if thou shalt confess with thy mouth the Lord Jesus, and shalt believe in thine heart that God hath raised him from the dead, thou shalt be saved."),
            new GospelVerse(
                "The only way to the Father",
                new ScriptureReference(BibleBook.John, 14, 6, 0),
                "Jesus saith unto him, I am the way, the truth, and the life: no man cometh unto the Father, but by me.")
        };
    }
}
