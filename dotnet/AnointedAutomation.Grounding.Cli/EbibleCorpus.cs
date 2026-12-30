// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using AnointedAutomation.Concepts;
using AnointedAutomation.Concepts.ScriptureGrounding;

namespace AnointedAutomation.Grounding.Cli
{
    /// <summary>
    /// A local eBible verse-per-line corpus. It reads only files inside the corpus root.
    /// </summary>
    internal sealed class EbibleCorpus : IScriptureCorpus
    {
        private static readonly Dictionary<string, BibleBook> BookCodes = new Dictionary<string, BibleBook>(StringComparer.Ordinal)
        {
            ["GEN"] = BibleBook.Genesis, ["EXO"] = BibleBook.Exodus, ["LEV"] = BibleBook.Leviticus, ["NUM"] = BibleBook.Numbers,
            ["DEU"] = BibleBook.Deuteronomy, ["JOS"] = BibleBook.Joshua, ["JDG"] = BibleBook.Judges, ["RUT"] = BibleBook.Ruth,
            ["1SA"] = BibleBook.FirstSamuel, ["2SA"] = BibleBook.SecondSamuel, ["1KI"] = BibleBook.FirstKings, ["2KI"] = BibleBook.SecondKings,
            ["1CH"] = BibleBook.FirstChronicles, ["2CH"] = BibleBook.SecondChronicles, ["EZR"] = BibleBook.Ezra, ["NEH"] = BibleBook.Nehemiah,
            ["EST"] = BibleBook.Esther, ["JOB"] = BibleBook.Job, ["PSA"] = BibleBook.Psalms, ["PRO"] = BibleBook.Proverbs,
            ["ECC"] = BibleBook.Ecclesiastes, ["SNG"] = BibleBook.SongOfSolomon, ["ISA"] = BibleBook.Isaiah, ["JER"] = BibleBook.Jeremiah,
            ["LAM"] = BibleBook.Lamentations, ["EZK"] = BibleBook.Ezekiel, ["DAN"] = BibleBook.Daniel, ["HOS"] = BibleBook.Hosea,
            ["JOL"] = BibleBook.Joel, ["AMO"] = BibleBook.Amos, ["OBA"] = BibleBook.Obadiah, ["JON"] = BibleBook.Jonah,
            ["MIC"] = BibleBook.Micah, ["NAM"] = BibleBook.Nahum, ["HAB"] = BibleBook.Habakkuk, ["ZEP"] = BibleBook.Zephaniah,
            ["HAG"] = BibleBook.Haggai, ["ZEC"] = BibleBook.Zechariah, ["MAL"] = BibleBook.Malachi, ["MAT"] = BibleBook.Matthew,
            ["MRK"] = BibleBook.Mark, ["LUK"] = BibleBook.Luke, ["JHN"] = BibleBook.John, ["JOH"] = BibleBook.John,
            ["ACT"] = BibleBook.Acts, ["ROM"] = BibleBook.Romans, ["1CO"] = BibleBook.FirstCorinthians, ["2CO"] = BibleBook.SecondCorinthians,
            ["GAL"] = BibleBook.Galatians, ["EPH"] = BibleBook.Ephesians, ["PHP"] = BibleBook.Philippians, ["COL"] = BibleBook.Colossians,
            ["1TH"] = BibleBook.FirstThessalonians, ["2TH"] = BibleBook.SecondThessalonians, ["1TI"] = BibleBook.FirstTimothy, ["2TI"] = BibleBook.SecondTimothy,
            ["TIT"] = BibleBook.Titus, ["PHM"] = BibleBook.Philemon, ["HEB"] = BibleBook.Hebrews, ["JAS"] = BibleBook.James,
            ["1PE"] = BibleBook.FirstPeter, ["2PE"] = BibleBook.SecondPeter, ["1JN"] = BibleBook.FirstJohn, ["2JN"] = BibleBook.SecondJohn,
            ["3JN"] = BibleBook.ThirdJohn, ["JUD"] = BibleBook.Jude, ["REV"] = BibleBook.Revelation,
        };

        private readonly CorpusEdition edition;
        private readonly string rootFullPath;

        private EbibleCorpus(string rootFullPath, CorpusEdition edition)
        {
            this.rootFullPath = rootFullPath;
            this.edition = edition;
        }

        /// <inheritdoc />
        public CorpusEdition? FindEdition(string code)
        {
            if (string.Equals(edition.Code, code, StringComparison.Ordinal))
            {
                return edition;
            }

            return null;
        }

        /// <inheritdoc />
        public IReadOnlyList<CorpusVerse> FindVerses(string code, ScriptureReference reference)
        {
            if (!string.Equals(edition.Code, code, StringComparison.Ordinal))
            {
                return Array.Empty<CorpusVerse>();
            }

            string? codeName = FindBookCode(reference.Book);
            if (codeName == null)
            {
                return Array.Empty<CorpusVerse>();
            }

            string? filePath = ResolveBookFile(codeName);
            if (filePath == null)
            {
                return Array.Empty<CorpusVerse>();
            }

            int first = reference.Verse;
            int last = reference.IsRange ? reference.EndVerse : reference.Verse;
            string prefix = codeName + " " + reference.Chapter.ToString(CultureInfo.InvariantCulture) + ":";
            Dictionary<int, string> found = ReadVerses(filePath, prefix, first, last);
            return BuildVerses(code, reference, first, last, found);
        }

