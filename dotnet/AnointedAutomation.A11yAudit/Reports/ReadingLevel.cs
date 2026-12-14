// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// Counts syllables and scores a piece of text on the Flesch-Kincaid grade, so a test can prove the report text
    /// stays at about grade 8 and a later edit cannot push it back to jargon. The count is the common short formula and
    /// is documented here in full, because the whole point is that two runs of the same text give the same grade.
    /// </summary>
    internal static class ReadingLevel
    {
        /// <summary>Counts one value with one vowel group.</summary>
        private const double WordsPerSentenceWeight = 0.39;

        /// <summary>Counts one value with the syllables per word.</summary>
        private const double SyllablesPerWordWeight = 11.8;

        /// <summary>The constant that places the grade against the school years.</summary>
        private const double Constant = 15.59;

        /// <summary>
        /// Counts the syllables of one word: every group of <c>a e i o u y</c> counts as one, then one is taken away when
        /// the word ends in a silent <c>e</c> (but not in <c>le</c>, which is spoken) and more than one group was found.
        /// Every word counts at least one syllable, so <c>24</c> counts 1.
        /// </summary>
        /// <param name="word">The word to count. Not null or blank.</param>
        /// <returns>The syllable count, at least 1.</returns>
        /// <exception cref="ArgumentException">The word is null or blank.</exception>
        internal static int CountSyllables(string word)
        {
            if (string.IsNullOrWhiteSpace(word))
            {
                throw new ArgumentException("A syllable count needs a word.", nameof(word));
            }

            string lower = word.ToLowerInvariant();
            int groups = 0;
            bool inGroup = false;
            for (int i = 0; i < lower.Length; i++)
            {
                if (IsVowel(lower[i]))
                {
                    if (!inGroup)
                    {
                        groups++;
                        inGroup = true;
                    }
                }
                else
                {
                    inGroup = false;
                }
            }

            if (groups > 1 && lower.EndsWith("e", StringComparison.Ordinal) && !lower.EndsWith("le", StringComparison.Ordinal))
            {
                groups--;
            }

            return groups < 1 ? 1 : groups;
        }

        /// <summary>
        /// Scores text on the Flesch-Kincaid grade:
        /// <c>0.39 x (words / sentences) + 11.8 x (syllables / words) - 15.59</c>.
        /// </summary>
        /// <param name="text">The text to score. Not null; blank scores 0.</param>
        /// <returns>The grade, where 8 means about the eighth school year.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        internal static double FleschKincaidGrade(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            int words = CountWords(text);
            if (words == 0)
            {
                return 0;
            }

            int sentences = CountSentences(text);
            int syllables = 0;
            foreach (string word in SplitWords(text))
            {
                syllables += CountSyllables(word);
            }

            double averageWordsPerSentence = (double)words / sentences;
            double averageSyllablesPerWord = (double)syllables / words;
            return (WordsPerSentenceWeight * averageWordsPerSentence)
                + (SyllablesPerWordWeight * averageSyllablesPerWord)
                - Constant;
        }

        /// <summary>Counts the words of a text, where a word is a run of letters or digits.</summary>
        /// <param name="text">The text to read. Not null.</param>
        /// <returns>The word count; 0 for blank text.</returns>
        internal static int CountWords(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            int count = 0;
            bool inWord = false;
            for (int i = 0; i < text.Length; i++)
            {
                if (char.IsLetterOrDigit(text[i]))
                {
                    if (!inWord)
                    {
                        count++;
                        inWord = true;
                    }
                }
                else
                {
                    inWord = false;
                }
            }

            return count;
        }

        /// <summary>Counts the sentences of a text, where each <c>.</c>, <c>!</c> or <c>?</c> ends one.</summary>
        /// <param name="text">The text to read. Not null.</param>
        /// <returns>The sentence count, at least 1 when the text has words.</returns>
        private static int CountSentences(string text)
        {
            int count = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '.' || c == '!' || c == '?')
                {
                    count++;
                }
            }

            return count < 1 ? 1 : count;
        }

        /// <summary>Splits the words of a text on every character that is not a letter or a digit.</summary>
        /// <param name="text">The text to split. Not null.</param>
        /// <returns>One entry per word, punctuation dropped.</returns>
        private static string[] SplitWords(string text)
        {
            string[] parts = text.Split(new char[]
            {
                ' ', '\t', '\r', '\n', ',', ';', ':', '.', '!', '?', '(', ')', '[', ']', '"', '\'', '/', '-', '—'
            }, StringSplitOptions.RemoveEmptyEntries);

            int kept = 0;
            string[] words = new string[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                if (CountWords(parts[i]) > 0)
                {
                    words[kept] = parts[i];
                    kept++;
                }
            }

            string[] result = new string[kept];
            Array.Copy(words, result, kept);
            return result;
        }

        /// <summary>Tells whether a character is a vowel for the count, including <c>y</c>.</summary>
        /// <param name="c">The character.</param>
        /// <returns>True for <c>a</c>, <c>e</c>, <c>i</c>, <c>o</c>, <c>u</c> and <c>y</c> in either case.</returns>
        private static bool IsVowel(char c)
        {
            char lower = char.ToLowerInvariant(c);
            return lower == 'a' || lower == 'e' || lower == 'i' || lower == 'o' || lower == 'u' || lower == 'y';
        }
    }
}