        /// <summary>
        /// Loads a corpus from a local folder. The folder must contain edition.json and verse-per-line files.
        /// </summary>
        public static EbibleCorpus Load(string corpusPath)
        {
            if (string.IsNullOrWhiteSpace(corpusPath))
            {
                throw new ArgumentException("A corpus path is required.", nameof(corpusPath));
            }

            string root = Path.GetFullPath(corpusPath);
            if (!Directory.Exists(root))
            {
                throw new DirectoryNotFoundException("The corpus folder does not exist: " + root);
            }

            string editionPath = Path.Combine(root, "edition.json");
            EnsureUnderRoot(root, editionPath);
            if (!File.Exists(editionPath))
            {
                throw new FileNotFoundException("The corpus folder must contain edition.json.", editionPath);
            }

            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(editionPath));
            JsonElement rootElement = document.RootElement;
            CorpusEdition edition = new CorpusEdition(
                ReadRequired(rootElement, "code"),
                ReadRequired(rootElement, "name"),
                ReadRequired(rootElement, "language"),
                ReadRequired(rootElement, "license"),
                ReadRequired(rootElement, "attribution"),
                ReadRequired(rootElement, "sourceUrl"),
                ReadRequired(rootElement, "revision"));

            return new EbibleCorpus(root, edition);
        }

        internal static void EnsureUnderRoot(string rootFullPath, string candidatePath)
        {
            string full = Path.GetFullPath(candidatePath);
            string root = Path.GetFullPath(rootFullPath);
            string rootWithSeparator = root.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
                ? root
                : root + Path.DirectorySeparatorChar;
            if (!string.Equals(full, root, StringComparison.Ordinal) && !full.StartsWith(rootWithSeparator, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("The requested path is outside the corpus folder.");
            }
        }

        private static IReadOnlyList<CorpusVerse> BuildVerses(string code, ScriptureReference reference, int first, int last, Dictionary<int, string> found)
        {
            List<CorpusVerse> verses = new List<CorpusVerse>();
            for (int verse = first; verse <= last; verse++)
            {
                if (!found.TryGetValue(verse, out string? text))
                {
                    return Array.Empty<CorpusVerse>();
                }

                verses.Add(new CorpusVerse(code, new ScriptureReference(reference.Book, reference.Chapter, verse, 0), text));
            }

            return verses.AsReadOnly();
        }

        private static string? FindBookCode(BibleBook book)
        {
            foreach (KeyValuePair<string, BibleBook> pair in BookCodes)
            {
                if (pair.Value == book)
                {
                    return pair.Key;
                }
            }

            return null;
        }

        private static string ReadRequired(JsonElement root, string name)
        {
            if (!root.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.String)
            {
                throw new InvalidDataException("edition.json is missing string property '" + name + "'.");
            }

            string? text = value.GetString();
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new InvalidDataException("edition.json property '" + name + "' must not be blank.");
            }

            return text;
        }

        private static Dictionary<int, string> ReadVerses(string filePath, string prefix, int first, int last)
        {
            Dictionary<int, string> found = new Dictionary<int, string>();
            foreach (string rawLine in File.ReadLines(filePath, Encoding.UTF8))
            {
                if (!TryParseVerseLine(rawLine, prefix, out int verseNumber, out string text))
                {
                    continue;
                }

                if (verseNumber < first || verseNumber > last)
                {
                    continue;
                }

                if (text.Length > 0)
                {
                    found[verseNumber] = text;
                }
            }

            return found;
        }

        private string? ResolveBookFile(string bookCode)
        {
            string[] candidates = Directory.GetFiles(rootFullPath, "*" + bookCode + "*", SearchOption.TopDirectoryOnly);
            Array.Sort(candidates, StringComparer.Ordinal);
            for (int i = 0; i < candidates.Length; i++)
            {
                string candidate = candidates[i];
                EnsureUnderRoot(rootFullPath, candidate);
                string name = Path.GetFileName(candidate);
                if (name.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) && name.Contains(bookCode, StringComparison.Ordinal))
                {
                    return candidate;
                }
            }

            // eBible VPL zips also ship one combined "*_vpl.txt" file.
            string[] vpl = Directory.GetFiles(rootFullPath, "*_vpl.txt", SearchOption.TopDirectoryOnly);
            Array.Sort(vpl, StringComparer.Ordinal);
            if (vpl.Length == 1)
            {
                EnsureUnderRoot(rootFullPath, vpl[0]);
                return vpl[0];
            }

            return null;
        }

        private static bool TryParseVerseLine(string rawLine, string prefix, out int verseNumber, out string text)
        {
            verseNumber = 0;
            text = string.Empty;
            if (!rawLine.StartsWith(prefix, StringComparison.Ordinal))
            {
                return false;
            }

            int space = rawLine.IndexOf(' ', prefix.Length);
            int tab = rawLine.IndexOf('\t', prefix.Length);
            if (space < 0 || (tab >= 0 && tab < space))
            {
                space = tab;
            }

            if (space < 0)
            {
                return false;
            }

            string verseToken = rawLine.Substring(prefix.Length, space - prefix.Length).Trim();
            if (!int.TryParse(verseToken, NumberStyles.None, CultureInfo.InvariantCulture, out verseNumber))
            {
                return false;
            }

            text = rawLine.Substring(space + 1).Trim();
            return true;
        }
    }
}
